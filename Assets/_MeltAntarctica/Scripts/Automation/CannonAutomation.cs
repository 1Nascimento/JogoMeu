using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Thermal cannons: a player operates the turret (aim + fire), or the advanced model
    // clears its marked area on its own. Firing draws plant energy and pays like manual
    // melting; it never yields ice or water.
    public sealed partial class AutomationEngine
    {
        sealed class Turret {public float targetYaw,targetPitch,fireUntil,nextSearch;public bool hasTarget;public Vector3 target;}
        readonly Dictionary<int,Turret> turrets=new Dictionary<int,Turret>();readonly List<KeyValuePair<float,Vector3>> cannonChoices=new List<KeyValuePair<float,Vector3>>();
        Turret TurretOf(MachineState m){if(!turrets.TryGetValue(m.id,out var t)){t=new Turret{targetYaw=m.aimYaw,targetPitch=m.aimPitch};turrets[m.id]=t;}return t;}
        public static Vector3 Aim(MachineState m)=>Quaternion.Euler(-m.aimPitch,m.aimYaw,0)*Vector3.forward;
        public static Vector3 Pivot(MachineState m)=>m.position+Vector3.up*(m.kind==MachineKind.AdvancedThermalCannon?1.75f:1.45f);
        public static Vector3 Muzzle(MachineState m)=>Pivot(m)+Aim(m)*(m.kind==MachineKind.AdvancedThermalCannon?2.3f:1.8f);
        public const float CannonMinPitch=-12,CannonMaxPitch=65;
        bool ApplyCannon(Worker w,MachineState m,Command c)
        {
            if(c.kind=="auto/operate"){
                if(m.operatorSlot==w.id+1){m.operatorSlot=0;TurretOf(m).fireUntil=0;Status(m,MachineMode.Idle,"Controle liberado");return true;}
                if(!Near(w,m))return false;var current=m.operatorSlot>0?game.Player(m.operatorSlot-1):null;if(current!=null&&Vector3.Distance(current.position,m.position)<=7)return false;
                m.operatorSlot=w.id+1;var t=TurretOf(m);t.targetYaw=m.aimYaw;t.targetPitch=m.aimPitch;t.hasTarget=false;Status(m,MachineMode.Idle,"Controle manual · operador "+(w.id+1));return true;
            }
            if(c.kind=="auto/aim"){
                if(m.operatorSlot!=w.id+1||!Expedition.Finite(c.yaw)||!Expedition.Finite(c.pitch))return false;var t=TurretOf(m);
                t.targetYaw=Mathf.Repeat(c.yaw,360);t.targetPitch=Mathf.Clamp(c.pitch,CannonMinPitch,CannonMaxPitch);t.fireUntil=c.heat?clock+.3f:0;return true;
            }
            if(c.kind=="auto/cannonMode"&&m.kind==MachineKind.AdvancedThermalCannon){m.autoMode=!m.autoMode;TurretOf(m).hasTarget=false;Status(m,MachineMode.Idle,m.autoMode?"Modo automático":"Modo manual");return true;}
            return false;
        }
        // Highest material inside the area that the barrel can actually see from its pivot.
        bool FindCannonTarget(MachineState m,Turret t)
        {
            var v=game.state.volume;var s=Spec(m);float best=float.MinValue;Vector3 chosen=default;var pivot=Pivot(m);
            int minX=Mathf.Clamp(Mathf.FloorToInt(m.area.x-m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),maxX=Mathf.Clamp(Mathf.CeilToInt(m.area.x+m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),minZ=Mathf.Clamp(Mathf.FloorToInt(m.area.z-m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1),maxZ=Mathf.Clamp(Mathf.CeilToInt(m.area.z+m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1);
            for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++){
                var c=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(FlatDistance(c,m.area)>m.areaRadius||!game.state.secondRegion&&c.z>=IceLandscape.Border-7)continue;
                int top=-1;for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>0){top=y;break;}if(top<0)continue;
                var point=new Vector3(c.x,top+.5f,c.z);float distance=Vector3.Distance(pivot,point);if(distance>s.range-.5f)continue;
                cannonChoices.Add(new KeyValuePair<float,Vector3>(top*3-distance*.05f,point));
            }
            // Only the best few columns pay for a long line-of-sight trace.
            cannonChoices.Sort((a,b)=>b.Key.CompareTo(a.Key));
            for(int i=0;i<cannonChoices.Count&&i<12;i++){var point=cannonChoices[i].Value;float distance=Vector3.Distance(pivot,point);var dir=(point-pivot)/distance;if(!v.Trace(pivot+dir*1.2f,dir,s.range,out var hit,out _)||Vector3.Distance(hit,point)>2.2f)continue;best=cannonChoices[i].Key;chosen=point;break;}
            cannonChoices.Clear();t.hasTarget=best>float.MinValue;if(t.hasTarget)t.target=chosen;return t.hasTarget;
        }
        void Cannon(MachineState m,float dt)
        {
            var t=TurretOf(m);var s=Spec(m);m.generatedKW=m.consumedKW=0;
            Worker operatorWorker=m.operatorSlot>0?game.Player(m.operatorSlot-1):null;
            if(m.operatorSlot>0&&(operatorWorker==null||Vector3.Distance(operatorWorker.position,m.position)>7)){m.operatorSlot=0;operatorWorker=null;t.fireUntil=0;}
            if(!m.on){Status(m,MachineMode.Idle,"Pausado");return;}
            var power=State.Find(m.plant);if(power==null||!power.IsPlant||power.packed||!power.on){Status(m,MachineMode.Waiting,"Conecte o canhão a uma usina");return;}
            bool manual=operatorWorker!=null,fire;
            if(manual)fire=clock<t.fireUntil;
            else if(m.autoMode&&m.kind==MachineKind.AdvancedThermalCannon){
                if(!m.hasArea){Status(m,MachineMode.Empty,"Modo automático · marque uma área");return;}
                if(m.taskComplete){Status(m,MachineMode.Empty,"Área concluída");return;}
                if(!t.hasTarget){if(clock<t.nextSearch)return;if(!FindCannonTarget(m,t)){t.nextSearch=clock+2;Status(m,MachineMode.Waiting,TaskMass(m)<=.0005?"Área concluída":"Sem linha de visão · reposicione ou ajuste a área");if(TaskMass(m)<=.0005)m.taskComplete=true;return;}}
                var aim=t.target-Pivot(m);t.targetYaw=Mathf.Repeat(Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,360);t.targetPitch=Mathf.Clamp(Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg,CannonMinPitch,CannonMaxPitch);
                fire=Mathf.Abs(Mathf.DeltaAngle(m.aimYaw,t.targetYaw))<2.5f&&Mathf.Abs(m.aimPitch-t.targetPitch)<2.5f;
                if(!fire)Status(m,MachineMode.Travel,"Mirando alvo");
            }
            else{Status(m,MachineMode.Idle,m.kind==MachineKind.AdvancedThermalCannon?"Aguardando operador ou modo automático":"Aguardando operador");return;}
            m.aimYaw=Mathf.Repeat(Mathf.MoveTowardsAngle(m.aimYaw,t.targetYaw,s.speed*dt),360);m.aimPitch=Mathf.MoveTowards(m.aimPitch,t.targetPitch,s.speed*.6f*dt);
            if(!fire){if(manual)Status(m,MachineMode.Idle,"Controle manual · operador "+m.operatorSlot);return;}
            float reserve=EnergyFloor(power,m),available=Mathf.Max(0,power.energy-reserve),active=Mathf.Min(dt,available*3600/s.workKW);
            if(active<=0){Status(m,MachineMode.NoEnergy,power.energy<=.000001f?"Usina sem energia · disparo interrompido":"Energia reservada a prioridades maiores · disparo interrompido");return;}
            var owner=manual?operatorWorker:game.Player(m.owner)??game.Player(0);game.state.volume.heatingPlayer=owner?.id??m.owner;
            Vector3 muzzle=Muzzle(m),dir=Aim(m);
            float removed=game.state.volume.Heat(muzzle,dir,s.range,s.beamRadius,s.workPower*active,game.state.secondRegion,game.HeatObstacle,manual?null:WorkMask(m));
            float used=s.workKW*active/3600;power.energy-=used;power.consumedKW+=used*3600/dt;m.consumedKW=used*3600/dt;State.spentEnergy+=used;
            if(owner!=null)owner.meltedVolume+=removed;
            m.target=game.state.volume.Trace(muzzle,dir,s.range,out var hit,out _)?hit:muzzle+dir*s.range;m.animation=(m.animation+dt)%10000;
            Status(m,MachineMode.Working,manual?"Disparando · controle manual":"Disparo automático");
            if(!manual&&removed<=0){t.hasTarget=false;t.nextSearch=clock+.2f;}
            else if(!manual&&t.hasTarget){int x=Mathf.FloorToInt(t.target.x-IceLandscape.MinX),z=Mathf.FloorToInt(t.target.z-IceLandscape.Front),y=Mathf.FloorToInt(t.target.y);if(VolumeWorld.Valid(x,y,z)&&game.state.volume.Get(x,y,z).Total<=0)t.hasTarget=false;}
        }
    }
}
