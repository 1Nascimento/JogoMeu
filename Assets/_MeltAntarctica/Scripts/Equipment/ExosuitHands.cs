using UnityEngine;
namespace MeltAntarctica
{
    public static partial class ExosuitModels
    {
        static void BuildRoboticHand(Transform root,float side,bool advanced,bool first,Material paint,Material steel,Material dark,Material rubber,Material accent){
            var hand=Pivot(side<0?"Valve Left hand":"Valve Right hand",root,first?new Vector3(side*.3f,-.32f,.54f):new Vector3(side*(advanced?.71f:.64f),.25f,.08f));
            if(first){hand.localScale=Vector3.one*(advanced?.86f:.82f);hand.localRotation=Quaternion.Euler(3,-side*8,-side*5);}
            float wrist=first?0:.14f;
            Casing("Slim actuator cuff",hand,new Vector3(0,0,wrist-.075f),new Vector3(.125f,.105f,first?.15f:.29f),dark);
            Casing("Removable wrist shell",hand,new Vector3(0,.026f,wrist-.065f),new Vector3(.117f,.065f,.13f),paint);
            foreach(float edge in new[]{-1f,1f}){
                Link("Exposed wrist micro-actuator",hand,new Vector3(edge*.061f,.012f,wrist-.12f),new Vector3(edge*.061f,.012f,wrist+.015f),.008f,steel);
                IndustrialArt.Tube("Insulated wrist power loom",hand,new[]{new Vector3(edge*.045f,-.035f,wrist-.11f),new Vector3(edge*.058f,-.045f,wrist-.04f),new Vector3(edge*.045f,-.02f,wrist+.035f)},.006f,rubber);
            }
            Ring("Sealed wrist bearing",hand,new Vector3(0,0,wrist+.01f),.063f,.025f,steel);
            float palm=wrist+.09f;
            Casing("Articulated palm chassis",hand,new Vector3(0,.012f,palm),new Vector3(.155f,.145f,.07f),dark);
            Casing("Separate dorsal hand plate",hand,new Vector3(0,.018f,palm-.043f),new Vector3(.135f,.12f,.024f),paint);
            // Fine tendons and service joints identify a hand rather than a cannon barrel.
            for(int finger=0;finger<4;finger++){
                float x=(finger-1.5f)*.036f;float length=finger==1?.042f:finger==3?.03f:.037f;
                Link("Exposed finger tendon",hand,new Vector3(x,-.025f,palm-.059f),new Vector3(x,.07f,palm-.059f),.0038f,steel);
                var digit=Pivot("Valve Finger "+(side<0?"L":"R")+finger,hand,new Vector3(x,.075f,palm));digit.localRotation=Quaternion.Euler(0,0,(finger-1.5f)*-5);
                for(int segment=0;segment<3;segment++){
                    float y=segment*(length+.006f);Ring("Finger servo joint",digit,new Vector3(0,y,0),.014f,.027f,dark).transform.localRotation=Quaternion.Euler(0,0,90);
                    Casing("Robotic phalanx",digit,new Vector3(0,y+length*.5f,.003f+segment*.007f),new Vector3(.027f,length,.028f),segment==2?steel:paint);
                    Plate("Phalanx traction pad",digit,new Vector3(0,y+length*.55f,.021f+segment*.007f),new Vector3(.019f,length*.65f,.009f),rubber);
                }IndustrialArt.Batch(digit);
            }
            var thumb=Pivot("Valve Thumb "+(side<0?"L":"R"),hand,new Vector3(side*.079f,-.015f,palm));thumb.localRotation=Quaternion.Euler(0,0,-side*47);
            for(int i=0;i<2;i++){Ring("Thumb bearing",thumb,new Vector3(0,i*.047f,0),.018f,.029f,steel).transform.localRotation=Quaternion.Euler(0,0,90);Casing("Thumb articulated plate",thumb,new Vector3(0,.023f+i*.047f,.008f*i),new Vector3(.034f,.04f,.033f),paint);}IndustrialArt.Batch(thumb);
            // Flush ceramic emitter lives in the palm, with no protruding gun or drill.
            Ring("Palm refractory insert",hand,new Vector3(0,.008f,palm+.04f),advanced?.033f:.029f,.008f,steel);
            Ring("Palm ignition aperture",hand,new Vector3(0,.008f,palm+.05f),.019f,.006f,AutomationModels.Finish("Hot"));
            Pivot(side<0?"Left palm emitter":"Right palm emitter",hand,new Vector3(0,.008f,palm+.06f));
            for(int i=0;i<3;i++)Plate("Recessed diagnostic contact",hand,new Vector3(-.032f+i*.032f,-.035f,palm-.058f),new Vector3(.012f,.006f,.006f),accent);
            foreach(float x in new[]{-.052f,.052f})Fastener(hand,new Vector3(x,.045f,palm-.06f),.006f,steel);
            if(advanced){for(int i=0;i<3;i++)Plate("Advanced wrist heat sink",hand,new Vector3(0,.064f,wrist-.11f+i*.032f),new Vector3(.08f,.009f,.009f),steel);}
            IndustrialArt.Batch(hand);
        }
    }
}
