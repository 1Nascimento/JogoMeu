using UnityEngine;
using UnityEngine.InputSystem;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        int pilotVehicle;float pilotLastYaw;bool vehicleScripted;
        bool ThermalVehicleInput(bool fire){
            if(exoSpectator)return false;var k=Keyboard.current;var mouse=Mouse.current;if(k==null||mouse==null||body==null)return false;var gun=OperatedCannon();
            if(panel==""&&!AutomationBusy&&k.gKey.wasPressedThisFrame){
                if(gun!=null)session.Send(new Command{kind="auto/operate",value=gun.id});
                else{MachineState candidate=null;float best=8;foreach(var m in session.snapshot.automation.machines)if((m.IsManualVehicle||m.IsSaucer)&&!m.packed){float d=Vector3.Distance(body.transform.position,m.position)-(m.IsSaucer?AutomationEngine.SaucerScale*2.6f-2:0);if(d<best){best=d;candidate=m;}}if(candidate!=null)session.Send(new Command{kind="auto/operate",value=candidate.id});}
                gun=OperatedCannon();
            }
            if(gun==null){if(pilotVehicle!=0){body.enabled=false;body.transform.position=Me.position;body.enabled=true;pilotVehicle=0;vertical=0;view.transform.localPosition=Vector3.up*.65f;view.transform.localRotation=Quaternion.Euler(pitch,0,0);toolRoot.gameObject.SetActive(true);}return false;}
            if(pilotVehicle!=gun.id||body.enabled){pilotVehicle=gun.id;pilotLastYaw=gun.yaw;yaw=gun.yaw;pitch=12;body.enabled=false;toolRoot.gameObject.SetActive(false);}
            pilotLastYaw=gun.yaw;
            // Third person: the mouse orbits the camera around the vehicle and points the cannon where the
            // crosshair is; WASD drives it independently of where the camera looks.
            bool active=panel==""&&!AutomationBusy;if(active){var delta=mouse.delta.ReadValue()*settings.sensitivity;yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-40,70);}
            body.transform.position=AutomationEngine.ThermalVehicleCabin(gun);body.transform.rotation=Quaternion.Euler(0,yaw,0);
            if(gun.IsSaucer){SaucerInput(gun,active,fire);return true;}
            Vector3 aimPoint=VehicleChaseCamera(gun);
            if(active&&k.rKey.wasPressedThisFrame)session.Send(new Command{kind="auto/dock",value=gun.id});
            if(!vehicleScripted&&Time.unscaledTime>=nextCannonAim){nextCannonAim=Time.unscaledTime+.05f;
                // W/S throttle, A/D steer, Space (or H) brakes.
                float throttle=active?(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0):0,steer=active?(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0):0;bool brake=active&&(k.spaceKey.isPressed||k.hKey.isPressed);
                var aim=CannonAimAt(gun,aimPoint);
                session.Send(new Command{kind="auto/drive",value=gun.id,position=brake?Vector3.zero:new Vector3(0,0,throttle),yaw=brake?0:steer,mode=brake?1:0});session.Send(new Command{kind="auto/aim",value=gun.id,yaw=aim.x,pitch=aim.y,heat=active&&fire});}
            return true;
        }
        readonly RaycastHit[] chaseHits=new RaycastHit[16];
        // Places the camera behind and above the vehicle along the mouse direction, pulled in where terrain or the
        // vehicle's surroundings would block it, and returns the world point under the crosshair.
        Vector3 VehicleChaseCamera(MachineState gun){
            bool large=gun.kind==MachineKind.AdvancedThermalCannon;var focus=gun.position+Vector3.up*(large?3.2f:2.6f);var look=Quaternion.Euler(pitch,yaw,0);var dir=look*Vector3.forward;
            float distance=large?11:8.5f;var back=-dir*distance+Vector3.up*1.4f;float reach=back.magnitude;
            int count=Physics.SphereCastNonAlloc(focus,.35f,back/reach,chaseHits,reach,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var hit=chaseHits[i];var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&actor.id==gun.id||hit.collider.GetComponentInParent<CharacterController>()!=null)continue;if(hit.distance>0)reach=Mathf.Min(reach,hit.distance);}
            var cam=focus+back.normalized*Mathf.Max(1.5f,reach-.2f);view.transform.SetPositionAndRotation(cam,look);
            var volume=session.snapshot.volume;float range=(large?60:40)+distance;
            if(volume!=null&&volume.Trace(cam,dir,range,out var target,out _))return target;
            return AutomationEngine.ThermalVehicleImpact(volume,cam,dir,range);
        }
        // Yaw and pitch (positive up) that point the vehicle's cannon from its pivot at a world point.
        static Vector2 CannonAimAt(MachineState gun,Vector3 point){
            var d=point-AutomationEngine.Pivot(gun);if(d.sqrMagnitude<.01f)return new Vector2(gun.aimYaw,gun.aimPitch);d.Normalize();
            return new Vector2(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,Mathf.Clamp(Mathf.Asin(d.y)*Mathf.Rad2Deg,AutomationEngine.CannonMinPitch,AutomationEngine.CannonMaxPitch));
        }
    }
}
