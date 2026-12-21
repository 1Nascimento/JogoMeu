using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Hand tools modelled after the real appliances they stand for: a household hair dryer, a salon dryer, a corded
    // heat gun, a cordless heat gun and a torch-style flame thrower. Moulded plastic shells, soft rubber grips, a
    // stainless nozzle only where the real tool has one. Transforms named "Emitter socket", "Fan" and "Valve" are
    // driven by EquipmentRig (Fan and Valve are optional).
    public static class IndustrialEquipment
    {
        public static void Build(BetaWorld w,Transform parent,int index,bool hands)
        {
            float size=index==1?1.32f:index==4?1.5f:1;parent.localScale=Vector3.one*size;
            const float uv=6;
            Material M(string key)=>ToolFinish.Get(key);
            GameObject B(string name,Vector3 pos,Vector3 scale,Material m,Quaternion rot){var g=HardSurface.Part(name,parent,pos,HardSurface.ChamferBox(scale,uv),m,false);g.transform.localRotation=rot;return g;}
            GameObject Box(string name,Vector3 pos,Vector3 scale,Material m)=>B(name,pos,scale,m,Quaternion.identity);
            GameObject Round(string name,Vector3 pos,float[] z,float[] r,Material m,Transform under=null,int sides=28)=>HardSurface.Part(name,under??parent,pos,HardSurface.RoundLoft(name,z,r,sides,uv),m,true);
            // Moulded shell along z from rounded sections (z, width, height, y offset).
            GameObject Shell(string name,Vector3 pos,Vector4[] s,Material m,float round=.46f){var rings=new List<Vector3[]>();foreach(var q in s)rings.Add(HardSurface.RoundedSection(q.y,q.z,q.x,q.w,round,7));return HardSurface.Part(name,parent,pos,HardSurface.SmoothLoft(name,rings,uv),m,true);}
            GameObject Ring(string name,Vector3 centre,float radius,float tube,Material m,int segs=28){var p=new Vector3[segs+1];for(int i=0;i<=segs;i++){float a=i*Mathf.PI*2/segs;p[i]=centre+new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0);}return IndustrialArt.Tube(name,parent,p,tube,m);}
            // Grip lofted down the handle axis; sections are (t along the handle, width, front-to-back depth).
            Quaternion Q(float angle)=>Quaternion.Euler(angle,0,0);
            Vector3 P(Vector3 top,float angle,float t,float front,float x=0)=>top+Q(angle)*new Vector3(x,front,t);
            GameObject Grip(string name,Vector3 top,float angle,float length,Vector3[] s,Material m){var rings=new List<Vector3[]>();foreach(var q in s)rings.Add(HardSurface.RoundedSection(q.y,q.z,q.x*length,0,.48f,7));var g=HardSurface.Part(name,parent,top,HardSurface.SmoothLoft(name,rings,uv),m,true);g.transform.localRotation=Q(angle);return g;}
            void Cord(Vector3 start,float angle,Material m,float thick){
                var relief=Round("Cord strain relief",start,new[]{0f,.006f,.04f},new[]{thick*2.1f,thick*2f,thick*1.15f},m);relief.transform.localRotation=Q(angle);
                Vector3 d=Q(angle)*Vector3.forward,a=start+d*.04f;
                var path=new Vector3[10];for(int i=0;i<10;i++){float t=i/9f;path[i]=a+d*(.06f*t)+new Vector3(0,-.16f*t*t,-.07f*t*t);}IndustrialArt.Tube("Power cord",parent,path,thick,m);
            }
            void Grille(float z,float y,float radius,Material m){for(float r=radius*.3f;r<=radius*1.01f;r+=radius*.23f)Ring("Intake grille ring",new Vector3(0,y,z),r,.0022f,m,24);
                foreach(float a in new[]{0f,60f,120f})B("Intake grille spoke",new Vector3(0,y,z),new Vector3(radius*2,.004f,.003f),m,Quaternion.Euler(0,0,a));}
            Transform Fan(float z,float radius,Material m){var fan=new GameObject("Fan").transform;fan.SetParent(parent,false);fan.localPosition=new Vector3(0,0,z);
                for(int i=0;i<3;i++){var blade=HardSurface.Part("Fan blade",fan,Vector3.zero,HardSurface.ChamferBox(new Vector3(radius*2,radius*.34f,.003f),uv),m,false);blade.transform.localRotation=Quaternion.Euler(16,0,i*60);}
                Round("Fan hub",Vector3.zero,new[]{-.004f,.002f},new[]{radius*.28f,radius*.24f},m,fan,16);return fan;}
            Transform Socket(float z,float y=0){var s=new GameObject("Emitter socket").transform;s.SetParent(parent,false);s.localPosition=new Vector3(0,y,z);return s;}
            Transform Dial(Vector3 pos,float radius,Material knob,Material mark){
                var valve=new GameObject("Valve").transform;valve.SetParent(parent,false);valve.localPosition=pos;
                Round("Temperature dial",Vector3.zero,new[]{-.014f,-.012f,.001f},new[]{radius*.92f,radius,radius},knob,valve,20);
                for(int i=0;i<10;i++){var ridge=HardSurface.Part("Dial grip ridge",valve,Quaternion.Euler(0,0,i*36)*new Vector3(radius,0,-.006f),HardSurface.ChamferBox(new Vector3(.003f,.004f,.011f),uv),knob,false);ridge.transform.localRotation=Quaternion.Euler(0,0,i*36);}
                HardSurface.Part("Dial pointer",valve,new Vector3(0,radius*.55f,-.0145f),HardSurface.ChamferBox(new Vector3(.003f,radius*.7f,.002f),uv),mark,false);return valve;}

            Material rubber=M("Rubber"),black=M("Black");
            Vector3 gripTop=new Vector3(0,-.038f,-.052f);float gripAngle=101;
            if(index==0){
                // Household hair dryer: glossy coral body, round rear intake, flat concentrator nozzle, slide switches.
                Material body=M("Coral"),grey=M("Grey");
                Round("Dryer body",Vector3.zero,new[]{-.176f,-.17f,-.14f,-.09f,-.03f,.02f,.05f,.058f},new[]{.058f,.062f,.065f,.066f,.064f,.058f,.05f,.046f},body);
                Round("Intake rim",Vector3.zero,new[]{-.196f,-.192f,-.176f},new[]{.058f,.061f,.062f},body);
                Round("Intake chamber",Vector3.zero,new[]{-.1975f,-.1965f},new[]{.052f,.052f},black);
                Fan(-.2f,.045f,grey);Ring("Intake bezel",new Vector3(0,0,-.2015f),.054f,.005f,body);Grille(-.204f,0,.05f,black);
                Ring("Nozzle trim",new Vector3(0,0,.055f),.047f,.004f,M("White"));
                Shell("Concentrator nozzle",Vector3.zero,new[]{new Vector4(.05f,.088f,.088f,0),new Vector4(.11f,.092f,.07f,0),new Vector4(.18f,.1f,.04f,0),new Vector4(.205f,.102f,.03f,0)},grey,.5f);
                Box("Nozzle outlet slit",new Vector3(0,0,.206f),new Vector3(.088f,.014f,.002f),black);
                Socket(.21f);
                Grip("Moulded handle",gripTop,gripAngle,.16f,new[]{new Vector3(0,.042f,.06f),new Vector3(.15f,.038f,.05f),new Vector3(.5f,.035f,.045f),new Vector3(.85f,.039f,.05f),new Vector3(1,.04f,.052f)},body);
                B("Switch panel",P(gripTop,gripAngle,.055f,.023f),new Vector3(.022f,.004f,.06f),grey,Q(gripAngle));
                B("Heat slider",P(gripTop,gripAngle,.04f,.026f),new Vector3(.014f,.007f,.014f),M("White"),Q(gripAngle));
                B("Speed slider",P(gripTop,gripAngle,.072f,.026f),new Vector3(.014f,.007f,.014f),M("White"),Q(gripAngle));
                Cord(P(gripTop,gripAngle,.155f,0),gripAngle,grey,.0045f);
            }else if(index==1){
                // Salon dryer: long matte-black body, removable mesh filter, slim nozzle, button column on the handle.
                Material body=M("SoftBlack"),accent=M("Teal"),grey=M("Charcoal");
                Round("Dryer body",Vector3.zero,new[]{-.19f,-.184f,-.13f,-.04f,.03f,.058f,.066f},new[]{.055f,.058f,.06f,.059f,.054f,.048f,.045f},body);
                Round("Filter cap",Vector3.zero,new[]{-.216f,-.213f,-.19f},new[]{.054f,.057f,.057f},grey);
                Fan(-.2175f,.046f,grey);
                for(int i=-4;i<=4;i++){float y=i*.011f,h=Mathf.Sqrt(Mathf.Max(0,.05f*.05f-y*y))*2;Box("Filter mesh",new Vector3(0,y,-.2195f),new Vector3(h,.0016f,.0016f),black);Box("Filter mesh",new Vector3(y,0,-.2195f),new Vector3(.0016f,h,.0016f),black);}
                Ring("Filter rim",new Vector3(0,0,-.2185f),.053f,.0035f,grey);
                Ring("Accent ring",new Vector3(0,0,-.19f),.0575f,.0035f,accent);Ring("Accent ring",new Vector3(0,0,.064f),.0455f,.003f,accent);
                Shell("Slim concentrator",Vector3.zero,new[]{new Vector4(.062f,.084f,.084f,0),new Vector4(.12f,.086f,.06f,0),new Vector4(.215f,.09f,.026f,0),new Vector4(.235f,.09f,.02f,0)},body,.5f);
                Box("Nozzle outlet slit",new Vector3(0,0,.236f),new Vector3(.078f,.008f,.002f),grey);
                Socket(.24f);
                gripAngle=98;
                Grip("Soft-touch handle",gripTop,gripAngle,.17f,new[]{new Vector3(0,.04f,.058f),new Vector3(.15f,.036f,.048f),new Vector3(.6f,.034f,.044f),new Vector3(.92f,.036f,.046f),new Vector3(1,.034f,.04f)},body);
                foreach(float x in new[]{-.0175f,.0175f})B("Rubber grip inlay",P(gripTop,gripAngle,.1f,-.004f,x),new Vector3(.003f,.032f,.09f),rubber,Q(gripAngle));
                B("Cool shot button",P(gripTop,gripAngle,.035f,.024f),new Vector3(.016f,.007f,.018f),accent,Q(gripAngle));
                for(int i=0;i<2;i++)B("Setting button",P(gripTop,gripAngle,.062f+i*.022f,.0225f),new Vector3(.014f,.006f,.014f),grey,Q(gripAngle));
                var loop=new Vector3[17];Vector3 c=P(gripTop,gripAngle,.18f,-.004f);for(int i=0;i<=16;i++){float a=i*Mathf.PI/8;loop[i]=c+Q(gripAngle)*new Vector3(0,Mathf.Cos(a)*.011f,Mathf.Sin(a)*.011f);}
                IndustrialArt.Tube("Hanging loop",parent,loop,.0022f,grey);
                Cord(P(gripTop,gripAngle,.165f,.006f),gripAngle+12,body,.005f);
            }else{
                Material paint=M(index==2?"Yellow":index==3?"Red":"Orange"),lower=M("Charcoal"),steel=M("Steel");
                bool flame=index==4;float len=index==2?1:index==3?1.08f:1.12f;
                // Two-tone housing: a dark lower shell with the coloured upper cover pressed over it.
                float rear=-.17f*len,front=.04f;
                Shell("Lower housing",Vector3.zero,new[]{new Vector4(rear-.015f,.072f,.084f,0),new Vector4(rear,.082f,.096f,0),new Vector4(-.06f,.086f,.1f,0),new Vector4(.0f,.08f,.092f,-.002f),new Vector4(front,.068f,.076f,0)},lower,.42f);
                Shell("Coloured cover",Vector3.zero,new[]{new Vector4(rear-.012f,.076f,.06f,.016f),new Vector4(rear+.004f,.086f,.07f,.019f),new Vector4(-.06f,.09f,.072f,.02f),new Vector4(.0f,.084f,.066f,.018f),new Vector4(front-.004f,.072f,.054f,.015f)},paint,.42f);
                // Intake slots on both flanks.
                foreach(float side in new[]{-1f,1f})for(int i=0;i<5;i++)B("Side intake slot",new Vector3(side*.0435f,-.012f,rear+.03f+i*.016f),new Vector3(.004f,.034f,.006f),black,Quaternion.Euler(12,0,0));
                if(!flame){
                    // Heat gun: stainless outlet tube in a black heat-shield collar, temperature wheel on the back.
                    float tip=index==2?.175f:.195f;
                    Round("Heat shield collar",Vector3.zero,new[]{front-.012f,front,front+.025f,front+.038f},new[]{.036f,.038f,.035f,.03f},black);
                    for(int i=0;i<6;i++){B("Collar vent",Quaternion.Euler(0,0,i*60+30)*new Vector3(0,.037f,front+.012f),new Vector3(.006f,.002f,.016f),lower,Quaternion.Euler(0,0,i*60+30));}
                    Round("Stainless outlet",Vector3.zero,new[]{front+.035f,front+.04f,tip-.004f,tip},new[]{.0225f,.022f,.021f,.0185f},steel);
                    Round("Outlet bore",Vector3.zero,new[]{tip-.002f,tip+.0005f},new[]{.016f,.016f},black);
                    if(index==3)Round("Silicone tip guard",Vector3.zero,new[]{tip-.03f,tip-.026f,tip-.012f,tip-.008f},new[]{.022f,.0255f,.0255f,.022f},rubber);
                    Socket(tip+.004f);
                    float back=rear-.016f;
                    if(index==2){Dial(new Vector3(0,.012f,back),.019f,paint,M("White"));
                        for(int i=0;i<3;i++)Box("Rear vent",new Vector3(0,-.02f-i*.008f,back-.001f),new Vector3(.042f-i*.006f,.003f,.003f),black);}
                    else{Box("Display window",new Vector3(0,.022f,back-.001f),new Vector3(.046f,.02f,.003f),M("Screen"));
                        for(int i=0;i<3;i++)Box("Display digit",new Vector3(-.012f+i*.011f,.022f,back-.003f),new Vector3(.007f,.011f,.001f),w.cyan);
                        Dial(new Vector3(0,-.012f,back),.014f,lower,paint);}
                    Grip("Rubber overmoulded handle",gripTop,gripAngle,.15f,new[]{new Vector3(0,.04f,.06f),new Vector3(.18f,.036f,.05f),new Vector3(.55f,.035f,.046f),new Vector3(.9f,.038f,.05f),new Vector3(1,.04f,.054f)},index==2?rubber:lower);
                    B("Trigger switch",P(gripTop,gripAngle,.035f,.028f),new Vector3(.014f,.012f,.024f),paint,Q(gripAngle-6));
                    B("Lock button",P(gripTop,gripAngle,.02f,.002f,.02f),new Vector3(.006f,.01f,.01f),paint,Q(gripAngle));
                    if(index==2){
                        B("Stand foot",P(gripTop,gripAngle,.152f,.004f),new Vector3(.05f,.07f,.012f),rubber,Q(gripAngle));
                        Cord(P(gripTop,gripAngle,.15f,-.026f),gripAngle-28,black,.0048f);
                    }else{
                        // Slide-on battery pack under the handle.
                        Vector3 pack=P(gripTop,gripAngle,.15f,0)+new Vector3(0,-.028f,.012f);
                        Shell("Battery pack",pack,new[]{new Vector4(-.055f,.064f,.05f,0),new Vector4(-.05f,.07f,.056f,0),new Vector4(.05f,.07f,.056f,0),new Vector4(.055f,.064f,.05f,0)},lower,.3f);
                        Box("Battery rails",pack+new Vector3(0,.03f,-.01f),new Vector3(.05f,.008f,.08f),black);
                        Box("Battery release",pack+new Vector3(0,.004f,-.056f),new Vector3(.03f,.014f,.006f),paint);
                        for(int i=0;i<4;i++)Box("Charge gauge",pack+new Vector3(-.012f+i*.008f,-.012f,-.0565f),new Vector3(.005f,.004f,.002f),i==0?w.cyan:black);
                        foreach(float x in new[]{-.0355f,.0355f})for(int i=0;i<4;i++)Box("Battery grip rib",pack+new Vector3(x,-.006f,-.03f+i*.02f),new Vector3(.002f,.03f,.006f),black);
                    }
                }else{
                    // Torch-style flame thrower: perforated heat shield, flared burner bell, side fuel canister.
                    float tip=.3f;
                    Round("Barrel heat shield",Vector3.zero,new[]{front-.01f,front,.245f,.25f},new[]{.026f,.03f,.028f,.025f},lower);
                    for(int row=0;row<3;row++)for(int i=0;i<6;i++){float a=(row-1)*40f;B("Heat shield perforation",Quaternion.Euler(0,0,a)*new Vector3(0,.0285f,.07f+i*.028f),new Vector3(.01f,.002f,.012f),black,Quaternion.Euler(0,0,a));}
                    Round("Burner bell",Vector3.zero,new[]{.245f,.255f,.29f,tip,tip+.004f},new[]{.022f,.026f,.036f,.04f,.037f},M("Burnt"));
                    Round("Burner mouth",Vector3.zero,new[]{tip+.002f,tip+.005f},new[]{.031f,.031f},black);
                    IndustrialArt.Tube("Pilot line",parent,new[]{new Vector3(0,-.033f,front),new Vector3(0,-.036f,.15f),new Vector3(0,-.034f,.25f),new Vector3(0,-.03f,.27f)},.004f,steel);
                    Box("Pilot igniter",new Vector3(0,-.034f,.265f),new Vector3(.014f,.014f,.03f),black);
                    Socket(tip+.006f);
                    // Pistol grip with trigger guard and a forward grip under the shield.
                    Grip("Rubber pistol grip",gripTop,gripAngle,.15f,new[]{new Vector3(0,.04f,.058f),new Vector3(.2f,.036f,.05f),new Vector3(.6f,.035f,.046f),new Vector3(1,.038f,.05f)},rubber);
                    B("Trigger",P(gripTop,gripAngle,.03f,.03f),new Vector3(.012f,.008f,.03f),paint,Q(gripAngle-14));
                    var guard=new List<Vector3>();Vector3 g0=new Vector3(0,-.04f,-.015f);for(int i=0;i<=8;i++){float a=i*Mathf.PI/8;guard.Add(g0+new Vector3(0,-Mathf.Sin(a)*.05f,Mathf.Cos(a)*-.032f+.032f));}
                    IndustrialArt.Tube("Trigger guard",parent,guard.ToArray(),.004f,black);
                    Grip("Forward grip",new Vector3(0,-.028f,.13f),82,.085f,new[]{new Vector3(0,.04f,.044f),new Vector3(.3f,.034f,.04f),new Vector3(1,.036f,.042f)},rubber);
                    // Fuel canister clamped to the left flank, regulator knob at its front end.
                    float cx=-.072f,cy=-.032f;
                    Round("Fuel canister",new Vector3(cx,cy,0),new[]{-.16f,-.152f,-.14f,.02f,.034f,.042f},new[]{.012f,.026f,.031f,.031f,.024f,.012f},M("Canister"));
                    Round("Canister label band",new Vector3(cx,cy,0),new[]{-.09f,-.089f,-.04f,-.039f},new[]{.0312f,.0316f,.0316f,.0312f},M("White"));
                    foreach(float z in new[]{-.12f,.0f}){Ring("Canister strap",new Vector3(cx,cy,z),.0325f,.004f,black);Box("Strap bracket",new Vector3(cx*.55f,cy+.004f,z),new Vector3(.03f,.014f,.012f),black);}
                    var valve=new GameObject("Valve").transform;valve.SetParent(parent,false);valve.localPosition=new Vector3(cx,cy,.05f);
                    Round("Regulator body",Vector3.zero,new[]{-.01f,0f,.012f},new[]{.011f,.012f,.01f},steel,valve,16);
                    HardSurface.Part("Regulator knob",valve,new Vector3(0,0,.016f),HardSurface.ChamferBox(new Vector3(.03f,.008f,.008f),uv),paint,false);
                    IndustrialArt.Tube("Fuel hose",parent,new[]{new Vector3(cx,cy-.004f,.06f),new Vector3(cx+.01f,cy-.012f,.085f),new Vector3(-.03f,-.034f,.09f),new Vector3(-.006f,-.03f,.07f),new Vector3(0,-.028f,.055f)},.005f,rubber);
                }
            }
            if(hands){
                // Insulated glove around the grip and the sleeve of the expedition parka.
                Material glove=M("Glove"),parka=M("Parka");
                B("Insulated glove palm",new Vector3(.024f,-.12f,-.058f),new Vector3(.05f,.085f,.075f),glove,Quaternion.Euler(-14,0,0));
                B("Glove finger block",new Vector3(.004f,-.112f,-.012f),new Vector3(.054f,.07f,.024f),glove,Quaternion.Euler(-14,0,0));
                B("Glove thumb",new Vector3(-.018f,-.075f,-.05f),new Vector3(.02f,.024f,.05f),glove,Quaternion.Euler(-10,0,0));
                B("Glove cuff",new Vector3(.04f,-.165f,-.095f),new Vector3(.07f,.04f,.07f),rubber,Quaternion.Euler(38,0,-15));
                var sleeve=Round("Parka sleeve",new Vector3(.06f,-.24f,-.12f),new[]{-.12f,-.1f,.1f,.12f},new[]{.05f,.058f,.056f,.048f},parka,null,14);sleeve.transform.localRotation=Quaternion.Euler(38+90,0,-15);
                if(index==4){B("Support glove",new Vector3(-.01f,-.1f,.13f),new Vector3(.055f,.06f,.07f),glove,Quaternion.identity);B("Support glove fingers",new Vector3(-.01f,-.085f,.165f),new Vector3(.05f,.03f,.03f),glove,Quaternion.identity);}
            }
        }
    }

    // Finishes for the hand tools: dielectric plastics and rubbers with a fine moulding grain, plus the few metals a
    // real tool shows (stainless outlet, heat-darkened burner). Built once and shared.
    public static class ToolFinish
    {
        static readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
        static Texture2D grain;
        public static Material Get(string key)
        {
            if(cache.TryGetValue(key,out var m)&&m!=null)return m;
            Color c;float metal=0,smooth,bump=.25f;
            switch(key){
                case "Coral":c=new Color(.9f,.5f,.45f);smooth=.68f;bump=.08f;break;
                case "White":c=new Color(.9f,.9f,.88f);smooth=.62f;bump=.08f;break;
                case "Grey":c=new Color(.36f,.37f,.39f);smooth=.5f;break;
                case "Teal":c=new Color(.04f,.56f,.6f);smooth=.6f;bump=.1f;break;
                case "SoftBlack":c=new Color(.06f,.06f,.065f);smooth=.34f;bump=.1f;break;
                case "Black":c=new Color(.03f,.03f,.034f);smooth=.28f;break;
                case "Charcoal":c=new Color(.14f,.145f,.155f);smooth=.4f;break;
                case "Yellow":c=new Color(.95f,.7f,.07f);smooth=.55f;bump=.12f;break;
                case "Red":c=new Color(.72f,.08f,.06f);smooth=.56f;bump=.12f;break;
                case "Orange":c=new Color(.95f,.38f,.06f);smooth=.48f;bump=.15f;break;
                case "Canister":c=new Color(.66f,.1f,.07f);smooth=.62f;bump=.05f;break;
                case "Rubber":c=new Color(.035f,.035f,.04f);smooth=.14f;bump=.45f;break;
                case "Glove":c=new Color(.11f,.12f,.14f);smooth=.18f;bump=.4f;break;
                case "Parka":c=new Color(.12f,.2f,.32f);smooth=.12f;bump=.6f;break;
                case "Screen":c=new Color(.02f,.035f,.045f);smooth=.9f;bump=0;break;
                case "Steel":c=new Color(.66f,.67f,.68f);metal=.9f;smooth=.5f;bump=.15f;break;
                case "Burnt":c=new Color(.3f,.25f,.22f);metal=.75f;smooth=.32f;bump=.3f;break;
                default:c=Color.gray;smooth=.4f;break;
            }
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Tool finish "+key,color=c,enableInstancing=true};
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            if(bump>0){m.SetTexture("_BumpMap",Grain());m.SetFloat("_BumpScale",bump);m.EnableKeyword("_NORMALMAP");}
            cache[key]=m;return m;
        }
        // Fine stipple normal map, like the texture of injection-moulded plastic.
        static Texture2D Grain()
        {
            if(grain!=null)return grain;
            const int n=128;grain=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Moulding grain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var h=new float[n*n];var rng=new System.Random(7731);for(int i=0;i<h.Length;i++)h[i]=(float)rng.NextDouble();
            // Two blur passes turn white noise into soft pits.
            for(int pass=0;pass<2;pass++){var o=new float[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float s=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)s+=h[((y+dy+n)%n)*n+(x+dx+n)%n];o[y*n+x]=s/9;}h=o;}
            var px=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=h[y*n+(x+1)%n]-h[y*n+(x+n-1)%n],dy=h[((y+1)%n)*n+x]-h[((y+n-1)%n)*n+x];var v=new Vector3(-dx*4,-dy*4,1).normalized;px[y*n+x]=new Color(v.x*.5f+.5f,v.y*.5f+.5f,v.z*.5f+.5f,1);}
            grain.SetPixels(px);grain.Apply(true,true);return grain;
        }
    }
}
