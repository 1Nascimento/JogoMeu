using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Original runtime meshes and tiled surface artwork, shared by all instances.
    public static class VisualStyle
    {
        static Mesh rounded;
        static readonly Dictionary<int,Texture2D> textures=new Dictionary<int,Texture2D>();
        public static Mesh RoundedBox()
        {
            if(rounded!=null)return rounded;
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            float[] q={-.5f,-.38f,0,.38f,.5f};
            Vector3[] normals={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var n in normals){Vector3 u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.Cross(Vector3.up,n),w=Vector3.Cross(n,u);int start=v.Count;
                for(int y=0;y<5;y++)for(int x=0;x<5;x++){Vector3 a=n*.5f+u*q[x]+w*q[y],b=new Vector3(Mathf.Clamp(a.x,-.38f,.38f),Mathf.Clamp(a.y,-.38f,.38f),Mathf.Clamp(a.z,-.38f,.38f));v.Add(b+(a-b).normalized*.12f);uv.Add(new Vector2(x/4f,y/4f));}
                for(int y=0;y<4;y++)for(int x=0;x<4;x++){int a=start+y*5+x;triangles.AddRange(new[]{a,a+1,a+5,a+1,a+6,a+5});}
            }
            rounded=new Mesh{name="Bevelled industrial shell"};rounded.SetVertices(v);rounded.SetUVs(0,uv);rounded.SetTriangles(triangles,0);rounded.RecalculateNormals();rounded.RecalculateBounds();return rounded;
        }
        public static Texture2D Texture(int kind)
        {
            if(textures.TryGetValue(kind,out var texture))return texture;
            const int size=128;texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Original surface artwork "+kind,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var pixels=new Color[size*size];var rng=new System.Random(2087+kind);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float noise=(float)rng.NextDouble(),value=.88f+noise*.12f;
                if(kind==0){ // powder coating with fine stipple and brushed grain
                    value=.83f+noise*.12f+.05f*Mathf.Sin(y*1.8f);
                }else if(kind==1){ // steel tread plates and recessed panel seams
                    float dx=(x+y)%32,dy=(x-y+256)%32;
                    value=(dx<3&&dy<20||dy<3&&dx<20)?.82f:.48f+noise*.08f;
                    if(x<2||y<2)value=.22f;
                }else if(kind==2){ // original terminal interface: scan lines, scope and status bars
                    value=.12f+noise*.035f;
                    if(x>9&&x<118&&y>102&&y<112)value=.8f;
                    if(x>10&&x<50&&y>18&&y<88&&x%10<2)value=.35f;
                    if(x>62&&x<114&&y>20&&y<90&&Mathf.Abs(y-(50+18*Mathf.Sin(x*.19f)))<2)value=.95f;
                    if(y%16==0||x%16==0)value+=.07f;
                    if(x>9&&x<118&&y>5&&y<10)value=.65f;
                }else { // rubber grip ribs
                    value=.65f+noise*.1f;if(y%12<4)value=.32f;
                }
                pixels[y*size+x]=new Color(value,value,value,1);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);textures[kind]=texture;return texture;
        }
        public static void Finish(Material m,int kind)
        {
            m.SetTexture("_BaseMap",Texture(kind));
            if(kind==2){m.EnableKeyword("_EMISSION");m.SetTexture("_EmissionMap",Texture(2));m.SetColor("_EmissionColor",m.color*.55f);}
            if(kind==1){m.SetFloat("_Metallic",.65f);m.SetTextureScale("_BaseMap",new Vector2(24,18));}
        }
        public static GameObject Shell(BetaWorld w,string name,Vector3 pos,float length,float radius,Material material,Transform parent)
        {
            const int segments=40;float[] z={-.5f,-.47f,-.35f,.25f,.43f,.5f},r={.62f,.9f,1,1,.85f,.6f};
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int j=0;j<z.Length;j++)for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;v.Add(new Vector3(Mathf.Cos(a)*radius*r[j],Mathf.Sin(a)*radius*r[j],z[j]*length));uv.Add(new Vector2(i/(float)segments,j/(float)(z.Length-1)));}
            for(int j=0;j<z.Length-1;j++)for(int i=0;i<segments;i++){int a=j*(segments+1)+i;t.AddRange(new[]{a,a+1,a+segments+1,a+1,a+segments+2,a+segments+1});}
            // End caps, separate flat normals.
            for(int end=0;end<2;end++){int start=v.Count;float zz=z[end==0?0:z.Length-1]*length,rr=radius*r[end==0?0:r.Length-1];v.Add(new Vector3(0,0,zz));uv.Add(Vector2.one*.5f);for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;v.Add(new Vector3(Mathf.Cos(a)*rr,Mathf.Sin(a)*rr,zz));uv.Add(new Vector2(.5f+Mathf.Cos(a)*.5f,.5f+Mathf.Sin(a)*.5f));}for(int i=0;i<segments;i++)t.AddRange(end==0?new[]{start,start+i+2,start+i+1}:new[]{start,start+i+1,start+i+2});}
            var mesh=new Mesh{name=name+" sculpted mesh"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<OwnedVisualMesh>();return g;
        }
    }
    public sealed class OwnedVisualMesh:MonoBehaviour {void OnDestroy(){var f=GetComponent<MeshFilter>();if(f!=null&&f.sharedMesh!=null)Destroy(f.sharedMesh);}}
}
