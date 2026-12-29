using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Shared continuous field; refine only edited surfaces. Simulation/save keep their 1 m cells.
    public static class VolumeSurfaceNets
    {
        const int FairingPasses=3;const float FairingLimit=.3f;
        const float Iso=.5f;
        static readonly Vector3Int[] Corners={new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,0,1),new Vector3Int(0,0,1),new Vector3Int(0,1,0),new Vector3Int(1,1,0),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
        static readonly int[,] Edges={{0,1},{1,2},{2,3},{3,0},{4,5},{5,6},{6,7},{7,4},{0,4},{1,5},{2,6},{3,7}};
        internal struct Quad {public int a,b,c,d;public bool owned;}
        internal sealed class Workspace
        {
            public FrozenMass[] masses;public float[] raw,reference,delta,support,passX,passY,density;public byte[] patches;public int[] cellVertex,remap;public Vector3[] next,normals;public readonly float[] cornerDensity=new float[8];
            public readonly List<Vector3> positions=new List<Vector3>(),original=new List<Vector3>(),vertices=new List<Vector3>(),outputNormals=new List<Vector3>(),coordinates=new List<Vector3>();
            public readonly List<Vector2> coverage=new List<Vector2>(),layer=new List<Vector2>();public readonly List<Quad> quads=new List<Quad>();public readonly List<List<int>> neighbors=new List<List<int>>();public readonly List<Color> colors=new List<Color>();public readonly List<int> indices=new List<int>();
            public readonly Dictionary<ulong,int> refinedEdges=new Dictionary<ulong,int>();
            public void Clear(){refinedEdges.Clear();positions.Clear();original.Clear();vertices.Clear();outputNormals.Clear();coordinates.Clear();quads.Clear();coverage.Clear();layer.Clear();colors.Clear();indices.Clear();}
        }
        // A chunk mesh is built in three steps: Prepare reads every mass it needs on the main thread, Compute does
        // all the surface work on any thread (it touches only that copy and the world's read-only terrain arrays),
        // and Apply uploads the result to a Mesh on the main thread. The landscape runs Compute on worker threads
        // so the area being melted is refreshed every frame without stalling the game.
        public sealed class Job
        {
            internal Workspace work;internal VolumeWorld world;internal Vector3Int start,origin,low,cacheLow;internal int detail,halo,sx,sy,sz,cx,cy,cz,nx,ny,nz,rx,ry,rz,mx,my,mz;internal bool fragment;internal Vector3 offset;
            public Vector3Int chunk;public volatile bool done;public Exception error;
        }
        static readonly Stack<Workspace> pool=new Stack<Workspace>();
        static T[] Buffer<T>(ref T[] data,int count){if(data==null||data.Length<count){int capacity=256;while(capacity<count)capacity*=2;data=new T[capacity];}return data;}

        public static Mesh Build(VolumeWorld world,Vector3Int start,int sx,int sy,int sz,Func<int,FrozenMass> fetch,Vector3 offset,Mesh destination=null)
        {
            var job=Prepare(world,start,sx,sy,sz,fetch,offset);Compute(job);return Apply(job,destination);
        }
        public static Job Prepare(VolumeWorld world,Vector3Int start,int sx,int sy,int sz,Func<int,FrozenMass> fetch,Vector3 offset,bool fill=true)
        {
            int Detail=2,Halo=Detail==3?8:5;float Step=1f/Detail;
            var job=new Job{detail=Detail,halo=Halo,work=pool.Count>0?pool.Pop():new Workspace(),world=world,start=start,sx=sx,sy=sy,sz=sz,fragment=fetch!=null,offset=offset};job.work.Clear();
            fetch=fetch??world.Get;
            job.origin=start*Detail-Vector3Int.one*Halo;
            job.cx=sx*Detail+Halo*2;job.cy=sy*Detail+Halo*2;job.cz=sz*Detail+Halo*2;job.nx=job.cx+1;job.ny=job.cy+1;job.nz=job.cz+1;
            // Separable monotone cubic reconstruction, without ringing. A halo
            // contains the same global samples on either side of a chunk seam.
            var origin=job.origin;job.low=new Vector3Int(Mathf.FloorToInt(origin.x*Step)-1,Mathf.FloorToInt(origin.y*Step)-1,Mathf.FloorToInt(origin.z*Step)-1);
            job.rx=Mathf.FloorToInt((origin.x+job.cx)*Step)-job.low.x+3;job.ry=Mathf.FloorToInt((origin.y+job.cy)*Step)-job.low.y+3;job.rz=Mathf.FloorToInt((origin.z+job.cz)*Step)-job.low.z+3;
            // Every mass the chunk needs, read once, with a margin for the per-vertex material lookups.
            job.cacheLow=job.low-Vector3Int.one*Margin;job.mx=job.rx+2*Margin;job.my=job.ry+2*Margin;job.mz=job.rz+2*Margin;
            var masses=Buffer(ref job.work.masses,job.mx*job.my*job.mz);var c=job.cacheLow;
            if(!job.fragment){if(fill)world.FillMasses(c,job.mx,job.my,job.mz,masses);}
            else for(int z=0;z<job.mz;z++)for(int y=0;y<job.my;y++)for(int x=0;x<job.mx;x++){int gx=c.x+x,gy=c.y+y,gz=c.z+z;masses[(z*job.my+y)*job.mx+x]=VolumeWorld.Valid(gx,gy,gz)?fetch(VolumeWorld.Id(gx,gy,gz)):default;}
            return job;
        }
        // Reads the world into a job prepared with fill=false. Safe to run for many jobs in parallel while the world
        // is not being changed.
        public static void Fill(Job job){if(!job.fragment)job.world.FillMasses(job.cacheLow,job.mx,job.my,job.mz,job.work.masses);}
        const int Margin=3;
        public static Job Compute(Job job)
        {
            try{
            int Detail=job.detail,Halo=job.halo;float Step=1f/Detail;
            var work=job.work;var world=job.world;bool fragment=job.fragment;Vector3 offset=job.offset;int sx=job.sx,sy=job.sy,sz=job.sz;
            Vector3Int origin=job.origin,low=job.low,cacheLow=job.cacheLow;int cx=job.cx,cy=job.cy,cz=job.cz,nx=job.nx,ny=job.ny,nz=job.nz,rx=job.rx,ry=job.ry,rz=job.rz,mx=job.mx,my=job.my,mz=job.mz;
            int Node(int x,int y,int z)=>(z*ny+y)*nx+x;
            int Cell(int x,int y,int z)=>(z*cy+y)*cx+x;
            Vector3 Position(int x,int y,int z)=>new Vector3(IceLandscape.MinX+.5f+(origin.x+x)*Step,.5f+(origin.y+y)*Step,IceLandscape.Front+.5f+(origin.z+z)*Step);
            var masses=work.masses;
            FrozenMass Cached(int id){var g=VolumeWorld.Grid(id);int x=g.x-cacheLow.x,y=g.y-cacheLow.y,z=g.z-cacheLow.z;return x>=0&&y>=0&&z>=0&&x<mx&&y<my&&z<mz?masses[(z*my+y)*mx+x]:default;}
            Func<int,FrozenMass> fetch=Cached;
            var raw=Buffer(ref work.raw,rx*ry*rz);
            var support=Buffer(ref work.support,rx*ry*rz);
            var reference=Buffer(ref work.reference,rx*ry*rz);var delta=Buffer(ref work.delta,rx*ry*rz);bool deformed=false;float minimum=1,maximum=0;
            for(int z=0;z<rz;z++)for(int y=0;y<ry;y++)for(int x=0;x<rx;x++){
                var p=low+new Vector3Int(x,y,z);
                var m=masses[((z+Margin)*my+y+Margin)*mx+x+Margin];
                // Below the grid is bedrock, not an air layer. Keep the bottom sample continuous into rock.
                if(!fragment&&p.y<0&&-low.y<ry&&VolumeWorld.Valid(p.x,0,p.z)){p.y=0;m=masses[((z+Margin)*my-low.y+Margin)*mx+x+Margin];}
                int node=(z*ry+y)*rx+x;bool valid=VolumeWorld.Valid(p.x,p.y,p.z);int id=valid?VolumeWorld.Id(p.x,p.y,p.z):-1;
                float actual=valid?(fragment?VolumeWorld.Density(m):world.NodeDensity(id,m)):0;
                // A detached piece is material in otherwise empty space, just like a loose deposit.
                // Its reference is air, not its current mass: it needs the same refinement as the terrain.
                reference[node]=fragment?0:world.ReferenceDensity(id);delta[node]=actual-reference[node];deformed|=Mathf.Abs(delta[node])>.0000001f;
                raw[node]=actual;support[node]=m.Total>.000001f?1:0;minimum=Mathf.Min(minimum,actual);maximum=Mathf.Max(maximum,actual);
            }
            if(!deformed&&(minimum>=Iso||maximum<Iso)){job.done=true;return job;}
            int Mod(int n)=>(n%Detail+Detail)%Detail;int FloorGrid(int n)=>(n-Mod(n))/Detail;
            bool rounded=deformed;
            var density=Buffer(ref work.density,nx*ny*nz);
            // Eight half-grid nodes and many projected vertices share a coarse patch. Cache whether it
            // actually contains an edit and whether it needs the thin-material safeguard, once per patch.
            const byte Ready=1,Changed=2,Thin=4;
            var patches=Buffer(ref work.patches,rx*ry*rz);if(rounded)Array.Clear(patches,0,rx*ry*rz);
            byte Patch(int block){
                byte flags=patches[block];if((flags&Ready)!=0)return flags;
                int count=0;bool changed=false;int plane=rx*ry;
                for(int z=0;z<4;z++)for(int y=0;y<4;y++){
                    int b=block+z*plane+y*rx;
                    for(int x=0;x<4;x++){int i=b+x;changed|=delta[i]!=0;if(support[i]>0)count++;}
                }
                flags=(byte)(Ready|(changed?Changed:0)|(count<6?Thin:0));patches[block]=flags;return flags;
            }
            void Reconstruct(float[] source,float[] target){
            var passX=Buffer(ref work.passX,nx*ry*rz);
            for(int x=0;x<nx;x++){
                int g=origin.x+x,b=FloorGrid(g)-low.x;float t=Mod(g)/(float)Detail;
                for(int z=0;z<rz;z++)for(int y=0;y<ry;y++){int i=(z*ry+y)*rx+b;passX[(z*ry+y)*nx+x]=VolumeWorld.Cubic(source[i-1],source[i],source[i+1],source[i+2],t);}
            }
            var passY=Buffer(ref work.passY,nx*ny*rz);
            for(int y=0;y<ny;y++){
                int g=origin.y+y,b=FloorGrid(g)-low.y;float t=Mod(g)/(float)Detail;
                for(int z=0;z<rz;z++)for(int x=0;x<nx;x++){int i=(z*ry+b)*nx+x;passY[(z*ny+y)*nx+x]=VolumeWorld.Cubic(passX[i-nx],passX[i],passX[i+nx],passX[i+2*nx],t);}
            }
            for(int z=0;z<nz;z++){
                int g=origin.z+z,b=FloorGrid(g)-low.z;float t=Mod(g)/(float)Detail;
                for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int i=(b*ny+y)*nx+x,stride=nx*ny;target[Node(x,y,z)]=VolumeWorld.Cubic(passY[i-stride],passY[i],passY[i+stride],passY[i+2*stride],t);}
            }
            }
            if(rounded&&(fragment||world.emptyFixture))Array.Clear(density,0,nx*ny*nz);else Reconstruct(rounded?reference:raw,density);
            // The raw cubic is only needed around very thin deposits; everywhere else the reference
            // plus the radial edit is the original result. Do not reconstruct a second entire lattice.
            if(rounded)for(int z=0;z<nz;z++){
                int gz=origin.z+z,bz=FloorGrid(gz)-low.z-1,pz=Mod(gz);
                for(int y=0;y<ny;y++){
                    int gy=origin.y+y,by=FloorGrid(gy)-low.y-1,py=Mod(gy),row=(bz*ry+by)*rx;
                    for(int x=0;x<nx;x++){
                        int gx=origin.x+x,px=Mod(gx),block=row+FloorGrid(gx)-low.x-1;
                        byte flags=Patch(block);if((flags&Changed)==0)continue;
                        int n=Node(x,y,z),phase=px+py*Detail+pz*Detail*Detail;
                        float filtered=density[n]+MeltSurfaceField.GridDelta(delta,block,rx,ry,phase,Detail);
                        if((flags&Thin)!=0)filtered=Mathf.Max(MeltSurfaceField.CubicPatch(raw,block,rx,ry,px*Step,py*Step,pz*Step),filtered);
                        density[n]=Mathf.Clamp01(filtered);
                    }
                }
            }
            var positions=work.positions;var original=work.original;
            var cellVertex=Buffer(ref work.cellVertex,cx*cy*cz);Array.Fill(cellVertex,-1,0,cx*cy*cz);var cornerDensity=work.cornerDensity;
            int sy1=nx,sz1=nx*ny;int[] cornerOffset={0,1,1+sz1,sz1,sy1,1+sy1,1+sy1+sz1,sy1+sz1};
            for(int z=0;z<cz;z++)for(int y=0;y<cy;y++){int row=Node(0,y,z);for(int x=0;x<cx;x++){
                int baseNode=row+x;bool solid=false,empty=false;
                for(int k=0;k<8;k++){float d=density[baseNode+cornerOffset[k]];cornerDensity[k]=d;if(d>=Iso)solid=true;else empty=true;}
                if(!solid||!empty)continue;
                Vector3 sum=Vector3.zero;int count=0;
                for(int e=0;e<12;e++){int a=Edges[e,0],b=Edges[e,1];float da=cornerDensity[a],db=cornerDensity[b];if((da>=Iso)==(db>=Iso))continue;sum+=Vector3.Lerp((Vector3)Corners[a],(Vector3)Corners[b],(Iso-da)/(db-da));count++;}
                Vector3 p=Position(x,y,z)+sum*(Step/count);cellVertex[Cell(x,y,z)]=positions.Count;positions.Add(p);original.Add(p);
            }}
            if(positions.Count==0){job.done=true;return job;}
            var quads=work.quads;var neighbors=work.neighbors;
            for(int i=0;i<positions.Count;i++){if(i>=neighbors.Count)neighbors.Add(new List<int>(6));else neighbors[i].Clear();}
            void Link(int a,int b){if(!neighbors[a].Contains(b))neighbors[a].Add(b);if(!neighbors[b].Contains(a))neighbors[b].Add(a);}
            bool hasOwnedFaces=false;
            void Face(int a,int b,int c,int d,bool positive,bool owned){
                if(a<0||b<0||c<0||d<0)return;if(!positive){int swap=b;b=d;d=swap;}
                hasOwnedFaces|=owned;
                quads.Add(new Quad{a=a,b=b,c=c,d=d,owned=owned});Link(a,b);Link(b,c);Link(c,d);Link(d,a);
            }
            for(int z=1;z<cz;z++)for(int y=1;y<cy;y++)for(int x=1;x<cx;x++){
                bool positive=density[Node(x,y,z)]>=Iso;
                bool owned=x>=Halo&&x<Halo+sx*Detail&&y>=Halo&&y<Halo+sy*Detail&&z>=Halo&&z<Halo+sz*Detail;
                if(positive!=(density[Node(x+1,y,z)]>=Iso))Face(cellVertex[Cell(x,y-1,z-1)],cellVertex[Cell(x,y,z-1)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x,y-1,z)],positive,owned);
                if(positive!=(density[Node(x,y+1,z)]>=Iso))Face(cellVertex[Cell(x-1,y,z-1)],cellVertex[Cell(x-1,y,z)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x,y,z-1)],positive,owned);
                if(positive!=(density[Node(x,y,z+1)]>=Iso))Face(cellVertex[Cell(x-1,y-1,z)],cellVertex[Cell(x,y-1,z)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x-1,y,z)],positive,owned);
            }
            // The dirty margin also includes chunks whose halo sees the surface but whose own volume is empty.
            // Their output is empty, so there is nothing to fair, project, shade or upload.
            if(!hasOwnedFaces){job.done=true;return job;}
            // Bounded fairing rounds cuts without moving a vertex more than 30 cm: three passes so a melted bowl
            // reads as worn snow and ice, not the half-metre steps and corners of the grid.
            // Halo includes all dependencies, including normal accumulation.
            Vector3 basis=Position(0,0,0);
            float Field(Vector3 p){
                var q=(p-basis)/Step;int x=Mathf.Clamp(Mathf.FloorToInt(q.x),0,nx-2),y=Mathf.Clamp(Mathf.FloorToInt(q.y),0,ny-2),z=Mathf.Clamp(Mathf.FloorToInt(q.z),0,nz-2);
                float tx=Mathf.Clamp01(q.x-x),ty=Mathf.Clamp01(q.y-y),tz=Mathf.Clamp01(q.z-z);
                return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(density[Node(x,y,z)],density[Node(x+1,y,z)],tx),Mathf.Lerp(density[Node(x,y+1,z)],density[Node(x+1,y+1,z)],tx),ty),Mathf.Lerp(Mathf.Lerp(density[Node(x,y,z+1)],density[Node(x+1,y,z+1)],tx),Mathf.Lerp(density[Node(x,y+1,z+1)],density[Node(x+1,y+1,z+1)],tx),ty),tz);
            }
            int ContinuousPatch(Vector3 p,out float tx,out float ty,out float tz){
                float fx=p.x-IceLandscape.MinX-.5f,fy=p.y-.5f,fz=p.z-IceLandscape.Front-.5f;
                int x=Mathf.FloorToInt(fx),y=Mathf.FloorToInt(fy),z=Mathf.FloorToInt(fz);tx=fx-x;ty=fy-y;tz=fz-z;
                int bx=Mathf.Clamp(x-low.x-1,0,rx-4),by=Mathf.Clamp(y-low.y-1,0,ry-4),bz=Mathf.Clamp(z-low.z-1,0,rz-4);
                return (bz*ry+by)*rx+bx;
            }
            float Continuous(Vector3 p,out bool affected,bool onlyAffected=false){
                int block=ContinuousPatch(p,out float tx,out float ty,out float tz);byte flags=Patch(block);
                float change=(flags&Changed)==0?0:MeltSurfaceField.Delta(delta,block,rx,ry,tx,ty,tz);affected=Mathf.Abs(change)>.0000001f;
                if(onlyAffected&&!affected)return 0;
                float value=MeltSurfaceField.CubicPatch(reference,block,rx,ry,tx,ty,tz)+change;
                if((flags&Thin)!=0&&(flags&Changed)!=0)value=Mathf.Max(MeltSurfaceField.CubicPatch(raw,block,rx,ry,tx,ty,tz),value);
                return Mathf.Clamp01(value);
            }
            bool Affected(Vector3 p){int block=ContinuousPatch(p,out float tx,out float ty,out float tz);return (Patch(block)&Changed)!=0&&Mathf.Abs(MeltSurfaceField.Delta(delta,block,rx,ry,tx,ty,tz))>.0000001f;}
            // The fairing projection only used the edit flag from Continuous, not the reconstructed value.
            Vector3 Project(Vector3 p){if(!Affected(p))return p;for(int k=0;k<3;k++){
                const float e=.08f;Vector3 g=new Vector3(Field(p+Vector3.right*e)-Field(p-Vector3.right*e),Field(p+Vector3.up*e)-Field(p-Vector3.up*e),Field(p+Vector3.forward*e)-Field(p-Vector3.forward*e))/(2*e);
                if(g.sqrMagnitude<.0000001f)break;p-=Vector3.ClampMagnitude(g*((Field(p)-Iso)/g.sqrMagnitude),.15f);
            }return p;}
            for(int pass=0;pass<FairingPasses;pass++){
                var next=Buffer(ref work.next,positions.Count);
                for(int i=0;i<positions.Count;i++){
                    Vector3 average=Vector3.zero;foreach(int n in neighbors[i])average+=positions[n];
                    Vector3 p=neighbors[i].Count==0?positions[i]:Vector3.Lerp(positions[i],average/neighbors[i].Count,.5f);
                    var bounded=original[i]+Vector3.ClampMagnitude(p-original[i],FairingLimit);next[i]=rounded?Project(bounded):bounded;
                }
                for(int i=0;i<positions.Count;i++)positions[i]=next[i];
            }
            var normals=Buffer(ref work.normals,positions.Count);Array.Clear(normals,0,positions.Count);
            void Accumulate(int a,int b,int c){Vector3 n=Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
            foreach(var q in quads){Accumulate(q.a,q.b,q.c);Accumulate(q.a,q.c,q.d);}
            // Shade from the smooth density field rather than from the faceted triangles: face normals of a
            // surface-nets mesh pick up every half-cell kink and showed as ripples and dark creases in the light.
            float D(int x,int y,int z)=>density[Node(Mathf.Clamp(x,0,nx-1),Mathf.Clamp(y,0,ny-1),Mathf.Clamp(z,0,nz-1))];
            Vector3 NodeGradient(int x,int y,int z)=>new Vector3(D(x+1,y,z)-D(x-1,y,z),D(x,y+1,z)-D(x,y-1,z),D(x,y,z+1)-D(x,y,z-1));
            for(int i=0;i<positions.Count;i++){
                Vector3 g=(positions[i]-basis)/Step;int x=Mathf.Clamp(Mathf.FloorToInt(g.x),0,nx-2),y=Mathf.Clamp(Mathf.FloorToInt(g.y),0,ny-2),z=Mathf.Clamp(Mathf.FloorToInt(g.z),0,nz-2);
                float tx=Mathf.Clamp01(g.x-x),ty=Mathf.Clamp01(g.y-y),tz=Mathf.Clamp01(g.z-z);Vector3 sum=Vector3.zero;
                for(int k=0;k<8;k++){var c=Corners[k];float w=(c.x==0?1-tx:tx)*(c.y==0?1-ty:ty)*(c.z==0?1-tz:tz);sum+=NodeGradient(x+c.x,y+c.y,z+c.z)*w;}
                Vector3 face=normals[i].normalized,smooth=-sum;
                // Keep the field normal where it agrees with the geometry; fall back to the face normal on thin edges.
                if(smooth.sqrMagnitude>1e-8f&&Vector3.Dot(smooth.normalized,face)>.2f)normals[i]=Vector3.Slerp(face,smooth.normalized,.8f);
            }
            if(rounded)for(int i=0;i<positions.Count;i++){
                var p=positions[i];float value=Continuous(p,out bool changed,true);if(!changed)continue;var n=normals[i].normalized;
                float slope=(Continuous(p+n*.08f,out _)-Continuous(p-n*.08f,out _))/.16f;
                if(Mathf.Abs(slope)>.00001f)positions[i]=p-n*Mathf.Clamp((value-Iso)/slope,-.08f,.08f);
            }
            var vertices=work.vertices;var outputNormals=work.outputNormals;var coordinates=work.coordinates;var colors=work.colors;var indices=work.indices;
            var remap=Buffer(ref work.remap,positions.Count);Array.Fill(remap,-1,0,positions.Count);
            Func<int,FrozenMass> materialFetch=fetch;
            int OutputVertex(Vector3 p,Vector3 n){
                int output=vertices.Count;vertices.Add(p-offset);coordinates.Add(p);outputNormals.Add(n);
                var mass=world.SampleMass(p,materialFetch);colors.Add(new Color(1,Mathf.Clamp01(mass.snow/Mathf.Max(.00001f,mass.Total)),0,1));
                float snow=world.SurfaceSnowFraction(p,n,materialFetch);if(snow<1)snow=Mathf.Max(snow,world.SurfaceSnowCoverage(p,n,materialFetch));
                work.coverage.Add(new Vector2(snow,1));work.layer.Add(new Vector2(world.SnowLine(p),1));return output;
            }
            int Vertex(int i){if(remap[i]<0)remap[i]=OutputVertex(positions[i],normals[i].normalized);return remap[i];}
            int Midpoint(int a,int b){
                ulong key=((ulong)(uint)Mathf.Min(a,b)<<32)|(uint)Mathf.Max(a,b);if(work.refinedEdges.TryGetValue(key,out int found))return found;
                Vector3 p=(positions[a]+positions[b])*.5f,n=(normals[a]+normals[b]).normalized;
                float value=Continuous(p,out bool changed,true);
                if(changed){
                    float slope=(Continuous(p+n*.08f,out _)-Continuous(p-n*.08f,out _))/.16f;
                    if(Mathf.Abs(slope)>.00001f)p-=n*Mathf.Clamp((value-Iso)/slope,-.08f,.08f);
                }
                int index=OutputVertex(p,n);work.refinedEdges[key]=index;return index;
            }
            void Emit(int a,int b,int c){if(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).sqrMagnitude<1e-12f)return;indices.Add(a);indices.Add(b);indices.Add(c);}
            void Triangle(int a,int b,int c){
                if(Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]).sqrMagnitude<1e-12f)return;
                int va=Vertex(a),vb=Vertex(b),vc=Vertex(c);
                if(!rounded){Emit(va,vb,vc);return;}
                int ab=Midpoint(a,b),bc=Midpoint(b,c),ca=Midpoint(c,a);
                Emit(va,ab,ca);Emit(ab,vb,bc);Emit(ca,bc,vc);Emit(ab,bc,ca);
            }
            foreach(var q in quads)if(q.owned){Triangle(q.a,q.b,q.c);Triangle(q.a,q.c,q.d);}
            }catch(Exception e){job.error=e;}
            job.done=true;return job;
        }
        public static Mesh Apply(Job job,Mesh destination=null)
        {
            var work=job.work;
            try{
                if(job.error!=null)throw new Exception("Surface mesh build failed",job.error);
                var mesh=destination??new Mesh{name="Rounded continuous frozen surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};if(destination!=null)mesh.Clear();
                mesh.SetVertices(work.vertices);mesh.SetNormals(work.outputNormals);mesh.SetUVs(0,work.coordinates);mesh.SetUVs(1,work.coverage);mesh.SetUVs(2,work.layer);mesh.SetColors(work.colors);mesh.SetTriangles(work.indices,0);mesh.RecalculateBounds();return mesh;
            }finally{work.Clear();job.work=null;pool.Push(work);}
        }
    }
}
