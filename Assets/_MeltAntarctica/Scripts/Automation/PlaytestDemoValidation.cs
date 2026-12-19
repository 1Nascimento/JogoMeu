using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Runs the real demo world: no retired snow-only machine may exist, both breakers must
        // extract real ice, the map must open and zoom, and an area edit must survive a save.
        public IEnumerator PlaytestDemoScenario(){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);smokeEnd=float.MaxValue;yield return null;
            var g=session.authority;var a=g.Automation.State;
            foreach(var m in a.machines)if(MachineState.Retired(m.kind))throw new Exception("Retired machine in demo: "+m.kind);
            var basic=a.machines.Find(m=>m.kind==MachineKind.Breaker);var advanced=a.machines.Find(m=>m.kind==MachineKind.AdvancedBreaker);
            if(basic==null||advanced==null)throw new Exception("Demo breakers missing");
            bool basicWorked=false,advancedWorked=false;double startIce=a.extractedIce,startWater=a.waterProduced;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/SnowRemoval");Directory.CreateDirectory(directory);toolRoot.gameObject.SetActive(false);
            view.transform.position=new Vector3(0,2.2f,24);view.transform.LookAt(new Vector3(8,4,44));CaptureWorldFrame(Path.Combine(directory,"demo-start.png"));
            for(int i=0;i<4000;i++){
                g.Tick(.1f);world.automation.Sync(g.state);Physics.SyncTransforms();basicWorked|=basic.mode==MachineMode.Working;advancedWorked|=advanced.mode==MachineMode.Working;
                if(i%4==0){world.landscape.Sync(g.state);yield return null;}
                if(i%1000==0)Debug.Log("DEMO_BREAKERS t="+(i*.1f)+" basic="+basic.message+" cargo="+basic.cargo+" advanced="+advanced.message+" cargo="+advanced.cargo+" ice="+a.extractedIce);
                if(basicWorked&&advancedWorked&&a.extractedIce>startIce+.05&&i>600)break;
            }
            view.transform.position=new Vector3(0,2.2f,24);view.transform.LookAt(new Vector3(8,4,44));CaptureWorldFrame(Path.Combine(directory,"demo-end.png"));
            OpenAutomationMap(basic.id,true);UpdateAutomationMap();mapView.Scroll(-5);mapView.Animate(.2f);if(mapView.zoom<=1)throw new Exception("Map zoom did not update");CloseAutomationMap();panel="capture";
            var area=new Vector3(basic.area.x+2,0,basic.area.z);if(!g.Apply(0,new Command{kind="auto/area",value=basic.id,position=area,radius=5}))throw new Exception("Live area edit refused");
            string file=Path.Combine(directory,"roundtrip.json");SaveStore.Write(file,g.state);var saved=SaveStore.Read(file);if(saved==null||saved.automation.Find(basic.id).area!=basic.area)throw new Exception("Area persistence failed");
            Debug.Log("DEMO_BREAKERS_RESULT basicWork="+basicWorked+" advancedWork="+advancedWorked+" ice="+(a.extractedIce-startIce)+" water="+(a.waterProduced-startWater));
            if(!basicWorked||!advancedWorked||a.extractedIce<=startIce)throw new Exception("Demo breaker work regression");
        }
    }
}
