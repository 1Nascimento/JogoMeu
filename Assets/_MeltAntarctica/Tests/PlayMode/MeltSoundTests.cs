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
        static readonly string[] Loops={"Ice_Fizz_Loop","Tool_0_Loop","Tool_1_Loop","Tool_2_Loop","Tool_3_Loop","Tool_4_Loop","Exo_1_Loop","Exo_2_Loop"};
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
            var names=new List<string>(Loops){"Zone_Clear_Plim","Tool_4_Ignite"};for(int i=1;i<=12;i++)names.Add("Ice_Drop_"+i.ToString("D2"));for(int i=1;i<=8;i++)names.Add("Ice_Tick_"+i.ToString("D2"));for(int i=1;i<=3;i++){names.Add("Ice_Crack_0"+i);names.Add("Snow_Fall_0"+i);}
            Assert.AreEqual(36,names.Count);foreach(string name in names){var clip=Clip(name);Assert.IsNotNull(clip,name);Assert.AreEqual(48000,clip.frequency,name);Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType,name);Assert.IsTrue(clip.preloadAudioData,name+" would load on its first use");Assert.AreEqual(AudioDataLoadState.Loaded,clip.loadState,name);}
        }
        [Test]public void LoopsJoinWithoutAJump()
        {
            foreach(string name in Loops){var clip=Clip(name);Assert.AreEqual(name=="Tool_0_Loop"||name=="Tool_4_Loop"?6:name=="Tool_2_Loop"?6.368f:8,clip.length,.001f,name);var data=new float[clip.samples*clip.channels];Assert.IsTrue(clip.GetData(data,0));
                float step=0;for(int i=clip.channels;i<data.Length;i++)step=Mathf.Max(step,Mathf.Abs(data[i]-data[i-clip.channels]));
                for(int c=0;c<clip.channels;c++)Assert.LessOrEqual(Mathf.Abs(data[c]-data[data.Length-clip.channels+c]),step,name);}
        }
        const int Flame=4;
        static bool Steady(ToolAir air,int voice)=>Mathf.Abs(air.Main(voice).volume-ToolAir.Level)<.001f&&Mathf.Abs(air.Main(voice).pitch-1)<.001f;
        // Loops only: the wind and other sources share the same object in the game, and the ignition is a one-shot.
        static int Sounding(ToolAir air){int n=0;for(int i=0;i<ToolAir.Voices.Length;i++)if(air.Main(i)!=null&&air.Main(i).isPlaying)n++;return n;}
        ToolAir Air(){var air=ToolAir.For(Make<AudioSource>());air.enabled=false;return air;}
        [Test]public void EveryToolAndSuitHasItsOwnSound()
        {
            var air=Air();var seen=new HashSet<AudioClip>();
            for(int voice=0;voice<ToolAir.Voices.Length;voice++){air.Drive(true,voice,1);air.Step(.01f);Assert.IsTrue(air.Main(voice).loop);Assert.IsTrue(seen.Add(air.Main(voice).clip),"voice "+voice+" repeats a sound");
                Assert.AreEqual(ToolAir.Voices[voice].clip,air.Main(voice).clip.name);Assert.AreEqual(voice==Flame?"Tool_4_Ignite":null,air.Ignite(voice)==null?null:air.Ignite(voice).clip.name);}
            Assert.AreEqual("Exo_1_Loop",ToolAir.Voices[ToolAir.ExosuitVoice(1)].clip);Assert.AreEqual("Exo_2_Loop",ToolAir.Voices[ToolAir.ExosuitVoice(2)].clip);
        }
        [Test]public void VoicesSpinUpAndWindDownWithoutJumps([Values(0,1,2,3,4,5,6)]int voice)
        {
            var air=Air();var spec=ToolAir.Voices[voice];const float dt=.01f;float last=0,biggest=0,lastPitch=0;AudioSource s=null;
            void Run(float seconds,bool use){for(int i=0;i<Mathf.RoundToInt(seconds/dt);i++){air.Drive(use,voice,1);air.Step(dt);s=air.Main(voice);biggest=Mathf.Max(biggest,Mathf.Abs(s.volume-last));last=s.volume;}}
            Run(dt,true);Assert.AreEqual(spec.start,s.pitch,.01f);Run(spec.rise*.5f,true);Assert.That(s.volume,Is.InRange(.2f,ToolAir.Level-.1f));Assert.That(s.pitch,Is.InRange(spec.start+.05f,.95f),"pitch rises with the volume");
            Run(spec.rise*.5f+dt,true);Assert.IsTrue(Steady(air,voice));Assert.AreEqual(1,Sounding(air));
            Run(spec.fall*.5f,false);Assert.That(s.volume,Is.InRange(.2f,ToolAir.Level-.1f));lastPitch=s.pitch;Assert.Less(lastPitch,.95f,"pitch falls with the volume");Run(spec.fall*.25f,false);Assert.Less(s.pitch,lastPitch);
            Run(spec.fall*.25f+2*dt,false);Assert.IsTrue(air.Silent);Assert.AreEqual(0,Sounding(air));Assert.Less(biggest,voice==Flame?.045f:.035f,"No volume step large enough to click");
        }
        [Test]public void SwappingFadesTheOldSoundUnderTheNewOneAndLeavesNothingBehind()
        {
            var air=Air();const float dt=.01f;void Run(float seconds,bool use,int voice){for(int i=0;i<Mathf.RoundToInt(seconds/dt);i++){air.Drive(use,voice,1);air.Step(dt);}}
            for(int from=0;from<ToolAir.Voices.Length;from++)for(int to=0;to<ToolAir.Voices.Length;to++){if(from==to)continue;
                Run(1.8f,true,from);Assert.IsTrue(Steady(air,from));Run(.1f,true,to);Assert.Greater(air.Main(from).volume,.3f,"the old sound is not cut");Assert.Greater(air.Main(to).volume,0);
                Run(1.8f,true,to);Assert.IsTrue(Steady(air,to));Assert.AreEqual(1,Sounding(air),from+" to "+to);Run(1.4f,false,to);Assert.IsTrue(air.Silent);Assert.AreEqual(0,Sounding(air));}
            // Swapped with the button up: silence stays silence. Nobody holding the tool counts as letting go.
            Run(.5f,false,2);Assert.AreEqual(0,Sounding(air));Run(1,true,3);for(int i=0;i<140;i++)air.Step(dt);Assert.IsTrue(air.Silent);Assert.AreEqual(0,Sounding(air));
        }
        [Test]public void FlamethrowerIgnitesOncePerPressAndNeverStacksBursts()
        {
            var air=Air();const float dt=.01f;void Run(float seconds,bool use,int voice=Flame){for(int i=0;i<Mathf.RoundToInt(seconds/dt);i++){air.Drive(use,voice,1);air.Step(dt);}}
            Run(.02f,true);Assert.AreEqual(1,air.Ignitions);Assert.IsTrue(air.Ignite(Flame).isPlaying);Assert.AreEqual(ToolAir.Level,air.Ignite(Flame).volume,.001f,"same level as the loop");Run(3,true);Assert.AreEqual(1,air.Ignitions,"held down, it ignites once");
            Run(1.5f,false);Assert.IsTrue(air.Silent);Assert.IsFalse(air.Ignite(Flame).isPlaying);
            // Nervous clicking for 3 s: ten clicks a second, at most one burst every half second.
            int before=air.Ignitions;for(int i=0;i<30;i++){Run(.05f,true);Run(.05f,false);}Assert.That(air.Ignitions-before,Is.InRange(4,6));Run(1.5f,false);Assert.IsTrue(air.Silent);
            // Released or swapped right after igniting, the burst dies down with the flame.
            Run(.1f,true);Run(.3f,true,0);float burst=air.Ignite(Flame).volume;Assert.That(burst,Is.InRange(.1f,ToolAir.Level-.05f));Run(.6f,true,0);Assert.AreEqual(0,air.Ignite(Flame).volume);Assert.IsFalse(air.Ignite(Flame).isPlaying);before=air.Ignitions;Run(1,true,3);Assert.AreEqual(before,air.Ignitions,"no other tool ignites");
        }
        [Test]public void OtherPlayersAreHeardFromWhereTheyStand()
        {
            var source=Make<AudioSource>();source.spatialBlend=1;source.minDistance=2;source.maxDistance=20;var air=ToolAir.For(source);air.enabled=false;
            for(int voice=0;voice<ToolAir.Voices.Length;voice++){air.Drive(true,voice,1);air.Step(.01f);var s=air.Main(voice);Assert.AreEqual(1,s.spatialBlend);Assert.AreEqual(2,s.minDistance);Assert.AreEqual(20,s.maxDistance);if(air.Ignite(voice)!=null){Assert.AreEqual(1,air.Ignite(voice).spatialBlend);Assert.AreEqual(20,air.Ignite(voice).maxDistance);}}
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
        // Holds whatever the worker is wearing or carrying, without the per-frame input that a test cannot press.
        static void Hold(BetaGame g,int voice,bool use)
        {
            var w=g.session.authority.Player(0);Put(g,"nextInput",float.MaxValue);w.owned=31;w.exosuits=3;w.exosuit=voice>Flame?voice-Flame:0;if(voice<=Flame)w.tool=voice;w.energy=100;w.exoEnergy=100;w.exoMode=use&&voice>Flame?2:0;w.heating=use&&voice<=Flame;Put(g,"captureUsing",use);
        }
        [UnityTest,Timeout(120000)]public IEnumerator InTheGameEachToolAndSuitPlaysItsOwnSound()
        {
            var g=Outside(.8f,out _);yield return Wait(.6f);var air=ToolAir.For((AudioSource)Get(g,"motor"));Assert.AreEqual(0,Sounding(air));
            for(int voice=0;voice<ToolAir.Voices.Length;voice++){Hold(g,voice,true);yield return Wait(1.9f);Assert.AreEqual(voice,air.Current);Assert.IsTrue(air.Main(voice).isPlaying);Assert.AreEqual(1,Sounding(air),"voice "+voice+" plays alone");}Assert.AreEqual(1,air.Ignitions);
            Hold(g,6,false);yield return Wait(1.2f);Assert.IsTrue(air.Silent);Assert.AreEqual(0,Sounding(air));
        }
        // The five tools and the two suits one after the other: press, release, and at the end swaps with the button held.
        [UnityTest,Explicit,Timeout(180000)]public IEnumerator CaptureEveryVoice([Values(false,true)]bool loudest)
        {
            float master=AudioListener.volume;var g=Outside(loudest?1:.8f,out var view);AudioListener.volume=loudest?1:.7f;yield return Wait(.6f);
            view.GetComponent<AudioListener>().enabled=false;var ear=new GameObject("Capture ear");ear.transform.SetParent(view.transform,false);ear.AddComponent<AudioListener>();var probe=ear.AddComponent<StationAudioProbe>();probe.Begin(60);
            int[] order={0,1,2,3,4,5,6};float zero=Time.time;string marks="";yield return Wait(.5f);
            foreach(int voice in order){Hold(g,voice,true);marks+=" "+ToolAir.Voices[voice].clip+"="+(Time.time-zero).ToString("F2");yield return Sweep(g,view,3);Hold(g,voice,false);yield return Wait(1.6f);}
            marks+=" trocas="+(Time.time-zero).ToString("F2");foreach(int voice in order){Hold(g,voice,true);yield return Sweep(g,view,1.5f);}Hold(g,6,false);yield return Wait(1.6f);
            // The loudest moment: the flamethrower ignites just as a big piece breaks and lands beside the player.
            marks+=" queda="+(Time.time-zero).ToString("F2");Hold(g,Flame,true);yield return Wait(.05f);var ice=g.world.meltSounds;Vector3 near=view.transform.position+view.transform.forward*2;Assert.IsTrue(ice.Collapse(near,near+Vector3.down,60));
            yield return Wait(.6f);Hold(g,Flame,false);yield return Wait(.1f);Hold(g,Flame,true);yield return Sweep(g,view,1.8f);Hold(g,Flame,false);yield return Wait(1.6f);
            string folder=Path.Combine(Application.dataPath,"../TestResults/MeltSound");Directory.CreateDirectory(folder);string file=Path.Combine(folder,"jogo-equipamentos"+(loudest?"-volume-maximo":"")+".wav");int samples=probe.Save(file);AudioListener.volume=master;
            Debug.Log("VOICES_CAPTURE "+file+" samples="+samples+marks);Assert.Greater(samples,0);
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
