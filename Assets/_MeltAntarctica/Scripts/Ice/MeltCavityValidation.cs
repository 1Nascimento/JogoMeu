using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Real-time check of melting on flat ground and on a mountain face: a beam held and swept along a short line
        // must carve a smooth trough, expose the ice under the snow layer, leave no floating specks and keep the
        // collider on the drawn surface. Frames go to TestResults/MeltCavity for review.
        static float Median(List<float> values){if(values.Count==0)return 0;var copy=new List<float>(values);copy.Sort();return copy[copy.Count/2];}
        public IEnumerator MeltCavityScenario(bool record=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            // Only the beam may melt here: the demo's car and drones work right next to the flat site.
            foreach(var m in g.state.automation.machines)m.on=false;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/MeltCavity"),frames=Path.Combine(directory,"frames");
            Directory.CreateDirectory(directory);if(record){if(Directory.Exists(frames))Directory.Delete(frames,true);Directory.CreateDirectory(frames);}
            int frame=0;void Shot(){if(record)CaptureJpg(Path.Combine(frames,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            bool Pristine(int x,int z){for(int dz=-6;dz<=6;dz++)for(int dx=-6;dx<=6;dx++){int t=Top(x+dx,z+dz);if(t<0)return false;}return true;}
            // Flat: level snow over at least three metres of ice. Mountain: the steepest snowy face.
            int fx=-1,fz=-1,mx=-1,mz=-1,steepest=0;
            for(int z=112;z<VolumeWorld.NZ-8;z+=3)for(int x=16;x<176;x+=3){
                if(x>=50&&x<=150&&z<=40)continue;int t=Top(x,z);if(t<6||!Pristine(x,z))continue;
                if(v.Get(x,t,z).snow<.3f||v.Get(x,t-3,z).ice<.6f)continue;
                int spread=0;for(int d=-4;d<=4;d+=4)spread=Mathf.Max(spread,Mathf.Max(Mathf.Abs(Top(x+d,z)-t),Mathf.Abs(Top(x,z+d)-t)));
                if(spread<=1&&fx<0){fx=x;fz=z;}
                int drop=t-Top(x-3,z);if(drop>steepest&&drop<10){steepest=drop;mx=x;mz=z;}
            }
            if(fx<0||mx<0)throw new Exception("No flat or mountain site found (flat "+fx+","+fz+" mountain "+mx+","+mz+")");
            var beamGo=new GameObject("Melt beam");var beam=beamGo.AddComponent<LineRenderer>();beam.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));beam.material.color=new Color(1,.55f,.15f);beam.startWidth=.1f;beam.endWidth=.28f;beam.positionCount=2;beam.enabled=false;
            var report=new List<string>();
            IEnumerator Site(string name,int cx,int cz,Vector3 approach){
                Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));int top=Top(cx,cz);
                Vector3 centre=Cell(cx,top,cz)+Vector3.up*.5f,side=Vector3.Cross(Vector3.up,approach).normalized;
                var eye=centre-approach*9+Vector3.up*6+side*3;void Aim(){view.transform.position=eye;view.transform.LookAt(centre+Vector3.down*1.2f);}
                float Surface(Vector3 at){return v.Trace(at+Vector3.up*20,Vector3.down,40,out var hit,out _)?hit.y:float.NaN;}
                float before=Surface(centre);float[] baseline=new float[9];for(int k=0;k<=8;k++)baseline[k]=Surface(Vector3.Lerp(centre-side*2,centre+side*2,k/8f));
                float Deepest(){float d=0;for(int k=0;k<=8;k++)d=Mathf.Max(d,baseline[k]-Surface(Vector3.Lerp(centre-side*2,centre+side*2,k/8f)));return d;}
                Aim();for(int i=0;i<10;i++){yield return null;Shot();}CaptureWorldFrame(Path.Combine(directory,name+"-before.png"));
                // Sweep the beam back and forth along a 4 m line, like a player working a trench.
                float elapsed=0,depthEarly=0,worstTick=0;var ticks=new List<float>();var start=centre-side*2;var end=centre+side*2;
                while(elapsed<9){
                    float dt=Mathf.Min(.1f,Time.deltaTime);elapsed+=dt;float s=Mathf.PingPong(elapsed*.5f,1);var target=Vector3.Lerp(start,end,s);
                    var origin=target-approach*2.5f+Vector3.up*5;var dir=(target-origin).normalized;
                    var clock=System.Diagnostics.Stopwatch.StartNew();v.Heat(origin,dir,16,1.3f,dt*45,true);g.Tick(dt);world.landscape.Sync(g.state);float spent=(float)clock.Elapsed.TotalMilliseconds;if(elapsed>.5f)worstTick=Mathf.Max(worstTick,spent);ticks.Add(spent);
                    beam.enabled=true;beam.SetPosition(0,origin);beam.SetPosition(1,v.Trace(origin,dir,16,out var hit,out _)?hit:target);
                    if(depthEarly==0&&elapsed>=3)depthEarly=Deepest();
                    Aim();yield return null;Shot();
                }
                beam.enabled=false;world.landscape.Sync(g.state,true);for(int i=0;i<20;i++){Aim();yield return null;Shot();}
                CaptureWorldFrame(Path.Combine(directory,name+"-after.png"));
                // Close-up of the cavity, like a player standing at its edge.
                var close=centre-approach*3.2f+Vector3.up*2.6f+side*.8f;for(int i=0;i<12;i++){view.transform.position=close;view.transform.LookAt(centre+Vector3.down*1.4f);yield return null;Shot();}
                CaptureWorldFrame(Path.Combine(directory,name+"-close.png"));Aim();
                float depth=Deepest();float centreDepth=before-Surface(centre);
                // Smoothness: the floor along the trench has no steps or spikes.
                float worstKink=0;float a=Surface(start),b=Surface(Vector3.Lerp(start,end,.125f));for(int k=2;k<=8;k++){float c=Surface(Vector3.Lerp(start,end,k/8f));worstKink=Mathf.Max(worstKink,Mathf.Abs(a-2*b+c));a=b;b=c;}
                // Specks: mass cells with no neighbour, near the trench.
                int specks=0,ice=0,snow=0;for(int z=cz-7;z<=cz+7;z++)for(int y=Mathf.Max(0,top-10);y<=Mathf.Min(VolumeWorld.NY-1,top+4);y++)for(int x=cx-7;x<=cx+7;x++){if(!VolumeWorld.Valid(x,y,z))continue;int id=VolumeWorld.Id(x,y,z);if(v.Get(id).Total<=0)continue;bool alone=true;foreach(int n in VolumeWorld.Neighbors(id))if(v.Get(n).Total>0){alone=false;break;}if(alone)specks++;}
                // Material actually shown on the trench floor and on the untouched ground beside it.
                v.Trace(centre+Vector3.up*20,Vector3.down,40,out var floor,out _);float floorSnow=v.SurfaceSnowFraction(floor,Vector3.up);
                var aside=centre+approach.normalized*-6;v.Trace(aside+Vector3.up*20,Vector3.down,40,out var outside,out _);float outsideSnow=Mathf.Max(v.SurfaceSnowFraction(outside,Vector3.up),v.SurfaceSnowCoverage(outside,Vector3.up));
                // The collider follows the mesh: a physics ray lands on the drawn floor.
                float collider=Physics.Raycast(centre+Vector3.up*20,Vector3.down,out var physical,40)?physical.point.y:float.NaN;
                string line=name+" site="+cx+","+cz+" depth3s="+depthEarly.ToString("F2")+" depth9s="+depth.ToString("F2")+" kink="+worstKink.ToString("F2")+" specks="+specks+" floorSnow="+floorSnow.ToString("F2")+" outsideSnow="+outsideSnow.ToString("F2")+" colliderGap="+Mathf.Abs(collider-(before-centreDepth)).ToString("F2")+" worstTickMs="+worstTick.ToString("F1")+" medianTickMs="+Median(ticks).ToString("F1");
                report.Add(line);Debug.Log("MELT_CAVITY "+line);
                if(!(depth>depthEarly+.2f))throw new Exception(name+": the cavity must deepen with time ("+line+")");
                if(specks>0)throw new Exception(name+": isolated specks left ("+line+")");
                if(worstKink>1.1f)throw new Exception(name+": trench floor is not smooth ("+line+")");
                if(float.IsNaN(collider)||Mathf.Abs(collider-(before-centreDepth))>.8f)throw new Exception(name+": collider does not follow the cavity ("+line+")");
                if(outsideSnow<.45f)throw new Exception(name+": ground beside the cavity lost its snow ("+line+")");
                if(centreDepth>1.6f&&floorSnow>.45f)throw new Exception(name+": deep cavity still shows snow instead of ice ("+line+")");
            }
            yield return Site("flat",fx,fz,new Vector3(1,0,.35f).normalized);
            yield return Site("mountain",mx,mz,Vector3.right);
            Destroy(beamGo);File.WriteAllLines(Path.Combine(directory,"report.txt"),report);Debug.Log("MELT_CAVITY frames="+frame);
        }
        // A mountain top cut free: it must drop through the grid and land as terrain, visibly over several frames,
        // with no rigid slab and every chunk it crosses shown together.
        public IEnumerator MountainCapFallScenario(bool record=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/CapFall"),frames=Path.Combine(directory,"frames");
            Directory.CreateDirectory(directory);if(record){if(Directory.Exists(frames))Directory.Delete(frames,true);Directory.CreateDirectory(frames);}
            int frame=0;void Shot(){if(record)CaptureJpg(Path.Combine(frames,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            // A high, broad snowy summit: a ring and a 4 m slab are melted out under its top, leaving a cap of
            // ice and snow held by nothing, like a mountain top undercut from all sides.
            int px=-1,pz=-1,best=0;const int R=6,Gap=4;
            for(int z=112;z<VolumeWorld.NZ-8;z+=4)for(int x=16;x<176;x+=4){if(x>=50&&x<=150&&z<=112)continue;int t=Top(x,z);if(t<=best)continue;bool broad=true;for(int dz=-R-1;dz<=R+1&&broad;dz+=R+1)for(int dx=-R-1;dx<=R+1;dx+=R+1)if(Top(x+dx,z+dz)<t-4){broad=false;break;}if(broad){best=t;px=x;pz=z;}}
            if(px<0)throw new Exception("No summit found");int cut=best-4-Gap;
            int topBefore=Top(px,pz);var look=VolumeWorld.Center(VolumeWorld.Id(px,cut+2,pz));var eye=look+new Vector3(-13,best-cut+4,-9);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;Shot();
            for(int z=pz-R-1;z<=pz+R+1;z++)for(int x=px-R-1;x<=px+R+1;x++){float d=Mathf.Sqrt((x-px)*(x-px)+(z-pz)*(z-pz));if(d>R+1.2f)continue;bool ring=d>R-.5f;
                for(int y=cut;y<VolumeWorld.NY;y++)if((ring||y<cut+Gap)&&VolumeWorld.Valid(x,y,z)&&v.Get(x,y,z).Total>0)v.MeltCell(VolumeWorld.Id(x,y,z),float.MaxValue);}
            int started=0,maxAge=0;var ages=new Dictionary<Vector3Int,int>();var firstSeen=new Dictionary<Vector3Int,float>();float worst=0,maxAgeMs=0;
            for(float t=0;t<5;){float dt=Mathf.Min(.05f,Time.deltaTime);t+=dt;var clock=System.Diagnostics.Stopwatch.StartNew();g.Tick(dt);world.landscape.Sync(g.state);worst=Mathf.Max(worst,(float)clock.Elapsed.TotalMilliseconds);started=Mathf.Max(started,v.FallingMasses);
                var keep=new Dictionary<Vector3Int,int>();var keepFirst=new Dictionary<Vector3Int,float>();float now=Time.realtimeSinceStartup;foreach(var c in v.dirty){if(world.landscape.volumetric.IsPending(c))continue;int a=(ages.TryGetValue(c,out var old)?old:0)+1;keep[c]=a;maxAge=Mathf.Max(maxAge,a);if(!firstSeen.TryGetValue(c,out var first))first=now;keepFirst[c]=first;maxAgeMs=Mathf.Max(maxAgeMs,(now-first)*1000);}ages=keep;firstSeen=keepFirst;
                view.transform.position=eye;view.transform.LookAt(look);yield return null;Shot();}
            world.landscape.Sync(g.state,true);yield return null;CaptureWorldFrame(Path.Combine(directory,"cap-after.png"));
            int topAfter=Top(px,pz);string line="peak="+px+","+pz+" cut="+cut+" top="+topBefore+"->"+topAfter+" fell="+started+" stillFalling="+v.FallingMasses+" fragments="+v.fragments.Count+" maxDirtyAge="+maxAge+" maxDirtyMs="+maxAgeMs.ToString("F0")+" worstMs="+worst.ToString("F1")+" frames="+frame;
            Debug.Log("CAP_FALL "+line);File.WriteAllText(Path.Combine(directory,"report.txt"),line);
            if(started==0)throw new Exception("The cut-free top did not fall ("+line+")");
            if(v.FallingMasses>0)throw new Exception("The top never landed ("+line+")");
            if(topAfter>topBefore-2)throw new Exception("The top did not come down ("+line+")");
            if(v.fragments.Count>0)throw new Exception("A rigid slab was spawned ("+line+")");
            // In time, not only frames: before the beams were made cheaper the slowest chunk took ~235 ms (7 frames).
            if(maxAge>6&&maxAgeMs>250)throw new Exception("Chunks the mass crossed stayed out of date ("+line+")");
        }
        // The player's own flame thrower held against an ice wall in real time, swept slowly side to side. The wall
        // must recede only where the flame reaches, every frame, with nothing breaking off or popping out.
        const float StaleSeconds=.15f;
        public IEnumerator FlameMeltScenario(bool record=false,bool palms=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/FlameMelt"),frames=Path.Combine(directory,"frames");
            Directory.CreateDirectory(directory);if(record){if(Directory.Exists(frames))Directory.Delete(frames,true);Directory.CreateDirectory(frames);}
            int frame=0;void Shot(){if(record)CaptureJpg(Path.Combine(frames,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            // A steep face seen from its low side (-x).
            int bx=-1,bz=-1,best=0;for(int z=112;z<VolumeWorld.NZ-8;z+=3)for(int x=16;x<176;x+=3){if(x>=50&&x<=150&&z<=112)continue;int t=Top(x,z),lo=Top(x-4,z);if(t<8||lo<0)continue;int d=t-lo;if(d>best&&d<12){best=d;bx=x;bz=z;}}
            if(bx<0)throw new Exception("No wall found");
            var w=g.Player(0);int tool=g.tools.Length-1;int low=Top(bx-4,bz);
            var stand=VolumeWorld.Center(VolumeWorld.Id(bx-5,Mathf.Max(0,low),bz))+Vector3.up*.6f;var wall=VolumeWorld.Center(VolumeWorld.Id(bx,low+3,bz));
            var beamGo=new GameObject("Flame");var beam=beamGo.AddComponent<LineRenderer>();beam.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));beam.material.color=new Color(1,.5f,.12f);beam.startWidth=.15f;beam.endWidth=.9f;beam.positionCount=2;
            VolumetricLandscape.BuildTicks=0;VolumetricLandscape.ColliderTicks=0;VolumetricLandscape.RebuildCount=0;VolumetricLandscape.GroupRefreshes=0;VolumetricLandscape.PrepareTicks=0;int fragmentsBefore=v.fragments.Count,lagFrames=0,frames2=0,staleFrames=0,maxAge=0;var ages=new Dictionary<Vector3Int,int>();var seen=new List<Vector3Int>();float worst=0,removedTotal=0;var ticks=new List<float>();
            var since=new Dictionary<Vector3Int,float>();var keepSince=new Dictionary<Vector3Int,float>();float loopStart=Time.realtimeSinceStartup;
            for(float t=0;t<9;){
                float dt=Mathf.Min(.05f,Time.deltaTime);t+=dt;
                float yaw=Mathf.Sin(t*.7f)*22;var aim=Quaternion.Euler(0,yaw,0)*(wall-stand-Vector3.up*.65f);
                w.position=palms?stand+Vector3.ProjectOnPlane(wall-stand,Vector3.up).normalized*Mathf.Min(3,t*.35f):stand;w.tool=tool;w.energy=1000;w.reload=false;w.heating=true;w.yaw=Quaternion.LookRotation(aim).eulerAngles.y;w.pitch=Quaternion.LookRotation(aim).eulerAngles.x;if(w.pitch>180)w.pitch-=360;
                double before=v.removedByRegion[0]+v.removedByRegion[1];var clock=System.Diagnostics.Stopwatch.StartNew();
                // Exosuit-style: two palms beside the player, each heating where it points, as Exosuits does.
                if(palms){var look=Quaternion.Euler(w.pitch,w.yaw,0);var aimAt=w.position+Vector3.up*.65f+look*Vector3.forward*6;foreach(float side in new[]{-.45f,.45f}){var palm=w.position+Vector3.up*.35f+look*new Vector3(side,0,.5f);g.state.volume.Heat(palm,(aimAt-palm).normalized,8,side<0?3.2f:3.6f,dt*60*.5f,g.state.secondRegion);}}
                g.Tick(dt);world.landscape.Sync(g.state);float spent=(float)clock.Elapsed.TotalMilliseconds;if(t>.5f)worst=Mathf.Max(worst,spent);ticks.Add(spent);
                removedTotal+=(float)(v.removedByRegion[0]+v.removedByRegion[1]-before);
                var eye=w.position+Vector3.up*.65f;var dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;bool hitSomething=v.Trace(eye,dir,g.tools[tool].range,out var hit,out _);
                // Any chunk around the flame still waiting for a rebuild after this frame means a visible delay.
                // A chunk near the heat that stays dirty for several frames shows the old surface beside a new one: a seam.
                if(hitSomething){seen.Clear();foreach(var c in v.dirty){if(world.landscape.volumetric.IsPending(c))continue;var min=new Vector3(IceLandscape.MinX+c.x*8,c.y*8,IceLandscape.Front+c.z*8);float dx=Mathf.Max(0,Mathf.Max(min.x-hit.x,hit.x-min.x-8)),dy=Mathf.Max(0,Mathf.Max(min.y-hit.y,hit.y-min.y-8)),dz=Mathf.Max(0,Mathf.Max(min.z-hit.z,hit.z-min.z-8));if(dx*dx+dy*dy+dz*dz<8.5f*8.5f)seen.Add(c);}
                    var keep=new Dictionary<Vector3Int,int>();bool stale=false;float now=Time.realtimeSinceStartup;foreach(var c in seen){int a=(ages.TryGetValue(c,out var old)?old:0)+1;keep[c]=a;maxAge=Mathf.Max(maxAge,a);if(!since.TryGetValue(c,out var first))first=now;keepSince[c]=first;if(a>3&&now-first>StaleSeconds)stale=true;}ages=keep;var swap=since;since=keepSince;keepSince=swap;keepSince.Clear();if(stale&&t>.5f)staleFrames++;}
                if(hitSomething){frames2++;foreach(var c in v.dirty){var min=new Vector3(IceLandscape.MinX+c.x*8,c.y*8,IceLandscape.Front+c.z*8);if(hit.x>min.x-4&&hit.x<min.x+12&&hit.y>min.y-4&&hit.y<min.y+12&&hit.z>min.z-4&&hit.z<min.z+12){lagFrames++;break;}}}
                beam.SetPosition(0,eye+Vector3.down*.35f+Quaternion.Euler(0,w.yaw,0)*Vector3.right*.25f);beam.SetPosition(1,hitSomething?hit:eye+dir*g.tools[tool].range);
                view.transform.position=eye+Vector3.up*.3f-dir*1.2f;view.transform.rotation=Quaternion.LookRotation(dir);yield return null;Shot();
            }
            Destroy(beamGo);world.landscape.Sync(g.state,true);yield return null;CaptureWorldFrame(Path.Combine(directory,"flame-after.png"));
            int specks=0;for(int z=bz-8;z<=bz+8;z++)for(int y=Mathf.Max(0,low-2);y<Mathf.Min(VolumeWorld.NY,low+14);y++)for(int x=bx-8;x<=bx+8;x++){if(!VolumeWorld.Valid(x,y,z))continue;int id=VolumeWorld.Id(x,y,z);if(v.Get(id).Total<=0)continue;bool alone=true;foreach(int n in VolumeWorld.Neighbors(id))if(v.Get(n).Total>0){alone=false;break;}if(alone)specks++;}
            double freq=System.Diagnostics.Stopwatch.Frequency/1000.0;float framesPerRefresh=frames2/(float)Mathf.Max(1,VolumetricLandscape.GroupRefreshes),refreshMs=(Time.realtimeSinceStartup-loopStart)*1000/Mathf.Max(1,VolumetricLandscape.GroupRefreshes);string line="framesPerRefresh="+framesPerRefresh.ToString("F2")+" refreshMs="+refreshMs.ToString("F0")+" prepareMs="+(VolumetricLandscape.PrepareTicks/freq).ToString("F0")+" rebuilds="+VolumetricLandscape.RebuildCount+" buildMs="+(VolumetricLandscape.BuildTicks/freq).ToString("F0")+" colliderMs="+(VolumetricLandscape.ColliderTicks/freq).ToString("F0")+" wall="+bx+","+bz+" removed="+removedTotal.ToString("F1")+" fragments="+(v.fragments.Count-fragmentsBefore)+" specks="+specks+" lagFrames="+lagFrames+"/"+frames2+" staleFrames="+staleFrames+" maxDirtyAge="+maxAge+" worstMs="+worst.ToString("F1")+" medianMs="+Median(ticks).ToString("F1")+" frames="+frame;
            Debug.Log("FLAME_MELT "+line);File.WriteAllText(Path.Combine(directory,"report.txt"),line);
            if(removedTotal<2)throw new Exception("The flame did not melt the wall ("+line+")");
            if(v.fragments.Count>fragmentsBefore)throw new Exception("Ice broke off ("+line+")");
            if(specks>0)throw new Exception("Loose specks left ("+line+")");
            if(staleFrames>0)throw new Exception("Chunks near the heat stayed out of date, leaving seams ("+line+")");
            // Judged in time, not only frames: with a fast frame the background builds span more frames for the same
            // delay. Before the beams were made cheaper this refreshed every ~110 ms (about 2 frames); it must not
            // get slower than that.
            if(framesPerRefresh>3&&refreshMs>130)throw new Exception("The surface lagged behind the flame ("+line+")");
        }
        // The first tool, the hair dryer, held on the thin snow of the base yard and moved slowly: the hole must open
        // as a soft round bowl, not as a square shaft with straight walls. Frames go to TestResults/DryerYard.
        // A big machine beam on a big ice mountain: the flying saucer (a wide main beam and six lenses from above) or
        // the thermal car (three beams into a face). Fixed steps, so two builds melt exactly the same and can be
        // compared; the log gives where the frame goes and a fingerprint of the melted shape.
        public IEnumerator BigBeamScenario(bool saucer){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            int bx=-1,bz=-1,best=0;for(int z=112;z<VolumeWorld.NZ-12;z+=3)for(int x=16;x<176;x+=3){if(x>=50&&x<=150&&z<=112)continue;int t=Top(x,z);if(t>best){best=t;bx=x;bz=z;}}
            var top=VolumeWorld.Center(VolumeWorld.Id(bx,best,bz));var m=new MachineState{position=top+Vector3.up*14,yaw=0};
            int low=Top(bx-8,bz);var stand=VolumeWorld.Center(VolumeWorld.Id(bx-9,Mathf.Max(0,low),bz))+Vector3.up*1.5f;
            const float dt=1f/30;var sw=new System.Diagnostics.Stopwatch();double heatMs=0,tickMs=0,syncMs=0,worst=0;float removed=0;int frames=0;var all=new List<double>();
            VolumetricLandscape.PrepareTicks=0;VolumetricLandscape.BuildTicks=0;int gc0=System.GC.CollectionCount(0);
                        for(int f=0;f<240;f++){var clock=System.Diagnostics.Stopwatch.StartNew();
                sw.Restart();
                if(saucer){m.position=top+Vector3.up*14+new Vector3(Mathf.Sin(f*.02f)*4,0,Mathf.Cos(f*.017f)*3);float power=3600*dt;
                    removed+=v.Heat(AutomationEngine.SaucerEmitter(m),Vector3.down,AutomationEngine.SaucerBeamRange,6.5f,power*.4f,true,g.HeatObstacle,null,false);
                    for(int i=0;i<6;i++)removed+=v.Heat(AutomationEngine.SaucerLens(m,i),AutomationEngine.SaucerLensDirection(m,i),AutomationEngine.SaucerBeamRange,6.5f*.6f,power*.1f,true,g.HeatObstacle,null,false);}
                else{float yaw=Mathf.Sin(f*.03f)*20;var aim=(Quaternion.Euler(0,yaw,0)*(top-Vector3.up*4-stand)).normalized;
                    for(int i=0;i<3;i++){var side=Quaternion.LookRotation(aim)*new Vector3((i-1)*.6f,0,0);removed+=v.Heat(stand+side,aim,40,4.2f,260*dt/3,true,g.HeatObstacle,null,false);}}
                heatMs+=sw.Elapsed.TotalMilliseconds;
                sw.Restart();g.Tick(dt);tickMs+=sw.Elapsed.TotalMilliseconds;
                sw.Restart();world.landscape.Sync(g.state);syncMs+=sw.Elapsed.TotalMilliseconds;
                view.transform.position=saucer?top+new Vector3(-18,22,-18):stand+Vector3.up*2-aim2(stand,top)*3;view.transform.LookAt(top);
                yield return null;double spent=clock.Elapsed.TotalMilliseconds;all.Add(spent);if(f>10)worst=System.Math.Max(worst,spent);frames++;}
            world.landscape.Sync(g.state,true);
            long hash=17;double mass=0;for(int z=bz-30;z<=bz+30;z++)for(int y=0;y<VolumeWorld.NY;y++)for(int x=bx-30;x<=bx+30;x++){if(!VolumeWorld.Valid(x,y,z))continue;var c=v.Get(x,y,z);mass+=c.Total;hash=hash*31+(long)Mathf.Round(c.Total*1000)+(long)Mathf.Round(c.ice*7000);}
            all.Sort();double freq=System.Diagnostics.Stopwatch.Frequency/1000.0;
            Debug.Log("BIG_BEAM "+(saucer?"saucer":"car")+" frames="+frames+" medianMs="+all[all.Count/2].ToString("F1")+" worstMs="+worst.ToString("F1")+" heatMs/f="+(heatMs/frames).ToString("F2")+" tickMs/f="+(tickMs/frames).ToString("F2")+" syncMs/f="+(syncMs/frames).ToString("F2")+" prepareMs/f="+(VolumetricLandscape.PrepareTicks/freq/frames).ToString("F2")+" removed="+removed.ToString("F2")+" mass="+mass.ToString("F3")+" hash="+hash+" gc0="+(System.GC.CollectionCount(0)-gc0));
        }
        static Vector3 aim2(Vector3 from,Vector3 to)=>(to-from).normalized;
        public IEnumerator DryerYardScenario(bool record=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/DryerYard"),frames=Path.Combine(directory,"frames");
            Directory.CreateDirectory(directory);if(record){if(Directory.Exists(frames))Directory.Delete(frames,true);Directory.CreateDirectory(frames);}
            int frame=0;void Shot(){if(record)CaptureJpg(Path.Combine(frames,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            int sx=-1,sz=-1;for(int z=6;z<66&&sx<0;z+=2)for(int x=40;x<150;x+=2){int t=Top(x,z);if(t<0)continue;var m=v.Get(x,t,z);if(m.ice>0||m.snow<.5f)continue;bool flat=true;
                for(int dz=-4;dz<=4&&flat;dz++)for(int dx=-4;dx<=4;dx++){if(Top(x+dx,z+dz)!=t||v.Get(x+dx,t,z+dz).ice>0){flat=false;break;}}if(flat){sx=x;sz=z;break;}}
            if(sx<0)throw new Exception("No thin snow yard found");
            var centre=VolumeWorld.Center(VolumeWorld.Id(sx,Top(sx,sz),sz));centre.y=v.SurfaceHeight(centre.x,centre.z);
            var eye=centre+new Vector3(-2.2f,2.4f,-2.6f);
            var beamGo=new GameObject("Dryer");var beam=beamGo.AddComponent<LineRenderer>();beam.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));beam.material.color=new Color(1,.6f,.2f);beam.startWidth=.05f;beam.endWidth=.15f;beam.positionCount=2;
            var tool=g.tools[0];
            for(float t=0;t<24;){float dt=Mathf.Min(.05f,Time.deltaTime);t+=dt;
                // Held still for a while, then drawn slowly along a short line, like a player starting out.
                var target=centre+(t<10?Vector3.zero:new Vector3(Mathf.Sin((t-10)*.35f)*1.4f,0,0));var origin=target+new Vector3(-.6f,1.6f,-.9f);var dir=(target-origin).normalized;
                v.Heat(origin,dir,tool.range,tool.radius,dt*tool.power*3,true);g.Tick(dt);world.landscape.Sync(g.state);
                beam.SetPosition(0,origin);beam.SetPosition(1,v.Trace(origin,dir,tool.range,out var hit,out _)?hit:target);
                view.transform.position=eye;view.transform.LookAt(centre+Vector3.down*.3f);yield return null;Shot();}
            Destroy(beamGo);world.landscape.Sync(g.state,true);for(int i=0;i<10;i++){view.transform.position=eye;view.transform.LookAt(centre+Vector3.down*.3f);yield return null;Shot();}
            CaptureWorldFrame(Path.Combine(directory,"dryer-after.png"));
            view.transform.position=centre+new Vector3(0,3.2f,-.4f);view.transform.LookAt(centre);yield return null;yield return null;CaptureWorldFrame(Path.Combine(directory,"dryer-top.png"));
            Debug.Log("DRYER_YARD site="+sx+","+sz+" depth="+(centre.y-v.SurfaceHeight(centre.x,centre.z)).ToString("F2")+" frames="+frame);
        }
    }
}
