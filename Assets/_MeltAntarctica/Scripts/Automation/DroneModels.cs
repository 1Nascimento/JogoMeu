using UnityEngine;

namespace MeltAntarctica
{
    public static partial class AutomationModels
    {
        // Quad-rotor thermal drone. Origin is at the bottom of the landing skids.
        static void Drone(Transform root,bool advanced)
        {
            float span=advanced?.95f:.66f,body=advanced?1.25f:.9f,blade=advanced?1.05f:.74f;var paint=Finish(advanced?"White":"Teal");
            Body("Drone pressure fuselage",root,new Vector3(0,.48f,0),body*.78f,.34f,body,paint);
            Body("Drone battery canopy",root,new Vector3(0,.68f,-.05f),body*.5f,.16f,body*.6f,Finish(advanced?"Teal":"White"));
            for(int i=0;i<4;i++){
                float sx=i%2==0?-1:1,sz=i<2?-1:1;Vector3 tip=new Vector3(sx*span,.56f,sz*span);
                Beam("Carbon rotor arm",root,new[]{new Vector3(sx*.16f,.5f,sz*.16f),new Vector3(sx*span*.6f,.55f,sz*span*.6f),tip},advanced?.05f:.04f,Finish("Dark"));
                Lathe("Brushless motor pod",root,tip-Vector3.up*.09f,new[]{new Vector2(0,0),new Vector2(.09f,0),new Vector2(.1f,.05f),new Vector2(.1f,.13f),new Vector2(.06f,.16f),new Vector2(0,.16f)},Finish("Steel"),8,true);
                var guard=new Vector3[17];for(int k=0;k<=16;k++){float a=k*Mathf.PI/8;guard[k]=tip+new Vector3(Mathf.Cos(a)*blade*.55f,.04f,Mathf.Sin(a)*blade*.55f);}Beam("Rotor guard ring",root,guard,.018f,paint);
                var rotor=new GameObject("Fan drone rotor "+i).transform;rotor.SetParent(root,false);rotor.localPosition=tip+Vector3.up*.08f;
                for(int k=0;k<2;k++){var b=Panel("Composite rotor blade",rotor,Vector3.zero,new Vector3(blade,.012f,.075f),Finish("Dark"));b.transform.localRotation=Quaternion.Euler(k==0?4:-4,k*90,0);}
            }
            foreach(float x in new[]{-.3f,.3f}){
                Beam("Landing skid",root,new[]{new Vector3(x*1.15f,.03f,-body*.45f),new Vector3(x*1.15f,.03f,body*.45f)},.025f,Finish("Steel"));
                foreach(float z in new[]{-.25f,.25f})Beam("Skid strut",root,new[]{new Vector3(x*1.15f,.03f,z),new Vector3(x*.6f,.36f,z*.7f)},.02f,Finish("Steel"));
            }
            var nozzle=Lathe("Downward thermal emitter",root,new Vector3(0,.3f,0),new[]{new Vector2(.08f,0),new Vector2(advanced?.2f:.15f,-.02f),new Vector2(advanced?.22f:.17f,-.1f),new Vector2(advanced?.18f:.13f,-.12f),new Vector2(0,-.12f)},Finish("Steel"),8,true);
            Lathe("Thermal emitter element",root,new Vector3(0,.18f,0),new[]{new Vector2(0,0),new Vector2(advanced?.16f:.11f,0),new Vector2(advanced?.16f:.11f,.02f),new Vector2(0,.02f)},Finish("Hot"),8,true);
            for(int i=0;i<3;i++)Panel("Status light cell",root,new Vector3(-.12f+i*.12f,.62f,body*.46f),new Vector3(.06f,.02f,.04f),Finish("Signal"));
            if(advanced)foreach(float x in new[]{-.42f,.42f})Body("Sensor pod",root,new Vector3(x,.42f,body*.35f),.16f,.12f,.24f,Finish("Glass"));
        }
        // Landing platform with four charging pads (see AutomationEngine.StationPad).
        static void DroneStation(Transform root)
        {
            Body("Station deck",root,new Vector3(0,.16f,0),3.6f,.32f,3.6f,Finish("Dark"));
            Body("Station deck edge",root,new Vector3(0,.05f,0),3.9f,.1f,3.9f,Finish("Steel"));
            for(int i=0;i<4;i++){
                var pad=AutomationEngine.StationPad(new MachineState{position=Vector3.zero,yaw=0},i);
                Panel("Charging pad marking",root,new Vector3(pad.x,.325f,pad.z),new Vector3(1.05f,.01f,1.05f),Finish("Yellow"));
                Panel("Charging pad contact",root,new Vector3(pad.x,.333f,pad.z),new Vector3(.75f,.01f,.75f),Finish("Steel"));
            }
            Body("Charging cabinet",root,new Vector3(2.15f,.85f,0),.5f,1.1f,.9f,Finish("Teal"));
            Lathe("Beacon mast",root,new Vector3(2.15f,1.4f,0),new[]{new Vector2(.04f,0),new Vector2(.04f,1.1f),new Vector2(.09f,1.12f),new Vector2(.09f,1.24f),new Vector2(0,1.26f)},Finish("Steel"),6,true);
            Panel("Beacon light",root,new Vector3(2.15f,2.58f,0),new Vector3(.12f,.08f,.12f),Finish("Signal"));
            Tube("Pad power loom",root,new[]{new Vector3(1.9f,.4f,0),new Vector3(1.2f,.34f,0),new Vector3(0,.34f,0)},.04f,Finish("Rubber"));
            for(int i=0;i<5;i++)Panel("Cabinet heat sink",root,new Vector3(2.41f,.7f+i*.1f,0),new Vector3(.03f,.04f,.7f),Finish("Steel"));
        }
    }
}
