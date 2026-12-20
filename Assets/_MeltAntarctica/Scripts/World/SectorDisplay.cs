using TMPro;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class SectorDisplay:MonoBehaviour
    {
        public CentralStation station;public bool identification;
        TextMeshPro title,details,caption;Transform fill;float nextRefresh;ExpeditionState state;int localId;
        static Material background,accent;
        static readonly ToolSpec[] displayTools=EquipmentCatalog.Defaults();
        public string Content=>details==null?"":details.text;
        public static string Name(CentralStation s)=>s==CentralStation.Shop?"EQUIPAMENTOS":s==CentralStation.Upgrades?"OFICINA":s==CentralStation.Sales?"RECUPERAÇÃO":s==CentralStation.Reports?"RELATÓRIOS":s==CentralStation.Collection?"ARQUIVO":s==CentralStation.Progress?"EXPEDIÇÃO":"ENERGIA";
        public static string Subtitle(CentralStation s)=>s==CentralStation.Shop?"01 / SUPRIMENTOS":s==CentralStation.Upgrades?"02 / MANUTENÇÃO":s==CentralStation.Sales?"03 / DESPACHO DE CARGA":s==CentralStation.Reports?"04 / COMANDO DA OPERAÇÃO":s==CentralStation.Collection?"05 / ACERVO CIENTÍFICO":s==CentralStation.Progress?"06 / REGIÕES DA MISSÃO":"07 / REABASTECIMENTO";
        static Material Flat(string name,Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};m.SetColor("_BaseColor",c);return m;}
        TextMeshPro Text(string name,Vector3 pos,Vector2 size,float fontSize,TextAlignmentOptions align)
        {
            var g=new GameObject(name);g.transform.SetParent(transform,false);g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(0,180,0);var t=g.AddComponent<TextMeshPro>();t.font=Resources.Load<TMP_FontAsset>("CommandArt/StationSans SDF");t.rectTransform.sizeDelta=size;t.fontSize=fontSize;t.alignment=align;t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Truncate;t.color=new Color(.78f,.86f,.87f);t.margin=Vector4.zero;return t;
        }
        public void Configure(CentralStation sector,bool wall)
        {
            station=sector;identification=wall;
            if(background==null)background=Flat("Station digital glass",new Color(.025f,.052f,.065f));
            if(accent==null)accent=Flat("Station low luminance accent",new Color(.17f,.41f,.43f));
            var size=wall?new Vector2(3.6f,1.18f):new Vector2(1.33f,.665f);
            IndustrialArt.Box("Digital backing",transform,Vector3.zero,new Vector3(size.x,size.y,.008f),background);
            if(wall){
                title=Text("Sector name",new Vector3(0,.12f,.006f),new Vector2(3.3f,.5f),3.8f,TextAlignmentOptions.Center);title.fontStyle=FontStyles.Bold;title.enableAutoSizing=true;title.fontSizeMin=2.8f;title.fontSizeMax=3.8f;title.text=Name(sector);
                details=Text("Sector secondary identification",new Vector3(0,-.31f,.006f),new Vector2(3.3f,.22f),1.1f,TextAlignmentOptions.Center);details.text=Subtitle(sector);
                IndustrialArt.Box("Sector accent underline",transform,new Vector3(0,-.12f,.005f),new Vector3(3.1f,.015f,.004f),accent);return;
            }
            title=Text("Function heading",new Vector3(0,.25f,.009f),new Vector2(1.2f,.12f),.65f,TextAlignmentOptions.Left);title.text=Name(sector);
            details=Text("Live station data",new Vector3(.2f,-.02f,.009f),new Vector2(.8f,.39f),.40f,TextAlignmentOptions.TopLeft);
            caption=Text("Live chart caption",new Vector3(-.41f,-.24f,.009f),new Vector2(.34f,.08f),.30f,TextAlignmentOptions.Center);
            IndustrialArt.Box("Metric well",transform,new Vector3(-.42f,.02f,.004f),new Vector3(.28f,.33f,.002f),IndustrialArt.Mat(5));
            fill=IndustrialArt.Box("Metric fill",transform,new Vector3(-.42f,-.12f,.007f),new Vector3(.22f,.001f,.002f),accent).transform;
            // Sector-specific pictograms distinguish the seven real functions at a glance.
            float gx=-.42f,gy=.04f;
            System.Action<string,Vector3,Vector3> mark=(name,pos,scale)=>IndustrialArt.Box(name,transform,pos,scale,accent);
            if(sector==CentralStation.Reports||sector==CentralStation.Collection){
                mark("Document top",new Vector3(gx,gy+.12f,.01f),new Vector3(.17f,.009f,.002f));
                foreach(float x in new[]{-.085f,.085f})mark("Document edge",new Vector3(gx+x,gy+.025f,.01f),new Vector3(.008f,.2f,.002f));
                for(int i=0;i<3;i++)mark("Document lines",new Vector3(gx,gy+.07f-i*.055f,.01f),new Vector3(i==2?.07f:.13f,.008f,.002f));
            }else if(sector==CentralStation.Energy){
                mark("Battery positive terminal",new Vector3(gx,gy+.165f,.012f),new Vector3(.1f,.023f,.003f));
            }else if(sector==CentralStation.Progress){
                for(int i=-1;i<=1;i++){mark("Map latitude",new Vector3(gx,gy+i*.08f,.01f),new Vector3(.23f,.005f,.002f));mark("Map longitude",new Vector3(gx+i*.08f,gy,.01f),new Vector3(.005f,.23f,.002f));}
            }else if(sector==CentralStation.Sales){
                mark("Cargo case",new Vector3(gx,gy,.01f),new Vector3(.2f,.13f,.003f));mark("Cargo strap",new Vector3(gx,gy,.014f),new Vector3(.027f,.16f,.002f));
            }else{
                var handle=IndustrialArt.Box("Tool icon shaft",transform,new Vector3(gx,gy,.01f),new Vector3(.035f,.19f,.003f),accent);handle.transform.localRotation=Quaternion.Euler(0,0,-35);
                mark("Tool icon jaws",new Vector3(gx+.055f,gy+.08f,.01f),new Vector3(.13f,.035f,.003f));
            }
            details.text="AGUARDANDO\nDADOS DA EXPEDIÇÃO";
        }
        public void Bind(ExpeditionState snapshot,int worker){state=snapshot;localId=worker;if(Time.unscaledTime>=nextRefresh){nextRefresh=Time.unscaledTime+.2f;Refresh();}}
        static int Bits(int n){int result=0;while(n>0){result+=n&1;n>>=1;}return result;}
        float Progress(int region){if(state.volume!=null)return state.volume.Progress(region);float total=0,left=0;foreach(var c in state.ice)if(c.region==region){float v=IceLandscape.Volume(c);total+=v;left+=v*c.remaining;}return total>0?1-left/total:0;}
        void Refresh()
        {
            if(identification||state==null)return;var w=System.Array.Find(state.players,p=>p.id==localId);if(w==null)return;
            string tool=displayTools[w.tool].pt;float value=0;string graph="";int availableTypes=w.discoveries;
            if(station==CentralStation.Sales||station==CentralStation.Collection)foreach(var cell in state.ice)if(cell.loot>0)availableTypes|=1<<cell.loot;
            int totalTypes=Mathf.Max(1,Bits(availableTypes));
            switch(station){
                case CentralStation.Shop:value=Bits(w.owned)/5f;graph="ADQUIRIDOS";details.text="EM USO\n"+tool+"\nFERRAMENTAS  "+Bits(w.owned)+" / 5\nSALDO  $ "+w.money+"\n[E] ABRIR LOJA";break;
                case CentralStation.Upgrades:value=w.Level(0)/5f;graph="POTÊNCIA";details.text=tool+"\nPOTÊNCIA    "+w.Level(0)+" / 5\nALCANCE     "+w.Level(1)+" / 5\nEFICIÊNCIA  "+w.Level(3)+" / 5\n[E] MELHORIAS";break;
                case CentralStation.Sales:value=Bits(w.discoveries)/(float)totalTypes;graph="ACHADOS";details.text="CARGA RECUPERADA\n$ "+w.cargo+"\nTIPOS ENCONTRADOS  "+Bits(w.discoveries)+"\n[E] DESPACHAR CARGA";break;
                case CentralStation.Reports:value=Progress(0);graph="COSTA";details.text="LIMPOS  "+w.meltedVolume.ToString("F2")+" m³\nPENDENTES  "+(w.meltedVolume-w.reportedVolume).ToString("F2")+" m³\nA RECEBER  $ "+w.ReportValue+"\nENVIADOS  "+w.reportsSent+"\n[E] ENVIAR RELATÓRIO";break;
                case CentralStation.Collection:value=Bits(w.discoveries)/(float)totalTypes;graph="ACERVO";details.text="ARQUIVO DO OPERADOR\nTIPOS RECUPERADOS  "+Bits(w.discoveries)+"\nREGISTRO DA EXPEDIÇÃO\n[E] CONSULTAR COLEÇÃO";break;
                case CentralStation.Progress:value=Progress(0);graph="COSTA";details.text="COSTA AURORA  "+(value*100).ToString("F1")+"%\nESTAÇÃO 02  "+(Progress(1)*100).ToString("F1")+"%\nOPERADORES  "+state.players.Length+" / 4\nPASSAGEM  "+(state.secondRegion?"ABERTA":"BLOQUEADA");break;
                default:value=w.energy/(100+w.Level(4)*25);graph="CARGA";details.text="ENERGIA DA FERRAMENTA\n"+w.energy.ToString("F0")+" / "+(100+w.Level(4)*25)+"\nRECARGA DISPONÍVEL\n[E] REABASTECER";break;
            }
            value=Mathf.Clamp01(value);caption.text=graph;fill.localScale=new Vector3(1,Mathf.Max(.005f,value*.29f/.001f),1);fill.localPosition=new Vector3(-.42f,-.125f+value*.145f,.007f);
        }
    }
}
