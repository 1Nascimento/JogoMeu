using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace MeltAntarctica
{
    // Thermal saucer: a piloted flying vehicle that hovers over the terrain and melts straight down with a
    // concentrated heat beam from its belly. It reuses the vehicle plumbing (boarding with G, the charging
    // dock, the battery and the shared melt simulation); only flight, the downward beam and its look are its own.
    public sealed partial class AutomationEngine
    {
        // Lowest point of the hull above the saucer's origin and the gap kept between it and the ground.
        // The hull is built at SaucerScale times its base size, so the biggest construction in the catalogue.
        public const float SaucerScale=3,SaucerBelly=.55f*SaucerScale,SaucerClearance=.6f,SaucerRest=SaucerBelly+SaucerClearance,SaucerCeiling=70,SaucerClimb=8,SaucerBeamRange=130;
        sealed class Saucer{public Vector3 wish;public float lift,inputUntil,fireUntil;}
        readonly Dictionary<int,Saucer> saucers=new Dictionary<int,Saucer>();
        Saucer SaucerOf(MachineState m){if(!saucers.TryGetValue(m.id,out var s)){s=new Saucer();saucers[m.id]=s;}return s;}
        public static Vector3 SaucerCabin(MachineState m)=>m.position+Vector3.up*1.1f*SaucerScale;
        public static Vector3 SaucerEmitter(MachineState m)=>m.position+Vector3.down*(SaucerBelly+.05f);
        // The six secondary heat lenses on the belly ring (see the model).
        public static Vector3 SaucerLensDirection(MachineState m,int i)=>Quaternion.Euler(0,m.yaw+i*60,0)*new Vector3(0,-Mathf.Cos(25*Mathf.Deg2Rad),Mathf.Sin(25*Mathf.Deg2Rad));
        public static Vector3 SaucerLens(MachineState m,int i)=>m.position+Quaternion.Euler(0,m.yaw+i*60,0)*new Vector3(0,-.53f*SaucerScale,1.05f*SaucerScale);
        public static Vector3 SaucerImpact(VolumeWorld volume,MachineState m)=>ThermalVehicleImpact(volume,SaucerEmitter(m),Vector3.down,SaucerBeamRange);
        // Highest ground under the hull: the centre and a ring of points at the rim, so it never clips a ridge.
        float SaucerGround(Vector3 at,float radius){float high=float.MinValue;for(int i=-1;i<8;i++){var p=i<0?at:at+Quaternion.Euler(0,i*45,0)*Vector3.forward*radius*.8f;float h=Surface(p,out var floor,out _)?floor.y:IceLandscape.Bedrock(p.x,p.z);high=Mathf.Max(high,h);}return high;}
        // Commands the saucer handles itself; everything else (boarding, aiming the view, linking a dock) is shared.
        bool ApplySaucer(Worker w,MachineState m,Command c,out bool handled){
            handled=true;var s=SaucerOf(m);
            if(c.kind=="auto/operate"){
                if(m.operatorSlot==w.id+1){
                    // Landed and still: the pilot steps out beside the hull.
                    if(m.driveVelocity.magnitude>.5f||m.airborne){m.message="Pouse e pare antes de desembarcar";return false;}
                    m.operatorSlot=0;s.wish=Vector3.zero;s.lift=0;s.fireUntil=0;var exit=m.position+Quaternion.Euler(0,m.yaw,0)*Vector3.right*(Spec(m).radius+1);
                    if(!Surface(exit,out var floor,out _))return false;exit.y=floor.y+1.15f;w.position=exit;Status(m,MachineMode.Idle,"Piloto desembarcou");return true;
                }
                if(m.operatorSlot!=0||FlatDistance(w.position,m.position)>Spec(m).radius+2||Mathf.Abs(w.position.y-m.position.y)>5)return false;
                w.exosuit=0;w.exoMode=0;w.exoBoost=false;w.heating=false;m.operatorSlot=w.id+1;m.on=true;w.position=SaucerCabin(m);Status(m,MachineMode.Idle,"Cabine ocupada · piloto "+(w.id+1));return true;
            }
            if(c.kind=="auto/drive"){
                // position = desired horizontal direction in world space (x,z) and climb (y), each in -1..1.
                if(m.operatorSlot!=w.id+1||!Expedition.Finite(c.position.x)||!Expedition.Finite(c.position.y)||!Expedition.Finite(c.position.z)||!Expedition.Finite(c.yaw))return false;
                var wish=new Vector3(c.position.x,0,c.position.z);s.wish=Vector3.ClampMagnitude(wish,1);s.lift=Mathf.Clamp(c.position.y,-1,1);if(c.mode==1){s.wish=Vector3.zero;s.lift=0;}
                m.aimYaw=Mathf.Repeat(c.yaw,360);s.inputUntil=clock+.3f;
                // Climbing or flying off the pad releases the charging cable by itself.
                if(m.docked&&(s.lift>.1f||s.wish.sqrMagnitude>.01f)){m.docked=false;Status(m,MachineMode.Idle,"Cabo liberado · decolando");}return true;
            }
            if(c.kind=="auto/aim"){if(m.operatorSlot!=w.id+1||!Expedition.Finite(c.yaw)||!Expedition.Finite(c.pitch))return false;w.yaw=c.yaw;w.pitch=Mathf.Clamp(-c.pitch,-85,85);s.fireUntil=c.heat?clock+.3f:0;return true;}
            if(c.kind=="auto/dock"){
                if(m.operatorSlot!=w.id+1)return false;var station=State.Find(m.chargeStation);if(station==null||station.packed||!station.on){m.message="Associe uma estação de recarga ativa";return false;}
                if(m.docked){m.docked=false;Status(m,MachineMode.Idle,"Cabo liberado · pronto para decolar");return true;}
                if(State.machines.Exists(v=>v.id!=m.id&&v.IsVehicle&&v.docked&&v.chargeStation==station.id)){m.message="Plataforma ocupada";return false;}
                // A round hull needs no alignment: pouse on the pad and stop.
                if(FlatDistance(m.position,ThermalVehicleBerth(station))>2.2f||m.airborne||m.driveVelocity.magnitude>1){m.message="Pouse sobre a plataforma e pare para conectar";return false;}
                m.position=ThermalVehicleBerth(station)+Vector3.up*SaucerRest;m.driveVelocity=Vector3.zero;m.docked=true;s.wish=Vector3.zero;s.lift=0;Status(m,MachineMode.Charging,"Pousado · cabo conectado");return true;
            }
            handled=false;return false;
        }
        void SaucerTick(MachineState m,float dt){var spec=Spec(m);var s=SaucerOf(m);m.generatedKW=m.consumedKW=0;
            if(m.vehicleVersion==0){m.vehicleVersion=1;m.autoMode=false;m.hasArea=false;m.operatorSlot=0;m.aimYaw=m.yaw;m.battery=Mathf.Max(m.battery,spec.battery*.5f);m.groundNormal=Vector3.up;}
            var driver=m.operatorSlot>0?game.Player(m.operatorSlot-1):null;if(driver==null)m.operatorSlot=0;
            if(driver!=null&&game.UnlimitedEquipmentEnergy)m.battery=spec.battery;
            if(m.docked){var station=State.Find(m.chargeStation);if(station==null||station.packed)m.docked=false;else{m.position=ThermalVehicleBerth(station)+Vector3.up*SaucerRest;m.driveVelocity=Vector3.zero;m.airborne=false;if(driver!=null)driver.position=SaucerCabin(m);return;}}
            bool powered=m.on&&m.battery>0,controls=driver!=null&&powered&&clock<s.inputUntil;
            // Horizontal: eases toward the requested velocity; a released stick glides to a stop.
            var wish=controls?s.wish*spec.speed:Vector3.zero;var flat=new Vector3(m.driveVelocity.x,0,m.driveVelocity.z);
            flat=Vector3.MoveTowards(flat,wish,(wish.sqrMagnitude>.01f?7:9)*dt);
            // Vertical: climbs and sinks on command and holds its height otherwise; with no power it settles down.
            float climb=controls?s.lift*SaucerClimb:powered?0:-2.5f;float vy=Mathf.MoveTowards(m.driveVelocity.y,climb,9*dt);
            var next=m.position+new Vector3(flat.x,vy,flat.z)*dt;
            // Stays above the ground under the whole hull and inside the oval of the expedition.
            if(IceLandscape.OvalEdge(next.x,next.z)>.97f||Mathf.Abs(next.x)>94-spec.radius||next.z<IceLandscape.Front+2+spec.radius||next.z>IceLandscape.Back-2-spec.radius){next.x=m.position.x;next.z=m.position.z;flat=Vector3.zero;}
            float ground=SaucerGround(next,spec.radius),floor=ground+SaucerBelly+SaucerClearance;
            if(next.y<floor){if(floor-m.position.y>2.5f){next.x=m.position.x;next.z=m.position.z;flat=Vector3.zero;floor=SaucerGround(next,spec.radius)+SaucerBelly+SaucerClearance;}next.y=Mathf.Max(next.y,floor);vy=Mathf.Max(vy,0);}
            float ceiling=Mathf.Max(floor,ground+SaucerCeiling);if(next.y>ceiling){next.y=ceiling;vy=Mathf.Min(vy,0);}
            if(vehicleClear!=null&&!vehicleClear(m.position,next,spec.radius,m.id)){next=m.position;flat=Vector3.zero;vy=0;}
            m.position=next;m.driveVelocity=new Vector3(flat.x,vy,flat.z);m.airborne=m.position.y>floor+.25f;m.groundNormal=Vector3.up;
            m.yaw=Mathf.Repeat(Mathf.MoveTowardsAngle(m.yaw,m.aimYaw,90*dt),360);m.animation=(m.animation+dt*(m.airborne?1:.25f))%10000;
            // Hovering costs power in the air; moving and climbing cost more.
            float load=m.airborne||controls&&(s.lift>0||flat.sqrMagnitude>.01f)?.35f+.65f*Mathf.Clamp01(flat.magnitude/spec.speed+Mathf.Max(0,vy)/SaucerClimb):0;
            float drive=Mathf.Min(m.battery,spec.driveKW*load*dt/3600);m.battery-=drive;State.spentEnergy+=drive;m.consumedKW=drive*3600/dt;
            if(driver!=null){driver.position=SaucerCabin(m);driver.heating=false;driver.exoMode=0;}
            if(!powered||driver==null||clock>=s.fireUntil){Status(m,m.battery<=0?MachineMode.NoEnergy:flat.sqrMagnitude>.01f?MachineMode.Travel:MachineMode.Idle,m.battery<=0?"Bateria vazia · descendo para pousar":driver==null?"Estacionado · aguardando piloto":m.airborne?"Em voo · "+(m.position.y-ground-SaucerBelly).ToString("F0")+" m do solo":"Pousado");m.target=Vector3.zero;return;}
            // The beam melts straight down from the belly through the shared melt simulation.
            float active=Mathf.Min(dt,m.battery*3600/spec.workKW);game.state.volume.heatingPlayer=driver.id;
            // The main emitter takes 40% of the heat; the six secondary lenses fan out 25° around it, so the melted
            // column widens with height instead of piling every beam on the same spot.
            var volume=game.state.volume;float power=spec.workPower*active;
            float removed=volume.Heat(SaucerEmitter(m),Vector3.down,SaucerBeamRange,spec.beamRadius,power*.4f,game.state.secondRegion,game.HeatObstacle,null,false);
            for(int i=0;i<6;i++)removed+=volume.Heat(SaucerLens(m,i),SaucerLensDirection(m,i),SaucerBeamRange,spec.beamRadius*.6f,power*.1f,game.state.secondRegion,game.HeatObstacle,null,false);
            float used=spec.workKW*active/3600;m.battery=Mathf.Max(0,m.battery-used);m.consumedKW+=used*3600/dt;State.spentEnergy+=used;driver.meltedVolume+=removed;
            m.target=SaucerImpact(game.state.volume,m);Status(m,MachineMode.Working,"Feixe térmico concentrado · "+(m.position.y-m.target.y).ToString("F0")+" m");
        }
    }
    public sealed partial class AutomationRules
    {
        // The most expensive construction: flies at up to 16 m/s and melts a 6.5 m wide column from 130 m up.
        static MachineSpec ThermalSaucerSpecification()=>new MachineSpec{title="Disco voador térmico",price=1400000,radius=2.6f*AutomationEngine.SaucerScale,battery=360,speed=16,driveKW=70,workKW=360,workPower=3600,beamRadius=6.5f,range=AutomationEngine.SaucerBeamRange,hoverHeight=12};
    }
    public static partial class AutomationModels
    {
        // A huge flattened hull (radius SaucerRadius) with a glass bridge, a ring of heat vents and lights,
        // three landing legs and an array of heat lenses around the main emitter underneath.
        static Vector2[] Scaled(params Vector2[] profile){const float k=AutomationEngine.SaucerScale;for(int i=0;i<profile.Length;i++)profile[i]*=k;return profile;}
        public static void Saucer(Transform root){
            const float k=AutomationEngine.SaucerScale;var spin=new GameObject("Saucer light ring").transform;spin.SetParent(root,false);
            Lathe("Saucer lower hull",root,Vector3.zero,Scaled(new Vector2(0,-.55f),new Vector2(.55f,-.55f),new Vector2(.75f,-.5f),new Vector2(1.6f,-.32f),new Vector2(2.35f,-.08f),new Vector2(2.6f,0)),Finish("Steel"),72);
            Lathe("Saucer upper hull",root,Vector3.zero,Scaled(new Vector2(2.6f,0),new Vector2(2.4f,.12f),new Vector2(1.7f,.34f),new Vector2(1.15f,.46f),new Vector2(1.05f,.5f),new Vector2(0,.5f)),Finish("White"),72);
            Lathe("Saucer rim band",root,Vector3.zero,Scaled(new Vector2(2.58f,-.06f),new Vector2(2.66f,-.03f),new Vector2(2.66f,.03f),new Vector2(2.58f,.06f)),Finish("Dark"),72);
            foreach(float r in new[]{1.35f,2f})Lathe("Saucer hull panel seam",root,Vector3.zero,Scaled(new Vector2(r,.5f-(r-1.05f)*.27f),new Vector2(r+.03f,.5f-(r+.03f-1.05f)*.27f+.012f),new Vector2(r+.06f,.5f-(r+.06f-1.05f)*.27f)),Finish("Dark"),72);
            Lathe("Saucer bridge canopy",root,new Vector3(0,.48f*k,0),Scaled(new Vector2(1.02f,0),new Vector2(.98f,.22f),new Vector2(.84f,.44f),new Vector2(.6f,.6f),new Vector2(.3f,.68f),new Vector2(0,.7f)),Finish("Glass"),56);
            Lathe("Saucer canopy seal",root,new Vector3(0,.48f*k,0),Scaled(new Vector2(1.08f,-.02f),new Vector2(1.08f,.05f),new Vector2(.98f,.05f)),Finish("Dark"),56);
            for(int i=0;i<8;i++){var a=Quaternion.Euler(0,i*45,0);Beam("Canopy frame rib",root,new[]{a*new Vector3(0,.5f*k,1.0f*k),a*new Vector3(0,.95f*k,.72f*k),a*new Vector3(0,1.16f*k,.1f*k)},.035f*k,Finish("Dark"));}
            Lathe("Saucer antenna mast",root,new Vector3(0,1.17f*k,0),Scaled(new Vector2(.05f,0),new Vector2(.03f,.5f),new Vector2(.06f,.52f),new Vector2(0,.56f)),Finish("Steel"),12);
            // Heat vents around the upper hull: dark louvres with a hot glow inside.
            for(int i=0;i<16;i++){var a=Quaternion.Euler(0,i*22.5f+11.25f,0);var vent=Panel("Saucer heat vent",root,a*new Vector3(0,.2f*k,2.05f*k),new Vector3(.34f*k,.05f*k,.2f*k),Finish("Dark"));vent.transform.localRotation=a*Quaternion.Euler(-14,0,0);var glow=Panel("Saucer vent glow",root,a*new Vector3(0,.215f*k,2.05f*k),new Vector3(.28f*k,.02f*k,.12f*k),Finish("Hot"));glow.transform.localRotation=a*Quaternion.Euler(-14,0,0);}
            // Belly: the main emitter with a ring of secondary lenses that widen the beam.
            Lathe("Saucer heat emitter housing",root,new Vector3(0,-.55f*k,0),Scaled(new Vector2(.3f,-.14f),new Vector2(.45f,-.14f),new Vector2(.6f,-.08f),new Vector2(.62f,0)),Finish("Dark"),40);
            Lathe("Saucer heat emitter lens",root,new Vector3(0,-.68f*k,0),Scaled(new Vector2(0,-.06f),new Vector2(.24f,-.04f),new Vector2(.32f,0)),Finish("Hot"),32);
            for(int i=0;i<6;i++){var at=Quaternion.Euler(0,i*60,0)*new Vector3(0,-.47f*k,1.05f*k);Lathe("Saucer secondary heat lens",root,at,Scaled(new Vector2(0,-.07f),new Vector2(.12f,-.06f),new Vector2(.16f,0)),Finish("Hot"),20);Lathe("Secondary lens shroud",root,at,Scaled(new Vector2(.15f,-.04f),new Vector2(.2f,-.04f),new Vector2(.22f,.02f)),Finish("Dark"),20);}
            for(int i=0;i<24;i++){var at=Quaternion.Euler(0,i*15,0)*new Vector3(0,0,2.5f*k);Lathe("Saucer rim light "+i,spin,at+Vector3.down*.13f*k,Scaled(new Vector2(0,-.06f),new Vector2(.09f,-.05f),new Vector2(.11f,0)),Finish(i%3==0?"Hot":"Teal"),12);}
            // Landing legs: a strut from the hull down to a broad pad.
            foreach(float a in new[]{0f,120f,240f}){var dir=Quaternion.Euler(0,a,0);var foot=dir*new Vector3(0,0,1.25f*k);
                Beam("Saucer landing strut",root,new[]{dir*new Vector3(0,-.3f*k,.9f*k),foot+Vector3.down*.6f*k},.05f*k,Finish("Steel"));
                Lathe("Saucer landing pad",root,foot+Vector3.down*.52f*k,Scaled(new Vector2(0,-.16f),new Vector2(.22f,-.16f),new Vector2(.22f,-.12f),new Vector2(.08f,-.1f),new Vector2(.08f,0)),Finish("Dark"),20);}
        }
    }
    public sealed class ThermalSaucerPresentation:MonoBehaviour
    {
        Transform hull,ring;LineRenderer beam,core;readonly LineRenderer[] lenses=new LineRenderer[6];ParticleSystem downdraft,vapor;TextMeshPro dashboard;float nextText,bank,pitch;
        public void Initialize(){
            ring=transform.Find("Saucer light ring");hull=transform;
            beam=Beam("Saucer thermal beam",new Color(1,.62f,.2f,1),new Color(1,.35f,.1f,.6f));for(int i=0;i<6;i++)lenses[i]=Beam("Saucer secondary beam "+i,new Color(1,.7f,.3f,.85f),new Color(1,.4f,.12f,.35f));core=Beam("Saucer thermal beam core",new Color(1,.97f,.8f,1),new Color(1,.7f,.3f,.85f));
            downdraft=Particles("Saucer thermal downdraft",transform,new Vector3(0,-.7f*AutomationEngine.SaucerScale,0),.9f,9,.5f,120,new Color(.98f,.5f,.2f,.3f),8);
            vapor=Particles("Saucer melt vapor",null,Vector3.zero,1.6f,3,1.2f,160,new Color(.92f,.95f,.98f,.35f),35);vapor.transform.SetParent(transform,false);
            var display=new GameObject("Saucer cockpit instruments");display.transform.SetParent(transform,false);display.transform.localPosition=new Vector3(0,.62f,.72f)*AutomationEngine.SaucerScale;display.transform.localRotation=Quaternion.Euler(28,0,0);dashboard=display.AddComponent<TextMeshPro>();dashboard.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");dashboard.fontSize=.2f;dashboard.rectTransform.sizeDelta=new Vector2(1,.25f);dashboard.alignment=TextAlignmentOptions.Center;dashboard.color=new Color(.82f,.95f,.98f);
        }
        LineRenderer Beam(string name,Color start,Color end){var go=new GameObject(name);go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.useWorldSpace=true;l.positionCount=2;l.numCapVertices=4;l.sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor")??AutomationModels.Finish("Hot");l.startColor=start;l.endColor=end;l.enabled=false;return l;}
        static ParticleSystem Particles(string name,Transform parent,Vector3 at,float life,float speed,float size,int max,Color color,float angle){var go=new GameObject(name);if(parent!=null)go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localRotation=Quaternion.Euler(90,0,0);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;main.startLifetime=life;main.startSpeed=speed;main.startSize=size;main.maxParticles=max;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=color;var emission=ps.emission;emission.rateOverTime=0;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=angle;shape.radius=.25f;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor");ps.Play();return ps;}
        public void Sync(MachineState m,MachineSpec spec,VolumeWorld volume,float elapsed){
            // The hull banks into its motion; the rim lights turn slowly in flight.
            var local=Quaternion.Inverse(Quaternion.Euler(0,m.yaw,0))*new Vector3(m.driveVelocity.x,0,m.driveVelocity.z);float dt=Mathf.Clamp(Time.deltaTime,0,.1f);
            bank=Mathf.Lerp(bank,-local.x/Mathf.Max(1,spec.speed)*14,dt*4);pitch=Mathf.Lerp(pitch,local.z/Mathf.Max(1,spec.speed)*10,dt*4);
            float bob=m.airborne?Mathf.Sin(elapsed*1.1f+m.id)*.12f:0;transform.rotation=Quaternion.Euler(pitch,m.yaw,bank);transform.position=m.position+Vector3.up*bob;
            if(ring!=null)ring.localRotation=Quaternion.Euler(0,m.animation*40,0);
            bool firing=m.on&&!m.docked&&m.mode==MachineMode.Working;beam.enabled=core.enabled=firing;foreach(var l in lenses)l.enabled=firing;
            var emission=downdraft.emission;emission.rateOverTime=firing?60:m.airborne?8:0;var steam=vapor.emission;steam.rateOverTime=firing?45:0;
            if(firing){var start=AutomationEngine.SaucerEmitter(m);var end=m.target.sqrMagnitude>0?m.target:AutomationEngine.SaucerImpact(volume,m);
                beam.SetPosition(0,start);beam.SetPosition(1,end);for(int i=0;i<6;i++){var from=AutomationEngine.SaucerLens(m,i);var lensDir=AutomationEngine.SaucerLensDirection(m,i);var to=from+lensDir*Mathf.Max(1,(from.y-end.y)/Mathf.Cos(25*Mathf.Deg2Rad));if(volume!=null&&volume.Trace(from,lensDir,AutomationEngine.SaucerBeamRange,out var hitPoint,out _))to=hitPoint;lenses[i].SetPosition(0,from);lenses[i].SetPosition(1,to);lenses[i].startWidth=.7f;lenses[i].endWidth=spec.beamRadius*.6f;}beam.startWidth=2.4f;beam.endWidth=spec.beamRadius*1.1f;core.SetPosition(0,start);core.SetPosition(1,end);core.startWidth=.9f;core.endWidth=spec.beamRadius*.45f;
                vapor.transform.position=end+Vector3.up*.3f;vapor.transform.rotation=Quaternion.Euler(-90,0,0);}
            if(Time.unscaledTime<nextText)return;nextText=Time.unscaledTime+.15f;float height=m.position.y-(m.target.sqrMagnitude>0?m.target.y:volume==null?0:volume.SurfaceHeight(m.position.x,m.position.z));
            dashboard.text="BAT "+(m.battery/Mathf.Max(.01f,spec.battery)*100).ToString("F0")+"%   ALT "+height.ToString("F0")+" m\n"+(m.docked?"CHARGING":firing?"BEAM":m.airborne?"FLIGHT":"LANDED")+"   "+m.consumedKW.ToString("F0")+" kW";
        }
    }
}
