using UnityEngine;
namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        static Material vehicleGlass;
        static Material VehicleGlass(){if(vehicleGlass!=null)return vehicleGlass;vehicleGlass=Resources.Load<Material>("Automation/ThermalVehicleGlass");if(vehicleGlass!=null)return vehicleGlass;vehicleGlass=new Material(Finish("Glass"));vehicleGlass.SetColor("_BaseColor",new Color(.3f,.63f,.72f,.09f));vehicleGlass.SetFloat("_Surface",1);vehicleGlass.SetInt("_SrcBlend",5);vehicleGlass.SetInt("_DstBlend",10);vehicleGlass.SetFloat("_ZWrite",0);vehicleGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");vehicleGlass.renderQueue=3000;return vehicleGlass;}
        static void Cannon(Transform root,bool advanced){
            float width=advanced?3.1f:2.4f,length=advanced?7.2f:5.1f,wheel=advanced?.62f:.5f,cabinZ=advanced?2:1.35f,cabinWidth=advanced?2.8f:2.1f,roof=advanced?2.95f:2.45f;var paint=Finish(advanced?"White":"Yellow");
            Body("Welded vehicle chassis",root,new Vector3(0,.72f,0),width,.48f,length,Finish("Dark"));Body("Armoured undertray",root,new Vector3(0,.45f,0),width*.8f,.18f,length*.9f,Finish("Steel"));
            int axles=advanced?4:3;foreach(float side in new[]{-1f,1f})for(int i=0;i<axles;i++){
                float z=Mathf.Lerp(-length*.34f,length*.34f,i/(float)(axles-1));var mount=new GameObject(i==axles-1?"Valve front steering":"Wheel suspension mount").transform;mount.SetParent(root,false);mount.localPosition=new Vector3(side*(width*.5f+.08f),wheel,z);
                Wheel(mount,Vector3.zero,wheel,.28f);IndustrialArt.Batch(mount.GetChild(0));
                Tube("Suspension actuator",root,new[]{new Vector3(side*width*.35f,.8f,z-.15f),new Vector3(side*width*.5f,wheel,z)},.055f,Finish("Steel"));Body("Separate wheel arch",root,new Vector3(side*(width*.48f),wheel*1.8f,z),.3f,.2f,wheel*2.15f,paint);
            }
            Body("Rear battery service compartment",root,new Vector3(0,1.24f,-length*.25f),width*.85f,.66f,length*.39f,paint);
            for(int i=0;i<7;i++)Panel("Battery cooling fin",root,new Vector3(0,1.6f,-length*.4f+i*.12f),new Vector3(width*.65f,.1f,.028f),Finish("Steel"));
            foreach(float side in new[]{-1f,1f})Tube("Protected thermal power loom",root,new[]{new Vector3(side*width*.35f,1.4f,-length*.35f),new Vector3(side*.8f,1.75f,-.9f),new Vector3(side*.55f,2.2f,-.65f)},.05f,Finish("Rubber"));
            Body("Front bumper",root,new Vector3(0,.65f,length*.51f),width+.2f,.22f,.24f,Finish("Steel"));foreach(float side in new[]{-1f,1f}){Body("Recovery hook",root,new Vector3(side*.6f,.62f,length*.56f),.14f,.2f,.18f,Finish("Yellow"));var lamp=Lathe("Protected front work lamp",root,new Vector3(side*width*.37f,1.05f,length*.48f),new[]{new Vector2(0,0),new Vector2(.13f,0),new Vector2(.13f,.05f),new Vector2(0,.05f)},Finish("Signal"),20);lamp.transform.localRotation=Quaternion.Euler(90,0,0);}
            float floor=advanced?1:.7f;
            Panel("Driver cabin floor",root,new Vector3(0,floor,cabinZ),new Vector3(cabinWidth,.13f,1.9f),Finish("Dark"));Panel("Driver cabin roof",root,new Vector3(0,roof,cabinZ),new Vector3(cabinWidth+.16f,.13f,2.05f),paint);
            foreach(float side in new[]{-1f,1f}){Panel("Cabin lower door",root,new Vector3(side*cabinWidth*.5f,floor+.4f,cabinZ),new Vector3(.1f,.7f,1.9f),paint);Panel("Clear cabin side window",root,new Vector3(side*cabinWidth*.5f,(floor+roof)*.5f+.25f,cabinZ),new Vector3(.018f,.8f,1.7f),VehicleGlass());foreach(float z in new[]{-.95f,.95f})Tube("Cabin rollover pillar",root,new[]{new Vector3(side*cabinWidth*.5f,floor,cabinZ+z),new Vector3(side*cabinWidth*.5f,roof,cabinZ+z)},.055f,Finish("Steel"));}
            foreach(float z in new[]{-.95f,.95f}){Panel("Panoramic vehicle windshield",root,new Vector3(0,(floor+roof)*.5f+.25f,cabinZ+z),new Vector3(cabinWidth-.1f,.8f,.018f),VehicleGlass());Tube("Windshield structural rail",root,new[]{new Vector3(-cabinWidth*.5f,roof-.05f,cabinZ+z),new Vector3(cabinWidth*.5f,roof-.05f,cabinZ+z)},.045f,Finish("Steel"));}
            Panel("Driver instrument console",root,new Vector3(0,floor+.6f,cabinZ+.7f),new Vector3(1.35f,.4f,.3f),Finish("Dark"));Panel("Live instrument bezel",root,new Vector3(0,floor+.95f,cabinZ+.52f),new Vector3(1.1f,.25f,.03f),Finish("Steel"));
            var steering=Lathe("Steering wheel",root,new Vector3(-.25f,floor+.76f,cabinZ+.3f),new[]{new Vector2(.19f,0),new Vector2(.22f,0),new Vector2(.22f,.025f),new Vector2(.19f,.025f)},Finish("Rubber"),24);steering.transform.localRotation=Quaternion.Euler(65,0,0);
            float pivot=advanced?3.6f:3.05f;Lathe("Anchored turret bearing pedestal",root,new Vector3(0,1.2f,-.65f),new[]{new Vector2(.7f,0),new Vector2(.7f,.15f),new Vector2(.45f,.3f),new Vector2(.45f,pivot-1.2f),new Vector2(.7f,pivot-1.1f)},Finish("Steel"),24);
            var yaw=new GameObject("Valve vehicle turret").transform;yaw.SetParent(root,false);yaw.localPosition=new Vector3(0,pivot,-.65f);Body("Armoured turret housing",yaw,new Vector3(0,0,-.22f),advanced?1.8f:1.1f,.6f,1.3f,paint);
            var cradle=new GameObject("Valve vehicle cradle").transform;cradle.SetParent(yaw,false);int count=advanced?3:1;float barrelLength=advanced?2.2f:1.8f;
            for(int i=0;i<count;i++){float x=advanced?(i-1)*.6f:0;var gun=Lathe("Vehicle thermal emitter "+i,cradle,new Vector3(x,0,0),new[]{new Vector2(.23f,0),new Vector2(.28f,.1f),new Vector2(.17f,barrelLength-.3f),new Vector2(.25f,barrelLength-.1f),new Vector2(.16f,barrelLength)},Finish("Steel"),24);gun.transform.localRotation=Quaternion.Euler(90,0,0);for(int j=0;j<4;j++){var ring=Lathe("Thermal emitter guard",cradle,new Vector3(x,0,.3f+j*.32f),new[]{new Vector2(.18f,0),new Vector2(.25f,0),new Vector2(.25f,.055f),new Vector2(.18f,.055f)},Finish("Teal"),20);ring.transform.localRotation=Quaternion.Euler(90,0,0);}}
            IndustrialArt.Batch(cradle);Panel("Vehicle charging socket",root,new Vector3(-.75f,1.1f,0),new Vector3(.22f,.1f,.22f),Finish("Steel"));
        }
        static void VehicleDockModel(Transform root){
            Panel("Service bay base",root,new Vector3(0,.07f,0),new Vector3(6.8f,.14f,10),Finish("Dark"));for(int x=-1;x<=1;x++)for(int z=-2;z<=2;z++)Panel("Removable service bay plate",root,new Vector3(x*2.2f,.16f,z*1.9f),new Vector3(2.14f,.04f,1.84f),Finish("Steel"));
            foreach(float side in new[]{-1f,1f}){Panel("Parking alignment stripe",root,new Vector3(side*1.75f,.185f,0),new Vector3(.1f,.01f,8),Finish("Yellow"));foreach(float z in new[]{-4.5f,4.5f})Panel("Visible bay bollard",root,new Vector3(side*3,.45f,z),new Vector3(.16f,.9f,.16f),Finish("Yellow"));}
            Panel("Vehicle charger cabinet",root,new Vector3(-2.8f,1,2.8f),new Vector3(.9f,1.65f,.8f),Finish("Teal"));Tube("Charging hose connected to vehicle socket",root,new[]{new Vector3(-2.8f,1.3f,2.3f),new Vector3(-2.4f,.5f,1),new Vector3(-1.5f,.3f,.3f),new Vector3(-.75f,1.28f,0)},.055f,Finish("Rubber"));
            for(int i=0;i<4;i++)Panel("Parking entry guide",root,new Vector3(0,.185f,-4+i*.35f),new Vector3(.8f,.01f,.12f),Finish("Yellow"));
        }
    }
}
