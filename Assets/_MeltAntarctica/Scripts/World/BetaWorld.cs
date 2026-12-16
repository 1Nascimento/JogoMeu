using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed class BetaWorld : MonoBehaviour
    {
        public Transform[] ice; public Renderer[] surfaces; public GameObject[] loot;
        public Material snow, metal, orange, dark, cyan, iceMaterial; public GameObject gate;
        readonly Dictionary<int,Transform> avatars=new Dictionary<int,Transform>();
        MaterialPropertyBlock props;
        void Awake() {props=new MaterialPropertyBlock();}
        public static Material Material(string name,Color color,float smooth=.3f)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=name; m.color=color; m.SetFloat("_Smoothness",smooth); m.enableInstancing=true; return m;
        }
        public GameObject Shape(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat,bool collision=true,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(parent==null?transform:parent,false); g.transform.localPosition=pos; g.transform.localScale=scale; g.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision) Destroy(g.GetComponent<Collider>()); return g;
        }
        public static Mesh Glacier(int seed)
        {
            var rng=new System.Random(seed); var v=new List<Vector3>(); var t=new List<int>();
            int rings=4, sides=9;
            for(int y=0;y<rings;y++) for(int i=0;i<sides;i++) {
                float angle=i*Mathf.PI*2/sides, radius=(y==0?.82f:y==3?.35f:1)*( .8f+(float)rng.NextDouble()*.24f);
                v.Add(new Vector3(Mathf.Cos(angle)*radius,y/(float)(rings-1),Mathf.Sin(angle)*radius));
            }
            for(int y=0;y<rings-1;y++) for(int i=0;i<sides;i++) { int a=y*sides+i,b=y*sides+(i+1)%sides,c=a+sides,d=b+sides; t.AddRange(new[]{a,c,b,b,c,d}); }
            v.Add(new Vector3(0,1.1f,0)); for(int i=0;i<sides;i++) t.AddRange(new[]{27+i,36,27+(i+1)%sides});
            // Flat normals emphasize crystalline facets.
            var flat=new Vector3[t.Count]; var indices=new int[t.Count]; for(int i=0;i<t.Count;i++) { flat[i]=v[t[i]]; indices[i]=i; }
            var mesh=new Mesh { name="Original faceted glacier",vertices=flat,triangles=indices }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        public void Generate(ExpeditionState state)
        {
            snow=Material("Polar snow",new Color(.79f,.89f,.95f)); metal=Material("Steel blue",new Color(.12f,.23f,.3f),.65f);
            orange=Material("Rescue orange",new Color(1,.29f,.065f)); dark=Material("Basalt",new Color(.055f,.1f,.15f)); cyan=Material("Glacial cyan",new Color(.12f,.85f,.9f),.8f);
            iceMaterial=new Material(Shader.Find("Melt Antarctica/Glacial Ice")); iceMaterial.SetColor("_BaseColor",new Color(.22f,.73f,.91f,.85f));
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.14f,.27f,.39f); RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.0035f;
            RenderSettings.ambientLight=new Color(.48f,.62f,.76f);
            RenderSettings.skybox=new Material(Shader.Find("Melt Antarctica/Polar Sky"));
            var sun=new GameObject("Polar sun").AddComponent<Light>(); sun.transform.SetParent(transform); sun.type=LightType.Directional; sun.transform.rotation=Quaternion.Euler(27,-32,0); sun.color=new Color(1,.82f,.64f); sun.intensity=1.8f; sun.shadows=LightShadows.Soft;
            Shape(PrimitiveType.Cube,"Rock shelf",new Vector3(0,-1,12),new Vector3(125,2,100),dark);
            Shape(PrimitiveType.Cube,"Snow field",new Vector3(0,-.06f,10),new Vector3(110,.16f,95),snow);
            Shape(PrimitiveType.Cube,"Southern ocean",new Vector3(-80,-.3f,20),new Vector3(55,.1f,180),metal,false);
            for(int i=0;i<24;i++) {
                float a=i*Mathf.PI*2/24; var mountain=new GameObject("Distant glacial ridge"); mountain.transform.SetParent(transform);
                mountain.AddComponent<MeshFilter>().sharedMesh=Glacier(i+250); mountain.AddComponent<MeshRenderer>().sharedMaterial=i%3==0?dark:snow;
                mountain.transform.position=new Vector3(Mathf.Sin(a)*85,-2,Mathf.Cos(a)*85+18); mountain.transform.localScale=new Vector3(12+i%5,12+i%7*4,13+i%3*5);
            }
            Container(new Vector3(-10,0,-13),new Vector3(8,3.8f,6),orange,"OPERAÇÃO DEGELO / 2087");
            Container(new Vector3(11,0,-14),new Vector3(7,3,5),metal,"LOGÍSTICA / RECUPERAÇÃO");
            Container(new Vector3(-12,0,48),new Vector3(9,4,8),metal,"ESTAÇÃO 02 / SILÊNCIO");
            for(int i=0;i<3;i++) {
                float x=-5+i*5; Shape(PrimitiveType.Cube,"Terminal",new Vector3(x,1,-17),new Vector3(1,2,.7f),metal);
                Shape(PrimitiveType.Cube,"Display",new Vector3(x,1.55f,-16.62f),new Vector3(.8f,.5f,.05f),cyan,false);
                Label(i==0?"01 / EQUIPAMENTOS":i==1?"02 / MELHORIAS":"03 / VENDER",new Vector3(x,2.4f,-17),.14f);
            }
            Shape(PrimitiveType.Cube,"Station antenna",new Vector3(-10,6,-13),new Vector3(.14f,8,.14f),metal);
            Shape(PrimitiveType.Sphere,"Antenna beacon",new Vector3(-10,10,-13),Vector3.one*.5f,orange,false);
            for(int i=0;i<10;i++) {
                float z=-4+i*6; Shape(PrimitiveType.Cylinder,"Route marker",new Vector3(22,.7f,z),new Vector3(.14f,1,.14f),orange);
            }
            var barrier=new Material(iceMaterial);barrier.SetColor("_BaseColor",new Color(.15f,.8f,.9f,.1f));
            gate=Shape(PrimitiveType.Cube,"Region quarantine",new Vector3(0,1.6f,30),new Vector3(44,3.2f,.1f),barrier);
            Label("ESTAÇÃO 02  /  65% DA COSTA",new Vector3(0,5,30),.3f);
            Label("COSTA AURORA",new Vector3(-14,4,-3),.38f);
            ice=new Transform[state.ice.Length]; surfaces=new Renderer[ice.Length]; loot=new GameObject[ice.Length];
            foreach(var c in state.ice) {
                var g=new GameObject("Anomalous ice "+c.id); g.transform.SetParent(transform); g.transform.position=c.position;
                g.transform.rotation=Quaternion.Euler(0,c.id*47,0);
                g.AddComponent<MeshFilter>().sharedMesh=Glacier(c.id+100); surfaces[c.id]=g.AddComponent<MeshRenderer>(); surfaces[c.id].sharedMaterial=iceMaterial;
                g.AddComponent<BoxCollider>().center=new Vector3(0,.5f,0); ice[c.id]=g.transform;
                Shape(PrimitiveType.Cylinder,"Revealed basalt",c.position+Vector3.up*.035f,new Vector3(c.size*1.15f,.08f,c.size*1.1f),dark,false);
                if(c.loot>0) {
                    var l=Shape(c.loot>=5?PrimitiveType.Sphere:PrimitiveType.Cube,"Recovery "+c.loot,c.position+Vector3.up*.4f,new Vector3(.6f,.8f,.6f),c.loot>=5?cyan:orange,false);
                    l.transform.rotation=Quaternion.Euler(0,c.id*47,12); loot[c.id]=l;
                    if(c.id%12==0) { // A little buried expedition rover, built from original primitives.
                        l.transform.localScale=new Vector3(1.5f,.7f,2); Shape(PrimitiveType.Cube,"Rover cabin",new Vector3(0,.7f,0),new Vector3(.7f,1,.6f),metal,false,l.transform);
                        for(int k=0;k<4;k++) { var wheel=Shape(PrimitiveType.Cylinder,"Rover wheel",new Vector3(k%2==0?-.55f:.55f,-.3f,k<2?-.3f:.3f),new Vector3(.4f,.2f,.4f),dark,false,l.transform); wheel.transform.localRotation=Quaternion.Euler(0,0,90); }
                    }
                }
            }
        }
        void Container(Vector3 p,Vector3 scale,Material mat,string label)
        {
            Shape(PrimitiveType.Cube,label,p+Vector3.up*scale.y*.5f,scale,mat);
            for(int i=0;i<8;i++) Shape(PrimitiveType.Cube,"Container rib",p+new Vector3((i-3.5f)*scale.x/8,scale.y*.5f,-scale.z*.51f),new Vector3(.08f,scale.y,.08f),dark,false);
            Shape(PrimitiveType.Cube,"Snow on roof",p+Vector3.up*(scale.y+.12f),new Vector3(scale.x+.3f,.25f,scale.z+.3f),snow,false);
            Label(label,p+new Vector3(0,scale.y+1,-scale.z*.5f),.18f);
        }
        void Label(string text,Vector3 p,float size)
        {
            var g=new GameObject(text); g.transform.SetParent(transform);g.transform.position=p;g.transform.rotation=Quaternion.identity;
            var t=g.AddComponent<TextMesh>(); t.text=text;t.characterSize=size;t.fontSize=48;t.anchor=TextAnchor.MiddleCenter;t.color=new Color(.8f,.95f,1);
        }
        public void Sync(ExpeditionState state,int local)
        {
            gate.SetActive(!state.secondRegion);
            foreach(var c in state.ice) {
                var g=ice[c.id]; bool alive=c.remaining>.00001f; if(g.gameObject.activeSelf!=alive) g.gameObject.SetActive(alive);
                if(alive) { float s=Mathf.Pow(c.remaining,1f/3); g.localScale=new Vector3(c.size*s*.55f,c.size*s,c.size*s*.55f); props.SetColor("_BaseColor",new Color(.2f+.2f*(1-c.remaining),.65f,.86f,.3f+c.remaining*.55f));surfaces[c.id].SetPropertyBlock(props); }
                if(loot[c.id]!=null) loot[c.id].SetActive(c.remaining<.75f);
            }
            foreach(var w in state.players) {
                if(w.id==local) continue;
                if(!avatars.TryGetValue(w.id,out var a)) {
                    a=Shape(PrimitiveType.Capsule,"Worker "+(w.id+1),Vector3.zero,new Vector3(.7f,1,.7f),orange,false).transform;
                    Shape(PrimitiveType.Sphere,"Polar helmet",new Vector3(0,.65f,.1f),Vector3.one*.85f,metal,false,a); avatars[w.id]=a;
                }
                a.gameObject.SetActive(true);a.position=Vector3.Lerp(a.position,w.position,Time.deltaTime*15);a.rotation=Quaternion.Euler(0,w.yaw,0);
            }
            foreach(var pair in avatars) if(System.Array.Find(state.players,w=>w.id==pair.Key)==null) pair.Value.gameObject.SetActive(false);
        }
    }
}
