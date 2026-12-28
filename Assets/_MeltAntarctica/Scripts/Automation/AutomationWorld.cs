using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed class AutomationActor:MonoBehaviour {public int id;public MachineKind kind;}
    public sealed partial class AutomationWorld:MonoBehaviour
    {
        sealed class Actor {public GameObject go;public MachineKind kind;public int bend;public Transform head,bed;public List<Transform> wheels=new List<Transform>();public List<Quaternion> wheelBase=new List<Quaternion>();public List<bool> rotor=new List<bool>();public List<float> wheelAngle=new List<float>();public List<GameObject> load=new List<GameObject>();public TextMeshPro label,panel;public AudioSource sound;public ParticleSystem particles;public LineRenderer beam;public Transform turret,barrel;public Material belt;public Vector3 previous;public float battery,dumpUntil,motion,nextText,beltMotion=float.NaN;public string lastMessage;public MachineMode lastMode;public double cargo;public bool moving,charging,initialized;public Vector3 renderedArea;public float renderedRadius,nextAreaSample,nextAreaFallback;public bool areaGeometry,areaDirty;}
        readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();readonly Dictionary<int,GameObject> cargo=new Dictionary<int,GameObject>();readonly Queue<GameObject> pool=new Queue<GameObject>();
        readonly Dictionary<int,LineRenderer> areas=new Dictionary<int,LineRenderer>();readonly Dictionary<int,TextMeshPro> areaLabels=new Dictionary<int,TextMeshPro>();
        ExpeditionState state;float effects=1;Camera viewer;Vector3 soundViewerPosition;Material extractionLine,cleaningLine,thermalLine;public bool authoritative=true;public int ActorCount=>actors.Count;public int VisibleLots=>cargo.Count;public int AreaRefreshes{get;private set;}
        readonly RaycastHit[] groundHits=new RaycastHit[64],movementHits=new RaycastHit[128];
        readonly HashSet<int> liveActors=new HashSet<int>(),liveLots=new HashSet<int>();readonly List<int> removedActors=new List<int>();readonly List<MachineState> audibleMachines=new List<MachineState>();System.Comparison<MachineState> soundOrder;
        int CompareSounds(MachineState a,MachineState b)=>viewer==null?a.id.CompareTo(b.id):(a.position-soundViewerPosition).sqrMagnitude.CompareTo((b.position-soundViewerPosition).sqrMagnitude);
        public void SetEffects(float value,Camera camera){effects=value;viewer=camera;}
        public void Bind(AutomationEngine engine){engine.vehicleSurface=VehicleGround;engine.vehicleClear=VehicleSweep;engine.navigation.ground=Ground;engine.navigation.incremental=true;engine.supportGround=SupportGround;engine.sceneClear=Clear;engine.placementClear=PlaceClear;engine.connectionClear=ConnectionClear;engine.connectionRoute=TryConnection;engine.connectionsChanged=InvalidateConnections;ObserveTerrain();}
        public bool Ground(Vector3 requested,out Vector3 point,out bool firm)
            =>Surface(requested,.78f,out point,out firm);
        public bool SupportGround(Vector3 requested,out Vector3 point,out bool firm)
            =>Surface(requested,.03f,out point,out firm);
        bool Surface(Vector3 requested,float normalY,out Vector3 point,out bool firm)
        {
            GamePerformance.GroundQueries++;
            point=requested;firm=false;if(requested.x<-95||requested.x>95||requested.z<-58||requested.z>IceLandscape.Back-1)return false;
            var hits=groundHits;int count=Physics.RaycastNonAlloc(requested+Vector3.up*1.3f,Vector3.down,hits,160,~0,QueryTriggerInteraction.Ignore);if(count==hits.Length){hits=Physics.RaycastAll(requested+Vector3.up*1.3f,Vector3.down,160,~0,QueryTriggerInteraction.Ignore);count=hits.Length;}float highest=-100;
            for(int i=0;i<count;i++){var hit=hits[i];if(hit.collider.GetComponentInParent<AutomationActor>()!=null||hit.collider.GetComponentInParent<CharacterController>()!=null||hit.collider.attachedRigidbody!=null||hit.normal.y<normalY)continue;if(hit.point.y<=highest)continue;
                if(hit.collider.GetComponentInParent<AutomationConnectionActor>()!=null)continue;highest=hit.point.y;point=hit.point;var foot=hit.collider.GetComponent<FootstepMaterial>();firm=foot!=null&&(foot.surface==FootSurface.Ground||foot.surface==FootSurface.Metal);
            }return highest>-99;
        }
        bool Clear(Vector3 from,Vector3 to,float radius,int id)
        {
            Vector3 move=to-from;float length=move.magnitude;if(length<.00001f)return true;
            var hits=movementHits;int count=Physics.CapsuleCastNonAlloc(from+Vector3.up*(radius+.11f),from+Vector3.up*Mathf.Max(radius+.11f,1.8f-radius),radius,move/length,hits,length,~0,QueryTriggerInteraction.Ignore);if(count==hits.Length){hits=Physics.CapsuleCastAll(from+Vector3.up*(radius+.11f),from+Vector3.up*Mathf.Max(radius+.11f,1.8f-radius),radius,move/length,length,~0,QueryTriggerInteraction.Ignore);count=hits.Length;}
            for(int i=0;i<count;i++){var hit=hits[i];var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&(actor.id==id||actor.kind==MachineKind.Breaker||actor.kind==MachineKind.AdvancedBreaker||actor.kind==MachineKind.ThermalDrone||actor.kind==MachineKind.AdvancedThermalDrone))continue;return false;}return true;
        }
        bool PlaceClear(Vector3 p,float radius,int id)
        {
            var kind=state?.automation?.Find(id)?.kind;float height=kind==MachineKind.Plant||kind==MachineKind.AdvancedPlant?3.3f:kind==MachineKind.Belt?1.1f:1.6f;
            foreach(var collider in Physics.OverlapCapsule(p+Vector3.up*(radius+.13f),p+Vector3.up*(height-radius),radius,~0,QueryTriggerInteraction.Ignore)){
                var actor=collider.GetComponentInParent<AutomationActor>();if(actor!=null)continue;if(collider.GetComponentInParent<CharacterController>()!=null)continue;return false;
            }return true;
        }
        Actor Create(MachineState m)
        {
            var go=AutomationModels.Build(m.kind,m.bend);go.transform.SetParent(transform,false);go.name="Automation #"+m.id+" "+m.kind;var marker=go.AddComponent<AutomationActor>();marker.id=m.id;marker.kind=m.kind;
            var a=new Actor{go=go,kind=m.kind,bend=m.bend,previous=m.position};
            if(m.IsRobot){var box=go.AddComponent<BoxCollider>();box.center=new Vector3(0,.65f,0);box.size=new Vector3(m.kind==MachineKind.AdvancedBreaker?1.65f:1.2f,1.2f,m.kind==MachineKind.AdvancedBreaker?2.4f:1.8f);var body=go.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
            else if(m.IsPlant){foreach(float x in new[]{-1f,1f}){var box=go.AddComponent<BoxCollider>();box.center=new Vector3(x*(m.kind==MachineKind.AdvancedPlant?1.2f:.9f),1.6f,.25f);box.size=new Vector3(m.kind==MachineKind.AdvancedPlant?1.8f:1.4f,2.9f,m.kind==MachineKind.AdvancedPlant?3.7f:2.9f);}}
            else if(m.IsDrone){}
            else if(m.IsSaucer){const float k=AutomationEngine.SaucerScale;var hull=go.AddComponent<BoxCollider>();hull.center=new Vector3(0,-.1f,0)*k;hull.size=new Vector3(4.6f,.8f,4.6f)*k;var dome=go.AddComponent<BoxCollider>();dome.center=new Vector3(0,.7f,0)*k;dome.size=new Vector3(1.9f,.7f,1.9f)*k;var body=go.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
            else if(m.IsVehicle){var hull=go.AddComponent<BoxCollider>();hull.center=new Vector3(0,1.8f,0);hull.size=new Vector3(3.5f,2.9f,7.6f);var body=go.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
            else if(m.IsVehicleDock){var deck=go.AddComponent<BoxCollider>();deck.center=new Vector3(0,.09f,0);deck.size=new Vector3(6.8f,.18f,10);var cabinet=go.AddComponent<BoxCollider>();cabinet.center=new Vector3(-2.8f,1,2.8f);cabinet.size=new Vector3(.9f,1.65f,.8f);foreach(float side in new[]{-1f,1f})foreach(float z in new[]{-4.5f,4.5f}){var bollard=go.AddComponent<BoxCollider>();bollard.center=new Vector3(side*3,.45f,z);bollard.size=new Vector3(.16f,.9f,.16f);}}

            else if(m.IsDroneStation){var deck=go.AddComponent<BoxCollider>();deck.center=new Vector3(0,.16f,0);deck.size=new Vector3(3.9f,.32f,3.9f);var cabinet=go.AddComponent<BoxCollider>();cabinet.center=new Vector3(2.15f,.85f,0);cabinet.size=new Vector3(.5f,1.4f,.9f);}
            else if(m.IsWater){var box=go.AddComponent<BoxCollider>();float h=WaterHeight(m.kind);box.center=new Vector3(0,h*.5f,0);box.size=m.kind==MachineKind.Pipe?new Vector3(.32f,.24f,5):new Vector3(m.kind==MachineKind.Seller?1.5f:1.8f,h,1.6f);if(m.kind==MachineKind.Pipe)box.center=new Vector3(0,.62f,0);}
            else for(int i=0;i<10;i++){Vector3 p=AutomationPorts.BeltLocal((i+.5f)/10,m.bend),direction=AutomationPorts.BeltLocal((i+1)/10f,m.bend)-AutomationPorts.BeltLocal(i/10f,m.bend);var segment=new GameObject("Conveyor collision");segment.transform.SetParent(go.transform,false);segment.transform.localPosition=p-Vector3.up*.12f;segment.transform.localRotation=Quaternion.LookRotation(direction);var box=segment.AddComponent<BoxCollider>();box.size=new Vector3(1.2f,.36f,.52f);}
            foreach(var t in go.GetComponentsInChildren<Transform>(true)){
                if(t.name=="Valve working head")a.head=t;if(t.name=="Valve cannon turret")a.turret=t;if(t.name=="Valve cannon barrel")a.barrel=t;if(t.name=="Valve dump bed")a.bed=t;
                if(t.name.StartsWith("Fan ")){a.wheels.Add(t);a.wheelBase.Add(t.localRotation);a.rotor.Add(t.name.Contains("rotor"));a.wheelAngle.Add(float.NaN);}if(t.name.StartsWith("Load ice ")||t.name.StartsWith("Load snow "))a.load.Add(t.gameObject);
            }
            foreach(var renderer in go.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.sharedMaterial==AutomationModels.Finish("Belt")){a.belt=new Material(renderer.sharedMaterial);renderer.sharedMaterial=a.belt;}

            if(m.IsDrone){var beamObject=new GameObject("Thermal beam");beamObject.transform.SetParent(go.transform,false);a.beam=beamObject.AddComponent<LineRenderer>();a.beam.useWorldSpace=true;a.beam.positionCount=2;a.beam.numCapVertices=4;a.beam.sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor")??AutomationModels.Finish("Hot");a.beam.startColor=new Color(1,.62f,.25f,.75f);a.beam.endColor=new Color(1,.3f,.1f,.25f);a.beam.enabled=false;
                var effect=new GameObject("Thermal downdraft");effect.transform.SetParent(go.transform,false);effect.transform.localPosition=new Vector3(0,.15f,0);effect.transform.localRotation=Quaternion.Euler(90,0,0);a.particles=effect.AddComponent<ParticleSystem>();var main=a.particles.main;main.playOnAwake=false;main.startLifetime=.6f;main.startSpeed=3.2f;main.startSize=.18f;main.maxParticles=60;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.98f,.5f,.2f,.28f);var emission=a.particles.emission;emission.rateOverTime=0;var shape=a.particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=14;shape.radius=.12f;a.particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor");a.particles.Play();}
            a.label=Text("Live machine identification",go.transform,new Vector3(0,m.IsPlant?3.65f:m.IsWater?WaterHeight(m.kind)+.4f:1.85f,0),m.IsPlant?2.8f:2.4f);
            if(m.IsPlant){float width=m.kind==MachineKind.AdvancedPlant?4.6f:3.6f;a.panel=Text("Integrated live stock and power display",go.transform,new Vector3(width*.36f,1.34f,-1.115f),.45f);a.panel.fontSize=.43f;a.panel.rectTransform.sizeDelta=new Vector2(.45f,.35f);}
            a.sound=go.AddComponent<AudioSource>();a.sound.playOnAwake=false;a.sound.loop=true;a.sound.spatialBlend=1;a.sound.dopplerLevel=0;a.sound.minDistance=2;a.sound.maxDistance=19;a.sound.rolloffMode=AudioRolloffMode.Linear;
            if(m.IsRobot){var effect=new GameObject(m.IsBreaker?"Mechanical ice chips":"Thermal hot air");effect.transform.SetParent(a.head==null?go.transform:a.head,false);effect.transform.localPosition=new Vector3(0,0,.95f);a.particles=effect.AddComponent<ParticleSystem>();var main=a.particles.main;main.playOnAwake=false;main.startLifetime=.55f;main.startSpeed=m.IsBreaker?2.3f:1.6f;main.startSize=m.IsBreaker?.07f:.13f;main.maxParticles=40;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=m.IsBreaker?.75f:0;main.startColor=m.IsBreaker?new Color(.55f,.8f,.94f):new Color(.98f,.5f,.2f,.24f);var emission=a.particles.emission;emission.rateOverTime=0;var shape=a.particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=m.IsBreaker?23:12;shape.radius=.1f;var pr=a.particles.GetComponent<ParticleSystemRenderer>();
                if(m.IsBreaker){var source=AutomationModels.Cargo(go.transform);source.name="Hidden particle geometry";source.SetActive(false);pr.renderMode=ParticleSystemRenderMode.Mesh;pr.mesh=source.GetComponent<MeshFilter>().sharedMesh;pr.sharedMaterial=AutomationModels.Finish("Ice");}else pr.sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor");a.particles.Play();
            }return a;
        }
        static TextMeshPro Text(string name,Transform parent,Vector3 position,float width)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;var text=go.AddComponent<TextMeshPro>();text.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");text.fontSize=1.35f;text.color=new Color(.82f,.95f,.98f);text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(width,.9f);return text;
        }
        public void Sync(ExpeditionState expedition)
        {
            state=expedition;var automation=state.automation;if(automation==null)return;UpdateConnectionLayout(automation);float now=Time.unscaledTime;bool sampledArea=false;var alive=liveActors;alive.Clear();var soundCandidates=audibleMachines;soundCandidates.Clear();float blend=1-Mathf.Exp(-Time.deltaTime*14);if(viewer!=null)soundViewerPosition=viewer.transform.position;
            foreach(var m in automation.machines){if(m.packed)continue;alive.Add(m.id);if(actors.TryGetValue(m.id,out var stale)&&(stale.bend!=m.bend||stale.kind!=m.kind)){DestroyActor(stale);actors.Remove(m.id);}
                if(!actors.TryGetValue(m.id,out var a)){a=Create(m);actors[m.id]=a;}
                var pose=a.go.transform;var rotation=RobotRotation(m);if(authoritative||!a.initialized){if(!a.initialized||!pose.position.Equals(m.position)||!pose.rotation.Equals(rotation))pose.SetPositionAndRotation(m.position,rotation);a.motion=m.animation;}else{pose.position=Vector3.Lerp(pose.position,m.position,blend);pose.rotation=Quaternion.Slerp(pose.rotation,rotation,blend);a.motion=Mathf.Lerp(a.motion,m.animation,blend);}a.initialized=true;var s=automation.rules.specs[(int)m.kind];
                float travel=Vector3.Distance(a.previous,a.go.transform.position);a.moving=travel>.0001f;a.charging=m.mode==MachineMode.Charging&&m.battery>a.battery+.000001f;if(m.mode==MachineMode.Unloading&&m.cargo<a.cargo-.000001)a.dumpUntil=Time.unscaledTime+.22f;a.battery=m.battery;a.cargo=m.cargo;bool working=m.on&&m.mode==MachineMode.Working;bool airborne=m.IsDrone&&(m.mode==MachineMode.Travel||m.mode==MachineMode.Working||m.mode==MachineMode.Returning||a.moving);
                if(a.turret!=null)a.turret.localRotation=Quaternion.Euler(0,Mathf.DeltaAngle(m.yaw,m.aimYaw),0);if(a.barrel!=null)a.barrel.localRotation=Quaternion.Euler(-m.aimPitch,0,0);
                if(m.IsCannon&&a.beam!=null){a.beam.enabled=working;if(working){Vector3 from=a.barrel!=null?a.barrel.position+a.barrel.forward*2.3f:AutomationEngine.Muzzle(m);a.beam.SetPosition(0,from);a.beam.SetPosition(1,m.target);float width=s.beamRadius*(.3f+.04f*Mathf.Sin(state.elapsed*31));a.beam.startWidth=width*.25f;a.beam.endWidth=width;if(a.particles!=null)a.particles.transform.position=m.target;}}
                else if(a.beam!=null){a.beam.enabled=working;if(working){Vector3 from=a.go.transform.position+Vector3.up*.18f;float floor=state.volume.SurfaceHeight(from.x,from.z);a.beam.SetPosition(0,from);a.beam.SetPosition(1,new Vector3(from.x,Mathf.Min(from.y-.2f,floor),from.z));float width=s.beamRadius*(.45f+.05f*Mathf.Sin(state.elapsed*23));a.beam.startWidth=width*.35f;a.beam.endWidth=width;}}
                for(int i=0;i<a.wheels.Count;i++){float angle=m.IsDrone?(airborne?state.elapsed*2200+i*17:0):a.rotor[i]&&working?state.elapsed*720:a.motion*(m.kind==MachineKind.Belt?636:m.kind==MachineKind.AdvancedBreaker?169:185);if(angle!=a.wheelAngle[i]){a.wheelAngle[i]=angle;a.wheels[i].localRotation=a.wheelBase[i]*Quaternion.AngleAxis(angle,Vector3.up);}}
                if(a.head!=null){Vector3 aim=m.target-(m.position+Vector3.up*.95f);float pitch=working?-Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg:0;a.head.localRotation=Quaternion.Euler(pitch+(m.IsBreaker&&working?Mathf.Sin(state.elapsed*43)*2:0),0,0);}
                if(a.bed!=null)a.bed.localRotation=Quaternion.Euler(m.mode==MachineMode.Unloading?-24+Mathf.Sin(state.elapsed*9)*2:0,0,0);
                for(int i=0;i<a.load.Count;i++){bool visible=m.cargo>s.cargo*(i/(double)a.load.Count);if(a.load[i].activeSelf!=visible)a.load[i].SetActive(visible);}
                if(a.belt!=null&&a.beltMotion!=a.motion){a.beltMotion=a.motion;a.belt.SetTextureOffset("_BaseMap",new Vector2(0,-a.motion));}
                if(a.particles!=null&&working)a.particles.Emit(m.IsBreaker||m.IsDrone?2:1);
                // A label farther than 12 m is hidden below, so its text is not rebuilt until it is shown
                // again; it then refreshes in the same frame it appears. The plant's own panel keeps updating.
                bool labelShown=viewer==null||(soundViewerPosition-m.position).sqrMagnitude<144;
                if((labelShown||a.panel!=null)&&(Time.unscaledTime>=a.nextText||a.lastMessage!=m.message||a.lastMode!=m.mode)){a.nextText=Time.unscaledTime+.2f;a.lastMessage=m.message;a.lastMode=m.mode;string label=s.title+"  #"+m.id+"\n"+m.message;
                if(m.IsPlant)label+="\n"+m.stock.ToString("F1")+" m³  ·  "+m.energy.ToString("F2")+" kWh\nUsando "+m.consumedKW.ToString("F0")+" de "+s.outputKW.ToString("F0")+" kW";
                if(a.panel!=null)a.panel.text="ICE "+m.stock.ToString("F1")+" m³\n"+m.energy.ToString("F2")+" kWh\n"+m.consumedKW.ToString("F0")+" / "+s.outputKW.ToString("F0")+" kW";
                else if(m.kind==MachineKind.Seller)label+="\n$ "+m.saleRate.ToString("N0")+" por minuto";else if(m.IsWaterPlant)label+="\n"+m.stock.ToString("F1")+" m³ de gelo";else if(m.IsWater)label+="\n"+m.processedLitres.ToString("N0")+" L purificados";else if(m.IsMobile||m.IsVehicle)label+="\n"+m.battery.ToString("F2")+" kWh"+(m.IsBreaker?"  ·  "+m.cargo.ToString("F1")+" m³":"");
                if(m.IsVehicleDock)label+="\n"+m.consumedKW.ToString("F0")+" kW de recarga";a.label.text=label;}
                if(m.IsVehicle&&a.go.TryGetComponent<ThermalVehiclePresentation>(out var vehicle))vehicle.Sync(m,s,state.volume,state.elapsed);if(m.IsSaucer&&a.go.TryGetComponent<ThermalSaucerPresentation>(out var saucerView))saucerView.Sync(m,s,state.volume,state.elapsed);UpdateWaterVisual(a.go,m,s);if(viewer!=null){bool visible=(soundViewerPosition-m.position).sqrMagnitude<144;if(visible)a.label.transform.rotation=viewer.transform.rotation;if(a.label.gameObject.activeSelf!=visible)a.label.gameObject.SetActive(visible);}
                soundCandidates.Add(m);a.previous=a.go.transform.position;
                if(m.hasArea){
                    bool changed=!a.areaGeometry||!a.renderedArea.Equals(m.area)||a.renderedRadius!=m.areaRadius;
                    if(changed||!sampledArea&&now>=a.nextAreaSample&&(a.areaDirty||now>=a.nextAreaFallback||collisionTerrain==null)){
                        Area(m);a.renderedArea=m.area;a.renderedRadius=m.areaRadius;a.areaGeometry=true;a.areaDirty=false;a.nextAreaSample=now+.5f;a.nextAreaFallback=now+3;sampledArea=true;
                    }
                    if(areas.TryGetValue(m.id,out var ring)){if(!ring.gameObject.activeSelf)ring.gameObject.SetActive(true);if(viewer!=null)areaLabels[m.id].transform.rotation=viewer.transform.rotation;}
                }else{a.areaGeometry=false;if(areas.TryGetValue(m.id,out var ring)&&ring.gameObject.activeSelf)ring.gameObject.SetActive(false);}
            }
            var gone=removedActors;gone.Clear();foreach(var pair in actors)if(!alive.Contains(pair.Key)){DestroyActor(pair.Value);gone.Add(pair.Key);if(areas.TryGetValue(pair.Key,out var ring))ring.gameObject.SetActive(false);}foreach(int id in gone)actors.Remove(id);
            if(soundOrder==null)soundOrder=CompareSounds;soundCandidates.Sort(soundOrder);
            for(int i=0;i<soundCandidates.Count;i++){var m=soundCandidates[i];var a=actors[m.id];int clip=!m.on?-1:m.IsPlant?(m.generatedKW>0?4:-1):m.kind==MachineKind.Belt?(m.mode==MachineMode.Working?1:-1):m.IsDrone?(m.mode==MachineMode.Working||m.mode==MachineMode.Travel||m.mode==MachineMode.Returning?6:a.charging?5:-1):m.IsCannon?(m.mode==MachineMode.Working?8:a.moving?0:-1):m.mode==MachineMode.Working?(m.kind==MachineKind.WaterMelter?8:m.kind==MachineKind.Purifier?9:m.IsWater?10:m.IsBreaker?2:6):Time.unscaledTime<a.dumpUntil?3:a.charging?5:a.moving?0:-1;
                if(i>=8||viewer!=null&&(soundViewerPosition-m.position).sqrMagnitude>361)clip=-1;
                if(clip<0){if(a.sound.isPlaying)a.sound.Stop();continue;}var sound=AutomationSounds.Clip(clip);if(a.sound.clip!=sound){a.sound.Stop();a.sound.clip=sound;}a.sound.volume=(clip==2?.2f:clip==4||clip==3?.16f:clip==5?.1f:.12f)*effects;if(!a.sound.isPlaying)a.sound.Play();
            }
            var lotsAlive=liveLots;lotsAlive.Clear();foreach(var lot in automation.lots){var belt=automation.Find(lot.belt);if(belt==null||belt.packed)continue;lotsAlive.Add(lot.id);if(!cargo.TryGetValue(lot.id,out var visual)){visual=pool.Count>0?pool.Dequeue():AutomationModels.Cargo(transform);visual.SetActive(true);cargo[lot.id]=visual;}visual.transform.position=belt.Point(AutomationPorts.BeltLocal(lot.progress,belt.bend))+Vector3.up*.22f;visual.transform.rotation=Quaternion.Euler(0,belt.yaw+lot.id*31,0);visual.transform.localScale=Vector3.one*(.7f+Mathf.Pow((float)(lot.ice/automation.rules.lotSize),1f/3)*.4f);}
            Physics.SyncTransforms();using(GamePerformance.Plumbing.Auto())SyncConnections(automation);gone.Clear();foreach(var pair in cargo)if(!lotsAlive.Contains(pair.Key)){pair.Value.SetActive(false);if(pool.Count<128)pool.Enqueue(pair.Value);else Destroy(pair.Value);gone.Add(pair.Key);}foreach(int id in gone)cargo.Remove(id);
        }
        void Area(MachineState m)
        {
            AreaRefreshes++;
            if(!areas.TryGetValue(m.id,out var line)){
                var go=new GameObject("Marked "+(m.IsBreaker?"extraction":"cleaning")+" area #"+m.id);go.transform.SetParent(transform,false);line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.positionCount=64;line.widthMultiplier=.035f;
                if(extractionLine==null){extractionLine=new Material(Shader.Find("Universal Render Pipeline/Unlit"));extractionLine.color=new Color(1,.55f,.12f);cleaningLine=new Material(Shader.Find("Universal Render Pipeline/Unlit"));cleaningLine.color=new Color(.15f,.65f,1);thermalLine=new Material(Shader.Find("Universal Render Pipeline/Unlit"));thermalLine.color=new Color(1,.24f,.18f);}line.sharedMaterial=m.IsBreaker?extractionLine:thermalLine;areas[m.id]=line;areaLabels[m.id]=Text("Area purpose",go.transform,Vector3.zero,4);
            }
            line.gameObject.SetActive(true);for(int i=0;i<64;i++){float a=i*Mathf.PI/32;Vector3 p=m.area+new Vector3(Mathf.Cos(a)*m.areaRadius,0,Mathf.Sin(a)*m.areaRadius);if(Ground(p,out var floor,out _))p.y=floor.y;line.SetPosition(i,p+Vector3.up*.05f);}
            var text=areaLabels[m.id];text.text=(m.IsBreaker?"EXTRAÇÃO MECÂNICA":"LIMPEZA TÉRMICA")+"  #"+m.id;Vector3 center=m.area;if(Ground(center,out var surface,out _))center=surface;text.transform.position=center+Vector3.up*.4f;if(viewer!=null)text.transform.rotation=viewer.transform.rotation;
        }
        static Quaternion RobotRotation(MachineState m)=>m.IsVehicle?m.Rotation:Quaternion.Euler(0,m.yaw,0);
        void DestroyActor(Actor a){a.go.SetActive(false);if(a.belt!=null)Destroy(a.belt);Destroy(a.go);}
        void OnDestroy(){ReleaseConnectionObserver();foreach(var a in actors.Values)if(a.belt!=null)Destroy(a.belt);if(extractionLine!=null)Destroy(extractionLine);if(cleaningLine!=null)Destroy(cleaningLine);if(thermalLine!=null)Destroy(thermalLine);}
    }
    public static class AutomationSounds
    {
        static readonly Dictionary<int,AudioClip> clips=new Dictionary<int,AudioClip>();
        public static AudioClip Clip(int kind)
        {
            if(clips.TryGetValue(kind,out var cached)&&cached!=null)return cached;const int rate=22050;int count=rate*2;var data=new float[count];var random=new System.Random(710+kind);float filtered=0;
            for(int i=0;i<count;i++){float t=i/(float)rate,noise=(float)random.NextDouble()*2-1;filtered=Mathf.Lerp(filtered,noise,kind==2?.38f:.045f);float hum=Mathf.Sin(t*Mathf.PI*2*(kind==0?83:kind==1?64:kind==4?43:kind==5?240:kind==7?195:kind==8?55:kind==9?145:kind==10?96:117));
                float pulse=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI*2*(kind==2?13:kind==3?4:2))),kind==2?12:4);
                data[i]=kind==2?(filtered*.47f+noise*.12f)*pulse:kind==3?noise*.3f*pulse+hum*.04f:kind==6?filtered*.35f+Mathf.Sin(t*2*Mathf.PI*410)*.035f:kind==5?hum*.06f*(.6f+pulse*.4f):filtered*.15f+hum*.07f+Mathf.Sin(t*Mathf.PI*2*(kind==4?86:166))*.025f;
                float edge=Mathf.Min(1,Mathf.Min(i,count-1-i)/(rate*.015f));data[i]*=edge;
            }
            double energy=0;float peak=0;foreach(float sample in data){energy+=sample*sample;peak=Mathf.Max(peak,Mathf.Abs(sample));}float gain=Mathf.Min(.14f/Mathf.Max(.0001f,(float)System.Math.Sqrt(energy/count)),.8f/Mathf.Max(.0001f,peak));for(int i=0;i<data.Length;i++)data[i]*=gain;
            var result=AudioClip.Create(new[]{"Crawler traction","Conveyor drive","Brittle impact extraction","Ice bucket unloading","Glacial crystal processor","Dock contact charging","Thermal robot airflow","Snow suction","Industrial melting chamber","Water purification","Liquid pumping"}[kind],count,1,rate,false);result.SetData(data,0);clips[kind]=result;return result;
        }
    }
}
