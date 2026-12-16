using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed class FrozenLandscape : MonoBehaviour
    {
        Mesh mesh; MeshCollider collision; Vector3[] vertices; Color[] colors;
        float[] previous; float nextVisual,nextCollision; bool colliderDirty;
        public int MeshRevision {get;private set;}
        public int CollisionRevision {get;private set;}
        public Mesh SurfaceMesh=>mesh;
        public void Generate(ExpeditionState state,Material material)
        {
            var xs=new List<float>();var zs=new List<float>();
            for(float x=-140;x<-60;x+=10)xs.Add(x);for(int i=0;i<=80;i++)xs.Add(-60+i*1.5f);for(float x=70;x<=140;x+=10)xs.Add(x);
            for(float z=-72;z<-32;z+=10)zs.Add(z);for(int i=0;i<=66;i++)zs.Add(-32+i*1.5f);for(float z=77;z<=157;z+=10)zs.Add(z);
            vertices=new Vector3[xs.Count*zs.Count];colors=new Color[vertices.Length];
            for(int z=0;z<zs.Count;z++)for(int x=0;x<xs.Count;x++)vertices[z*xs.Count+x]=new Vector3(xs[x],0,zs[z]);
            var triangles=new int[(xs.Count-1)*(zs.Count-1)*6];int cursor=0;
            for(int z=0;z<zs.Count-1;z++)for(int x=0;x<xs.Count-1;x++) {
                int a=z*xs.Count+x,b=a+1,c=a+xs.Count,d=c+1;
                triangles[cursor++]=a;triangles[cursor++]=c;triangles[cursor++]=b;
                triangles[cursor++]=b;triangles[cursor++]=c;triangles[cursor++]=d;
            }
            mesh=new Mesh{name="Continuous glacial landscape"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.triangles=triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;collision=gameObject.AddComponent<MeshCollider>();
            previous=new float[state.ice.Length];for(int i=0;i<previous.Length;i++)previous[i]=-1;
            Sync(state,true);
        }
        static float Peak(float x,float z,float px,float pz,float spread,float height)
        {float d=((x-px)*(x-px)+(z-pz)*(z-pz))/(spread*spread);return height*Mathf.Exp(-d);}
        public void Sync(ExpeditionState state,bool force=false)
        {
            if(!force&&Time.unscaledTime<nextVisual)return;
            nextVisual=Time.unscaledTime+.12f;bool changed=force;
            for(int i=0;i<previous.Length;i++)if(Mathf.Abs(previous[i]-state.ice[i].remaining)>.00001f){changed=true;break;}
            if(changed) {
                for(int i=0;i<previous.Length;i++)previous[i]=state.ice[i].remaining;
                for(int i=0;i<vertices.Length;i++) {
                    var p=vertices[i];float x=Mathf.Clamp(p.x,IceLandscape.MinX,IceLandscape.MaxX),z=Mathf.Clamp(p.z,-32,IceLandscape.Back);
                    float distance=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(x,z));float exterior=Mathf.SmoothStep(0,1,distance/28);
                    float far=3+Peak(p.x,p.z,-90,32,35,73)+Peak(p.x,p.z,91,51,37,84)+Peak(p.x,p.z,4,108,45,68)+Peak(p.x,p.z,-47,114,30,40);
                    far+=Mathf.Abs(Mathf.Sin(p.x*.13f+Mathf.Cos(p.z*.09f))*Mathf.Cos(p.z*.16f))*exterior*7;
                    float thickness=IceLandscape.Thickness(state,x,z);
                    p.y=Mathf.Lerp(IceLandscape.Bedrock(x,z)+thickness,far,exterior);vertices[i]=p;
                    float coverage=Mathf.Max(Mathf.SmoothStep(0,1,thickness/.5f),exterior);
                    if(p.z<-9)coverage=1; // Permanently frozen arrival shelf, outside the melt objective.
                    colors[i]=new Color(coverage,Mathf.Clamp01(p.y/35),0,1);
                }
                mesh.vertices=vertices;mesh.colors=colors;mesh.RecalculateNormals();mesh.RecalculateBounds();MeshRevision++;colliderDirty=true;
            }
            if(colliderDirty&&(force||Time.unscaledTime>=nextCollision)) {
                collision.sharedMesh=null;collision.sharedMesh=mesh;CollisionRevision=MeshRevision;colliderDirty=false;nextCollision=Time.unscaledTime+.3f;
            }
        }
        void OnDestroy() {if(mesh!=null)Destroy(mesh);}
    }
}
