using UnityEngine;

namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        static void VacuumCollector(Transform root,bool advanced)
        {
            float r=advanced?.57f:.44f;
            Lathe("Sealed porous snow collection canister",root,new Vector3(0,0,-.38f),new[]{new Vector2(0,.73f),new Vector2(r*.75f,.73f),new Vector2(r,.85f),new Vector2(r,1.48f),new Vector2(r*.8f,1.61f),new Vector2(0,1.61f)},Finish("White"));
            for(int i=0;i<3;i++)Lathe("Vacuum cartridge band",root,new Vector3(0,0,-.38f),new[]{new Vector2(r,.89f+i*.25f),new Vector2(r+.025f,.89f+i*.25f),new Vector2(r+.025f,.94f+i*.25f),new Vector2(r,.94f+i*.25f)},Finish("Teal"));
            Panel("Snow load sight window",root,new Vector3(0,1.13f,-.38f-r),new Vector3(.27f,.5f,.025f),Finish("Glass"));
            for(int i=0;i<6;i++)Panel("Load snow "+i,root,new Vector3(0,.94f+i*.068f,-.4f-r),new Vector3(.2f,.047f,.02f),Finish("White")).SetActive(false);
        }
        static void Flange(Transform parent,string name,Vector3 point,Vector3 outward,float radius=.115f)
        {
            var pivot=new GameObject(name).transform;pivot.SetParent(parent,false);pivot.localPosition=point;pivot.localRotation=Quaternion.FromToRotation(Vector3.up,outward.normalized);
            Lathe("Machined socket neck",pivot,Vector3.zero,new[]{new Vector2(radius*.83f,-.13f),new Vector2(radius*.83f,.02f),new Vector2(radius*1.5f,.025f),new Vector2(radius*1.5f,.07f),new Vector2(radius,.075f)},Finish("Steel"));
            Lathe("Recessed black port opening",pivot,Vector3.zero,new[]{new Vector2(0,.076f),new Vector2(radius*.78f,.076f)},Finish("Dark"));
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Lathe("Captive flange screw",pivot,new Vector3(Mathf.Cos(a)*radius*1.2f,.072f,Mathf.Sin(a)*radius*1.2f),new[]{new Vector2(.018f,0),new Vector2(.018f,.018f)},Finish("Steel"),8);}
        }
        static void Handwheel(Transform root,Vector3 pos,float r=.14f)
        {
            Lathe("Valve handwheel rim",root,pos,new[]{new Vector2(r-.02f,0),new Vector2(r,0),new Vector2(r,.035f),new Vector2(r-.02f,.035f)},Finish("Yellow"));
            for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;Tube("Valve wheel spoke",root,new[]{pos+Vector3.up*.016f,pos+new Vector3(Mathf.Cos(a)*r,.016f,Mathf.Sin(a)*r)},.012f,Finish("Steel"));}
        }
        static void Skid(Transform root,float width,float depth)
        {
            foreach(float x in new[]{-width*.4f,width*.4f})Body("Separated industrial support rail",root,new Vector3(x,.09f,0),.19f,.16f,depth,Finish("Dark"));
            foreach(float z in new[]{-depth*.34f,depth*.34f})Panel("Bolted crossmember",root,new Vector3(0,.17f,z),new Vector3(width,.12f,.13f),Finish("Steel"));
        }
        static void PanelInstrument(Transform root,Vector3 pos,float width=.45f)
        {
            Body("Hinged instrument enclosure",root,pos,width,.62f,.16f,Finish("White"));Panel("Recessed instrument bezel",root,pos+new Vector3(0,.06f,-.095f),new Vector3(width*.78f,.36f,.035f),Finish("Glass"));
            foreach(float x in new[]{-.1f,.1f})Lathe("Tactile control switch",root,pos+new Vector3(x,-.2f,-.12f),new[]{new Vector2(.035f,0),new Vector2(.035f,.025f)},Finish(x<0?"Signal":"Yellow"),12).transform.localRotation=Quaternion.Euler(90,0,0);
        }
        static void Tank(Transform root)
        {
            root.name="Cylindrical storage reservoir";Skid(root,1.95f,1.75f);
            Lathe("Domed 3000 litre storage shell",root,Vector3.zero,new[]{new Vector2(0,.28f),new Vector2(.48f,.28f),new Vector2(.78f,.43f),new Vector2(.9f,.64f),new Vector2(.9f,2.43f),new Vector2(.83f,2.64f),new Vector2(.5f,2.78f),new Vector2(0,2.8f)},Finish("White"),48);
            foreach(float y in new[]{.68f,1.58f,2.4f})Lathe("Reservoir reinforcing band",root,Vector3.zero,new[]{new Vector2(.9f,y),new Vector2(.927f,y+.025f),new Vector2(.927f,y+.085f),new Vector2(.9f,y+.11f)},Finish(y==1.58f?"Teal":"Steel"));
            for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;Panel("Vessel mounting bracket",root,new Vector3(Mathf.Cos(a)*.64f,.34f,Mathf.Sin(a)*.64f),new Vector3(.16f,.5f,.16f),Finish("Steel"));}
            Lathe("Top access manway",root,new Vector3(0,2.76f,0),new[]{new Vector2(0,0),new Vector2(.29f,0),new Vector2(.32f,.07f),new Vector2(.3f,.12f),new Vector2(0,.12f)},Finish("Steel"));Handwheel(root,new Vector3(0,2.91f,0),.2f);
            foreach(float x in new[]{-.24f,.24f})Tube("Tank access ladder rail",root,new[]{new Vector3(x,.22f,.95f),new Vector3(x,2.82f,.95f),new Vector3(x,3.02f,.73f)},.025f,Finish("Steel"));
            for(int i=0;i<8;i++)Tube("Ladder rung",root,new[]{new Vector3(-.24f,.4f+i*.3f,.95f),new Vector3(.24f,.4f+i*.3f,.95f)},.018f,Finish("Dark"));
            Panel("Level gauge backing",root,new Vector3(-.38f,1.5f,-.84f),new Vector3(.22f,1.6f,.08f),Finish("Dark"));
            Tube("Sight glass protection",root,new[]{new Vector3(-.38f,.77f,-.905f),new Vector3(-.38f,2.23f,-.905f)},.047f,Finish("Glass"));
            var level=Panel("Valve tank level",root,new Vector3(-.38f,.77f,-.958f),new Vector3(.055f,1.43f,.018f),Finish("Signal"));level.transform.localScale=new Vector3(1,.03f,1);
            for(int i=0;i<=10;i++)Panel("Calibrated sight gauge tick",root,new Vector3(-.29f,.78f+i*.143f,-.916f),new Vector3(i%5==0?.075f:.04f,.012f,.015f),Finish("White"));
            foreach(float side in new[]{-1f,1f}){Tube("Tank low level outlet riser",root,new[]{new Vector3(side*.78f,.62f,0),new Vector3(side*1.03f,.62f,0)},.11f,Finish("Steel"));Handwheel(root,new Vector3(side*.9f,.8f,0),.1f);}
        }
        static void Purifier(Transform root)
        {
            root.name="Membrane purification skid";Skid(root,1.85f,1.45f);
            foreach(float x in new[]{-.83f,.83f})foreach(float z in new[]{-.57f,.57f})Panel("Open stainless frame upright",root,new Vector3(x,1.13f,z),new Vector3(.065f,2.0f,.065f),Finish("Steel"));
            foreach(float y in new[]{.4f,1.5f,2.12f})foreach(float z in new[]{-.57f,.57f})Panel("Filter rack crossbrace",root,new Vector3(0,y,z),new Vector3(1.74f,.065f,.065f),Finish("Steel"));
            for(int i=0;i<3;i++){
                float x=-.5f+i*.5f;Lathe("Replaceable prefilter cartridge",root,new Vector3(x,0,-.24f),new[]{new Vector2(0,.42f),new Vector2(.13f,.42f),new Vector2(.18f,.55f),new Vector2(.18f,1.32f),new Vector2(.2f,1.36f),new Vector2(.2f,1.46f),new Vector2(0,1.48f)},Finish(i==1?"White":"Teal"),24);
                Tube("Cartridge manifold branch",root,new[]{new Vector3(x,1.45f,-.24f),new Vector3(x,1.62f,-.24f),new Vector3(-.7f,1.62f,-.24f)},.035f,Finish("Steel"));
            }
            for(int i=0;i<2;i++){
                var membrane=Lathe("Horizontal reverse osmosis membrane housing",root,new Vector3(-.73f,1.8f,i*.4f),new[]{new Vector2(0,0),new Vector2(.13f,0),new Vector2(.16f,.08f),new Vector2(.16f,1.38f),new Vector2(.13f,1.46f),new Vector2(0,1.46f)},Finish("White"),24);membrane.transform.localRotation=Quaternion.Euler(0,0,-90);
            }
            Body("High pressure centrifugal pump",root,new Vector3(.36f,.42f,.36f),.62f,.35f,.45f,Finish("Teal"));
            Tube("Raw water feed manifold",root,new[]{new Vector3(-.96f,.62f,0),new Vector3(-.72f,.62f,0),new Vector3(-.72f,1.62f,-.24f)},.065f,Finish("Steel"));
            Tube("Purified water return manifold",root,new[]{new Vector3(.68f,1.8f,.4f),new Vector3(.75f,1.8f,.4f),new Vector3(.75f,.62f,.4f),new Vector3(.96f,.62f,0)},.055f,Finish("Steel"));
            Handwheel(root,new Vector3(-.73f,.82f,0),.12f);PanelInstrument(root,new Vector3(.46f,1.03f,-.65f),.46f);
            Lathe("Analog pressure gauge bezel",root,new Vector3(-.56f,1.8f,-.63f),new[]{new Vector2(0,0),new Vector2(.11f,0),new Vector2(.11f,.045f),new Vector2(0,.045f)},Finish("White"),24).transform.localRotation=Quaternion.Euler(90,0,0);
        }
        static void WaterMelter(Transform root)
        {
            root.name="Jacketed industrial thermal melter";Skid(root,2.05f,2.2f);
            var drum=Lathe("Insulated thermal processing drum",root,new Vector3(0,1.12f,-.8f),new[]{new Vector2(0,0),new Vector2(.54f,0),new Vector2(.7f,.15f),new Vector2(.7f,1.58f),new Vector2(.52f,1.77f),new Vector2(0,1.77f)},Finish("Yellow"),40);drum.transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<4;i++){var band=Lathe("Heating jacket seam",root,new Vector3(0,1.12f,-.63f+i*.44f),new[]{new Vector2(.7f,0),new Vector2(.72f,0),new Vector2(.72f,.07f),new Vector2(.7f,.07f)},Finish("Steel"));band.transform.localRotation=Quaternion.Euler(90,0,0);}
            foreach(float x in new[]{-.55f,.55f})Panel("Thermal chamber saddle",root,new Vector3(x,.44f,0),new Vector3(.16f,.56f,1.48f),Finish("Steel"));
            Body("Snow feed hood",root,new Vector3(0,1.15f,.9f),1.2f,.75f,.42f,Finish("Dark"));
            Body("Heat exchanger block",root,new Vector3(.83f,.7f,.26f),.4f,.8f,.7f,Finish("Teal"));for(int i=0;i<7;i++)Panel("Exchanger cooling fin",root,new Vector3(.83f,.4f+i*.1f,.26f),new Vector3(.52f,.035f,.72f),Finish("Steel"));
            Tube("Steam stack",root,new[]{new Vector3(-.38f,1.7f,-.36f),new Vector3(-.38f,2.32f,-.36f),new Vector3(-.18f,2.45f,-.36f)},.075f,Finish("Steel"));
            PanelInstrument(root,new Vector3(.46f,1.1f,-.94f),.5f);
        }
        static void SnowStation(Transform root)
        {
            root.name="Snow collection hopper";Skid(root,2.05f,1.9f);
            Hull("Tapered bulk snow receiving hopper",root,new Vector3(0,.92f,-.18f),new[]{new Vector4(-.77f,1.8f,.8f,0),new Vector4(-.62f,2.02f,1.03f,0),new Vector4(.45f,1.75f,.8f,-.09f),new Vector4(.75f,.73f,.45f,-.27f)},Finish("Teal"));
            Panel("Open receiving mouth",root,new Vector3(0,1.43f,-.3f),new Vector3(1.7f,.02f,1.14f),Finish("Dark"));
            for(int i=0;i<6;i++)Panel("Reinforced receiving grate",root,new Vector3(-.7f+i*.28f,1.45f,-.3f),new Vector3(.03f,.025f,1.14f),Finish("Steel"));
            Tube("Snow auger discharge neck",root,new[]{new Vector3(0,.72f,.42f),new Vector3(0,.72f,1.15f)},.2f,Finish("Steel"));
            Body("Screw feeder motor",root,new Vector3(-.82f,.61f,.49f),.34f,.36f,.65f,Finish("Yellow"));
        }
        static void Seller(Transform root)
        {
            root.name="Metered water dispatch terminal";Skid(root,1.6f,1.35f);
            Body("Metering cabinet pedestal",root,new Vector3(.23f,.66f,.12f),.9f,1.1f,.88f,Finish("Teal"));
            Body("Angled dispatch kiosk",root,new Vector3(.23f,1.5f,.06f),.88f,.8f,.54f,Finish("White"));
            Panel("Dispatch information glass",root,new Vector3(.23f,1.57f,-.23f),new Vector3(.65f,.49f,.035f),Finish("Glass"));
            Tube("Protected metering inlet",root,new[]{new Vector3(-.85f,.62f,0),new Vector3(-.5f,.62f,0),new Vector3(-.5f,1.08f,0),new Vector3(.2f,1.08f,0)},.095f,Finish("Steel"));
            Tube("Loading hose",root,new[]{new Vector3(.54f,.62f,.23f),new Vector3(.67f,.42f,.43f),new Vector3(.67f,.31f,-.35f),new Vector3(-.38f,.31f,-.35f),new Vector3(-.5f,.75f,-.35f)},.043f,Finish("Rubber"));
            Flange(root,"Dispatch loading coupling",new Vector3(-.5f,.75f,-.35f),Vector3.back,.09f);
            Panel("Drip collection tray",root,new Vector3(-.38f,.22f,-.35f),new Vector3(.56f,.07f,.63f),Finish("Steel"));
        }
        static void Splitter(Transform root)
        {
            root.name="Two branch ice diverter";Skid(root,1.9f,1.9f);
            Body("Diverter receiving pan",root,new Vector3(0,.62f,-.38f),1.25f,.28f,1.48f,Finish("Steel"));
            foreach(float side in new[]{-1f,1f}){var tray=Body("Branch delivery chute",root,new Vector3(side*.55f,.67f,.2f),.95f,.16f,.7f,Finish("Yellow"));tray.transform.localRotation=Quaternion.Euler(0,-side*35,0);Tube("Diverter guardrail",root,new[]{new Vector3(0,.95f,-.95f),new Vector3(side*.55f,.95f,.38f),new Vector3(side*1.05f,.95f,.35f)},.035f,Finish("Steel"));}
            var vane=Panel("Valve ice diverter vane",root,new Vector3(0,.87f,-.1f),new Vector3(.045f,.31f,.65f),Finish("Teal"));
            Body("Servo actuator",root,new Vector3(0,1.14f,-.1f),.35f,.24f,.4f,Finish("Dark"));
        }
        static void WaterModel(Transform root,MachineKind kind)
        {
            switch(kind){case MachineKind.Tank:Tank(root);break;case MachineKind.Purifier:Purifier(root);break;case MachineKind.WaterMelter:WaterMelter(root);break;case MachineKind.SnowStation:SnowStation(root);break;case MachineKind.Seller:Seller(root);break;case MachineKind.Splitter:Splitter(root);break;
                case MachineKind.Pipe:
                    Tube("Five metre insulated pipeline",root,new[]{new Vector3(0,.62f,-2.5f),new Vector3(0,.62f,2.5f)},.115f,Finish("Steel"));
                    foreach(float z in new[]{-1.8f,0,1.8f}){Panel("Pipe support stanchion",root,new Vector3(0,.29f,z),new Vector3(.08f,.5f,.08f),Finish("Steel"));Body("Pipe pedestal foot",root,new Vector3(0,.06f,z),.48f,.1f,.24f,Finish("Dark"));}
                    Flange(root,"Water input socket",new Vector3(0,.62f,-2.5f),Vector3.back);Flange(root,"Water output socket",new Vector3(0,.62f,2.5f),Vector3.forward);return;
            }
            if(kind==MachineKind.SnowStation||kind==MachineKind.Splitter){for(int i=0;i<(kind==MachineKind.Splitter?2:1);i++){var p=AutomationPlumbing.OutletLocal(kind,i);Flange(root,"Material output socket "+i,p,p.x!=0?Vector3.right*Mathf.Sign(p.x):Vector3.forward,.18f);}}
            else{
                var input=new Vector3(kind==MachineKind.Tank?-1.03f:kind==MachineKind.Purifier?-.96f:-.85f,.62f,0);Flange(root,"Water input socket",input,Vector3.left);
                if(kind!=MachineKind.Seller)Flange(root,"Water output socket",AutomationPlumbing.OutletLocal(kind),Vector3.right);
            }
            if(kind==MachineKind.WaterMelter){Flange(root,"Snow feed socket",new Vector3(0,.72f,1.15f),Vector3.forward,.18f);Flange(root,"Ice feed socket",new Vector3(0,.72f,-1.15f),Vector3.back,.18f);}
        }
        public static GameObject Connection(Transform root,Vector3[] path,bool liquid)
        {
            var go=new GameObject(liquid?"Physical water pipeline":"Enclosed material transfer duct");go.transform.SetParent(root,false);
            float radius=liquid?.115f:.18f;Tube("Continuous pipe wall with rounded elbows",go.transform,path,radius,Finish(liquid?"Steel":"Dark"));
            var start=(path[1]-path[0]).normalized;var end=(path[path.Length-2]-path[path.Length-1]).normalized;
            Flange(go.transform,"Source socket coupling",path[0]+start*.11f,start,radius);Flange(go.transform,"Destination socket coupling",path[path.Length-1]+end*.11f,end,radius);
            IndustrialArt.Batch(go.transform);return go;
        }
    }
}
