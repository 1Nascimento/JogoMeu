using UnityEngine;
namespace MeltAntarctica
{
    public static partial class ExosuitModels
    {
        // Joints of the arm, shared by the armour and the hand that ends it.
        static Vector3 Shoulder(float side,bool advanced)=>new Vector3(side*(advanced?.232f:.216f),.49f,-.008f);
        static Vector3 Elbow(float side,bool advanced,bool relaxed)=>Shoulder(side,advanced)+(relaxed?new Vector3(side*.062f,-.265f,-.014f):new Vector3(side*.058f,-.255f,-.032f));
        static Vector3 Wrist(float side,bool advanced,bool relaxed)=>Shoulder(side,advanced)+(relaxed?new Vector3(side*.078f,-.502f,.042f):new Vector3(side*.052f,-.228f,.208f));
        static void BuildRoboticHand(Transform root,float side,bool advanced,bool first,bool relaxed,Palette c){
            Material paint=c.main,steel=c.metal,dark=c.second,rubber=c.under;
            var hand=Pivot(side<0?"Valve Left hand":"Valve Right hand",root,first?new Vector3(side*.3f,-.32f,.54f):Wrist(side,advanced,relaxed));
            if(first){hand.localScale=Vector3.one*(advanced?.86f:.82f);hand.localRotation=Quaternion.Euler(3,-side*8,-side*5);}
            else{hand.localScale=Vector3.one*(advanced?.8f:.74f);if(relaxed){var along=(Wrist(side,advanced,true)-Elbow(side,advanced,true)).normalized;hand.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(-side,0,-.15f),along),along);}}
            const float wrist=0;
            // The body model already ends in an armoured forearm; only the pilot's own view needs a cuff.
            if(first){
                Casing("Slim actuator cuff",hand,new Vector3(0,0,wrist-.075f),new Vector3(.125f,.105f,.15f),dark);
                Casing("Removable wrist shell",hand,new Vector3(0,.026f,wrist-.065f),new Vector3(.117f,.065f,.13f),paint);
                foreach(float edge in new[]{-1f,1f}){
                    Link("Exposed wrist micro-actuator",hand,new Vector3(edge*.061f,.012f,wrist-.12f),new Vector3(edge*.061f,.012f,wrist+.015f),.008f,steel);
                    IndustrialArt.Tube("Insulated wrist power loom",hand,new[]{new Vector3(edge*.045f,-.035f,wrist-.11f),new Vector3(edge*.058f,-.045f,wrist-.04f),new Vector3(edge*.045f,-.02f,wrist+.035f)},.006f,rubber);
                }
            }
            Ring("Sealed wrist bearing",hand,new Vector3(0,0,wrist+.01f),first?.063f:.052f,.025f,steel);
            const float palm=wrist+.09f;var arm=hand;
            // Raised, the palm faces forward ahead of the wrist; hanging, the hand continues the line of the forearm.
            if(relaxed)hand=Pivot("Lowered palm",arm,new Vector3(0,.075f,-palm));
            Casing("Articulated palm chassis",hand,new Vector3(0,.012f,palm),new Vector3(.155f,.145f,.07f),dark);
            Casing("Separate dorsal hand plate",hand,new Vector3(0,.018f,palm-.043f),new Vector3(.135f,.12f,.024f),paint);
            // Fine tendons and service joints identify a hand rather than a cannon barrel.
            for(int finger=0;finger<4;finger++){
                float x=(finger-1.5f)*.036f;float length=finger==1?.042f:finger==3?.03f:.037f;
                Link("Exposed finger tendon",hand,new Vector3(x,-.025f,palm-.059f),new Vector3(x,.07f,palm-.059f),.0038f,steel);
                var digit=Pivot("Valve Finger "+(side<0?"L":"R")+finger,hand,new Vector3(x,.075f,palm));digit.localRotation=Quaternion.Euler(0,0,(finger-1.5f)*-5);
                if(relaxed)digit.localRotation*=Quaternion.Euler(9,0,0);var joint=digit;
                for(int segment=0;segment<3;segment++){
                    if(segment>0){joint=Pivot("Phalanx frame",joint,new Vector3(0,length+.006f,0));if(relaxed)joint.localRotation=Quaternion.Euler(20,0,0);}
                    Ring("Finger servo joint",joint,Vector3.zero,.014f,.027f,dark).transform.localRotation=Quaternion.Euler(0,0,90);
                    Casing("Robotic phalanx",joint,new Vector3(0,length*.5f,.003f+segment*.007f),new Vector3(.027f,length,.028f),segment==2?steel:paint);
                    Plate("Phalanx traction pad",joint,new Vector3(0,length*.55f,.021f+segment*.007f),new Vector3(.019f,length*.65f,.009f),rubber);
                }IndustrialArt.Batch(digit);
            }
            var thumb=Pivot("Valve Thumb "+(side<0?"L":"R"),hand,new Vector3(-side*.079f,-.015f,palm));thumb.localRotation=Quaternion.Euler(0,0,side*(relaxed?28:30));
            for(int i=0;i<2;i++){Ring("Thumb bearing",thumb,new Vector3(0,i*.047f,0),.018f,.029f,steel).transform.localRotation=Quaternion.Euler(0,0,90);Casing("Thumb articulated plate",thumb,new Vector3(0,.023f+i*.047f,.008f*i),new Vector3(.034f,.04f,.033f),paint);}IndustrialArt.Batch(thumb);
            // Flush ceramic emitter lives in the palm, with no protruding gun or drill.
            Ring("Palm refractory insert",hand,new Vector3(0,.008f,palm+.04f),advanced?.033f:.029f,.008f,steel);
            Ring("Palm ignition aperture",hand,new Vector3(0,.008f,palm+.05f),.019f,.006f,AutomationModels.Finish("Hot"));
            Pivot(side<0?"Left palm emitter":"Right palm emitter",hand,new Vector3(0,.008f,palm+.06f));
            for(int i=0;i<3;i++)Plate("Recessed diagnostic contact",hand,new Vector3(-.032f+i*.032f,-.035f,palm-.058f),new Vector3(.012f,.006f,.006f),c.light);
            foreach(float x in new[]{-.052f,.052f})Fastener(hand,new Vector3(x,.045f,palm-.06f),.006f,steel);
            if(advanced&&first){for(int i=0;i<3;i++)Plate("Advanced wrist heat sink",hand,new Vector3(0,.064f,wrist-.11f+i*.032f),new Vector3(.08f,.009f,.009f),steel);}
            IndustrialArt.Batch(arm);
        }
    }
}
