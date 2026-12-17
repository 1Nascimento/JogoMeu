using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Shared original expedition materials and physically sized bevelled components.
    public static class IndustrialArt
    {
        static readonly Dictionary<int,Material> materials=new Dictionary<int,Material>();
        static readonly Dictionary<Vector3,Mesh> boxes=new Dictionary<Vector3,Mesh>();
        public static Material Mat(int id)
        {
            var saved=Resources.Load<Material>("CommandArt/Finish"+id);if(saved!=null)return saved;
            if(materials.TryGetValue(id,out var m)&&m!=null)return m;
            Color[] colors={new Color(.78f,.23f,.055f),new Color(.12f,.18f,.22f),new Color(.46f,.51f,.54f),new Color(.036f,.046f,.05f),new Color(.63f,.69f,.69f),new Color(.035f,.16f,.24f),new Color(.32f,.045f,.025f),new Color(.045f,.2f,.24f)};
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Expedition finish "+id,color=colors[id],enableInstancing=true};
            bool metal=id==2;float smooth=id==3?.13f:id==7?.66f:metal?.42f:.28f;
            m.SetFloat("_Metallic",metal?.85f:.12f);m.SetFloat("_Smoothness",smooth);
            const int n=256;var albedo=new Texture2D(n,n,TextureFormat.RGBA32,true);var normal=new Texture2D(n,n,TextureFormat.RGBA32,true,true);var mask=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
            albedo.name="Original coating grain "+id;normal.name="Original micro relief "+id;mask.name="Original metallic roughness "+id;
            var a=new Color[n*n];var b=new Color[n*n];var c=new Color[n*n];var rng=new System.Random(5100+id);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float g=(float)rng.NextDouble(),rib=id==3?Mathf.Sin(y*Mathf.PI/8)*.045f:0,brush=metal?Mathf.Sin(y*1.7f)*.016f:0;
                float tone=.94f+g*.045f+brush+rib;
                a[y*n+x]=new Color(tone,tone,tone,1);
                b[y*n+x]=new Color(.5f+(g-.5f)*.035f,.5f+rib*.45f,1,1);
                c[y*n+x]=new Color(metal?.85f:.1f,0,0,smooth+(g-.5f)*.06f);
            }
            albedo.SetPixels(a);normal.SetPixels(b);mask.SetPixels(c);
            foreach(var t in new[]{albedo,normal,mask}){t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;t.Apply(true,true);}
            m.SetTexture("_BaseMap",albedo);m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.3f);m.EnableKeyword("_NORMALMAP");m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");
            materials[id]=m;return m;
        }
        public static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material mat)
        {
            if(!boxes.TryGetValue(size,out var mesh)||mesh==null){
                var v=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();Vector3 h=size*.5f;float r=Mathf.Min(.12f,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.35f);
                foreach(var n in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                    Vector3 u=Mathf.Abs(n.y)>.5?Vector3.right:Vector3.Cross(Vector3.up,n),w=Vector3.Cross(n,u);float hu=Vector3.Dot(h,new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z))),hw=Vector3.Dot(h,new Vector3(Mathf.Abs(w.x),Mathf.Abs(w.y),Mathf.Abs(w.z)));float[] q={-1,-1+r/hu,0,1-r/hu,1};float[] z={-1,-1+r/hw,0,1-r/hw,1};int start=v.Count;
                    for(int j=0;j<5;j++)for(int i=0;i<5;i++){Vector3 p=Vector3.Scale(n,h)+u*q[i]*hu+w*z[j]*hw,inside=new Vector3(Mathf.Clamp(p.x,-h.x+r,h.x-r),Mathf.Clamp(p.y,-h.y+r,h.y-r),Mathf.Clamp(p.z,-h.z+r,h.z-r));Vector3 normal=(p-inside).normalized;v.Add(inside+normal*r);normals.Add(normal);uv.Add(new Vector2(q[i]*hu*4,z[j]*hw*4));}
                    for(int j=0;j<4;j++)for(int i=0;i<4;i++){int k=start+j*5+i;tri.AddRange(new[]{k,k+1,k+5,k+1,k+6,k+5});}
                }
                mesh=new Mesh{name="Precision bevel "+size};mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();boxes[size]=mesh;
            }
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;
        }
        public static GameObject Tube(string name,Transform parent,Vector3[] path,float radius,Material mat)
        {
            const int sides=10;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();float length=0;
            for(int j=0;j<path.Length;j++){if(j>0)length+=Vector3.Distance(path[j],path[j-1]);Vector3 forward=(path[Mathf.Min(j+1,path.Length-1)]-path[Mathf.Max(0,j-1)]).normalized,u=Vector3.Cross(forward,Mathf.Abs(forward.y)>.95f?Vector3.right:Vector3.up).normalized,w=Vector3.Cross(forward,u);
                for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;v.Add(path[j]+radius*(u*Mathf.Cos(a)+w*Mathf.Sin(a)));uv.Add(new Vector2(i/(float)sides,length*8));}
                if(j==0)continue;for(int i=0;i<sides;i++){int k=(j-1)*(sides+1)+i;t.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<OwnedVisualMesh>();return g;
        }
        public static void Batch(Transform root)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
                var r=f.GetComponent<MeshRenderer>();if(r==null||!r.enabled||f.sharedMesh==null)continue;
                bool moving=false;for(var p=f.transform;p!=root&&p!=null;p=p.parent)if(p.name=="Fan"||p.name=="Valve"||p.name.StartsWith("Fan ")||p.name.StartsWith("Valve ")||p.name.StartsWith("Automatic door"))moving=true;
                if(moving||f.GetComponent<TextMesh>()!=null||f.GetComponentInParent<SectorDisplay>()!=null)continue;
                var m=r.sharedMaterial;if(!groups.TryGetValue(m,out var list)){list=new List<CombineInstance>();groups[m]=list;}
                list.Add(new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix});r.enabled=false;
            }
            foreach(var pair in groups){if(pair.Value.Count==0)continue;var mesh=new Mesh{name="Batched expedition parts",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);var g=new GameObject("Shared finish batch "+pair.Key.name);g.transform.SetParent(root,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;g.AddComponent<OwnedVisualMesh>();}
        }
        public static void Bolt(BetaWorld w,Transform parent,Vector3 pos,float size=.012f)
        {
            var g=w.Shape(PrimitiveType.Cylinder,"Captive fastener",pos,new Vector3(size,size*.15f,size),Mat(2),false,parent);g.transform.localRotation=Quaternion.Euler(90,0,0);
            Box("Fastener slot",g.transform,new Vector3(0,.95f,0),new Vector3(.5f,.08f,.08f),Mat(3));
        }
    }
}
