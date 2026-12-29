using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Plays the demo base through the normal game loop with no frame cap and records where each frame goes:
        // frame times, every timed profiler marker (ranked), render counters and garbage per frame.
        // Phase 0 looks over the machines, phase 1 melts a mountain with the flamethrower while turning, phase 2
        // watches the machines break ice together: the demo drones and autopilot car, and the saucer beam on a mountain.
        bool iceShadows=true,simpleIce;
        IEnumerator FrameProfileGuard(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-frameProfile");string label=i+1<args.Length&&!args[i+1].StartsWith("-")?args[i+1]:"player";
            float Arg(string name,float fallback){int k=Array.IndexOf(args,name);return k>=0&&k+1<args.Length&&float.TryParse(args[k+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var v)?v:fallback;}
            // Experiment switches for comparing GPU settings with one build.
            var rp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
            void Set(string property,object value){var p=rp.GetType().GetProperty(property,flags);if(p!=null&&p.CanWrite)p.SetValue(rp,value);else Debug.LogWarning("PROFILE no property "+property);}
            if(Arg("-quality",-1)>=0){settings.quality=(int)Arg("-quality",2);RenderQuality.Apply(settings.quality);rp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;}
            Debug.Log("PROFILE quality="+RenderQuality.Applied+" pipeline="+rp.name);
            if(Arg("-gpuCascades",0)>0)Set("shadowCascadeCount",(int)Arg("-gpuCascades",4));
            if(Arg("-gpuShadowRes",0)>0)Set("mainLightShadowmapResolution",(int)Arg("-gpuShadowRes",2048));
            if(Arg("-gpuShadowDistance",0)>0)Set("shadowDistance",Arg("-gpuShadowDistance",50));
            if(Arg("-gpuRenderScale",0)>0)Set("renderScale",Arg("-gpuRenderScale",1));
            if(Arg("-gpuNoSSAO",0)>0){var list=rp.GetType().GetField("m_RendererDataList",flags)?.GetValue(rp) as Array;if(list!=null)foreach(var data in list){if(data==null)continue;var features=data.GetType().GetProperty("rendererFeatures",flags)?.GetValue(data) as System.Collections.IList;if(features!=null)foreach(var f in features)if(f!=null&&f.GetType().Name.Contains("Ambient"))f.GetType().GetMethod("SetActive")?.Invoke(f,new object[]{false});}}
            if(Arg("-gpuHardShadows",0)>0)foreach(var l in FindObjectsByType<Light>(FindObjectsInactive.Include))if(l.shadows!=LightShadows.None)l.shadows=LightShadows.Hard;
            iceShadows=Arg("-gpuIceNoShadow",0)<=0;simpleIce=Arg("-gpuSimpleIce",0)>0;
            var routine=FrameProfileScenario(12,label);while(true){bool more;try{more=routine.MoveNext();}catch(Exception e){Debug.LogException(e);Application.Quit(3);yield break;}if(!more)break;yield return routine.Current;}Application.Quit(0);}
        public IEnumerator FrameProfileScenario(float seconds=12,string label="profile"){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/FrameProfile");Directory.CreateDirectory(directory);
            var g=session.authority;var w=g.Player(0);
            if(simpleIce){var lit=Resources.Load<Material>("WorldLit");foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))if(r.name.StartsWith("Frozen volume"))r.sharedMaterial=lit;}
            if(!iceShadows)foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))if(r.name.StartsWith("Frozen volume"))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Let every system warm up so its markers exist.
            float until=Time.realtimeSinceStartup+4;while(Time.realtimeSinceStartup<until)yield return null;
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var timed=new List<(string name,ProfilerRecorder rec)>();
            foreach(var h in handles){var d=ProfilerRecorderHandle.GetDescription(h);if(d.UnitType!=ProfilerMarkerDataUnit.TimeNanoseconds)continue;
                var cat=d.Category;if(cat!=ProfilerCategory.Scripts&&cat!=ProfilerCategory.Render&&cat!=ProfilerCategory.Physics&&cat!=ProfilerCategory.Internal&&cat!=ProfilerCategory.Animation&&cat!=ProfilerCategory.Gui&&cat!=ProfilerCategory.Lighting&&cat!=ProfilerCategory.Particles&&cat!=ProfilerCategory.Audio&&cat!=ProfilerCategory.Loading&&cat!=ProfilerCategory.Memory)continue;
                timed.Add((d.Name,ProfilerRecorder.StartNew(cat,d.Name,1,ProfilerRecorderOptions.Default|ProfilerRecorderOptions.SumAllSamplesInFrame)));}
            string[] counters={"Batches Count","SetPass Calls Count","Triangles Count","Shadow Casters Count","Visible Skinned Meshes Count","GC Allocated In Frame"};
            var counterRec=counters.Select(c=>ProfilerRecorder.StartNew(c=="GC Allocated In Frame"?ProfilerCategory.Memory:ProfilerCategory.Render,c)).ToArray();
            string report="";
            MachineState saucer=null;Vector3 saucerSpot=default;
            for(int phase=0;phase<3;phase++){
                var spikes=new Dictionary<string,(int n,double ms)>();var sums=new double[timed.Count];var csum=new double[counters.Length];var frames=new List<double>();double start=Time.realtimeSinceStartupAsDouble;
                if(phase==1){w.tool=4;w.owned=31;w.energy=1e9f;}
                if(phase==2){w.heating=false;captureUsing=false;saucer=g.state.automation.machines.Find(m=>m.kind==MachineKind.ThermalSaucer);
                    var v=g.state.volume;float bestTop=0;for(float x=-20;x<=20;x+=2)for(float z=44;z<=60;z+=2){float h=v.SurfaceHeight(x,z);if(h>bestTop){bestTop=h;saucerSpot=new Vector3(x,h,z);}}
                    if(saucer!=null){saucer.docked=false;saucer.position=saucerSpot+Vector3.up*14;}}
                while(Time.realtimeSinceStartupAsDouble-start<seconds){
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime*1000);
                    float t=(float)(Time.realtimeSinceStartupAsDouble-start);
                    yaw=(phase==0?-30:0)+Mathf.Sin(t*.4f)*55;pitch=phase==0?8:4;
                    if(phase==1){captureUsing=true;w.energy=1e9f;}
                    if(phase==2){yaw=Mathf.Sin(t*.25f)*25;pitch=10;
                        // The saucer's own beams (as ThermalSaucer fires them), drifting slowly over the mountain.
                        if(saucer!=null){saucer.docked=false;saucer.position=saucerSpot+Vector3.up*14+new Vector3(Mathf.Sin(t*.6f)*4,0,Mathf.Cos(t*.5f)*3);float dt=Mathf.Min(.1f,Time.deltaTime),power=3600*dt;var v=g.state.volume;v.heatingPlayer=w.id;
                            v.Heat(AutomationEngine.SaucerEmitter(saucer),Vector3.down,AutomationEngine.SaucerBeamRange,6.5f,power*.4f,g.state.secondRegion,g.HeatObstacle,null,false);
                            for(int k=0;k<6;k++)v.Heat(AutomationEngine.SaucerLens(saucer,k),AutomationEngine.SaucerLensDirection(saucer,k),AutomationEngine.SaucerBeamRange,6.5f*.6f,power*.1f,g.state.secondRegion,g.HeatObstacle,null,false);}}
                    for(int i=0;i<timed.Count;i++)sums[i]+=timed[i].rec.LastValue;
                    // In slow frames, which markers took the time (totals and waits left out).
                    if(frames[frames.Count-1]>45)for(int i=0;i<timed.Count;i++){double ms=timed[i].rec.LastValue/1e6;string name=timed[i].name;if(ms<6||ms>2000||name.Contains("Total")||name.Contains("Frame Time")||name.Contains("Wait")||name=="Main Thread"||name=="Idle"||name.StartsWith("Object."))continue;spikes.TryGetValue(name,out var sv);spikes[name]=(sv.n+1,sv.ms+ms);}
                    for(int i=0;i<counters.Length;i++)csum[i]+=counterRec[i].LastValue;
                }
                captureUsing=false;
                // A fixed view at the end of each phase, to compare how the ice looks between versions.
                yaw=phase==0?-30:phase==1?20:0;pitch=phase==0?8:phase==1?4:10;for(int k=0;k<3;k++)yield return null;ScreenCapture.CaptureScreenshot(Path.Combine(directory,label+"-"+phase+".png"));yield return null;yield return null;
                int n=frames.Count;var sorted=frames.OrderBy(x=>x).ToList();
                string line="FRAME_PROFILE phase="+phase+" frames="+n+" fps="+(n/seconds).ToString("F1")+" mean="+sorted.Average().ToString("F2")+"ms p50="+sorted[n/2].ToString("F2")+" p95="+sorted[(int)(n*.95f)].ToString("F2")+" p99="+sorted[(int)(n*.99f)].ToString("F2")+" max="+sorted[n-1].ToString("F2");
                for(int i=0;i<counters.Length;i++)line+=" "+counters[i].Replace(" Count","").Replace(" ","")+"="+(csum[i]/n).ToString("F0");
                Debug.Log(line);report+=line+"\n";
                foreach(var sp in spikes.OrderByDescending(x=>x.Value.ms).Take(25)){string m="  SPIKE n="+sp.Value.n+" sumMs="+sp.Value.ms.ToString("F0")+" "+sp.Key;report+=m+"\n";}
                var top=Enumerable.Range(0,timed.Count).OrderByDescending(i=>sums[i]).Take(70);
                foreach(int i in top){string m="  "+(sums[i]/n/1e6).ToString("F3")+"ms "+timed[i].name;report+=m+"\n";}
            }
            {var all=FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude);int shadow=0;long tris=0;var groups=new Dictionary<string,(int n,long t,int s)>();
                foreach(var r in all){if(!r.enabled)continue;var f=r.GetComponent<MeshFilter>();long t=f!=null&&f.sharedMesh!=null?f.sharedMesh.triangles.Length/3:0;bool s=r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off;if(s)shadow++;tris+=t;
                    string key=new string(r.name.Where(ch=>!char.IsDigit(ch)).ToArray()).Trim();groups.TryGetValue(key,out var gv);groups[key]=(gv.n+1,gv.t+t,gv.s+(s?1:0));}
                report+="RENDERERS count="+all.Length+" shadowCasting="+shadow+" triangles="+tris+"\n";foreach(var p in groups.OrderByDescending(p=>p.Value.n).Take(25))report+="  n="+p.Value.n+" tris="+p.Value.t+" shadow="+p.Value.s+" "+p.Key+"\n";
                foreach(var p in groups.OrderByDescending(p=>p.Value.t).Take(15))report+="  T tris="+p.Value.t+" n="+p.Value.n+" "+p.Key+"\n";
                var lights=FindObjectsByType<Light>(FindObjectsInactive.Exclude);report+="LIGHTS "+lights.Length+" shadowed="+lights.Count(l=>l.shadows!=LightShadows.None)+" "+string.Join(",",lights.Select(l=>l.type+":"+l.name).Distinct().Take(12))+"\n";}
            File.WriteAllText(Path.Combine(directory,label+".txt"),report);Debug.Log("FRAME_PROFILE_REPORT\n"+report);
            foreach(var t in timed)t.rec.Dispose();foreach(var c in counterRec)c.Dispose();
        }
    }
}
