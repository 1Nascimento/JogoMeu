using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class FrozenLandscape : MonoBehaviour
    {
        public VolumetricLandscape volumetric;
        public void SetAuthority(bool value){if(volumetric!=null)volumetric.authority=value;}
        const int Steps=32,Side=IceLandscape.Columns/4,Depth=IceLandscape.Rows/4;
        sealed class Chunk {public Mesh mesh;public MeshCollider collider;public Vector3[] points,normals;public Color[] colors;public float[] ground,depth,dx,dz,snow,snowDx,snowDz;public bool collisionDirty;public int cx,cz,resolution;}
        readonly List<Chunk> chunks=new List<Chunk>();Mesh surroundings;
        Vector3 viewer;bool hasViewer,lodChanged;float nextLod;int[] lowTriangles,highTriangles;
        float[] displayed;bool[] dirty;Material material;float bank,nextCollision,heatAmount;Vector4 heatSpot;
        public int MeshRevision{get;private set;} public int CollisionRevision{get;private set;}
        public Mesh SurfaceMesh=>volumetric!=null?volumetric.FirstMesh:chunks.Count==0?null:chunks[0].mesh;
        public float DisplayedAt(float x,float z)=>displayed==null?0:IceLandscape.Fraction(displayed,x,z);
        public float DisplayedFraction(int cell)
        {
            int sx=cell%64*8,sz=cell/64*8;float total=0;for(int z=0;z<8;z++)for(int x=0;x<8;x++)total+=displayed[(sz+z)*512+sx+x];return total/64;
        }
        public void SetViewer(Vector3 position){viewer=position;hasViewer=true;}
        static int[] Triangles(int steps)
        {
            var triangles=new int[steps*steps*6];int index=0,stride=steps+1;
            for(int z=0;z<steps;z++)for(int x=0;x<steps;x++){int a=z*stride+x;triangles[index++]=a;triangles[index++]=a+stride;triangles[index++]=a+1;triangles[index++]=a+1;triangles[index++]=a+stride;triangles[index++]=a+stride+1;}return triangles;
        }
        public void Generate(ExpeditionState state,Material shared)
        {
            material=shared;if(state.volume!=null){CreateSurroundings();volumetric=gameObject.AddComponent<VolumetricLandscape>();volumetric.Generate(state,shared);return;}displayed=(float[])state.surface.Clone();dirty=new bool[Side*Depth];bank=state.secondRegion?0:1;lowTriangles=Triangles(32);highTriangles=Triangles(64);
            for(int cz=0;cz<Depth;cz++)for(int cx=0;cx<Side;cx++) {
                var g=new GameObject("Continuous ice mesh "+cx+","+cz);g.transform.SetParent(transform,false);
                var c=new Chunk{cx=cx,cz=cz,collider=g.AddComponent<MeshCollider>(),mesh=new Mesh{name=g.name},resolution=32};c.mesh.MarkDynamic();FillGeometry(c);
                g.AddComponent<MeshFilter>().sharedMesh=c.mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;chunks.Add(c);
            }
            CreateSurroundings();Sync(state,true);
        }
        void FillGeometry(Chunk c)
        {
            int steps=c.resolution,count=(steps+1)*(steps+1);float spacing=12f/steps;
            c.points=new Vector3[count];c.normals=new Vector3[count];c.colors=new Color[count];c.ground=new float[count];c.depth=new float[count];c.dx=new float[count];c.dz=new float[count];c.snow=new float[count];c.snowDx=new float[count];c.snowDz=new float[count];
            for(int z=0;z<=steps;z++)for(int x=0;x<=steps;x++) {
                int i=z*(steps+1)+x;float px=IceLandscape.MinX+c.cx*12+x*spacing,pz=IceLandscape.Front+c.cz*12+z*spacing;
                c.points[i]=new Vector3(px,0,pz);c.ground[i]=IceLandscape.Bedrock(px,pz);c.depth[i]=IceLandscape.InitialDepth(px,pz);
                c.dx[i]=(IceLandscape.InitialDepth(px+.1f,pz)-IceLandscape.InitialDepth(px-.1f,pz))/.2f;c.dz[i]=(IceLandscape.InitialDepth(px,pz+.1f)-IceLandscape.InitialDepth(px,pz-.1f))/.2f;
                c.snow[i]=IceLandscape.RegionSnow(px,pz);c.snowDx[i]=(IceLandscape.RegionSnow(px+.1f,pz)-IceLandscape.RegionSnow(px-.1f,pz))/.2f;c.snowDz[i]=(IceLandscape.RegionSnow(px,pz+.1f)-IceLandscape.RegionSnow(px,pz-.1f))/.2f;
            }
            c.mesh.Clear();c.mesh.vertices=c.points;c.mesh.triangles=steps==64?highTriangles:lowTriangles;
        }
        void UpdateDetail()
        {
            if(!hasViewer||Time.unscaledTime<nextLod)return;
            int selected=-1,wanted=32;float priority=-1;
            for(int i=0;i<chunks.Count;i++) {
                var c=chunks[i];float dx=viewer.x-(IceLandscape.MinX+c.cx*12+6),dz=viewer.z-(IceLandscape.Front+c.cz*12+6),distance=dx*dx+dz*dz;
                int target=distance<(c.resolution==64?31*31:24*24)?64:32;if(target==c.resolution)continue;
                float score=target==64?100000-distance:distance;if(score>priority){priority=score;selected=i;wanted=target;}
            }
            if(selected<0)return;var chunk=chunks[selected];chunk.collider.sharedMesh=null;chunk.resolution=wanted;FillGeometry(chunk);dirty[selected]=true;lodChanged=true;nextLod=Time.unscaledTime+.07f;
        }
        void CreateSurroundings()
        {
            const int nx=121,nz=121+IceLandscape.Rows-IceLandscape.LegacyRows;var points=new Vector3[nx*nz];var colors=new Color[points.Length];var indices=new List<int>();
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){float px=-180+x*3,pz=-90+z*3;points[z*nx+x]=new Vector3(px,IceLandscape.OutsideHeight(px,pz),pz);colors[z*nx+x]=Color.red;}
            for(int z=0;z<nz-1;z++)for(int x=0;x<nx-1;x++){float px=-180+x*3+1.5f,pz=-90+z*3+1.5f;if(IceLandscape.CellAt(px,pz)>=0)continue;int a=z*nx+x;indices.AddRange(new[]{a,a+nx,a+1,a+1,a+nx,a+nx+1});}
            surroundings=new Mesh{name="Physical snow boundary",vertices=points,colors=colors,triangles=indices.ToArray()};surroundings.RecalculateNormals();var g=new GameObject(surroundings.name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=surroundings;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<MeshCollider>().sharedMesh=surroundings;
        }
        void Mark(int id)
        {
            int x=id%512,z=id/512;
            for(int dz=-2;dz<=2;dz++)for(int dx=-2;dx<=2;dx++){int cx=Mathf.Clamp((x+dx)/Steps,0,15),cz=Mathf.Clamp((z+dz)/Steps,0,Depth-1);dirty[cz*Side+cx]=true;}
        }
        public void SetHeat(Vector3 point,float radius,bool active)
        {
            if(volumetric!=null){if(active)heatSpot=new Vector4(point.x,point.y,point.z,radius);heatAmount=Mathf.MoveTowards(heatAmount,active?1:0,Time.deltaTime*7);volumetric.FrozenMaterial.SetVector("_HeatSpot",heatSpot);volumetric.FrozenMaterial.SetFloat("_HeatAmount",heatAmount);return;}
            if(active)heatSpot=new Vector4(point.x,point.y,point.z,radius);heatAmount=Mathf.MoveTowards(heatAmount,active?1:0,Time.deltaTime*7);material.SetVector("_HeatSpot",heatSpot);material.SetFloat("_HeatAmount",heatAmount);
        }
        public void Sync(ExpeditionState state,bool force=false)
        {
            if(volumetric!=null){volumetric.Sync(state,force);MeshRevision=volumetric.MeshRevision;CollisionRevision=volumetric.CollisionRevision;return;}
            if(!force)UpdateDetail();bool changed=force;float blend=force?1:1-Mathf.Exp(-Time.deltaTime*10);
            float old=bank;bank=Mathf.MoveTowards(bank,state.secondRegion?0:1,force?1:Time.deltaTime*1.5f);bool bankChanged=old!=bank;
            if(force){System.Array.Copy(state.surface,displayed,displayed.Length);System.Array.Fill(dirty,true);}
            else for(int i=0;i<displayed.Length;i++) {
                float target=state.surface[i];if(displayed[i]==target&&!force)continue;
                float next=force?target:Mathf.Lerp(displayed[i],target,blend);if(Mathf.Abs(next-target)<.0001f)next=target;
                if(next!=displayed[i]||force){displayed[i]=next;Mark(i);changed=true;}
            }
            for(int chunk=0;chunk<chunks.Count;chunk++) {
                bool bankAffects=bankChanged&&(chunk/Side==7||chunk/Side==8);if(!force&&!dirty[chunk]&&!bankAffects)continue;
                var c=chunks[chunk];
                for(int i=0;i<c.points.Length;i++) {
                    var p=c.points[i];float r=IceLandscape.Fraction(displayed,p.x,p.z),own=c.ground[i]+c.depth[i]*r,barrier=c.ground[i]+c.snow[i]*bank;
                    float gx=c.dx[i]*r+c.depth[i]*(IceLandscape.Fraction(displayed,p.x+.1875f,p.z)-IceLandscape.Fraction(displayed,p.x-.1875f,p.z))/.375f;
                    float gz=c.dz[i]*r+c.depth[i]*(IceLandscape.Fraction(displayed,p.x,p.z+.1875f)-IceLandscape.Fraction(displayed,p.x,p.z-.1875f))/.375f;
                    if(barrier>own){gx=c.snowDx[i]*bank;gz=c.snowDz[i]*bank;}
                    p.y=Mathf.Max(own,barrier);c.points[i]=p;c.normals[i]=new Vector3(-gx,1,-gz).normalized;c.colors[i]=new Color(barrier>own+.01f?1:Mathf.Clamp01(r*c.depth[i]/.06f),0,0,1);
                }
                c.mesh.vertices=c.points;c.mesh.normals=c.normals;c.mesh.colors=c.colors;c.mesh.RecalculateBounds();c.collisionDirty=true;dirty[chunk]=false;changed=true;
            }
            if(changed)MeshRevision++;
            if(force||lodChanged||Time.unscaledTime>=nextCollision){foreach(var c in chunks)if(c.collisionDirty){c.collider.sharedMesh=null;c.collider.sharedMesh=c.mesh;c.collisionDirty=false;}CollisionRevision=MeshRevision;nextCollision=Time.unscaledTime+.12f;lodChanged=false;}
        }
        void OnDestroy(){foreach(var c in chunks)if(c.mesh!=null)Destroy(c.mesh);if(surroundings!=null)Destroy(surroundings);}
    }
}
