using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        public IEnumerator PlaytestDemoScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);smokeEnd=float.MaxValue;yield return null;
            var g=session.authority;var a=g.Automation.State;var basic=a.machines.Find(m=>m.kind==MachineKind.Vacuum);var advanced=a.machines.Find(m=>m.kind==MachineKind.AdvancedVacuum);bool basicWorked=false,advancedWorked=false;float unsupported=0;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/PlaytestFixes");Directory.CreateDirectory(directory);toolRoot.gameObject.SetActive(false);
            view.transform.position=new Vector3(0,2.2f,24);view.transform.LookAt(new Vector3(8,4,44));CaptureWorldFrame(Path.Combine(directory,"demo-start.png"));
            for(int i=0;i<6000;i++){
                g.Tick(.1f);world.automation.Sync(g.state);Physics.SyncTransforms();basicWorked|=basic.mode==MachineMode.Working;advancedWorked|=advanced.mode==MachineMode.Working;
                foreach(var m in new[]{basic,advanced}){var n=m.surfaceNormal.normalized;bool contact=world.automation.CrawlerSurface(m.position+n*.95f,-n,1.25f,out _,out var normal)&&Vector3.Angle(n,normal)<30;if(!contact&&m.boost<.1f&&m.climbing)unsupported+=.1f;}
                if(i%4==0){world.landscape.Sync(g.state);yield return null;}
                if(i%1000==0)Debug.Log("DEMO_CRAWLER t="+(i*.1f)+" basic="+basic.message+" pos="+basic.position+" cargo="+basic.cargo+" advanced="+advanced.message+" pos="+advanced.position+" cargo="+advanced.cargo);
            }
            view.transform.position=new Vector3(0,2.2f,24);view.transform.LookAt(new Vector3(8,4,44));CaptureWorldFrame(Path.Combine(directory,"demo-end.png"));
            Debug.Log("DEMO_CRAWLER_RESULT basicWork="+basicWorked+" advancedWork="+advancedWorked+" unsupportedSeconds="+unsupported+" snow="+a.collectedSnow);
            if(!basicWorked||!advancedWorked||unsupported>3)throw new Exception("Demo crawler work/contact regression");
        }
    }
}
