using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public static class AutomationModels
    {
        public static Material Finish(string name)=>Resources.Load<Material>("Automation/"+name)??IndustrialArt.Mat(name=="Steel"?2:name=="Rubber"?3:name=="White"?4:name=="Teal"?5:0);
        static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material material){var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<OwnedVisualMesh>();return g;}
        public static GameObject Hull(string name,Transform parent,Vector3 pos,Vector4[] sections,Material material)
        {
            const int sides=16;var points=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int j=0;j<sections.Length;j++){var s=sections[j];for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides,c=Mathf.Cos(a),n=Mathf.Sin(a);points.Add(new Vector3(Mathf.Sign(c)*Mathf.Sqrt(Mathf.Abs(c))*s.y*.5f,s.w+Mathf.Sign(n)*Mathf.Sqrt(Mathf.Abs(n))*s.z*.5f,s.x));uv.Add(new Vector2(i/(float)sides*Mathf.PI*(s.y+s.z)*.5f,s.x));}
                if(j==0)continue;for(int i=0;i<sides;i++){int a=(j-1)*(sides+1)+i;triangles.AddRange(new[]{a,a+1,a+sides+1,a+1,a+sides+2,a+sides+1});}}
            for(int end=0;end<2;end++){int ring=end==0?0:(sections.Length-1)*(sides+1),center=points.Count;var s=sections[end==0?0:sections.Length-1];points.Add(new Vector3(0,s.w,s.x));uv.Add(Vector2.one*.5f);for(int i=0;i<sides;i++)triangles.AddRange(end==0?new[]{center,ring+i+1,ring+i}:new[]{center,ring+i,ring+i+1});}
            var mesh=new Mesh{name=name};mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();var result=MeshObject(name,parent,mesh,material);result.transform.localPosition=pos;return result;
        }
        public static GameObject Lathe(string name,Transform parent,Vector3 pos,Vector2[] profile,Material material,int sides=32)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();float circumference=0;foreach(var p in profile)circumference=Mathf.Max(circumference,p.x*Mathf.PI*2);
            for(int j=0;j<profile.Length;j++){for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;v.Add(new Vector3(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x));uv.Add(new Vector2(i/(float)sides*circumference,profile[j].y));}if(j>0)for(int i=0;i<sides;i++){int k=(j-1)*(sides+1)+i;t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();var g=MeshObject(name,parent,mesh,material);g.transform.localPosition=pos;return g;
        }
        static GameObject Body(string name,Transform root,Vector3 position,float width,float height,float length,Material material)
            =>Hull(name,root,position,new[]{new Vector4(-length*.5f,width*.8f,height*.75f,0),new Vector4(-length*.44f,width,height,0),new Vector4(length*.3f,width,height,0),new Vector4(length*.5f,width*.68f,height*.68f,-height*.04f)},material);
        static void Tube(string name,Transform parent,Vector3[] path,float radius,Material mat){var g=IndustrialArt.Tube(name,parent,path,radius,mat);g.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();}
        static GameObject Panel(string name,Transform root,Vector3 pos,Vector3 size,Material mat){var g=IndustrialArt.Box(name,root,pos,size,mat);var shared=g.GetComponent<MeshFilter>().sharedMesh;var mesh=UnityEngine.Object.Instantiate(shared);mesh.name=name+" tangent surface";mesh.RecalculateTangents();g.GetComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<OwnedVisualMesh>();return g;}
        static void Wheel(Transform root,Vector3 pos,float radius,float width)
        {
            var pivot=new GameObject("Fan wheel").transform;pivot.SetParent(root,false);pivot.localPosition=pos;pivot.localRotation=Quaternion.Euler(0,0,90);
            Lathe("Moulded polar tyre",pivot,Vector3.zero,new[]{new Vector2(0,-width*.5f),new Vector2(radius*.85f,-width*.5f),new Vector2(radius,-width*.3f),new Vector2(radius,width*.3f),new Vector2(radius*.85f,width*.5f),new Vector2(0,width*.5f)},Finish("Rubber"));
            Lathe("Recessed wheel hub",pivot,Vector3.zero,new[]{new Vector2(0,-width*.53f),new Vector2(radius*.56f,-width*.53f),new Vector2(radius*.63f,-width*.4f),new Vector2(radius*.63f,width*.4f),new Vector2(radius*.56f,width*.53f),new Vector2(0,width*.53f)},Finish("Steel"));
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var lug=Panel("Winter traction block",pivot,new Vector3(Mathf.Cos(a)*radius*.98f,0,Mathf.Sin(a)*radius*.98f),new Vector3(radius*.22f,width*.98f,radius*.22f),Finish("Rubber"));lug.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);}
        }
        static void Bucket(Transform root,bool advanced)
        {
            float width=advanced?1.45f:1.03f,length=advanced?1.8f:1.2f;
            var hinge=new GameObject("Valve dump bed").transform;hinge.SetParent(root,false);hinge.localPosition=new Vector3(0,.91f,-.45f);
            Body("Pressed steel bucket floor",hinge,new Vector3(0,.02f,-length*.28f),width,.11f,length,Finish("Steel"));
            foreach(float side in new[]{-1f,1f}){
                var wall=Hull("Sloped bucket side",hinge,new Vector3(side*width*.48f,.25f,-length*.28f),new[]{new Vector4(-length*.5f,.05f,.35f,0),new Vector4(-length*.4f,.07f,.52f,.07f),new Vector4(length*.45f,.07f,.5f,.06f),new Vector4(length*.5f,.05f,.32f,0)},Finish("Yellow"));wall.transform.localRotation=Quaternion.Euler(0,0,-side*10);
                Tube("Bucket structural lip",hinge,new[]{new Vector3(side*width*.48f,.47f,-length*.78f),new Vector3(side*width*.48f,.57f,-length*.3f),new Vector3(side*width*.48f,.48f,length*.18f)},.025f,Finish("Steel"));
            }
            Panel("Rear gated lip",hinge,new Vector3(0,.24f,-length*.78f),new Vector3(width,.38f,.045f),Finish("Yellow"));
            for(int i=0;i<6;i++){var chunk=Body("Load ice "+i,hinge,new Vector3((i%3-1)*width*.25f,.22f+(i/3)*.22f,-length*.3f+(i%2)*.19f),.33f,.32f,.4f,Finish("Ice"));chunk.transform.localRotation=Quaternion.Euler(i*13,i*37,0);chunk.SetActive(false);}
        }
        static void Robot(Transform root,MachineKind kind)
        {
            bool advanced=kind==MachineKind.AdvancedBreaker||kind==MachineKind.AdvancedVacuum||kind==MachineKind.AdvancedMelter,melter=kind==MachineKind.Melter||kind==MachineKind.AdvancedMelter;bool vacuum=kind==MachineKind.Vacuum||kind==MachineKind.AdvancedVacuum;float width=advanced?1.7f:1.22f,length=advanced?2.4f:1.8f;
            var paint=Finish(vacuum?"White":melter?"Teal":"Yellow");Body("Contoured rover monocoque",root,new Vector3(0,.57f,0),width,.54f,length,paint);
            Body("Recessed traction undertray",root,new Vector3(0,.34f,0),width*.82f,.22f,length*.88f,Finish("Dark"));
            int count=advanced?3:2;foreach(float side in new[]{-1f,1f})for(int i=0;i<count;i++)Wheel(root,new Vector3(side*width*.51f,.31f,Mathf.Lerp(-length*.34f,length*.34f,i/(float)(count-1))),advanced?.34f:.31f,.2f);
            Body("Sealed battery cartridge",root,new Vector3(0,.9f,.3f),width*.74f,.3f,.65f,Finish("White"));
            foreach(float x in new[]{-.28f,.28f})Tube("Removable lifting handle",root,new[]{new Vector3(x,.98f,.12f),new Vector3(x,1.16f,.12f),new Vector3(x,1.16f,.48f),new Vector3(x,.98f,.48f)},.025f,Finish("Dark"));
            for(int i=0;i<5;i++)Panel("Battery heat sink",root,new Vector3(width*.38f,.78f,.15f+i*.08f),new Vector3(.075f,.3f,.022f),Finish("Steel"));
            Tube("Protected power loom",root,new[]{new Vector3(-width*.4f,.67f,-.1f),new Vector3(-width*.45f,.8f,.43f),new Vector3(-.32f,.95f,.74f),new Vector3(0,.95f,.93f)},.035f,Finish("Rubber"));
            var head=new GameObject("Valve working head").transform;head.SetParent(root,false);head.localPosition=new Vector3(0,.88f,length*.4f);
            if(vacuum){Bucket(root,advanced);var nozzle=Lathe("Snow intake bell",head,new Vector3(0,0,.15f),new[]{new Vector2(.22f,0),new Vector2(.28f,.18f),new Vector2(.43f,.45f),new Vector2(.43f,.52f),new Vector2(.33f,.52f),new Vector2(.23f,.1f)},Finish("Steel"));nozzle.transform.localRotation=Quaternion.Euler(90,0,0);Tube("Suction hose",root,new[]{new Vector3(0,.95f,.7f),new Vector3(0,1.35f,.3f),new Vector3(0,1.3f,-.5f),new Vector3(0,1,-.7f)},.12f,Finish("Rubber"));}else if(melter){
                Body("Thermal gimbal casing",head,Vector3.zero,.74f,.52f,.62f,Finish("White"));
                var barrel=Lathe("Flared ceramic thermal nozzle",head,new Vector3(0,0,.25f),new[]{new Vector2(.27f,0),new Vector2(.29f,.07f),new Vector2(.22f,.12f),new Vector2(.18f,.5f),new Vector2(.24f,.56f),new Vector2(.24f,.63f),new Vector2(.16f,.63f),new Vector2(.16f,.54f)},Finish("Steel"));barrel.transform.localRotation=Quaternion.Euler(90,0,0);
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Tube("Nozzle guard strut",head,new[]{new Vector3(Mathf.Cos(a)*.24f,Mathf.Sin(a)*.24f,.25f),new Vector3(Mathf.Cos(a)*.22f,Mathf.Sin(a)*.22f,.87f)},.013f,Finish("Dark"));}
                Lathe("Thermal emitter element",head,new Vector3(0,0,.8f),new[]{new Vector2(0,0),new Vector2(.14f,0),new Vector2(.14f,.04f),new Vector2(0,.04f)},Finish("Hot")).transform.localRotation=Quaternion.Euler(90,0,0);
                Body("Twin coolant pack",root,new Vector3(0,.94f,-.5f),.85f,.58f,.68f,Finish("Teal"));
                foreach(float x in new[]{-.26f,.26f})Tube("Insulated thermal loop",root,new[]{new Vector3(x,1.05f,-.65f),new Vector3(x*1.6f,1.15f,-.1f),new Vector3(x*1.6f,1.03f,.6f),new Vector3(x,.91f,1)},.046f,Finish("Rubber"));
            }else{
                Bucket(root,advanced);
                foreach(float x in new[]{-.3f,.3f}){Tube("Forged hammer linkage",head,new[]{new Vector3(x,-.13f,-.25f),new Vector3(x,.23f,.15f),new Vector3(x,.03f,.58f)},.065f,Finish("Steel"));Tube("Hydraulic actuator",head,new[]{new Vector3(x,-.2f,-.2f),new Vector3(x,.16f,.24f)},.055f,Finish("Dark"));}
                var hammer=new GameObject("Fan breaker rotor").transform;hammer.SetParent(head,false);hammer.localPosition=new Vector3(0,-.05f,.64f);hammer.localRotation=Quaternion.Euler(0,0,90);
                Lathe("Impact rotor housing",hammer,Vector3.zero,new[]{new Vector2(0,-.43f),new Vector2(.23f,-.43f),new Vector2(.29f,-.32f),new Vector2(.29f,.32f),new Vector2(.23f,.43f),new Vector2(0,.43f)},paint);
                for(int i=0;i<10;i++)for(int j=0;j<(advanced?3:2);j++){float a=i*Mathf.PI/5;var tooth=Body("Carbide impact tooth",hammer,new Vector3(Mathf.Cos(a)*.29f,-.28f+j*.28f,Mathf.Sin(a)*.29f),.12f,.14f,.15f,Finish("Steel"));tooth.transform.localRotation=Quaternion.Euler(0,i*36,0);}
            }
            foreach(float side in new[]{-1f,1f}){
                var pod=new GameObject("Fan propulsion rotor").transform;pod.SetParent(root,false);pod.localPosition=new Vector3(side*width*.51f,.89f,-.36f);
                Lathe("Ducted lift fan housing",pod,Vector3.zero,new[]{new Vector2(.17f,-.18f),new Vector2(.29f,-.13f),new Vector2(.32f,.1f),new Vector2(.27f,.16f),new Vector2(.20f,.16f),new Vector2(.20f,-.13f)},Finish("Steel"));
                for(int blade=0;blade<5;blade++){float a=blade*Mathf.PI*2/5;var fin=Panel("Lift impeller blade",pod,new Vector3(Mathf.Cos(a)*.12f,0,Mathf.Sin(a)*.12f),new Vector3(.2f,.035f,.07f),Finish("Dark"));fin.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);}
            }
            for(int i=0;i<3;i++)Panel("Status light cell",root,new Vector3(-.18f+i*.18f,1.08f,.49f),new Vector3(.09f,.025f,.06f),Finish("Signal"));
        }
        static void Plant(Transform root,bool advanced)
        {
            var paint=Finish(advanced?"Teal":"White");float width=advanced?4.6f:3.6f,depth=advanced?4.7f:3.7f;
            Body("Chamfered insulated plant skid",root,new Vector3(0,.24f,0),width,.4f,depth,Finish("Dark"));
            foreach(float x in new[]{-width*.38f,width*.38f}){Body("Skid rail foot",root,new Vector3(x,.1f,0),.38f,.18f,depth,Finish("Steel"));Tube("Protective perimeter rail",root,new[]{new Vector3(x,.42f,-depth*.43f),new Vector3(x,.7f,-depth*.32f),new Vector3(x,.7f,depth*.4f)},.045f,Finish("Yellow"));}
            int reactors=advanced?2:1;
            for(int j=0;j<reactors;j++){
                float x=advanced?(j==0?-.87f:.87f):-.35f;Vector3 p=new Vector3(x,0,.3f);
                Lathe("Glacial crystal processing vessel",root,p,new[]{new Vector2(0,.4f),new Vector2(.62f,.4f),new Vector2(.76f,.64f),new Vector2(.76f,2.65f),new Vector2(.68f,2.95f),new Vector2(.44f,3.12f),new Vector2(0,3.12f)},paint);
                for(int ring=0;ring<4;ring++)Lathe("Pressure flange and joint",root,p,new[]{new Vector2(.76f,.68f+ring*.67f),new Vector2(.8f,.7f+ring*.67f),new Vector2(.8f,.76f+ring*.67f),new Vector2(.76f,.78f+ring*.67f)},Finish("Steel"));
                Body("Inspection chamber glass",root,p+new Vector3(0,1.82f,-.75f),.69f,.9f,.13f,Finish("Glass"));
                var core=new GameObject("Fan crystal rotor").transform;core.SetParent(root,false);core.localPosition=p+new Vector3(0,1.75f,-.84f);
                for(int i=0;i<3;i++){var crystal=Body("Contained anomalous crystal",core,new Vector3((i-1)*.17f,(i%2)*.15f,0),.12f,.4f,.09f,Finish("Signal"));crystal.transform.localRotation=Quaternion.Euler(10,i*20-20,i*11-10);}
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Tube("Vessel tie rod",root,new[]{p+new Vector3(Mathf.Cos(a)*.77f,.8f,Mathf.Sin(a)*.77f),p+new Vector3(Mathf.Cos(a)*.77f,2.66f,Mathf.Sin(a)*.77f)},.018f,Finish("Dark"));}
                Tube("Crystal transfer conduit",root,new[]{new Vector3(0,.8f,-depth*.5f),new Vector3(0,1.05f,-1.23f),p+new Vector3(0,1.05f,-.72f)},.19f,Finish("Steel"));
            }
            Body("Insulated stock bunker",root,advanced?new Vector3(0,1.05f,1.58f):new Vector3(.95f,1.05f,.52f),advanced?3.5f:.82f,advanced?1:1.35f,advanced?.65f:2.1f,Finish("Teal"));
            for(int i=0;i<6;i++)Panel("Bunker cooling rib",root,new Vector3(width*.4f,.75f+i*.16f,.8f),new Vector3(.18f,.045f,1.45f),Finish("Steel"));
            var intake=Hull("Integrated conveyor receiving throat",root,new Vector3(0,.96f,-depth*.5f+.18f),new[]{new Vector4(-.28f,1.42f,.9f,0),new Vector4(0,1.3f,.8f,0),new Vector4(.64f,.68f,.45f,.12f)},Finish("Yellow"));
            Panel("Dark open receiving aperture",root,new Vector3(0,.97f,-depth*.5f-.11f),new Vector3(1.1f,.66f,.016f),Finish("Dark"));
            Body("Electrical control cabinet",root,new Vector3(width*.36f,1.04f,-.65f),.62f,1.35f,.83f,Finish("White"));
            Panel("Control glass bezel",root,new Vector3(width*.36f,1.34f,-1.08f),new Vector3(.48f,.42f,.04f),Finish("Glass"));
            for(int i=0;i<3;i++)Panel("Charge status bar",root,new Vector3(width*.36f-.14f+i*.14f,1.1f,-1.1f),new Vector3(.08f,.025f,.025f),Finish("Signal"));
            for(int slot=0;slot<(advanced?2:1);slot++){
                Vector3 local=new Vector3((advanced?4.6f:3.6f),0,advanced?-1.1f+slot*2.2f:-.7f);
                Body("Integrated charging arm",root,new Vector3(width*.5f,.58f,local.z),.28f,.35f,.5f,Finish("Yellow"));
                Tube("Protected charging lead",root,new[]{new Vector3(width*.46f,1.25f,local.z),new Vector3(width*.58f,.66f,local.z-.28f),new Vector3(local.x-.35f,.15f,local.z-.35f),new Vector3(local.x-.2f,.15f,local.z+.15f)},.035f,Finish("Rubber"));
                Body("Dock contact platform",root,local+new Vector3(0,.025f,0),1.3f,.05f,1.65f,Finish("Dark"));for(int i=0;i<2;i++)Panel("Protected charging contact",root,local+new Vector3((i==0?-.34f:.34f),.06f,.2f),new Vector3(.13f,.025f,.45f),Finish("Steel"));
            }
            for(int i=0;i<7;i++)Panel("Reactor exhaust louver",root,new Vector3(0,3.18f,.14f+i*.08f),new Vector3(.7f,.035f,.04f),Finish("Dark"));
        }
        static void Belt(Transform root,int bend)
        {
            var positions=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            for(int i=0;i<=24;i++){
                float t=i/24f;Vector3 p=AutomationPorts.BeltLocal(t,bend),d=AutomationPorts.BeltLocal(Mathf.Min(1,t+.01f),bend)-AutomationPorts.BeltLocal(Mathf.Max(0,t-.01f),bend);d.y=0;Vector3 across=Vector3.Cross(Vector3.up,d.normalized);
                positions.Add(p-across*.43f);positions.Add(p+across*.43f);uv.Add(new Vector2(0,t*5));uv.Add(new Vector2(1,t*5));if(i>0){int k=(i-1)*2;indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}
            }
            var mesh=new Mesh{name="Continuous conveyor ribbon"};mesh.SetVertices(positions);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();MeshObject("Moving belt surface",root,mesh,Finish("Belt"));
            foreach(float side in new[]{-1f,1f}){
                var rail=new Vector3[25];for(int i=0;i<25;i++){float t=i/24f;var p=AutomationPorts.BeltLocal(t,bend);var d=AutomationPorts.BeltLocal(Mathf.Min(1,t+.01f),bend)-AutomationPorts.BeltLocal(Mathf.Max(0,t-.01f),bend);rail[i]=p+Vector3.Cross(Vector3.up,d.normalized)*side*.54f+Vector3.up*.09f;}Tube("Formed conveyor side rail",root,rail,.075f,Finish("Yellow"));
            }
            for(int i=0;i<=10;i++){
                float t=i/10f;Vector3 p=AutomationPorts.BeltLocal(t,bend),d=AutomationPorts.BeltLocal(Mathf.Min(1,t+.01f),bend)-AutomationPorts.BeltLocal(Mathf.Max(0,t-.01f),bend);float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                var roller=new GameObject("Fan conveyor roller").transform;roller.SetParent(root,false);roller.localPosition=p-Vector3.up*.085f;roller.localRotation=Quaternion.Euler(0,yaw,90);
                Lathe("Bearing roller",roller,Vector3.zero,new[]{new Vector2(0,-.49f),new Vector2(.07f,-.49f),new Vector2(.09f,-.43f),new Vector2(.09f,.43f),new Vector2(.07f,.49f),new Vector2(0,.49f)},Finish("Steel"),16);
                if(i%5==0){foreach(float side in new[]{-1f,1f}){Vector3 foot=p+Quaternion.Euler(0,yaw,0)*Vector3.right*side*.53f;Panel("Adjustable trestle leg",root,new Vector3(foot.x,.31f,foot.z),new Vector3(.09f,.6f,.09f),Finish("Steel"));Body("Trestle stabilizer foot",root,new Vector3(foot.x,.06f,foot.z),.3f,.08f,.5f,Finish("Dark"));}}
            }
            Body("Geared conveyor drive",root,AutomationPorts.BeltLocal(.85f,bend)+Vector3.right*.75f,.45f,.4f,.65f,Finish("Teal"));
            foreach(float side in new[]{-1f,1f})Panel("Integrated unloading wing",root,new Vector3(side*.55f,.94f,-2.36f),new Vector3(.07f,.38f,.7f),Finish("Steel"));
        }
        static void WaterModel(Transform root,MachineKind kind){
            var paint=Finish(kind==MachineKind.WaterMelter?"Yellow":kind==MachineKind.SnowStation?"Teal":"White");
            if(kind==MachineKind.Pipe){Tube("Insulated water conduit",root,new[]{new Vector3(0,.45f,-2.5f),new Vector3(0,.45f,2.5f)},.16f,Finish("Steel"));for(int i=0;i<5;i++)Body("Pipe saddle",root,new Vector3(0,.18f,-2+i),.65f,.35f,.18f,Finish("Dark"));return;}
            Body("Industrial skid",root,new Vector3(0,.15f,0),1.8f,.25f,1.7f,Finish("Dark"));
            int count=kind==MachineKind.Purifier?2:1;for(int j=0;j<count;j++){
                float x=count==1?0:j*.75f-.375f,r=count==1?.68f:.32f;
                Lathe("Sealed processing vessel",root,new Vector3(x,0,0),new[]{new Vector2(0,.28f),new Vector2(r*.8f,.28f),new Vector2(r,.47f),new Vector2(r,1.55f),new Vector2(r*.8f,1.8f),new Vector2(0,1.85f)},paint);
                for(int i=0;i<3;i++)Lathe("Bolted pressure flange",root,new Vector3(x,0,0),new[]{new Vector2(r,.5f+i*.5f),new Vector2(r+.04f,.52f+i*.5f),new Vector2(r+.04f,.58f+i*.5f),new Vector2(r,.6f+i*.5f)},Finish("Steel"));
            }
            Body("Instrument console",root,new Vector3(.45f,.96f,-.72f),.45f,.75f,.3f,Finish("Dark"));Panel("Level and flow display",root,new Vector3(.45f,1.14f,-.89f),new Vector3(.32f,.4f,.025f),Finish("Glass"));
            foreach(float side in new[]{-1f,1f})Tube("Protected liquid connection",root,new[]{new Vector3(side*.75f,.55f,-.8f),new Vector3(side*.83f,.55f,0),new Vector3(side*.73f,1.1f,.25f)},.09f,Finish("Steel"));
            for(int i=0;i<4;i++)Panel("Cooling grille",root,new Vector3(-.45f,.8f+i*.11f,-.66f),new Vector3(.38f,.04f,.06f),Finish("Dark"));
        }
        public static GameObject Build(MachineKind kind,int bend=0)
        {
            var root=new GameObject("Polar automation "+kind);
            if(kind==MachineKind.Plant||kind==MachineKind.AdvancedPlant)Plant(root.transform,kind==MachineKind.AdvancedPlant);else if(kind==MachineKind.Belt)Belt(root.transform,bend);else if((int)kind>=(int)MachineKind.SnowStation&&(int)kind<=(int)MachineKind.Pipe)WaterModel(root.transform,kind);else Robot(root.transform,kind);
            IndustrialArt.Batch(root.transform);return root;
        }
        public static GameObject Cargo(Transform parent){var g=Hull("Conveyed glacial batch",parent,Vector3.zero,new[]{new Vector4(-.27f,.28f,.3f,0),new Vector4(-.12f,.48f,.4f,.05f),new Vector4(.13f,.44f,.36f,.02f),new Vector4(.25f,.23f,.24f,-.03f)},Finish("Ice"));return g;}
    }
}
