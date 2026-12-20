using UnityEngine;
namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        static Material vehicleGlass;
        static Material VehicleGlass(){if(vehicleGlass!=null)return vehicleGlass;vehicleGlass=Resources.Load<Material>("Automation/ThermalVehicleGlass");if(vehicleGlass!=null)return vehicleGlass;vehicleGlass=new Material(Finish("Glass"));vehicleGlass.SetColor("_BaseColor",new Color(.3f,.63f,.72f,.09f));vehicleGlass.SetFloat("_Surface",1);vehicleGlass.SetInt("_SrcBlend",5);vehicleGlass.SetInt("_DstBlend",10);vehicleGlass.SetFloat("_ZWrite",0);vehicleGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");vehicleGlass.renderQueue=3000;return vehicleGlass;}
        // Thermal crawler: a heavy tracked melter. A heat reactor at the back feeds insulated ducts up to a
        // projector turret with three nozzles; a heated blade in front clears the slush it drives through.
        static void Cannon(Transform root){
            const float width=3.5f,length=7.6f,track=.78f,trackHeight=1.15f,cabinZ=2.15f,cabinWidth=1.9f,floor=1.15f,roof=2.75f;
            var paint=Finish("Yellow");var armour=Finish("White");var dark=Finish("Dark");var steel=Finish("Steel");var hot=Finish("Hot");
            // Running gear: two armoured track pods, each with road wheels inside a continuous track belt.
            foreach(float side in new[]{-1f,1f}){float x=side*(width*.5f-track*.5f);
                Body("Track pod frame",root,new Vector3(x,.62f,0),track*.62f,.5f,length*.9f,dark);
                for(int i=0;i<6;i++){float z=Mathf.Lerp(-length*.38f,length*.38f,i/5f);var mount=new GameObject("Wheel suspension mount").transform;mount.SetParent(root,false);mount.localPosition=new Vector3(x,.5f,z);Wheel(mount,Vector3.zero,.42f,track*.86f);IndustrialArt.Batch(mount.GetChild(0));}
                foreach(float end in new[]{-1f,1f}){var sprocket=Lathe("Track drive sprocket",root,new Vector3(x,.72f,end*length*.45f),new[]{new Vector2(0,-track*.45f),new Vector2(.5f,-track*.45f),new Vector2(.56f,-track*.3f),new Vector2(.56f,track*.3f),new Vector2(.5f,track*.45f),new Vector2(0,track*.45f)},steel,28);sprocket.transform.localRotation=Quaternion.Euler(0,0,90);}
                int links=26;for(int i=0;i<links;i++){float z=Mathf.Lerp(-length*.45f,length*.45f,i/(float)(links-1));Panel("Track shoe",root,new Vector3(x,.06f,z),new Vector3(track,.12f,.24f),Finish("Rubber"));Panel("Track shoe",root,new Vector3(x,trackHeight+.17f,z),new Vector3(track,.1f,.24f),Finish("Rubber"));}
                for(int i=0;i<10;i++){float a=Mathf.Lerp(-80,80,i/9f)*Mathf.Deg2Rad;foreach(float end in new[]{-1f,1f}){var shoe=Panel("Track shoe",root,new Vector3(x,.72f+Mathf.Sin(a)*.62f,end*(length*.45f+Mathf.Cos(a)*.62f)),new Vector3(track,.12f,.24f),Finish("Rubber"));shoe.transform.localRotation=Quaternion.Euler(-end*a*Mathf.Rad2Deg+(end<0?180:0),0,0);}}
                Body("Track side skirt",root,new Vector3(side*(width*.5f+.02f),.95f,0),.12f,.55f,length*.86f,paint);
                for(int i=0;i<5;i++)Panel("Skirt warning stripe",root,new Vector3(side*(width*.5f+.09f),1.05f,-length*.36f+i*1.8f),new Vector3(.02f,.3f,.5f),Finish("Yellow"));
            }
            // Hull between the tracks.
            Body("Armoured crawler hull",root,new Vector3(0,1.2f,-.2f),width-track*1.6f,.75f,length*.92f,dark);
            Panel("Hull deck plate",root,new Vector3(0,1.62f,-.3f),new Vector3(width-.2f,.12f,length*.8f),armour);
            // Heated dozer blade: glowing grille on the face melts the slush ahead.
            var blade=Hull("Heated front blade",root,new Vector3(0,.72f,length*.53f),new[]{new Vector4(-.18f,width*.92f,.95f,0),new Vector4(0,width*1.04f,1.15f,.04f),new Vector4(.16f,width*1.02f,1.05f,.1f),new Vector4(.24f,width*.96f,.9f,.12f)},paint);
            for(int i=0;i<9;i++)Panel("Blade heating element",root,new Vector3(-width*.4f+i*width*.1f,.72f,length*.53f+.27f),new Vector3(.12f,.7f,.05f),hot);
            foreach(float side in new[]{-1f,1f})Beam("Blade push arm",root,new[]{new Vector3(side*width*.32f,.75f,length*.5f),new Vector3(side*width*.32f,1.1f,length*.36f)},.07f,steel);
            // Driver cab, offset forward under a roll cage.
            Panel("Cab floor",root,new Vector3(0,floor,cabinZ),new Vector3(cabinWidth,.12f,1.7f),dark);Panel("Cab roof",root,new Vector3(0,roof,cabinZ),new Vector3(cabinWidth+.16f,.12f,1.85f),paint);
            foreach(float side in new[]{-1f,1f}){Panel("Cab lower door",root,new Vector3(side*cabinWidth*.5f,floor+.38f,cabinZ),new Vector3(.08f,.62f,1.7f),armour);Panel("Cab side window",root,new Vector3(side*cabinWidth*.5f,floor+1.08f,cabinZ),new Vector3(.018f,.72f,1.5f),VehicleGlass());
                foreach(float z in new[]{-.85f,.85f})Beam("Cab roll cage post",root,new[]{new Vector3(side*cabinWidth*.5f,floor,cabinZ+z),new Vector3(side*cabinWidth*.5f,roof,cabinZ+z)},.05f,steel);}
            Panel("Cab windshield",root,new Vector3(0,floor+1.08f,cabinZ+.85f),new Vector3(cabinWidth-.08f,.72f,.018f),VehicleGlass());Panel("Cab rear window",root,new Vector3(0,floor+1.08f,cabinZ-.85f),new Vector3(cabinWidth-.08f,.72f,.018f),VehicleGlass());
            Panel("Driver instrument console",root,new Vector3(0,floor+.55f,cabinZ+.6f),new Vector3(1.2f,.38f,.3f),dark);Panel("Live instrument bezel",root,new Vector3(0,floor+.86f,cabinZ+.43f),new Vector3(1,.22f,.03f),steel);
            for(int i=0;i<4;i++)Panel("Roof work lamp",root,new Vector3(-.6f+i*.4f,roof+.12f,cabinZ+.8f),new Vector3(.24f,.12f,.1f),Finish("Yellow"));
            // Heat reactor at the back: a glowing core inside cooling rings, radiators on both flanks and stacks.
            Lathe("Thermal reactor vessel",root,new Vector3(0,1.68f,-2.55f),new[]{new Vector2(0,0),new Vector2(1.05f,0),new Vector2(1.15f,.2f),new Vector2(1.15f,1.1f),new Vector2(.95f,1.4f),new Vector2(.5f,1.55f),new Vector2(0,1.58f)},steel,40);
            for(int i=0;i<4;i++)Lathe("Reactor glow band",root,new Vector3(0,1.98f+i*.24f,-2.55f),new[]{new Vector2(1.16f,0),new Vector2(1.2f,0),new Vector2(1.2f,.08f),new Vector2(1.16f,.08f)},hot,40);
            for(int i=0;i<3;i++)Lathe("Reactor cooling ring",root,new Vector3(0,1.86f+i*.36f,-2.55f),new[]{new Vector2(1.14f,0),new Vector2(1.3f,0),new Vector2(1.3f,.05f),new Vector2(1.14f,.05f)},dark,40);
            foreach(float side in new[]{-1f,1f}){
                for(int i=0;i<9;i++)Panel("Radiator fin",root,new Vector3(side*(width*.5f-.35f),2.15f,-3.3f+i*.17f),new Vector3(.5f,.9f,.035f),steel);
                Panel("Radiator frame",root,new Vector3(side*(width*.5f-.35f),2.62f,-2.6f),new Vector3(.56f,.06f,1.6f),dark);
                Lathe("Exhaust heat stack",root,new Vector3(side*.75f,1.7f,-3.45f),new[]{new Vector2(.16f,0),new Vector2(.18f,.1f),new Vector2(.14f,1.6f),new Vector2(.2f,1.72f),new Vector2(.2f,1.85f)},steel,20);
                Lathe("Stack heat cap",root,new Vector3(side*.75f,3.56f,-3.45f),new[]{new Vector2(0,0),new Vector2(.24f,0),new Vector2(.18f,.08f),new Vector2(0,.1f)},hot,20);
                Tube("Insulated heat duct",root,new[]{new Vector3(side*.85f,2.6f,-2.2f),new Vector3(side*.85f,2.95f,-1.45f),new Vector3(side*.5f,3.25f,-.9f)},.13f,Finish("Rubber"));
                Body("Rear guard",root,new Vector3(side*1.05f,1.1f,-length*.5f),.5f,.3f,.24f,steel);
            }
            Panel("Vehicle charging socket",root,new Vector3(-.75f,1.1f,0),new Vector3(.22f,.1f,.22f),steel);
            // Projector turret: a slewing ring on a short pedestal, an armoured housing and three heat nozzles.
            const float pivot=3.6f;Lathe("Turret slewing pedestal",root,new Vector3(0,1.68f,-.65f),new[]{new Vector2(.95f,0),new Vector2(.95f,.18f),new Vector2(.62f,.32f),new Vector2(.62f,pivot-2.15f),new Vector2(.9f,pivot-2)},steel,32);
            var yaw=new GameObject("Valve vehicle turret").transform;yaw.SetParent(root,false);yaw.localPosition=new Vector3(0,pivot,-.65f);
            Body("Armoured projector housing",yaw,new Vector3(0,-.05f,-.3f),2.1f,.75f,1.6f,paint);Panel("Projector heat shield",yaw,new Vector3(0,.38f,-.3f),new Vector3(1.8f,.08f,1.3f),armour);
            foreach(float side in new[]{-1f,1f})Panel("Projector side armour",yaw,new Vector3(side*1.1f,0,-.25f),new Vector3(.1f,.6f,1.4f),dark);
            var cradle=new GameObject("Valve vehicle cradle").transform;cradle.SetParent(yaw,false);const float barrelLength=2.2f;
            for(int i=0;i<3;i++){float x=(i-1)*.6f;bool centre=i==1;float r=centre?.3f:.22f;
                var gun=Lathe("Thermal projector nozzle "+i,cradle,new Vector3(x,0,0),new[]{new Vector2(r,0),new Vector2(r*1.15f,.12f),new Vector2(r*.8f,barrelLength*.55f),new Vector2(r*.9f,barrelLength-.35f),new Vector2(r*1.35f,barrelLength-.1f),new Vector2(r*1.2f,barrelLength)},steel,28);gun.transform.localRotation=Quaternion.Euler(90,0,0);
                var lens=Lathe("Nozzle heat lens",cradle,new Vector3(x,0,barrelLength-.04f),new[]{new Vector2(0,0),new Vector2(r*1.05f,0),new Vector2(r*.9f,.05f),new Vector2(0,.06f)},hot,24);lens.transform.localRotation=Quaternion.Euler(90,0,0);
                for(int j=0;j<5;j++){var fin=Lathe("Nozzle cooling fin",cradle,new Vector3(x,0,.35f+j*.24f),new[]{new Vector2(r*.85f,0),new Vector2(r*1.4f,0),new Vector2(r*1.4f,.04f),new Vector2(r*.85f,.04f)},dark,24);fin.transform.localRotation=Quaternion.Euler(90,0,0);}}
            IndustrialArt.Batch(cradle);
        }
        static void VehicleDockModel(Transform root){
            Panel("Service bay base",root,new Vector3(0,.07f,0),new Vector3(6.8f,.14f,10),Finish("Dark"));for(int x=-1;x<=1;x++)for(int z=-2;z<=2;z++)Panel("Removable service bay plate",root,new Vector3(x*2.2f,.16f,z*1.9f),new Vector3(2.14f,.04f,1.84f),Finish("Steel"));
            foreach(float side in new[]{-1f,1f}){Panel("Parking alignment stripe",root,new Vector3(side*1.75f,.185f,0),new Vector3(.1f,.01f,8),Finish("Yellow"));foreach(float z in new[]{-4.5f,4.5f})Panel("Visible bay bollard",root,new Vector3(side*3,.45f,z),new Vector3(.16f,.9f,.16f),Finish("Yellow"));}
            Panel("Vehicle charger cabinet",root,new Vector3(-2.8f,1,2.8f),new Vector3(.9f,1.65f,.8f),Finish("Teal"));Tube("Charging hose connected to vehicle socket",root,new[]{new Vector3(-2.8f,1.3f,2.3f),new Vector3(-2.4f,.5f,1),new Vector3(-1.5f,.3f,.3f),new Vector3(-.75f,1.28f,0)},.055f,Finish("Rubber"));
            for(int i=0;i<4;i++)Panel("Parking entry guide",root,new Vector3(0,.185f,-4+i*.35f),new Vector3(.8f,.01f,.12f),Finish("Yellow"));
        }
    }
}
