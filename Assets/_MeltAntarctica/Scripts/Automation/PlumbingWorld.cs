using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationWorld
    {
        sealed class PhysicalLink {public GameObject go;public Vector3[] points;}
        readonly Dictionary<int,PhysicalLink> links=new Dictionary<int,PhysicalLink>();
        sealed class RouteCache {public int target,version;public MachineKind fromKind,toKind;public Vector3 from,to;public float fromYaw,toYaw,until;public bool valid;public Vector3[] path;public string reason;public Bounds bounds;}
        readonly Dictionary<int,RouteCache> routeCache=new Dictionary<int,RouteCache>();int layoutHash,connectionVersion;VolumetricLandscape collisionTerrain;
        readonly Collider[] pipeOverlaps=new Collider[64];readonly RaycastHit[] pipeHits=new RaycastHit[128];
        readonly HashSet<int> livingLinks=new HashSet<int>();readonly List<int> retiredLinks=new List<int>();float nextVisualCheck;int renderedVersion=-1;bool connectionsDirty;
        public void InvalidateConnections(){connectionVersion++;}
        void ObserveTerrain(){if(collisionTerrain!=null)return;var owner=GetComponentInParent<BetaWorld>();if(owner?.landscape?.volumetric!=null){collisionTerrain=owner.landscape.volumetric;collisionTerrain.CollisionChanged+=InvalidateArea;}}
        void ReleaseConnectionObserver(){if(collisionTerrain!=null)collisionTerrain.CollisionChanged-=InvalidateArea;}
        void InvalidateArea(Bounds area){
            foreach(var cached in routeCache.Values)if(cached.bounds.Intersects(area)){cached.until=-1;connectionsDirty=true;}
            // Work-ring raycasts only depend on nearby terrain. A distant collision rebuild must
            // not make all marked areas run 65 extra physics queries at once.
            foreach(var a in actors.Values)if(a.areaGeometry&&!a.areaDirty&&Mathf.Abs(a.renderedArea.x-area.center.x)<=a.renderedRadius+area.extents.x&&Mathf.Abs(a.renderedArea.z-area.center.z)<=a.renderedRadius+area.extents.z)a.areaDirty=true;
        }
        // Moving robots and drones are explicitly ignored by ConnectionClear; their motion
        // therefore cannot invalidate a cached pipe route. Vehicles still can obstruct pipes.
        void UpdateConnectionLayout(AutomationState automation){ObserveTerrain();int hash=17;unchecked{foreach(var m in automation.machines)if(!m.packed&&!m.IsMobile){hash=hash*31+m.id;hash=hash*31+(int)m.kind;hash=hash*31+m.position.GetHashCode();hash=hash*31+m.yaw.GetHashCode();hash=hash*31+m.bend;hash=hash*31+m.output;hash=hash*31+m.alternate;}}if(hash!=layoutHash){layoutHash=hash;InvalidateConnections();}}
        public bool TryConnection(MachineState from,MachineState to,int slot,out Vector3[] path,out string reason)
        {
            path=null;reason="Saída desconectada";if(from==null||to==null||from.packed||to.packed)return false;int key=from.id*2+slot;
            if(!routeCache.TryGetValue(key,out var cached)){cached=new RouteCache();routeCache[key]=cached;}
            if(cached.version==connectionVersion&&cached.until>Time.unscaledTime&&cached.target==to.id&&cached.from==from.position&&cached.to==to.position&&cached.fromYaw==from.yaw&&cached.toYaw==to.yaw&&cached.fromKind==from.kind&&cached.toKind==to.kind){path=cached.path;reason=cached.reason;return cached.valid;}
            cached.valid=AutomationPlumbing.TryPath(from,to,slot,ConnectionClear,out cached.path,out cached.reason);cached.from=from.position;cached.to=to.position;cached.fromYaw=from.yaw;cached.toYaw=to.yaw;cached.fromKind=from.kind;cached.toKind=to.kind;cached.target=to.id;cached.version=connectionVersion;cached.until=Time.unscaledTime+.1f;
            cached.bounds=new Bounds(AutomationPlumbing.Outlet(from,slot),Vector3.one*.5f);cached.bounds.Encapsulate(AutomationPlumbing.Input(to,from));if(cached.path!=null)foreach(var p in cached.path)cached.bounds.Encapsulate(p);cached.bounds.Expand(.5f);path=cached.path;reason=cached.reason;return cached.valid;
        }
        public int PhysicalConnectionCount=>links.Count;
        static float WaterHeight(MachineKind kind)=>kind==MachineKind.Tank?3.04f:kind==MachineKind.Purifier?2.2f:kind==MachineKind.WaterMelter?2.53f:kind==MachineKind.Seller?1.96f:kind==MachineKind.Pipe?.8f:1.55f;
        public bool ConnectionClear(Vector3[] points,int from,int to)
        {
            GamePerformance.HydraulicQueries++;
            bool Obstacle(Collider c,Vector3 p){var actor=c.GetComponentInParent<AutomationActor>();if(actor!=null){var k=actor.kind;if(k==MachineKind.Breaker||k==MachineKind.AdvancedBreaker||k==MachineKind.ThermalDrone||k==MachineKind.AdvancedThermalDrone)return false;if(actor.id==from&&Vector3.Distance(p,points[0])<.5f||actor.id==to&&Vector3.Distance(p,points[points.Length-1])<.5f)return false;}if(c.GetComponentInParent<CharacterController>()!=null)return false;var link=c.GetComponentInParent<AutomationConnectionActor>();return link==null||link.from!=from||link.to!=to;}
            for(int i=0;i<points.Length;i++){
                int overlaps=Physics.OverlapSphereNonAlloc(points[i],.105f,pipeOverlaps,~0,QueryTriggerInteraction.Ignore);
                if(overlaps==pipeOverlaps.Length){foreach(var c in Physics.OverlapSphere(points[i],.105f,~0,QueryTriggerInteraction.Ignore))if(Obstacle(c,points[i]))return false;}
                else for(int j=0;j<overlaps;j++)if(Obstacle(pipeOverlaps[j],points[i]))return false;
                if(i==0)continue;Vector3 d=points[i]-points[i-1];if(d.sqrMagnitude<.00001f)continue;
                int hits=Physics.SphereCastNonAlloc(points[i-1],.105f,d.normalized,pipeHits,d.magnitude,~0,QueryTriggerInteraction.Ignore);
                if(hits==pipeHits.Length){foreach(var hit in Physics.SphereCastAll(points[i-1],.105f,d.normalized,d.magnitude,~0,QueryTriggerInteraction.Ignore))if(Obstacle(hit.collider,hit.distance<.0001f?points[i-1]:hit.point))return false;}
                else for(int j=0;j<hits;j++){var hit=pipeHits[j];if(Obstacle(hit.collider,hit.distance<.0001f?points[i-1]:hit.point))return false;}
            }return true;
        }
        static bool SamePath(Vector3[] a,Vector3[] b){if(ReferenceEquals(a,b))return true;if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if((a[i]-b[i]).sqrMagnitude>.000001f)return false;return true;}
        void SyncConnections(AutomationState automation)
        {
            if(!connectionsDirty&&renderedVersion==connectionVersion&&Time.unscaledTime<nextVisualCheck)return;connectionsDirty=false;renderedVersion=connectionVersion;nextVisualCheck=Time.unscaledTime+.1f;var alive=livingLinks;alive.Clear();
            void Link(MachineState m,int targetId,int slot){
                var t=automation.Find(targetId);int key=m.id*2+slot;
                if(t==null||!TryConnection(m,t,slot,out var path,out _))return;alive.Add(key);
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
            var gone=retiredLinks;gone.Clear();foreach(var pair in links)if(!alive.Contains(pair.Key)){pair.Value.go.SetActive(false);Destroy(pair.Value.go);gone.Add(pair.Key);}foreach(int key in gone)links.Remove(key);if(gone.Count>0)Physics.SyncTransforms();
        }
        static void UpdateWaterVisual(GameObject go,MachineState m,MachineSpec spec)
        {
            if(!m.IsWater)return;var visual=go.GetComponent<WaterMachineVisual>();if(visual==null){visual=go.AddComponent<WaterMachineVisual>();visual.Initialize(m.kind);}visual.Apply(m,spec);
        }
    }
    public sealed class WaterMachineVisual:MonoBehaviour
    {
        Transform level,vane;TextMeshPro screen;float nextText,levelFraction=-1;int lastSplit=-1;MachineMode lastMode;
        public void Initialize(MachineKind kind){
            foreach(var t in GetComponentsInChildren<Transform>(true)){if(t.name=="Valve tank level")level=t;if(t.name=="Valve ice diverter vane")vane=t;}
            if(kind!=MachineKind.Seller&&kind!=MachineKind.Purifier)return;
            var go=new GameObject("Functional water instrument readout");go.transform.SetParent(transform,false);go.transform.localPosition=kind==MachineKind.Seller?new Vector3(.23f,1.57f,-.256f):new Vector3(.46f,1.09f,-.763f);
            screen=go.AddComponent<TextMeshPro>();screen.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");screen.fontSize=kind==MachineKind.Seller?.48f:.32f;screen.color=new Color(.76f,.9f,.88f);screen.alignment=TextAlignmentOptions.Center;screen.rectTransform.sizeDelta=kind==MachineKind.Seller?new Vector2(.6f,.42f):new Vector2(.35f,.29f);
        }
        public void Apply(MachineState m,MachineSpec s){
            if(level!=null){float fraction=Mathf.Clamp01((float)((m.rawWater+m.pureWater)/Mathf.Max(.001f,s.stock)));if(fraction!=levelFraction){levelFraction=fraction;float h=1.43f*Mathf.Max(.015f,fraction);level.localScale=new Vector3(1,Mathf.Max(.015f,fraction),1);level.localPosition=new Vector3(-.38f,.77f+h*.5f,-.958f);}}
            if(vane!=null&&lastSplit!=m.splitPercent){lastSplit=m.splitPercent;vane.localRotation=Quaternion.Euler(0,Mathf.Lerp(-32,32,m.splitPercent/100f),0);}
            if(screen!=null&&(Time.unscaledTime>=nextText||m.mode!=lastMode)){nextText=Time.unscaledTime+.2f;lastMode=m.mode;screen.text=m.kind==MachineKind.Seller?"DESPACHO\n"+m.soldLitres.ToString("F0")+" L\n$ "+m.revenue.ToString("F2"):"FILTRAÇÃO\n"+m.pureWater.ToString("F1")+" L LIMPA\n"+m.processedLitres.ToString("F0")+" L PURIFICADOS";}
        }
    }
}
