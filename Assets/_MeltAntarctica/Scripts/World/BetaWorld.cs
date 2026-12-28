using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaWorld : MonoBehaviour
    {
        public GameObject[] loot;
        readonly List<GameObject> lootVisuals=new List<GameObject>();
        public Material snow, metal, orange, dark, cyan, iceMaterial;
        public FrozenLandscape landscape;
        public MissionCentral central;public Material professional,heatRed;public AutomationWorld automation;public MeltSounds meltSounds;public MeltLook meltLook;
        // Heat of one player on snow or ice, reported every frame: what it sounds and looks like.
        public void MeltContact(int player,bool touching,Vector3 at,float radius){meltSounds.Heat(player,touching,at);meltLook.Heat(player,touching,at,radius);}
        readonly Dictionary<int,Transform> avatars=new Dictionary<int,Transform>();
        sealed class RemoteGear{public int tool=-1;public Transform pivot;public EquipmentRig rig;public AudioSource sound;}
        readonly Dictionary<int,RemoteGear> remoteGear=new Dictionary<int,RemoteGear>();
        readonly ToolSpec[] defaultTools=EquipmentCatalog.Defaults();


        public static Material Material(string name,Color color,float smooth=.3f)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=name; m.color=color; m.SetFloat("_Smoothness",smooth); m.enableInstancing=true; VisualStyle.Finish(m,name.Contains("floor")?1:name.Contains("Basalt")?3:name.Contains("cyan")?2:0); return m;
        }
        public static void ConfigureVapor(Material m)
        {
            m.SetFloat("_Surface",1);m.SetInt("_SrcBlend",5);m.SetInt("_DstBlend",10);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
        }
        public GameObject Shape(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat,bool collision=true,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(parent==null?transform:parent,false); g.transform.localPosition=pos; g.transform.localScale=scale; g.GetComponent<Renderer>().sharedMaterial=mat;if(type==PrimitiveType.Cube)g.GetComponent<MeshFilter>().sharedMesh=VisualStyle.RoundedBox();
            if(!collision) Destroy(g.GetComponent<Collider>()); return g;
        }
        public void Generate(ExpeditionState state)
        {
            snow=Material("Polar snow",new Color(.79f,.89f,.95f)); metal=Material("Steel blue",new Color(.12f,.23f,.3f),.65f);
            orange=Material("Rescue orange",new Color(1,.29f,.065f)); dark=Material("Basalt",new Color(.055f,.1f,.15f)); cyan=Material("Glacial cyan",new Color(.12f,.85f,.9f),.8f);
            professional=Material("Professional navy",new Color(.025f,.18f,.29f),.65f);heatRed=Material("Heat gun red",new Color(.6f,.065f,.035f),.55f);
            iceMaterial=new Material(Shader.Find("Melt Antarctica/Glacial Ice")); iceMaterial.SetColor("_BaseColor",new Color(.22f,.73f,.91f,.85f));
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.48f,.59f,.66f); RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.0018f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.48f,.59f,.69f);RenderSettings.ambientEquatorColor=new Color(.28f,.34f,.39f);RenderSettings.ambientGroundColor=new Color(.12f,.16f,.2f);
            RenderSettings.skybox=new Material(Shader.Find("Melt Antarctica/Polar Sky"));
            var sun=new GameObject("Polar sun").AddComponent<Light>(); sun.transform.SetParent(transform); sun.type=LightType.Directional; sun.transform.rotation=Quaternion.Euler(42,-38,0); sun.color=new Color(1,.93f,.84f); sun.intensity=1.25f; sun.shadows=LightShadows.Soft;sun.shadowBias=.035f;sun.shadowNormalBias=.3f;
            var surface=new GameObject("Continuous frozen continent");surface.transform.SetParent(transform);
            landscape=surface.AddComponent<FrozenLandscape>();landscape.Generate(state,new Material(Shader.Find("Melt Antarctica/Frozen Landscape")));
            var hub=new GameObject("Mission central" );hub.transform.SetParent(transform);central=hub.AddComponent<MissionCentral>();central.Generate(this);
            for(int i=0;i<18;i++) {
                float z=-3+i*9,x=9+Mathf.Sin(i*.5f)*5,y=IceLandscape.Height(state,x,z); Shape(PrimitiveType.Cylinder,"Route marker",new Vector3(x,y+.9f,z),new Vector3(.09f,.9f,.09f),orange);
                Shape(PrimitiveType.Sphere,"Route reflector",new Vector3(x,y+1.8f,z),Vector3.one*.18f,cyan,false);
            }

            var machines=new GameObject("Glacial automation runtime");machines.transform.SetParent(transform,false);automation=machines.AddComponent<AutomationWorld>();
            var sounds=new GameObject("Melting ice sounds");sounds.transform.SetParent(transform,false);meltSounds=sounds.AddComponent<MeltSounds>();meltSounds.Watch(state.volume);meltLook=new GameObject("Melting surface look").AddComponent<MeltLook>();meltLook.transform.SetParent(transform,false);
            loot=new GameObject[state.ice.Length];lootVisuals.Clear();
            foreach(var c in state.ice) {
                // Logical samples have no independent mesh, scale or renderer.

                if(c.loot>0) {
                    var l=Shape(c.loot>=5?PrimitiveType.Sphere:PrimitiveType.Cube,"Buried expedition find "+c.loot,c.position+Vector3.up*.4f,new Vector3(.6f,.8f,.6f),c.loot>=5?cyan:orange,false);
                    l.transform.rotation=Quaternion.Euler(0,c.id*47,12); loot[c.id]=l;lootVisuals.Add(l);
                    if(c.loot==Expedition.VehicleKind) { // A little buried expedition rover, built from original primitives.
                        l.transform.localScale=new Vector3(1.5f,.7f,2);l.transform.position+=Vector3.up*.25f; Shape(PrimitiveType.Cube,"Rover cabin",new Vector3(0,.7f,0),new Vector3(.7f,1,.6f),metal,false,l.transform);Shape(PrimitiveType.Cube,"Rover windshield",new Vector3(0,.88f,.3f),new Vector3(.58f,.45f,.03f),cyan,false,l.transform);
                        for(int k=0;k<4;k++) { var wheel=Shape(PrimitiveType.Cylinder,"Rover wheel",new Vector3(k%2==0?-.55f:.55f,-.35f,k<2?-.3f:.3f),new Vector3(.86f,.09f,.3f),dark,false,l.transform); wheel.transform.localRotation=Quaternion.Euler(0,0,90); }
                    }
                }
            }
        }
        public void Sync(ExpeditionState state,int local)
        {
            automation.Sync(state);meltSounds.Watch(state.volume);
            using(GamePerformance.Terrain.Auto())landscape.Sync(state);
            // Only actual finds have render objects; there is no need to walk thousands of
            // logical map cells or re-enable already active finds on every frame.
            foreach(var find in lootVisuals)if(find!=null&&!find.activeSelf)find.SetActive(true);
            foreach(var w in state.players) {
                if(w.id==local) continue;
                if(!avatars.TryGetValue(w.id,out var a)) {
                    a=Shape(PrimitiveType.Capsule,"Worker "+(w.id+1),Vector3.zero,new Vector3(.7f,1,.7f),orange,false).transform;
                    Shape(PrimitiveType.Sphere,"Polar helmet",new Vector3(0,.65f,.1f),Vector3.one*.85f,metal,false,a); avatars[w.id]=a;
                }
                a.gameObject.SetActive(true);a.position=Vector3.Lerp(a.position,w.position,Time.deltaTime*15);a.rotation=Quaternion.Euler(0,w.yaw,0);
                SyncRemoteExosuit(a,w,state);
                if(!remoteGear.TryGetValue(w.id,out var gear)) {
                    var pivot=new GameObject("Remote view").transform;pivot.SetParent(a,false);pivot.localPosition=new Vector3(0,.65f,0);pivot.localScale=new Vector3(1/.7f,1,1/.7f);
                    var g=new GameObject("Remote equipment");g.transform.SetParent(pivot,false);var speaker=new GameObject("Remote tool sound");speaker.transform.SetParent(a,false);var sound=speaker.AddComponent<AudioSource>();sound.spatialBlend=1;sound.minDistance=2;sound.maxDistance=20;
                    gear=new RemoteGear{pivot=pivot,rig=g.AddComponent<EquipmentRig>(),sound=sound};remoteGear[w.id]=gear;
                }
                gear.pivot.localRotation=Quaternion.Euler(w.pitch,0,0);
                gear.pivot.gameObject.SetActive(w.exosuit==0);if(w.exosuit>0){ToolAir.For(gear.sound).Drive(exoAvatars[w.id].Heating,ToolAir.ExosuitVoice(w.exosuit),meltSounds.Effects);continue;}
                if(gear.tool!=w.tool){gear.tool=w.tool;gear.rig.Configure(this,w.tool,gear.sound);}
                var tool=defaultTools[w.tool];var dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;float range=ToolRules.Range(tool,w.Level(1));Vector3 origin=w.position+Vector3.up*.65f,impact;bool touching=IceLandscape.Trace(state,origin,dir,range,out impact);var aim=touching?impact:origin+dir*range;
                gear.rig.Animate(w.heating&&!w.reload&&w.energy>0&&!CentralLayout.Contains(w.position),w.reload,Mathf.Clamp01(Vector3.Distance(a.position,w.position)),range,ToolRules.Radius(tool,w.Level(2)),aim,meltSounds.Effects);
                MeltContact(w.id,gear.rig.InUse&&touching&&(state.volume!=null||IceLandscape.MeltableAt(state,aim.x,aim.z))&&MeltSounds.Reaches(state,origin,aim),aim,ToolRules.Radius(tool,w.Level(2)));
            }
            foreach(var pair in avatars) if(System.Array.Find(state.players,w=>w.id==pair.Key)==null) pair.Value.gameObject.SetActive(false);
        }
    }
}
