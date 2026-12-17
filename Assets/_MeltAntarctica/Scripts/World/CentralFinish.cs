using UnityEngine;
namespace MeltAntarctica
{
    public static class CentralFinish
    {
        static void Skin(Transform target,Material material)
        {
            var renderer=target.GetComponent<MeshRenderer>();if(renderer==null)return;renderer.enabled=false;
            var size=target.localScale;var visual=IndustrialArt.Box(target.name+" finish",target,Vector3.zero,size,material);visual.transform.localScale=new Vector3(1/size.x,1/size.y,1/size.z);
        }
        public static void Apply(BetaWorld w,Transform root)
        {
            var frame=IndustrialArt.Mat(1);var metal=IndustrialArt.Mat(2);var ivory=IndustrialArt.Mat(4);var blue=IndustrialArt.Mat(5);var rubber=IndustrialArt.Mat(3);
            // Original collision objects remain in place; visual skins use metre-sized bevels.
            var originals=new Transform[root.childCount];for(int i=0;i<originals.Length;i++)originals[i]=root.GetChild(i);
            foreach(var t in originals){string n=t.name;
                bool obsolete=n=="Sector sign board"||n=="Aisle guide"||n.StartsWith("Counter ")||n=="Counter top"||n.StartsWith("Terminal display")||n=="Console pedestal"||n=="Console control"||n.StartsWith("Equipment showcase")||n=="Archive recovered sample";
                if(obsolete){foreach(var r in t.GetComponentsInChildren<Renderer>())r.enabled=false;continue;}
                if(n.StartsWith("Floor zone")){t.GetComponent<Renderer>().enabled=false;continue;}
                if(n=="Central floor"){
                    t.gameObject.AddComponent<FootstepMaterial>();
                    var floor=new Material(IndustrialArt.Mat(8));floor.SetTextureScale("_BaseMap",new Vector2(28,22));floor.SetTextureScale("_BumpMap",new Vector2(28,22));floor.SetTextureScale("_MetallicGlossMap",new Vector2(28,22));t.GetComponent<Renderer>().sharedMaterial=floor;continue;
                }
                if(n=="Central roof"||n=="Rear wall"||n=="Side wall"||n=="Front wall")Skin(t,ivory);
                else if(n=="Ceiling light housing")Skin(t,ivory);
                else if(n.Contains("sign board")||n.StartsWith("Automatic door")||n=="Door header")Skin(t,frame);
                else if(n.StartsWith("Recovery shipping crate"))Skin(t,blue);
                else if(n=="Interior support"||n=="Rounded structural column"||n=="Exterior panel rib")t.GetComponent<Renderer>().sharedMaterial=frame;
                else if(n=="Front window"||n=="Window interior")Skin(t,IndustrialArt.Mat(7));
            }
            foreach(float side in new[]{-1f,1f}){
                float x=side*13.65f;
                for(int i=0;i<10;i++){
                    float z=-14.5f-i*2;
                    IndustrialArt.Box("Insulated interior wall panel",root,new Vector3(x,3.1f,z),new Vector3(.09f,3.65f,1.92f),ivory);
                    IndustrialArt.Box("Lower scuff panel",root,new Vector3(x-side*.055f,.79f,z),new Vector3(.07f,.75f,1.92f),frame);
                    IndustrialArt.Box("Panel fastening rail",root,new Vector3(x-side*.06f,5.12f,z),new Vector3(.08f,.09f,1.95f),metal);
                    IndustrialArt.Box("Exterior insulated module",root,new Vector3(side*14.25f,2.95f,z),new Vector3(.08f,4.9f,1.9f),i%3==0?blue:ivory);
                }
                IndustrialArt.Tube("Organised wall conduit",root,new[]{new Vector3(side*13.5f,1.35f,-14),new Vector3(side*13.5f,1.35f,-33.6f),new Vector3(side*12.8f,1.35f,-34.4f)},.035f,frame);
                for(int j=0;j<2;j++){
                    Vector3 c=new Vector3(side*12.8f,1.6f,-32.8f+j*1.2f);
                    IndustrialArt.Box("Expedition storage cabinet",root,c,new Vector3(1.05f,2.4f,.9f),blue);
                    IndustrialArt.Box("Cabinet plinth",root,new Vector3(c.x,.4f,c.z),new Vector3(1.06f,.1f,.92f),frame);
                    foreach(float y in new[]{.75f,2.4f})IndustrialArt.Box("Cabinet hinge",root,new Vector3(c.x-.45f,y,c.z+.49f),new Vector3(.05f,.14f,.035f),metal);
                    IndustrialArt.Tube("Storage cabinet grip",root,new[]{c+new Vector3(.28f,-.12f,.5f),c+new Vector3(.28f,-.12f,.55f),c+new Vector3(.28f,.14f,.55f),c+new Vector3(.28f,.14f,.5f)},.018f,metal);
                    IndustrialArt.Box("Cabinet door",root,c+Vector3.forward*.46f,new Vector3(.92f,2.17f,.035f),ivory);
                }
            }
            for(int i=-3;i<=3;i++){
                IndustrialArt.Box("Rear module panel",root,new Vector3(i*3.85f,2.9f,-34.72f),new Vector3(3.75f,4.9f,.08f),ivory);
                IndustrialArt.Box("Ceiling service cassette",root,new Vector3(i*3.8f,5.64f,-24),new Vector3(3.7f,.07f,20.2f),ivory);
            }
            foreach(float x in new[]{-8f,8f}){
                // Window frame fitted around the original glazing plane.
                foreach(float y in new[]{2.58f,4.22f})IndustrialArt.Box("Window insulated surround",root,new Vector3(x,y,-12.68f),new Vector3(8.3f,.13f,.12f),frame);
                foreach(float dx in new[]{-4.1f,0,4.1f})IndustrialArt.Box("Window mullion",root,new Vector3(x+dx,3.4f,-12.67f),new Vector3(.12f,1.63f,.13f),frame);
                IndustrialArt.Box("Access service hatch",root,new Vector3(x,1.5f,-12.72f),new Vector3(3.7f,.95f,.1f),blue);
                IndustrialArt.Box("Facade sill rail",root,new Vector3(x,.65f,-12.65f),new Vector3(11.5f,.16f,.16f),frame);
                for(int k=0;k<6;k++)IndustrialArt.Box("Intake grille louvre",root,new Vector3(x-1.2f+k*.48f,1.5f,-12.65f),new Vector3(.12f,.58f,.07f),frame);
            }
            foreach(float x in new[]{-2.08f,2.08f})IndustrialArt.Box("Door insulated jamb",root,new Vector3(x,2.1f,-12.7f),new Vector3(.14f,3.6f,.21f),metal);
            bool prototype=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-benchPrototype")>=0;
            for(int i=1;i<=7;i++){
                var station=(CentralStation)i;
                if(!prototype||station==CentralStation.Reports)CommandBench.Build(w,root,station);
                var p=CentralLayout.Position(station);
                bool left=p.x<0,right=p.x>0;
                var panel=new GameObject("Sector wall display "+station).transform;panel.SetParent(root,false);
                panel.localPosition=left?new Vector3(-13.16f,3.65f,p.z):right?new Vector3(13.16f,3.65f,p.z):new Vector3(0,3.65f,-34.48f);
                panel.localRotation=Quaternion.Euler(0,left?90:right?-90:0,0);
                IndustrialArt.Box("Digital panel architecture frame",panel,new Vector3(0,0,-.085f),new Vector3(3.8f,1.35f,.1f),frame);
                panel.gameObject.AddComponent<SectorDisplay>().Configure(station,true);
                foreach(float x in new[]{-1.7f,1.7f})foreach(float z in new[]{-1.35f,1.35f}){
                    IndustrialArt.Box("Proportional work-zone marking",root,new Vector3(p.x+x,.38f,p.z+z),new Vector3(.42f,.005f,.035f),metal);
                    IndustrialArt.Box("Work-zone corner",root,new Vector3(p.x+x+Mathf.Sign(x)*.2f,.38f,p.z+z-Mathf.Sign(z)*.19f),new Vector3(.035f,.005f,.4f),metal);
                }
            }
            // Recognisable transport case: lid seam, edge guards, catches and handles.
            Vector3 crate=new Vector3(10.6f,.75f,-33);
            IndustrialArt.Box("Transport case lid",root,crate+Vector3.up*.43f,new Vector3(1.62f,.07f,1.22f),frame);
            foreach(float x in new[]{-.68f,.68f}){
                IndustrialArt.Box("Transport case reinforcing band",root,crate+new Vector3(x,0,.608f),new Vector3(.07f,.72f,.025f),metal);
                IndustrialArt.Box("Transport case clasp",root,crate+new Vector3(x,.25f,.635f),new Vector3(.11f,.16f,.035f),frame);
            }
            IndustrialArt.Tube("Transport case carry grip",root,new[]{crate+new Vector3(-.23f,0,.64f),crate+new Vector3(-.23f,0,.71f),crate+new Vector3(.23f,0,.71f),crate+new Vector3(.23f,0,.64f)},.025f,rubber);
            EntranceDesign.Apply(w,root);
            foreach(var light in root.GetComponentsInChildren<Light>())if(light.name=="Interior light"){light.intensity=4;light.color=new Color(.9f,.95f,1);}
        }
    }
}
