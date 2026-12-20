using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        public static Material Finish(string name)=>Resources.Load<Material>("Automation/"+name)??IndustrialArt.Mat(name=="Steel"?2:name=="Rubber"?3:name=="White"?4:name=="Teal"?5:0);
        static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material material){var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<OwnedVisualMesh>();return g;}
        // Pressed hull: each section is a rounded rectangle (x = depth, y = width, z = height, w = height
        // offset) and the faces between sections stay flat, so bodies read as pressed and welded panels.
        public static GameObject Hull(string name,Transform parent,Vector3 pos,Vector4[] sections,Material material)
        {
            var rings=new List<Vector3[]>();foreach(var s in sections)rings.Add(HardSurface.RoundedSection(s.y,s.z,s.x,s.w,.3f));
            var result=MeshObject(name,parent,HardSurface.SmoothLoft(name,rings),material);result.transform.localPosition=pos;return result;
        }
        // Turned part. Every band of the profile keeps its own normals, so shoulders and lips stay crisp;
        // facets=true also cuts the circumference into flat faces (hex nuts, machined housings).
        public static GameObject Lathe(string name,Transform parent,Vector3 pos,Vector2[] profile,Material material,int sides=32,bool facets=false)
        {
            float circumference=0;foreach(var p in profile)circumference=Mathf.Max(circumference,p.x*Mathf.PI*2);
            Mesh mesh;if(facets&&sides>6)sides=Mathf.Max(sides,32);facets&=sides<=6;
            if(facets){
                var b=new HardSurface.Builder(HardSurface.UV);
                for(int j=1;j<profile.Length;j++){Vector2 a=profile[j-1],c=profile[j],d=c-a;if(d.sqrMagnitude<1e-10f)continue;Vector2 n2=new Vector2(d.y,-d.x).normalized;
                    for(int i=0;i<sides;i++){float a0=i*Mathf.PI*2/sides,a1=(i+1)*Mathf.PI*2/sides,am=(a0+a1)*.5f;
                        var q=new[]{new Vector3(Mathf.Cos(a0)*a.x,a.y,Mathf.Sin(a0)*a.x),new Vector3(Mathf.Cos(a1)*a.x,a.y,Mathf.Sin(a1)*a.x),new Vector3(Mathf.Cos(a1)*c.x,c.y,Mathf.Sin(a1)*c.x),new Vector3(Mathf.Cos(a0)*c.x,c.y,Mathf.Sin(a0)*c.x)};
                        if((q[0]-q[1]).sqrMagnitude<1e-12f)q=new[]{q[0],q[2],q[3]};else if((q[2]-q[3]).sqrMagnitude<1e-12f)q=new[]{q[0],q[1],q[2]};
                        Vector3 centre=Vector3.zero;foreach(var x in q)centre+=x;centre/=q.Length;
                        b.Poly(centre-new Vector3(Mathf.Cos(am)*n2.x,n2.y,Mathf.Sin(am)*n2.x),q);}}
                mesh=b.Build(name);
            }else{
                var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
                for(int j=1;j<profile.Length;j++){Vector2 a=profile[j-1],c=profile[j],d=c-a;if(d.sqrMagnitude<1e-10f)continue;Vector2 n2=new Vector2(d.y,-d.x).normalized;int start=v.Count;bool disc=Mathf.Abs(d.x)>Mathf.Abs(d.y);
                    for(int i=0;i<=sides;i++){float ang=i*Mathf.PI*2/sides,cos=Mathf.Cos(ang),sin=Mathf.Sin(ang);var normal=new Vector3(cos*n2.x,n2.y,sin*n2.x);
                        v.Add(new Vector3(cos*a.x,a.y,sin*a.x));n.Add(normal);uv.Add(disc?new Vector2(cos*a.x,sin*a.x)*HardSurface.UV:new Vector2(i/(float)sides*circumference*HardSurface.UV,a.y*HardSurface.UV));
                        v.Add(new Vector3(cos*c.x,c.y,sin*c.x));n.Add(normal);uv.Add(disc?new Vector2(cos*c.x,sin*c.x)*HardSurface.UV:new Vector2(i/(float)sides*circumference*HardSurface.UV,c.y*HardSurface.UV));
                        if(i<sides){int k=start+i*2;t.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});}}}
                mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
            }
            var g=MeshObject(name,parent,mesh,material);g.transform.localPosition=pos;return g;
        }
        static GameObject Body(string name,Transform root,Vector3 position,float width,float height,float length,Material material)
            =>Hull(name,root,position,new[]{new Vector4(-length*.5f,width*.8f,height*.75f,0),new Vector4(-length*.44f,width,height,0),new Vector4(length*.3f,width,height,0),new Vector4(length*.5f,width*.68f,height*.68f,-height*.04f)},material);
        static void Tube(string name,Transform parent,Vector3[] path,float radius,Material mat){var g=IndustrialArt.Tube(name,parent,path,radius,mat);g.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();}
        // Square structural section with chamfered edges following a path: rails, handles, frames, linkages.
        static void Beam(string name,Transform parent,Vector3[] path,float radius,Material mat)
        {
            float side=radius*1.8f;
            for(int i=1;i<path.Length;i++){Vector3 d=path[i]-path[i-1];float length=d.magnitude;if(length<1e-4f)continue;d/=length;
                var g=HardSurface.Part(name,parent,(path[i]+path[i-1])*.5f,HardSurface.ChamferBox(new Vector3(side,side,length+side*.96f)),mat,false);
                g.transform.localRotation=Quaternion.LookRotation(d,Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up);}
        }
        static GameObject Panel(string name,Transform root,Vector3 pos,Vector3 size,Material mat)=>HardSurface.Box(name,root,pos,size,mat);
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
                Beam("Bucket structural lip",hinge,new[]{new Vector3(side*width*.48f,.47f,-length*.78f),new Vector3(side*width*.48f,.57f,-length*.3f),new Vector3(side*width*.48f,.48f,length*.18f)},.025f,Finish("Steel"));
            }
            Panel("Rear gated lip",hinge,new Vector3(0,.24f,-length*.78f),new Vector3(width,.38f,.045f),Finish("Yellow"));
            for(int i=0;i<6;i++){var chunk=Body("Load ice "+i,hinge,new Vector3((i%3-1)*width*.25f,.22f+(i/3)*.22f,-length*.3f+(i%2)*.19f),.33f,.32f,.4f,Finish("Ice"));chunk.transform.localRotation=Quaternion.Euler(i*13,i*37,0);chunk.SetActive(false);}
        }
        static void Robot(Transform root,MachineKind kind)
        {
            bool advanced=kind==MachineKind.AdvancedBreaker;float width=advanced?1.7f:1.22f,length=advanced?2.4f:1.8f;
            var paint=Finish("Yellow");Body("Contoured rover monocoque",root,new Vector3(0,.57f,0),width,.54f,length,paint);
            Body("Recessed traction undertray",root,new Vector3(0,.34f,0),width*.82f,.22f,length*.88f,Finish("Dark"));
            int count=advanced?3:2;foreach(float side in new[]{-1f,1f})for(int i=0;i<count;i++)Wheel(root,new Vector3(side*width*.51f,.31f,Mathf.Lerp(-length*.34f,length*.34f,i/(float)(count-1))),advanced?.34f:.31f,.2f);
            Body("Sealed battery cartridge",root,new Vector3(0,.9f,.3f),width*.74f,.3f,.65f,Finish("White"));
            // Working details: armoured light bar, mud flaps behind every axle, side step, whip antenna and
            // chevron warning plates on the rear corners.
            Panel("Light bar housing",root,new Vector3(0,.86f,length*.47f),new Vector3(width*.62f,.1f,.09f),Finish("Dark"));
            foreach(float x in new[]{-.33f,-.11f,.11f,.33f})Panel("Work lamp",root,new Vector3(x*width*.9f,.86f,length*.47f+.05f),new Vector3(.12f,.055f,.02f),Finish("Signal"));
            foreach(float side in new[]{-1f,1f}){
                for(int i=0;i<count;i++)Panel("Moulded mud flap",root,new Vector3(side*width*.51f,.2f,Mathf.Lerp(-length*.34f,length*.34f,i/(float)(count-1))-.36f),new Vector3(.22f,.26f,.02f),Finish("Rubber"));
                Panel("Side access step",root,new Vector3(side*width*.56f,.48f,.05f),new Vector3(.1f,.03f,.34f),Finish("Steel"));
                for(int i=0;i<4;i++)Panel(i%2==0?"Chevron warning plate":"Chevron warning gap",root,new Vector3(side*(width*.5f-.03f-i*.07f),.5f,-length*.505f),new Vector3(.07f,.12f,.018f),Finish(i%2==0?"Yellow":"Dark"));
            }
            Beam("Whip antenna",root,new[]{new Vector3(-width*.36f,.98f,-.05f),new Vector3(-width*.36f,1.55f,-.08f)},.008f,Finish("Dark"));
            Panel("Antenna tip",root,new Vector3(-width*.36f,1.57f,-.08f),new Vector3(.03f,.03f,.03f),Finish("Signal"));
            foreach(float x in new[]{-.28f,.28f})Beam("Removable lifting handle",root,new[]{new Vector3(x,.98f,.12f),new Vector3(x,1.16f,.12f),new Vector3(x,1.16f,.48f),new Vector3(x,.98f,.48f)},.025f,Finish("Dark"));
            for(int i=0;i<5;i++)Panel("Battery heat sink",root,new Vector3(width*.38f,.78f,.15f+i*.08f),new Vector3(.075f,.3f,.022f),Finish("Steel"));
            Tube("Protected power loom",root,new[]{new Vector3(-width*.4f,.67f,-.1f),new Vector3(-width*.45f,.8f,.43f),new Vector3(-.32f,.95f,.74f),new Vector3(0,.95f,.93f)},.035f,Finish("Rubber"));
            var head=new GameObject("Valve working head").transform;head.SetParent(root,false);head.localPosition=new Vector3(0,.88f,length*.4f);
            {
                Bucket(root,advanced);
                foreach(float x in new[]{-.3f,.3f}){Beam("Forged hammer linkage",head,new[]{new Vector3(x,-.13f,-.25f),new Vector3(x,.23f,.15f),new Vector3(x,.03f,.58f)},.065f,Finish("Steel"));Tube("Hydraulic actuator",head,new[]{new Vector3(x,-.2f,-.2f),new Vector3(x,.16f,.24f)},.055f,Finish("Dark"));}
                var hammer=new GameObject("Fan breaker rotor").transform;hammer.SetParent(head,false);hammer.localPosition=new Vector3(0,-.05f,.64f);hammer.localRotation=Quaternion.Euler(0,0,90);
                Lathe("Impact rotor housing",hammer,Vector3.zero,new[]{new Vector2(0,-.43f),new Vector2(.23f,-.43f),new Vector2(.29f,-.32f),new Vector2(.29f,.32f),new Vector2(.23f,.43f),new Vector2(0,.43f)},paint,12,true);
                for(int i=0;i<10;i++)for(int j=0;j<(advanced?3:2);j++){float a=i*Mathf.PI/5;var tooth=Body("Carbide impact tooth",hammer,new Vector3(Mathf.Cos(a)*.29f,-.28f+j*.28f,Mathf.Sin(a)*.29f),.12f,.14f,.15f,Finish("Steel"));tooth.transform.localRotation=Quaternion.Euler(0,i*36,0);}
            }
            for(int i=0;i<3;i++)Panel("Status light cell",root,new Vector3(-.18f+i*.18f,1.08f,.49f),new Vector3(.09f,.025f,.06f),Finish("Signal"));
        }
        static void Plant(Transform root,bool advanced)
        {
            var paint=Finish(advanced?"Teal":"White");float width=advanced?4.6f:3.6f,depth=advanced?4.7f:3.7f;
            Body("Chamfered insulated plant skid",root,new Vector3(0,.24f,0),width,.4f,depth,Finish("Dark"));
            foreach(float x in new[]{-width*.38f,width*.38f}){Body("Skid rail foot",root,new Vector3(x,.1f,0),.38f,.18f,depth,Finish("Steel"));Beam("Protective perimeter rail",root,new[]{new Vector3(x,.42f,-depth*.43f),new Vector3(x,.7f,-depth*.32f),new Vector3(x,.7f,depth*.4f)},.045f,Finish("Yellow"));}
            int reactors=advanced?2:1;
            for(int j=0;j<reactors;j++){
                float x=advanced?(j==0?-.87f:.87f):-.35f;Vector3 p=new Vector3(x,0,.3f);
                Lathe("Glacial crystal processing vessel",root,p,new[]{new Vector2(0,.4f),new Vector2(.62f,.4f),new Vector2(.76f,.64f),new Vector2(.76f,2.65f),new Vector2(.68f,2.95f),new Vector2(.44f,3.12f),new Vector2(0,3.12f)},paint,12,true);
                for(int ring=0;ring<4;ring++)Lathe("Pressure flange and joint",root,p,new[]{new Vector2(.76f,.68f+ring*.67f),new Vector2(.8f,.7f+ring*.67f),new Vector2(.8f,.76f+ring*.67f),new Vector2(.76f,.78f+ring*.67f)},Finish("Steel"),12,true);
                Body("Inspection chamber glass",root,p+new Vector3(0,1.82f,-.75f),.69f,.9f,.13f,Finish("Glass"));
                var core=new GameObject("Fan crystal rotor").transform;core.SetParent(root,false);core.localPosition=p+new Vector3(0,1.75f,-.84f);
                for(int i=0;i<3;i++){var crystal=Body("Contained anomalous crystal",core,new Vector3((i-1)*.17f,(i%2)*.15f,0),.12f,.4f,.09f,Finish("Signal"));crystal.transform.localRotation=Quaternion.Euler(10,i*20-20,i*11-10);}
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Beam("Vessel tie rod",root,new[]{p+new Vector3(Mathf.Cos(a)*.77f,.8f,Mathf.Sin(a)*.77f),p+new Vector3(Mathf.Cos(a)*.77f,2.66f,Mathf.Sin(a)*.77f)},.018f,Finish("Dark"));}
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
                var rail=new Vector3[25];for(int i=0;i<25;i++){float t=i/24f;var p=AutomationPorts.BeltLocal(t,bend);var d=AutomationPorts.BeltLocal(Mathf.Min(1,t+.01f),bend)-AutomationPorts.BeltLocal(Mathf.Max(0,t-.01f),bend);rail[i]=p+Vector3.Cross(Vector3.up,d.normalized)*side*.54f+Vector3.up*.09f;}Beam("Formed conveyor side rail",root,rail,.075f,Finish("Yellow"));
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
        public static GameObject Build(MachineKind kind,int bend=0)
        {
            var root=new GameObject("Polar automation "+kind);
            if(kind==MachineKind.ThermalSaucer)Saucer(root.transform);else if(kind==MachineKind.Plant||kind==MachineKind.AdvancedPlant)Plant(root.transform,kind==MachineKind.AdvancedPlant);else if(kind==MachineKind.Belt)Belt(root.transform,bend);else if((int)kind>=(int)MachineKind.WaterMelter&&(int)kind<=(int)MachineKind.Pipe)WaterModel(root.transform,kind);else if(kind==MachineKind.ThermalDrone||kind==MachineKind.AdvancedThermalDrone)Drone(root.transform,kind==MachineKind.AdvancedThermalDrone);else if(kind==MachineKind.DroneStation)DroneStation(root.transform);else if(kind==MachineKind.AdvancedThermalCannon||kind==MachineKind.AutomaticThermalVehicle)Cannon(root.transform);else if(kind==MachineKind.VehicleDock)VehicleDockModel(root.transform);else Robot(root.transform,kind);
            IndustrialArt.Batch(root.transform);
            // Each rotor/wheel retains its own transform and animation. Only the fixed pieces inside it share draws.
            foreach(var pivot in root.GetComponentsInChildren<Transform>())if(pivot.name.StartsWith("Fan "))IndustrialArt.BatchRigidChildren(pivot);
            if(kind==MachineKind.ThermalSaucer)root.AddComponent<ThermalSaucerPresentation>().Initialize();
            if(kind==MachineKind.AdvancedThermalCannon||kind==MachineKind.AutomaticThermalVehicle)root.AddComponent<ThermalVehiclePresentation>().Initialize();return root;
        }
        public static GameObject Cargo(Transform parent){var g=Hull("Conveyed glacial batch",parent,Vector3.zero,new[]{new Vector4(-.27f,.28f,.3f,0),new Vector4(-.12f,.48f,.4f,.05f),new Vector4(.13f,.44f,.36f,.02f),new Vector4(.25f,.23f,.24f,-.03f)},Finish("Ice"));return g;}
    }
}
