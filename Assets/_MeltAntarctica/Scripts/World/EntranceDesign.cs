using TMPro;
using UnityEngine;
using System.Collections.Generic;
namespace MeltAntarctica
{
    // Original clipped extrusions and bespoke vector wordmark. Visual only: entrance physics stay intact.
    public static class EntranceDesign
    {
        static GameObject Plate(string name,Transform parent,Vector3 at,float width,float height,float cut,float thickness,Material mat)
        {
            float x=width/2,y=height/2;Vector2[] shape={new Vector2(-x+cut,-y),new Vector2(x-cut,-y),new Vector2(x,-y+cut),new Vector2(x,y-cut),new Vector2(x-cut,y),new Vector2(-x+cut,y),new Vector2(-x,y-cut),new Vector2(-x,-y+cut)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int side=0;side<2;side++){int start=v.Count;float z=(side==0?-.5f:.5f)*thickness;v.Add(new Vector3(0,0,z));uv.Add(Vector2.one*.5f);foreach(var q in shape){v.Add(new Vector3(q.x,q.y,z));uv.Add(new Vector2(q.x/width+.5f,q.y/height+.5f));}for(int i=0;i<8;i++){int a=start+1+i,b=start+1+(i+1)%8;t.AddRange(side==0?new[]{start,b,a}:new[]{start,a,b});}}
            for(int i=0;i<8;i++){var a=shape[i];var b=shape[(i+1)%8];int k=v.Count;v.AddRange(new[]{new Vector3(a.x,a.y,-thickness/2),new Vector3(b.x,b.y,-thickness/2),new Vector3(a.x,a.y,thickness/2),new Vector3(b.x,b.y,thickness/2)});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});t.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<OwnedVisualMesh>();return g;
        }
        static void Label(Transform parent,string text,Vector3 at,float size,float width)
        {
            var g=new GameObject(text);g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localRotation=Quaternion.Euler(0,180,0);var tmp=g.AddComponent<TextMeshPro>();tmp.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");tmp.fontSize=size;tmp.characterSpacing=12;tmp.rectTransform.sizeDelta=new Vector2(width,.5f);tmp.alignment=TextAlignmentOptions.Center;tmp.color=new Color(.7f,.82f,.84f);tmp.text=text;
        }
        static void Wordmark(Transform root)
        {
            // Wide chamfered single-line glyphs drawn for this expedition, not a system font.
            var logo=new GameObject("DEGELO custom vector lettering").transform;logo.SetParent(root,false);logo.localPosition=new Vector3(2.73f,5.49f,-10.40f);logo.localRotation=Quaternion.Euler(0,180,0);
            string[] glyphs={"0,0 0,1 .68,1 .9,.78 .9,.22 .68,0 0,0",".9,1 0,1 0,0 .9,0|0,.5 .72,.5",".9,.8 .7,1 .2,1 0,.8 0,.2 .2,0 .9,0 .9,.5 .5,.5",".9,1 0,1 0,0 .9,0|0,.5 .72,.5","0,1 0,0 .9,0",".2,0 0,.2 0,.8 .2,1 .7,1 .9,.8 .9,.2 .7,0 .2,0"};
            var glow=new Material(Shader.Find("Universal Render Pipeline/Unlit"));glow.SetColor("_BaseColor",new Color(.65f,.86f,.88f));glow.name="Polar wordmark enamel";
            for(int g=0;g<glyphs.Length;g++)foreach(var line in glyphs[g].Split('|')){var points=new List<Vector3>();foreach(var pair in line.Split(' ')){var xy=pair.Split(',');points.Add(new Vector3((float.Parse(xy[0],System.Globalization.CultureInfo.InvariantCulture)+g*1.18f)*.82f,float.Parse(xy[1],System.Globalization.CultureInfo.InvariantCulture)*.62f,0));}IndustrialArt.Tube("Precision logo stroke",logo,points.ToArray(),.026f,glow);}
        }
        public static void Apply(BetaWorld w,Transform root)
        {
            var metal=IndustrialArt.Mat(2);var dark=IndustrialArt.Mat(1);var paint=Resources.Load<Material>("CommandArt/FacadePanel");if(paint==null)paint=IndustrialArt.Mat(4);
            var glass=IndustrialArt.Mat(7);var rubber=IndustrialArt.Mat(3);
            var originals=root.GetComponentsInChildren<Renderer>();
            foreach(var r in originals){string n=r.gameObject.name;
                if(n=="Door stripe"||n.StartsWith("Automatic door")||n=="Entrance canopy"||n.StartsWith("Central sign board")||n.StartsWith("CENTRAL DE MISSÃO")||n.StartsWith("Front window")||n.StartsWith("Window interior")||n.StartsWith("Window insulated surround")||n.StartsWith("Window mullion")||n.StartsWith("Access service hatch")||n.StartsWith("Intake grille louvre"))r.enabled=false;
            }
            foreach(var door in root.GetComponentsInChildren<Transform>())if(door.name=="Automatic door left"||door.name=="Automatic door right"){
                var leaf=new GameObject("Insulated sliding leaf").transform;leaf.SetParent(door,false);leaf.localScale=new Vector3(1/door.localScale.x,1/door.localScale.y,1/door.localScale.z);
                IndustrialArt.Box("Sliding leaf gasket backing",leaf,Vector3.zero,new Vector3(1.9f,3.6f,.23f),rubber);
                foreach(float side in new[]{-1f,1f}){
                    Plate("Clipped sliding door face",leaf,new Vector3(0,0,side*.125f),1.9f,3.58f,.13f,.05f,paint);
                    Plate("Door observation slit",leaf,new Vector3(0,.3f,side*.16f),.25f,1.9f,.1f,.025f,glass);
                    IndustrialArt.Box("Door lower impact rail",leaf,new Vector3(0,-1.23f,side*.165f),new Vector3(1.4f,.13f,.025f),metal);
                    IndustrialArt.Box("Sliding leaf identity stripe",leaf,new Vector3(.58f,.1f,side*.166f),new Vector3(.035f,2.7f,.015f),IndustrialArt.Mat(0));
                }
            }
            // Angular sheltered portal: a real roof plane, a front fascia and swept support arms.
            var roof=Plate("Clipped canopy roof",root,new Vector3(0,5.96f,-11.72f),7.2f,2.55f,.48f,.16f,paint);roof.transform.localRotation=Quaternion.Euler(90,0,0);
            Plate("Canopy fascia",root,new Vector3(0,5.75f,-10.54f),6.65f,.78f,.25f,.18f,dark);
            Wordmark(root);
            foreach(float sign in new[]{-1f,1f}){
                IndustrialArt.Tube("Canopy diagonal brace",root,new[]{new Vector3(sign*2.48f,4.12f,-12.62f),new Vector3(sign*2.48f,5.7f,-10.95f),new Vector3(sign*2.48f,5.88f,-12.7f)},.075f,metal);
                IndustrialArt.Box("Door pocket seal",root,new Vector3(sign*1.99f,2.15f,-13),new Vector3(.18f,3.6f,.24f),rubber);
                IndustrialArt.Box("Portal insulated jamb",root,new Vector3(sign*2.28f,2.3f,-12.6f),new Vector3(.42f,3.9f,.46f),dark);
                IndustrialArt.Box("Portal metal reveal",root,new Vector3(sign*2.06f,2.28f,-12.33f),new Vector3(.09f,3.75f,.07f),metal);
                var shoulder=Plate("Chamfered portal shoulder",root,new Vector3(sign*2.05f,4.35f,-12.38f),1.12f,.65f,.22f,.12f,paint);shoulder.transform.localRotation=Quaternion.Euler(0,0,sign*-22);
                foreach(float y in new[]{1.0f,1.2f,1.4f})IndustrialArt.Box("Portal safety inset",root,new Vector3(sign*2.28f,y,-12.35f),new Vector3(.27f,.07f,.015f),IndustrialArt.Mat(0));
            }
            foreach(float x in new[]{-8f,8f}){
                // Clipped window bays on both sides of the same wall, without changing its collider.
                foreach(float front in new[]{-12.57f,-13.41f}){
                    Plate("Window bay structural rim",root,new Vector3(x,3.25f,front),8.0f,1.85f,.36f,.13f,metal);
                    float outward=front>-13?1:-1;
                    Plate("Recessed octagonal glazing",root,new Vector3(x,3.25f,front+outward*.075f),7.7f,1.55f,.29f,.035f,glass);
                    foreach(float dx in new[]{-1.3f,1.3f})IndustrialArt.Box("Bay glazing division",root,new Vector3(x+dx,3.25f,front+outward*.105f),new Vector3(.055f,1.48f,.045f),dark);
                    Plate("Technical wall equipment recess",root,new Vector3(x,1.55f,front),5.3f,1.0f,.18f,.1f,dark);
                    for(int i=0;i<9;i++)IndustrialArt.Box("Wall ventilation fin",root,new Vector3(x-2.05f+i*.51f,1.55f,front+outward*.07f),new Vector3(.055f,.58f,.045f),metal);
                }
                for(int i=-2;i<=2;i++){
                    float px=x+i*2.15f;
                    Plate("Exterior insulated panel with joints",root,new Vector3(px,4.7f,-12.72f),2.05f,.72f,.13f,.08f,paint);
                    Plate("Interior insulated service panel",root,new Vector3(px,4.75f,-13.34f),2.05f,.72f,.13f,.07f,paint);
                    Plate("Interior kick protection",root,new Vector3(px,.77f,-13.34f),2.05f,.6f,.12f,.07f,metal);
                }
                Label(root,x<0?"01 / ESTAÇÃO CENTRAL":"EXPEDIÇÃO ANTÁRTICA",new Vector3(x,5.27f,-12.60f),2.2f,9);
            }
            var inside=new GameObject("Inside entry identity").transform;inside.SetParent(root,false);inside.localPosition=new Vector3(0,4.96f,-13.4f);inside.localRotation=Quaternion.Euler(0,180,0);
            Plate("Inner access lintel",inside,Vector3.zero,4.0f,.64f,.15f,.06f,dark);Label(inside,"ACESSO / MÓDULO 01",new Vector3(0,0,.05f),1.5f,3.8f);
        }
    }
}
