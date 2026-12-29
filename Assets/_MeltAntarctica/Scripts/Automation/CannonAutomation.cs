using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public delegate bool VehicleSurface(Vector3 requested,out Vector3 ground,out Vector3 normal);
    public sealed partial class AutomationEngine
    {
        sealed class Turret{public float throttle,steer,inputUntil,fireUntil,targetYaw,targetPitch;public bool brake;}
        readonly Dictionary<int,Turret> turrets=new Dictionary<int,Turret>();
        Turret TurretOf(MachineState m){if(!turrets.TryGetValue(m.id,out var t)){t=new Turret{targetYaw=m.aimYaw,targetPitch=m.aimPitch};turrets[m.id]=t;}return t;}
        public VehicleSurface vehicleSurface;public Func<Vector3,Vector3,float,int,bool> vehicleClear;
        public const float CannonMinPitch=-50,CannonMaxPitch=65;
        public static Vector3 Aim(MachineState m)=>Quaternion.Euler(-m.aimPitch,m.aimYaw,0)*Vector3.forward;
        public static Vector3 Pivot(MachineState m)=>m.Point(new Vector3(0,3.6f,-.65f));
        public static Vector3 Muzzle(MachineState m)=>Pivot(m)+Aim(m)*2.2f;
        public static Vector3 ThermalVehicleCabin(MachineState m)=>m.IsSaucer?SaucerCabin(m):m.Point(new Vector3(0,1.65f,2));
        public static Vector3 ThermalVehicleBerth(MachineState station)=>station.Point(new Vector3(0,.18f,0));
        public static Vector3 ThermalVehicleEmitter(MachineState m,int index)=>Muzzle(m)+Quaternion.Euler(0,m.aimYaw,0)*new Vector3((index-1)*.6f,0,0);
        bool Surface(Vector3 at,out Vector3 floor,out Vector3 normal){if(vehicleSurface!=null)return vehicleSurface(at,out floor,out normal);floor=new Vector3(at.x,game.state.volume.SurfaceHeight(at.x,at.z),at.z);normal=Vector3.up;return true;}
        readonly Vector3[] vehicleContacts=new Vector3[4];static readonly float[] vehicleSides={-1,1};
        bool VehicleSupport(MachineState m,Vector3 at,float yaw,out Vector3 floor,out Vector3 normal){const float length=2.55f,width=1.35f;var rotation=Quaternion.Euler(0,yaw,0);floor=at;normal=Vector3.up;Vector3[] corners=vehicleContacts;int n=0;float high=-100,low=150;
            foreach(float z in vehicleSides)foreach(float x in vehicleSides){if(!Surface(at+rotation*new Vector3(x*width,0,z*length),out var hit,out _))return false;corners[n++]=hit;high=Mathf.Max(high,hit.y);low=Mathf.Min(low,hit.y);}
            var forward=(corners[2]+corners[3]-corners[0]-corners[1])*.5f;var right=(corners[1]+corners[3]-corners[0]-corners[2])*.5f;normal=Vector3.Cross(forward,right).normalized;if(normal.y<0)normal=-normal;
            if(normal.y<.57f||high-low>length*3.2f)return false;floor.y=(corners[0].y+corners[1].y+corners[2].y+corners[3].y)*.25f;return true;
        }
        bool ApplyCannon(Worker w,MachineState m,Command c){if(m.IsSaucer){bool done=ApplySaucer(w,m,c,out bool handled);if(handled)return done;}
            if(c.kind=="auto/vehicleLink"){var station=State.Find(c.target);if(!Own(w,m)||station==null||!station.IsVehicleDock||station.packed||!Own(w,station)||m.docked&&m.chargeStation!=station.id)return false;m.chargeStation=station.id;return true;}
            if(!m.IsCar)return false;
            InitializeManualVehicle(m);
            var t=TurretOf(m);
            if(c.kind=="auto/operate"){
                if(m.operatorSlot==w.id+1){if(m.driveVelocity.magnitude>.5f||m.airborne){m.message="Pare o veículo antes de desembarcar";return false;}m.operatorSlot=0;t.throttle=t.steer=0;t.fireUntil=0;automaticVehicles.Remove(m.id);var exit=m.Point(new Vector3(Spec(m).radius+1,0,0));if(Surface(exit,out var floor,out _))exit.y=floor.y+1.15f;else return false;w.position=exit;Status(m,MachineMode.Idle,m.SelfDriving&&m.hasArea&&!m.taskComplete?"Motorista desembarcou · piloto automático assumindo":"Motorista desembarcou");return true;}
                if(m.operatorSlot!=0||FlatDistance(w.position,m.position)>Spec(m).radius+2||Mathf.Abs(w.position.y-m.position.y)>3.5f)return false;w.exosuit=0;w.exoMode=0;w.exoBoost=false;w.heating=false;m.operatorSlot=w.id+1;m.on=true;m.driveVelocity=Vector3.zero;m.steering=0;t.targetYaw=m.aimYaw;t.targetPitch=m.aimPitch;automaticVehicles.Remove(m.id);w.position=ThermalVehicleCabin(m);Status(m,MachineMode.Idle,"Cabine ocupada · motorista "+(w.id+1));return true;
            }
            if(c.kind=="auto/drive"){if(m.operatorSlot!=w.id+1||!Expedition.Finite(c.position.z)||!Expedition.Finite(c.yaw))return false;t.throttle=Mathf.Clamp(c.position.z,-1,1);t.steer=Mathf.Clamp(c.yaw,-1,1);t.brake=c.mode==1;t.inputUntil=clock+.3f;
                // Driving off the charging bay releases the cable by itself.
                if(m.docked&&!t.brake&&Mathf.Abs(t.throttle)>.1f){m.docked=false;Status(m,MachineMode.Idle,"Cabo liberado · saindo da estação");}return true;}
            if(c.kind=="auto/aim"){if(m.operatorSlot!=w.id+1||!Expedition.Finite(c.yaw)||!Expedition.Finite(c.pitch))return false;w.yaw=c.yaw;w.pitch=Mathf.Clamp(-c.pitch,-85,85);t.targetYaw=Mathf.Repeat(c.yaw,360);t.targetPitch=Mathf.Clamp(c.pitch,CannonMinPitch,CannonMaxPitch);t.fireUntil=c.heat?clock+.25f:0;return true;}
            if(c.kind=="auto/dock"){
                if(m.operatorSlot!=w.id+1)return false;var station=State.Find(m.chargeStation);if(station==null||station.packed||!station.on){m.message="Associe uma estação de recarga ativa";return false;}if(m.docked){m.docked=false;Status(m,MachineMode.Idle,"Cabo liberado · pronto para dirigir");return true;}
                if(State.machines.Exists(v=>v.id!=m.id&&v.IsVehicle&&v.docked&&v.chargeStation==station.id)){m.message="Vaga ocupada";return false;}
                if(FlatDistance(m.position,ThermalVehicleBerth(station))>1.3f||m.driveVelocity.magnitude>.7f||m.airborne||Mathf.Abs(Mathf.DeltaAngle(m.yaw,station.yaw))>12){m.message="Estacione na faixa, alinhe e freie para conectar";return false;}
                m.position=ThermalVehicleBerth(station);m.yaw=station.yaw;m.groundNormal=Vector3.up;m.driveVelocity=Vector3.zero;m.yawVelocity=0;m.docked=true;t.throttle=0;Status(m,MachineMode.Charging,"Estacionado · cabo conectado");return true;
            }return false;
        }
        void InitializeManualVehicle(MachineState m)
        {
            if(m.vehicleVersion!=0)return;
            m.vehicleVersion=1;if(!m.autopilot)m.autoMode=m.hasArea=false;m.operatorSlot=0;m.aimPitch=0;m.aimYaw=m.yaw;
            m.battery=Mathf.Max(m.battery,Spec(m).battery*.5f);m.groundNormal=Vector3.up;
        }
        // Gravity and suspension: keeps the wheels on whatever ground is left under the car.
        void SettleVehicle(MachineState m,float dt){
            bool supported=VehicleSupport(m,m.position,m.yaw,out var floor,out var groundNormal);if(!supported&&Surface(m.position,out floor,out groundNormal))supported=true;
            if(supported){float gap=m.position.y-floor.y;if(gap>.08f){m.fallSpeed=Mathf.Min(25,m.fallSpeed+9.81f*dt);m.position.y=Mathf.Max(floor.y,m.position.y-m.fallSpeed*dt);m.airborne=m.position.y>floor.y+.08f;}else{m.position.y=floor.y;m.fallSpeed=0;m.airborne=false;}if(!m.airborne)m.groundNormal=Vector3.Slerp(m.groundNormal,groundNormal,Mathf.Clamp01(dt*8)).normalized;}
        }
        void Cannon(MachineState m,float dt){if(m.IsSaucer){SaucerTick(m,dt);return;}InitializeManualVehicle(m);var s=Spec(m);var t=TurretOf(m);m.generatedKW=m.consumedKW=0;
            var driver=m.operatorSlot>0?game.Player(m.operatorSlot-1):null;if(driver==null)m.operatorSlot=0;
            if(driver!=null&&game.UnlimitedEquipmentEnergy)m.battery=s.battery;
            if(m.docked){var station=State.Find(m.chargeStation);if(station==null||station.packed)m.docked=false;else{m.position=ThermalVehicleBerth(station);m.driveVelocity=Vector3.zero;m.yawVelocity=0;m.airborne=false;if(driver!=null)driver.position=ThermalVehicleCabin(m);return;}}
            SettleVehicle(m,dt);
            bool controls=driver!=null&&m.on&&m.battery>0&&clock<t.inputUntil&&!m.airborne;float throttle=controls?t.throttle:0,steer=controls?t.steer:0;
            var flatForward=Quaternion.Euler(0,m.yaw,0)*Vector3.forward;float speed=Vector3.Dot(m.driveVelocity,flatForward),target=t.brake?0:throttle*s.speed*(throttle<0?.45f:1);float acceleration=t.brake?8:throttle==0?2.5f:Mathf.Sign(speed)!=Mathf.Sign(target)&&Mathf.Abs(speed)>.1f?6:2.3f;speed=Mathf.MoveTowards(speed,target,acceleration*dt);
            m.steering=Mathf.MoveTowards(m.steering,steer,dt*3);m.yawVelocity=m.steering*30*Mathf.Clamp01(Mathf.Abs(speed)/2)*Mathf.Sign(speed);float yaw=Mathf.Repeat(m.yaw+m.yawVelocity*dt,360);
            Vector3 next=m.position+Quaternion.Euler(0,yaw,0)*Vector3.forward*speed*dt;next.x=Mathf.Clamp(next.x,-94+s.radius,94-s.radius);next.z=Mathf.Clamp(next.z,-48+s.radius,IceLandscape.Back-2-s.radius);
            bool traversable=VehicleSupport(m,next,yaw,out var nextFloor,out var nextNormal)&&Mathf.Abs(nextFloor.y-m.position.y)<.9f+Mathf.Abs(speed)*dt*1.8f;
            if(!m.airborne&&traversable)next.y=nextFloor.y;float oldYaw=m.yaw;m.yaw=yaw;
            if(!traversable||m.airborne||vehicleClear!=null&&!vehicleClear(m.position,next,s.radius,m.id)){next=m.position;speed=0;m.yaw=oldYaw;m.yawVelocity=0;}else m.groundNormal=Vector3.Slerp(m.groundNormal,nextNormal,Mathf.Clamp01(dt*8)).normalized;
            m.driveVelocity=Quaternion.Euler(0,m.yaw,0)*Vector3.forward*speed;m.position=next;m.animation=(m.animation+Mathf.Abs(speed)*dt)%10000;m.wheelAngle=Mathf.Repeat(m.wheelAngle+speed*dt/.62f*Mathf.Rad2Deg,360);
            float drive=Mathf.Min(m.battery,s.driveKW*Mathf.Clamp01(Mathf.Abs(speed)/s.speed)*dt/3600);m.battery-=drive;State.spentEnergy+=drive;m.consumedKW=drive*3600/dt;if(driver!=null){driver.position=ThermalVehicleCabin(m);driver.heating=false;driver.exoMode=0;}
            m.aimYaw=Mathf.Repeat(Mathf.MoveTowardsAngle(m.aimYaw,t.targetYaw,65*dt),360);m.aimPitch=Mathf.MoveTowards(m.aimPitch,t.targetPitch,45*dt);
            if(!m.on||driver==null||clock>=t.fireUntil||m.battery<=0){Status(m,m.battery<=0?MachineMode.NoEnergy:Mathf.Abs(speed)>.1f?MachineMode.Travel:MachineMode.Idle,m.battery<=0?"Bateria vazia · conecte à estação":m.airborne?"Reacomodando as rodas no terreno":driver==null?"Estacionado · aguardando motorista":"Condução manual");return;}
            FireThermalVehicle(m,driver,dt,s.range);
            m.target=ThermalVehicleImpact(game.state.volume,Muzzle(m),Aim(m),s.range);Status(m,MachineMode.Working,"Canhão térmico · disparo manual");
        }
        readonly System.Collections.Generic.List<int> filmCells=new System.Collections.Generic.List<int>();
        float MeltFilm(VolumeWorld volume,int centre,float radius,float heat,Func<Vector3,bool> workMask)
        {
            filmCells.Clear();var g=VolumeWorld.Grid(centre);int r=Mathf.CeilToInt(radius);
            for(int z=Mathf.Max(0,g.z-r);z<=Mathf.Min(VolumeWorld.NZ-1,g.z+r);z++)for(int x=Mathf.Max(0,g.x-r);x<=Mathf.Min(VolumeWorld.NX-1,g.x+r);x++)
            {
                if((x-g.x)*(x-g.x)+(z-g.z)*(z-g.z)>radius*radius)continue;
                for(int y=Mathf.Min(VolumeWorld.NY-1,g.y+1);y>=Mathf.Max(0,g.y-1);y--)
                {
                    int id=VolumeWorld.Id(x,y,z);if(volume.Get(id).Total<=0)continue;
                    // Only the top of the column, and only if nothing stands on it.
                    if((y==VolumeWorld.NY-1||volume.Get(x,y+1,z).Total<=0)&&workMask(VolumeWorld.Center(id)))filmCells.Add(id);
                    break;
                }
            }
            float removed=0;foreach(int id in filmCells)removed+=volume.MeltCell(id,heat/filmCells.Count);return removed;
        }
        float FireThermalVehicle(MachineState m,Worker operatorAccount,float duration,float range,Func<Vector3,bool> workMask=null,int surfaceCell=-1)
        {
            var spec=Spec(m);float active=Mathf.Min(duration,m.battery*3600/spec.workKW),removed=0;
            var volume=game.state.volume;volume.heatingPlayer=operatorAccount?.id??m.owner;
            for(int i=0;i<3;i++)removed+=volume.Heat(ThermalVehicleEmitter(m,i),Aim(m),range,spec.beamRadius,spec.workPower*active/3,game.state.secondRegion,game.HeatObstacle,workMask,operatorAccount!=null&&workMask==null);
            if(removed<=0&&surfaceCell>=0&&workMask!=null&&volume.Get(surfaceCell).Total>0)
            {
                // A thin film over the rock can stay below the surface tracer's density threshold, so the ray goes through it.
                // Spread the same thermal effort over the exposed film the beam covers, only if the ray reaches it.
                var point=VolumeWorld.Center(surfaceCell);
                var origin=Muzzle(m);
                var offset=point-origin;
                float distance=offset.magnitude;
                if(distance>.1f&&distance<=range&&workMask(point))
                {
                    var direction=offset/distance;
                    if((game.HeatObstacle==null||game.HeatObstacle(origin,direction,distance)>=distance-.08f)&&
                       !volume.Trace(origin,direction,Mathf.Max(0,distance-.65f),out _,out _,false))
                        removed=MeltFilm(volume,surfaceCell,spec.beamRadius,spec.workPower*active,workMask);
                }
            }
            float used=spec.workKW*active/3600;m.battery=Mathf.Max(0,m.battery-used);m.consumedKW+=used*3600/duration;State.spentEnergy+=used;
            if(operatorAccount!=null)operatorAccount.meltedVolume+=removed;
            return removed;
        }
        public static Vector3 ThermalVehicleImpact(VolumeWorld volume,Vector3 start,Vector3 direction,float range){if(volume.Trace(start,direction,range,out var hit,out _,false))return hit;var end=start+direction*range;float ground=IceLandscape.Bedrock(end.x,end.z);if(end.y<ground&&direction.y<-.001f)end=start+direction*Mathf.Max(0,(start.y-ground)/-direction.y);end.y=Mathf.Max(ground,end.y);return end;}
        void ThermalVehicleStation(MachineState station,float dt){station.consumedKW=station.generatedKW=0;var power=State.Find(station.plant);if(!station.on||power==null||!power.IsPlant||power.packed||!power.on){Status(station,MachineMode.Waiting,"Conecte a estação a uma usina ativa");return;}bool occupied=false,charging=false;
            foreach(var vehicle in State.machines){if(!vehicle.IsVehicle||vehicle.packed||!vehicle.docked||vehicle.chargeStation!=station.id)continue;occupied=true;float need=Mathf.Min(Spec(vehicle).battery-vehicle.battery,Mathf.Min(Mathf.Min(Spec(station).chargeKW,Spec(power).outputKW)*dt/3600,Mathf.Max(0,power.energy-EnergyFloor(power,station))));if(need>0){power.energy-=need;vehicle.battery+=need;power.consumedKW+=need*3600/dt;station.consumedKW+=need*3600/dt;charging=true;}Status(vehicle,MachineMode.Charging,vehicle.battery>=Spec(vehicle).battery-.001f?"Bateria cheia · pronto para dirigir":need>0?"Estacionado · recarregando":"Aguardando energia da usina");}Status(station,charging?MachineMode.Working:MachineMode.Idle,charging?"Recarga veicular ativa":occupied?"Vaga ocupada":"Vaga livre");
        }
    }
}
