using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeltAntarctica
{
    [Serializable] public class PersonalSettings
    {
        public bool english,fullscreen; public float sensitivity=.12f,fov=78,master=.7f,music=.5f,effects=.8f,ambient=.5f,voice=1;
        public int quality=2,fps=60; public bool vsync;
    }
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "BetaGame")]
    public sealed class BetaGame : MonoBehaviour
    {
        public EquipmentCatalog catalog;
        [NonSerialized] public LanSession session; public BetaWorld world;
        Camera view; CharacterController body; Transform toolRoot; ParticleSystem steam;
        AudioSource motor,wind,feedback; AudioClip chime,step;
        PersonalSettings settings=new PersonalSettings();
        string panel="main",address="127.0.0.1",notice="",savePath,settingsPath;
        float yaw,pitch,vertical,nextInput,nextSave,notifyUntil,stepAt; int displayedTool=-1,lastDiscoveries; bool wasUnlocked;
        GUIStyle heading,bodyStyle,small,button,title; Texture2D pixel; float smokeEnd; bool smoke; int smokeMaxPlayers;
        int aimedCell=-1;float aimedRemaining;bool aimedGround;
        public string Text(string pt,string en)=>settings.english?en:pt;
        Worker Me=>session?.snapshot==null?null:Array.Find(session.snapshot.players,w=>w.id==session.localId);
        void Awake()
        {
            Application.runInBackground=true; savePath=Path.Combine(Application.persistentDataPath,"expedition-v1.json"); settingsPath=Path.Combine(Application.persistentDataPath,"settings-v1.json");
            try { if(File.Exists(settingsPath)) settings=JsonUtility.FromJson<PersonalSettings>(File.ReadAllText(settingsPath))??new PersonalSettings(); } catch(Exception) {settings=new PersonalSettings();}
            settings.sensitivity=Mathf.Clamp(settings.sensitivity,.03f,.35f);settings.fov=Mathf.Clamp(settings.fov,60,105);settings.quality=Mathf.Clamp(settings.quality,0,3);settings.fps=Mathf.Clamp(settings.fps,30,144);settings.master=Mathf.Clamp01(settings.master);
            ApplySettings();
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-smokeHost")>=0) {smoke=true;StartGame(true,false);smokeEnd=Time.realtimeSinceStartup+18;}
            else if(Array.IndexOf(args,"-smokeClient")>=0) {smoke=true;Join();smokeEnd=Time.realtimeSinceStartup+12;}
            if(Array.IndexOf(args,"-captureBeta")>=0) {smoke=true;StartCoroutine(CaptureBeta());}
        }
        System.Collections.IEnumerator CaptureBeta()
        {
            string directory=Path.Combine(Application.dataPath,"../../TestResults");Directory.CreateDirectory(directory);
            yield return new WaitForSeconds(3);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"menu.png"));
            yield return new WaitForSeconds(1);StartGame(false,false);smokeEnd=float.MaxValue;
            yield return new WaitForSeconds(3);yield return new WaitForEndOfFrame();CaptureWorldFrame(Path.Combine(directory,"coast.png"));
            Vector3 eye=view.transform.position;Quaternion rotation=view.transform.rotation;
            panel="capture";view.transform.position=new Vector3(43,53,-32);view.transform.LookAt(new Vector3(0,4,48));if(toolRoot!=null)toolRoot.gameObject.SetActive(false);
            CaptureWorldFrame(Path.Combine(directory,"landscape-overview.png"));
            view.transform.position=new Vector3(13,7,0);view.transform.LookAt(new Vector3(0,.3f,12));CaptureWorldFrame(Path.Combine(directory,"melt-detail-before.png"));
            foreach(var cell in session.authority.state.ice)if(Vector2.Distance(new Vector2(cell.position.x,cell.position.z),new Vector2(0,12))<9)cell.remaining=0;
            for(int i=0;i<8;i++){yield return new WaitForSeconds(.12f);CaptureWorldFrame(Path.Combine(directory,"melt-frame-"+i.ToString("D2")+".png"));}
            world.landscape.Sync(session.authority.state,true);CaptureWorldFrame(Path.Combine(directory,"melt-detail-after.png"));
            view.transform.position=new Vector3(43,53,-32);view.transform.LookAt(new Vector3(0,4,48));CaptureWorldFrame(Path.Combine(directory,"landscape-thawed.png"));
            view.transform.SetPositionAndRotation(eye,rotation);panel="";if(toolRoot!=null)toolRoot.gameObject.SetActive(true);
            yield return new WaitForSeconds(2);Debug.Log("CAPTURE_BETA_SUCCESS");Application.Quit(0);
        }
        void CaptureWorldFrame(string path)
        {
            // Explicit render request works even when Windows occludes the test window.
            var target=new RenderTexture(1280,720,24);target.Create();
            var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest {destination=target};
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,request);
            var previous=RenderTexture.active;RenderTexture.active=target;
            var output=new Texture2D(1280,720,TextureFormat.RGB24,false);output.ReadPixels(new Rect(0,0,1280,720),0,0);output.Apply();
            File.WriteAllBytes(path,output.EncodeToPNG());RenderTexture.active=previous;target.Release();Destroy(target);Destroy(output);
        }
        public void StartGame(bool online,bool resume)
        {
            StopGame();session=new LanSession();var game=new Expedition(catalog==null?null:catalog.tools);
            if(resume) {var saved=SaveStore.Read(savePath);if(saved!=null) {game.state=saved;var owner=game.Player(0);game.state.players=owner==null?Array.Empty<Worker>():new[]{owner};}}
            if(game.Player(0)==null)game.AddPlayer(0);
            try {session.Host(game,online);SetupWorld(game.state);panel="";Lock(true);} catch(Exception e) {Notify(e.Message);StopGame();panel="main";}
        }
        void Join()
        {
            StopGame();session=new LanSession();try {session.Join(address);panel="";Lock(true);} catch(Exception e) {Notify(e.GetBaseException().Message);StopGame();panel="join";}
        }
        void SetupWorld(ExpeditionState state)
        {
            world=new GameObject("Aurora coast / generated beta").AddComponent<BetaWorld>();world.Generate(state);
            var p=new GameObject("Local worker");p.transform.SetParent(world.transform);p.transform.position=new Vector3(0,1,-12);
            body=p.AddComponent<CharacterController>();body.height=1.8f;body.radius=.32f;body.center=Vector3.zero;body.stepOffset=.35f;body.slopeLimit=42;
            var c=new GameObject("First person view");c.transform.SetParent(p.transform,false);c.transform.localPosition=Vector3.up*.65f;view=c.AddComponent<Camera>();view.nearClipPlane=.07f;view.farClipPlane=420;view.fieldOfView=settings.fov;view.backgroundColor=new Color(.055f,.12f,.23f);view.clearFlags=CameraClearFlags.Skybox;c.AddComponent<AudioListener>();
            motor=c.AddComponent<AudioSource>();motor.loop=true;motor.clip=Tone(90,1,true);motor.Play();motor.volume=0;
            wind=c.AddComponent<AudioSource>();wind.loop=true;wind.clip=Tone(25,3,true);wind.volume=.08f*settings.ambient;wind.Play();
            feedback=c.AddComponent<AudioSource>();chime=Tone(660,.22f,false);step=Tone(60,.11f,true);
            var effect=new GameObject("Pooled melt vapor");effect.transform.SetParent(world.transform);steam=effect.AddComponent<ParticleSystem>();
            var main=steam.main;main.startLifetime=.8f;main.startSpeed=.65f;main.startSize=new ParticleSystem.MinMaxCurve(.06f,.22f);main.startColor=new Color(.86f,.94f,1,.28f);main.maxParticles=96;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=steam.emission;emission.rateOverTime=0;var shape=steam.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.14f;shape.angle=23;steam.transform.rotation=Quaternion.Euler(-90,0,0);
            var renderer=steam.GetComponent<ParticleSystemRenderer>();var vapor=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(vapor);
            var round=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);pixels[y*32+x]=new Color(1,1,1,a*a);}round.SetPixels(pixels);round.Apply();vapor.SetTexture("_BaseMap",round);renderer.sharedMaterial=vapor;
            if(Me!=null)body.transform.position=Me.position;
            nextSave=Time.unscaledTime+30;lastDiscoveries=Me?.discoveries??0;wasUnlocked=state.secondRegion;
        }
        AudioClip Tone(float freq,float seconds,bool noise)
        {
            int count=(int)(22050*seconds);var data=new float[count];var rng=new System.Random((int)freq);float filtered=0;
            for(int i=0;i<count;i++) {float wave=Mathf.Sin(i*freq*Mathf.PI*2/22050);filtered=Mathf.Lerp(filtered,(float)rng.NextDouble()*2-1,.09f);data[i]=(noise?filtered*.6f+wave*.08f:wave*.3f)*(noise&&seconds>=1?1:1-i/(float)count);}
            var clip=AudioClip.Create("Original synthesized audio",count,1,22050,false);clip.SetData(data,0);return clip;
        }
        void Update()
        {
            if(session==null)return;
            session.Pump(Time.unscaledTime);
            if(!session.IsConnected&&session.snapshot!=null) {panel="pause";Lock(false);}
            if(session.IsHost)session.authority.Tick(Time.deltaTime);
            if(session.snapshot==null)return;
            if(world==null)SetupWorld(session.snapshot);
            var me=Me;if(me==null) {Lock(false);return;}
            if(smoke) {
                smokeMaxPlayers=Mathf.Max(smokeMaxPlayers,session.snapshot.players.Length);
                if(Time.realtimeSinceStartup>smokeEnd) {Debug.Log("SMOKE_RESULT maxPlayers="+smokeMaxPlayers+" local="+session.localId+" ice="+session.snapshot.ice.Length);Application.Quit(smokeMaxPlayers>=2?0:2);}
            }
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame) {panel=panel==""?"pause":"";Lock(panel=="");}
            if(Keyboard.current!=null&&Keyboard.current.tabKey.wasPressedThisFrame) {panel=panel==""?"collection":"";Lock(panel=="");}
            bool active=panel=="";
            if(active)Move(me);
            bool heat=active&&Mouse.current!=null&&Mouse.current.leftButton.isPressed;
            if(Time.unscaledTime>=nextInput) {
                nextInput=Time.unscaledTime+.05f;
                session.Send(new Command {kind="input",position=body.transform.position,yaw=yaw,pitch=pitch,heat=heat,reload=Keyboard.current!=null&&Keyboard.current.rKey.isPressed});
                if(!session.IsHost&&Vector3.Distance(body.transform.position,me.position)>2)body.transform.position=me.position;
            }
            if(active&&Keyboard.current!=null) {
                if(Keyboard.current.eKey.wasPressedThisFrame&&Vector3.Distance(body.transform.position,new Vector3(0,1,-12))<13) {panel="shop";Lock(false);}
                for(int i=0;i<5;i++)if(Keyboard.current[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)session.Send(new Command{kind="equip",value=i});
            }
            if(displayedTool!=me.tool)BuildTool(me.tool);
            if(toolRoot!=null) {toolRoot.localPosition=new Vector3(.27f,-.24f,.52f)+Vector3.up*(heat?Mathf.Sin(Time.time*35)*.002f:0);}
            motor.pitch=.8f+me.tool*.16f;wind.volume=.1f*settings.ambient;
            var spec=(catalog==null?EquipmentCatalog.Defaults():catalog.tools)[me.tool];Vector3 meltPoint=Vector3.zero;
            bool aimed=IceLandscape.Trace(session.snapshot,view.transform.position,view.transform.forward,spec.range+me.Level(1)*1.5f,out meltPoint);
            aimedCell=aimed?IceLandscape.CellAt(meltPoint.x,meltPoint.z):-1;aimedGround=aimedCell>=0&&session.snapshot.ice[aimedCell].remaining==0;aimedRemaining=aimedCell>=0?session.snapshot.ice[aimedCell].remaining:0;
            bool melting=heat&&me.energy>0&&aimed&&IceLandscape.MeltableAt(session.snapshot,meltPoint.x,meltPoint.z);
            motor.volume=Mathf.Lerp(motor.volume,melting?.18f*settings.effects:0,Time.deltaTime*10);
            if(melting) {steam.transform.position=meltPoint;steam.Emit(2);}
            world.landscape.SetHeat(meltPoint,spec.radius*(1+me.Level(2)*.22f),melting);
            world.Sync(session.snapshot,session.localId);
            if(me.discoveries!=lastDiscoveries) {lastDiscoveries=me.discoveries;Notify(Text("Descoberta recuperada! Venda na base.","Discovery recovered! Sell at base."));feedback.PlayOneShot(chime,settings.effects);}
            if(!wasUnlocked&&session.snapshot.secondRegion) {wasUnlocked=true;Notify(Text("ESTAÇÃO 02 DESBLOQUEADA · +$300","STATION 02 UNLOCKED · +$300"));feedback.PlayOneShot(chime,settings.effects);}
            if(Time.unscaledTime>nextSave&&session.IsHost&&!smoke) {Save();nextSave=Time.unscaledTime+30;}
        }
        void Move(Worker me)
        {
            var k=Keyboard.current;var m=Mouse.current;if(k==null||m==null)return;
            var delta=m.delta.ReadValue()*settings.sensitivity;yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-85,85);
            body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            Vector3 axis=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
            if(body.isGrounded) {vertical=-2;if(k.spaceKey.wasPressedThisFrame)vertical=6;}
            vertical=Mathf.Max(-10,vertical-18*Time.deltaTime);
            var motion=body.transform.TransformDirection(axis)*(k.leftShiftKey.isPressed?8:4.5f);motion.y=vertical;body.Move(motion*Time.deltaTime);
            if(axis.sqrMagnitude>.1f&&body.isGrounded&&Time.time>stepAt) {feedback.PlayOneShot(step,.18f*settings.effects);stepAt=Time.time+.42f;}
        }
        void BuildTool(int index)
        {
            if(toolRoot!=null)Destroy(toolRoot.gameObject);displayedTool=index;
            toolRoot=new GameObject("Equipment visual "+index).transform;toolRoot.SetParent(view.transform,false);toolRoot.localPosition=new Vector3(.31f,-.29f,.55f);
            var colors=new[]{world.snow,world.orange,world.cyan,world.metal,world.orange};float width=.105f+index*.024f;
            world.Shape(PrimitiveType.Cylinder,"Heat barrel",Vector3.zero,new Vector3(width,.115f+index*.03f,width),colors[index],false,toolRoot).transform.localRotation=Quaternion.Euler(90,0,0);
            world.Shape(PrimitiveType.Cube,"Grip",new Vector3(0,-.1f,-.04f),new Vector3(.065f,.16f,.08f),world.orange,false,toolRoot);
            world.Shape(PrimitiveType.Cylinder,"Nozzle",new Vector3(0,0,.15f+index*.03f),new Vector3(width*.8f,.035f,width*.8f),world.dark,false,toolRoot).transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<=index;i++)world.Shape(PrimitiveType.Cube,"Thermal indicator",new Vector3(width*.5f,.04f,-.12f+i*.055f),new Vector3(.025f,.04f,.026f),world.cyan,false,toolRoot);
            if(index>=2)world.Shape(PrimitiveType.Sphere,"Energy reservoir",new Vector3(-.13f,-.08f,-.14f),new Vector3(.16f,.22f,.16f),world.orange,false,toolRoot);
            if(index==4)world.Shape(PrimitiveType.Cylinder,"Auxiliary heat chamber",new Vector3(.12f,0,0),new Vector3(.12f,.23f,.12f),world.metal,false,toolRoot).transform.localRotation=Quaternion.Euler(90,0,0);
            foreach(var renderer in toolRoot.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Notify(string message) {notice=message;notifyUntil=Time.unscaledTime+6;}
        void Lock(bool value) {Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
        void Save()
        {
            try {if(session?.IsHost==true)SaveStore.Write(savePath,session.authority.state);} catch(Exception e) {Notify("Save: "+e.Message);Debug.LogException(e);}
        }
        void StopGame() {if(session!=null) {if(!smoke)Save();session.Dispose();session=null;}if(world!=null)Destroy(world.gameObject);world=null;body=null;displayedTool=-1;Lock(false);}
        void OnApplicationQuit() {if(!smoke)Save();session?.Dispose();}
        void OnDestroy() {session?.Dispose();Lock(false);}
        void ApplySettings()
        {
            AudioListener.volume=settings.master;QualitySettings.SetQualityLevel(Mathf.Min(settings.quality,QualitySettings.names.Length-1));QualitySettings.vSyncCount=settings.vsync?1:0;Application.targetFrameRate=settings.fps;
            QualitySettings.shadowDistance=settings.quality==0?0:30+settings.quality*20;Screen.fullScreen=settings.fullscreen;if(view!=null)view.fieldOfView=settings.fov;
        }
        void Styles()
        {
            if(pixel!=null)return;pixel=Texture2D.whiteTexture;
            bodyStyle=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true,normal={textColor=new Color(.82f,.91f,.96f)}};
            small=new GUIStyle(bodyStyle){fontSize=13};heading=new GUIStyle(bodyStyle){fontSize=26,fontStyle=FontStyle.Bold};title=new GUIStyle(heading){fontSize=58};
            button=new GUIStyle(GUI.skin.button){fontSize=17,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(18,12,7,7)};
        }
        void Box(Rect r,Color color) {GUI.color=color;GUI.DrawTexture(r,pixel);GUI.color=Color.white;}
        void Label(float x,float y,float w,string text,GUIStyle style=null) {GUI.Label(new Rect(x,y,w,style==title?160:style==heading?65:300),text,style??bodyStyle);}
        bool Button(float x,float y,float w,string text) => GUI.Button(new Rect(x,y,w,39),text,button);
        void Bar(float x,float y,float w,float value,Color color) {Box(new Rect(x,y,w,5),new Color(.12f,.23f,.3f));Box(new Rect(x,y,w*Mathf.Clamp01(value),5),color);}
        void OnGUI()
        {
            Styles();GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
            Color orange=new Color(1,.4f,.15f),aqua=new Color(.27f,.9f,.89f);
            if(session==null) {
                Box(new Rect(0,0,1280,720),new Color(.035f,.075f,.12f));
                for(int i=0;i<16;i++)Box(new Rect(780+i*26,230+Mathf.Sin(i*.5f)*90,18,490),new Color(.07f+i*.002f,.19f+i*.004f,.27f+i*.006f));
                Label(68,48,650,"OPERAÇÃO DEGELO  /  2087",small);Label(64,125,800,"MELT\nANTARCTICA",title);
                Label(69,282,590,Text("O fim do mundo começa com um secador.","The end of the world starts with a hair dryer."));
                Label(70,666,1000,Text("BETA DE DESENVOLVIMENTO  •  1–4 OPERADORES  •  FICÇÃO CLIMÁTICA","DEVELOPMENT BETA  •  1–4 WORKERS  •  CLIMATE FICTION"),small);
            }
            var me=Me;
            if(me!=null) {
                Box(new Rect(24,24,340,136),new Color(.025f,.065f,.1f,.92f));Label(42,34,310,"OPERAÇÃO DEGELO",small);Label(42,58,310,"$ "+me.money+"   /   "+Text("CARGA ","CARGO ")+me.cargo,heading);
                var tools=catalog==null?EquipmentCatalog.Defaults():catalog.tools;
                Label(42,100,310,settings.english?tools[me.tool].en:tools[me.tool].pt);Bar(42,140,300,me.energy/(100+me.Level(4)*25),aqua);
                float p0=Progress(0),p1=Progress(1);
                Box(new Rect(916,24,340,136),new Color(.025f,.065f,.1f,.92f));Label(934,34,305,Text("COSTA AURORA","AURORA COAST")+"   "+(p0*100).ToString("F1")+"%",small);Bar(934,64,300,p0,aqua);
                Label(934,78,305,Text("ESTAÇÃO 02","STATION 02")+"   "+(p1*100).ToString("F1")+"%",small);Bar(934,108,300,p1,orange);Label(934,123,310,Text("Expedição ","Expedition ")+((p0+p1)*50).ToString("F1")+"% · "+session.snapshot.players.Length+"/4",small);
                if(panel=="") {
                    Box(new Rect(638,352,4,16),Color.white);Box(new Rect(632,358,16,4),Color.white);
                    if(aimedCell>=0){Label(520,397,260,aimedGround?Text("ÁREA LIMPA · terreno exposto","CLEARED · exposed ground"):Text("Gelo restante: ","Ice remaining: ")+(aimedRemaining*100).ToString("F0")+"%",small);if(!aimedGround)Bar(520,425,240,aimedRemaining,aqua);}
                    Label(30,664,1200,Text("WASD mover · Shift correr · Espaço pular · Mouse aquecer · R recarregar · 1–5 ferramentas · Tab coleção · Esc menu","WASD move · Shift sprint · Space jump · Mouse heat · R recharge · 1–5 tools · Tab collection · Esc menu"),small);
                    if(Vector3.Distance(body.transform.position,new Vector3(0,1,-12))<13)Label(410,550,550,Text("[E]  TERMINAIS DA EXPEDIÇÃO","[E]  EXPEDITION TERMINALS"),heading);
                }
                int row=0;foreach(var w in session.snapshot.players)if(w.id!=session.localId)Label(32,180+row++*28,330,"● "+Text("Operador ","Worker ")+(w.id+1),small);
            }
            if(panel=="main") {
                if(Button(70,360,370,Text("Iniciar expedição solo","Start solo expedition")))StartGame(false,false);
                if(Button(70,405,370,Text("Continuar expedição salva","Continue saved expedition")))StartGame(false,true);
                if(Button(70,450,370,Text("Criar sala LAN / IP","Host LAN / IP session")))StartGame(true,false);
                if(Button(70,495,370,Text("Entrar em sala","Join session")))panel="join";
                if(Button(70,540,180,Text("Configurações","Settings")))panel="settings";
                if(Button(260,540,180,Text("Créditos","Credits")))panel="credits";
                if(Button(70,585,370,Text("Sair","Quit")))Application.Quit();
            }
            else if(panel!="") {
                Box(new Rect(390,90,830,550),new Color(.025f,.055f,.085f,.98f));
                if(Button(1110,102,90,"×")) {panel=session==null?"main":"";Lock(session!=null);}
                if(panel=="join") {
                    Label(420,135,650,Text("CONEXÃO DIRETA / LAN","DIRECT CONNECTION / LAN"),heading);Label(420,210,680,Text("Endereço IP do host · porta TCP 28787 · até 4 jogadores","Host IP address · TCP port 28787 · up to 4 players"));address=GUI.TextField(new Rect(420,270,500,40),address,64);
                    if(Button(420,330,500,Text("Conectar","Connect")))Join();
                    Label(420,400,680,Text("Para internet, a rede deve permitir acesso ao host. Relay e convites Steam ainda não estão integrados.","Internet play requires network reachability to the host. Relay and Steam invites are pending."));
                }
                if(panel=="pause") {
                    Label(420,130,650,Text("EXPEDIÇÃO EM ANDAMENTO","EXPEDITION IN PROGRESS"),heading);
                    Label(420,190,650,session.status+"\n"+Text("O mundo continua ativo durante os menus.","The world remains active while menus are open."));
                    if(Button(420,275,500,Text("Salvar expedição (host)","Save expedition (host)"))) {Save();Notify(Text("Salvamento solicitado ao host local.","Local host save requested."));}
                    if(Button(420,325,500,Text("Configurações","Settings")))panel="settings";
                    if(Button(420,375,500,Text("Voltar ao menu principal","Return to main menu"))) {StopGame();panel="main";}
                }
                if(panel=="shop"||panel=="upgrades"||panel=="collection")DrawTerminals();
                if(panel=="settings")DrawSettings();
                if(panel=="credits") {Label(420,145,650,"MELT ANTARCTICA",heading);Label(420,220,690,Text("Mundo, modelos, materiais e áudio originais gerados proceduralmente.\n\nUnity · Universal Render Pipeline · Input System\n\n2087. Um mistério glacial. Um orçamento ridículo.\nUma equipe com secadores.\n\nEsta aventura é ficção, sem pretensão científica.","Original procedural world, models, materials and audio.\n\nUnity · Universal Render Pipeline · Input System\n\n2087. A glacial mystery. A ridiculous budget.\nOne team with hair dryers.\n\nThis adventure is fiction, not climate science."));}
            }
            if(Time.unscaledTime<notifyUntil) {Box(new Rect(340,15,600,60),new Color(.08f,.28f,.31f,.98f));Label(355,28,570,notice);}
        }
        float Progress(int region) {float total=0,left=0;foreach(var c in session.snapshot.ice)if(c.region==region) {float v=IceLandscape.Volume(c);total+=v;left+=v*c.remaining;}return total>0?1-left/total:0;}
        void DrawTerminals()
        {
            var w=Me;if(w==null)return;
            if(Button(420,110,210,Text("Equipamentos","Equipment")))panel="shop";
            if(Button(640,110,210,Text("Melhorias","Upgrades")))panel="upgrades";
            if(Button(860,110,210,Text("Coleção / venda","Collection / sell")))panel="collection";
            var tools=catalog==null?EquipmentCatalog.Defaults():catalog.tools;
            if(panel=="shop")for(int i=0;i<tools.Length;i++) {
                var t=tools[i];int y=180+i*77;bool owned=(w.owned&(1<<i))!=0;
                Label(420,y,460,(i+1)+" / "+(settings.english?t.en:t.pt),heading);Label(420,y+35,460,"♨ "+t.power+"×   /   "+t.range+" m   /   Ø "+(t.radius*2).ToString("F1")+" m",small);
                if(Button(930,y,230,owned?Text("Equipar","Equip"):"$ "+t.price))session.Send(new Command{kind=owned?"equip":"buy",value=i});
            }
            if(panel=="upgrades") {
                string[] labels=settings.english?new[]{"Power +35%","Range +1.5m","Area +22%","Efficiency +30%","Capacity +25","Recharge +25%"}:new[]{"Potência +35%","Alcance +1,5m","Área +22%","Eficiência +30%","Capacidade +25","Recarga +25%"};
                Label(420,165,700,settings.english?tools[w.tool].en:tools[w.tool].pt,heading);
                for(int i=0;i<6;i++) {int y=215+i*58;int level=w.Level(i);Label(420,y,450,labels[i]+"  ["+level+"/5]");if(Button(930,y,230,level==5?"MAX":"$ "+(int)(65*(w.tool+1)*Math.Pow(1.8,level))))session.Send(new Command{kind="upgrade",value=i});}
            }
            if(panel=="collection") {
                Label(420,180,700,Text("ARQUIVO DE RECUPERAÇÃO","RECOVERY ARCHIVE"),heading);
                string[] names=settings.english?new[]{"Tin / common","Expedition watch / uncommon","Probe / rare","Old rover / epic","Fossil / legendary","Anomaly fragment / mythic"}:new[]{"Lata / comum","Relógio de expedição / incomum","Sonda / raro","Veículo antigo / épico","Fóssil / lendário","Fragmento anômalo / mítico"};
                for(int i=1;i<=6;i++)Label(420,235+(i-1)*38,680,((w.discoveries&(1<<i))!=0?"✓ ":"? ")+names[i-1]);
                if(Button(420,510,700,Text("Vender carga na base · $ ","Sell cargo at base · $ ")+w.cargo))session.Send(new Command{kind="sell"});
                Label(420,570,700,Text("Compras, melhorias e vendas exigem proximidade da base.","Purchases, upgrades and sales require proximity to the base."),small);
            }
        }
        void DrawSettings()
        {
            Label(420,150,650,Text("CONFIGURAÇÕES","SETTINGS"),heading);
            settings.english=GUI.Toggle(new Rect(420,205,280,28),settings.english,"English / Português brasileiro");
            Slider(240,Text("Sensibilidade","Sensitivity"),ref settings.sensitivity,.03f,.35f);Slider(280,"FOV",ref settings.fov,60,105);
            Slider(320,Text("Volume geral","Master volume"),ref settings.master,0,1);Slider(360,Text("Efeitos","Effects"),ref settings.effects,0,1);Slider(400,Text("Ambiente","Ambient"),ref settings.ambient,0,1);
            if(Button(420,450,330,Text("Qualidade: ","Quality: ")+new[]{"Low","Medium","High","Ultra"}[settings.quality]))settings.quality=(settings.quality+1)%4;
            if(Button(770,450,330,"FPS: "+settings.fps))settings.fps=settings.fps==60?120:settings.fps==120?30:60;
            settings.fullscreen=GUI.Toggle(new Rect(420,505,230,30),settings.fullscreen,Text("Tela cheia","Fullscreen"));settings.vsync=GUI.Toggle(new Rect(700,505,230,30),settings.vsync,"VSync");
            if(Button(420,555,680,Text("Aplicar e salvar","Apply and save"))) {ApplySettings();try {File.WriteAllText(settingsPath,JsonUtility.ToJson(settings));Notify(Text("Configurações salvas.","Settings saved."));}catch(Exception e){Notify(e.Message);}}
        }
        void Slider(int y,string label,ref float value,float min,float max) {Label(420,y,300,label);value=GUI.HorizontalSlider(new Rect(740,y+8,350,20),value,min,max);}
    }
}
