using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Diagnostic: undercuts every structure of the demo snow lab with real heat and records before/after frames.
        public IEnumerator SnowLabScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);yield return null;
            var g=session.authority;var v=g.state.volume;world.landscape.Sync(g.state,true);toolRoot.gameObject.SetActive(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/SnowPhysics");Directory.CreateDirectory(directory);
            int f=Mathf.CeilToInt(v.GroundHeight(38,17));Vector3 Cell(int x,int y,int z)=>VolumeWorld.Center(VolumeWorld.Id(x,y,z));
            var eye=Cell(38,f+9,1);var look=Cell(38,f+3,17);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"snow-lab-before.png"));
            double snowBefore=0;for(int z=SnowLab.MinZ;z<=SnowLab.MaxZ;z++)for(int x=SnowLab.MinX;x<=SnowLab.MaxX;x++)for(int y=0;y<VolumeWorld.NY;y++)snowBefore+=v.Get(x,y,z).snow;
            // Undercut: pillar base, ledge overhang, top steps, and the wall holding the banked snow.
            for(int z=11;z<=13;z++)for(int x=31;x<=33;x++)for(int y=f;y<f+3;y++)v.MeltCell(VolumeWorld.Id(x,y,z),1000);
            for(int z=11;z<=15;z++)for(int x=37;x<=39;x++)v.MeltCell(VolumeWorld.Id(x,f+6,z),1000);
            for(int z=19;z<=22;z++)for(int y=f+3;y<f+7;y++)v.MeltCell(VolumeWorld.Id(30,y,z),1000);
            for(int z=19;z<=23;z++)for(int y=f;y<f+6;y++)v.MeltCell(VolumeWorld.Id(46,y,z),1000);
            float until=Time.realtimeSinceStartup+40;int ticks=0;
            while(Time.realtimeSinceStartup<until&&(ticks<20||v.SnowAwake>0||v.PendingSupport>0||v.fragments.Count>0)){g.Tick(.1f);world.landscape.Sync(g.state);ticks++;yield return null;}
            world.landscape.Sync(g.state,true);yield return new WaitForSeconds(.5f);world.landscape.Sync(g.state,true);
            view.transform.position=eye;view.transform.LookAt(look);yield return null;CaptureWorldFrame(Path.Combine(directory,"snow-lab-after.png"));
            double snowAfter=0;for(int z=SnowLab.MinZ-3;z<=SnowLab.MaxZ+3;z++)for(int x=SnowLab.MinX-3;x<=SnowLab.MaxX+3;x++)for(int y=0;y<VolumeWorld.NY;y++)snowAfter+=v.Get(x,y,z).snow;
            bool floating=false;for(int z=11;z<=15;z++)for(int x=37;x<=39;x++)floating|=v.Get(x,f+7,z).Total>.001f;for(int z=11;z<=13;z++)for(int x=31;x<=33;x++)floating|=v.Get(x,f+7,z).Total>.001f;
            Debug.Log("SNOW_LAB ticks="+ticks+" before="+snowBefore.ToString("F2")+" after="+snowAfter.ToString("F2")+" moved="+v.snowMovedVolume.ToString("F1")+" awake="+v.SnowAwake+" fragments="+v.fragments.Count+" floating="+floating);
            if(floating)throw new Exception("Snow left floating in the lab");if(v.snowMovedVolume<5)throw new Exception("Lab snow did not move");
        }
    }
}
