using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class ThermalVehiclePresentation:MonoBehaviour
    {
        Transform turret,cradle;readonly List<Transform>wheels=new List<Transform>(),steering=new List<Transform>();readonly List<Quaternion>wheelBase=new List<Quaternion>();readonly List<LineRenderer>beams=new List<LineRenderer>();TextMeshPro dashboard;float nextText;
        public void Initialize(bool advanced){foreach(var t in GetComponentsInChildren<Transform>()){if(t.name=="Valve vehicle turret")turret=t;if(t.name=="Valve vehicle cradle")cradle=t;if(t.name=="Fan wheel"){wheels.Add(t);wheelBase.Add(t.localRotation);}if(t.name=="Valve front steering")steering.Add(t);}
            for(int i=0;i<(advanced?3:1);i++){var go=new GameObject("Vehicle thermal beam "+i);go.transform.SetParent(transform,false);var beam=go.AddComponent<LineRenderer>();beam.useWorldSpace=true;beam.positionCount=2;beam.numCapVertices=4;beam.sharedMaterial=Resources.Load<Material>("Automation/ThermalVapor")??AutomationModels.Finish("Hot");beam.startColor=new Color(1,.7f,.25f,.8f);beam.endColor=new Color(1,.25f,.04f,.2f);beam.enabled=false;beams.Add(beam);}
            var display=new GameObject("Live vehicle instruments");display.transform.SetParent(transform,false);display.transform.localPosition=new Vector3(0,(advanced?1:.7f)+.95f,(advanced?2:1.35f)+.5f);dashboard=display.AddComponent<TextMeshPro>();dashboard.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");dashboard.fontSize=.2f;dashboard.rectTransform.sizeDelta=new Vector2(1,.25f);dashboard.color=new Color(.6f,.91f,.84f);dashboard.alignment=TextAlignmentOptions.Center;dashboard.textWrappingMode=TextWrappingModes.NoWrap;
        }
        public void Sync(MachineState m,MachineSpec spec,VolumeWorld volume,float elapsed){
            turret.rotation=Quaternion.Euler(0,m.aimYaw,0);cradle.rotation=Quaternion.LookRotation(AutomationEngine.Aim(m),Vector3.up);
            for(int i=0;i<beams.Count;i++){var beam=beams[i];beam.enabled=m.on&&!m.docked&&m.mode==MachineMode.Working;if(!beam.enabled)continue;var start=AutomationEngine.ThermalVehicleEmitter(m,i);beam.SetPosition(0,start);beam.SetPosition(1,AutomationEngine.ThermalVehicleImpact(volume,start,AutomationEngine.Aim(m),spec.range));beam.startWidth=.1f;beam.endWidth=spec.beamRadius*.65f;}
            for(int i=0;i<wheels.Count;i++)wheels[i].localRotation=wheelBase[i]*Quaternion.AngleAxis(m.wheelAngle,Vector3.up);foreach(var t in steering)t.localRotation=Quaternion.Euler(0,m.steering*25,0);
            if(Time.unscaledTime<nextText)return;nextText=Time.unscaledTime+.15f;dashboard.text="BAT "+(m.battery/spec.battery*100).ToString("F0")+"%   "+(m.driveVelocity.magnitude*3.6f).ToString("F0")+" km/h\n"+(m.docked?"CHARGING":"DRIVE")+"   "+m.consumedKW.ToString("F0")+" kW";
        }
    }
    public sealed partial class AutomationWorld
    {
        readonly RaycastHit[] vehicleHits=new RaycastHit[96];
        public bool VehicleGround(Vector3 requested,out Vector3 point,out Vector3 normal){point=requested;normal=Vector3.up;int count=Physics.RaycastNonAlloc(requested+Vector3.up*3.5f,Vector3.down,vehicleHits,150,~0,QueryTriggerInteraction.Ignore);float nearest=float.MaxValue;for(int i=0;i<count;i++){var hit=vehicleHits[i];var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&(!state.automation.Find(actor.id).IsVehicleDock||hit.collider.bounds.size.y>.4f)||hit.collider.GetComponentInParent<CharacterController>()!=null||hit.normal.y<.15f)continue;if(hit.distance>=nearest)continue;nearest=hit.distance;point=hit.point;normal=hit.normal;}return nearest<float.MaxValue;}
        public bool VehicleSweep(Vector3 from,Vector3 to,float radius,int id){if(state==null)return true;var vehicle=state.automation.Find(id);if(vehicle==null)return false;bool large=vehicle.kind==MachineKind.AdvancedThermalCannon;Vector3 delta=to-from;if(delta.sqrMagnitude<.000001f)return true;var orientation=vehicle.Rotation;int count=Physics.BoxCastNonAlloc(from+orientation*Vector3.up*(large?1.8f:1.5f),new Vector3(large?1.7f:1.3f,large?1.4f:1.1f,large?3.7f:2.65f),delta.normalized,vehicleHits,orientation,delta.magnitude,~0,QueryTriggerInteraction.Ignore);if(count==vehicleHits.Length)return false;for(int i=0;i<count;i++){var hit=vehicleHits[i];var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&actor.id==id||hit.collider.GetComponentInParent<CharacterController>()!=null)continue;
                // The snow and ice ground is judged by the wheel contacts (slope and step limits), not by the body box:
                // on a climb the box clipped the rising slope ahead and stopped the vehicle on any steep face.
                if(hit.collider.GetComponentInParent<VolumetricLandscape>()!=null)continue;return false;}return true;}
    }
}
