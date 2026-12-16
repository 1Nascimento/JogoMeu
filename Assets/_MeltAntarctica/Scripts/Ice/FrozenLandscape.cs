using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Continuous on arrival; each small patch excavates down to a permanent, empty ground surface.
    public sealed class FrozenLandscape : MonoBehaviour
    {
        const int ChunkCells=8, Resolution=3;
        struct Vertex {public Vector3 point,normal;public int cell,adjacent;public bool bottom;public float ground,depth,slopeX,slopeZ;}
        sealed class Chunk {public Mesh mesh;public MeshCollider collider;public Vertex[] source;public Vector3[] points,normals;public Color[] colors;public bool dirty=true,collisionDirty;}
        readonly List<Chunk> chunks=new List<Chunk>();
        float[] displayed;bool[] dirty;Material material;float bank,nextCollision,heatAmount;Vector4 heatSpot;
        public int MeshRevision {get;private set;}
        public int CollisionRevision {get;private set;}
        public Mesh SurfaceMesh=>chunks.Count==0?null:chunks[0].mesh;
        public float DisplayedFraction(int id)=>displayed[id];
        public void Generate(ExpeditionState state,Material shared)
        {
            material=shared;displayed=new float[state.ice.Length];dirty=new bool[64];bank=state.secondRegion?0:1;
            for(int i=0;i<displayed.Length;i++)displayed[i]=state.ice[i].remaining;
            for(int cz=0;cz<8;cz++)for(int cx=0;cx<8;cx++)CreateChunk(cx,cz);
            CreateSurroundings();Sync(state,true);
        }
        void CreateChunk(int cx,int cz)
        {
            var source=new List<Vertex>();var indices=new List<int>();
            for(int iz=0;iz<ChunkCells;iz++)for(int ix=0;ix<ChunkCells;ix++) {
                int x=cx*ChunkCells+ix,z=cz*ChunkCells+iz,id=z*IceLandscape.Columns+x;Vector3 center=IceLandscape.Center(id);int first=source.Count;
                for(int vz=0;vz<=Resolution;vz++)for(int vx=0;vx<=Resolution;vx++)Add(source,id,-1,false,center.x-1.5f+vx,center.z-1.5f+vz,Vector3.zero);
                for(int vz=0;vz<Resolution;vz++)for(int vx=0;vx<Resolution;vx++) {int a=first+vz*4+vx;indices.AddRange(new[]{a,a+4,a+1,a+1,a+4,a+5});}
                for(int side=0;side<4;side++)for(int segment=0;segment<Resolution;segment++) {
                    Vector3 n=side==0?Vector3.back:side==1?Vector3.right:side==2?Vector3.forward:Vector3.left;
                    int adjacent=side==0?(z>0?id-IceLandscape.Columns:-1):side==1?(x<63?id+1:-1):side==2?(z<63?id+IceLandscape.Columns:-1):(x>0?id-1:-1);
                    float t=segment, u=segment+1;Vector2 a,b;
                    if(side==0){a=new Vector2(center.x-1.5f+u,center.z-1.5f);b=new Vector2(center.x-1.5f+t,center.z-1.5f);}
                    else if(side==1){a=new Vector2(center.x+1.5f,center.z-1.5f+u);b=new Vector2(center.x+1.5f,center.z-1.5f+t);}
                    else if(side==2){a=new Vector2(center.x+1.5f-u,center.z+1.5f);b=new Vector2(center.x+1.5f-t,center.z+1.5f);}
                    else {a=new Vector2(center.x-1.5f,center.z+1.5f-u);b=new Vector2(center.x-1.5f,center.z+1.5f-t);}
                    int q=source.Count;Add(source,id,adjacent,false,a.x,a.y,n);Add(source,id,adjacent,true,a.x,a.y,n);Add(source,id,adjacent,false,b.x,b.y,n);Add(source,id,adjacent,true,b.x,b.y,n);
                    indices.AddRange(new[]{q,q+1,q+2,q+2,q+1,q+3});
                }
            }
            var g=new GameObject("Glacier sector "+cx+","+cz);g.transform.SetParent(transform,false);
            var mesh=new Mesh{name=g.name};mesh.MarkDynamic();mesh.vertices=new Vector3[source.Count];mesh.triangles=indices.ToArray();
            // Add collider before the filter: Unity otherwise tries to cook the temporary zeroed mesh.
            var collider=g.AddComponent<MeshCollider>();g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;
            chunks.Add(new Chunk{mesh=mesh,collider=collider,source=source.ToArray(),points=new Vector3[source.Count],normals=new Vector3[source.Count],colors=new Color[source.Count]});
        }
        static void Add(List<Vertex> list,int id,int adjacent,bool bottom,float x,float z,Vector3 normal)
        {
            float h=IceLandscape.InitialDepth(x,z);
            list.Add(new Vertex{point=new Vector3(x,0,z),cell=id,adjacent=adjacent,bottom=bottom,normal=normal,ground=IceLandscape.Bedrock(x,z),depth=h,
                slopeX=(IceLandscape.InitialDepth(x+.06f,z)-IceLandscape.InitialDepth(x-.06f,z))/.12f,
                slopeZ=(IceLandscape.InitialDepth(x,z+.06f)-IceLandscape.InitialDepth(x,z-.06f))/.12f});
        }
        void CreateSurroundings()
        {
            const int nx=121,nz=111;var points=new Vector3[nx*nz];var colors=new Color[points.Length];var indices=new List<int>();
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){float px=-180+x*3,pz=-60+z*3;points[z*nx+x]=new Vector3(px,IceLandscape.OutsideHeight(px,pz),pz);colors[z*nx+x]=Color.red;}
            for(int z=0;z<nz-1;z++)for(int x=0;x<nx-1;x++) {
                float px=-180+x*3+1.5f,pz=-60+z*3+1.5f;if(IceLandscape.CellAt(px,pz)>=0)continue;
                int a=z*nx+x;indices.AddRange(new[]{a,a+nx,a+1,a+1,a+nx,a+nx+1});
            }
            var mesh=new Mesh{name="Visible perimeter snow walls and distant ranges",vertices=points,colors=colors,triangles=indices.ToArray()};mesh.RecalculateNormals();
            var g=new GameObject(mesh.name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        void Mark(int id)
        {
            int x=id%64,z=id/64;
            dirty[(z/8)*8+x/8]=true;
            if(x>0)dirty[(z/8)*8+(x-1)/8]=true;if(x<63)dirty[(z/8)*8+(x+1)/8]=true;
            if(z>0)dirty[((z-1)/8)*8+x/8]=true;if(z<63)dirty[((z+1)/8)*8+x/8]=true;
        }
        public void SetHeat(Vector3 point,float radius,bool active)
        {
            if(active)heatSpot=new Vector4(point.x,point.y,point.z,radius);heatAmount=Mathf.MoveTowards(heatAmount,active?1:0,Time.deltaTime*7);
            material.SetVector("_HeatSpot",heatSpot);material.SetFloat("_HeatAmount",heatAmount);
        }
        public void Sync(ExpeditionState state,bool force=false)
        {
            bool changed=force;float blend=force?1:1-Mathf.Exp(-Time.deltaTime*14);
            float oldBank=bank;bank=Mathf.MoveTowards(bank,state.secondRegion?0:1,force?1:Time.deltaTime*1.5f);
            bool bankChanged=oldBank!=bank;
            for(int i=0;i<displayed.Length;i++) {
                float target=state.ice[i].remaining;
                if(displayed[i]==target&&!force)continue;
                float next=force?target:Mathf.Lerp(displayed[i],target,blend);
                if(Mathf.Abs(next-target)<.0001f)next=target;
                if(next!=displayed[i]||force){displayed[i]=next;Mark(i);changed=true;}
            }
            for(int i=0;i<chunks.Count;i++) {
                var c=chunks[i];bool bankAffects=bankChanged&&(i/8==3||i/8==4);if(!force&&!dirty[i]&&!bankAffects)continue;
                for(int v=0;v<c.source.Length;v++) {
                    var s=c.source[v];float r=displayed[s.cell], own=s.ground+s.depth*r;
                    if(s.bottom){float other=s.adjacent<0?IceLandscape.OutsideHeight(s.point.x,s.point.z):s.ground+s.depth*displayed[s.adjacent];own=Mathf.Min(own,other);}
                    float barrier=s.ground+IceLandscape.RegionSnow(s.point.x,s.point.z)*bank;
                    var p=s.point;p.y=Mathf.Max(own,barrier);c.points[v]=p;
                    c.normals[v]=s.normal==Vector3.zero?new Vector3(-s.slopeX*r,1,-s.slopeZ*r).normalized:s.normal;
                    if(s.normal==Vector3.zero&&barrier>own)c.normals[v]=new Vector3(-(IceLandscape.RegionSnow(s.point.x+.06f,s.point.z)-IceLandscape.RegionSnow(s.point.x-.06f,s.point.z))*bank/.12f,1,-(IceLandscape.RegionSnow(s.point.x,s.point.z+.06f)-IceLandscape.RegionSnow(s.point.x,s.point.z-.06f))*bank/.12f).normalized;
                    float coverage=p.y>own+.02f?1:Mathf.Clamp01(r*s.depth/.1f);c.colors[v]=new Color(coverage,0,0,1);
                }
                c.mesh.vertices=c.points;c.mesh.normals=c.normals;c.mesh.colors=c.colors;c.mesh.RecalculateBounds();c.collisionDirty=true;dirty[i]=false;changed=true;
            }
            if(changed)MeshRevision++;
            if(force||Time.unscaledTime>=nextCollision) {
                foreach(var c in chunks)if(c.collisionDirty){c.collider.sharedMesh=null;c.collider.sharedMesh=c.mesh;c.collisionDirty=false;}
                CollisionRevision=MeshRevision;nextCollision=Time.unscaledTime+.1f;
            }
        }
        void OnDestroy(){foreach(var c in chunks)if(c.mesh!=null)Destroy(c.mesh);}
    }
}
