using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        void RememberDock(MachineState m,MachineState plant){var route=Cache(m);if(route.dockSlot>=0)return;if(m.leavingDock||m.mode==MachineMode.Charging){float nearest=float.MaxValue;for(int i=0;i<Spec(plant).docks;i++){float d=FlatDistance(m.position,AutomationPorts.Dock(plant,i));if(d<nearest){nearest=d;route.dockSlot=i;}}}}
        Vector3 DockExit(MachineState m,MachineState plant){RememberDock(m,plant);int slot=Mathf.Max(0,Cache(m).dockSlot);var dock=AutomationPorts.Dock(plant,slot);return dock+Quaternion.Euler(0,plant.yaw,0)*Vector3.right*5.8f;}
        Vector3 WaitingPoint(MachineState plant,int index)=>plant.Point(new Vector3((plant.kind==MachineKind.AdvancedPlant?4.6f:3.6f)+6.5f+(index%2)*2.6f,0,4.8f+(index/2)*2.6f));
        int ReserveDock(MachineState m,MachineState plant)
        {
            RememberDock(m,plant);var route=Cache(m);if(route.dockSlot>=0)return route.dockSlot;
            var queue=ChargeQueue(plant);
            for(int slot=0;slot<Spec(plant).docks;slot++){
                bool occupied=false;foreach(var other in State.machines){if(other.id==m.id||other.packed||!other.IsRobot||other.plant!=plant.id)continue;
                    var r=Cache(other);if(r.dockSlot==slot&&(other.returning||other.leavingDock||other.mode==MachineMode.Charging)||Vector3.Distance(other.position,AutomationPorts.Dock(plant,slot))<Spec(other).radius+Spec(m).radius+.2f){occupied=true;break;}}
                if(occupied)continue;
                foreach(var waiting in queue){if(Cache(waiting).dockSlot>=0)continue;if(waiting.id!=m.id)return -1;route.dockSlot=slot;return slot;}
            }return -1;
        }
        bool YieldToTraffic(MachineState m,MachineState other,Vector3 goal,float dt)
        {
            Vector3 forward=goal-m.position;forward.y=0;if(forward.sqrMagnitude<.01f)forward=m.Forward;forward.Normalize();
            foreach(float angle in new[]{90f,-90f,135f,-135f,180f}){
                var direction=Quaternion.Euler(0,angle,0)*forward;float step=Spec(m).speed*dt;var next=m.position+direction*step;
                if(FlatDistance(next,other.position)<=FlatDistance(m.position,other.position)+.002f||!navigation.Ground(next,out var floor)||Mathf.Abs(floor.y-m.position.y)>.4f||!WalkClear(m.position,floor,Spec(m).radius,m.id))continue;
                float cost=step/Spec(m).speed*Spec(m).driveKW/3600;if(cost>m.battery)return false;Use(m,cost);m.position=floor;m.yaw=Mathf.Repeat(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,360);var r=Cache(m);r.path=null;r.retry=clock+.1f;navigation.Invalidate(m.id);m.message="Cedendo passagem";return true;
            }return false;
        }
    }
}
