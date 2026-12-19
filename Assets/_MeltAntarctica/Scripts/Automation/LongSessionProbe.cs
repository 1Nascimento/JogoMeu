using System.Collections;
using System.Diagnostics;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Diagnostic: runs the demo for six simulated minutes, with a player melting the terrain, and logs how the
        // cost of each frame stage evolves. Used to catch costs that grow with play time.
        public IEnumerator LongSessionProbe(int minutes=6){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var w=g.Player(0);w.tool=4;w.owned=31;w.energy=1e9f;var sw=new Stopwatch();
            double tick=0,auto=0,land=0,physics=0;int frames=0;float angle=0;
            for(int i=0;i<minutes*600;i++){
                // A worker sweeping the flamethrower along the mountain bases undercuts slopes, as real play does.
                angle+=.02f;w.position=new Vector3(Mathf.Sin(angle*.37f)*60,1.2f,22+Mathf.Sin(angle*.11f)*6);w.yaw=Mathf.Sin(angle)*60;w.pitch=8;w.heating=true;w.energy=1e6f;
                sw.Restart();g.Tick(.1f);tick+=sw.Elapsed.TotalMilliseconds;
                sw.Restart();world.automation.Sync(g.state);auto+=sw.Elapsed.TotalMilliseconds;
                sw.Restart();world.landscape.Sync(g.state);land+=sw.Elapsed.TotalMilliseconds;
                physics+=Time.unscaledDeltaTime*1000;frames++;
                yield return null;
                if((i+1)%600==0){var v=g.state.volume;UnityEngine.Debug.Log("PERF_MINUTE m="+((i+1)/600)+" tick="+(tick/frames).ToString("F2")+" automation="+(auto/frames).ToString("F2")+" landscape="+(land/frames).ToString("F2")+" frame="+(physics/frames).ToString("F2")+" fragments="+v.fragments.Count+" edits="+v.Encode().Length+" bodies="+Object.FindObjectsByType<Rigidbody>().Length+" colliders="+Object.FindObjectsByType<Collider>().Length+" melted="+w.meltedVolume.ToString("F0")+" seeds="+v.PendingSupport+" snowAwake="+v.SnowAwake+" snowMoved="+v.snowMovedVolume.ToString("F0"));tick=auto=land=physics=0;frames=0;}
            }
        }
    }
}
