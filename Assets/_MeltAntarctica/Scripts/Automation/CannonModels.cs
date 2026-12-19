using UnityEngine;

namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        // Pedestal + rotating turret ("Valve cannon turret") + elevating barrel ("Valve cannon barrel").
        // The barrel pivot height and length match AutomationEngine.Pivot/Muzzle.
        static void Cannon(Transform root,bool advanced)
        {
            float pivot=advanced?1.75f:1.45f,length=advanced?2.3f:1.8f,bore=advanced?.3f:.22f;var paint=Finish(advanced?"White":"Yellow");
            Lathe("Anchored cannon pedestal",root,Vector3.zero,new[]{new Vector2(advanced?1.25f:1f,0),new Vector2(advanced?1.25f:1f,.12f),new Vector2(advanced?.85f:.7f,.22f),new Vector2(advanced?.6f:.5f,pivot-.55f),new Vector2(advanced?.75f:.62f,pivot-.45f),new Vector2(0,pivot-.45f)},Finish("Dark"),28);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Panel("Pedestal anchor bolt",root,new Vector3(Mathf.Cos(a)*(advanced?1.05f:.85f),.15f,Mathf.Sin(a)*(advanced?1.05f:.85f)),new Vector3(.1f,.08f,.1f),Finish("Steel"));}
            var turret=new GameObject("Valve cannon turret").transform;turret.SetParent(root,false);turret.localPosition=new Vector3(0,pivot,0);
            Lathe("Slewing ring",turret,new Vector3(0,-.45f,0),new[]{new Vector2(0,0),new Vector2(advanced?.8f:.66f,0),new Vector2(advanced?.8f:.66f,.1f),new Vector2(0,.1f)},Finish("Steel"),28);
            Body("Turret housing",turret,new Vector3(0,-.12f,-.25f),advanced?1.3f:1f,advanced?.62f:.5f,advanced?1.5f:1.15f,paint);
            foreach(float x in new[]{-1f,1f})Panel("Trunnion cheek",turret,new Vector3(x*(advanced?.55f:.43f),.05f,0),new Vector3(.12f,advanced?.62f:.5f,advanced?.7f:.55f),paint);
            Body("Coolant reservoir",turret,new Vector3(0,.12f,-.75f),advanced?.8f:.6f,.35f,.5f,Finish("Teal"));
            for(int i=0;i<(advanced?7:5);i++)Panel("Radiator fin",turret,new Vector3(0,.33f,-.95f+i*.09f),new Vector3(advanced?.9f:.7f,.12f,.025f),Finish("Steel"));
            var barrel=new GameObject("Valve cannon barrel").transform;barrel.SetParent(turret,false);
            var tube=Lathe("Focused thermal barrel",barrel,Vector3.zero,new[]{new Vector2(bore*1.5f,-.35f),new Vector2(bore*1.5f,.1f),new Vector2(bore,.2f),new Vector2(bore,length-.3f),new Vector2(bore*1.35f,length-.2f),new Vector2(bore*1.35f,length),new Vector2(bore*.8f,length),new Vector2(bore*.8f,length-.1f)},Finish("Steel"),24);tube.transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<(advanced?5:3);i++){var coil=Lathe("Magnetic focusing coil",barrel,new Vector3(0,0,.45f+i*.32f),new[]{new Vector2(bore*1.05f,0),new Vector2(bore*1.3f,0),new Vector2(bore*1.3f,.12f),new Vector2(bore*1.05f,.12f)},Finish(advanced?"Teal":"Dark"),20);coil.transform.localRotation=Quaternion.Euler(90,0,0);}
            var emitter=Lathe("Thermal emitter element",barrel,new Vector3(0,0,length-.08f),new[]{new Vector2(0,0),new Vector2(bore*.78f,0),new Vector2(bore*.78f,.03f),new Vector2(0,.03f)},Finish("Hot"),20);emitter.transform.localRotation=Quaternion.Euler(90,0,0);
            Tube("Barrel power loom",turret,new[]{new Vector3(advanced?.4f:.3f,.25f,-.5f),new Vector3(advanced?.45f:.35f,.3f,0),new Vector3(.2f,.2f,.35f)},.04f,Finish("Rubber"));
            if(advanced){Body("Targeting sensor",turret,new Vector3(.5f,.42f,.15f),.22f,.18f,.35f,Finish("Glass"));Panel("Auto mode beacon",turret,new Vector3(-.45f,.42f,-.3f),new Vector3(.1f,.08f,.1f),Finish("Signal"));}
            Panel("Operator console",root,new Vector3(0,.95f,advanced?-1.15f:-.95f),new Vector3(.6f,.5f,.12f),Finish("Dark"));Panel("Console screen",root,new Vector3(0,1.02f,advanced?-1.22f:-1.02f),new Vector3(.5f,.32f,.02f),Finish("Glass"));
        }
    }
}
