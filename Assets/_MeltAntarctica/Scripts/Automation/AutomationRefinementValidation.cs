using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        public bool RefinementPassed{get;private set;}
        public IEnumerator RefinementScenario(bool captures)
        {
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);smokeEnd=float.MaxValue;yield return null;
            if(session?.authority==null||world==null)throw new Exception("Demo did not start");
            var g=session.authority;toolRoot.gameObject.SetActive(false);world.automation.SetEffects(settings.effects,view);world.automation.Sync(g.state);Physics.SyncTransforms();
            string directory=Path.Combine(Application.dataPath,"../../TestResults/AutomationRefinement");Directory.CreateDirectory(directory);
            void Shot(string file,Vector3 pos,Vector3 aim){if(!captures)return;view.transform.position=pos;view.transform.LookAt(aim);world.automation.SetEffects(settings.effects,view);world.automation.Sync(session.authority.state);CaptureWorldFrame(Path.Combine(directory,file));}
            Shot("water-front.png",AutomationDemo.Floor(20,3)+Vector3.up*1.7f,AutomationDemo.Floor(20,12)+Vector3.up*1.25f);
            foreach(var kind in new[]{MachineKind.Tank,MachineKind.Purifier,MachineKind.WaterMelter,MachineKind.SnowStation,MachineKind.Seller,MachineKind.Splitter,MachineKind.Pipe,MachineKind.Vacuum}){
                var machine=g.state.automation.machines.Find(m=>m.kind==kind);Shot("model-"+kind+".png",machine.position+new Vector3(-2.8f,2.5f,-3.6f),machine.position+Vector3.up*(kind==MachineKind.Tank?1.4f:1));
            }
            for(int i=0;i<800;i++){
                if(i==600){if(g.state.automation.waterSold!=0)throw new Exception("Water sold without manual authorization");foreach(var terminal in g.state.automation.machines)if(terminal.kind==MachineKind.Seller){g.Player(0).position=terminal.position+Vector3.up;if(!g.Apply(0,new Command{kind="auto/sale",value=terminal.id}))throw new Exception("Manual sale refused");}}
                g.Tick(.1f);world.automation.Sync(g.state);if(i%10==0){world.landscape.Sync(g.state,true);yield return null;}
                foreach(var m in g.state.automation.machines)if(m.IsRobot){if(m.airborne)throw new Exception("Airborne rover "+m.id);if(!(m.IsVacuum&&m.climbing)&&world.automation.SupportGround(m.position,out var floor,out _)&&m.position.y-floor.y>.08f)throw new Exception("Floating rover "+m.id);}
            }
            if(captures)foreach(var robot in g.state.automation.machines)if(robot.IsRobot){ScenarioCamera(robot);world.automation.SetEffects(settings.effects,view);world.automation.Sync(g.state);CaptureWorldFrame(Path.Combine(directory,"grounded-"+robot.kind+".png"));}
            Shot("connected-line.png",AutomationDemo.Floor(14,5)+Vector3.up*4.3f,AutomationDemo.Floor(20,10.2f)+Vector3.up*.8f);
            int logical=0;foreach(var m in g.state.automation.machines)if(m.IsWater&&!m.packed){if(m.output!=0)logical++;if(m.alternate!=0)logical++;}
            foreach(var m in g.state.automation.machines)if(m.output!=0){var target=g.state.automation.Find(m.output);if(!AutomationPlumbing.TryPath(m,target,0,world.automation.ConnectionClear,out _,out var reason))Debug.Log("REFINEMENT_LINK_BLOCKED #"+m.id+" → #"+target.id+" "+reason);}
            bool connected=world.automation.PhysicalConnectionCount==logical,water=g.state.automation.waterProduced>0&&g.state.automation.waterPurified>0&&g.state.automation.waterSold>0;
            var before=g.state.automation;var cleanStorage=before.machines.Find(m=>m.kind==MachineKind.Tank&&m.pureWater>0);if(cleanStorage==null||cleanStorage.pureWater<=0)throw new Exception("Demo clean water storage missing");var filter=before.machines.Find(m=>m.kind==MachineKind.Purifier);if(filter.processedLitres<=0||Math.Abs(filter.processedLitres-before.waterPurified)>.00001)throw new Exception("Purifier cumulative indicator mismatch");Debug.Log("DEMO_WATER cleanStock="+cleanStorage.pureWater+" purifierCumulative="+filter.processedLitres);double held=0;foreach(var m in before.machines)held+=m.rawWater+m.pureWater;string save=Path.Combine(directory,"roundtrip.json");SaveStore.Write(save,g.state);var loaded=SaveStore.Read(save);if(loaded==null)throw new Exception("Refinement save reload failed");double restored=0;foreach(var m in loaded.automation.machines)restored+=m.rawWater+m.pureWater;if(Math.Abs(held-restored)>.00001)throw new Exception("Water changed on reload");
            StopGame();yield return null;var next=new Expedition();next.state=loaded;RunFixture(next);yield return null;panel="capture";if(toolRoot!=null)toolRoot.gameObject.SetActive(false);world.automation.Sync(next.state);Physics.SyncTransforms();
            Shot("after-reload.png",AutomationDemo.Floor(20,3)+Vector3.up*1.7f,AutomationDemo.Floor(20,12)+Vector3.up*1.25f);
            foreach(var m in loaded.automation.machines){if(m.output!=0&&!AutomationPlumbing.TryPath(m,loaded.automation.Find(m.output),0,world.automation.ConnectionClear,out _,out var reason))Debug.Log("REFINEMENT_RELOAD_BLOCKED #"+m.id+" "+reason);if(m.alternate!=0&&!AutomationPlumbing.TryPath(m,loaded.automation.Find(m.alternate),1,world.automation.ConnectionClear,out _,out var alternateReason))Debug.Log("REFINEMENT_ALTERNATE_BLOCKED #"+m.id+" "+alternateReason);}
            RefinementPassed=connected&&water&&world.automation.PhysicalConnectionCount==logical;
            Debug.Log("REFINEMENT_RESULT "+RefinementPassed+" links="+world.automation.PhysicalConnectionCount+"/"+logical+" produced="+before.waterProduced+" purified="+before.waterPurified+" sold="+before.waterSold+" groundedRobots=6 reload=True");
            if(!RefinementPassed)throw new Exception("Physical plumbing or water chain incomplete");
        }
        IEnumerator CaptureRefinementGuard(){var scenario=RefinementScenario(true);while(true){bool more=false;Exception error=null;try{more=scenario.MoveNext();}catch(Exception e){error=e;}if(error!=null){Debug.LogException(error);Application.Quit(3);yield break;}if(!more)break;yield return scenario.Current;}Application.Quit(0);}
    }
}
