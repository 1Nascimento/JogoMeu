using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        public bool AutomationScenarioPassed{get;private set;}
        public string AutomationScenarioResult{get;private set;}
        MachineState ScenarioBuy(MachineKind kind,Vector3 position,int next=0)
        {
            // Upgraded machines are bought in their basic form and upgraded before being placed.
            var g=session.authority;var w=g.Player(0);w.position=CentralLayout.Position(CentralStation.Shop);var bought=kind==MachineKind.AdvancedPlant?MachineKind.Plant:kind==MachineKind.AdvancedBreaker?MachineKind.Breaker:kind;
            if(!g.Apply(0,new Command{kind="auto/buy",value=(int)bought}))throw new Exception("Scenario purchase "+kind);
            var item=g.state.automation.machines[g.state.automation.machines.Count-1];if(bought!=kind&&!g.Apply(0,new Command{kind="auto/upgrade",value=item.id}))throw new Exception("Scenario upgrade "+kind);w.position=position+Vector3.up;
            if(!g.Automation.CanPlace(item,position,180,0,next,out string reason))throw new Exception("Scenario placement "+kind+": "+reason);
            if(!g.Apply(0,new Command{kind="auto/place",value=item.id,position=position,yaw=180,target=next}))throw new Exception("Scenario placement rejected "+kind);
            world.automation.Sync(g.state);return item;
        }
        void ScenarioAssign(MachineState robot,MachineState plant,MachineState belt,Vector3 area)
        {
            var g=session.authority;g.Player(0).position=area+Vector3.up;
            if(!g.Apply(0,new Command{kind="auto/link",value=robot.id,target=plant.id,secondary=belt==null?0:belt.id})||!g.Apply(0,new Command{kind="auto/area",value=robot.id,position=area,radius=5}))throw new Exception("Scenario association "+robot.kind);
        }
        public IEnumerator AutomationScenario(bool captures)
        {
            smoke=true;automationDiagnostic=true;AutomationScenarioPassed=false;smokeEnd=float.MaxValue;StartGame(false,false);smokeEnd=float.MaxValue;panel="capture";Lock(false);
            string directory=Path.Combine(Application.dataPath,"../../TestResults/Automation");Directory.CreateDirectory(directory);yield return null;
            var game=session.authority;game.Player(0).money=100000;var v=game.state.volume;
            // Only the diagnostic prepares a working pad; the normal map is unchanged.
            for(int z=76;z<=95;z++)for(int x=77;x<=114;x++)for(int y=0;y<13;y++){int id=VolumeWorld.Id(x,y,z);if(v.Get(id).Total>0)v.MeltCell(id,100000);}
            world.landscape.Sync(game.state,true);yield return null;Physics.SyncTransforms();
            Vector3 Ground(float x,float z)=>new Vector3(x,IceLandscape.Bedrock(x,z),z);
            var basic=ScenarioBuy(MachineKind.Plant,Ground(-8,7));var advanced=ScenarioBuy(MachineKind.AdvancedPlant,Ground(10,6));
            var belt=ScenarioBuy(MachineKind.Belt,AutomationPorts.Inlet(basic)-Quaternion.Euler(0,180,0)*AutomationPorts.BeltLocal(1,0),basic.id);
            var belt2=ScenarioBuy(MachineKind.Belt,AutomationPorts.Inlet(advanced)-Quaternion.Euler(0,180,0)*AutomationPorts.BeltLocal(1,0),advanced.id);
            var breaker=ScenarioBuy(MachineKind.Breaker,Ground(-12.5f,11));var heavy=ScenarioBuy(MachineKind.AdvancedBreaker,Ground(4.9f,10));var station=ScenarioBuy(MachineKind.DroneStation,Ground(-3,9));if(!game.Apply(0,new Command{kind="auto/power",value=station.id,target=basic.id}))throw new Exception("Scenario station power");var melter=ScenarioBuy(MachineKind.ThermalDrone,Ground(-3,12.5f));
            ScenarioAssign(breaker,basic,belt,Ground(-8,21));ScenarioAssign(heavy,advanced,belt2,Ground(10,21));ScenarioAssign(melter,station,null,Ground(0,21));
            game.Player(0).position=CentralLayout.Spawn;body.transform.position=CentralLayout.Spawn;
            toolRoot.gameObject.SetActive(false);world.automation.SetEffects(settings.effects,view);world.automation.Sync(game.state);
            view.transform.position=new Vector3(-24,10,25);view.transform.LookAt(new Vector3(0,1,9));if(captures){CaptureWorldFrame(Path.Combine(directory,"operation-start.png"));ScenarioPortraits(directory,game.state.automation);}
            if(captures){
                game.Player(0).position=CentralLayout.Position(CentralStation.Shop);body.transform.position=game.Player(0).position;panel="autoshop";Lock(false);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"shop-ui.png"));yield return null;
                panel="automation";autoSelected=basic.id;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"control-ui.png"));yield return null;
                if(!game.Apply(0,new Command{kind="auto/buy",value=4}))throw new Exception("Preview inventory purchase failed");var pending=game.state.automation.machines[game.state.automation.machines.Count-1];
                body.transform.position=new Vector3(14,1.8f,15);game.Player(0).position=body.transform.position;view.transform.position=body.transform.position+Vector3.up*.65f;view.transform.LookAt(AutomationPorts.Inlet(belt2)-Vector3.up*.72f);yaw=view.transform.eulerAngles.y;pitch=view.transform.eulerAngles.x;if(pitch>180)pitch-=360;
                BeginPlacement(pending);previewBend=-1;previewYaw=270;BuildGhost(pending);yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"placement-ui.png"));Debug.Log("AUTOMATION_PREVIEW valid="+previewValid+" reason="+placementReason);yield return null;CancelAutomationPlacement();if(!pending.packed)throw new Exception("Preview consumed inventory");panel="capture";Lock(false);body.transform.position=CentralLayout.Spawn;game.Player(0).position=CentralLayout.Spawn;
            }
            int expectedMachines=game.state.automation.machines.Count;
            bool collected=false,transport=false,processed=false,recharged=false,cleaned=false,reloaded=false,audioSaved=false;int cycles=0;double stockAtSave=0;
            for(int i=0;i<3600;i++){
                game.Tick(.1f);world.automation.Sync(game.state);if(i%5==0)world.landscape.Sync(game.state,true);
                var data=game.state.automation;breaker=data.Find(breaker.id);basic=data.Find(basic.id);heavy=data.Find(heavy.id);advanced=data.Find(advanced.id);melter=data.Find(melter.id);
                if(breaker.battery>.28f||heavy.battery>.7f)recharged=true;
                if(!collected&&(breaker.cargo>.05||heavy.cargo>.05)){collected=true;if(captures){var robot=breaker.cargo>.05?breaker:heavy;ScenarioCamera(robot);CaptureWorldFrame(Path.Combine(directory,"mechanical-extraction.png"));}}
                if(!transport&&data.lots.Count>0){transport=true;if(captures){view.transform.position=basic.position+new Vector3(-5,3.2f,8);view.transform.LookAt(basic.position+new Vector3(0,.9f,3));CaptureWorldFrame(Path.Combine(directory,"conveyor-delivery.png"));}}
                if(data.processedIce>.01)processed=true;if(game.Player(0).meltedVolume>.01)cleaned=true;
                if(captures&&!audioSaved&&transport&&processed){audioSaved=true;view.transform.position=basic.position+new Vector3(-3.2f,1.8f,2);view.transform.LookAt(basic.position+Vector3.up);view.GetComponent<AudioListener>().enabled=false;var listening=new GameObject("Diagnostic automation audio listener");listening.transform.SetParent(view.transform,false);listening.AddComponent<AudioListener>();var probe=listening.AddComponent<StationAudioProbe>();probe.Begin();yield return new WaitForSeconds(3.5f);Debug.Log("AUTOMATION_AUDIO samples="+probe.Save(Path.Combine(directory,"operation-audio.wav")));Destroy(listening);view.GetComponent<AudioListener>().enabled=true;}
                if(!reloaded&&transport&&processed&&i>1200){
                    string file=Path.Combine(directory,"operation-save.json");SaveStore.Write(file,game.state);var loaded=SaveStore.Read(file);if(loaded==null||loaded.automation.machines.Count!=expectedMachines)throw new Exception("Automation reload failed");
                    stockAtSave=data.processedIce;double before=0,after=0;foreach(var machine in data.machines)before+=machine.stock+machine.cargo;foreach(var lot in data.lots)before+=lot.ice;foreach(var machine in loaded.automation.machines)after+=machine.stock+machine.cargo;foreach(var lot in loaded.automation.lots)after+=lot.ice;if(Math.Abs(before-after)>.00001)throw new Exception("Reload changed stored matter");
                    StopGame();yield return null;game=new Expedition();game.state=loaded;RunFixture(game);yield return null;if(toolRoot!=null)toolRoot.gameObject.SetActive(false);world.automation.SetEffects(settings.effects,view);world.automation.Sync(game.state);reloaded=true;
                    view.transform.position=new Vector3(-24,10,25);view.transform.LookAt(new Vector3(0,1,9));if(captures)CaptureWorldFrame(Path.Combine(directory,"operation-after-load.png"));
                }
                if(i%10==0){cycles++;if(cycles%30==0)Debug.Log("AUTOMATION_STAGE t="+(i*.1f).ToString("F1")+" B="+breaker.message+" / "+breaker.cargo.ToString("F2")+" A="+heavy.message+" M="+melter.message+" ice="+data.extractedIce.ToString("F2")+" processed="+data.processedIce.ToString("F2"));yield return null;}
                if(collected&&transport&&processed&&recharged&&cleaned&&reloaded&&i>2000)break;
            }
            var final=game.state.automation;world.landscape.Sync(game.state,true);world.automation.Sync(game.state);
            if(captures){
                ScenarioPortraits(directory,final);
                view.transform.position=new Vector3(-24,10,25);view.transform.LookAt(new Vector3(0,1,11));CaptureWorldFrame(Path.Combine(directory,"operation-final.png"));
            }
            AutomationScenarioResult="collect="+collected+" transport="+transport+" process="+processed+" recharge="+recharged+" melt="+cleaned+" reload="+reloaded+" extracted="+final.extractedIce.ToString("F4")+" processed="+final.processedIce.ToString("F4")+" energy="+final.generatedEnergy.ToString("F4")+" thermalRewardVolume="+game.Player(0).meltedVolume.ToString("F4");
            AutomationScenarioPassed=collected&&transport&&processed&&recharged&&cleaned&&reloaded;Debug.Log("AUTOMATION_SCENARIO "+AutomationScenarioPassed+" "+AutomationScenarioResult);
            if(!AutomationScenarioPassed)throw new Exception("Incomplete automation chain: "+AutomationScenarioResult);
        }
        IEnumerator CaptureAutomationGuard()
        {
            var scenario=AutomationScenario(true);while(true){bool more=false;Exception failure=null;try{more=scenario.MoveNext();}catch(Exception e){failure=e;}if(failure!=null){Debug.LogException(failure);Application.Quit(3);yield break;}if(!more)break;yield return scenario.Current;}Application.Quit(0);
        }
        void ScenarioPortraits(string directory,AutomationState state)
        {
            var done=new System.Collections.Generic.HashSet<MachineKind>();foreach(var item in state.machines){if(!done.Add(item.kind))continue;ScenarioCamera(item);CaptureWorldFrame(Path.Combine(directory,"model-"+item.kind+".png"));}
        }
        void ScenarioCamera(MachineState item)
        {
            Vector3 center=item.position+Vector3.up*(item.IsPlant?1.5f:.8f),offset=item.IsPlant?new Vector3(-4.8f,2.6f,5):Quaternion.Euler(0,item.yaw,0)*new Vector3(-2.8f,2.2f,-3.4f);
            for(int i=0;i<8;i++){
                Vector3 camera=item.position+Quaternion.Euler(0,i*45,0)*offset;if(session.snapshot.volume.SampleDensity(camera)>=.5f)continue;
                bool blocked=false;Vector3 direction=camera-center;foreach(var hit in Physics.RaycastAll(center,direction.normalized,direction.magnitude,~0,QueryTriggerInteraction.Ignore)){var actor=hit.collider.GetComponentInParent<AutomationActor>();if(actor!=null&&actor.id==item.id)continue;blocked=true;break;}if(blocked)continue;
                view.transform.position=camera;view.transform.LookAt(center);return;
            }
            view.transform.position=item.position+new Vector3(-4,6,-4);view.transform.LookAt(center);
        }
    }
}
