using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Diagnostic in untouched terrain: carve under a steep snowy face with the player's beam and record the slide.
        public IEnumerator SnowSlopeScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;v.snowSliding=true;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/SnowPhysics");Directory.CreateDirectory(directory);
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            // The steepest face with pure snow on top, looking from the low side (-x).
            int bx=-1,bz=-1,best=0;for(int z=222;z<VolumeWorld.NZ-6;z+=2)for(int x=12;x<180;x+=2){if(x>=56&&x<=146&&z<=108)continue;int t=Top(x,z),lo=Top(x-3,z);if(t<8||lo<0)continue;var cap=v.Get(x,t+1,z).snow>.3f?v.Get(x,t+1,z):v.Get(x,t,z);if(cap.snow<.3f)continue;int d=t-lo;if(d>best&&d<14){best=d;bx=x;bz=z;}}
            if(bx<0)throw new Exception("No steep snowy face found");int top=Top(bx,bz);
            Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));var look=Cell(bx,top-2,bz);var eye=look+new Vector3(-14,4,-6);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"slope-before.png"));
            double moved0=v.snowMovedVolume;int lowest=Mathf.Max(0,top-best+1);var origin=Cell(bx-4,lowest+1,bz);
            for(int i=0;i<90;i++){g.state.volume.Heat(origin,Vector3.right,9,1.4f,4,false);g.Tick(.1f);world.landscape.Sync(g.state);if(i==55){view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"slope-during.png"));}else yield return null;}
            float until=Time.realtimeSinceStartup+30;while(Time.realtimeSinceStartup<until&&(v.SnowAwake>0||v.PendingSupport>0)){g.Tick(.1f);world.landscape.Sync(g.state);yield return null;}
            world.landscape.Sync(g.state,true);yield return new WaitForSeconds(.3f);view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"slope-after.png"));
            Debug.Log("SNOW_SLOPE face="+bx+","+bz+" drop="+best+" top="+top+" moved="+(v.snowMovedVolume-moved0).ToString("F1")+" awake="+v.SnowAwake);
            if(v.snowMovedVolume-moved0<3)throw new Exception("Snow on the undercut face did not move");
        }
        void CaptureJpg(string path,int w,int h)
        {
            var target=new RenderTexture(w,h,24);target.Create();
            var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=target};UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,request);
            var previous=RenderTexture.active;RenderTexture.active=target;var output=new Texture2D(w,h,TextureFormat.RGB24,false);output.ReadPixels(new Rect(0,0,w,h),0,0);output.Apply();
            File.WriteAllBytes(path,output.EncodeToJPG(82));RenderTexture.active=previous;target.Release();Destroy(target);Destroy(output);
        }
        // Records a frame sequence of a player-style beam carving under a snowy mountain face, for review.
        public IEnumerator SnowSlopeRecording(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;v.snowSliding=true;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/SnowPhysics/frames");if(Directory.Exists(directory))Directory.Delete(directory,true);Directory.CreateDirectory(directory);
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            int bx=-1,bz=-1,best=0;for(int z=222;z<VolumeWorld.NZ-6;z+=2)for(int x=12;x<180;x+=2){if(x>=56&&x<=146&&z<=108)continue;int t=Top(x,z),lo=Top(x-3,z);if(t<8||lo<0)continue;var cap=v.Get(x,t+1,z).snow>.3f?v.Get(x,t+1,z):v.Get(x,t,z);if(cap.snow<.3f)continue;int d=t-lo;if(d>best&&d<14){best=d;bx=x;bz=z;}}
            int top=Top(bx,bz);Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));
            var look=Cell(bx,top-2,bz);var eye=look+new Vector3(-12,3,-7);view.transform.position=eye;view.transform.LookAt(look);
            int lowest=Mathf.Max(0,top-best+1);var origin=Cell(bx-4,lowest+1,bz);
            var beamGo=new GameObject("Recording beam");var beam=beamGo.AddComponent<LineRenderer>();beam.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));beam.material.color=new Color(1,.55f,.15f);beam.startWidth=.12f;beam.endWidth=.3f;beam.positionCount=2;beam.enabled=false;
            int frame=0;void Shot(){CaptureJpg(Path.Combine(directory,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            for(int i=0;i<6;i++){yield return null;Shot();}
            for(int i=0;i<120;i++){
                float melted=v.Heat(origin,Vector3.right,9,1.4f,4,false);beam.enabled=true;beam.SetPosition(0,origin+new Vector3(-1.5f,-.4f,0));beam.SetPosition(1,v.Trace(origin,Vector3.right,9,out var hit,out _)?hit:origin+Vector3.right*9);
                g.Tick(.1f);world.landscape.Sync(g.state);yield return null;if(i<70||i%3==0)Shot();
            }
            beam.enabled=false;
            for(int i=0;i<200&&(v.SnowAwake>0||i<20);i++){g.Tick(.1f);world.landscape.Sync(g.state);yield return null;Shot();}
            world.landscape.Sync(g.state,true);for(int i=0;i<8;i++){yield return null;Shot();}
            Destroy(beamGo);Debug.Log("SNOW_REC frames="+frame+" moved="+v.snowMovedVolume.ToString("F1"));
        }
        // Melts one pillar of the lab's ice bridge in real time: the unsupported end breaks off, falls, lands and is
        // then melted on the ground. Meant to be watched in a visible editor window.
        public IEnumerator IceBridgeScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;SnowLab.Build(v);v.structuralCollapse=true;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/IcePhysics");Directory.CreateDirectory(directory);
            int f=Mathf.CeilToInt(v.GroundHeight(38,89));Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));
            var eye=Cell(41,f+10,7);var look=Cell(51,f+3,18);void Aim(){view.transform.position=eye;view.transform.LookAt(look);}
            Aim();for(float t=0;t<1.5f;t+=Time.deltaTime){yield return null;}CaptureWorldFrame(Path.Combine(directory,"bridge-before.png"));
            double gridBefore=0;foreach(var e in v.edits)gridBefore+=e.Value.ice;
            float worst=0,sum=0,worstSync=0;int frames=0;string phase="melt",worstAt="";bool skipNext=false;string[] samplers={"FixedUpdate.PhysicsFixedUpdate","PostLateUpdate.FinishFrameRendering","Update.ScriptRunBehaviourUpdate","PreLateUpdate.ScriptRunBehaviourLateUpdate","Physics.Simulate","Physics.Processing","Physics.UpdateBodies","PostLateUpdate.UpdateAllRenderers","Shader.CreateGPUProgram","Mesh.Bake PhysX CollisionData"};var recorders=new UnityEngine.Profiling.Recorder[samplers.Length];for(int r=0;r<samplers.Length;r++){recorders[r]=UnityEngine.Profiling.Recorder.Get(samplers[r]);recorders[r].enabled=true;}
            int gcSeen=System.GC.CollectionCount(0);int gcLast=System.GC.CollectionCount(1);void Frame(){float dt=Time.unscaledDeltaTime;int gc=System.GC.CollectionCount(0),gc1=System.GC.CollectionCount(1);bool collected=gc!=gcSeen;bool big=gc1!=gcLast;gcSeen=gc;gcLast=gc1;if(frames++<3||skipNext){skipNext=false;return;}if(dt>worst){var rs="";for(int r=0;r<samplers.Length;r++)if(recorders[r].isValid&&recorders[r].elapsedNanoseconds>5000000)rs+=" "+samplers[r]+"="+(recorders[r].elapsedNanoseconds/1000000)+"ms";worst=dt;worstAt=phase+"#"+frames+rs+(collected?" gc0":"")+(big?" gc1":"")+" bodies="+v.fragments.Count+" t="+Time.time.ToString("F2");}sum+=dt;}
            float worstTick=0;void Tick(float dt){var sw=System.Diagnostics.Stopwatch.StartNew();g.Tick(dt);worstTick=Mathf.Max(worstTick,(float)sw.Elapsed.TotalMilliseconds);}
            void Sync(){var sw=System.Diagnostics.Stopwatch.StartNew();world.landscape.Sync(g.state);worstSync=Mathf.Max(worstSync,(float)sw.Elapsed.TotalMilliseconds);}
            // Baseline: the same scene with nothing breaking, to tell engine hitches from fracture cost.
            phase="idle";for(float t=0;t<5;t+=Time.deltaTime){Tick(Mathf.Min(.1f,Time.deltaTime));Sync();Aim();yield return null;Frame();}float idleWorst=worst;string idleAt=worstAt;worst=0;sum=0;frames=3;phase="melt";
            // Melt the far pillar from the bottom up over about three seconds.
            var pillar=new System.Collections.Generic.List<int>();for(int y=f;y<f+5;y++)for(int z=95;z<=96;z++)for(int x=50;x<=52;x++)pillar.Add(VolumeWorld.Id(x,y,z));
            int next=0;float clock=0;
            while(next<pillar.Count){clock+=Time.deltaTime;while(next<pillar.Count&&next<clock*10)v.MeltCell(pillar[next++],1000);Tick(.1f);Sync();Aim();yield return null;Frame();}
            int collapsedFragments=v.fragments.Count;
            for(float t=0;t<7;t+=Time.deltaTime){Tick(Mathf.Min(.1f,Time.deltaTime));Sync();Aim();phase="fall";if(t>1.2f&&t<1.3f){CaptureWorldFrame(Path.Combine(directory,"bridge-falling.png"));skipNext=true;}yield return null;Frame();}
            CaptureWorldFrame(Path.Combine(directory,"bridge-landed.png"));skipNext=true;phase="clean";
            // Clean the fallen ice where it landed.
            double removedBefore=v.removedByRegion[0];var above=Cell(51,f+9,21);
            for(float t=0;t<3;t+=Time.deltaTime){v.Heat(above,Vector3.down,12,1.6f,30,false);Tick(Mathf.Min(.1f,Time.deltaTime));Sync();Aim();yield return null;Frame();}
            world.landscape.Sync(g.state,true);for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;CaptureWorldFrame(Path.Combine(directory,"bridge-cleaned.png"));
            Debug.Log("ICE_BRIDGE worstTickMs="+worstTick.ToString("F1")+" idleWorstMs="+(idleWorst*1000).ToString("F1")+" ("+idleAt+") structureWorstMs="+v.structureWorstMs.ToString("F2")+" worstSyncMs="+worstSync.ToString("F1")+" checks="+v.structureChecks+" pending="+v.PendingStructure+" liveFragments="+v.fragments.Count+" slab="+v.Get(51,f+5,95).ice+" f="+f+" fragments="+collapsedFragments+" collapses="+v.structureCollapses+" embedded="+world.landscape.volumetric.EmbeddedFragments+" cleaned="+(v.removedByRegion[0]-removedBefore).ToString("F1")+" avgFrameMs="+(sum/Mathf.Max(1,frames)*1000).ToString("F1")+" worstFrameMs="+(worst*1000).ToString("F1")+" at "+worstAt);
            if(v.structureCollapses==0)throw new Exception("The bridge did not break");if(v.removedByRegion[0]-removedBefore<1)throw new Exception("Fallen ice could not be cleaned");
        }
        // Diagnostic: undercuts every structure of the demo snow lab with real heat and records before/after frames.
        public IEnumerator SnowLabScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;SnowLab.Build(v);v.snowSliding=true;v.structuralCollapse=true;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/SnowPhysics");Directory.CreateDirectory(directory);
            int f=Mathf.CeilToInt(v.GroundHeight(38,89));Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));
            var eye=Cell(38,f+9,1);var look=Cell(38,f+3,17);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"snow-lab-before.png"));
            double snowBefore=0;for(int z=SnowLab.MinZ;z<=SnowLab.MaxZ;z++)for(int x=SnowLab.MinX;x<=SnowLab.MaxX;x++)for(int y=0;y<VolumeWorld.NY;y++)snowBefore+=v.Get(x,y,z).snow;
            // Undercut: pillar base, ledge overhang, top steps, and the wall holding the banked snow.
            for(int z=83;z<=85;z++)for(int x=31;x<=33;x++)for(int y=f;y<f+3;y++)v.MeltCell(VolumeWorld.Id(x,y,z),1000);
            for(int z=83;z<=87;z++)for(int x=37;x<=39;x++)v.MeltCell(VolumeWorld.Id(x,f+6,z),1000);
            for(int z=91;z<=94;z++)for(int y=f+3;y<f+7;y++)v.MeltCell(VolumeWorld.Id(30,y,z),1000);
            for(int z=91;z<=95;z++)for(int y=f;y<f+6;y++)v.MeltCell(VolumeWorld.Id(46,y,z),1000);
            float until=Time.realtimeSinceStartup+40;int ticks=0;
            while(Time.realtimeSinceStartup<until&&(ticks<20||v.SnowAwake>0||v.PendingSupport>0||v.fragments.Count>0)){g.Tick(.1f);world.landscape.Sync(g.state);ticks++;yield return null;}
            world.landscape.Sync(g.state,true);yield return new WaitForSeconds(.5f);world.landscape.Sync(g.state,true);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"snow-lab-after.png"));
            double snowAfter=0;for(int z=SnowLab.MinZ-3;z<=SnowLab.MaxZ+3;z++)for(int x=SnowLab.MinX-3;x<=SnowLab.MaxX+3;x++)for(int y=0;y<VolumeWorld.NY;y++)snowAfter+=v.Get(x,y,z).snow;
            // Floating means snow above the cut with nothing under it. Snow that slid off and piled up on a full
            // column (the cut refilled) rests on the ground and is not floating.
            bool Hangs(int x,int z)=>v.Get(x,f+7,z).Total>.001f&&v.Get(x,f+6,z).Total<=.001f;
            bool floating=false;for(int z=83;z<=87;z++)for(int x=37;x<=39;x++)floating|=Hangs(x,z);for(int z=83;z<=85;z++)for(int x=31;x<=33;x++)floating|=Hangs(x,z);
            Debug.Log("SNOW_LAB ticks="+ticks+" before="+snowBefore.ToString("F2")+" after="+snowAfter.ToString("F2")+" moved="+v.snowMovedVolume.ToString("F1")+" awake="+v.SnowAwake+" fragments="+v.fragments.Count+" floating="+floating);
            if(floating)throw new Exception("Snow left floating in the lab");if(v.snowMovedVolume<5)throw new Exception("Lab snow did not move");
        }
    }
}
