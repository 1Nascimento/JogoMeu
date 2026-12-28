using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class MeltSoundTests
    {
        static readonly string[] Loops={"Tool_Air_Low_Loop","Tool_Air_High_Loop","Ice_Fizz_Loop"};
        static AudioClip Clip(string name)=>Resources.Load<AudioClip>("MeltSound/"+name);
        readonly List<GameObject> made=new List<GameObject>();
        T Make<T>()where T:Component{var g=new GameObject("Sound test "+typeof(T).Name);made.Add(g);return g.AddComponent<T>();}
        // Stepped by hand: its own per-frame update is off.
        MeltSounds Sounds(){var s=Make<MeltSounds>();s.enabled=false;s.Listen(Vector3.zero,.8f);return s;}
        // Simulated time runs faster than the clips, so let every short sound finish at once.
        static void Finish(MeltSounds s){foreach(var a in s.GetComponentsInChildren<AudioSource>())if(!a.loop)a.Stop();}
        static int Playing(MeltSounds s,string name){int n=0;foreach(var a in s.GetComponentsInChildren<AudioSource>())if(a.name==name&&a.isPlaying)n++;return n;}

        [Test]public void EveryClipLoadsReadyToPlay()
        {
            var names=new List<string>(Loops){"Zone_Clear_Plim"};for(int i=1;i<=12;i++)names.Add("Ice_Drop_"+i.ToString("D2"));for(int i=1;i<=8;i++)names.Add("Ice_Tick_"+i.ToString("D2"));for(int i=1;i<=3;i++){names.Add("Ice_Crack_0"+i);names.Add("Snow_Fall_0"+i);}
            Assert.AreEqual(30,names.Count);foreach(string name in names){var clip=Clip(name);Assert.IsNotNull(clip,name);Assert.AreEqual(48000,clip.frequency,name);Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType,name);Assert.AreEqual(AudioDataLoadState.Loaded,clip.loadState,name);}
        }
        [Test]public void LoopsJoinWithoutAJump()
        {
            foreach(string name in Loops){var clip=Clip(name);Assert.AreEqual(8,clip.length,.001f,name);var data=new float[clip.samples*clip.channels];Assert.IsTrue(clip.GetData(data,0));
                float step=0;for(int i=clip.channels;i<data.Length;i++)step=Mathf.Max(step,Mathf.Abs(data[i]-data[i-clip.channels]));
                for(int c=0;c<clip.channels;c++)Assert.LessOrEqual(Mathf.Abs(data[c]-data[data.Length-clip.channels+c]),step,name);}
        }
        [Test]public void ToolAirOpensAndClosesInLayersWithoutJumps()
        {
            var air=ToolAir.For(Make<AudioSource>());air.enabled=false;const float dt=.01f;float last=0,lastHigh=0,biggest=0;
            void Run(float seconds,bool use,float strength){for(int i=0;i<Mathf.RoundToInt(seconds/dt);i++){air.Drive(use,strength,1);air.Step(dt);biggest=Mathf.Max(biggest,Mathf.Max(Mathf.Abs(air.Low.volume-last),Mathf.Abs(air.High.volume-lastHigh)));last=air.Low.volume;lastHigh=air.High.volume;}}
            Assert.IsTrue(air.Low.loop);Assert.IsTrue(air.High.loop);Assert.AreEqual("Tool_Air_Low_Loop",air.Low.clip.name);Assert.AreEqual("Tool_Air_High_Loop",air.High.clip.name);
            Run(.92f,true,0);float full=air.Low.volume,part=air.High.volume;Assert.AreEqual(ToolAir.Level*.8f,full,.001f);Assert.Less(part,ToolAir.Level*.8f);
            Run(.8f,true,0);Assert.AreEqual(ToolAir.Level,air.High.volume,.001f);Assert.AreEqual(1,air.Low.pitch,.001f);
            // Swapping to the strongest tool glides: deeper, fuller, never restarted.
            Run(1,true,1);Assert.AreEqual(ToolAir.StrongestPitch,air.Low.pitch,.001f);Assert.Greater(air.Low.volume,full);
            Run(.62f,false,1);Assert.AreEqual(0,air.High.volume,.0001f);Assert.Greater(air.Low.volume,0);
            Run(.52f,false,1);Assert.IsTrue(air.Silent);Assert.AreEqual(0,air.Low.volume);Assert.IsFalse(air.Low.isPlaying);
            Assert.Less(biggest,.03f,"No volume step large enough to click");
            // Nobody holding the tool counts as letting go.
            Run(1,true,0);for(int i=0;i<120;i++)air.Step(dt);Assert.IsTrue(air.Silent);
        }
        [Test]public void DropsAndTicksOnlyPlayWhileHeatTouchesIce()
        {
            var s=Sounds();for(int i=0;i<500;i++){s.Heat(0,false,Vector3.zero);s.Step(.01f);}Assert.AreEqual(0,s.DropsPlayed);Assert.AreEqual(0,s.TicksPlayed);Assert.AreEqual(0,Playing(s,"Ice fizz"));
            float clock=0,lastAt=-1,shortest=9;int seen=0;var round=new HashSet<AudioClip>();
            for(int i=0;i<12000;i++){s.Heat(0,true,Vector3.forward*4);s.Step(.01f);clock+=.01f;if(s.DropsPlayed>seen){seen=s.DropsPlayed;if(lastAt>=0)shortest=Mathf.Min(shortest,clock-lastAt);lastAt=clock;Assert.IsTrue(round.Add(s.LastDrop),"A drop came back before the others had played");if(round.Count==12)round.Clear();}Finish(s);}
            Assert.AreEqual(3.5f,s.DropsPlayed/120f,.6f);Assert.AreEqual(5,s.TicksPlayed/120f,.8f);Assert.GreaterOrEqual(shortest,.0799f);Assert.IsTrue(System.Array.Exists(s.GetComponentsInChildren<AudioSource>(),a=>a.name=="Ice fizz"&&a.loop));
            // Released: a few last drops for a little over a second, no more ticks, then silence.
            int ticks=s.TicksPlayed,tail=0;for(int round2=0;round2<30;round2++){for(int i=0;i<50;i++){s.Heat(0,true,Vector3.zero);s.Step(.01f);Finish(s);}int before=s.DropsPlayed;ticks=s.TicksPlayed;for(int i=0;i<130;i++){s.Step(.01f);Finish(s);}tail+=s.DropsPlayed-before;int ended=s.DropsPlayed;for(int i=0;i<300;i++){s.Step(.01f);Finish(s);}Assert.AreEqual(ended,s.DropsPlayed);Assert.AreEqual(ticks,s.TicksPlayed);}
            Assert.Greater(tail,30);Assert.AreEqual(0,Playing(s,"Ice fizz"));
        }
        [Test]public void ACollapseKeepsItsDistanceAndLowersTheAir()
        {
            var s=Sounds();Assert.IsFalse(s.Collapse(Vector3.up*5,Vector3.zero,VolumeWorld.BigPiece-1),"Small pieces stay quiet");Assert.IsFalse(s.Collapse(Vector3.right*(MeltSounds.CollapseReach+5),Vector3.zero,50),"Too far to hear");
            Assert.IsTrue(s.Collapse(Vector3.up*5,Vector3.zero,50));for(float t=0;t<MeltSounds.CollapseInterval-.1f;t+=.05f){Assert.IsFalse(s.Collapse(Vector3.up*5,Vector3.zero,50));s.Step(.05f);if(t>.4f&&t<.6f)Assert.AreEqual(MeltSounds.DuckLevel,MeltSounds.Duck,.01f);}
            s.Step(.2f);Assert.AreEqual(1,MeltSounds.Duck,.01f);Finish(s);Assert.IsTrue(s.Collapse(Vector3.up*5,Vector3.zero,50));Assert.AreEqual(2,s.CollapsesPlayed);
        }
        [Test]public void ZoneChimeNeedsAWorld()
        {
            Assert.IsFalse(MeltSounds.PlayZoneClear(1));var s=Sounds();Assert.IsTrue(MeltSounds.PlayZoneClear(.5f));Assert.AreEqual(1,Playing(s,"Zone clear"));
        }
        static VolumeWorld Shelf(int width)
        {
            var v=new VolumeWorld(new ThermalRules(),true);for(int y=0;y<=4;y++)v.Set(VolumeWorld.Id(94,y,96),new FrozenMass(1,0),false);
            for(int z=96;z<96+width;z++)for(int x=94;x<94+width;x++)for(int y=5;y<=6;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            for(int y=1;y<=4;y++)v.MeltCell(VolumeWorld.Id(94,y,96),100);for(int i=0;i<60;i++){v.ProcessSupport();v.ProcessStructure();v.ProcessSnow(.05f);}return v;
        }
        [Test]public void OnlyBigPiecesThatFallAreReportedOnceAndReachOtherPlayers()
        {
            Assert.AreEqual(0,Shelf(2).fallSerial,"8 m3 is below the limit");var v=Shelf(4);Assert.AreEqual(1,v.fallSerial);Assert.AreEqual(32,v.fallMass,.01f);Assert.Greater(v.fallFrom.y,v.fallTo.y+2);
            var host=new Expedition();host.state.volume=v;var client=Expedition.Create(5,false);VolumeSnapshot.From(host.state).Apply(client);Assert.AreEqual(1,client.volume.fallSerial);Assert.AreEqual(v.fallFrom,client.volume.fallFrom);Assert.AreEqual(v.fallMass,client.volume.fallMass);
            // A world just loaded is silent; the next fall is heard.
            var s=Sounds();s.Watch(v);s.Watch(v);Assert.AreEqual(0,s.CollapsesPlayed);v.fallSerial++;s.Listen(v.fallTo,.8f);s.Watch(v);s.Watch(v);Assert.AreEqual(1,s.CollapsesPlayed);
        }
        // The real game: tool on ice, a piece cut free, then the button is released.
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Get(BetaGame g,string field)=>typeof(BetaGame).GetField(field,Hidden).GetValue(g);
        static void Put(BetaGame g,string field,object value)=>typeof(BetaGame).GetField(field,Hidden).SetValue(g,value);
        BetaGame Outside(float effects,out Camera view)
        {
            var g=Make<BetaGame>();var settings=(PersonalSettings)Get(g,"settings");settings.effects=effects;settings.ambient=.5f;
            // "smoke" keeps the test from writing the player's save.
            Put(g,"smoke",true);Put(g,"smokeEnd",float.MaxValue);g.StartGame(false,false);Put(g,"panel","capture");
            var body=(CharacterController)Get(g,"body");view=(Camera)Get(g,"view");var state=g.session.snapshot;body.enabled=false;body.transform.position=new Vector3(0,IceLandscape.Height(state,0,9)+1.1f,9);view.transform.LookAt(new Vector3(2,IceLandscape.Height(state,2,12),12));
            float yaw=view.transform.eulerAngles.y,pitch=view.transform.eulerAngles.x;if(pitch>180)pitch-=360;body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);Put(g,"yaw",yaw);Put(g,"pitch",pitch);return g;
        }
        static IEnumerator Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        [UnityTest]public IEnumerator InTheGameIceSoundsFollowTheHeat()
        {
            var g=Outside(.8f,out var view);var s=g.world.meltSounds;yield return Wait(.6f);Assert.AreEqual(0,s.DropsPlayed);var air=ToolAir.For((AudioSource)Get(g,"motor"));Assert.IsTrue(air.Silent);
            Put(g,"captureUsing",true);yield return Wait(3);Assert.Greater(s.DropsPlayed,2);Assert.Greater(s.TicksPlayed,3);Assert.IsFalse(air.Silent);
            Put(g,"captureUsing",false);yield return Wait(1.6f);int drops=s.DropsPlayed;Assert.IsTrue(air.Silent);yield return Wait(1);Assert.AreEqual(drops,s.DropsPlayed);
            // Blowing at the sky makes the tool's sound and nothing else.
            view.transform.localRotation=Quaternion.Euler(-70,0,0);Put(g,"pitch",-70f);Put(g,"captureUsing",true);yield return Wait(1.5f);Assert.AreEqual(drops,s.DropsPlayed);Assert.IsFalse(air.Silent);Assert.AreEqual(0,Playing(s,"Ice fizz"));
        }
        // Turns slowly so there is always fresh ice within reach.
        static IEnumerator Sweep(BetaGame g,Camera view,float seconds)
        {
            var body=(CharacterController)Get(g,"body");float until=Time.time+seconds;while(Time.time<until){float yaw=(float)Get(g,"yaw")-14*Time.deltaTime;Put(g,"yaw",yaw);body.transform.rotation=Quaternion.Euler(0,yaw,0);yield return null;}
        }
        // Writes the mixed audio to TestResults/MeltSound for measuring. Run by name.
        [UnityTest,Explicit]public IEnumerator CaptureMixedAudio([Values(0,4)]int tool,[Values(false,true)]bool loudest)
        {
            float master=AudioListener.volume;var g=Outside(loudest?1:.8f,out var view);AudioListener.volume=loudest?1:.7f;var worker=g.session.authority.Player(0);worker.owned=31;worker.tool=tool;
            // The short-reach dryer looks further down, so the ice stays within its range while turning.
            if(tool==0){view.transform.localRotation=Quaternion.Euler(50,0,0);Put(g,"pitch",50f);}yield return Wait(.6f);
            // Shelf on a pillar beside the player, over the real terrain.
            var v=g.session.snapshot.volume;var c=VolumeWorld.Grid(VolumeWorld.At(new Vector3(5,1,15)));int ground=Mathf.CeilToInt(IceLandscape.Height(g.session.snapshot,5,15));
            for(int y=ground;y<ground+4;y++)v.Set(VolumeWorld.Id(c.x,y,c.z),new FrozenMass(1,0),false);for(int z=0;z<4;z++)for(int x=0;x<4;x++)for(int y=4;y<6;y++)v.Set(VolumeWorld.Id(c.x+x,ground+y,c.z+z),new FrozenMass(1,0),false);
            view.GetComponent<AudioListener>().enabled=false;var ear=new GameObject("Capture ear");ear.transform.SetParent(view.transform,false);ear.AddComponent<AudioListener>();var probe=ear.AddComponent<StationAudioProbe>();probe.Begin();
            yield return Wait(1);Put(g,"captureUsing",true);yield return Sweep(g,view,5);for(int y=ground;y<ground+4;y++)v.MeltCell(VolumeWorld.Id(c.x,y,c.z),100);
            yield return Sweep(g,view,5);Put(g,"captureUsing",false);yield return Wait(3);string folder=Path.Combine(Application.dataPath,"../TestResults/MeltSound");Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"jogo-ferramenta"+(tool+1)+(loudest?"-volume-maximo":"")+".wav");int samples=probe.Save(file);AudioListener.volume=master;
            Debug.Log("MELTSOUND_CAPTURE "+file+" samples="+samples+" rate="+AudioSettings.outputSampleRate+" drops="+g.world.meltSounds.DropsPlayed+" ticks="+g.world.meltSounds.TicksPlayed+" collapses="+g.world.meltSounds.CollapsesPlayed);
            Assert.Greater(samples,0);Assert.Greater(g.world.meltSounds.DropsPlayed,20);Assert.AreEqual(1,g.world.meltSounds.CollapsesPlayed);
        }
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var g in made)if(g!=null)Object.Destroy(g);made.Clear();foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);yield return null;}
    }
}
