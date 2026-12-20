using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        static readonly MachineKind[] GalleryKinds={MachineKind.Breaker,MachineKind.AdvancedBreaker,MachineKind.Plant,MachineKind.AdvancedPlant,MachineKind.Belt,MachineKind.ThermalDrone,MachineKind.AdvancedThermalDrone,MachineKind.DroneStation,MachineKind.AutomaticThermalVehicle,MachineKind.AdvancedThermalCannon,MachineKind.WaterMelter,MachineKind.Tank,MachineKind.Purifier,MachineKind.Seller,MachineKind.Splitter};
        static readonly string[] GalleryTools={"Soprador","Soprador industrial","Lanca termica","Maçarico","Lanca-chamas"};
        // Photographs every machine, robot and hand tool on the snow from a three-quarter view, so the look can be
        // compared before and after an art change. Fails if a model is missing or has no visible surface.
        public IEnumerator ModelGalleryScenario(string folder="Gallery",bool slow=false){
            smoke=true;smokeEnd=float.MaxValue;
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/"+folder);
            if(Directory.Exists(directory))Directory.Delete(directory,true);Directory.CreateDirectory(directory);
            // The flattest open patch of snow near the base.
            Vector3 spot=Vector3.zero;float best=float.MaxValue;
            for(float z=-20;z<60;z+=3)for(float x=-40;x<40;x+=3){float h=v.SurfaceHeight(x,z),spread=0;for(int a=0;a<8;a++){var d=Quaternion.Euler(0,a*45,0)*Vector3.forward*7;spread=Mathf.Max(spread,Mathf.Abs(v.SurfaceHeight(x+d.x,z+d.z)-h));}if(spread<best){best=spread;spot=new Vector3(x,h,z);}}
            RunFixture(g);panel="capture";Lock(false);yield return null;world.landscape.Sync(g.state,true);yield return new WaitForSeconds(.5f);
            if(toolRoot!=null)toolRoot.gameObject.SetActive(false);
            int shots=0;long triangles=0;string report="";
            IEnumerator Photograph(GameObject model,string label,float yaw,float pitch,float zoom=1.12f){
                yield return null;Physics.SyncTransforms();
                var bounds=new Bounds(model.transform.position,Vector3.zero);int visible=0;long tris=0;
                foreach(var r in model.GetComponentsInChildren<Renderer>()){if(!r.enabled||r is ParticleSystemRenderer)continue;bounds.Encapsulate(r.bounds);visible++;var f=r.GetComponent<MeshFilter>();if(f!=null&&f.sharedMesh!=null)tris+=f.sharedMesh.triangles.Length/3;}
                if(visible==0)throw new Exception("Gallery model "+label+" has no visible surface");
                float radius=bounds.extents.magnitude,distance=radius/Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad)*zoom;
                var dir=Quaternion.Euler(pitch,yaw,0)*Vector3.forward;view.transform.position=bounds.center-dir*distance;view.transform.rotation=Quaternion.LookRotation(dir);if(toolRoot!=null)toolRoot.gameObject.SetActive(false);
                CaptureJpg(Path.Combine(directory,(shots++).ToString("00")+"-"+label+".jpg"),960,600);
                triangles+=tris;report+=" "+label+"="+tris;if(slow)yield return new WaitForSeconds(1.2f);
            }
            foreach(var kind in GalleryKinds){
                GameObject model;try{model=AutomationModels.Build(kind);}catch(Exception e){throw new Exception("Gallery could not build "+kind+": "+e.Message);}
                model.transform.position=spot;model.transform.rotation=Quaternion.Euler(0,180,0);
                foreach(var b in model.GetComponentsInChildren<MonoBehaviour>())if(!(b is OwnedVisualMesh))b.enabled=false;
                yield return Photograph(model,kind+"-frente",35,16);yield return Photograph(model,kind+"-tras",215,16);Destroy(model);
            }
            for(int i=0;i<GalleryTools.Length;i++){
                var tool=new GameObject("Gallery tool "+i);tool.transform.position=spot+Vector3.up*1.4f;tool.transform.rotation=Quaternion.Euler(0,90,0);
                EquipmentRig.BuildModel(world,tool.transform,i,false);
                yield return Photograph(tool,"Ferramenta"+i,200,14,1.0f);Destroy(tool);
            }
            Debug.Log("MODEL_GALLERY shots="+shots+" triangles="+triangles+report);
            if(shots<GalleryKinds.Length*2+GalleryTools.Length)throw new Exception("Gallery incomplete: "+shots);
        }
    }
}
