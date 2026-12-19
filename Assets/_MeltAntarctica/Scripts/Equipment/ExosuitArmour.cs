using TMPro;
using UnityEngine;
namespace MeltAntarctica
{
    public static partial class ExosuitModels
    {
        static void Fastener(Transform parent,Vector3 at,float radius,Material metal){
            var bolt=AutomationModels.Lathe("Captive hex fastener",parent,at,new[]{new Vector2(0,0),new Vector2(radius,0),new Vector2(radius,.012f),new Vector2(0,.012f)},metal,6);bolt.transform.localRotation=Quaternion.Euler(90,0,0);
        }
        static void BuildArmouredBody(Transform t,bool advanced,Material paint,Material steel,Material dark,Material rubber,Material accent){
            float width=advanced?1.04f:.91f;
            Casing("Forged central load frame",t,new Vector3(0,.06f,0),new Vector3(width,.8f,.54f),dark);
            Casing("Waist suspension belt",t,new Vector3(0,-.23f,.02f),new Vector3(width*.9f,.21f,.57f),rubber);
            for(int i=-1;i<=1;i++)Casing("Overlapping abdominal lamella",t,new Vector3(i*.24f,-.12f,.32f),new Vector3(.23f,.26f,.1f),steel);
            foreach(float side in new[]{-1f,1f}){
                var plate=Casing("Independent angled chest plate",t,new Vector3(side*.245f,.26f,.29f),new Vector3(advanced?.5f:.43f,.5f,.22f),paint);plate.transform.localRotation=Quaternion.Euler(0,-side*9,side*8);
                Casing("Chest impact ridge",t,new Vector3(side*.23f,.4f,.39f),new Vector3(.4f,.09f,.1f),accent);
                foreach(float y in new[]{.12f,.39f})Fastener(t,new Vector3(side*.4f,y,.39f),.024f,steel);
                Casing("Floating hip protection",t,new Vector3(side*.36f,-.29f,.22f),new Vector3(.29f,.27f,.2f),paint).transform.localRotation=Quaternion.Euler(0,side*12,side*10);
                Link("Shoulder bearing shaft",t,new Vector3(side*.3f,.31f,.01f),new Vector3(side*(advanced?.72f:.65f),.26f,.07f),.11f,steel);
                Casing("Shoulder articulated underframe",t,new Vector3(side*.57f,.38f,0),new Vector3(.38f,.27f,.5f),dark);
                Casing("Sloping shoulder pauldron",t,new Vector3(side*(advanced?.61f:.55f),.51f,.015f),new Vector3(advanced?.48f:.4f,.31f,advanced?.68f:.58f),paint).transform.localRotation=Quaternion.Euler(0,0,-side*14);
                Casing("Shoulder sacrificial edge",t,new Vector3(side*(advanced?.77f:.69f),.45f,.07f),new Vector3(.09f,.25f,.52f),steel);
                for(int i=0;i<3;i++)Plate("Inlaid shoulder hazard band",t,new Vector3(side*(.48f+i*.065f),.675f,.12f),new Vector3(.032f,.013f,.2f),i%2==0?accent:dark);
                IndustrialArt.Tube("Braided shoulder hydraulic supply",t,new[]{new Vector3(side*.25f,.32f,-.3f),new Vector3(side*.53f,.4f,-.29f),new Vector3(side*.68f,.28f,-.12f)},.027f,rubber);
                var leg=Pivot(side<0?"Valve Left leg":"Valve Right leg",t,new Vector3(side*.27f,-.12f,0));
                Link("Upper leg load spine",leg,Vector3.zero,new Vector3(0,-.35f,.01f),.1f,dark);
                foreach(float rod in new[]{-1f,1f})Link("Paired leg hydraulic piston",leg,new Vector3(rod*.11f,-.04f,-.02f),new Vector3(rod*.11f,-.36f,.02f),.032f,steel);
                Casing("Faceted thigh armour",leg,new Vector3(0,-.19f,.1f),new Vector3(advanced?.37f:.32f,.34f,.31f),paint);
                Ring("Sealed knee bearing",leg,new Vector3(0,-.38f,.03f),advanced?.17f:.145f,.13f,dark);
                Casing("Knee impact cap",leg,new Vector3(0,-.37f,.19f),new Vector3(.29f,.2f,.13f),steel);
                Casing("Shin composite backing",leg,new Vector3(0,-.53f,0),new Vector3(.26f,.27f,.23f),rubber);
                Casing("Shin armour shield",leg,new Vector3(0,-.52f,.12f),new Vector3(.29f,.28f,.14f),paint);
                for(int i=0;i<3;i++)Plate("Shin cooling slot",leg,new Vector3(0,-.45f-i*.06f,.2f),new Vector3(.19f,.018f,.014f),dark);
                Casing("Armoured traction boot",leg,new Vector3(0,-.67f,.12f),new Vector3(advanced?.41f:.36f,.19f,.55f),rubber);
                Casing("Steel toe cap",leg,new Vector3(0,-.64f,.29f),new Vector3(.34f,.14f,.21f),steel);
                for(int i=0;i<4;i++)Plate("Replaceable polar cleat",leg,new Vector3(0,-.77f,-.05f+i*.13f),new Vector3(.38f,.035f,.04f),steel);
                IndustrialArt.Batch(leg);
            }
            // A layered collar and protected visor replace the original rounded toy-like helmet.
            AutomationModels.Lathe("Raised armoured neck seal",t,new Vector3(0,.48f,0),new[]{new Vector2(.2f,0),new Vector2(.31f,.025f),new Vector2(.29f,.1f),new Vector2(.21f,.12f)},rubber,24);
            Casing("Angular helmet inner shell",t,new Vector3(0,.72f,.015f),new Vector3(.49f,.38f,.48f),dark);
            Casing("Helmet crown armour",t,new Vector3(0,.86f,-.025f),new Vector3(.51f,.14f,.45f),paint);
            Casing("Recessed panoramic visor",t,new Vector3(0,.75f,.256f),new Vector3(.38f,.135f,.038f),AutomationModels.Finish("Glass"));
            Casing("Visor armoured brow",t,new Vector3(0,.84f,.27f),new Vector3(.46f,.065f,.11f),steel);
            Casing("Respirator face guard",t,new Vector3(0,.62f,.25f),new Vector3(.35f,.13f,.1f),paint);
            for(int i=-2;i<=2;i++)Plate("Respirator grille",t,new Vector3(i*.045f,.62f,.31f),new Vector3(.02f,.06f,.02f),dark);
            foreach(float side in new[]{-1f,1f}){Casing("Helmet side cheek",t,new Vector3(side*.22f,.72f,.13f),new Vector3(.095f,.25f,.28f),paint);Fastener(t,new Vector3(side*.23f,.82f,.24f),.018f,steel);}
            Casing("Protected spinal power pack",t,new Vector3(0,.19f,-.42f),new Vector3(advanced?.94f:.74f,.86f,.43f),dark);
            foreach(float side in new[]{-1f,1f})Casing("Removable reactor service cover",t,new Vector3(side*.22f,.25f,-.66f),new Vector3(.38f,.63f,.1f),accent);
            for(int i=0;i<7;i++)Plate("Exposed rear heat exchanger",t,new Vector3(0,-.02f+i*.075f,-.74f),new Vector3(.52f,.025f,.14f),steel);
            Link("Backpack crash hoop",t,new Vector3(-.43f,-.15f,-.64f),new Vector3(-.43f,.58f,-.64f),.035f,steel);Link("Backpack crash hoop",t,new Vector3(.43f,-.15f,-.64f),new Vector3(.43f,.58f,-.64f),.035f,steel);
            foreach(float side in new[]{-1f,1f}){
                var thruster=Pivot("Thruster",t,new Vector3(side*(advanced?.55f:.43f),-.01f,-.48f));
                AutomationModels.Lathe("Armoured vector thrust pod",thruster,Vector3.zero,new[]{new Vector2(.13f,-.24f),new Vector2(.22f,-.14f),new Vector2(.22f,.33f),new Vector2(.16f,.43f),new Vector2(.06f,.46f),new Vector2(0,.46f)},paint,24);
                for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;Link("Thruster crash cage",thruster,new Vector3(Mathf.Cos(a)*.24f,-.16f,Mathf.Sin(a)*.24f),new Vector3(Mathf.Cos(a)*.24f,.35f,Mathf.Sin(a)*.24f),.022f,steel);}
                Ring("Gimballed exhaust bell",thruster,new Vector3(0,-.24f,0),.15f,.11f,dark).transform.localRotation=Quaternion.Euler(180,0,0);
                if(advanced){var extra=Pivot("Thruster",t,new Vector3(side*.36f,-.4f,-.37f));AutomationModels.Lathe("Auxiliary hip thruster",extra,Vector3.zero,new[]{new Vector2(.11f,-.2f),new Vector2(.15f,-.15f),new Vector2(.15f,.08f),new Vector2(.08f,.15f)},steel,20);Ring("Auxiliary exhaust",extra,new Vector3(0,-.2f,0),.1f,.07f,dark).transform.localRotation=Quaternion.Euler(180,0,0);}
            }
        }
        static void AddSerialPlates(Transform t,bool advanced,bool first){
            var font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");if(font==null)return;
            void Text(Transform parent,Vector3 at,string value,float size,Vector2 bounds){var go=new GameObject("Laser-etched equipment identification");go.transform.SetParent(parent,false);go.transform.localPosition=at;if(parent==t)go.transform.localRotation=Quaternion.Euler(0,180,0);var label=go.AddComponent<TextMeshPro>();label.font=font;label.text=value;label.fontSize=size;label.color=new Color(.83f,.89f,.86f);label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=bounds;label.textWrappingMode=TextWrappingModes.NoWrap;}
            if(!first)Text(t,new Vector3(0,.29f,.465f),advanced?"EX-02":"EX-01",.55f,new Vector2(.29f,.1f));
        }
    }
}
