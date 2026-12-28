using UnityEngine;
using UnityEngine.InputSystem;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        AutomationMapData survey;readonly AutomationMapView mapView=new AutomationMapView();Texture2D mapCircle,mapBorder;Texture2D[] mapIcons;int mapRobot;bool mapEditing,mapDragging;Vector2 mapDown;Vector3 mapDraft;float mapRadius=6;GUIStyle mapSmall,mapHeading,mapTagStyle;readonly MapMarkerLayout mapMarkerLayout=new MapMarkerLayout();readonly MapLabelLayout mapLabels=new MapLabelLayout();readonly Rect mapViewport=new Rect(20,86,916,584);
        public void OpenAutomationMap(int id,bool edit=true){CancelAutomationPlacement();mapRobot=id;mapEditing=edit;var m=session?.snapshot?.automation?.Find(id);mapDraft=m?.area??Vector3.zero;mapRadius=m?.areaRadius??6;if(m!=null&&!m.hasArea)mapDraft=m.position;panel="automationmap";Lock(false);}
        void CloseAutomationMap(){panel="automation";areaMachineId=0;Lock(false);}
        void ReleaseAutomationMap(){ReleaseMinimap();survey?.Dispose();survey=null;if(mapCircle!=null)Destroy(mapCircle);if(mapBorder!=null)Destroy(mapBorder);if(mapIcons!=null)foreach(var t in mapIcons)if(t!=null)Destroy(t);mapIcons=null;mapCircle=mapBorder=null;}
        void UpdateAutomationMap(){if(session?.snapshot?.volume==null)return;if(survey!=null&&!survey.Uses(session.snapshot.volume)){survey.Dispose();survey=null;}if(survey==null)survey=new AutomationMapData(session.snapshot.volume);bool open=panel=="automationmap";survey.Step(open||survey.Pending>2000?512:96);if(!open)return;mapView.Animate(Time.unscaledDeltaTime);if(Debug.isDebugBuild&&Keyboard.current!=null&&Keyboard.current.f10Key.wasPressedThisFrame){string folder=System.IO.Path.Combine(Application.dataPath,"../../TestResults/ExpeditionSystems/UI");System.IO.Directory.CreateDirectory(folder);ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"map-"+System.DateTime.UtcNow.ToString("HHmmss")+".png"));Debug.Log("MAP_UI_CAPTURE zoom="+mapView.zoom+" centre="+mapView.centre+" editing="+mapEditing);}}
        static Color Category(MachineState m)=>m.IsBreaker?new Color(1,.56f,.16f):m.IsDrone?new Color(1,.23f,.22f):m.IsCannon?new Color(.78f,.42f,1):m.IsPlant?new Color(1,.84f,.35f):new Color(.35f,.86f,.72f);
        void MapArt(){
            if(mapCircle!=null)return;mapCircle=new Texture2D(128,128,TextureFormat.RGBA32,false);mapBorder=new Texture2D(128,128,TextureFormat.RGBA32,false);var fill=new Color[128*128];var border=new Color[fill.Length];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f));fill[y*128+x]=new Color(1,1,1,Mathf.Clamp01(63-d));border[y*128+x]=new Color(1,1,1,Mathf.Clamp01(1.8f-Mathf.Abs(d-61.5f)));}mapCircle.SetPixels(fill);mapCircle.Apply();mapBorder.SetPixels(border);mapBorder.Apply();mapIcons=new Texture2D[AutomationRules.KindCount];
            for(int kind=0;kind<AutomationRules.KindCount;kind++){var t=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Survey icon "+(MachineKind)kind};var data=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float u=(x-15.5f)/14,v=(y-15.5f)/14;bool mark=IconMask(kind,u,v);data[y*32+x]=mark?Color.white:Color.clear;}t.SetPixels(data);t.Apply();mapIcons[kind]=t;}
        }
        static bool IconMask(int kind,float u,float v){
            bool badge=(kind==1||kind==3||kind==7||kind==15||kind==17||kind==20||kind==22)&&Mathf.Abs(u-.7f)<.13f&&Mathf.Abs(v-.7f)<.13f;
            bool body;
            switch(kind){
                case 0:case 1:body=Mathf.Abs(u+v*.35f)<.19f&&Mathf.Abs(v)<.9f||v>-.2f&&v<.1f&&Mathf.Abs(u)<.6f;break;
                case 2:case 3:body=Mathf.Abs(u)<.65f&&Mathf.Abs(v+.15f)<.35f||u>.15f&&u<.8f&&Mathf.Abs(v-.5f)<.15f||Mathf.Abs(Mathf.Abs(u)-.6f)<.15f&&Mathf.Abs(v+.65f)<.18f;break;
                case 5:case 15:body=v>-.75f&&v<.9f&&Mathf.Abs(u)<(.65f-.45f*(v+.75f)/1.65f)&&!(v<0&&Mathf.Abs(u)<.12f);break;
                case 6:case 7:body=u*u+(v-.15f)*(v-.15f)<.45f||Mathf.Abs(Mathf.Abs(u)-.7f)<.14f&&v<.25f&&v>-.8f||Mathf.Abs(u)<.14f&&v<-.3f&&v>-.95f;break;
                case 8:body=v>-.5f&&v<.7f&&Mathf.Abs(u)<.35f+(v+.5f)*.4f||Mathf.Abs(v+.7f)<.12f&&Mathf.Abs(u)<.8f;break;
                case 9:body=u*u+v*v<.8f&&u*u+v*v>.45f||Mathf.Abs(u)<.22f&&v>-.5f&&v<.5f;break;
                case 10:body=u*u+v*v<.8f&&u*u+v*v>.5f||Mathf.Abs(v)<.08f&&Mathf.Abs(u)<.8f||Mathf.Abs(v-.4f)<.07f&&Mathf.Abs(u)<.65f;break;
                case 11:body=(Mathf.Abs(u-.42f)<.2f||Mathf.Abs(u+.42f)<.2f)&&Mathf.Abs(v)<.8f||Mathf.Abs(v)<.08f&&Mathf.Abs(u)<.7f;break;
                case 12:body=u*u+v*v<.65f&&u*u+v*v>.35f||Mathf.Abs(v)<.12f&&Mathf.Abs(u)<.8f||u>.25f&&Mathf.Abs(Mathf.Abs(v)-(u-.25f))<.13f;break;
                case 13:body=v<.05f&&v>-.9f&&Mathf.Abs(u)<.13f||v>0&&v<.9f&&Mathf.Abs(Mathf.Abs(u)-v*.7f)<.13f;break;
                case 16:case 17:body=Mathf.Abs(Mathf.Abs(u)-Mathf.Abs(v))<.13f&&Mathf.Abs(u)<.75f||Mathf.Abs((u-.62f)*(u-.62f)+(v-.62f)*(v-.62f)-.06f)<.04f||Mathf.Abs((u+.62f)*(u+.62f)+(v-.62f)*(v-.62f)-.06f)<.04f||Mathf.Abs((u-.62f)*(u-.62f)+(v+.62f)*(v+.62f)-.06f)<.04f||Mathf.Abs((u+.62f)*(u+.62f)+(v+.62f)*(v+.62f)-.06f)<.04f;break;
                case 18:body=(Mathf.Abs(Mathf.Abs(u)-.82f)<.1f&&Mathf.Abs(v)<.9f)||(Mathf.Abs(Mathf.Abs(v)-.82f)<.1f&&Mathf.Abs(u)<.9f)||(Mathf.Abs(Mathf.Abs(u)-.3f)<.1f&&Mathf.Abs(v)<.5f)||(Mathf.Abs(v)<.09f&&Mathf.Abs(u)<.3f);break;
                case 20:case 22:body=u*u/.85f+(v-.25f)*(v-.25f)/.2f<1||Mathf.Abs(u)<.4f&&v>-.5f&&v<-.28f||u<-.6f&&Mathf.Abs(v)<.4f;break;
                case 21:body=Mathf.Abs(u)<.85f&&Mathf.Abs(v+.5f)<.14f||Mathf.Abs(Mathf.Abs(u)-.65f)<.1f&&v>-.5f&&v<.8f;break;
                case 4:body=Mathf.Abs(u)<.85f&&Mathf.Abs(v)<.25f||Mathf.Abs(v)<.65f&&Mathf.Abs(Mathf.Abs(u)-.7f)<.12f;break;
                default:body=Mathf.Abs(v)<.13f&&Mathf.Abs(u)<.95f||Mathf.Abs(u)>.6f&&Mathf.Abs(u)<.75f&&Mathf.Abs(v)<.4f;break;
            }return body||badge;
        }
        void MapText(Rect rect,string text,bool large=false){GUI.Label(rect,text,large?mapHeading:mapSmall);}
        bool MapButton(Rect rect,string text)=>GUI.Button(rect,text,button);
        void DrawMapCircle(Vector3 position,float radius,Color color,string label,bool prominent=false){var point=mapView.WorldToGui(position,mapViewport);float r=radius*mapView.Scale(mapViewport);var rect=new Rect(point.x-r,point.y-r,r*2,r*2);var old=GUI.color;GUI.color=new Color(color.r,color.g,color.b,prominent?.14f:.025f);GUI.DrawTexture(rect,mapCircle);GUI.color=new Color(color.r,color.g,color.b,prominent?1:.55f);GUI.DrawTexture(rect,mapBorder);GUI.color=old;if(!string.IsNullOrEmpty(label))MapTag(new Rect(point.x-r,point.y-r-27,180,24),label,true);}
        void DrawAutomationMap(){
            MapArt();if(mapSmall==null){mapSmall=new GUIStyle(small){fontSize=14,wordWrap=true};mapHeading=new GUIStyle(heading){fontSize=21};}
            var data=session?.snapshot?.automation;if(data==null)return;Box(new Rect(0,0,1280,720),new Color(.025f,.05f,.075f));Box(new Rect(0,0,1280,70),new Color(.035f,.1f,.14f));MapText(new Rect(24,15,700,32),"AURORA / CONTROLE DE EXPEDIÇÃO",true);MapText(new Rect(26,45,750,24),"LEVANTAMENTO EM TEMPO REAL · ESTAÇÃO AURORA");if(MapButton(new Rect(1100,16,155,37),"Fechar · ESC")){CloseAutomationMap();return;}
            Box(mapViewport,new Color(.065f,.11f,.14f));GUI.BeginGroup(mapViewport);var local=new Rect(0,0,mapViewport.width,mapViewport.height);var origin=mapView.WorldToGui(new Vector3(IceLandscape.MinX,0,IceLandscape.Back),mapViewport)-mapViewport.position;float scale=mapView.Scale(mapViewport);if(survey!=null)GUI.DrawTexture(new Rect(origin.x,origin.y,AutomationMapData.Width*scale,AutomationMapData.Height*scale),survey.texture);GUI.EndGroup();
            mapMarkerLayout.Build(data.machines,mapView,mapViewport,mapRobot);var e=Event.current;Vector2 mouse=e.mousePosition;bool over=mapViewport.Contains(mouse);
            if(over&&e.type==EventType.ScrollWheel){mapView.Scroll(e.delta.y);e.Use();}
            if(over&&e.type==EventType.MouseDown&&(e.button==0||e.button==1)){mapDown=mouse;mapDragging=false;e.Use();}
            if(over&&e.type==EventType.MouseDrag){if((mouse-mapDown).magnitude>4)mapDragging=true;if(mapDragging)mapView.Pan(e.delta,mapViewport);e.Use();}
            if(over&&e.type==EventType.MouseUp){if(!mapDragging&&e.button==0){if(mapEditing)mapDraft=mapView.GuiToWorld(mouse,mapViewport);else{PickMapMarker(mouse);}}mapDragging=false;e.Use();}
            // Clip all dynamic annotations to the same survey viewport.
            GUI.BeginGroup(mapViewport);var saved=GUI.matrix;GUI.matrix=GUI.matrix*Matrix4x4.Translate(-mapViewport.position);mapLabels.Clear();mapLabels.Reserve(new Rect(28,94,250,27));mapLabels.Reserve(new Rect(28,632,650,30));mapLabels.Reserve(new Rect(28,126,330,27));foreach(var marker in mapMarkerLayout.groups)mapLabels.Reserve(new Rect(marker.screen.x-16,marker.screen.y-16,32,32));
            if(!session.snapshot.secondRegion){var a=mapView.WorldToGui(new Vector3(IceLandscape.MinX,0,IceLandscape.Back),mapViewport);var b=mapView.WorldToGui(new Vector3(96,0,IceLandscape.Border-7),mapViewport);var locked=Rect.MinMaxRect(a.x,a.y,b.x,b.y);Box(locked,new Color(.55f,.08f,.08f,.38f));Box(new Rect(locked.xMin,locked.yMax-3,locked.width,3),new Color(1,.3f,.25f,.9f));MapTag(new Rect(Mathf.Max(locked.xMin,mapViewport.xMin)+12,locked.yMax-30,330,24),"SETOR BLOQUEADO · libere a Estação 02",true);}
            foreach(var m in data.machines)if(!m.packed&&m.UsesArea&&m.hasArea)DrawMapCircle(m.area,m.areaRadius,Category(m),m.id==mapRobot?"#"+m.id+(m.taskComplete?" · CONCLUÍDA":""):"",m.id==mapRobot);
            {var ranged=data.Find(mapRobot);if(ranged!=null&&ranged.IsCannon&&!ranged.packed)DrawMapCircle(ranged.position,data.rules.specs[(int)ranged.kind].range,Category(ranged),"ALCANCE #"+ranged.id);}
            if(mapEditing){var selected=data.Find(mapRobot);if(selected!=null)DrawMapCircle(mapDraft,mapRadius,Category(selected),"PRÉVIA #"+mapRobot,true);}
            var central=mapView.WorldToGui(CentralLayout.Spawn,mapViewport);Box(new Rect(central.x-18,central.y-10,36,20),new Color(.15f,.7f,.72f));MapTag(new Rect(central.x+23,central.y-12,100,24),"CENTRAL",false);
            DrawMapMarkers(mouse);
            foreach(var f in session.snapshot.volume.fragments){var p=mapView.WorldToGui(f.position,mapViewport);Box(new Rect(p.x-3,p.y-3,6,6),new Color(.3f,.65f,.85f));}
            GUI.matrix=saved;GUI.EndGroup();
            Box(new Rect(952,86,308,584),new Color(.035f,.085f,.115f));var robot=data.Find(mapRobot);
            if(robot==null||!robot.UsesArea){MapText(new Rect(972,110,265,85),"Selecione um robô, drone ou carro térmico automático no mapa para definir sua área.",true);}else{
                var spec=data.rules.specs[(int)robot.kind];MapText(new Rect(972,105,268,55),spec.title+" #"+robot.id,true);MapText(new Rect(972,163,268,48),robot.message);MapText(new Rect(972,218,268,145),(robot.IsAutomaticVehicle?"BATERIA  "+(robot.battery/Mathf.Max(.001f,spec.battery)*100).ToString("F0")+"%\nESTAÇÃO  #"+robot.chargeStation+"\nALCANCE  "+spec.range.ToString("F0")+" m":"BATERIA  "+(robot.battery/Mathf.Max(.001f,spec.battery)*100).ToString("F0")+"%\n"+(robot.IsDrone?"ESTAÇÃO  #"+robot.plant+"\nFEIXE  "+spec.beamRadius.ToString("F1")+" m":"CARGA  "+robot.cargo.ToString("F1")+" / "+spec.cargo.ToString("F1")+" m³\nUSINA  #"+robot.plant+"  / DESCARGA #"+robot.belt))+"\nÁREA  "+(robot.hasArea?"raio "+robot.areaRadius.ToString("F1")+" m":"não definida")+"\nLIMPEZA  "+(robot.taskInitial>0?Mathf.Clamp01((float)(1-robot.taskRemaining/robot.taskInitial))*100:0).ToString("F0")+"%"+(robot.taskComplete?" · CONCLUÍDA":""));
                bool own=robot.owner==Me.id||Me.id==0;GUI.enabled=own;
                if(MapButton(new Rect(972,365,268,35),mapEditing?"Posicione o círculo no mapa":"Editar área")){mapEditing=true;mapDraft=robot.hasArea?robot.area:robot.position;mapRadius=Mathf.Min(robot.areaRadius,AutomationRules.MaxAreaRadius(robot.kind));}
                if(mapEditing){MapText(new Rect(972,411,268,23),"RAIO  "+Mathf.Min(mapRadius,AutomationRules.MaxAreaRadius(robot.kind)).ToString("F1")+" / "+AutomationRules.MaxAreaRadius(robot.kind).ToString("F0")+" m");float maxRadius=AutomationRules.MaxAreaRadius(robot.kind);mapRadius=Mathf.Clamp(GUI.HorizontalSlider(new Rect(974,440,264,20),mapRadius,1,maxRadius),1,maxRadius);bool valid=mapDraft.x>-95&&mapDraft.x<95&&mapDraft.z>IceLandscape.Front+1&&mapDraft.z<IceLandscape.Back-1&&(session.snapshot.secondRegion||mapDraft.z+mapRadius<IceLandscape.Border-7)&&(!robot.IsCannon||AutomationEngine.FlatDistance(mapDraft,robot.position)<=spec.range);GUI.enabled=own&&valid;if(MapButton(new Rect(972,472,128,35),"Confirmar")){session.Send(new Command{kind="auto/area",value=robot.id,position=new Vector3(mapDraft.x,0,mapDraft.z),radius=mapRadius});Debug.Log("MAP_AREA_CONFIRMED #"+robot.id+" centre="+mapDraft+" radius="+mapRadius);mapEditing=false;}GUI.enabled=true;if(MapButton(new Rect(1110,472,130,35),"Cancelar"))mapEditing=false;if(!valid)MapText(new Rect(972,512,268,32),robot.IsCannon&&AutomationEngine.FlatDistance(mapDraft,robot.position)>spec.range?"Fora do alcance do canhão.":"Escolha uma região liberada do terreno.");}
                GUI.enabled=own;if(MapButton(new Rect(972,551,128,35),robot.on?"Pausar":"Iniciar"))session.Send(new Command{kind="auto/toggle",value=robot.id});if(MapButton(new Rect(1110,551,130,35),"Cancelar tarefa"))session.Send(new Command{kind="auto/taskCancel",value=robot.id});GUI.enabled=true;
            }
            Box(new Rect(28,126,330,27),new Color(.025f,.07f,.1f,.95f));Box(new Rect(36,134,12,12),new Color(.89f,.94f,.95f));MapText(new Rect(52,130,60,22),"NEVE");Box(new Rect(116,134,12,12),new Color(.12f,.48f,.7f));MapText(new Rect(132,130,60,22),"GELO");Box(new Rect(196,134,12,12),new Color(.29f,.3f,.25f));MapText(new Rect(212,130,140,22),"ROCHA LIMPA");
            Box(new Rect(28,94,250,27),new Color(.025f,.07f,.1f,.95f));MapText(new Rect(34,98,240,25),"N ↑   /   COORDENADAS POLARES");var pointer=mapView.GuiToWorld(mouse,mapViewport);Box(new Rect(28,632,650,30),new Color(.025f,.07f,.1f,.95f));MapText(new Rect(34,638,630,24),"ZOOM "+mapView.zoom.ToString("F1")+"×   X "+pointer.x.ToString("F1")+" / Z "+pointer.z.ToString("F1")+"   ·   "+(survey?.Pending>0?"ATUALIZANDO LEVANTAMENTO":"SINCRONIZADO"));MapText(new Rect(24,685,1230,26),"RODA: ZOOM   ·   ARRASTAR: NAVEGAR   ·   CLIQUE: POSICIONAR/SELECIONAR   |   LARANJA: QUEBRADORES   VERMELHO: DRONES   ROXO: CANHÕES");
        }
    }
}
