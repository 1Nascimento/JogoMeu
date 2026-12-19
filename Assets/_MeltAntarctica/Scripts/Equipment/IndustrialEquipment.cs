using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Hand tools built from machined hard-surface parts: faceted cast housings, chamfered plates, hex fasteners and
    // worn industrial finishes. Transforms named "Emitter socket", "Fan" and "Valve" are driven by EquipmentRig.
    public static class IndustrialEquipment
    {
        public static void Build(BetaWorld w,Transform parent,int index,bool hands)
        {
            float size=index==1?1.32f:index==4?1.5f:1;parent.localScale=Vector3.one*size;
            Material paint=AutomationModels.Finish(index==0?"White":index==1?"Teal":index==3?"Red":"Yellow"),frame=AutomationModels.Finish("Dark"),steel=AutomationModels.Finish("Steel"),rubber=AutomationModels.Finish("Rubber");
            bool flame=index==4,blower=index<2;float tip=flame?.28f:.21f;
            const float uv=2;
            GameObject B(string name,Vector3 pos,Vector3 scale,Material m,float rx=0,float ry=0,float rz=0){var g=HardSurface.Part(name,parent,pos,HardSurface.ChamferBox(scale,uv),m,false);if(rx!=0||ry!=0||rz!=0)g.transform.localRotation=Quaternion.Euler(rx,ry,rz);return g;}
            // Cast housing along z: chamfered sections (z, width, height, y offset).
            GameObject Housing(string name,Vector3 pos,Vector4[] s,float chamfer,Material m){var rings=new List<Vector3[]>();foreach(var q in s)rings.Add(HardSurface.Section(q.y,q.z,q.x,q.w,chamfer));return HardSurface.Part(name,parent,pos,HardSurface.Loft(name,rings,uv),m,true);}
            GameObject Faceted(string name,Vector3 pos,float[] z,float[] r,int sides,Material m){var rings=new List<Vector3[]>();for(int i=0;i<z.Length;i++)rings.Add(HardSurface.Polygon(sides,r[i],z[i]));return HardSurface.Part(name,parent,pos,HardSurface.Loft(name,rings,uv),m,true);}
            void Fastener(Vector3 pos,float d){IndustrialArt.Bolt(w,parent,pos,d);}

            var socket=new GameObject("Emitter socket").transform;socket.SetParent(parent,false);socket.localPosition=new Vector3(0,0,tip);
            var fan=new GameObject("Fan").transform;fan.SetParent(parent,false);fan.localPosition=new Vector3(0,0,-.17f);
            if(blower){
                float girth=index==0?1f:1.12f;
                Housing("Cast motor housing",Vector3.zero,new[]{new Vector4(-.2f,.12f*girth,.125f*girth,.006f),new Vector4(-.175f,.142f*girth,.152f*girth,.008f),new Vector4(-.06f,.148f*girth,.16f*girth,.008f),new Vector4(.03f,.13f*girth,.138f*girth,.004f),new Vector4(.07f,.096f,.1f,0)},.3f,paint);
                // Rear intake: louvred grille in a dark frame, fan blades visible behind it.
                B("Intake frame",new Vector3(0,.007f,-.205f),new Vector3(.118f*girth,.122f*girth,.014f),frame);
                for(int i=-2;i<=2;i++)B("Intake louvre",new Vector3(0,.007f+i*.02f,-.214f),new Vector3(.1f*girth,.006f,.012f),steel,-28,0,0);
                for(int i=0;i<5;i++){var blade=HardSurface.Part("Fan blade",fan,Vector3.zero,HardSurface.ChamferBox(new Vector3(.088f*girth,.016f,.004f),uv),steel,false);blade.transform.localRotation=Quaternion.Euler(18,0,i*72);}
                // Cooling fins on both flanks and a top service spine.
                foreach(float side in new[]{-1f,1f}){for(int i=0;i<5;i++)B("Cooling fin",new Vector3(side*.077f*girth,.012f,-.15f+i*.022f),new Vector3(.012f,.085f*girth,.005f),steel);
                    B("Flank wear plate",new Vector3(side*.074f*girth,-.03f,-.02f),new Vector3(.006f,.04f,.11f),frame);
                    Fastener(new Vector3(side*.078f*girth,-.03f,-.065f),.008f);Fastener(new Vector3(side*.078f*girth,-.03f,.025f),.008f);}
                B("Control spine",new Vector3(0,.084f*girth,-.03f),new Vector3(.046f,.018f,.18f),frame);
                B("Spine rail",new Vector3(0,.095f*girth,-.03f),new Vector3(.03f,.006f,.15f),steel);
            }else{
                float length=flame?.35f:.25f,cz=flame?-.045f:-.04f;
                B("Lower service chassis",new Vector3(0,-.02f,cz),new Vector3(.15f,.1f,length),frame);
                Housing("Pressed top cover",new Vector3(0,.0f,0),new[]{new Vector4(cz-length*.46f,.15f,.075f,.04f),new Vector4(cz-length*.4f,.158f,.085f,.042f),new Vector4(cz+length*.3f,.158f,.085f,.042f),new Vector4(cz+length*.44f,.13f,.065f,.035f)},.28f,paint);
                for(int i=0;i<6;i++)B("Top cover vent slot",new Vector3(0,.085f,cz-length*.3f+i*.022f),new Vector3(.08f,.004f,.008f),frame);
                B("Rear service panel",new Vector3(0,.006f,cz-length*.5f-.004f),new Vector3(.13f,.095f,.012f),frame);
                for(int i=-1;i<=1;i++)B("Rear ventilation",new Vector3(i*.03f,.018f,cz-length*.5f-.012f),new Vector3(.014f,.04f,.006f),rubber);
                foreach(float x in new[]{-.055f,.055f})foreach(float y in new[]{-.028f,.042f})Fastener(new Vector3(x,y,cz-length*.5f-.012f),.009f);
                foreach(float x in new[]{-.082f,.082f}){B("Chassis rail",new Vector3(x,-.018f,cz),new Vector3(.014f,.038f,length*.92f),steel);B("Side access panel",new Vector3(x*1.02f,.025f,cz-.01f),new Vector3(.006f,.05f,length*.5f),paint);}
            }
            // Barrel: faceted heat-resistant tube inside a square guard cage, hex bolts at the service joint.
            Faceted("Heat resistant barrel",new Vector3(0,0,0),new[]{tip-.15f,tip-.14f,tip-.02f,tip-.005f},new[]{.046f,.043f,.041f,.036f},8,steel);
            Faceted("Nozzle service collar",Vector3.zero,new[]{tip-.135f,tip-.125f,tip-.112f},new[]{.053f,.054f,.05f},8,frame);
            foreach(float x in new[]{-.036f,.036f})Fastener(new Vector3(x,.03f,tip-.11f),.008f);
            for(int i=0;i<3;i++){float z=tip-.025f-i*.036f;foreach(float s in new[]{-1f,1f}){B("Guard band",new Vector3(0,s*.054f,z),new Vector3(.112f,.007f,.009f),frame);B("Guard band",new Vector3(s*.054f,0,z),new Vector3(.007f,.112f,.009f),frame);}}
            foreach(float x in new[]{-1f,1f})foreach(float y in new[]{-1f,1f})B("Guard rail",new Vector3(x*.05f,y*.05f,tip-.06f),new Vector3(.009f,.009f,.105f),steel);
            B("Square outlet",new Vector3(0,0,tip-.003f),new Vector3(.06f,.06f,.008f),rubber);
            // Grip: chamfered rubber handle with finger ridges, trigger, guard and pommel.
            var grip=B("Moulded rubber grip",new Vector3(0,-.115f,-.06f),new Vector3(.042f,.12f,.054f),rubber,-14,0,0);
            for(int i=0;i<3;i++)B("Finger ridge",new Vector3(0,-.095f-i*.028f,-.03f+i*.007f),new Vector3(.046f,.008f,.012f),rubber,-14,0,0);
            B("Pommel plate",new Vector3(0,-.178f,-.075f),new Vector3(.05f,.012f,.064f),frame,-14,0,0);
            B("Grip mount",new Vector3(0,-.055f,-.055f),new Vector3(.05f,.03f,.07f),frame);
            B("Trigger",new Vector3(0,-.09f,.0f),new Vector3(.014f,.038f,.012f),paint,-10,0,0);
            B("Trigger guard front",new Vector3(0,-.105f,.028f),new Vector3(.01f,.07f,.008f),frame,-14,0,0);
            B("Trigger guard base",new Vector3(0,-.14f,.0f),new Vector3(.01f,.008f,.06f),frame);
            B("Safety switch",new Vector3(.03f,-.055f,-.065f),new Vector3(.012f,.022f,.026f),paint);
            // Battery and status panel.
            B("Battery cartridge",new Vector3(0,-.07f,-.13f),new Vector3(.07f,.05f,.075f),frame);
            B("Battery latch",new Vector3(0,-.07f,-.171f),new Vector3(.04f,.018f,.008f),paint);
            B("Technical plate",new Vector3(.036f,.078f,-.05f),new Vector3(.05f,.004f,.06f),steel);
            for(int i=0;i<3;i++)B("Engraved identification",new Vector3(.036f,.081f,-.068f+i*.016f),new Vector3(.036f,.0012f,.003f),frame);
            for(int i=0;i<3;i++)B("Status lamp",new Vector3(-.03f,.08f,-.06f+i*.014f),new Vector3(.008f,.004f,.008f),i==0?w.cyan:frame);
            if(index>=2){
                var valve=new GameObject("Valve").transform;valve.SetParent(parent,false);valve.localPosition=new Vector3(.082f,.045f,-.12f);
                HardSurface.Part("Valve lever",valve,new Vector3(0,0,.012f),HardSurface.ChamferBox(new Vector3(.012f,.012f,.045f),uv),paint,false);
                HardSurface.Part("Valve hub",valve,Vector3.zero,HardSurface.Bolt(),steel,false).transform.localScale=new Vector3(.022f,.022f,.012f);
                for(int i=0;i<3;i++)B("Caution stripe",new Vector3(.081f,.024f,-.1f+i*.032f),new Vector3(.004f,.018f,.014f),i%2==0?paint:frame);
            }
            if(flame){
                foreach(float x in new[]{-.105f,.105f}){
                    // Faceted pressure bottle standing behind the grip, retained by two clamps.
                    var tank=Faceted("Pressure reservoir",new Vector3(x,-.082f,-.12f),new[]{-.11f,-.1f,-.085f,.08f,.098f,.11f},new[]{.022f,.034f,.04f,.04f,.03f,.016f},10,x<0?paint:steel);tank.transform.localRotation=Quaternion.Euler(-90,0,0);
                    foreach(float y in new[]{-.14f,-.035f}){var clamp=Faceted("Reservoir clamp",new Vector3(x,y,-.12f),new[]{-.007f,.007f},new[]{.043f,.043f},10,frame);clamp.transform.localRotation=Quaternion.Euler(-90,0,0);}
                    var coupling=HardSurface.Part("Reservoir coupling",parent,new Vector3(x,.036f,-.12f),HardSurface.Bolt(),steel,false);coupling.transform.localScale=new Vector3(.022f,.022f,.03f);coupling.transform.localRotation=Quaternion.Euler(-90,0,0);
                    IndustrialArt.Tube("Braided fuel feed",parent,new[]{new Vector3(x,.05f,-.12f),new Vector3(x,.084f,-.09f),new Vector3(x*.6f,.093f,-.015f),new Vector3(x*.5f,.06f,.08f)},.008f,rubber);
                }
                B("Foregrip",new Vector3(0,-.085f,.13f),new Vector3(.034f,.09f,.04f),rubber,8,0,0);
                B("Foregrip rail",new Vector3(0,-.04f,.13f),new Vector3(.04f,.014f,.09f),steel);
                B("Pilot igniter",new Vector3(0,-.038f,tip-.03f),new Vector3(.018f,.018f,.05f),frame);
            }
            if(hands){
                // Insulated glove around the grip and an armoured expedition sleeve.
                B("Insulated glove palm",new Vector3(.024f,-.12f,-.058f),new Vector3(.05f,.085f,.075f),rubber,-14,0,0);
                B("Glove finger block",new Vector3(.004f,-.112f,-.012f),new Vector3(.054f,.07f,.024f),rubber,-14,0,0);
                B("Glove thumb",new Vector3(-.018f,-.075f,-.05f),new Vector3(.02f,.024f,.05f),rubber,-10,0,0);
                B("Glove cuff",new Vector3(.04f,-.165f,-.095f),new Vector3(.07f,.04f,.07f),frame,38,0,-15);
                var sleeve=Faceted("Expedition sleeve",new Vector3(.06f,-.24f,-.12f),new[]{-.12f,-.1f,.1f,.12f},new[]{.05f,.058f,.056f,.048f},8,paint);sleeve.transform.localRotation=Quaternion.Euler(38+90,0,-15);
                if(flame){B("Support glove",new Vector3(-.01f,-.1f,.13f),new Vector3(.055f,.06f,.07f),rubber);B("Support glove fingers",new Vector3(-.01f,-.085f,.165f),new Vector3(.05f,.03f,.03f),rubber);}
            }
        }
    }
}
