using UnityEngine;
namespace MeltAntarctica
{
    // Original articulated models: slim fitted armour (ExosuitArmour) over an athletic body form (ExosuitForm).
    public static partial class ExosuitModels
    {
        static Transform Pivot(string name,Transform parent,Vector3 p){var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        static GameObject Plate(string name,Transform p,Vector3 at,Vector3 size,Material mat)=>IndustrialArt.Box(name,p,at,size,mat);
        static void Link(string name,Transform parent,Vector3 a,Vector3 b,float radius,Material mat)=>IndustrialArt.Tube(name,parent,new[]{a,b},radius,mat);
        static GameObject Ring(string name,Transform parent,Vector3 at,float radius,float length,Material mat){var g=AutomationModels.Lathe(name,parent,at,new[]{new Vector2(radius*.8f,0),new Vector2(radius,0),new Vector2(radius,length),new Vector2(radius*.8f,length)},mat,20);g.transform.localRotation=Quaternion.Euler(90,0,0);return g;}
        static GameObject Casing(string name,Transform parent,Vector3 at,Vector3 size,Material mat){return AutomationModels.Hull(name,parent,at,new[]{new Vector4(-size.z*.5f,size.x*.7f,size.y*.8f,0),new Vector4(-size.z*.35f,size.x,size.y,0),new Vector4(size.z*.3f,size.x,size.y,0),new Vector4(size.z*.5f,size.x*.7f,size.y*.7f,0)},mat);}
        // relaxed: arms hanging at the sides, for the suit standing on display.
        public static GameObject Build(int suit,bool firstPerson,bool relaxed=false){
            bool advanced=suit==2;var root=new GameObject(advanced?"EX-2 Colosso":"EX-1 Demolidor");var t=root.transform;var palette=new Palette(advanced);
            if(!firstPerson)BuildArmouredBody(t,advanced,relaxed,palette);
            foreach(float side in ExosuitRules.HandSides)BuildRoboticHand(t,side,advanced,firstPerson,relaxed,palette);
            IndustrialArt.Batch(t);
            if(!firstPerson)AddSerialPlate(t,advanced);
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=firstPerson?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;
            return root;
        }
    }
}
