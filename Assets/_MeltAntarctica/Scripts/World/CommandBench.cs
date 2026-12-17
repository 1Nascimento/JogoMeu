using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public static class CommandBench
    {
        // A clipped, extruded profile, with independent top/side UVs in metres.
        static GameObject Profile(string name,Transform parent,Vector3 pos,float width,float depth,float thickness,Material mat)
        {
            float x=width*.5f,z=depth*.5f,c=Mathf.Min(.18f,Mathf.Min(x,z)*.35f);
            Vector2[] ring={new Vector2(-x+c,-z),new Vector2(x-c,-z),new Vector2(x,-z+c),new Vector2(x,z-c),new Vector2(x-c,z),new Vector2(-x+c,z),new Vector2(-x,z-c),new Vector2(-x,-z+c)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int side=0;side<2;side++){float y=(side==0?-.5f:.5f)*thickness;int start=v.Count;v.Add(new Vector3(0,y,0));uv.Add(Vector2.one*.5f);foreach(var p in ring){v.Add(new Vector3(p.x,y,p.y));uv.Add(new Vector2(p.x*3,p.y*3));}for(int i=0;i<8;i++){int a=start+1+i,b=start+1+(i+1)%8;tri.AddRange(side==0?new[]{start,a,b}:new[]{start,b,a});}}
            for(int i=0;i<8;i++){var a=ring[i];var b=ring[(i+1)%8];int k=v.Count;v.AddRange(new[]{new Vector3(a.x,-thickness*.5f,a.y),new Vector3(b.x,-thickness*.5f,b.y),new Vector3(a.x,thickness*.5f,a.y),new Vector3(b.x,thickness*.5f,b.y)});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});tri.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}
            var mesh=new Mesh{name=name+" profile"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<OwnedVisualMesh>();return g;
        }
        static void Screen(Transform parent,Vector3 pos,float width,float height,CentralStation station)
        {
            var mesh=new Mesh{name="Display face UV 0..1"};mesh.vertices=new[]{new Vector3(-width/2,-height/2,0),new Vector3(width/2,-height/2,0),new Vector3(-width/2,height/2,0),new Vector3(width/2,height/2,0)};mesh.uv=new[]{Vector2.right,Vector2.zero,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,2,1,3};mesh.RecalculateNormals();var g=new GameObject("Station schematic display - environmental");g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("CommandArt/StationScreen");g.AddComponent<OwnedVisualMesh>();g.GetComponent<MeshRenderer>().enabled=false;g.AddComponent<SectorDisplay>().Configure(station,false);
        }
        public static void Build(BetaWorld w,Transform central,CentralStation station)
        {
            var p=CentralLayout.Position(station);bool left=p.x<0,right=p.x>0;Vector3 desk=left?p+Vector3.left*2:right?p+Vector3.right*2:p+Vector3.back*1.5f;
            var root=new GameObject("Command assembly "+station).transform;root.SetParent(central,false);root.localPosition=new Vector3(desk.x,0,desk.z);root.localRotation=Quaternion.Euler(0,left?90:right?-90:0,0);
            var frame=IndustrialArt.Mat(1);var steel=IndustrialArt.Mat(2);var rubber=IndustrialArt.Mat(3);var paint=IndustrialArt.Mat(4);var blue=IndustrialArt.Mat(5);
            // The upper slab is thin; the space underneath and the split pedestal define the silhouette.
            Profile("Machined worktop",root,new Vector3(0,1.57f,0),2.95f,1.2f,.075f,paint);
            Profile("Rubber edge insert",root,new Vector3(0,1.525f,0),2.97f,1.21f,.018f,rubber);
            Profile("Lower structural tray",root,new Vector3(0,1.48f,-.08f),2.64f,.87f,.055f,steel);
            foreach(float x in new[]{-1.08f,1.08f}){
                Profile("Pedestal foot",root,new Vector3(x,.4f,-.02f),.58f,.95f,.07f,frame);
                Profile("Cabinet enclosure",root,new Vector3(x,.94f,-.11f),.55f,.78f,1.03f,blue);
                IndustrialArt.Box("Separate cabinet door",root,new Vector3(x,.95f,.292f),new Vector3(.47f,.88f,.035f),paint);
                IndustrialArt.Tube("Cabinet U handle",root,new[]{new Vector3(x+.13f,.96f,.318f),new Vector3(x+.13f,.96f,.365f),new Vector3(x+.13f,1.15f,.365f),new Vector3(x+.13f,1.15f,.318f)},.012f,steel);
                for(int i=0;i<4;i++)IndustrialArt.Box("Pedestal cooling slot",root,new Vector3(x,.62f+i*.034f,.313f),new Vector3(.27f,.012f,.006f),rubber);
            }
            IndustrialArt.Tube("Cross brace",root,new[]{new Vector3(-1.1f,.72f,-.28f),new Vector3(1.1f,.72f,-.28f)},.036f,steel);
            Profile("Monitor swivel foot",root,new Vector3(-.1f,1.64f,-.27f),.5f,.35f,.045f,frame);
            IndustrialArt.Box("Monitor articulated support",root,new Vector3(-.1f,1.83f,-.3f),new Vector3(.075f,.36f,.075f),steel);
            var monitor=new GameObject("Monitor complete assembly").transform;monitor.SetParent(root,false);monitor.localPosition=new Vector3(-.1f,2.13f,-.29f);monitor.localRotation=Quaternion.Euler(-8,0,0);
            var body=Profile("Monitor rear housing",monitor,Vector3.zero,1.47f,.82f,.09f,frame);body.transform.localRotation=Quaternion.Euler(90,0,0);
            var rim=Profile("Monitor aluminium bezel",monitor,new Vector3(0,0,.045f),1.42f,.77f,.013f,steel);rim.transform.localRotation=Quaternion.Euler(90,0,0);
            Screen(monitor,new Vector3(0,0,.055f),1.33f,.665f,station);
            // Keyboard: discrete keycaps on a sloped moulded tray, with proper monitor leads.
            var keyboard=new GameObject("Keyboard and control deck").transform;keyboard.SetParent(root,false);keyboard.localPosition=new Vector3(-.24f,1.64f,.32f);keyboard.localRotation=Quaternion.Euler(-7,0,0);
            Profile("Keyboard moulding",keyboard,Vector3.zero,.91f,.28f,.03f,frame);
            for(int row=0;row<4;row++)for(int key=0;key<12;key++)IndustrialArt.Box("Keycap",keyboard,new Vector3(-.39f+key*.069f,.025f,-.095f+row*.055f),new Vector3(.055f,.014f,.041f),row==0?blue:rubber);
            IndustrialArt.Box("Spacebar",keyboard,new Vector3(0,.03f,.103f),new Vector3(.35f,.017f,.031f),paint);
            Profile("Control pod",root,new Vector3(.67f,1.64f,.28f),.42f,.36f,.035f,frame);
            for(int i=0;i<3;i++)w.Shape(PrimitiveType.Cylinder,"Tactile control",new Vector3(.54f+i*.12f,1.68f,.25f),new Vector3(.07f,.015f,.07f),i==0?IndustrialArt.Mat(0):rubber,false,root);
            IndustrialArt.Tube("Monitor power lead",root,new[]{new Vector3(-.1f,2.04f,-.36f),new Vector3(-.1f,1.74f,-.43f),new Vector3(.15f,1.63f,-.45f),new Vector3(.82f,1.61f,-.45f),new Vector3(.95f,1.3f,-.43f)},.012f,rubber);
            IndustrialArt.Tube("Keyboard lead",root,new[]{new Vector3(-.25f,1.65f,.18f),new Vector3(-.35f,1.62f,-.02f),new Vector3(-.45f,1.62f,-.46f),new Vector3(-.1f,1.8f,-.39f)},.006f,rubber);
            // Different equipment per sector, placed at the rear corner of the slab.
            if(station==CentralStation.Sales){Profile("Shipping label printer",root,new Vector3(.9f,1.8f,-.24f),.32f,.3f,.3f,paint);IndustrialArt.Box("Printer output slot",root,new Vector3(.9f,1.8f,-.078f),new Vector3(.24f,.022f,.007f),rubber);}
            if(station==CentralStation.Collection)w.Shape(PrimitiveType.Capsule,"Specimen container",new Vector3(.93f,1.84f,-.24f),new Vector3(.18f,.19f,.18f),steel,false,root);
            if(station==CentralStation.Energy){Profile("Charger dock",root,new Vector3(.9f,1.69f,-.24f),.36f,.32f,.12f,blue);for(int i=0;i<3;i++)IndustrialArt.Box("Battery cartridge",root,new Vector3(.8f+i*.1f,1.85f,-.24f),new Vector3(.065f,.24f,.14f),frame);}
            if(station==CentralStation.Upgrades||station==CentralStation.Shop){var mount=new GameObject("Bench equipment mount").transform;mount.SetParent(root,false);mount.localPosition=new Vector3(.95f,1.86f,-.24f);mount.localRotation=Quaternion.Euler(0,-90,0);EquipmentRig.BuildModel(w,mount,station==CentralStation.Shop?1:2,false);}
            if(station==CentralStation.Upgrades||station==CentralStation.Shop){
                Profile("Tool cradle foot",root,new Vector3(.95f,1.625f,-.24f),.36f,.25f,.035f,frame);
                IndustrialArt.Box("Tool cradle riser",root,new Vector3(.95f,1.69f,-.24f),new Vector3(.07f,.1f,.07f),steel);
                foreach(float x in new[]{.86f,1.04f})IndustrialArt.Tube("Padded tool saddle",root,new[]{new Vector3(x,1.78f,-.31f),new Vector3(x,1.735f,-.31f),new Vector3(x,1.735f,-.17f),new Vector3(x,1.78f,-.17f)},.014f,rubber);
            }
            IndustrialArt.Batch(root);
        }
    }
}
