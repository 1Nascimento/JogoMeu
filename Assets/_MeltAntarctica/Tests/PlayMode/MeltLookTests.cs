using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is=UnityEngine.TestTools.Constraints.Is;
namespace MeltAntarctica.Tests
{
    public class MeltLookTests
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Get(BetaGame g,string field)=>typeof(BetaGame).GetField(field,Hidden).GetValue(g);
        static void Put(BetaGame g,string field,object value)=>typeof(BetaGame).GetField(field,Hidden).SetValue(g,value);
        static void Frame(BetaGame g,string path)=>typeof(BetaGame).GetMethod("CaptureWorldFrame",Hidden).Invoke(g,new object[]{path});
        static IEnumerator Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        static BetaGame Outside(int tool,bool ice,out Camera view)
        {
            var g=new GameObject("Melt look test").AddComponent<BetaGame>();
            // "smoke" keeps the test from writing the player's save.
            Put(g,"smoke",true);Put(g,"smokeEnd",float.MaxValue);g.StartGame(false,false);Put(g,"panel","capture");var w=g.session.authority.Player(0);w.owned=31;w.tool=tool;
            var body=(CharacterController)Get(g,"body");view=(Camera)Get(g,"view");var state=g.session.snapshot;var v=state.volume;Vector3 from=new Vector3(0,0,30),to=new Vector3(0,0,tool==0?32.6f:36);
            if(ice){for(int z=-9;z<=9;z++)for(int x=-7;x<=7;x++){if(x*x+z*z>85)continue;var c=VolumeWorld.Grid(VolumeWorld.At(new Vector3(to.x+x,1,34+z)));for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(c.x,y,c.z);var m=v.Get(id);if(m.snow>0)v.MeltCell(id,m.snow*v.rules.snowResistance*v.rules.heatPerCubicMeter);}}g.world.landscape.Sync(state,true);}
            body.enabled=false;from.y=IceLandscape.Height(state,from.x,from.z)+1.1f;to.y=IceLandscape.Height(state,to.x,to.z);body.transform.position=from;view.transform.LookAt(to);
            float yaw=view.transform.eulerAngles.y,pitch=view.transform.eulerAngles.x;if(pitch>180)pitch-=360;body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);Put(g,"yaw",yaw);Put(g,"pitch",pitch);return g;
        }
        // Same camera and same seconds of heat for every version, plus the time the graphics card takes to draw the view.
        [UnityTest,Explicit,Timeout(300000)]public IEnumerator CaptureMeltLook([Values(false,true)]bool ice,[Values(0,4)]int tool)
        {
            string folder=Path.Combine(Application.dataPath,"../TestResults/MeltVisual/"+(System.Environment.GetEnvironmentVariable("MELT_LOOK_LABEL")??"atual"));Directory.CreateDirectory(folder);string name=(ice?"gelo-":"neve-")+(tool==0?"secador":"lanca-chamas");
            var g=Outside(tool,ice,out var view);yield return Wait(1);string At(string moment)=>Path.Combine(folder,name+"-"+moment+".png");
            Frame(g,At("0-antes"));Put(g,"captureUsing",true);yield return Wait(1.2f);Frame(g,At("1-derretendo-1s"));yield return Wait(2.3f);Frame(g,At("2-derretendo-3s"));
            float cost=DrawCost(view);Put(g,"captureUsing",false);yield return Wait(1);Frame(g,At("3-parou-1s"));yield return Wait(2);Frame(g,At("4-parou-3s"));yield return Wait(5);Frame(g,At("5-parou-8s"));
            UnityEngine.Debug.Log("MELT_LOOK "+name+" drawMs="+cost.ToString("F3")+" idleDrawMs="+DrawCost(view).ToString("F3"));
        }
        static float DrawCost(Camera view)
        {
            var target=new RenderTexture(1920,1080,24);target.Create();var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=target};var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            void Flush(){RenderTexture.active=target;pixel.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;}
            var times=new System.Collections.Generic.List<double>();for(int i=0;i<90;i++){Flush();var w=Stopwatch.StartNew();for(int k=0;k<4;k++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,request);Flush();if(i>=10)times.Add(w.Elapsed.TotalMilliseconds/4);}
            times.Sort();target.Release();Object.Destroy(target);Object.Destroy(pixel);return (float)times[times.Count/2];
        }
        static MeltLook Alone(){var look=new GameObject("Melt look alone").AddComponent<MeltLook>();look.enabled=false;return look;}
        [UnityTest]public IEnumerator SurfaceWetsOnlyUnderHeatAndDriesInAFewSeconds()
        {
            var look=Alone();Vector3 at=new Vector3(3,1,4);yield return null;
            for(int i=0;i<60;i++){look.Heat(0,false,at,1);look.Step(.05f);}Assert.AreEqual(0,look.WetnessAt(at));Assert.AreEqual(0,look.WispsEmitted);
            look.Heat(0,true,at,1);look.Step(.1f);float first=look.WetnessAt(at);Assert.That(first,Is.InRange(.02f,.4f),"wets gradually");
            for(int i=0;i<30;i++){look.Heat(0,true,at,1);look.Step(.05f);}Assert.Greater(look.WetnessAt(at),.95f);Assert.AreEqual(0,look.WetnessAt(at+Vector3.right*8));int wisps=look.WispsEmitted;Assert.Greater(wisps,0);
            for(int i=0;i<40;i++){look.Heat(0,false,at,1);look.Step(.05f);}Assert.That(look.WetnessAt(at),Is.InRange(.4f,.8f),"still damp after 2 s");
            for(int i=0;i<70;i++){look.Heat(0,false,at,1);look.Step(.05f);}Assert.AreEqual(0,look.WetnessAt(at),"dry after 5.5 s");Assert.AreEqual(wisps,look.WispsEmitted,"no vapor without heat");
            // A player who left (no more reports) must not keep heating.
            look.Heat(0,true,at,1);look.Step(.1f);float left=look.WetnessAt(at);look.Step(.1f);Assert.Less(look.WetnessAt(at),left);
        }
        [UnityTest]public IEnumerator VaporStaysLightAndNothingIsAllocatedPerFrame()
        {
            var look=Alone();var vapor=look.GetComponentInChildren<ParticleSystem>();yield return null;
            void Sweep(int frames){for(int i=0;i<frames;i++){for(int p=0;p<4;p++)look.Heat(p,true,new Vector3(p*9+Mathf.Sin(i*.02f)*6,0,Mathf.Cos(i*.02f)*6),2.5f);look.Step(1/60f);}}
            Sweep(120);Assert.LessOrEqual(vapor.particleCount,70);int before=look.WispsEmitted;
            Assert.That(()=>Sweep(300),Is.Not.AllocatingGCMemory());
            Assert.That((look.WispsEmitted-before)/20f,Is.InRange(5f,16f),"wisps per second for each player");Assert.LessOrEqual(vapor.particleCount,70);
        }
        [UnityTest,Timeout(120000)]public IEnumerator PlayingWetsTheSnowAndKeepsTheOldSteamOff()
        {
            var g=Outside(0,false,out _);yield return Wait(.5f);Assert.AreEqual(0,g.world.meltLook.WispsEmitted);
            Put(g,"captureUsing",true);yield return Wait(1.5f);var look=g.world.meltLook;Assert.Greater(look.WispsEmitted,0);Assert.IsFalse(((ParticleSystem)Get(g,"steam")).gameObject.activeInHierarchy);
            var amounts=(float[])typeof(MeltLook).GetField("amounts",Hidden).GetValue(look);Assert.Greater(Mathf.Max(amounts),.9f);
            Put(g,"captureUsing",false);yield return Wait(.3f);int stopped=look.WispsEmitted;yield return Wait(1);Assert.AreEqual(stopped,look.WispsEmitted);Assert.Less(Mathf.Max(amounts),.9f);
        }
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);foreach(var look in Object.FindObjectsByType<MeltLook>(FindObjectsSortMode.None))Object.Destroy(look.gameObject);yield return null;}
    }
}
