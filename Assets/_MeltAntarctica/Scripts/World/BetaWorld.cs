using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed class BetaWorld : MonoBehaviour
    {
        public GameObject[] loot;
        public Material snow, metal, orange, dark, cyan, iceMaterial; public GameObject gate;
        public FrozenLandscape landscape;
        readonly Dictionary<int,Transform> avatars=new Dictionary<int,Transform>();


        public static Material Material(string name,Color color,float smooth=.3f)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=name; m.color=color; m.SetFloat("_Smoothness",smooth); m.enableInstancing=true; return m;
        }
        public GameObject Shape(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat,bool collision=true,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(parent==null?transform:parent,false); g.transform.localPosition=pos; g.transform.localScale=scale; g.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision) Destroy(g.GetComponent<Collider>()); return g;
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
            Shape(PrimitiveType.Cube,"Southern ocean",new Vector3(-80,-.3f,20),new Vector3(55,.1f,180),metal,false);
            var surface=new GameObject("Continuous frozen continent");surface.transform.SetParent(transform);
            landscape=surface.AddComponent<FrozenLandscape>();landscape.Generate(state,new Material(Shader.Find("Melt Antarctica/Frozen Landscape")));
            Container(new Vector3(-10,0,-13),new Vector3(8,3.8f,6),orange,"OPERAÇÃO DEGELO / 2087");
            Container(new Vector3(11,0,-14),new Vector3(7,3,5),metal,"LOGÍSTICA / RECUPERAÇÃO");
            Container(new Vector3(-12,.2f,48),new Vector3(9,4,8),metal,"ESTAÇÃO 02 / SILÊNCIO");
            Container(new Vector3(14,.2f,16),new Vector3(9,3,7),metal,"LABORATÓRIO SOTERRADO");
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
            Label("COSTA AURORA",new Vector3(0,4,-21),.2f);
            loot=new GameObject[state.ice.Length];
            foreach(var c in state.ice) {
                // Logical samples have no independent mesh, scale or renderer.

                if(c.loot>0) {
                    var l=Shape(c.loot>=5?PrimitiveType.Sphere:PrimitiveType.Cube,"Buried expedition find "+c.loot,c.position+Vector3.up*.4f,new Vector3(.6f,.8f,.6f),c.loot>=5?cyan:orange,false);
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
            if(p.z<0)Label(label,p+new Vector3(0,scale.y+1,-scale.z*.5f),.18f);
        }
        void Label(string text,Vector3 p,float size)
        {
            var g=new GameObject(text); g.transform.SetParent(transform);g.transform.position=p;g.transform.rotation=Quaternion.identity;
            var t=g.AddComponent<TextMesh>(); t.text=text;t.characterSize=size;t.fontSize=48;t.anchor=TextAnchor.MiddleCenter;t.color=new Color(.8f,.95f,1);
        }
        public void Sync(ExpeditionState state,int local)
        {
            gate.SetActive(!state.secondRegion);
            landscape.Sync(state);
            foreach(var c in state.ice) {
                // Finds already exist below the opaque surface; terrain deformation uncovers them.
                if(loot[c.id]!=null)loot[c.id].SetActive(true);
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
