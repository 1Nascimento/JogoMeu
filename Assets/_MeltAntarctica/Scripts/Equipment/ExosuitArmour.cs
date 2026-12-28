using TMPro;
using UnityEngine;
using Ring=MeltAntarctica.ExosuitForm.Ring;
namespace MeltAntarctica
{
    public static partial class ExosuitModels
    {
        // The finishes one suit is made of.
        sealed class Palette
        {
            public Material main,second,metal,under,visor,light;
            public Palette(bool advanced){main=ExosuitFinish.Get(advanced?"Pearl":"Orange");second=ExosuitFinish.Get(advanced?"Petrol":"Graphite");metal=ExosuitFinish.Get("Titanium");under=ExosuitFinish.Get("Undersuit");visor=ExosuitFinish.Get("Visor");light=ExosuitFinish.Get(advanced?"IceLight":"AmberLight");}
        }
        static readonly float[] Sides={-1,1};
        static Vector3 O(float t,float from,float to)=>new Vector3(t,from,to);
        static void Fastener(Transform parent,Vector3 at,float radius,Material metal){
            var bolt=AutomationModels.Lathe("Captive hex fastener",parent,at,new[]{new Vector2(0,0),new Vector2(radius,0),new Vector2(radius,.012f),new Vector2(0,.012f)},metal,6);bolt.transform.localRotation=Quaternion.Euler(90,0,0);
        }
        static ExosuitForm TorsoForm(bool advanced)=>new ExosuitForm(Vector3.zero,Quaternion.identity,advanced?1.06f:1,
                new Ring(-.10f,0,-.01f,.062f,.066f,.075f),new Ring(-.03f,0,-.01f,.145f,.092f,.112f,2.4f),new Ring(.04f,0,-.008f,.152f,.096f,.108f,2.4f),new Ring(.13f,0,0,.126f,.086f,.086f),new Ring(.20f,0,0,.126f,.092f,.084f),
                new Ring(.30f,0,0,.154f,.112f,.104f,2.5f),new Ring(.40f,0,0,.182f,.130f,.122f,2.6f),new Ring(.47f,0,-.004f,.188f,.126f,.122f,2.5f),new Ring(.53f,0,-.01f,.166f,.096f,.106f),new Ring(.575f,0,-.012f,.112f,.07f,.084f),new Ring(.605f,0,-.01f,.066f,.058f,.064f),new Ring(.67f,0,0,.056f,.056f,.06f));
        static void BuildArmouredBody(Transform t,bool advanced,bool relaxed,Palette c){
            var torso=TorsoForm(advanced);
            torso.Skin("Flexible undersuit torso",t,c.under);
            BuildTorsoPlates(t,torso,advanced,c);
            BuildHelmet(t,advanced,c);
            foreach(float side in Sides){BuildArm(t,side,advanced,relaxed,c);BuildLeg(t,side,advanced,c);}
            if(advanced)foreach(float side in Sides){
                // Slim flight pods on the shoulder blades; the exhaust leaves .24 m below the pivot.
                var pod=Pivot("Thruster",t,new Vector3(side*.088f,.44f,-.168f));pod.localRotation=Quaternion.Euler(6,0,side*7);
                AutomationModels.Lathe("Streamlined flight pod",pod,Vector3.zero,new[]{new Vector2(.026f,-.2f),new Vector2(.037f,-.17f),new Vector2(.042f,-.06f),new Vector2(.037f,.04f),new Vector2(.022f,.09f),new Vector2(0,.105f)},c.main,20);
                AutomationModels.Lathe("Flight pod band",pod,Vector3.zero,new[]{new Vector2(.041f,-.1f),new Vector2(.0445f,-.097f),new Vector2(.0445f,-.075f),new Vector2(.042f,-.072f)},c.second,20);
                Bell(pod,.03f,c);
                var fin=Casing("Swept stabiliser fin",pod,new Vector3(side*.05f,-.03f,-.035f),new Vector3(.008f,.15f,.09f),c.second);fin.transform.localRotation=Quaternion.Euler(-24,side*32,0);
            }
        }
        // Kept out of the batched parts: text needs its own renderer.
        static void AddSerialPlate(Transform t,bool advanced){
            var torso=TorsoForm(advanced);
            var font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");if(font==null)return;
            var go=new GameObject("Laser-etched equipment identification");go.transform.SetParent(t,false);go.transform.localPosition=torso.Point(33,.495f,advanced?.0195f:.0145f);go.transform.localRotation=Quaternion.LookRotation(-torso.Normal(33,.495f),Vector3.up);
            var label=go.AddComponent<TextMeshPro>();label.font=font;label.text=advanced?"EX-02":"EX-01";label.fontSize=.17f;label.color=advanced?new Color(.05f,.24f,.3f):new Color(.09f,.09f,.1f);label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(.1f,.03f);label.textWrappingMode=TextWrappingModes.NoWrap;
        }
        static void Bell(Transform thruster,float radius,Palette c){
            AutomationModels.Lathe("Vectored exhaust bell",thruster,Vector3.zero,new[]{new Vector2(radius*.7f,-.19f),new Vector2(radius*.8f,-.205f),new Vector2(radius,-.24f),new Vector2(radius*.86f,-.24f),new Vector2(radius*.62f,-.21f)},c.metal,20);
            AutomationModels.Lathe("Exhaust glow",thruster,Vector3.zero,new[]{new Vector2(0,-.222f),new Vector2(radius*.72f,-.222f),new Vector2(radius*.72f,-.218f),new Vector2(0,-.218f)},c.light,20);
        }
        static void BuildTorsoPlates(Transform t,ExosuitForm f,bool advanced,Palette c){
            float chest=advanced?.018f:.013f;
            foreach(float s in Sides){
                f.Plate("Pectoral plate",t,c.main,s,chest,O(.335f,9,50),O(.365f,5,74),O(.45f,5,80),O(.505f,6,74),O(.522f,12,62));
                f.Plate("Collar plate",t,c.second,s,.011f,O(.535f,12,84),O(.565f,14,92),O(.585f,20,80));
                f.Plate("Rib plate",t,c.second,s,.008f,O(.225f,58,98),O(.30f,62,116),O(.325f,66,118));
                f.Plate("Flank plate",t,c.main,s,.009f,O(.135f,40,104),O(.17f,34,108),O(.212f,44,100));
                f.Plate("Oblique plate",t,c.main,s,.010f,O(.225f,26,50),O(.27f,25,54),O(.32f,14,46));
                f.Plate("Hip plate",t,c.main,s,.013f,O(-.045f,52,118),O(-.01f,40,138),O(.066f,32,142));
                f.Plate("Seat plate",t,c.second,s,.009f,O(-.04f,140,170),O(.0f,142,176),O(.06f,150,176));
                f.Plate("Shoulder blade plate",t,c.main,s,.013f,O(.33f,128,170),O(.38f,106,172),O(.48f,104,172),O(.525f,120,168));
                f.Plate("Lumbar plate",t,c.second,s,.009f,O(.145f,118,168),O(.22f,116,168),O(.315f,130,168));
                if(advanced){
                    f.Plate("Layered breast plate",t,c.second,s,.027f,O(.395f,30,68),O(.41f,20,76),O(.44f,34,78));
                    f.Plate("Chest light bar",t,c.light,s,.0225f,O(.452f,14,50),O(.462f,14,52));
                }else f.Plate("Pectoral accent",t,c.second,s,.021f,O(.352f,18,60),O(.368f,14,70),O(.376f,40,72));
            }
            for(int i=0;i<3;i++)f.Plate("Abdominal segment",t,i==1&&!advanced?c.main:c.second,1,.010f,O(.137f+i*.052f,-20+i*1.5f,20-i*1.5f),O(.18f+i*.052f,-21+i*1.5f,21-i*1.5f));
            for(int i=0;i<2;i++)f.Plate("Neck guard ring",t,i==0?c.metal:c.second,1,.009f-i*.002f,O(.594f+i*.024f,-172,172),O(.612f+i*.024f,-172,172));
            f.Plate("Belt",t,c.metal,1,.010f,O(.078f,-150,150),O(.118f,-150,150));
            f.Plate("Belt buckle",t,c.second,1,.016f,O(.08f,-12,12),O(.116f,-16,16));
            f.Plate("Pelvis guard",t,c.second,1,.012f,O(-.07f,-22,22),O(-.02f,-18,18),O(.045f,-26,26),O(.068f,-26,26));
            // Core light: a slim vertical cell on the basic suit; the advanced one reads by its two horizontal bars.
            if(!advanced){f.Plate("Core light housing",t,c.second,1,.016f,O(.385f,-3.2f,3.2f),O(.40f,-6,6),O(.47f,-6,6),O(.485f,-3.2f,3.2f));f.Plate("Core light",t,c.light,1,.019f,O(.402f,-1.6f,1.6f),O(.468f,-1.6f,1.6f));}
            else f.Plate("Sternum keel",t,c.second,1,.024f,O(.33f,-3,3),O(.40f,-5,5),O(.50f,-4,4));
            for(int i=0;i<9;i++)f.Plate("Spine segment",t,i%2==0?c.metal:c.second,1,.013f,O(.14f+i*.043f,177,183),O(.172f+i*.043f,177,183));
        }
        static void BuildHelmet(Transform t,bool advanced,Palette c){
            var f=new ExosuitForm(new Vector3(0,.638f,.008f),Quaternion.identity,advanced?1.03f:1,
                new Ring(0,0,.026f,.034f,.046f,.05f),new Ring(.014f,0,.018f,.050f,.070f,.066f),new Ring(.045f,0,.01f,.066f,.088f,.084f,2.4f),new Ring(.085f,0,.004f,.076f,.094f,.1f,2.4f),new Ring(.13f,0,0,.082f,.097f,.11f,2.3f),
                new Ring(.18f,0,-.002f,.083f,.094f,.112f),new Ring(.215f,0,-.005f,.0755f,.0835f,.102f),new Ring(.238f,0,-.008f,.062f,.066f,.084f),new Ring(.252f,0,-.01f,.047f,.05f,.064f),new Ring(.261f,0,-.011f,.031f,.033f,.042f),new Ring(.266f,0,-.012f,.016f,.017f,.021f),new Ring(.268f,0,-.012f,.003f,.003f,.003f));
            f.Skin("Helmet shell",t,c.main);
            if(advanced){
                // Tall smoked faceplate with a lit lower edge.
                f.Plate("Smoked faceplate",t,c.visor,1,.004f,O(.075f,-24,24),O(.10f,-54,54),O(.165f,-66,66),O(.175f,-60,60));
                foreach(float s in Sides)f.Plate("Faceplate light",t,c.light,s,.0065f,O(.1f,30,53),O(.107f,24,58));
                f.Plate("Brow plate",t,c.main,1,.010f,O(.183f,-64,64),O(.215f,-52,52),O(.236f,-40,40));
                foreach(float s in Sides){f.Plate("Jaw plate",t,c.main,s,.009f,O(.016f,6,56),O(.05f,8,72),O(.066f,20,74),O(.084f,54,74));f.Plate("Temple plate",t,c.second,s,.009f,O(.05f,80,122),O(.11f,76,130),O(.18f,76,122),O(.205f,84,112));
                    var blade=Casing("Antenna blade",t,new Vector3(s*.097f,.80f,-.02f),new Vector3(.009f,.036f,.12f),c.metal);blade.transform.localRotation=Quaternion.Euler(28,0,0);}
                f.Plate("Chin intake",t,c.second,1,.012f,O(.018f,-13,13),O(.052f,-8,8));
            }else{
                // One continuous sensor slit wrapped around a plain closed mask.
                f.Plate("Sensor band",t,c.visor,1,.004f,O(.112f,-70,70),O(.148f,-76,76));
                f.Plate("Sensor light",t,c.light,1,.0062f,O(.1265f,-50,50),O(.1335f,-52,52));
                f.Plate("Mask",t,c.second,1,.008f,O(.012f,-36,36),O(.045f,-44,44),O(.104f,-62,62));
                f.Plate("Mask ridge",t,c.main,1,.0125f,O(.02f,-12,12),O(.06f,-9,9),O(.10f,-15,15));
                foreach(float s in Sides){f.Plate("Cheek guard",t,c.main,s,.011f,O(.03f,50,96),O(.075f,60,112),O(.104f,70,116));for(int i=0;i<2;i++)f.Plate("Mask vent",t,c.under,s,.0105f,O(.03f+i*.013f,19,33),O(.037f+i*.013f,19,34));}
                f.Plate("Brow plate",t,c.main,1,.010f,O(.156f,-74,74),O(.19f,-64,64),O(.225f,-48,48));
                f.Plate("Crown stripe",t,c.second,1,.0145f,O(.166f,-8,8),O(.21f,-9,9),O(.238f,-12,12));
            }
            foreach(float s in Sides){f.Plate("Rear skull plate",t,advanced?c.main:c.second,s,.008f,O(.055f,130,176),O(.12f,134,176),O(.2f,126,176),O(.23f,130,174));
                var ear=AutomationModels.Lathe("Comms disc",t,f.Point(98,.125f,.002f,s),new[]{new Vector2(.022f,0),new Vector2(.022f,.008f),new Vector2(.016f,.013f),new Vector2(0,.013f)},c.metal,20);ear.transform.localRotation=Quaternion.FromToRotation(Vector3.up,f.Normal(98,.125f,s));}
        }
        static void BuildArm(Transform t,float side,bool advanced,bool relaxed,Palette c){
            // Hanging at the sides on display; raised ahead of the body when piloted.
            Vector3 shoulder=Shoulder(side,advanced),elbow=Elbow(side,advanced,relaxed),wrist=Wrist(side,advanced,relaxed);
            float bulk=advanced?1.12f:1,upper=(shoulder-elbow).magnitude,lower=(elbow-wrist).magnitude;
            var arm=ExosuitForm.Between(elbow,shoulder,Vector3.forward,bulk,new Ring(-.02f,0,0,.03f,.03f,.03f),new Ring(.0f,0,0,.041f,.042f,.043f),new Ring(.06f,0,0,.043f,.046f,.046f),new Ring(upper*.55f,0,.002f,.049f,.056f,.053f),new Ring(upper*.85f,0,0,.054f,.06f,.06f),new Ring(upper+.03f,0,0,.045f,.05f,.05f));
            var fore=ExosuitForm.Between(wrist,elbow,relaxed?Vector3.forward:Vector3.up,bulk,new Ring(-.01f,0,0,.027f,.029f,.029f),new Ring(.03f,0,0,.031f,.033f,.033f),new Ring(lower*.45f,0,0,.042f,.042f,.042f),new Ring(lower*.75f,0,0,.046f,.045f,.046f),new Ring(lower,0,0,.040f,.040f,.040f),new Ring(lower+.02f,0,0,.026f,.026f,.026f));
            arm.Skin("Upper arm undersuit",t,c.under,side);fore.Skin("Forearm undersuit",t,c.under,side);
            arm.Plate("Upper arm plate",t,c.second,side,.008f,O(.07f,-10,165),O(upper*.62f,-30,185));
            arm.Plate("Biceps plate",t,c.metal,side,.007f,O(.075f,-80,-22),O(upper*.58f,-92,-42));
            fore.Plate("Gauntlet outer plate",t,c.main,side,.012f,O(.022f,-20,178),O(lower*.5f,-34,190),O(lower*.86f,10,150));
            fore.Plate("Gauntlet inner plate",t,c.second,side,.009f,O(.03f,196,328),O(lower*.72f,206,312));
            fore.Plate("Gauntlet cuff",t,c.metal,side,.0135f,O(-.004f,-178,178),O(.012f,-178,178));
            fore.Plate("Gauntlet light",t,c.light,side,.0145f,O(lower*.24f,advanced?70:84,advanced?82:96),O(lower*.56f,advanced?70:86,advanced?82:94));
            if(advanced){fore.Plate("Gauntlet blade",t,c.second,side,.021f,O(lower*.2f,96,132),O(lower*.62f,92,146),O(lower*.95f,108,132));fore.Plate("Second gauntlet light",t,c.light,side,.0145f,O(lower*.24f,48,58),O(lower*.56f,48,58));}
            var cap=AutomationModels.Lathe("Elbow disc",t,elbow+new Vector3(side*.036f*bulk,0,0),new[]{new Vector2(.03f,-.012f),new Vector2(.03f,.006f),new Vector2(.022f,.013f),new Vector2(0,.013f)},c.metal,20);cap.transform.localRotation=Quaternion.Euler(0,0,-side*84);
            // Rounded shoulder cap close to the joint, in one shell or, on the advanced suit, two overlapping ones.
            var cup=new ExosuitForm(shoulder+new Vector3(side*.002f,0,0),Quaternion.Euler(0,0,-side*14),advanced?1.1f:1,new Ring(-.075f,0,0,.054f,.062f,.062f),new Ring(-.03f,0,0,.064f,.074f,.074f),new Ring(.015f,0,0,.065f,.075f,.075f),new Ring(.045f,-.002f,0,.0585f,.067f,.067f),new Ring(.062f,-.004f,0,.047f,.054f,.054f),new Ring(.073f,-.006f,0,.033f,.038f,.038f),new Ring(.08f,-.007f,0,.017f,.02f,.02f),new Ring(.082f,-.008f,0,.003f,.003f,.003f));
            cup.Skin("Shoulder dome",t,c.main,side);
            cup.Plate("Shoulder cap",t,c.main,side,.009f,O(-.036f,6,174),O(.0f,-24,204),O(.028f,-34,214),O(.044f,-20,200));
            cup.Plate("Shoulder skirt",t,advanced?c.main:c.second,side,.008f,O(-.078f,38,142),O(-.04f,18,162));
            if(advanced){cup.Plate("Raised shoulder shell",t,c.second,side,.021f,O(-.012f,44,136),O(.02f,22,158),O(.05f,34,146));cup.Plate("Shoulder light",t,c.light,side,.0125f,O(-.021f,50,130),O(-.016f,50,130));}
        }
        static void BuildLeg(Transform t,float side,bool advanced,Palette c){
            var leg=Pivot(side<0?"Valve Left leg":"Valve Right leg",t,new Vector3(side*(advanced?.092f:.087f),0,0));float bulk=advanced?1.07f:1;
            var f=new ExosuitForm(Vector3.zero,Quaternion.identity,bulk,
                new Ring(-.85f,.035f,0,.036f,.042f,.042f),new Ring(-.78f,.034f,0,.034f,.039f,.040f),new Ring(-.68f,.031f,-.006f,.043f,.043f,.054f),new Ring(-.56f,.027f,-.008f,.056f,.050f,.072f),new Ring(-.47f,.024f,0,.052f,.052f,.060f),new Ring(-.41f,.021f,.004f,.052f,.057f,.052f),
                new Ring(-.35f,.018f,.004f,.057f,.064f,.058f),new Ring(-.24f,.012f,.003f,.071f,.08f,.075f),new Ring(-.12f,.006f,0,.083f,.09f,.092f),new Ring(-.02f,.002f,-.002f,.082f,.088f,.096f),new Ring(.045f,0,-.005f,.056f,.066f,.08f));
            f.Skin("Leg undersuit",leg,c.under,side);
            f.Plate("Thigh plate",leg,c.main,side,.012f,O(-.325f,-18,34),O(-.27f,-38,74),O(-.12f,-40,108),O(-.03f,2,112));f.Plate("Thigh channel",leg,c.second,side,.0155f,O(-.29f,2,8),O(-.2f,6,14),O(-.07f,34,42));
            f.Plate("Outer thigh plate",leg,c.second,side,.009f,O(-.315f,46,120),O(-.285f,82,150),O(-.12f,118,158),O(-.09f,122,152));
            f.Plate("Hamstring plate",leg,c.second,side,.008f,O(-.32f,150,222),O(-.12f,166,236));
            f.Plate("Inner thigh plate",leg,c.second,side,.007f,O(-.31f,262,320),O(-.13f,270,312));
            f.Plate("Knee guard",leg,advanced?c.second:c.metal,side,.017f,O(-.45f,-20,20),O(-.415f,-46,46),O(-.375f,-46,46),O(-.34f,-22,22));
            f.Plate("Shin plate",leg,c.main,side,.012f,O(-.795f,-40,40),O(-.68f,-50,56),O(-.53f,-62,72),O(-.462f,-34,38));
            f.Plate("Shin ridge",leg,c.second,side,.0165f,O(-.77f,-7,7),O(-.6f,-12,12),O(-.485f,-5,5));
            f.Plate("Outer calf plate",leg,c.second,side,.010f,O(-.76f,54,126),O(-.65f,68,132),O(-.52f,84,136),O(-.475f,92,130));
            f.Plate("Inner calf plate",leg,c.second,side,.008f,O(-.74f,228,304),O(-.53f,226,284));
            f.Plate("Calf light",leg,c.light,side,.0125f,O(-.70f,92,99),O(-.57f,104,110));
            if(advanced)f.Plate("Layered thigh plate",leg,c.second,side,.020f,O(-.25f,20,48),O(-.16f,30,84),O(-.125f,44,88));
            // Calf thruster: the exhaust leaves .24 m below the pivot.
            var jet=Pivot("Thruster",leg,new Vector3(side*.029f,-.45f,-.088f*bulk));
            AutomationModels.Lathe("Calf thruster housing",jet,Vector3.zero,new[]{new Vector2(.021f,-.2f),new Vector2(.029f,-.18f),new Vector2(.03f,-.11f),new Vector2(.02f,-.04f),new Vector2(0,-.015f)},c.main,20);Bell(jet,.026f,c);
            var boot=new ExosuitForm(new Vector3(side*.035f,-.873f,0),Quaternion.Euler(0,side*7,0)*Quaternion.Euler(90,0,0),bulk,
                new Ring(-.082f,0,0,.022f,.026f,.03f,2.6f),new Ring(-.066f,0,0,.036f,.034f,.056f,2.8f),new Ring(-.02f,0,0,.042f,.034f,.08f,2.8f),new Ring(.035f,0,0,.044f,.034f,.072f,2.8f),new Ring(.09f,0,0,.049f,.034f,.046f,2.8f),new Ring(.14f,0,0,.047f,.034f,.034f,2.8f),new Ring(.172f,0,0,.034f,.031f,.024f,2.6f),new Ring(.186f,0,0,.016f,.022f,.012f,2.4f));
            boot.Skin("Boot",leg,c.second,side);
            boot.Plate("Instep plate",leg,c.main,side,.008f,O(.045f,118,242),O(.085f,112,248),O(.105f,126,234));
            boot.Plate("Toe plate",leg,c.main,side,.008f,O(.115f,108,252),O(.15f,110,250),O(.172f,130,230));
            foreach(float s in Sides)boot.Plate("Heel plate",leg,c.metal,side*s,.007f,O(-.068f,72,172),O(-.03f,80,140));
            IndustrialArt.Batch(leg);
        }
    }
}
