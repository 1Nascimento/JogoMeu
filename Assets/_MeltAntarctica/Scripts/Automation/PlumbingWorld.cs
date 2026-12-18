using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationWorld
    {
        sealed class PhysicalLink {public GameObject go;public Vector3[] points;}
        readonly Dictionary<string,PhysicalLink> links=new Dictionary<string,PhysicalLink>();
        public int PhysicalConnectionCount=>links.Count;
        static float WaterHeight(MachineKind kind)=>kind==MachineKind.Tank?3.04f:kind==MachineKind.Purifier?2.2f:kind==MachineKind.WaterMelter?2.53f:kind==MachineKind.Seller?1.96f:kind==MachineKind.Pipe?.8f:1.55f;
        public bool ConnectionClear(Vector3[] points,int from,int to)
        {
            bool Obstacle(Collider c,Vector3 p){var actor=c.GetComponentInParent<AutomationActor>();if(actor!=null){if(state?.automation?.Find(actor.id)?.IsRobot??false)return false;if(actor.id==from&&Vector3.Distance(p,points[0])<.5f||actor.id==to&&Vector3.Distance(p,points[points.Length-1])<.5f)return false;}if(c.GetComponentInParent<CharacterController>()!=null)return false;var link=c.GetComponentInParent<AutomationConnectionActor>();return link==null||link.from!=from||link.to!=to;}
            for(int i=0;i<points.Length;i++){
                foreach(var c in Physics.OverlapSphere(points[i],.105f,~0,QueryTriggerInteraction.Ignore))if(Obstacle(c,points[i]))return false;
                if(i==0)continue;Vector3 d=points[i]-points[i-1];if(d.sqrMagnitude<.00001f)continue;
                foreach(var hit in Physics.SphereCastAll(points[i-1],.105f,d.normalized,d.magnitude,~0,QueryTriggerInteraction.Ignore))if(Obstacle(hit.collider,hit.distance<.0001f?points[i-1]:hit.point))return false;
            }return true;
        }
        static bool SamePath(Vector3[] a,Vector3[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if((a[i]-b[i]).sqrMagnitude>.000001f)return false;return true;}
        void SyncConnections(AutomationState automation)
        {
            var alive=new HashSet<string>();
            void Link(MachineState m,int targetId,int slot){
                var t=automation.Find(targetId);string key=m.id+":"+slot;
                if(t==null||!AutomationPlumbing.TryPath(m,t,slot,ConnectionClear,out var path,out _))return;alive.Add(key);
                if(links.TryGetValue(key,out var current)&&SamePath(current.points,path))return;
                if(current!=null){current.go.SetActive(false);Destroy(current.go);}
                var go=AutomationModels.Connection(transform,path,AutomationPlumbing.Liquid(m));var marker=go.AddComponent<AutomationConnectionActor>();marker.from=m.id;marker.to=t.id;
                for(int i=1;i<path.Length;i++){
                    Vector3 direction=path[i]-path[i-1];if(direction.magnitude<.025f)continue;
                    var piece=new GameObject("Pipe collision segment");piece.transform.SetParent(go.transform,false);piece.transform.localPosition=(path[i]+path[i-1])*.5f;piece.transform.localRotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);var collider=piece.AddComponent<CapsuleCollider>();collider.radius=AutomationPlumbing.Liquid(m)?.115f:.18f;collider.height=direction.magnitude+collider.radius*2;
                }
                links[key]=new PhysicalLink{go=go,points=path};Physics.SyncTransforms();
            }
            foreach(var m in automation.machines)if(!m.packed&&m.IsWater){Link(m,m.output,0);if(m.kind==MachineKind.Splitter)Link(m,m.alternate,1);}
            var gone=new List<string>();foreach(var pair in links)if(!alive.Contains(pair.Key)){pair.Value.go.SetActive(false);Destroy(pair.Value.go);gone.Add(pair.Key);}foreach(string key in gone)links.Remove(key);
        }
        static void UpdateWaterVisual(GameObject go,MachineState m,MachineSpec spec)
        {
            if(!m.IsWater)return;var visual=go.GetComponent<WaterMachineVisual>();if(visual==null){visual=go.AddComponent<WaterMachineVisual>();visual.Initialize(m.kind);}visual.Apply(m,spec);
        }
    }
    public sealed class WaterMachineVisual:MonoBehaviour
    {
        Transform level,vane;TextMeshPro screen;
        public void Initialize(MachineKind kind){
            foreach(var t in GetComponentsInChildren<Transform>(true)){if(t.name=="Valve tank level")level=t;if(t.name=="Valve ice diverter vane")vane=t;}
            if(kind!=MachineKind.Seller&&kind!=MachineKind.Purifier)return;
            var go=new GameObject("Functional water instrument readout");go.transform.SetParent(transform,false);go.transform.localPosition=kind==MachineKind.Seller?new Vector3(.23f,1.57f,-.256f):new Vector3(.46f,1.09f,-.763f);
            screen=go.AddComponent<TextMeshPro>();screen.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");screen.fontSize=kind==MachineKind.Seller?.48f:.32f;screen.color=new Color(.76f,.9f,.88f);screen.alignment=TextAlignmentOptions.Center;screen.rectTransform.sizeDelta=kind==MachineKind.Seller?new Vector2(.6f,.42f):new Vector2(.35f,.29f);
        }
        public void Apply(MachineState m,MachineSpec s){
            if(level!=null){float fraction=Mathf.Clamp01((float)((m.rawWater+m.pureWater)/s.stock)),h=1.43f*Mathf.Max(.015f,fraction);level.localScale=new Vector3(1,Mathf.Max(.015f,fraction),1);level.localPosition=new Vector3(-.38f,.77f+h*.5f,-.958f);}
            if(vane!=null)vane.localRotation=Quaternion.Euler(0,Mathf.Lerp(-32,32,m.splitPercent/100f),0);
            if(screen!=null)screen.text=m.kind==MachineKind.Seller?"DESPACHO\n"+m.soldLitres.ToString("F0")+" L\n$ "+m.revenue.ToString("F2"):"FILTRAÇÃO\n"+m.rawWater.ToString("F0")+" → "+m.pureWater.ToString("F0")+" L\n"+(m.mode==MachineMode.Working?"ATIVO":"AGUARDANDO");
        }
    }
}
