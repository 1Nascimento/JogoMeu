using UnityEngine;
using UnityEngine.InputSystem;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Piloting the thermal saucer: WASD moves where the camera looks, Space climbs, Ctrl (or C) descends,
        // H holds position, the left button fires the heat beam straight down and R lands on / leaves the dock.
        void SaucerInput(MachineState saucer,bool active,bool fire){
            var k=Keyboard.current;SaucerChaseCamera(saucer);
            if(active&&k.rKey.wasPressedThisFrame)session.Send(new Command{kind="auto/dock",value=saucer.id});
            if(vehicleScripted||Time.unscaledTime<nextCannonAim)return;nextCannonAim=Time.unscaledTime+.05f;
            float forward=active?(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0):0,side=active?(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0):0;
            float lift=active?(k.spaceKey.isPressed?1:0)-(k.leftCtrlKey.isPressed||k.cKey.isPressed?1:0):0;bool hold=active&&k.hKey.isPressed;
            var heading=Quaternion.Euler(0,yaw,0);var wish=Vector3.ClampMagnitude(heading*new Vector3(side,0,forward),1);
            session.Send(new Command{kind="auto/drive",value=saucer.id,position=new Vector3(wish.x,lift,wish.z),yaw=yaw,mode=hold?1:0});
            session.Send(new Command{kind="auto/aim",value=saucer.id,yaw=yaw,pitch=-90,heat=active&&fire});
        }
        // Camera behind and above the saucer along the mouse direction, pulled in where terrain would block it.
        void SaucerChaseCamera(MachineState saucer){
            const float k=AutomationEngine.SaucerScale;var focus=saucer.position+Vector3.up*1.2f*k;var look=Quaternion.Euler(pitch,yaw,0);var dir=look*Vector3.forward;
            var back=-dir*11*k+Vector3.up*2.5f*k;float reach=back.magnitude;
            int count=Physics.SphereCastNonAlloc(focus,.35f,back/reach,chaseHits,reach,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var hit=chaseHits[i];var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&actor.id==saucer.id||hit.collider.GetComponentInParent<CharacterController>()!=null)continue;if(hit.distance>0)reach=Mathf.Min(reach,hit.distance);}
            view.transform.SetPositionAndRotation(focus+back.normalized*Mathf.Max(1.5f,reach-.2f),look);
        }
    }
}
