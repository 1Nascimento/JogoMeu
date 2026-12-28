using UnityEngine;
namespace MeltAntarctica
{
    // Equipment on show inside the base: both exosuits on plinths and the five hand tools on a workbench.
    public static class CentralExhibit
    {
        public const float SuitX=-10.8f,BenchX=12.6f;
        public static readonly float[] SuitZ={-19.5f,-25.5f};
        const float Floor=.35f,SuitScale=1.15f;
        static GameObject Solid(string name,Transform root,Vector3 at,Vector3 size,Material mat)
        {
            var g=IndustrialArt.Box(name,root,at,size,mat);g.AddComponent<BoxCollider>().size=size;return g;
        }
        public static void Build(BetaWorld w,Transform root)
        {
            var orange=IndustrialArt.Mat(0);var frame=IndustrialArt.Mat(1);var metal=IndustrialArt.Mat(2);var paint=IndustrialArt.Mat(4);var blue=IndustrialArt.Mat(5);
            for(int i=0;i<2;i++){
                float z=SuitZ[i];
                Solid("Exosuit plinth",root,new Vector3(SuitX,Floor+.1f,z),new Vector3(2.6f,.2f,2.6f),frame);
                IndustrialArt.Box("Exosuit plinth edge",root,new Vector3(SuitX+1.31f,Floor+.13f,z),new Vector3(.02f,.05f,2.4f),orange);
                IndustrialArt.Box("Exosuit back panel",root,new Vector3(-13.27f,2.1f,z),new Vector3(.12f,3.1f,2.8f),blue);
                // The model's origin is at chest height; its boots end .91 m below it.
                var suit=ExosuitModels.Build(i+1,false).transform;suit.name="Exosuit exhibit "+(i+1);suit.SetParent(root,false);
                suit.localScale=Vector3.one*SuitScale;suit.localPosition=new Vector3(SuitX,Floor+.2f+.91f*SuitScale,z);suit.localRotation=Quaternion.Euler(0,90,0);
                var body=suit.gameObject.AddComponent<BoxCollider>();body.center=new Vector3(0,.05f,-.1f);body.size=new Vector3(1.6f,1.9f,1.2f);
            }
            const float benchZ=-26,length=5.4f;
            Solid("Tool exhibit bench",root,new Vector3(BenchX,Floor+.45f,benchZ),new Vector3(.95f,.9f,length),blue);
            IndustrialArt.Box("Tool exhibit top",root,new Vector3(BenchX,Floor+.93f,benchZ),new Vector3(1.05f,.06f,length+.1f),paint);
            IndustrialArt.Box("Tool exhibit edge",root,new Vector3(BenchX-.535f,Floor+.93f,benchZ),new Vector3(.02f,.03f,length),orange);
            // Where each post meets the underside of its tool, ahead of the grip: offset along the barrel and height.
            float[] restZ={.06f,.08f,.06f,.07f,.17f},restY={1.703f,1.684f,1.722f,1.724f,1.695f};const float top=Floor+.96f;
            for(int i=0;i<5;i++){
                float z=benchZ+2.1f-i*1.05f,post=restY[i]-.02f-top;
                IndustrialArt.Box("Tool exhibit foot",root,new Vector3(BenchX,top+.01f,z+restZ[i]),new Vector3(.2f,.02f,.14f),frame);
                IndustrialArt.Box("Tool exhibit stand",root,new Vector3(BenchX,top+post*.5f,z+restZ[i]),new Vector3(.04f,post,.04f),metal);
                IndustrialArt.Box("Tool exhibit pad",root,new Vector3(BenchX,restY[i]-.01f,z+restZ[i]),new Vector3(.09f,.024f,.06f),IndustrialArt.Mat(3));
                // BuildModel sets its own scale on the transform it receives, so the display scale sits on a holder.
                var holder=new GameObject("Tool exhibit "+i).transform;holder.SetParent(root,false);holder.localPosition=new Vector3(BenchX,Floor+1.42f,z);holder.localScale=Vector3.one*1.3f;
                var model=new GameObject("Tool exhibit model").transform;model.SetParent(holder,false);EquipmentRig.BuildModel(w,model,i,false);
            }
        }
    }
}
