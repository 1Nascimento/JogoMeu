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
        // Chamfered, flat-shaded plate; the shared mesh is cached per size. Station parts keep 4 texture repeats a metre.
        public static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material mat,float uvPerMeter=4)
            =>HardSurface.Part(name,parent,pos,HardSurface.ChamferBox(size,uvPerMeter),mat,false);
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
        // Combine rigid siblings only. Their parent still moves exactly as before; colliders,
        // transparent parts, screens and independently animated pieces remain untouched.
        // Spatial groups avoid making the whole central one always-visible mesh.
        public static int BatchRigidChildren(Transform root,float sectionSize=0)
        {
            var groups=new Dictionary<(Material,Vector3Int,int,UnityEngine.Rendering.ShadowCastingMode,bool,UnityEngine.Rendering.LightProbeUsage,UnityEngine.Rendering.ReflectionProbeUsage,uint,MotionVectorGenerationMode,bool,int,int),List<MeshRenderer>>();
            var inverse=root.worldToLocalMatrix;
            foreach(Transform child in root){
                if(!child.gameObject.activeSelf||child.name.StartsWith("Fan ")||child.name.StartsWith("Valve ")||child.name.StartsWith("Automatic door")||child.name.StartsWith("Load ")||child.name=="Roof snow")continue;
                if(!child.TryGetComponent<MeshFilter>(out var filter)||!child.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled||filter.sharedMesh==null||!filter.sharedMesh.isReadable||filter.sharedMesh.subMeshCount!=1||renderer.sharedMaterials.Length!=1||renderer.HasPropertyBlock()||renderer.probeAnchor!=null||renderer.lightProbeProxyVolumeOverride!=null||child.GetComponent<SectorDisplay>()!=null)continue;
                var material=renderer.sharedMaterial;if(material==null||material.renderQueue>=3000||material.name.Contains("Ice")||material.name.Contains("Snow")||material.shader.name.Contains("Frozen")||material.shader.name.Contains("Glacial"))continue;
                if(material.IsKeywordEnabled("_NORMALMAP")&&!filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))continue;
                if(renderer.lightmapIndex>=0&&renderer.lightmapIndex<65534)continue;
                var matrix=inverse*child.localToWorldMatrix;if(matrix.determinant<=0)continue;
                var center=inverse.MultiplyPoint3x4(renderer.bounds.center);var section=sectionSize>0?Vector3Int.FloorToInt(center/sectionSize):Vector3Int.zero;
                var key=(material,section,child.gameObject.layer,renderer.shadowCastingMode,renderer.receiveShadows,renderer.lightProbeUsage,renderer.reflectionProbeUsage,renderer.renderingLayerMask,renderer.motionVectorGenerationMode,renderer.allowOcclusionWhenDynamic,renderer.sortingLayerID,renderer.sortingOrder);
                if(!groups.TryGetValue(key,out var list)){list=new List<MeshRenderer>();groups.Add(key,list);}list.Add(renderer);
            }
            int saved=0;
            foreach(var pair in groups){var list=pair.Value;if(list.Count<2)continue;var combine=new CombineInstance[list.Count];
                for(int i=0;i<list.Count;i++){var r=list[i];combine[i]=new CombineInstance{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=inverse*r.transform.localToWorldMatrix};}
                var mesh=new Mesh{name="Rigid visual batch",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(combine,true,true);
                var first=list[0];var go=new GameObject("Rigid visual batch "+first.sharedMaterial.name);go.layer=first.gameObject.layer;go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var output=go.AddComponent<MeshRenderer>();output.sharedMaterial=first.sharedMaterial;output.shadowCastingMode=first.shadowCastingMode;output.receiveShadows=first.receiveShadows;output.lightProbeUsage=first.lightProbeUsage;output.reflectionProbeUsage=first.reflectionProbeUsage;output.renderingLayerMask=first.renderingLayerMask;output.motionVectorGenerationMode=first.motionVectorGenerationMode;output.allowOcclusionWhenDynamic=first.allowOcclusionWhenDynamic;output.sortingLayerID=first.sortingLayerID;output.sortingOrder=first.sortingOrder;go.AddComponent<OwnedVisualMesh>();
                foreach(var r in list)r.enabled=false;saved+=list.Count-1;
            }
            return saved;
        }
        // Hex-headed fastener facing +z.
        public static void Bolt(BetaWorld w,Transform parent,Vector3 pos,float size=.012f)
        {
            var g=HardSurface.Part("Captive fastener",parent,pos,HardSurface.Bolt(),Mat(2),false);g.transform.localScale=new Vector3(size,size,size*.35f);
        }
    }
}
