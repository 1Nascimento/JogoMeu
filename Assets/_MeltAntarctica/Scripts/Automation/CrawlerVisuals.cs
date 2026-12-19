using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class AutomationWorld
    {
        readonly Collider[] crawlerOverlaps=new Collider[128];
        public bool CrawlerSurface(Vector3 origin,Vector3 direction,float range,out Vector3 point,out Vector3 normal){
            point=origin;normal=Vector3.up;int n=Physics.RaycastNonAlloc(origin,direction,groundHits,range,~0,QueryTriggerInteraction.Ignore);var hits=groundHits;if(n==hits.Length){hits=Physics.RaycastAll(origin,direction,range,~0,QueryTriggerInteraction.Ignore);n=hits.Length;}float nearest=float.MaxValue;
            for(int i=0;i<n;i++){var c=hits[i].collider;if(c.GetComponentInParent<AutomationActor>()!=null||c.GetComponentInParent<CharacterController>()!=null||c.GetComponentInParent<VolumetricLandscape>()==null)continue;if(hits[i].distance>=nearest)continue;nearest=hits[i].distance;point=hits[i].point;normal=hits[i].normal;}return nearest<float.MaxValue;
        }
        public float CrawlerTop(float x,float z){return CrawlerSurface(new Vector3(x,VolumeWorld.NY+4,z),Vector3.down,VolumeWorld.NY+8,out var point,out _)?point.y:IceLandscape.Bedrock(x,z);}
        public bool CrawlerBodyFree(Vector3 centre,float radius,int id){
            int count=Physics.OverlapSphereNonAlloc(centre,radius,crawlerOverlaps,~0,QueryTriggerInteraction.Ignore);var overlaps=crawlerOverlaps;if(count==overlaps.Length){overlaps=Physics.OverlapSphere(centre,radius,~0,QueryTriggerInteraction.Ignore);count=overlaps.Length;}
            for(int i=0;i<count;i++){var collider=overlaps[i];var actor=collider.GetComponentInParent<AutomationActor>();if(actor!=null&&(actor.id==id||state?.automation?.Find(actor.id)?.IsRobot==true))continue;if(collider.GetComponentInParent<CharacterController>()!=null)continue;return false;}return true;
        }
        public bool CrawlerSweep(Vector3 from,Vector3 to,float radius,int id){
            var delta=to-from;if(delta.magnitude<.0001f)return true;int count=Physics.SphereCastNonAlloc(from,radius,delta.normalized,movementHits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
            var hits=movementHits;if(count==hits.Length){hits=Physics.SphereCastAll(from,radius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);count=hits.Length;}
            for(int i=0;i<count;i++){var collider=hits[i].collider;if(collider.GetComponentInParent<AutomationActor>()!=null){var actor=collider.GetComponentInParent<AutomationActor>();if(actor.id==id||state?.automation?.Find(actor.id)?.IsRobot==true)continue;}
                if(collider.GetComponentInParent<CharacterController>()!=null)continue;return false;}return true;
        }
        static Quaternion RobotRotation(MachineState m){var n=m.IsVacuum&&m.surfaceNormal.sqrMagnitude>.1f?m.surfaceNormal.normalized:Vector3.up;var f=Vector3.ProjectOnPlane(m.surfaceForward,n);return m.IsVacuum&&f.sqrMagnitude>.01f?Quaternion.LookRotation(f,n):Quaternion.FromToRotation(Vector3.up,n)*Quaternion.Euler(0,m.yaw,0);}
        static void BuildClimbAssist(GameObject root){
            foreach(float side in new[]{-1f,1f}){
                var pod=AutomationModels.Lathe("Auxiliary climbing thruster",root.transform,new Vector3(side*.56f,.44f,-.5f),new[]{new Vector2(.12f,0),new Vector2(.16f,.05f),new Vector2(.15f,.28f),new Vector2(.09f,.34f)},AutomationModels.Finish("Steel"),16);
                pod.transform.localRotation=Quaternion.Euler(90,0,0);var nozzle=AutomationModels.Lathe("Thruster nozzle",pod.transform,new Vector3(0,-.08f,0),new[]{new Vector2(.12f,0),new Vector2(.07f,.09f)},AutomationModels.Finish("Rubber"),16);
                var jet=new GameObject("Assisted climb exhaust");jet.transform.SetParent(nozzle.transform,false);jet.transform.localRotation=Quaternion.Euler(90,0,0);var particles=jet.AddComponent<ParticleSystem>();var main=particles.main;main.loop=true;main.startLifetime=.13f;main.startSpeed=3;main.startSize=.13f;main.startColor=new Color(.32f,.72f,1,.55f);main.maxParticles=20;main.simulationSpace=ParticleSystemSimulationSpace.World;var emission=particles.emission;emission.rateOverTime=0;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=8;shape.radius=.035f;var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=Resources.Load<Material>("Vapor");particles.Stop();
            }
        }
        static void AnimateClimbAssist(GameObject root,MachineState m){foreach(var p in root.GetComponentsInChildren<ParticleSystem>())if(p.name=="Assisted climb exhaust"){if(m.on&&m.boost>.1f&&m.climbing){if(!p.isPlaying)p.Play();p.Emit(2);}else p.Stop();}}
    }
}
