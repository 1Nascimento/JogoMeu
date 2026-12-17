using UnityEngine;
namespace MeltAntarctica
{
    public static class IndustrialEquipment
    {
        public static void Build(BetaWorld w,Transform parent,int index,bool hands)
        {
            float size=index==1?1.32f:index==4?1.5f:1;parent.localScale=Vector3.one*size;
            Material paint=IndustrialArt.Mat(index==0?4:index==1?5:index==3?6:0),frame=IndustrialArt.Mat(1),steel=IndustrialArt.Mat(2),rubber=IndustrialArt.Mat(3);
            bool flame=index==4;float tip=flame?.28f:.21f;
            var socket=new GameObject("Emitter socket").transform;socket.SetParent(parent,false);socket.localPosition=new Vector3(0,0,tip);
            var fan=new GameObject("Fan").transform;fan.SetParent(parent,false);fan.localPosition=new Vector3(0,0,-.15f);
            if(index<2){
                VisualStyle.Shell(w,"Split polymer housing",new Vector3(0,.005f,-.025f),.28f,index==0?.068f:.078f,paint,parent);
                VisualStyle.Shell(w,"Intake gasket",new Vector3(0,.005f,-.164f),.018f,.057f,rubber,parent);
                VisualStyle.Shell(w,"Intake mesh surround",new Vector3(0,.005f,-.175f),.012f,.053f,steel,parent);
                for(int i=-3;i<=3;i++)IndustrialArt.Box("Intake slat",parent,new Vector3(i*.012f,.005f,-.184f),new Vector3(.004f,Mathf.Sqrt(.047f*.047f-i*i*.000144f)*2,.005f),frame);
                for(int i=0;i<4;i++){var blade=IndustrialArt.Box("Fan blade",fan,Vector3.zero,new Vector3(.075f,.012f,.006f),steel);blade.transform.localRotation=Quaternion.Euler(0,0,i*45);}
                IndustrialArt.Box("Control spine",parent,new Vector3(0,.062f,-.01f),new Vector3(.046f,.02f,.17f),frame);
            }else{
                IndustrialArt.Box("Lower service chassis",parent,new Vector3(0,-.018f,-.045f),new Vector3(.15f,.11f,flame?.35f:.25f),frame);
                IndustrialArt.Box("Removable painted cover",parent,new Vector3(0,.038f,-.055f),new Vector3(.155f,.075f,flame?.29f:.22f),paint);
                IndustrialArt.Box("Rear service panel",parent,new Vector3(0,.008f,flame?-.224f:-.176f),new Vector3(.125f,.09f,.012f),frame);
                for(int i=-1;i<=1;i++)IndustrialArt.Box("Rear ventilation",parent,new Vector3(i*.027f,.02f,flame?-.232f:-.184f),new Vector3(.012f,.038f,.005f),rubber);
                foreach(float x in new[]{-.061f,.061f})foreach(float y in new[]{-.023f,.043f})IndustrialArt.Bolt(w,parent,new Vector3(x,y,flame?-.235f:-.187f),.009f);
                // Offset rails and screws break up the single orange tube silhouette.
                foreach(float x in new[]{-.082f,.082f})IndustrialArt.Box("Chassis rail",parent,new Vector3(x,-.015f,-.045f),new Vector3(.015f,.04f,.23f),steel);
            }
            // Discrete gasket and captive fasteners at the nozzle service joint.
            VisualStyle.Shell(w,"Nozzle service gasket",new Vector3(0,0,tip-.125f),.009f,.044f,rubber,parent);
            foreach(float x in new[]{-.035f,.035f})IndustrialArt.Bolt(w,parent,new Vector3(x,.024f,tip-.12f),.008f);
            // Recessed barrel, gasket and perforated heat guard remain behind the original socket.
            VisualStyle.Shell(w,"Heat resistant barrel",new Vector3(0,0,tip-.075f),.14f,.042f,steel,parent);
            VisualStyle.Shell(w,"Outlet recess",new Vector3(0,0,tip-.003f),.007f,.026f,rubber,parent);
            for(int i=0;i<3;i++)VisualStyle.Shell(w,"Heat guard ring",new Vector3(0,0,tip-.02f-i*.037f),.011f,.049f,frame,parent);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;IndustrialArt.Box("Heat guard bridge",parent,new Vector3(Mathf.Cos(a)*.043f,Mathf.Sin(a)*.043f,tip-.065f),new Vector3(.009f,.009f,.105f),steel);}
            var grip=w.Shape(PrimitiveType.Capsule,"Moulded rubber grip",new Vector3(0,-.12f,-.055f),new Vector3(.066f,.092f,.077f),rubber,false,parent);grip.transform.localRotation=Quaternion.Euler(-12,0,0);
            for(int i=0;i<4;i++)IndustrialArt.Box("Grip traction rib",parent,new Vector3(.027f,-.084f-i*.025f,-.052f),new Vector3(.008f,.009f,.058f),frame);
            IndustrialArt.Tube("Trigger guard",parent,new[]{new Vector3(0,-.07f,.022f),new Vector3(0,-.095f,.048f),new Vector3(0,-.17f,.02f),new Vector3(0,-.18f,-.04f)},.006f,frame);
            IndustrialArt.Box("Trigger",parent,new Vector3(0,-.095f,.005f),new Vector3(.018f,.04f,.014f),paint);
            IndustrialArt.Box("Safety switch",parent,new Vector3(.04f,-.055f,-.065f),new Vector3(.018f,.025f,.028f),paint);
            IndustrialArt.Box("Technical plate",parent,new Vector3(.035f,.077f,-.045f),new Vector3(.06f,.004f,.07f),steel);
            for(int i=0;i<3;i++)IndustrialArt.Box("Engraved identification",parent,new Vector3(.035f,.08f,-.067f+i*.018f),new Vector3(.04f,.001f,.003f),frame);
            w.Shape(PrimitiveType.Sphere,"Power indicator",new Vector3(-.035f,.077f,-.04f),Vector3.one*.009f,w.cyan,false,parent);
            if(index>=2){
                var valve=IndustrialArt.Box("Valve",parent,new Vector3(.075f,.045f,-.12f),new Vector3(.04f,.012f,.014f),paint);
                for(int i=0;i<3;i++)IndustrialArt.Box("Caution stripe",parent,new Vector3(.079f,.028f,-.1f+i*.035f),new Vector3(.004f,.02f,.015f),steel);
            }
            if(flame){
                foreach(float x in new[]{-.105f,.105f}){
                    var tank=VisualStyle.Shell(w,"Pressure reservoir",new Vector3(x,-.082f,-.12f),.22f,.039f,x<0?paint:steel,parent);tank.transform.localRotation=Quaternion.Euler(90,0,0);
                    foreach(float y in new[]{-.14f,-.035f}){var band=VisualStyle.Shell(w,"Reservoir retaining strap",new Vector3(x,y,-.12f),.014f,.041f,frame,parent);band.transform.localRotation=Quaternion.Euler(90,0,0);}
                    w.Shape(PrimitiveType.Cylinder,"Reservoir coupling",new Vector3(x,.036f,-.12f),new Vector3(.021f,.016f,.021f),steel,false,parent);
                    IndustrialArt.Tube("Braided fuel feed",parent,new[]{new Vector3(x,.05f,-.12f),new Vector3(x,.084f,-.09f),new Vector3(x*.6f,.093f,-.015f),new Vector3(x*.5f,.06f,.08f)},.008f,rubber);
                }
                IndustrialArt.Tube("Forward support bail",parent,new[]{new Vector3(-.08f,-.03f,.11f),new Vector3(-.09f,-.07f,.13f),new Vector3(.09f,-.07f,.13f),new Vector3(.08f,-.03f,.11f)},.009f,frame);
            }
            if(hands){w.Shape(PrimitiveType.Capsule,"Insulated glove",new Vector3(.02f,-.14f,-.055f),new Vector3(.08f,.06f,.1f),rubber,false,parent);var arm=w.Shape(PrimitiveType.Cylinder,"Expedition sleeve",new Vector3(.06f,-.24f,-.12f),new Vector3(.075f,.11f,.075f),paint,false,parent);arm.transform.localRotation=Quaternion.Euler(38,0,-15);}
            if(hands&&flame)w.Shape(PrimitiveType.Capsule,"Support glove",new Vector3(-.11f,-.05f,.12f),new Vector3(.08f,.06f,.1f),rubber,false,parent);
        }
    }
}
