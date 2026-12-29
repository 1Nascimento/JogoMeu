using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class VolumeWorld
    {
        public const int NX=IceLandscape.Columns*3,NZ=IceLandscape.Rows*3,NY=72,Count=NX*NZ*NY,Chunk=8;
        public readonly ThermalRules rules;public readonly Dictionary<int,FrozenMass> edits=new Dictionary<int,FrozenMass>();
        public readonly List<FrozenFragment> fragments=new List<FrozenFragment>();
        public readonly HashSet<Vector3Int> dirty=new HashSet<Vector3Int>();
        readonly Queue<int> supportSeeds=new Queue<int>();readonly HashSet<int> supportQueued=new HashSet<int>();
        readonly float[] tops=new float[NX*NZ],ground=new float[NX*NZ],snowBase=new float[NX*NZ];
        public readonly double[] initialByRegion=new double[2],removedByRegion=new double[2];
        public readonly double[] initialByCell=new double[IceLandscape.Count],removedByCell=new double[IceLandscape.Count];
        public int revision,nextFragment=1,heatingPlayer;public readonly Dictionary<int,int> lastOperators=new Dictionary<int,int>();public bool emptyFixture;
        string cache;int cacheRevision=-1;
        public VolumeWorld(ThermalRules settings=null,bool empty=false)
        {
            rules=settings??new ThermalRules();rules.Validate();emptyFixture=empty;
            for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){
                int c=z*NX+x;float px=IceLandscape.MinX+x+.5f,pz=IceLandscape.Front+z+.5f;
                ground[c]=IceLandscape.Bedrock(px,pz);tops[c]=ground[c]+IceLandscape.InitialDepth(px,pz);
                float dx=(IceLandscape.InitialDepth(px+1,pz)-IceLandscape.InitialDepth(px-1,pz))*.5f,dz=(IceLandscape.InitialDepth(px,pz+1)-IceLandscape.InitialDepth(px,pz-1))*.5f;
                float slope=Mathf.Sqrt(dx*dx+dz*dz),ny=1/Mathf.Sqrt(1+slope*slope),cover=Mathf.Lerp(.12f,rules.snowDepth,ny*ny*ny)*(.9f+.1f*Mathf.Sin(px*.13f+pz*.17f))*IceLandscape.SnowCover(pz);
                // Cover is measured vertically per 1 m column. On steep faces the
                // neighbouring columns step by `slope` metres, so a thin cap left
                // bare ice bands between them; keep the layer continuous.
                cover=Mathf.Max(cover/ny,.6f*slope+.2f);
                snowBase[c]=Mathf.Max(ground[c],tops[c]-cover);
                double volume=empty?0:tops[c]-ground[c];initialByRegion[z>=RegionStart?1:0]+=volume;initialByCell[(z/3)*64+x/3]+=volume;StartZones(c,volume);
            }
        }
        public static bool Valid(int x,int y,int z)=>x>=0&&x<NX&&z>=0&&z<NZ&&y>=0&&y<NY;
        public static int Id(int x,int y,int z)=>(y*NZ+z)*NX+x;
        public static Vector3Int Grid(int id)=>new Vector3Int(id%NX,id/(NX*NZ),id/NX%NZ);
        public static Vector3 Center(int id){var g=Grid(id);return new Vector3(IceLandscape.MinX+g.x+.5f,g.y+.5f,IceLandscape.Front+g.z+.5f);}
        public static int At(Vector3 p){int x=Mathf.FloorToInt(p.x-IceLandscape.MinX),y=Mathf.FloorToInt(p.y),z=Mathf.FloorToInt(p.z-IceLandscape.Front);return Valid(x,y,z)?Id(x,y,z):-1;}
        public static int Parent(int id){var g=Grid(id);return g.z/3*64+g.x/3;}
        public static int Region(int id)=>Grid(id).z>=RegionStart?1:0;
        public const int RegionStart=(int)(IceLandscape.Border-IceLandscape.Front);
        public FrozenMass Initial(int id)
        {
            if(id<0||id>=Count||emptyFixture)return default;var g=Grid(id);int c=g.z*NX+g.x;float low=Mathf.Max(g.y,ground[c]),top=Mathf.Min(g.y+1,tops[c]);if(top<=low)return default;
            float ice=Mathf.Clamp(snowBase[c]-low,0,top-low);return new FrozenMass(ice,Mathf.Max(0,top-low-ice));
        }
        // Copies a box of cells into dst (x fastest, then y, then z), column by column: the mesher reads every
        // cell around a chunk at once, and per-cell Get calls made that the main cost of a rebuild.
        public void FillMasses(Vector3Int low,int sx,int sy,int sz,FrozenMass[] dst)
        {
            for(int z=0;z<sz;z++)for(int x=0;x<sx;x++){
                int gx=low.x+x,gz=low.z+z;bool column=gx>=0&&gx<NX&&gz>=0&&gz<NZ;int c=column?gz*NX+gx:0;float g=column?ground[c]:0,t=column?tops[c]:0,b=column?snowBase[c]:0;
                for(int y=0;y<sy;y++){
                    int gy=low.y+y,i=(z*sy+y)*sx+x;if(!column||gy<0||gy>=NY){dst[i]=default;continue;}int id=(gy*NZ+gz)*NX+gx;
                    if(edited[id]&&edits.TryGetValue(id,out var e)){dst[i]=e;continue;}
                    if(emptyFixture){dst[i]=default;continue;}
                    float lo=Mathf.Max(gy,g),hi=Mathf.Min(gy+1,t);if(hi<=lo){dst[i]=default;continue;}float ice=Mathf.Clamp(b-lo,0,hi-lo);dst[i]=new FrozenMass(ice,Mathf.Max(0,hi-lo-ice));
                }
            }
        }
        // One flag per cell says whether it has an edit, so the untouched majority skips the dictionary lookup.
        readonly bool[] edited=new bool[Count];
        public FrozenMass Get(int id)=>id<0||id>=Count?default:edited[id]&&edits.TryGetValue(id,out var v)?v:Initial(id);
        public FrozenMass Get(int x,int y,int z)=>Valid(x,y,z)?Get(Id(x,y,z)):default;
        public const float MinRemainder=.04f,SmallDebris=1.5f,AirDensity=.35f,SnowMeltPace=1.4f,IceMeltPace=2.1f;bool terrainPace;
        // How far past the beam radius heat still reaches, with a soft falloff: a wide soft edge melts a sloped bowl
        // instead of a shaft with vertical walls the size of a cell.
        public const float HeatSpread=1.35f;
        // Loose deposits and fragments: any mass stays visible so thin layers can be seen and hit.
        public static float Density(FrozenMass m)=>m.Total<=.000001f?0:.5f+.5f*Mathf.Pow(Mathf.Clamp01(m.Total),1f/3);
        public float NodeDensity(int id)=>id<0||id>=Count?0:NodeDensity(id,Get(id));
        // A cell's density depends only on its own mass (and the fixed landscape), so beams and the heat brush,
        // which read the same cells over and over, keep it per 8x8x8 chunk until the cell changes. Same values.
        readonly Dictionary<int,float[]> densityCache=new Dictionary<int,float[]>();
        static int DensityChunk(int id,out int local){int y=id/(NX*NZ),r=id%(NX*NZ),z=r/NX,x=r%NX;local=((y&7)*8+(z&7))*8+(x&7);return ((y>>3)*((NZ+7)/8)+(z>>3))*((NX+7)/8)+(x>>3);}
        float CachedDensity(int id)
        {
            if(id<0||id>=Count)return 0;int chunk=DensityChunk(id,out int local);
            if(!densityCache.TryGetValue(chunk,out var values)){values=new float[512];for(int i=0;i<512;i++)values[i]=float.NaN;densityCache[chunk]=values;}
            float d=values[local];if(float.IsNaN(d))values[local]=d=NodeDensity(id,Get(id));return d;
        }
        public float NodeDensity(int id,FrozenMass mass)
        {
            if(id<0||id>=Count)return 0;if(emptyFixture)return Density(mass);var g=Grid(id);int column=g.z*NX+g.x;float phi=Mathf.Clamp01(.5f+(tops[column]-(g.y+.5f))/16f);var initial=Initial(id);
            // Settled collapse can move mass into cells that started as air.
            if(initial.Total<=0)return mass.Total>0?Mathf.Max(phi,Density(mass)):phi;
            if(mass.Total<=0)return 0;
            // The untouched value keeps the smooth natural surface. As a cell melts, the drawn surface moves through
            // it in proportion to the mass that is left, from where the untouched field puts it down to the inner
            // neighbour, reaching zero density only when the cell is empty. Before, the density stayed near the
            // threshold until half the cell was gone and the cell was then erased, so the surface dropped almost a
            // metre at once and melting looked like whole blocks vanishing instead of snow and ice wasting away.
            float ratio=Mathf.Clamp01(mass.Total/initial.Total);if(ratio>=1)return phi;
            // Surface offset from the node, assuming melted air outside (0) and an untouched cell inside.
            float inner=Mathf.Min(1,phi+1/16f),full=phi>=.5f?(phi-.5f)/phi:-(.5f-phi)/Mathf.Max(.0001f,inner-phi),empty=-.5f/inner;
            // The node is crossed when the melted surface reaches it: in a cell filled from the ground up, once the mass
            // left is what lies below the node. A straight line from full to empty crossed it after only ~6% had
            // melted, so a beam on the one-cell snow of the yard punched straight through the whole layer: holes
            // opened with vertical walls and the grid's straight sides. Now the layer thins first and opens late.
            float s=empty+(full-empty)*ratio;
            // Only the cell that holds the ground, the whole layer where snow is thin: deeper cells keep the straight
            // line, which robots and beams rely on to see through partly melted faces of thick ice.
            if(full>0&&ground[column]>g.y){float floor=ground[column],cross=Mathf.Clamp((g.y+.5f-floor)/initial.Total+CrossWobble*Wobble(g.x,g.z),.05f,.95f);
                s=ratio>=cross?full*(ratio-cross)/(1-cross):empty*(cross-ratio)/cross;}
            return Mathf.Clamp01(s>=0?.5f/(1-s):(.5f+s*inner)/(1+s));
        }
        // Where the layer opens varies smoothly across the ground, a few metres at a time, like snow that packed
        // unevenly: holes and melted edges come out with irregular, organic outlines instead of the clean polygons
        // of the 1 m grid. It only shifts when a partly melted cell is crossed, so untouched ground is unchanged.
        public const float CrossWobble=.22f,WobbleScale=2.3f;
        static float Wobble(int x,int z)
        {
            float fx=x/WobbleScale,fz=z/WobbleScale;int ix=Mathf.FloorToInt(fx),iz=Mathf.FloorToInt(fz);float tx=fx-ix,tz=fz-iz;
            tx=tx*tx*(3-2*tx);tz=tz*tz*(3-2*tz);
            static float H(int a,int b){unchecked{uint h=(uint)a*374761393u+(uint)b*668265263u;h=(h^(h>>13))*1274126177u;return (h^(h>>16))/(float)uint.MaxValue*2-1;}}
            return Mathf.Lerp(Mathf.Lerp(H(ix,iz),H(ix+1,iz),tx),Mathf.Lerp(H(ix,iz+1),H(ix+1,iz+1),tx),tz);
        }
        // Mass drawn as part of a visible surface: dense enough itself, or a thin remainder still on solid material.
        bool TouchesMass(int id){foreach(int n in Neighbors(id))if(Get(n).Total>0)return true;return false;}
        // Loose crumbs and remains left on nothing fade away over a fraction of a second instead of vanishing in
        // one frame: a whole cell disappearing at once is what made melting look like blocks breaking off.
        public const float DissolveRate=2.5f;readonly HashSet<int> dissolving=new HashSet<int>();readonly List<int> dissolvePass=new List<int>();
        public int Dissolving=>dissolving.Count;
        void Dissolve(int id){if(id>=0&&id<Count&&Get(id).Total>0)dissolving.Add(id);}
        public void StepDissolve(float elapsed)
        {
            if(dissolving.Count==0)return;dissolvePass.Clear();dissolvePass.AddRange(dissolving);
            foreach(int id in dissolvePass){var m=Get(id);float take=DissolveRate*Mathf.Max(0,elapsed);
                if(m.Total<=take+MinRemainder)MeltCell(id,float.MaxValue);else MeltCell(id,take*rules.iceResistance*rules.heatPerCubicMeter,null,true);
                if(Get(id).Total<=0)dissolving.Remove(id);}
        }
        public void Set(int id,FrozenMass value,bool structural=true)
        {
            if(id<0||id>=Count)return;var before=Get(id);edits[id]=value;edited[id]=true;revision++;bricks[BrickOf(id)]=0;if(densityCache.TryGetValue(DensityChunk(id,out int cachedCell),out var cachedValues))cachedValues[cachedCell]=float.NaN;Mark(id);ZoneChanged(id,value.Total-before.Total);SnowChanged(id,before,value);if(value.Total>0&&id/(NX*NZ)>highestEdit)highestEdit=id/(NX*NZ);
            if(structural&&((before.ice>0&&value.ice==0)||(before.Total>0&&value.Total==0)||(value.ice>0&&NodeDensity(id,before)>=.5f&&NodeDensity(id,value)<.5f))){foreach(int n in Neighbors(id))if(Get(n).Total>0&&supportQueued.Add(n))supportSeeds.Enqueue(n);if(before.ice>LoadBearingIce)QueueStructure(id);}
        }
        public event Action<int> Changed;
        public void Mark(int id){Changed?.Invoke(id);var p=Grid(id);for(int z=Mathf.Max(0,(p.z-4)/Chunk);z<=Mathf.Min(NZ/Chunk-1,(p.z+4)/Chunk);z++)for(int y=Mathf.Max(0,(p.y-4)/Chunk);y<=Mathf.Min(8,(p.y+4)/Chunk);y++)for(int x=Mathf.Max(0,(p.x-4)/Chunk);x<=Mathf.Min(23,(p.x+4)/Chunk);x++)dirty.Add(new Vector3Int(x,y,z));}
        public static IEnumerable<int> Neighbors(int id){var g=Grid(id);if(g.y>0)yield return Id(g.x,g.y-1,g.z);if(g.x>0)yield return id-1;if(g.x<NX-1)yield return id+1;if(g.z>0)yield return id-NX;if(g.z<NZ-1)yield return id+NX;if(g.y<NY-1)yield return id+NX*NZ;}
        // The surface builder's copy of the masses around one chunk, read without a delegate call per sample.
        // Same values as its Func lookup: outside the copy a cell reads as empty.
        public readonly struct MassCache
        {
            readonly FrozenMass[] masses;readonly Vector3Int low;readonly int mx,my,mz;
            public MassCache(FrozenMass[] masses,Vector3Int low,int mx,int my,int mz){this.masses=masses;this.low=low;this.mx=mx;this.my=my;this.mz=mz;}
            public FrozenMass At(int x,int y,int z){x-=low.x;y-=low.y;z-=low.z;return x>=0&&y>=0&&z>=0&&x<mx&&y<my&&z<mz?masses[(z*my+y)*mx+x]:default;}
        }
        public FrozenMass SampleMass(Vector3 p,in MassCache cache)
        {
            float fx=p.x-IceLandscape.MinX-.5f,fy=p.y-.5f,fz=p.z-IceLandscape.Front-.5f;int x=Mathf.FloorToInt(fx),y=Mathf.FloorToInt(fy),z=Mathf.FloorToInt(fz);float tx=fx-x,ty=fy-y,tz=fz-z;FrozenMass result=default;
            for(int k=0;k<2;k++)for(int j=0;j<2;j++)for(int i=0;i<2;i++)if(Valid(x+i,y+j,z+k)){float w=(i==0?1-tx:tx)*(j==0?1-ty:ty)*(k==0?1-tz:tz);var m=cache.At(x+i,y+j,z+k);result.ice+=m.ice*w;result.snow+=m.snow*w;}return result;
        }
        public float SurfaceSnowFraction(Vector3 point,Vector3 normal,in MassCache cache)
        {
            float snow=0,total=0;foreach(float depth in SkinDepths){var m=SampleMass(point-normal*depth,cache);float w=1/(1+depth);snow+=m.snow*w;total+=m.Total*w;}
            return total<=.0001f?0:Mathf.Clamp01(snow/total);
        }
        public float SurfaceSnowCoverage(Vector3 point,Vector3 normal,in MassCache cache)
        {
            int center=At(point);if(center<0)return 0;var g=Grid(center);float nearest=.6f;var skin=point+normal*.35f;
            for(int z=Mathf.Max(0,g.z-1);z<=Mathf.Min(NZ-1,g.z+1);z++)for(int y=Mathf.Max(0,g.y-1);y<=Mathf.Min(NY-1,g.y+1);y++)for(int x=Mathf.Max(0,g.x-1);x<=Mathf.Min(NX-1,g.x+1);x++){
                var mass=cache.At(x,y,z);if(mass.snow<=.000001f)continue;float bottom=emptyFixture?y:Mathf.Max(y,ground[z*NX+x]);var low=new Vector3(IceLandscape.MinX+x,bottom+mass.ice,IceLandscape.Front+z);var high=new Vector3(low.x+1,bottom+mass.Total,low.z+1);
                var a=new Vector3(Mathf.Clamp(point.x,low.x,high.x),Mathf.Clamp(point.y,low.y,high.y),Mathf.Clamp(point.z,low.z,high.z))-point;var b=new Vector3(Mathf.Clamp(skin.x,low.x,high.x),Mathf.Clamp(skin.y,low.y,high.y),Mathf.Clamp(skin.z,low.z,high.z))-skin;
                if(Vector3.Dot(a,normal)>=-.18f)nearest=Mathf.Min(nearest,a.magnitude);if(Vector3.Dot(b,normal)>=-.18f)nearest=Mathf.Min(nearest,b.magnitude);
            }return Mathf.Clamp01(1-nearest/.6f);
        }
        public FrozenMass SampleMass(Vector3 p,Func<int,FrozenMass> get=null)
        {
            get=get??Get;float fx=p.x-IceLandscape.MinX-.5f,fy=p.y-.5f,fz=p.z-IceLandscape.Front-.5f;int x=Mathf.FloorToInt(fx),y=Mathf.FloorToInt(fy),z=Mathf.FloorToInt(fz);float tx=fx-x,ty=fy-y,tz=fz-z;FrozenMass result=default;
            for(int k=0;k<2;k++)for(int j=0;j<2;j++)for(int i=0;i<2;i++)if(Valid(x+i,y+j,z+k)){float w=(i==0?1-tx:tx)*(j==0?1-ty:ty)*(k==0?1-tz:tz);var m=get(Id(x+i,y+j,z+k));result.ice+=m.ice*w;result.snow+=m.snow*w;}return result;
        }
        // Which layer the surface cuts through: the material just under the skin. Untouched slopes read as snow,
        // a melted bowl shows the snow band on its upper wall and ice below it. Sampling under the skin rather
        // than at it keeps air-side cells from bleeding in, which drew the blue patches and bands on snow.
        public float SurfaceSnowFraction(Vector3 point,Vector3 normal,Func<int,FrozenMass> get=null)
        {
            float snow=0,total=0;foreach(float depth in SkinDepths){var m=SampleMass(point-normal*depth,get);float w=1/(1+depth);snow+=m.snow*w;total+=m.Total*w;}
            return total<=.0001f?0:Mathf.Clamp01(snow/total);
        }
        static readonly float[] SkinDepths={.35f,.7f};
        // Height of the original bottom of the snow layer, smooth across columns. The shader compares each pixel
        // with it, so the snow band on a cavity wall ends on a clean curved line instead of per-vertex steps.
        public float SnowLine(Vector3 p)
        {
            float fx=Mathf.Clamp(p.x-IceLandscape.MinX-.5f,0,NX-1.001f),fz=Mathf.Clamp(p.z-IceLandscape.Front-.5f,0,NZ-1.001f);int x=(int)fx,z=(int)fz;float tx=fx-x,tz=fz-z;
            float a=Mathf.Lerp(snowBase[z*NX+x],snowBase[z*NX+x+1],tx),b=Mathf.Lerp(snowBase[(z+1)*NX+x],snowBase[(z+1)*NX+x+1],tx);return Mathf.Lerp(a,b,tz);
        }
        public float SurfaceSnowCoverage(Vector3 point,Vector3 normal,Func<int,FrozenMass> get=null)
        {
            // Snow occupies the cap of each remaining mass sample. Classifying
            // the surface by snow/total volume made thin caps alternate with
            // blue grid bands as the hillside crossed integer-height cells.
            get=get??Get;int center=At(point);if(center<0)return 0;var g=Grid(center);float nearest=.6f;var skin=point+normal*.35f;
            for(int z=Mathf.Max(0,g.z-1);z<=Mathf.Min(NZ-1,g.z+1);z++)for(int y=Mathf.Max(0,g.y-1);y<=Mathf.Min(NY-1,g.y+1);y++)for(int x=Mathf.Max(0,g.x-1);x<=Mathf.Min(NX-1,g.x+1);x++){
                var mass=get(Id(x,y,z));if(mass.snow<=.000001f)continue;float bottom=emptyFixture?y:Mathf.Max(y,ground[z*NX+x]);var low=new Vector3(IceLandscape.MinX+x,bottom+mass.ice,IceLandscape.Front+z);var high=new Vector3(low.x+1,bottom+mass.Total,low.z+1);
                Vector3 Closest(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,low.x,high.x),Mathf.Clamp(p.y,low.y,high.y),Mathf.Clamp(p.z,low.z,high.z));
                var a=Closest(point)-point;var b=Closest(skin)-skin;if(Vector3.Dot(a,normal)>=-.18f)nearest=Mathf.Min(nearest,a.magnitude);if(Vector3.Dot(b,normal)>=-.18f)nearest=Mathf.Min(nearest,b.magnitude);
            }return Mathf.Clamp01(1-nearest/.6f);
        }
        public static float Cubic(float a,float b,float c,float d,float t)
        {
            if(t==0)return b;float ab=b-a,bc=c-b,cd=d-c;
            float m0=ab*bc<=0?0:2*ab*bc/(ab+bc),m1=bc*cd<=0?0:2*bc*cd/(bc+cd);
            float t2=t*t,t3=t2*t;return Mathf.Clamp((2*t3-3*t2+1)*b+(t3-2*t2+t)*m0+(-2*t3+3*t2)*c+(t3-t2)*m1,Mathf.Min(b,c),Mathf.Max(b,c));
        }
        public float SampleDensity(Vector3 p,Func<int,FrozenMass> get=null)
        {
            // Beams, the drone and the ground probe read the cells, not the smoothed field the mesh draws: that field
            // thins a film on the rock below the surface threshold, and snow nothing can hit stays on the map forever.
            bool isStatic=get==null;float fx=p.x-IceLandscape.MinX-.5f,fy=p.y-.5f,fz=p.z-IceLandscape.Front-.5f;int x=Mathf.FloorToInt(fx),y=Mathf.FloorToInt(fy),z=Mathf.FloorToInt(fz);float tx=fx-x,ty=fy-y,tz=fz-z,total=0;
            float Sample(int i,int j,int k)=>Valid(i,j,k)?(isStatic?CachedDensity(Id(i,j,k)):Density(get(Id(i,j,k)))):0;
            float Row(int j,int k)=>Cubic(Sample(x-1,j,k),Sample(x,j,k),Sample(x+1,j,k),Sample(x+2,j,k),tx);
            float Slice(int k)=>Cubic(Row(y-1,k),Row(y,k),Row(y+1,k),Row(y+2,k),ty);
            total=Cubic(Slice(z-1),Slice(z),Slice(z+1),Slice(z+2),tz);return total;
        }
        // What a player's beam stops on: the cells, and also the surface the mesh draws (the smoothed field), which
        // can stand where the cells are already thin. Reading only the cells let the dryer pass through snow the
        // player sees, so it seemed not to melt. The drawn field is costly, so it is read only where the cells are not
        // solid and something nearby was edited (elsewhere it is the original landscape), and machines keep the cells.
        float BeamDensity(Vector3 p,bool drawn)
        {
            float cells=SampleDensity(p);if(!drawn||cells>=.5f)return cells;
            int x=Mathf.FloorToInt(p.x-IceLandscape.MinX-.5f),y=Mathf.FloorToInt(p.y-.5f),z=Mathf.FloorToInt(p.z-IceLandscape.Front-.5f);
            if(!NearEdit(x,y,z))return cells;float surface=SampleTerrainDensity(p);return surface>=.5f?surface:cells;
        }
        bool NearEdit(int x,int y,int z)
        {
            if(emptyFixture)return true;
            for(int k=z-1;k<=z+2;k++)for(int j=Mathf.Max(0,y-1);j<=y+2;j++)for(int i=x-1;i<=x+2;i++)if(Valid(i,j,k)&&edited[Id(i,j,k)])return true;
            return false;
        }
        // Beams cross a lot of air on the way to the ice. A 2x2x2 brick whose cells all have a density below the
        // surface threshold can only give a sampled density below it (the interpolation never leaves the range of
        // its inputs), so a sample whose whole neighbourhood lies in such bricks is a miss without reading 64 cells.
        // The answer is the same as reading them; it is only cheaper. Bricks are re-checked after any edit inside.
        const int BX=(NX+1)/2,BY=(NY+1)/2,BZ=(NZ+1)/2;readonly byte[] bricks=new byte[BX*BY*BZ];
        static int BrickOf(int id){int y=id/(NX*NZ),r=id%(NX*NZ);return ((y>>1)*BZ+((r/NX)>>1))*BX+((r%NX)>>1);}
        bool BrickClear(int bx,int by,int bz)
        {
            if(bx<0||by<0||bz<0||bx>=BX||by>=BY||bz>=BZ)return true;int b=(by*BZ+bz)*BX+bx;byte state=bricks[b];
            if(state==0){state=1;for(int y=by*2;y<Mathf.Min(NY,by*2+2)&&state==1;y++)for(int z=bz*2;z<Mathf.Min(NZ,bz*2+2)&&state==1;z++)for(int x=bx*2;x<Mathf.Min(NX,bx*2+2);x++)if(CachedDensity(Id(x,y,z))>=.5f){state=2;break;}bricks[b]=state;}
            return state==1;
        }
        bool SurelyAir(Vector3 p)
        {
            int x=Mathf.FloorToInt(p.x-IceLandscape.MinX-.5f),y=Mathf.FloorToInt(p.y-.5f),z=Mathf.FloorToInt(p.z-IceLandscape.Front-.5f);
            int x0=(x-1)>>1,x1=(x+2)>>1,y0=(y-1)>>1,y1=(y+2)>>1,z0=(z-1)>>1,z1=(z+2)>>1;
            for(int k=z0;k<=z1;k++)for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++)if(!BrickClear(i,j,k))return false;return true;
        }
        public bool Trace(Vector3 origin,Vector3 dir,float range,out Vector3 hit,out FrozenFragment fragment,bool drawn=true)
        {
            dir=dir.normalized;fragment=null;hit=default;for(float d=0;d<=range;d+=.18f){Vector3 p=origin+dir*d;FrozenFragment found=null;float density=!drawn&&SurelyAir(p)?0:BeamDensity(p,drawn);
                if(density<.5f)foreach(var f in fragments)if(f.Contains(p)&&SampleDensity(f.ToOriginal(p),f.Get)>=.5f){density=1;found=f;break;}
                if(density<.5f)continue;float lo=Mathf.Max(0,d-.18f),hi=d;for(int n=0;n<6;n++){float mid=(lo+hi)*.5f;var q=origin+dir*mid;float s=found==null?BeamDensity(q,drawn):SampleDensity(found.ToOriginal(q),found.Get);if(s>=.5f)hi=mid;else lo=mid;}hit=origin+dir*hi;fragment=found;return true;
            }return false;
        }
        public float SurfaceHeight(float x,float z)
        {
            int gx=Mathf.FloorToInt(x-IceLandscape.MinX),gz=Mathf.FloorToInt(z-IceLandscape.Front);if(gx<0||gx>=NX||gz<0||gz>=NZ)return IceLandscape.OutsideHeight(x,z);
            if(edits.Count==0&&!emptyFixture)return IceLandscape.Bedrock(x,z)+IceLandscape.InitialDepth(x,z);
            float bed=IceLandscape.Bedrock(x,z);int highest=-1;for(int y=NY-1;y>=0;y--)if(Get(gx,y,gz).Total>0){highest=y;break;}if(highest<0)return bed;
            for(float y=highest+2;y>=bed;y-=.2f){var at=new Vector3(x,y,z);if(SurelyAir(at)||SampleDensity(at)<.5f)continue;float lo=y,hi=y+.2f;for(int i=0;i<7;i++){float mid=(lo+hi)*.5f;if(SampleDensity(new Vector3(x,mid,z))>=.5f)lo=mid;else hi=mid;}return Mathf.Max(bed,(lo+hi)*.5f);}return bed;
        }
        public float MeltCell(int id,float heat,FrozenFragment fragment=null,bool fading=false)
        {
            var v=fragment==null?Get(id):fragment.Get(id);float before=v.Total;
            float snowCost=rules.snowResistance*rules.heatPerCubicMeter/(terrainPace?SnowMeltPace:1),iceCost=rules.iceResistance*rules.heatPerCubicMeter/(terrainPace?IceMeltPace:1);
            float snow=Mathf.Min(v.snow,heat/snowCost);v.snow-=snow;heat-=snow*snowCost;
            float ice=Mathf.Min(v.ice,Mathf.Max(0,heat)/iceCost);v.ice-=ice;
            if(v.ice<.000001f)v.ice=0;if(v.snow<.000001f)v.snow=0;
            // Do not leave mass that is already drawn as air (well below the surface threshold): it would be
            // invisible yet still block beams, count as uncleared work and float as specks. Inside the ice the
            // limit is the surface threshold itself: remains there that are drawn as air held up whatever rested
            // on them, so a block melted free underneath looked like it floated.
            // A thin remainder stays: it is drawn as the surface passing part way through the cell, and erasing it
            // made the surface jump. Remains drawn as air that touch nothing are specks: they fade away.
            if(v.Total>0&&(v.Total<MinRemainder||fragment!=null&&Density(v)<AirDensity)){v.ice=0;v.snow=0;}
            if(!fading&&fragment==null&&v.Total>0&&NodeDensity(id,v)<.5f&&!TouchesMass(id))dissolving.Add(id);
            float melted=before-v.Total;if(melted<=0)return 0;
            if(fragment==null)Set(id,v);else{if(v.Total==0)fragment.cells.Remove(id);else fragment.cells[id]=v;fragment.revision++;}
            lastOperators[Parent(id)]=heatingPlayer;removedByRegion[Region(id)]+=melted;removedByCell[Parent(id)]+=melted;return melted;
        }
        public FrozenMass ExtractCell(int id,float effort,float capacity,FrozenFragment fragment=null,bool snowOnly=false)
        {
            if(!Expedition.Finite(effort)||!Expedition.Finite(capacity)||effort<=0||capacity<=0)return default;
            // Separate mechanical accounting: only compact ice enters a bucket.
            var value=fragment==null?Get(id):fragment.Get(id);var before=value;
            float snow=Mathf.Min(value.snow,effort/(rules.snowResistance*rules.heatPerCubicMeter));if(snowOnly)snow=Mathf.Min(snow,capacity);value.snow-=snow;effort-=snow*rules.snowResistance*rules.heatPerCubicMeter;
            float ice=snowOnly?0:Mathf.Min(Mathf.Min(value.ice,Mathf.Max(0,capacity)),Mathf.Max(0,effort)/(rules.iceResistance*rules.heatPerCubicMeter));value.ice-=ice;
            if(value.snow<.000001f)value.snow=0;if(value.ice<.000001f)value.ice=0;
            var removed=new FrozenMass(Mathf.Max(0,before.ice-value.ice),Mathf.Max(0,before.snow-value.snow));if(removed.Total<=0)return default;
            if(fragment==null)Set(id,value);else{if(value.Total==0)fragment.cells.Remove(id);else fragment.cells[id]=value;fragment.revision++;}
            lastOperators[Parent(id)]=heatingPlayer;removedByRegion[Region(id)]+=removed.Total;removedByCell[Parent(id)]+=removed.Total;return removed;
        }
        public FrozenMass Extract(Vector3 origin,Vector3 direction,float range,float effort,float capacity,bool regionTwo,Func<Vector3,Vector3,float,float> obstacle=null,bool snowOnly=false,Func<Vector3,bool> workMask=null)
        {
            if(capacity<=.000001f)return default;int cell=ExtractTarget(origin,direction,range,regionTwo,out var fragment,obstacle,snowOnly,workMask);
            return cell<0?default:ExtractCell(cell,effort,capacity,fragment,snowOnly);
        }
        // The cell Extract would break from here, or -1. Lets a robot check a spot before choosing it.
        public int ExtractTarget(Vector3 origin,Vector3 direction,float range,bool regionTwo,out FrozenFragment fragment,Func<Vector3,Vector3,float,float> obstacle=null,bool snowOnly=false,Func<Vector3,bool> workMask=null)
        {
            if(!Trace(origin,direction,range,out var hit,out fragment,false))return -1;
            if(obstacle!=null&&obstacle(origin,direction,range)<Vector3.Distance(origin,hit)-.08f)return -1;
            Vector3 local=fragment==null?hit:fragment.ToOriginal(hit);int center=At(local);if(center<0)return -1;var p=Grid(center);int best=-1;float distance=float.MaxValue;
            for(int z=Mathf.Max(0,p.z-1);z<=Mathf.Min(NZ-1,p.z+1);z++)for(int y=Mathf.Max(0,p.y-1);y<=Mathf.Min(NY-1,p.y+1);y++)for(int x=Mathf.Max(0,p.x-1);x<=Mathf.Min(NX-1,p.x+1);x++){
                int id=Id(x,y,z);if(!regionTwo&&(Region(id)==1||Mathf.Abs(Center(id).z-IceLandscape.Border)<7))continue;var m=fragment==null?Get(id):fragment.Get(id);if(m.Total<=0||snowOnly&&m.snow<=.000001f)continue;
                Vector3 target=fragment==null?Center(id):fragment.ToWorld(Center(id));if(workMask!=null&&!workMask(target))continue;float d=Vector3.Distance(target,hit);if(d>1.15f||Vector3.Distance(origin,target)>range+.6f||d>=distance||!VisibleCell(origin,target,id,fragment))continue;
                if(obstacle!=null&&obstacle(origin,(target-origin).normalized,Vector3.Distance(origin,target))<Vector3.Distance(origin,target)-.7f)continue;best=id;distance=d;
            }return best;
        }
        readonly List<KeyValuePair<int,float>> heatCandidates=new List<KeyValuePair<int,float>>();
        bool VisibleCell(Vector3 origin,Vector3 target,int targetCell,FrozenFragment targetFragment)
        {
            float length=Vector3.Distance(origin,target);Vector3 direction=(target-origin)/Mathf.Max(.0001f,length);
            for(float d=0;d<length-.88f;d+=.4f){Vector3 p=origin+direction*d;int id=At(p);if(id>=0&&NodeDensity(id)>=.5f){if(targetFragment==null&&id==targetCell)return true;return false;}
                foreach(var f in fragments)if(f.Contains(p)){int cell=At(f.ToOriginal(p));if(cell>=0&&f.Get(cell).Total>0){if(f==targetFragment&&cell==targetCell)return true;return false;}}
            }return true;
        }
        // Where heat was last applied to the terrain, so the mesh there is refreshed together, not chunk by chunk.
        public readonly List<Vector4> heatSpots=new List<Vector4>();
        public float Heat(Vector3 origin,Vector3 dir,float range,float radius,float heat,bool regionTwo,Func<Vector3,Vector3,float,float> obstacle=null,Func<Vector3,bool> workMask=null,bool drawn=true)
        {
            if(!Trace(origin,dir,range,out var hit,out var fragment,drawn))return 0;
            // Only what stands before the hit can block it, so the obstacle probe stops there (same answer, far fewer
            // colliders crossed by a long beam).
            if(obstacle!=null){float reached=Vector3.Distance(origin,hit);if(obstacle(origin,dir,Mathf.Min(range,reached))<reached-.08f)return 0;}
            Vector3 local=fragment==null?hit:fragment.ToOriginal(hit);int center=At(local);if(center<0)return 0;var p=Grid(center);int r=Mathf.CeilToInt(radius+HeatSpread+.25f);
            var candidates=heatCandidates;candidates.Clear();float weights=0;
            // On the terrain, each row only visits the cells that can be within reach (one cell of margin); the
            // exact distance test below still decides, in the same order, so the result is the same.
            float limit=radius+HeatSpread+.5f;
            for(int z=Mathf.Max(0,p.z-r);z<=Mathf.Min(NZ-1,p.z+r);z++)for(int y=Mathf.Max(0,p.y-r);y<=Mathf.Min(NY-1,p.y+r);y++){
                int xs=Mathf.Max(0,p.x-r),xe=Mathf.Min(NX-1,p.x+r);
                if(fragment==null){float dz=IceLandscape.Front+z+.5f-hit.z,dy=y+.5f-hit.y,rest=limit*limit-dy*dy-dz*dz;if(rest<0)continue;float half=Mathf.Sqrt(rest),cx=hit.x-IceLandscape.MinX-.5f;xs=Mathf.Max(xs,Mathf.FloorToInt(cx-half)-1);xe=Mathf.Min(xe,Mathf.CeilToInt(cx+half)+1);}
                for(int x=xs;x<=xe;x++){
                // Cheapest rejections first: outside the reach, then the locked region, then empty cells.
                int id=Id(x,y,z);Vector3 point=fragment==null?Center(id):fragment.ToWorld(Center(id));float distance=Vector3.Distance(point,hit);float reach=radius+HeatSpread;if(distance>=reach+.5f)continue;
                if(!regionTwo&&(z>=RegionStart||Mathf.Abs(IceLandscape.Front+z+.5f-IceLandscape.Border)<7))continue;var mass=fragment==null?Get(id):fragment.Get(id);if(mass.Total<=0)continue;
                // Heat melts the surface it reaches, layer by layer: only cells that touch visible air take heat,
                // with a soft falloff around the hit, so the face recedes evenly as each cell shrinks. Heating the
                // whole sphere at once emptied the inside unseen and then whole parts vanished when it opened.
                if(workMask!=null&&!workMask(point))continue;
                int open=0;
                if(fragment==null){if(y>0&&CachedDensity(id-NX*NZ)<.5f)open++;if(x>0&&CachedDensity(id-1)<.5f)open++;if(x<NX-1&&CachedDensity(id+1)<.5f)open++;if(z>0&&CachedDensity(id-NX)<.5f)open++;if(z<NZ-1&&CachedDensity(id+NX)<.5f)open++;if(y<NY-1&&CachedDensity(id+NX*NZ)<.5f)open++;}
                else foreach(int n in Neighbors(id))if(fragment.Get(n).Total<=0)open++;if(open==0&&distance>.9f&&!(x==0||z==0||x==NX-1||z==NZ-1||y==NY-1))continue;
                float weight=SurfaceBrushWeight(point-hit,reach)*(.6f+.4f*Mathf.Min(open,3)/3f);
                // Faces turned towards the beam take more of it than faces seen edge-on.
                float along=Vector3.Dot(point-hit,dir);weight*=Mathf.Clamp01(1-Mathf.Max(0,along-.35f)/1.4f);
                if(weight<=0)continue;candidates.Add(new KeyValuePair<int,float>(id,weight));weights+=weight;
            }}
            if(fragment==null&&heatSpots.Count<32)heatSpots.Add(new Vector4(hit.x,hit.y,hit.z,radius));
            // Cells used to be erased part way (ice cells at half, snow caps at about a quarter), so terrain melted
            // faster than the heat alone would melt it, and the tools, machines and pay were balanced on that pace.
            // The cells now melt to the end, so heat on terrain melts each material that much faster.
            float result=0;terrainPace=fragment==null;try{foreach(var c in candidates)result+=MeltCell(c.Key,heat*c.Value/Mathf.Max(.001f,weights),fragment);}finally{terrainPace=false;}return result;
        }
        bool Anchored(int id){var g=Grid(id);if(OnRock(g.x,g.y,g.z))return true;
            // An untouched cell standing on an untouched column reaches the rock through it: deep ice no longer
            // has to be flood-filled all the way down to prove it is supported.
            if(!emptyFixture&&!edited[id])for(int y=g.y-1;y>=0;y--){if(edited[Id(g.x,y,g.z)])break;if(OnRock(g.x,y,g.z))return true;}
            if(g.x!=0&&g.x!=NX-1&&g.z!=0&&g.z!=NZ-1)return false;var p=Center(id);float x=g.x==0?IceLandscape.MinX-.01f:g.x==NX-1?IceLandscape.MaxX+.01f:p.x,z=g.z==0?IceLandscape.Front-.01f:g.z==NZ-1?IceLandscape.Back+.01f:p.z;return p.y<=IceLandscape.OutsideHeight(x,z);}
        HashSet<int> supportVisited;Stack<int> supportStack;int supportSeed;bool checkingSnow;
        public void ProcessSupport(int nodeBudget=25000,int seedBudget=16)
        {
            // At the fragment cap, keep seeds queued without re-running the same flood fill every tick.
            if(supportStack==null&&fragments.Count>=rules.maxFragments)return;
            while(nodeBudget>0&&seedBudget-->0){
                if(supportStack==null){
                    if(supportSeeds.Count==0)break;supportSeed=supportSeeds.Dequeue();supportQueued.Remove(supportSeed);var mass=Get(supportSeed);if(mass.Total<=0)continue;
                    // Loose snow is granular: it falls and slides cell by cell instead of breaking off as a body.
                    if(mass.ice<=0){WakeSnow(supportSeed);continue;}
                    // Ice melted below the surface threshold is drawn as air: it holds nothing up, so a block melted
                    // free underneath falls instead of hanging on remains no one can see. Remains on nothing melt.
                    if(NodeDensity(supportSeed,mass)<.5f){if(!TouchesMass(supportSeed))Dissolve(supportSeed);continue;}
                    // A mass already falling is moved by StepFalling; finding it unsupported again would move it twice.
                    if(fallingCells.Contains(supportSeed))continue;checkingSnow=false;
                    supportVisited=new HashSet<int>{supportSeed};supportStack=new Stack<int>();supportStack.Push(supportSeed);
                }
                bool anchored=false;
                while(supportStack.Count>0&&nodeBudget-->0){int id=supportStack.Pop();var current=Get(id);if(checkingSnow?current.snow<=0:current.ice<=0)continue;if(Anchored(id)){anchored=true;break;}
                    var ns=new List<int>(Neighbors(id));for(int i=ns.Count-1;i>=0;i--){int n=ns[i];var mass=Get(n);if(checkingSnow&&mass.ice>0){anchored=true;break;}if((checkingSnow?mass.snow>0:mass.ice>0&&NodeDensity(n,mass)>=.5f)&&supportVisited.Add(n))supportStack.Push(n);}if(anchored)break;
                }
                if(anchored){supportStack=null;supportVisited=null;continue;}if(supportStack.Count>0)return;
                if(fragments.Count>=rules.maxFragments){if(supportQueued.Add(supportSeed))supportSeeds.Enqueue(supportSeed);supportStack=null;supportVisited=null;return;}
                var detached=new HashSet<int>();foreach(int id in supportVisited)if(Get(id).Total>0){detached.Add(id);if(checkingSnow)continue;var q=Grid(id);for(int y=q.y+1;y<NY;y++){int n=Id(q.x,y,q.z);var m=Get(n);if(m.Total<=0||m.ice>0)break;detached.Add(n);}}
                Detach(detached);supportStack=null;supportVisited=null;
            }
        }
        void Detach(HashSet<int> cells)
        {
            // Crumbs still resting on thin remains stay and melt with them; crumbs on nothing fade away instead of
            // becoming tiny floating bodies or vanishing at once.
            float mass=0;foreach(int id in cells)mass+=Get(id).Total;
            if(mass<SmallDebris){foreach(int id in cells)foreach(int n in Neighbors(id))if(!cells.Contains(n)&&Get(n).Total>0)return;foreach(int id in cells)Dissolve(id);return;}
            // In play a piece cut free falls through the grid a cell at a time, speeding up like a dropped body, and
            // lands as part of the terrain: a cut mountain top visibly drops instead of hanging in the air, and no
            // rigid slab is spawned. The lab's structural mode keeps rigid fragments and instant settling.
            if(!structuralCollapse){var drop=new Falling{cells=cells};foreach(int id in cells)fallingCells.Add(id);falling.Add(drop);return;}
            Vector3Int minimum=new Vector3Int(NX-1,NY-1,NZ-1),maximum=Vector3Int.zero;foreach(int id in cells){var q=Grid(id);minimum=Vector3Int.Min(minimum,q);maximum=Vector3Int.Max(maximum,q);}var span=maximum-minimum+Vector3Int.one*3;
            if(cells.Count<=rules.maxFragmentCells&&span.x*span.y*span.z<=4096){CreateFragment(new List<int>(cells));return;}
            // Large masses (an undercut mountain top) settle on the grid instead of
            // becoming many overlapping rigid bodies that were thrown out of the map.
            // A mass already touching material (drop 0) stays where it rests.
            Settle(cells);
        }
        sealed class Falling{public HashSet<int> cells;public float speed,offset;public bool moved;}
        readonly List<Falling> falling=new List<Falling>();readonly HashSet<int> fallingCells=new HashSet<int>();
        public int FallingMasses=>falling.Count;
        public void StepFalling(float elapsed)
        {
            for(int i=falling.Count-1;i>=0;i--){
                var f=falling[i];f.speed=Mathf.Min(f.speed+9.81f*elapsed,30);f.offset+=f.speed*elapsed;int want=Mathf.FloorToInt(f.offset);if(want<=0)continue;f.offset-=want;
                var live=new HashSet<int>();foreach(int id in f.cells)if(Get(id).Total>0)live.Add(id);
                var landed=live.Count==0?null:Settle(live,want);
                foreach(int id in f.cells)fallingCells.Remove(id);
                if(landed==null){falling.RemoveAt(i);continue;}
                f.cells=landed;foreach(int id in landed)fallingCells.Add(id);if(!f.moved){f.moved=true;RecordFall(landed);}
            }
        }
        // The latest big piece that really started to fall, for its sound: a counter, where it came from, the surface
        // under it and its size in cubic metres. Players that joined read the same values from the snapshot.
        public const float BigPiece=10;public int fallSerial;public Vector3 fallFrom,fallTo;public float fallMass;
        void RecordFall(HashSet<int> cells)
        {
            float mass=0;int lowest=NY;Vector3 centre=Vector3.zero;foreach(int id in cells){float m=Get(id).Total;mass+=m;centre+=Center(id)*m;lowest=Mathf.Min(lowest,Grid(id).y);}if(mass<BigPiece)return;centre/=mass;
            int x=Mathf.FloorToInt(centre.x-IceLandscape.MinX),z=Mathf.FloorToInt(centre.z-IceLandscape.Front),y=lowest;while(y>0&&NodeDensity(Id(x,y-1,z))<.5f&&Capacity(x,y-1,z)>=.5f)y--;
            fallFrom=centre;fallTo=new Vector3(centre.x,y,centre.z);fallMass=mass;fallSerial++;
        }
        public int lastSettledCells,lastSettledDrop;public int PendingSupport=>supportSeeds.Count;
        // Moves the mass down as far as it can fall, at most maxDrop cells; returns its new cells, or null when it rests.
        HashSet<int> Settle(HashSet<int> cells,int maxDrop=int.MaxValue)
        {
            int drop=maxDrop;
            foreach(int id in cells){var g=Grid(id);int fall=0;for(int y=g.y-1;y>=0&&fall<drop;y--){int below=Id(g.x,y,g.z);if(!cells.Contains(below)&&Get(below).Total>0&&NodeDensity(below)>=.5f)break;if(Capacity(g.x,y,g.z)<.5f)break;fall++;}drop=Math.Min(drop,fall);if(drop==0)return null;}
            if(drop==int.MaxValue)return null;
            var ordered=new List<int>(cells);ordered.Sort((a,b)=>Grid(a).y.CompareTo(Grid(b).y));
            var moved=new List<KeyValuePair<int,FrozenMass>>(ordered.Count);foreach(int id in ordered){var v=Get(id);if(v.Total<=0)continue;moved.Add(new KeyValuePair<int,FrozenMass>(id,v));Set(id,default,true);}
            var result=new HashSet<int>();
            // Remains melted below the surface threshold do not stop a falling mass: it lands on what is drawn
            // under them and crushes them, so nothing rests on material that looks like air.
            foreach(var pair in moved){var g=Grid(pair.Key);int target=Id(g.x,g.y-drop,g.z);var existing=Get(target);if(existing.Total>0&&!cells.Contains(target)){MeltCell(target,float.MaxValue);existing=Get(target);}Set(target,new FrozenMass(existing.ice+pair.Value.ice,existing.snow+pair.Value.snow),false);result.Add(target);}
            lastSettledCells=moved.Count;lastSettledDrop=drop;return result;
        }
        // A fragment that came to rest goes back into the grid at its resting cells, so settled debris costs no
        // rigid body, mesh or collider. Mass that would overfill a cell rises to the cells above it; nothing is lost
        // unless it rests outside the map. Returns the volume written back.
        public float Embed(FrozenFragment f)
        {
            float written=0;if(f==null||!fragments.Contains(f))return 0;
            var order=new List<KeyValuePair<int,FrozenMass>>(f.cells);order.Sort((a,b)=>f.ToWorld(Center(a.Key)).y.CompareTo(f.ToWorld(Center(b.Key)).y));
            foreach(var pair in order){var p=f.ToWorld(Center(pair.Key));int x=Mathf.FloorToInt(p.x-IceLandscape.MinX),y=Mathf.Max(0,Mathf.FloorToInt(p.y)),z=Mathf.FloorToInt(p.z-IceLandscape.Front);
                if(x<0||x>=NX||z<0||z>=NZ)continue;float ice=pair.Value.ice,snow=pair.Value.snow;
                for(;y<NY&&ice+snow>.000001f;y++){int id=Id(x,y,z);var existing=Get(id);float room=Mathf.Max(0,1-existing.Total);if(room<=.000001f)continue;
                    float total=ice+snow,share=Mathf.Min(1,room/total),addIce=ice*share,addSnow=snow*share;Set(id,new FrozenMass(existing.ice+addIce,existing.snow+addSnow),false);ice-=addIce;snow-=addSnow;written+=addIce+addSnow;}}
            fragments.Remove(f);return written;
        }
        void CreateFragment(List<int> ids)
        {
            // Hard cap queues work rather than discarding frozen mass.
            if(fragments.Count>=rules.maxFragments){foreach(int id in ids)if(supportQueued.Add(id))supportSeeds.Enqueue(id);return;}
            Vector3 pivot=Vector3.zero;foreach(int id in ids)pivot+=Center(id);pivot/=ids.Count;
            var fragment=new FrozenFragment{id=nextFragment++,pivot=pivot,position=pivot};foreach(int id in ids){var v=Get(id);if(v.Total<=0)continue;fragment.cells[id]=v;Set(id,default,true);}
            if(fragment.cells.Count>0)fragments.Add(fragment);
        }
        public float Progress(int region)=>initialByRegion[region]<=0?0:Mathf.Clamp01((float)(removedByRegion[region]/initialByRegion[region]));
        public float CellRemaining(int cell)=>initialByCell[cell]<=0?0:Mathf.Clamp01(1-(float)(removedByCell[cell]/initialByCell[cell]));
        public string Encode(){if(cacheRevision!=revision){cache=VolumeCodec.Encode(edits);cacheRevision=revision;}return cache??VolumeCodec.Encode(edits);}
        public void QueueSavedSupport(){foreach(var change in edits)if(change.Value.snow>MinSnow&&HangingSnow(change.Key))snowAwake.Add(change.Key);foreach(var change in edits)if(change.Value.Total==0&&Initial(change.Key).Total>0)foreach(int n in Neighbors(change.Key))if(Get(n).Total>0&&supportQueued.Add(n))supportSeeds.Enqueue(n);}
        public void ApplyEdits(Dictionary<int,FrozenMass> incoming,int incomingRevision){foreach(var p in edits)if(!incoming.ContainsKey(p.Key)){Mark(p.Key);ZoneChanged(p.Key,Initial(p.Key).Total-p.Value.Total);}foreach(var p in incoming){bool known=edits.TryGetValue(p.Key,out var old);if(known&&old.ice==p.Value.ice&&old.snow==p.Value.snow)continue;Mark(p.Key);if(p.Key>=0&&p.Key<Count)ZoneChanged(p.Key,p.Value.Total-(known?old:Initial(p.Key)).Total);}foreach(var p in edits)edited[p.Key]=false;edits.Clear();foreach(var p in incoming){edits[p.Key]=p.Value;if(p.Key>=0&&p.Key<Count)edited[p.Key]=true;}revision=incomingRevision;System.Array.Clear(bricks,0,bricks.Length);densityCache.Clear();}
        public IEnumerable<Vector3Int> InitialChunks(){if(emptyFixture){foreach(var c in dirty)yield return c;yield break;}for(int z=0;z<NZ;z+=Chunk)for(int x=0;x<NX;x+=Chunk){float lo=100,hi=0;for(int dz=0;dz<=Chunk;dz++)for(int dx=0;dx<=Chunk;dx++){int gx=Mathf.Min(NX-1,x+dx),gz=Mathf.Min(NZ-1,z+dz);float h=tops[gz*NX+gx];lo=Mathf.Min(lo,h);hi=Mathf.Max(hi,h);}int bottom=x==0||z==0||x==NX-Chunk||z==NZ-Chunk?0:Mathf.Max(0,Mathf.FloorToInt(lo/Chunk)-1);for(int y=bottom;y<=Mathf.Min(NY/Chunk-1,Mathf.CeilToInt(hi/Chunk));y++)yield return new Vector3Int(x/Chunk,y,z/Chunk);}}
    }
}
