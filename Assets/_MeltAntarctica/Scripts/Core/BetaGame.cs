using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeltAntarctica
{
    [Serializable] public class PersonalSettings
    {
        public bool english,fullscreen; public float sensitivity=.12f,fov=78,master=.7f,music=.5f,effects=.8f,ambient=.5f,voice=1;
        public int quality=2,fps=0,fpsVersion; public bool vsync,showFps,minimapFixed; // fps 0 = unlimited; fpsVersion<2 = saved with the old 120 cap
        public int tutorial,tutorialVersion; // see Tutorial; tutorialVersion 0 = saved before it existed
    }
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "BetaGame")]
    public sealed partial class BetaGame : MonoBehaviour
    {
        public EquipmentCatalog catalog;CryosphereSettings thermalTuning;
        [Header("Desenvolvimento: somente no Editor; build exige -infiniteMoney") ]
        public bool dinheiroInfinito=true;
        [NonSerialized] public LanSession session; public BetaWorld world;
        Camera view; CharacterController body; Transform toolRoot; ParticleSystem steam;
        AudioSource motor,wind,feedback,footstepSource;StationAudioSettings stationAudio;
        int audioOwned,audioUpgrades;bool audioReady; AudioClip chime,step;
        PersonalSettings settings=new PersonalSettings();
        string panel="main",address="127.0.0.1",notice="",savePath,settingsPath;
        float yaw,pitch,vertical,nextInput,nextSave,notifyUntil,stepAt; int displayedTool=-1,lastDiscoveries; bool wasUnlocked;
        GUIStyle heading,bodyStyle,small,button,title,demoHeading; Texture2D pixel; float smokeEnd; bool smoke; int smokeMaxPlayers;
        int aimedCell=-1;float aimedRemaining;bool aimedGround;
        readonly ToolSpec[] fallbackTools=EquipmentCatalog.Defaults();
        EquipmentRig rig;AudioClip[,] footsteps;int stepSequence,lastReports;bool captureUsing;
        readonly FrameRateMeter frameRate=new FrameRateMeter();bool developmentFreeMoney;
        public string Text(string pt,string en)=>settings.english?en:pt;
        Worker Me=>session?.snapshot==null?null:Array.Find(session.snapshot.players,w=>w.id==session.localId);
        void Awake()
        {
            Application.runInBackground=true; savePath=Path.Combine(SaveFolder(),"expedition-v1.json"); settingsPath=Path.Combine(SaveFolder(),"settings-v1.json");
            try { if(File.Exists(settingsPath)) settings=JsonUtility.FromJson<PersonalSettings>(File.ReadAllText(settingsPath))??new PersonalSettings(); } catch(Exception) {settings=new PersonalSettings();}
            settings.sensitivity=Mathf.Clamp(settings.sensitivity,.03f,.35f);settings.fov=Mathf.Clamp(settings.fov,60,105);settings.quality=Mathf.Clamp(settings.quality,0,3);if(settings.fpsVersion<2){settings.fps=0;settings.fpsVersion=2;}settings.fps=settings.fps<=0?0:Mathf.Clamp(settings.fps,30,360);settings.master=Mathf.Clamp01(settings.master);
            PrepareTutorial();
            exoSpectator=Array.IndexOf(Environment.GetCommandLineArgs(),"-exosuitLiveTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-vehicleLiveTest")>=0;if(exoSpectator)settings.fullscreen=false;
            ApplySettings();
            var args=Environment.GetCommandLineArgs();
            developmentFreeMoney=Debug.isDebugBuild&&Array.IndexOf(args,"-infiniteMoney")>=0;
            if(Array.IndexOf(args,"-smokeHost")>=0) {smoke=true;StartGame(true,false);smokeEnd=Time.realtimeSinceStartup+18;}
            else if(Array.IndexOf(args,"-smokeClient")>=0) {smoke=true;Join();smokeEnd=Time.realtimeSinceStartup+12;}
            if(Array.IndexOf(args,"-expeditionMapPreview")>=0){smoke=true;StartAutomationDemo();smokeEnd=float.MaxValue;OpenAutomationMap(20,true);}
            if(Array.IndexOf(args,"-captureVolumes")>=0){smoke=true;StartCoroutine(CaptureVolumes());}
            if(Array.IndexOf(args,"-captureFrozenSurfaces")>=0){smoke=true;StartCoroutine(CaptureFrozenSurfaces());}
            if(Array.IndexOf(args,"-captureRoundedMelt")>=0){smoke=true;StartCoroutine(CaptureRoundedMelt());}
            if(Array.IndexOf(args,"-captureAutomation")>=0){smoke=true;StartCoroutine(CaptureAutomationGuard());}
            if(Array.IndexOf(args,"-captureAutomationRefinement")>=0){smoke=true;StartCoroutine(CaptureRefinementGuard());}
            if(Array.IndexOf(args,"-benchmarkPerformance")>=0){smoke=true;StartCoroutine(PerformanceBenchmarkGuard());}
            if(Array.IndexOf(args,"-frameProfile")>=0){smoke=true;StartCoroutine(FrameProfileGuard());}
            if(Array.IndexOf(args,"-captureBeta")>=0) {smoke=true;StartCoroutine(CaptureBeta());}
            if(Array.IndexOf(args,"-vehicleLiveTest")>=0){smoke=true;StartCoroutine(ThermalVehicleLiveGuard());}
            if(Array.IndexOf(args,"-exosuitLiveTest")>=0){smoke=true;StartCoroutine(ExosuitLiveGuard());}
        }
        System.Collections.IEnumerator CaptureBeta()
        {
            string directory=Path.Combine(Application.dataPath,"../../TestResults");Directory.CreateDirectory(directory);
            yield return new WaitForSeconds(2);StartGame(false,false);smokeEnd=float.MaxValue;panel="capture";Lock(false);
            yield return new WaitForSeconds(2);if(toolRoot!=null)toolRoot.gameObject.SetActive(false);
            view.transform.SetPositionAndRotation(new Vector3(0,2,-16.5f),Quaternion.LookRotation(new Vector3(0,0,-1)));CaptureWorldFrame(Path.Combine(directory,"central-interior.png"));
            view.transform.position=new Vector3(0,2.2f,-19);view.transform.LookAt(new Vector3(0,2.8f,-13));CaptureWorldFrame(Path.Combine(directory,"central-entry-inside.png"));
            body.transform.position=new Vector3(0,1.25f,-24);yield return new WaitForSeconds(.7f);
            view.transform.position=new Vector3(0,3.3f,-2);view.transform.LookAt(new Vector3(0,3.3f,-13));CaptureWorldFrame(Path.Combine(directory,"central-entry-front.png"));
            view.transform.position=new Vector3(0,2.2f,-19);view.transform.LookAt(new Vector3(0,2.8f,-13));CaptureWorldFrame(Path.Combine(directory,"central-entry-inside-closed.png"));
            view.transform.position=new Vector3(3,2,-28);view.transform.LookAt(new Vector3(0,2,-33));CaptureWorldFrame(Path.Combine(directory,"central-shop.png"));
            view.transform.position=new Vector3(.65f,2.5f,-30.8f);view.transform.LookAt(new Vector3(0,1.8f,-32.5f));CaptureWorldFrame(Path.Combine(directory,"bench-close.png"));
            foreach(var sector in CentralLayout.Stations){
                var assembly=world.central.transform.Find("Command assembly "+sector);
                view.transform.position=assembly.TransformPoint(new Vector3(.25f,2.4f,1.65f));view.transform.LookAt(assembly.TransformPoint(new Vector3(-.1f,2.13f,-.29f)));
                CaptureWorldFrame(Path.Combine(directory,"sector-"+sector+".png"));
            }
            view.transform.position=new Vector3(4,2,-20);view.transform.LookAt(new Vector3(11,2,-19));CaptureWorldFrame(Path.Combine(directory,"central-reports.png"));
            view.transform.position=new Vector3(-4,2.1f,-22.5f);view.transform.LookAt(new Vector3(-11,1.6f,-22.5f));CaptureWorldFrame(Path.Combine(directory,"central-exosuits.png"));
            view.transform.position=new Vector3(8.5f,2.3f,-26);view.transform.LookAt(new Vector3(12.7f,1.6f,-26));CaptureWorldFrame(Path.Combine(directory,"central-tools.png"));
            view.transform.position=new Vector3(24,13,3);view.transform.LookAt(new Vector3(0,3,-24));CaptureWorldFrame(Path.Combine(directory,"central-exterior.png"));
            view.transform.position=new Vector3(4,10,8);view.transform.LookAt(new Vector3(0,.4f,12));CaptureWorldFrame(Path.Combine(directory,"melt-detail-before.png"));
            var game=session.authority;var worker=game.Player(0);var brush=new Vector3(0,0,12);
            for(int i=0;i<120;i++)game.ApplyHeat(worker,brush,game.tools[4],.1f,2.4f);
            for(int i=0;i<10;i++){yield return new WaitForSeconds(.1f);CaptureWorldFrame(Path.Combine(directory,"melt-frame-"+i.ToString("D2")+".png"));}
            world.landscape.Sync(game.state,true);CaptureWorldFrame(Path.Combine(directory,"melt-detail-after.png"));
            worker.position=CentralLayout.Position(CentralStation.Reports);int amount=worker.ReportValue;bool reported=game.Apply(0,new Command{kind="report"});Debug.Log("CAPTURE_REPORT paid="+reported+" amount="+amount+" volume="+worker.meltedVolume);
            body.transform.position=new Vector3(0,IceLandscape.Height(game.state,0,9)+1.1f,9);view.transform.localPosition=Vector3.up*.65f;worker.owned=31;
            if(toolRoot!=null)toolRoot.gameObject.SetActive(true);
            for(int tool=0;tool<5;tool++) {
                worker.tool=tool;view.transform.LookAt(new Vector3(3.5f,IceLandscape.Height(game.state,3.5f,15),15));yaw=view.transform.eulerAngles.y;pitch=view.transform.eulerAngles.x;if(pitch>180)pitch-=360;
                body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);captureUsing=true;
                yield return new WaitForSeconds(.8f);CaptureWorldFrame(Path.Combine(directory,"tool-"+tool+".png"));captureUsing=false;yield return new WaitForSeconds(.15f);
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureStationAudio")>=0){
                captureUsing=false;motor.Stop();view.GetComponent<AudioListener>().enabled=false;
                var audioCapture=new GameObject("Diagnostic mixed audio listener");audioCapture.transform.SetParent(view.transform,false);audioCapture.AddComponent<AudioListener>();var probe=audioCapture.AddComponent<StationAudioProbe>();probe.Begin();
                body.transform.position=new Vector3(0,1.25f,-15);yield return new WaitForSeconds(.9f);
                body.transform.position=new Vector3(0,1.25f,-23);yield return new WaitForSeconds(.15f);
                body.transform.position=new Vector3(0,1.25f,-15);yield return new WaitForSeconds(.75f);
                body.transform.position=new Vector3(0,1.25f,-23);yield return new WaitForSeconds(.8f);
                for(int i=0;i<3;i++){footstepSource.PlayOneShot(footsteps[2,i],stationAudio.footstepsVolume*stationAudio.interiorFootstepsMultiplier*settings.effects);yield return new WaitForSeconds(.5f);}
                for(int i=0;i<3;i++){footstepSource.PlayOneShot(footsteps[0,i],stationAudio.footstepsVolume*settings.effects);yield return new WaitForSeconds(.5f);}
                feedback.PlayOneShot(StationSounds.Click,.12f);yield return new WaitForSeconds(.3f);feedback.PlayOneShot(StationSounds.Confirm,.2f);yield return new WaitForSeconds(.4f);feedback.PlayOneShot(StationSounds.Charge,.18f);yield return new WaitForSeconds(.6f);feedback.PlayOneShot(StationSounds.Latch,.18f);yield return new WaitForSeconds(.5f);
                Debug.Log("STATION_AUDIO_CAPTURE samples="+probe.Save(Path.Combine(directory,"StationAudio.wav")));
            }
            captureUsing=false;Debug.Log("CAPTURE_BETA_SUCCESS");Application.Quit(0);
        }
        Expedition VolumeFixture()
        {
            var game=new Expedition();game.state.volume=new VolumeWorld(CryosphereSettings.LoadRules(),true);game.state.secondRegion=true;foreach(var c in game.state.ice)c.loot=0;game.AddPlayer(0);return game;
        }
        void RunFixture(Expedition game){session=new LanSession();session.Host(game,false);SetupWorld(game.state);panel="capture";Lock(false);smokeEnd=float.MaxValue;}
        System.Collections.IEnumerator CaptureVolumes()
        {
            string directory=Path.Combine(Application.dataPath,"../../TestResults");Directory.CreateDirectory(directory);
            yield return new WaitForSeconds(1);StartGame(false,false);smokeEnd=float.MaxValue;panel="capture";Lock(false);yield return new WaitForSeconds(.5f);toolRoot.gameObject.SetActive(false);
            view.transform.position=new Vector3(-16,23,14);view.transform.LookAt(new Vector3(-60,30,214));CaptureWorldFrame(Path.Combine(directory,"volume-mountains.png"));
            StopGame();yield return null;
            var game=VolumeFixture();var v=game.state.volume;
            for(int z=90;z<=102;z++)for(int y=0;y<=11;y++)for(int x=90;x<=100;x++)v.Set(VolumeWorld.Id(x,y,z),y>=10?new FrozenMass(0,1):new FrozenMass(1,0),false);
            RunFixture(game);yield return new WaitForSeconds(.5f);toolRoot.gameObject.SetActive(false);
            view.transform.position=new Vector3(8,8,5);view.transform.LookAt(new Vector3(-.5f,4,16));CaptureWorldFrame(Path.Combine(directory,"volume-tunnel-before.png"));
            float roof=v.Get(VolumeWorld.Id(95,9,96)).ice;Vector3 origin=new Vector3(-.5f,3.5f,9);
            for(int i=0;i<1000;i++){game.Player(0).meltedVolume+=v.Heat(origin,Vector3.forward,20,1.5f,game.tools[4].power*.1f,true);if(i%100==99){v.ProcessSupport();world.landscape.Sync(game.state,true);yield return null;}}
            world.landscape.Sync(game.state,true);CaptureWorldFrame(Path.Combine(directory,"volume-tunnel-after.png"));
            view.transform.position=new Vector3(-.5f,3.5f,12.5f);view.transform.LookAt(new Vector3(-.5f,3.5f,29));CaptureWorldFrame(Path.Combine(directory,"volume-tunnel-inside.png"));
            Debug.Log("VOLUME_TUNNEL roofBefore="+roof+" roofAfter="+v.Get(VolumeWorld.Id(95,9,96)).ice+" melted="+game.Player(0).meltedVolume);
            StopGame();yield return null;game=VolumeFixture();v=game.state.volume;
            for(int y=0;y<6;y++)v.Set(VolumeWorld.Id(94,y,96),new FrozenMass(1,0),false);
            for(int z=96;z<=99;z++)for(int y=6;y<=8;y++)for(int x=94;x<=102;x++)v.Set(VolumeWorld.Id(x,y,z),y==8?new FrozenMass(0,1):new FrozenMass(1,0),false);
            RunFixture(game);yield return new WaitForSeconds(.5f);toolRoot.gameObject.SetActive(false);view.transform.position=new Vector3(11,11,10);view.transform.LookAt(new Vector3(1,4,20));CaptureWorldFrame(Path.Combine(directory,"volume-supported.png"));
            for(int y=1;y<6;y++)game.Player(0).meltedVolume+=v.MeltCell(VolumeWorld.Id(94,y,96),100);
            double meltedBeforeFall=v.removedByRegion[0];v.ProcessSupport();world.landscape.Sync(game.state,true);var f=v.fragments.Count>0?v.fragments[0]:null;float initialY=f==null?0:f.position.y;
            CaptureWorldFrame(Path.Combine(directory,"volume-detached.png"));yield return new WaitForSeconds(2.5f);world.landscape.Sync(game.state,true);CaptureWorldFrame(Path.Combine(directory,"volume-fallen.png"));
            Debug.Log("VOLUME_FALL fragments="+v.fragments.Count+" startY="+initialY+" endY="+(f==null?0:f.position.y)+" detachReward="+(v.removedByRegion[0]-meltedBeforeFall));
            if(f!=null){float mass=f.Mass;int chosen=0;foreach(int id in f.cells.Keys)if(VolumeWorld.Grid(id).x>=100&&f.Get(id).ice>0)chosen=id;
                for(int i=0;i<70;i++){Vector3 target=f.ToWorld(VolumeWorld.Center(chosen)),direction=f.rotation*Vector3.forward;game.Player(0).meltedVolume+=v.Heat(target-direction*5,direction,12,1.3f,5,true);}
                world.landscape.Sync(game.state,true);CaptureWorldFrame(Path.Combine(directory,"volume-fragment-melted.png"));Debug.Log("VOLUME_FRAGMENT_MELT before="+mass+" after="+f.Mass+" cash="+game.Player(0).money);
            }
            Debug.Log("VOLUME_CAPTURE_SUCCESS");Application.Quit(0);
        }
        // Diagnostic only: use actual simulation masses and the normal runtime renderer.
        System.Collections.IEnumerator CaptureFrozenSurfaces()
        {
            string directory=Path.Combine(Application.dataPath,"../../TestResults/FrozenSurface");Directory.CreateDirectory(directory);
            yield return new WaitForSeconds(1);StartGame(false,false);smokeEnd=float.MaxValue;panel="capture";Lock(false);yield return new WaitForSeconds(.5f);toolRoot.gameObject.SetActive(false);
            var game=session.authority;var v=game.state.volume;Vector3 center=new Vector3(0,0,20);float oldHeight=v.SurfaceHeight(center.x,center.z);
            view.transform.position=new Vector3(5,oldHeight+3.2f,14);view.transform.LookAt(new Vector3(0,oldHeight-.3f,20));CaptureWorldFrame(Path.Combine(directory,"terrain-before.png"));
            float snowRemoved=0,iceBefore=0,iceAfter=0;
            for(int z=91;z<=105;z++)for(int x=89;x<=103;x++){
                Vector3 p=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(new Vector2(p.x-center.x,p.z-center.z).magnitude>4.3f)continue;
                for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(x,y,z);var m=v.Get(id);iceBefore+=m.ice;if(m.snow>0)snowRemoved+=v.MeltCell(id,m.snow*v.rules.snowResistance*v.rules.heatPerCubicMeter);iceAfter+=v.Get(id).ice;}
            }
            world.landscape.Sync(game.state,true);yield return null;CaptureWorldFrame(Path.Combine(directory,"terrain-close.png"));
            view.transform.position=new Vector3(4,oldHeight+1.7f,14);view.transform.LookAt(new Vector3(0,oldHeight-.35f,20));CaptureWorldFrame(Path.Combine(directory,"terrain-distance.png"));
            view.transform.position=new Vector3(-16,23,14);view.transform.LookAt(new Vector3(-60,30,214));CaptureWorldFrame(Path.Combine(directory,"mountains.png"));
            Debug.Log("FROZEN_SURFACE_REVEAL snowRemoved="+snowRemoved+" coreBefore="+iceBefore+" coreAfter="+iceAfter+" resistance="+v.rules.snowResistance+"/"+v.rules.iceResistance);
            StopGame();yield return null;game=VolumeFixture();v=game.state.volume;
            // A controlled cross-section plus tunnel: white cap and blue walls share lighting.
            for(int z=94;z<=106;z++)for(int x=88;x<=104;x++)for(int y=0;y<=8;y++)v.Set(VolumeWorld.Id(x,y,z),y>=7?new FrozenMass(0,1):new FrozenMass(1,0),false);
            for(int z=94;z<=106;z++)for(int x=94;x<=97;x++)for(int y=1;y<=4;y++)v.MeltCell(VolumeWorld.Id(x,y,z),100);
            RunFixture(game);yield return new WaitForSeconds(.4f);toolRoot.gameObject.SetActive(false);
            view.transform.position=new Vector3(12,10,5);view.transform.LookAt(new Vector3(0,5,20));CaptureWorldFrame(Path.Combine(directory,"layers-sun.png"));
            // Opposite side lies in the mass's own shadow; no light or environment is changed.
            view.transform.position=new Vector3(-11,8,34);view.transform.LookAt(new Vector3(0,5,22));CaptureWorldFrame(Path.Combine(directory,"layers-shadow.png"));
            view.transform.position=new Vector3(-.2f,2.8f,18);view.transform.LookAt(new Vector3(.6f,3.6f,23));CaptureWorldFrame(Path.Combine(directory,"cavity.png"));
            StopGame();yield return null;game=VolumeFixture();v=game.state.volume;
            for(int y=0;y<5;y++)v.Set(VolumeWorld.Id(94,y,97),new FrozenMass(1,0),false);
            for(int z=97;z<=101;z++)for(int x=92;x<=100;x++)for(int y=5;y<=8;y++)v.Set(VolumeWorld.Id(x,y,z),y==8?new FrozenMass(0,1):new FrozenMass(1,0),false);
            RunFixture(game);yield return new WaitForSeconds(.3f);toolRoot.gameObject.SetActive(false);
            for(int y=1;y<5;y++)v.MeltCell(VolumeWorld.Id(94,y,97),100);v.ProcessSupport();world.landscape.Sync(game.state,true);yield return new WaitForSeconds(2.5f);
            view.transform.position=new Vector3(9,6,10);view.transform.LookAt(new Vector3(0,2,21));CaptureWorldFrame(Path.Combine(directory,"fragment.png"));
            Debug.Log("FROZEN_SURFACE_CAPTURE_SUCCESS fragments="+v.fragments.Count);Application.Quit(0);
        }
        System.Collections.IEnumerator CaptureRoundedMelt()
        {
            string directory=Path.Combine(Application.dataPath,"../../TestResults/RoundedMelt");Directory.CreateDirectory(directory);
            yield return new WaitForSeconds(1);StartGame(false,false);smokeEnd=float.MaxValue;panel="capture";Lock(false);yield return null;toolRoot.gameObject.SetActive(false);
            var game=session.authority;var v=game.state.volume;
            Vector3 target=new Vector3(0,1.2f,7),origin=new Vector3(0,5,-1);Vector3 direction=(target-origin).normalized;
            view.transform.position=new Vector3(7,6,-1);view.transform.LookAt(new Vector3(0,1.1f,7));CaptureWorldFrame(Path.Combine(directory,"before.png"));
            for(int stage=0;stage<5;stage++){
                Vector3[] aims={new Vector3(0,1.2f,7),new Vector3(-2,1.2f,7),new Vector3(2,1.2f,7),new Vector3(0,1.2f,9),new Vector3(0,.4f,6)};
                direction=(aims[stage]-origin).normalized;
                for(int i=0;i<150;i++)game.Player(0).meltedVolume+=v.Heat(origin,direction,18,2.8f,game.tools[4].power*.1f,true);
                v.ProcessSupport();world.landscape.Sync(game.state,true);yield return null;CaptureWorldFrame(Path.Combine(directory,"melt-"+stage+".png"));
            }
            view.transform.position=new Vector3(3.5f,3.4f,2);view.transform.LookAt(new Vector3(0,.8f,8));CaptureWorldFrame(Path.Combine(directory,"close.png"));
            Debug.Log("ROUNDED_MELT_SUCCESS removed="+game.Player(0).meltedVolume+" fragments="+v.fragments.Count);Application.Quit(0);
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
            StopGame();ExpeditionState saved=null;
            if(resume){
                // An unreadable save must not turn into a new game: that would write over it.
                try{saved=SaveStore.Read(savePath);}catch(Exception e){Debug.LogException(e);}
                if(saved==null){Notify(Text("Não deu para abrir a partida salva. O arquivo não foi alterado.","Could not open the saved expedition. The file was not changed."));panel="main";return;}
            }
            session=new LanSession();var game=new Expedition(catalog==null?null:catalog.tools);
            if(saved!=null){game.state=saved;var owner=game.Player(0);game.state.players=owner==null?Array.Empty<Worker>():new[]{owner};}
            if(game.Player(0)==null)game.AddPlayer(0);
            // Let go of the new game before stopping: when the room cannot open (port in use), it must not be saved over the old one.
            try {session.Host(game,online);SetupWorld(game.state);panel="";Lock(true);} catch(Exception e) {Notify(e.Message);session.Dispose();StopGame();panel="main";}
        }
        void Join()
        {
            StopGame();session=new LanSession();try {session.Join(address);panel="";Lock(true);} catch(Exception e) {Notify(e.GetBaseException().Message);StopGame();panel="join";}
        }
        void SetupWorld(ExpeditionState state)
        {
            world=new GameObject("Aurora coast / generated beta").AddComponent<BetaWorld>();world.Generate(state);
            var p=new GameObject("Local worker");p.transform.SetParent(world.transform);p.transform.position=CentralLayout.Spawn;
            body=p.AddComponent<CharacterController>();body.height=1.8f;body.radius=.32f;body.center=Vector3.zero;body.stepOffset=.35f;body.slopeLimit=42;
            var c=new GameObject("First person view");c.transform.SetParent(p.transform,false);c.transform.localPosition=Vector3.up*.65f;view=c.AddComponent<Camera>();view.nearClipPlane=.07f;view.farClipPlane=420;view.fieldOfView=settings.fov;view.backgroundColor=new Color(.055f,.12f,.23f);view.clearFlags=CameraClearFlags.Skybox;c.AddComponent<AudioListener>();
            motor=c.AddComponent<AudioSource>();motor.loop=true;motor.clip=Tone(90,1,true);motor.Play();motor.volume=0;
            wind=c.AddComponent<AudioSource>();wind.loop=true;wind.clip=Tone(25,3,true);wind.volume=.08f*settings.ambient;wind.Play();
            stationAudio=StationAudioSettings.Load();audioReady=false;footstepSource=c.AddComponent<AudioSource>();
            feedback=c.AddComponent<AudioSource>();chime=Tone(660,.22f,false);step=Tone(60,.11f,true);
            footsteps=new AudioClip[3,3];for(int material=0;material<3;material++)for(int variant=0;variant<3;variant++)footsteps[material,variant]=ExpeditionAudio.Step((FootSurface)material,variant);
            var effect=new GameObject("Pooled melt vapor");effect.transform.SetParent(world.transform);steam=effect.AddComponent<ParticleSystem>();
            var main=steam.main;main.startLifetime=.8f;main.startSpeed=.65f;main.startSize=new ParticleSystem.MinMaxCurve(.06f,.22f);main.startColor=new Color(.86f,.94f,1,.28f);main.maxParticles=96;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=steam.emission;emission.rateOverTime=0;var shape=steam.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.14f;shape.angle=23;steam.transform.rotation=Quaternion.Euler(-90,0,0);
            var renderer=steam.GetComponent<ParticleSystemRenderer>();var vapor=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(vapor);
            var round=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);pixels[y*32+x]=new Color(1,1,1,a*a);}round.SetPixels(pixels);round.Apply();vapor.SetTexture("_BaseMap",round);renderer.sharedMaterial=vapor;
            if(Me!=null)body.transform.position=Me.position;
            thermalTuning=Resources.Load<CryosphereSettings>("Cryosphere");world.landscape.SetAuthority(session.IsHost);world.automation.authoritative=session.IsHost;if(session.IsHost){session.authority.HeatObstacle=VolumetricLandscape.ObstacleDistance;world.automation.Bind(session.authority.Automation);}ConfigureAutomation();
            nextSave=Time.unscaledTime+30;lastDiscoveries=Me?.discoveries??0;lastReports=Me?.reportsSent??0;wasUnlocked=state.secondRegion;ResetZones(state);
        }
        AudioClip Tone(float freq,float seconds,bool noise)
        {
            int count=(int)(22050*seconds);var data=new float[count];var rng=new System.Random((int)freq);float filtered=0;
            for(int i=0;i<count;i++) {float wave=Mathf.Sin(i*freq*Mathf.PI*2/22050);filtered=Mathf.Lerp(filtered,(float)rng.NextDouble()*2-1,.09f);data[i]=(noise?filtered*.6f+wave*.08f:wave*.3f)*(noise&&seconds>=1?1:1-i/(float)count);}
            var clip=AudioClip.Create("Original synthesized audio",count,1,22050,false);clip.SetData(data,0);return clip;
        }
        void Update()
        {
            if(settings.showFps)frameRate.Sample(Time.unscaledDeltaTime);
            if(session==null)return;
            if(session.IsHost)session.authority.InfiniteMoney=demoMode||(Application.isEditor?dinheiroInfinito:developmentFreeMoney);
            if(session.IsHost&&thermalTuning!=null&&session.snapshot.volume!=null){var source=thermalTuning.rules;var live=session.snapshot.volume.rules;if(Expedition.Finite(source.snowResistance)&&source.snowResistance>=.1f&&source.snowResistance<=100)live.snowResistance=source.snowResistance;if(Expedition.Finite(source.iceResistance)&&source.iceResistance>=.1f&&source.iceResistance<=400)live.iceResistance=source.iceResistance;if(Expedition.Finite(source.heatPerCubicMeter)&&source.heatPerCubicMeter>=.1f&&source.heatPerCubicMeter<=1000)live.heatPerCubicMeter=source.heatPerCubicMeter;}
            session.Pump(Time.unscaledTime);
            if(!session.IsConnected&&session.snapshot!=null) {panel="pause";Lock(false);}
            if(session.IsHost)using(GamePerformance.Simulation.Auto())session.authority.Tick(Time.deltaTime);
            if(session.snapshot==null)return;
            if(world==null)SetupWorld(session.snapshot);
            var me=Me;if(me==null) {Lock(false);return;}
            if(!exoSpectator){AutomationInput();UpdateAutomationMap();DemoInput();}
            if(smoke) {
                smokeMaxPlayers=Mathf.Max(smokeMaxPlayers,session.snapshot.players.Length);
                if(Time.realtimeSinceStartup>smokeEnd) {Debug.Log("SMOKE_RESULT maxPlayers="+smokeMaxPlayers+" local="+session.localId+" ice="+session.snapshot.ice.Length);Application.Quit(smokeMaxPlayers>=2?0:2);}
            }
            if(!exoSpectator&&!(smoke&&(panel=="capture"||automationDiagnostic))&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame) {if(panel=="automationmap")CloseAutomationMap();else if(AutomationBusy)CancelAutomationPlacement();else{panel=panel==""?"pause":"";Lock(panel=="");}}
            if(!exoSpectator&&!(smoke&&(panel=="capture"||automationDiagnostic))&&!AutomationBusy&&Keyboard.current!=null&&Keyboard.current.tabKey.wasPressedThisFrame) {panel=panel==""?"collection":"";Lock(panel=="");}
            bool active=panel==""&&!exoLiveRunning&&!exoSpectator;
            ExosuitInput(me,active&&OperatedCannon()==null);
            if(active&&OperatedCannon()==null&&body.enabled)Move(me);
            bool heat=(active&&!AutomationBusy&&Mouse.current!=null&&Mouse.current.leftButton.isPressed)||captureUsing;
            if(CannonInput(heat))heat=false;
            if(me.exosuit>0)heat=false;
            if(!exoLiveRunning&&OperatedCannon()==null&&Time.unscaledTime>=nextInput) {
                nextInput=Time.unscaledTime+.05f;
                session.Send(new Command {kind="input",position=body.transform.position,yaw=yaw,pitch=pitch,heat=heat,reload=Keyboard.current!=null&&Keyboard.current.rKey.isPressed,mode=exoWorkRequest,boost=exoThrustRequest});
                if(!session.IsHost&&Vector3.Distance(body.transform.position,me.position)>2)body.transform.position=me.position;
            }
            if(active&&Keyboard.current!=null&&OperatedCannon()==null) {
                if(!AutomationBusy&&Keyboard.current.eKey.wasPressedThisFrame) {var station=CentralLayout.Nearby(body.transform.position);if(station!=CentralStation.None){panel=PanelFor(station);PlayClick();Lock(false);}else OpenAutomationAtAim();}
                for(int i=0;i<5;i++)if(Keyboard.current[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){if(me.exosuit>0)session.Send(new Command{kind="exo/equip",value=0});session.Send(new Command{kind="equip",value=i});}
            }
            if(displayedTool!=me.tool)BuildTool(me.tool);
            wind.volume=.1f*settings.ambient;
            var spec=(catalog==null?fallbackTools:catalog.tools)[me.tool];Vector3 meltPoint=Vector3.zero;
            float viewRange=me.exosuit>0?ExosuitRules.Spec(me.exosuit).range:spec.range;
            bool aimed=IceLandscape.Trace(session.snapshot,view.transform.position,view.transform.forward,viewRange,out meltPoint);
            aimedCell=aimed?IceLandscape.CellAt(meltPoint.x,meltPoint.z):-1;aimedRemaining=aimedCell>=0?IceLandscape.Fraction(session.snapshot.surface,meltPoint.x,meltPoint.z):0;aimedGround=aimedCell>=0&&aimedRemaining==0;
            bool reloading=Keyboard.current!=null&&Keyboard.current.rKey.isPressed;
            bool melting=heat&&!reloading&&me.energy>0&&aimed&&(session.snapshot.volume!=null||IceLandscape.MeltableAt(session.snapshot,meltPoint.x,meltPoint.z));
            if(melting) {steam.transform.position=meltPoint;if(session.snapshot.volume!=null){var m=session.snapshot.volume.SampleMass(meltPoint);var vaporMain=steam.main;vaporMain.startColor=m.snow>m.ice?new Color(.93f,.96f,1,.35f):new Color(.38f,.7f,.84f,.26f);}steam.Emit(2);}
            world.landscape.SetHeat(meltPoint,ToolRules.Radius(spec,me.Level(2)),melting);
            bool useTool=heat&&!reloading&&me.energy>0&&!CentralLayout.Contains(body.transform.position);
            rig?.Animate(useTool,reloading,new Vector2(body.velocity.x,body.velocity.z).magnitude/8,spec.range,ToolRules.Radius(spec,me.Level(2)),aimed?meltPoint:view.transform.position+view.transform.forward*spec.range,settings.effects);
            UpdateExosuitVisual(me,aimed?meltPoint:view.transform.position+view.transform.forward*viewRange);
            world.automation.SetEffects(settings.effects,view);world.central.SetEffects(settings.effects);world.central.AnimateDoor(body.transform.position);world.central.BindDisplays(session.snapshot,session.localId);
            InteractionFeedback(me);
            world.landscape.SetViewer(view.transform.position);using(GamePerformance.World.Auto())world.Sync(session.snapshot,session.localId);
            if(me.discoveries!=lastDiscoveries) {lastDiscoveries=me.discoveries;Notify(Text("Objeto recuperado! O valor entra no próximo relatório.","Object recovered! Its value is added to your next report."));feedback.PlayOneShot(chime,settings.effects*(stationAudio==null?.2f:stationAudio.confirmationVolume));}
            UpdateZones();UpdateTutorial(me);
            if(!wasUnlocked&&session.snapshot.secondRegion) {wasUnlocked=true;Notify(Text("ESTAÇÃO 02 DESBLOQUEADA · bônus no relatório","STATION 02 UNLOCKED · bonus added to report"));feedback.PlayOneShot(chime,settings.effects*(stationAudio==null?.2f:stationAudio.confirmationVolume));}
            if(me.reportsSent!=lastReports){lastReports=me.reportsSent;Notify(Text("RELATÓRIO RECEBIDO · chefe transferiu $ ","REPORT RECEIVED · command transferred $ ")+me.lastPayment);feedback.PlayOneShot(chime,settings.effects*(stationAudio==null?.2f:stationAudio.confirmationVolume));}
            if(Time.unscaledTime>nextSave&&session.IsHost&&!smoke) {Save();nextSave=Time.unscaledTime+30;}
        }
        void Move(Worker me)
        {
            var k=Keyboard.current;var m=Mouse.current;if(k==null||m==null)return;
            var delta=m.delta.ReadValue()*settings.sensitivity;yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-85,85);
            body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            Vector3 axis=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
            if(me.exosuit==0){if(body.isGrounded) {vertical=-2;if(k.spaceKey.wasPressedThisFrame)vertical=6;}vertical=Mathf.Max(-10,vertical-18*Time.deltaTime);}
            var motion=body.transform.TransformDirection(axis)*(k.leftShiftKey.isPressed?8:4.5f);motion.y=vertical;
            if(me.exosuit>0)motion=ExosuitMotion(me,body.transform.TransformDirection(axis),k.leftShiftKey.isPressed,k.spaceKey.wasPressedThisFrame,exoThrustRequest,body.isGrounded,Time.deltaTime,ref vertical);
            body.Move(motion*Time.deltaTime);
            if(axis.sqrMagnitude>.1f&&body.isGrounded&&new Vector2(body.velocity.x,body.velocity.z).sqrMagnitude>.2f&&Time.time>stepAt&&StationSounds.TrySurface(session.snapshot,body.transform.position,out var surface)) {
                float variation=((stepSequence*17)%7-3)/50f;
                footstepSource.pitch=surface==FootSurface.Metal?.98f+variation:.97f+(stepSequence%3)*.03f;float gain=(stationAudio==null?.3f:stationAudio.footstepsVolume)*(surface==FootSurface.Metal?(stationAudio==null?.4f:stationAudio.interiorFootstepsMultiplier):1);
                footstepSource.PlayOneShot(footsteps[(int)surface,stepSequence++%3],gain*(surface==FootSurface.Metal?1+variation:1)*settings.effects);stepAt=Time.time+(k.leftShiftKey.isPressed?.3f:.46f);
            }
        }
        void BuildTool(int index)
        {
            if(displayedTool>=0&&Me!=null&&Me.owned==audioOwned)feedback.PlayOneShot(StationSounds.Latch,.18f*settings.effects);
            displayedTool=index;
            if(rig==null){var g=new GameObject("Equipment rig");g.transform.SetParent(view.transform,false);rig=g.AddComponent<EquipmentRig>();toolRoot=g.transform;}
            rig.Configure(world,index,motor);
        }
        void PlayClick(){if(feedback!=null)feedback.PlayOneShot(StationSounds.Click,(stationAudio==null?.12f:stationAudio.clickVolume)*settings.effects);}
        void InteractionFeedback(Worker w)
        {
            int levels=0;foreach(int level in w.upgrades)levels+=level;
            if(audioReady){
                bool changed=w.owned!=audioOwned||levels!=audioUpgrades;
                if(changed)feedback.PlayOneShot(StationSounds.Confirm,(stationAudio==null?.2f:stationAudio.confirmationVolume)*settings.effects);
            }
            audioReady=true;audioOwned=w.owned;audioUpgrades=levels;
        }
        void Notify(string message) {notice=message;notifyUntil=Time.unscaledTime+6;}
        void Lock(bool value) {if(exoSpectator)value=false;Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
        void Save()
        {
            try {if(!demoMode&&session?.IsHost==true)SaveStore.Write(savePath,session.authority.state);} catch(Exception e) {Notify("Save: "+e.Message);Debug.LogException(e);}
        }
        void StopGame() {pilotVehicle=0;ReleaseAutomationMap();CancelAutomationPlacement();if(session!=null) {if(!smoke)Save();session.Dispose();session=null;}if(world!=null)Destroy(world.gameObject);world=null;body=null;rig=null;toolRoot=null;displayedTool=-1;demoMode=false;menuRead=false;ResetTutorial();Lock(false);}
        static string PanelFor(CentralStation s)=>s==CentralStation.Shop?"shop":"report";
        void OnApplicationQuit() {if(!smoke)Save();session?.Dispose();}
        void OnDestroy() {ReleaseAutomationMap();session?.Dispose();Lock(false);}
        void ApplySettings()
        {
            AudioListener.volume=settings.master;QualitySettings.SetQualityLevel(Mathf.Min(settings.quality,QualitySettings.names.Length-1));RenderQuality.Apply(settings.quality);QualitySettings.vSyncCount=settings.vsync?1:0;Application.targetFrameRate=settings.fps<=0?-1:settings.fps;
            QualitySettings.shadowDistance=settings.quality==0?0:30+settings.quality*20;Screen.fullScreen=settings.fullscreen;if(view!=null)view.fieldOfView=settings.fov;
        }
        void Styles()
        {
            if(pixel!=null)return;pixel=Texture2D.whiteTexture;
            bodyStyle=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true,normal={textColor=new Color(.82f,.91f,.96f)}};
            small=new GUIStyle(bodyStyle){fontSize=13};heading=new GUIStyle(bodyStyle){fontSize=26,fontStyle=FontStyle.Bold};title=new GUIStyle(heading){fontSize=58};demoHeading=new GUIStyle(heading){fontSize=22};
            button=new GUIStyle(GUI.skin.button){fontSize=17,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(18,12,7,7)};
        }
        void Box(Rect r,Color color) {GUI.color=color;GUI.DrawTexture(r,pixel);GUI.color=Color.white;}
        void Label(float x,float y,float w,string text,GUIStyle style=null) {GUI.Label(new Rect(x,y,w,style==title?160:style==heading?65:300),text,style??bodyStyle);}
        bool Button(float x,float y,float w,string text) {bool pressed=GUI.Button(new Rect(x,y,w,39),text,button)&&!exoSpectator;if(pressed)PlayClick();return pressed;}
        void Bar(float x,float y,float w,float value,Color color) {Box(new Rect(x,y,w,5),new Color(.12f,.23f,.3f));Box(new Rect(x,y,w*Mathf.Clamp01(value),5),color);}
        void OnGUI()
        {
            if(automationDiagnostic&&panel=="capture")return;
            Styles();GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
            if(exoSpectator){DrawExosuitSpectator();return;}
            if(panel=="automationmap"){DrawAutomationMap();return;}
            Color orange=new Color(1,.4f,.15f),aqua=new Color(.27f,.9f,.89f);
            if(exoTestStatus!=null){Box(new Rect(400,24,490,110),new Color(.025f,.065f,.1f,.96f));GUI.Label(new Rect(414,34,460,92),exoTestStatus,small);}
            if(session==null) {
                Box(new Rect(0,0,1280,720),new Color(.035f,.075f,.12f));
                for(int i=0;i<16;i++)Box(new Rect(780+i*26,230+Mathf.Sin(i*.5f)*90,18,490),new Color(.07f+i*.002f,.19f+i*.004f,.27f+i*.006f));
                Label(68,48,650,"OPERAÇÃO DEGELO  /  2087",small);Label(64,125,800,"MELT\nANTARCTICA",title);
                Label(69,282,590,Text("O fim do mundo começa com um secador.","The end of the world starts with a hair dryer."));
                Label(70,666,1000,Text("BETA DE DESENVOLVIMENTO  •  1–4 OPERADORES  •  FICÇÃO CLIMÁTICA","DEVELOPMENT BETA  •  1–4 WORKERS  •  CLIMATE FICTION"),small);
            }
            var me=Me;
            if(me!=null) {
                Box(new Rect(24,24,360,160),new Color(.025f,.065f,.1f,.92f));Label(42,34,330,"OPERAÇÃO DEGELO",small);Label(42,58,330,(session.snapshot.infiniteMoney?"∞  ":"$ ")+me.money,heading);
                var tools=catalog==null?fallbackTools:catalog.tools;
                var aircraft=OperatedCannon();Label(42,100,310,aircraft!=null?session.snapshot.automation.rules.specs[(int)aircraft.kind].title:me.exosuit>0?ExosuitRules.Spec(me.exosuit).name:(settings.english?tools[me.tool].en:tools[me.tool].pt));Bar(42,140,300,aircraft!=null?aircraft.battery/session.snapshot.automation.rules.specs[(int)aircraft.kind].battery:me.exosuit>0?me.exoEnergy/ExosuitRules.Spec(me.exosuit).capacity:me.energy/ToolRules.Capacity(me.Level(4)),aqua);
                if(aircraft!=null)GUI.Label(new Rect(42,123,320,18),aircraft.battery.ToString("F2")+" kWh · "+aircraft.driveVelocity.magnitude.ToString("F1")+" m/s · "+aircraft.position.y.ToString("F1")+" m",small);
                if(me.exosuit>0)GUI.Label(new Rect(42,123,320,18),Text("Bateria ","Battery ")+me.exoEnergy.ToString("F0")+" / "+ExosuitRules.Spec(me.exosuit).capacity+Text(" · fogo duplo"," · dual palm fire"),small);
                Label(42,155,330,(me.meltedVolume-me.reportedVolume).ToString("F2")+Text(" m³ derretidos · a receber: $ "," m³ melted · to be paid: $ ")+me.ReportValue,small);
                if(panel==""){DrawMinimap(me);DrawTutorial(me);}else MapArt();
                if(panel=="") {
                    Box(new Rect(638,352,4,16),Color.white);Box(new Rect(632,358,16,4),Color.white);
                    if(aimedCell>=0&&aimedGround)Label(520,397,260,Text("ÁREA LIMPA · terreno exposto","CLEARED · exposed ground"),small);
                    Label(30,664,1200,me.exosuit>0?Text("EXO · segure o mouse: fogo nas duas mãos · segure Espaço: propulsores · R recarregar · 6/7 trocar · X guardar","EXO · hold mouse: fire from both hands · hold Space: thrust · R recharge · 6/7 switch · X store"):Text("WASD mover · Shift correr · Espaço pular · Mouse aquecer · R recarregar · 1–5 ferramentas · Tab coleção · Esc menu","WASD move · Shift sprint · Space jump · Mouse heat · R recharge · 1–5 tools · Tab collection · Esc menu"),small);
                    var near=CentralLayout.Nearby(body.transform.position);if(near!=CentralStation.None)Label(350,550,800,"[E]  "+CentralLayout.Title(near,settings.english),heading);
                }
                int row=0;foreach(var w in session.snapshot.players)if(w.id!=session.localId){GUI.color=CrewColor(w.id);GUI.DrawTexture(new Rect(33,187+row*28,11,11),mapCircle);GUI.color=Color.white;Label(50,180+row++*28,312,Text("Operador ","Worker ")+(w.id+1),small);}
            }
            if(panel=="main") {
                Box(new Rect(470,355,385,185),new Color(.05f,.14f,.19f,1));
                GUI.Label(new Rect(490,369,345,58),Text("MUNDO DE\nDEMONSTRAÇÃO","DEMO WORLD"),demoHeading);
                GUI.Label(new Rect(490,433,345,36),Text("Todas as maquinas e robos ja montados. Sua partida normal fica intacta.","All machines and robots prebuilt. Your normal save stays untouched."),small);
                if(Button(490,481,345,Text("Entrar na demonstracao","Enter demonstration")))StartAutomationDemo();
                DrawMainMenu();
            }
            else if(panel!="") {
                Box(new Rect(390,90,830,(panel=="automation"||panel=="autoshop")?620:550),new Color(.025f,.055f,.085f,.98f));
                if(Button(1110,102,90,"×")) {panel=session==null?"main":"";Lock(session!=null);}
                if(panel=="join") {
                    Label(420,135,650,Text("CONEXÃO DIRETA / LAN","DIRECT CONNECTION / LAN"),heading);Label(420,210,680,Text("Endereço IP do host · porta TCP 28787 · até 4 jogadores","Host IP address · TCP port 28787 · up to 4 players"));address=GUI.TextField(new Rect(420,270,500,40),address,64);
                    if(Button(420,330,500,Text("Conectar","Connect")))Join();
                    Label(420,400,680,Text("Para internet, a rede deve permitir acesso ao host. Relay e convites Steam ainda não estão integrados.","Internet play requires network reachability to the host. Relay and Steam invites are pending."));
                }
                if(panel=="pause") {
                    Label(420,130,650,Text("EXPEDIÇÃO EM ANDAMENTO","EXPEDITION IN PROGRESS"),heading);
                    Label(420,190,650,session.status+"\n"+Text("O mundo continua ativo durante os menus.","The world remains active while menus are open."));
                    if(demoMode){Label(420,275,500,Text("Demonstracao temporaria; nao altera o seu save.","Temporary demo; your save is unchanged."),small);}else if(Button(420,275,500,Text("Salvar expedição (host)","Save expedition (host)"))) {Save();Notify(Text("Salvamento solicitado ao host local.","Local host save requested."));}
                    if(Button(420,325,500,Text("Configurações","Settings")))panel="settings";
                    if(Button(420,375,500,Text("Voltar ao menu principal","Return to main menu"))) {StopGame();panel="main";}
                }
                if(panel=="shop"||panel=="collection"||panel=="report"){DrawTerminals();DrawTutorialButton(me);}
                if(panel=="settings")DrawSettings();
                if(panel=="newgame")DrawNewGame();
                if(panel=="oldgames")DrawOldGames();if(panel=="deletegame")DrawDeleteGame();
                if(panel=="exosuits")DrawExosuitShop();
                if(panel=="automation"||panel=="autoshop")DrawAutomationPanel();
                if(panel=="credits") {Label(420,145,650,"MELT ANTARCTICA",heading);Label(420,220,690,Text("Mundo, modelos, materiais e áudio originais gerados proceduralmente.\n\nUnity · Universal Render Pipeline · Input System\n\n2087. Um mistério glacial. Um orçamento ridículo.\nUma equipe com secadores.\n\nEsta aventura é ficção, sem pretensão científica.","Original procedural world, models, materials and audio.\n\nUnity · Universal Render Pipeline · Input System\n\n2087. A glacial mystery. A ridiculous budget.\nOne team with hair dryers.\n\nThis adventure is fiction, not climate science."));}
            }
            if(panel=="")DrawZoneToast();DrawAutomationOverlay();DrawDemoStatus();if(Time.unscaledTime<notifyUntil) {Box(new Rect(340,15,600,60),new Color(.08f,.28f,.31f,.98f));Label(355,28,570,notice);}
            if(settings.showFps){float fpsY=me!=null&&panel==""?362:24;Box(new Rect(1008,fpsY,248,31),new Color(.025f,.065f,.1f,.9f));GUI.Label(new Rect(1018,fpsY+5,220,25),frameRate.Text,small);}
        }
        float Progress(int region) {if(session.snapshot.volume!=null)return session.snapshot.volume.Progress(region);float total=0,left=0;foreach(var c in session.snapshot.ice)if(c.region==region) {float v=IceLandscape.Volume(c);total+=v;left+=v*c.remaining;}return total>0?1-left/total:0;}
        // One equipment computer, three menus: hand tools, exosuits and machines.
        void EquipmentTabs()
        {
            string[] panels={"shop","exosuits","autoshop"};
            string[] names=settings.english?new[]{"Tools","Exosuits","Machines"}:new[]{"Ferramentas","Exoesqueletos","Máquinas"};
            for(int i=0;i<3;i++){
                if(Button(420+i*250,160,240,names[i])&&panel!=panels[i])panel=panels[i];
                if(panel==panels[i])Box(new Rect(420+i*250,200,240,3),new Color(1,.4f,.15f));
            }
        }
        string Number(float value)=>ToolRules.Number(value,settings.english);
        // Strength on the one heat scale shared by tools, suits and machines, next to the strongest of the same list.
        void ForceBar(float x,float y,float force,float strongest,float width,float gap)
        {
            Label(x,y,gap,Text("Força ","Power ")+Number(force),small);
            Bar(x+gap,y+7,width,strongest>0?Mathf.Max(.015f,force/strongest):0,new Color(1,.4f,.15f));
        }
        string ToolDescription(int index){
            switch(index){
                case 0:return Text("Derrete pequenas áreas de neve e gelo.","Melts small areas of snow and ice.");
                case 1:return Text("Limpa superfícies mais rápido que o secador inicial.","Clears surfaces faster than the starter dryer.");
                case 2:return Text("Sopra calor em uma área maior.","Blows heat over a wider area.");
                case 3:return Text("Concentra calor para derreter gelo resistente.","Focuses heat to melt dense ice.");
                case 4:return Text("Derrete grandes volumes de neve e gelo.","Melts large volumes of snow and ice.");
                default:return "";
            }
        }
        void DrawTerminals()
        {
            var w=Me;if(w==null)return;
            var tools=catalog==null?fallbackTools:catalog.tools;
            if(panel=="shop") {
                bool here=CentralLayout.CanUse(body.transform.position,CentralStation.Shop);
                Label(420,115,650,CentralLayout.Title(CentralStation.Shop,settings.english),heading);EquipmentTabs();
                float strongest=0;for(int i=0;i<tools.Length;i++)strongest=Mathf.Max(strongest,ToolRules.Power(tools[i],w.Level(i,0)));
                for(int i=0;i<tools.Length;i++) {
                    var t=tools[i];int y=226+i*82;bool owned=(w.owned&(1<<i))!=0;
                    GUI.Label(new Rect(420,y,235,23),settings.english?t.en:t.pt,bodyStyle);
                    GUI.Label(new Rect(420,y+23,235,36),ToolDescription(i),small);
                    ForceBar(420,y+59,ToolRules.Power(t,w.Level(i,0)),strongest,80,95);Label(604,y+59,56,Number(t.range)+" m",small);
                    GUI.enabled=owned||here;if(Button(660,y,130,owned?w.tool==i?Text("Em uso","In use"):Text("Equipar","Equip"):"$ "+t.price))session.Send(new Command{kind=owned?"equip":"buy",value=i});GUI.enabled=true;
                }
                Box(new Rect(808,226,2,403),new Color(.12f,.23f,.3f));
                string[] labels={Text("Potência","Power"),Text("Bateria","Battery"),Text("Raio","Radius")};
                string[] effects={Text("Derrete o dobro","Melts twice as much"),Text("Dura o dobro e enche no mesmo tempo","Lasts twice as long, same refill time"),Text("Derrete uma área maior de cada vez","Melts a wider area at a time")};
                Label(830,226,340,Text("Melhorar: ","Upgrade: ")+(settings.english?tools[w.tool].en:tools[w.tool].pt));
                for(int i=0;i<ToolRules.Upgrades.Length;i++){
                    int category=ToolRules.Upgrades[i],y=270+i*100;bool bought=w.Level(category)>=ToolRules.MaxLevel;
                    Label(830,y,205,labels[i]);Label(830,y+24,205,ToolRules.UpgradeText(tools[w.tool],w,category,settings.english));GUI.Label(new Rect(830,y+50,205,36),effects[i],small);
                    GUI.enabled=here&&!bought;if(Button(1040,y+4,130,bought?Text("Comprado","Bought"):"$ "+Expedition.UpgradePrice(w,category)))session.Send(new Command{kind="upgrade",value=category});GUI.enabled=true;
                }
                if(!here)Label(420,598,740,Text("Para comprar ou melhorar, use o computador de equipamentos na base.","To buy or upgrade, use the equipment computer at base."),small);
            }
            if(panel=="collection") {
                Label(420,115,650,Text("COLEÇÃO","COLLECTION"),heading);
                string[] names=settings.english?new[]{"Tin / common","Expedition watch / uncommon","Probe / rare","Old rover / epic","Fossil / legendary","Anomaly fragment / mythic"}:new[]{"Lata / comum","Relógio de expedição / incomum","Sonda / raro","Veículo antigo / épico","Fóssil / lendário","Fragmento anômalo / mítico"};
                for(int i=1;i<=6;i++)Label(420,220+(i-1)*44,680,((w.discoveries&(1<<i))!=0?"✓ ":"? ")+names[i-1]);
            }
            if(panel=="report") {
                bool here=CentralLayout.CanUse(body.transform.position,CentralStation.Reports);
                Label(420,115,650,CentralLayout.Title(CentralStation.Reports,settings.english),heading);
                Label(420,200,700,Text("Derretido desde o último relatório: ","Melted since the last report: ")+(w.meltedVolume-w.reportedVolume).ToString("F2")+" m³");
                if(w.cargo>0)Label(420,235,700,Text("Objetos recuperados: $ ","Recovered objects: $ ")+w.cargo);
                if(w.pendingBonus>0)Label(420,270,700,Text("Bônus de missão: $ ","Mission bonus: $ ")+w.pendingBonus);
                Label(420,320,700,Text("A receber: $ ","To be paid: $ ")+w.ReportValue,heading);
                GUI.enabled=here&&w.ReportValue>0;if(Button(420,390,700,Text("Enviar relatório e receber","Send report and get paid")))session.Send(new Command{kind="report"});GUI.enabled=true;
                Label(420,455,700,w.reportsSent==0?Text("Chefia: me avisem quando houver chão onde antes só havia gelo.","Command: report back when there is ground where ice used to be."):Text("Último relatório: $ ","Last report: $ ")+w.lastPayment,small);
            }
        }
        void DrawSettings()
        {
            Label(420,150,650,Text("CONFIGURAÇÕES","SETTINGS"),heading);
            settings.english=GUI.Toggle(new Rect(420,205,280,28),settings.english,"English / Português brasileiro");
            Slider(240,Text("Sensibilidade","Sensitivity"),ref settings.sensitivity,.03f,.35f);Slider(280,"FOV",ref settings.fov,60,105);
            Slider(320,Text("Volume geral","Master volume"),ref settings.master,0,1);Slider(360,Text("Efeitos","Effects"),ref settings.effects,0,1);Slider(400,Text("Ambiente","Ambient"),ref settings.ambient,0,1);
            bool tips=GUI.Toggle(new Rect(420,530,600,24),settings.tutorial!=Tutorial.Off,Text("Tutorial em cada partida nova","Tutorial in every new expedition"));if(tips!=(settings.tutorial!=Tutorial.Off))settings.tutorial=tips?Tutorial.On:Tutorial.Off;
            if(Button(420,450,330,Text("Qualidade: ","Quality: ")+new[]{"Low","Medium","High","Ultra"}[settings.quality]))settings.quality=(settings.quality+1)%4;
            if(Button(770,450,330,Text("Limite de FPS: ","FPS limit: ")+(settings.fps<=0?Text("sem limite","unlimited"):settings.fps.ToString())))settings.fps=settings.fps<=0?30:settings.fps==30?60:settings.fps==60?120:settings.fps==120?144:settings.fps==144?240:0;
            settings.minimapFixed=GUI.Toggle(new Rect(740,205,400,28),settings.minimapFixed,Text("Minimapa fixo (norte sempre em cima)","Fixed minimap (north always up)"));
            settings.fullscreen=GUI.Toggle(new Rect(420,505,230,30),settings.fullscreen,Text("Tela cheia","Fullscreen"));settings.vsync=GUI.Toggle(new Rect(700,505,230,30),settings.vsync,"VSync");
            bool show=GUI.Toggle(new Rect(950,505,260,30),settings.showFps,Text("Mostrar FPS","Show FPS"));if(show!=settings.showFps){settings.showFps=show;frameRate.Reset();}
            if(Button(420,555,680,Text("Aplicar e salvar","Apply and save"))) {ApplySettings();try {WriteSettings();Notify(Text("Configurações salvas.","Settings saved."));}catch(Exception e){Notify(e.Message);}}
        }
        void Slider(int y,string label,ref float value,float min,float max) {Label(420,y,300,label);value=GUI.HorizontalSlider(new Rect(740,y+8,350,20),value,min,max);}
    }
}
