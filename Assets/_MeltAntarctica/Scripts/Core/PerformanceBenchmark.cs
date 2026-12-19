using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        [Serializable] public sealed class PerformanceSample
        {
            public string scene;public int frames,width,height,batches,triangles,over33Ms,over50Ms,over100Ms;public double fps,meanMs,p50Ms,p95Ms,p99Ms,maxMs,simulationMs,worldMs,plumbingMs,waterMs,navigationMs,terrainMs,mainThreadMs,gcBytesPerFrame,hydraulicQueriesPerFrame,groundQueriesPerFrame,pathSearchesPerFrame;
        }
        [Serializable] public sealed class PerformanceReport {public string label,cpu,gpu,unity;public int quality;public bool unlimitedDiagnostic;public PerformanceSample[] scenes;}
        IEnumerator PerformanceBenchmark()
        {
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);smokeEnd=float.MaxValue;yield return null;
            Screen.SetResolution(1280,720,false);QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var names=new[]{"Melt.Simulation","Melt.World","Melt.Plumbing","Melt.Water","Melt.Navigation","Melt.Terrain","Main Thread","GC Allocated In Frame","Batches Count","Triangles Count"};
            var recorders=new ProfilerRecorder[names.Length];for(int i=0;i<names.Length;i++)recorders[i]=ProfilerRecorder.StartNew(i==6?ProfilerCategory.Internal:i==7?ProfilerCategory.Memory:i>7?ProfilerCategory.Render:ProfilerCategory.Scripts,names[i],1,ProfilerRecorderOptions.Default|ProfilerRecorderOptions.SumAllSamplesInFrame);
            var args=Environment.GetCommandLineArgs();bool before=Array.IndexOf(args,"-benchmarkBefore")>=0;var report=new PerformanceReport{label=before?"before":"after",cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,unity=Application.unityVersion,quality=settings.quality,unlimitedDiagnostic=true};var samples=new List<PerformanceSample>();
            try{
                for(int phase=0;phase<3;phase++){
                    Debug.Log("PERFORMANCE_BEGIN phase="+phase);
                    Vector3 floor=phase==0?AutomationDemo.Floor(20,3):phase==1?AutomationDemo.Floor(-14,0):CentralLayout.Spawn;
                    view.transform.position=floor+Vector3.up*(phase==2?.65f:1.7f);view.transform.LookAt(phase==0?AutomationDemo.Floor(20,12)+Vector3.up:phase==1?AutomationDemo.Floor(-12,14)+Vector3.up:new Vector3(-4,1.8f,-13));
                    float warm=Time.realtimeSinceStartup+(phase==0?7:3);while(Time.realtimeSinceStartup<warm)yield return null;
                    var times=new List<double>(12000);var totals=new double[names.Length];long waterStart=GamePerformance.HydraulicQueries,groundStart=GamePerformance.GroundQueries,navStart=GamePerformance.NavigationSearches;float end=Time.realtimeSinceStartup+10;double seconds=0;
                    while(Time.realtimeSinceStartup<end){yield return null;double dt=Time.unscaledDeltaTime;if(dt<=0)continue;times.Add(dt*1000);seconds+=dt;for(int j=0;j<recorders.Length;j++)if(recorders[j].Valid)totals[j]+=recorders[j].LastValue;}
                    times.Sort();int count=times.Count;double Metric(int i)=>count==0?0:totals[i]/count;
                    var result=new PerformanceSample{scene=phase==0?"water-yard":phase==1?"robot-yard":"central",frames=count,width=Screen.width,height=Screen.height,fps=count/seconds,meanMs=seconds*1000/count,p50Ms=times[(int)((count-1)*.5)],p95Ms=times[(int)((count-1)*.95)],p99Ms=times[(int)((count-1)*.99)],maxMs=times[count-1],over33Ms=times.FindAll(t=>t>33.333).Count,over50Ms=times.FindAll(t=>t>50).Count,over100Ms=times.FindAll(t=>t>100).Count,simulationMs=Metric(0)/1e6,worldMs=Metric(1)/1e6,plumbingMs=Metric(2)/1e6,waterMs=Metric(3)/1e6,navigationMs=Metric(4)/1e6,terrainMs=Metric(5)/1e6,mainThreadMs=Metric(6)/1e6,gcBytesPerFrame=Metric(7),batches=(int)Metric(8),triangles=(int)Metric(9),hydraulicQueriesPerFrame=(GamePerformance.HydraulicQueries-waterStart)/(double)count,groundQueriesPerFrame=(GamePerformance.GroundQueries-groundStart)/(double)count,pathSearchesPerFrame=(GamePerformance.NavigationSearches-navStart)/(double)count};samples.Add(result);Debug.Log("PERFORMANCE_PHASE "+JsonUtility.ToJson(result));
                    report.scenes=samples.ToArray();string partial=Path.Combine(Application.dataPath,"../../TestResults/Performance");Directory.CreateDirectory(partial);File.WriteAllText(Path.Combine(partial,report.label+".json"),JsonUtility.ToJson(report,true));
                }
                report.scenes=samples.ToArray();string directory=Path.Combine(Application.dataPath,"../../TestResults/Performance");Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,report.label+".json"),JsonUtility.ToJson(report,true));Debug.Log("PERFORMANCE_COMPLETE "+report.label);
            }finally{foreach(var recorder in recorders)recorder.Dispose();}
        }
        IEnumerator PerformanceBenchmarkGuard(){var routine=PerformanceBenchmark();while(true){bool more=false;Exception error=null;try{more=routine.MoveNext();}catch(Exception e){error=e;}if(error!=null){Debug.LogException(error);Application.Quit(3);yield break;}if(!more)break;yield return routine.Current;}Application.Quit(0);}
    }
}
