using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        IEnumerator ExosuitLiveGuard(){var scenario=ExosuitLiveScenario();while(true){bool more;try{more=scenario.MoveNext();}catch(Exception e){exoTestStatus="TESTE INTERROMPIDO\n"+e.Message;Debug.LogException(e);yield break;}if(!more)break;yield return scenario.Current;}}
        IEnumerator ExosuitLiveScenario(){
            yield return null;Screen.SetResolution(800,450,FullScreenMode.Windowed);smoke=true;smokeEnd=float.MaxValue;StopGame();exoLiveRunning=true;var g=new Expedition();var w=g.AddPlayer(0);w.money=150000;w.position=CentralLayout.Position(CentralStation.Shop);g.state.secondRegion=true;
            foreach(int value in new[]{1,2})if(!g.Apply(0,new Command{kind="exo/buy",value=value}))throw new Exception("Exosuit purchase refused");
            var v=g.state.volume;
            // A temporary approach cut opens onto the actual mountain's intact ice face.
            // No mountain is replaced by a manufactured cube, and no demo/save is loaded.
            for(int z=100;z<113;z++)for(int x=125;x<145;x++)for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(x,y,z);v.Set(id,default,false);}
            var receiver=new MachineState{id=1,owner=0,kind=MachineKind.AdvancedPlant,packed=false,on=false,seedGranted=true,position=new Vector3(32,IceLandscape.Bedrock(32,24),24)};g.Automation.State.machines.Add(receiver);g.Automation.State.nextId=2;
            w.position=new Vector3(38,1.2f,29);RunFixture(g);panel="";yield return null;world.landscape.Sync(g.state,true);Physics.SyncTransforms();
            string folder=Path.Combine(Application.dataPath,"../../TestResults/Exosuits");Directory.CreateDirectory(folder);
            var preview1=ExosuitModels.Build(1,false);preview1.transform.SetParent(world.transform);preview1.transform.position=new Vector3(36.8f,1.1f,29);
            var preview2=ExosuitModels.Build(2,false);preview2.transform.SetParent(world.transform);preview2.transform.position=new Vector3(39.2f,1.1f,29);
            var cameraParent=view.transform.parent;view.transform.SetParent(null,true);toolRoot.gameObject.SetActive(false);
            exoTestStatus="EX-1 Demolidor / EX-2 Colosso\nMãos robóticas com fogo nas duas palmas e propulsão.";
            float orbitUntil=Time.time+10;while(Time.time<orbitUntil){float angle=(orbitUntil-Time.time)/10*Mathf.PI*.9f;view.transform.position=new Vector3(38+Mathf.Sin(angle)*4.3f,2.5f,29+Mathf.Cos(angle)*4.3f);view.transform.LookAt(new Vector3(38,1.25f,29));yield return null;}
            Destroy(preview1);Destroy(preview2);view.transform.SetParent(cameraParent,false);view.transform.localPosition=Vector3.up*.65f;
            double firstHeat=0;for(int suit=1;suit<=2;suit++){
                w.exoBoost=false;if(!g.Apply(0,new Command{kind="exo/equip",value=suit}))throw new Exception("Suit equip refused");w.exoEnergy=ExosuitRules.Spec(suit).capacity;
                float x=suit==1?34:42;Place(new Vector3(x,1.15f,32));Aim(new Vector3(x,2,36));
                double oldCargo=w.iceCargo,oldMelt=w.meltedVolume;yield return null;
                if(localSuit==null||localSuit.FlameEmitterCount!=2)throw new Exception("Expected one fire emitter on each palm");
                if(g.Apply(0,new Command{kind="auto/collect"}))throw new Exception("Manual extraction was allowed while piloting the thermal-only suit");
                var l=localSuit.HandViewportRect(view,true);var r=localSuit.HandViewportRect(view,false);float screenArea=l.width*l.height+r.width*r.height;
                if(screenArea>.18f||l.yMax>.49f||r.yMax>.49f||l.xMax>.48f||r.xMin<.52f)throw new Exception("Hands obscure the centre or occupy too much of the view: "+screenArea);
                exoTestStatus=ExosuitRules.Spec(suit).name+" · VISÃO LIVRE\nMãos robóticas compactas; centro da tela desobstruído.";yield return new WaitForSeconds(4);
                Aim(new Vector3(x+1.2f,3.8f,36));exoTestStatus=ExosuitRules.Spec(suit).name+" · FOGO NAS DUAS MÃOS\nDerretimento térmico, sem quebrar nem coletar gelo.";
                yield return Operate(2,8);if(w.meltedVolume<=oldMelt||w.iceCargo!=oldCargo||g.Automation.State.extractedIce!=0)throw new Exception("Thermal-only action failed or collected ice");
                w.exoMode=0;w.exoEnergy=ExosuitRules.Spec(suit).capacity;
                float sx=suit==1?-35:-42,sz=40;Place(new Vector3(sx,v.SurfaceHeight(sx,sz)+1.1f,sz));Aim(new Vector3(sx-10,body.transform.position.y+6,sz+6));
                var flightModel=new GameObject("Live exterior view of piloted exosuit");flightModel.transform.SetParent(world.transform);var exterior=flightModel.AddComponent<ExosuitVisual>();exterior.Configure(suit,false);view.transform.SetParent(null,true);localSuit.gameObject.SetActive(false);
                exoTestStatus=ExosuitRules.Spec(suit).name+" · PROPULSÃO NA MONTANHA\nMovimentação pelo CharacterController, com colisão e bateria.";
                float start=body.transform.position.y,highest=start,battery=w.exoEnergy;float end=Time.time+5;
                while(Time.time<end){var axis=body.transform.forward*.55f;var motion=ExosuitMotion(w,axis,false,false,true,body.isGrounded,Time.deltaTime,ref vertical);body.Move(motion*Time.deltaTime);Send(0,true);highest=Mathf.Max(highest,body.transform.position.y);Follow();yield return null;}
                Send(0,false);if(highest<start+3||w.exoEnergy>=battery)throw new Exception("Mountain propulsion failed for EX-"+suit);
                exoTestStatus=ExosuitRules.Spec(suit).name+" · POUSO\nPropulsores desligados: gravidade e contato com o relevo.";end=Time.time+12;while(Time.time<end&&!body.isGrounded){body.Move(ExosuitMotion(w,Vector3.zero,false,false,false,body.isGrounded,Time.deltaTime,ref vertical)*Time.deltaTime);Send(0,false);Follow();yield return null;}if(!body.isGrounded)throw new Exception("Exosuit did not land");
                Destroy(flightModel);view.transform.SetParent(cameraParent,false);view.transform.localPosition=Vector3.up*.65f;view.transform.localRotation=Quaternion.Euler(pitch,0,0);localSuit.gameObject.SetActive(true);
                double heatGain=w.meltedVolume-oldMelt;
                Debug.Log("EXOSUIT_LIVE suit="+suit+" ice="+(w.iceCargo-oldCargo)+" melted="+heatGain+" handScreenArea="+screenArea+" emitters="+localSuit.FlameEmitterCount+" rise="+(highest-start)+" fuelUsed="+(battery-w.exoEnergy));
                if(suit==1)firstHeat=heatGain;else if(heatGain<=firstHeat)throw new Exception("Advanced thermal output did not outperform the basic suit");
                void Follow(){flightModel.transform.SetPositionAndRotation(body.transform.position,body.transform.rotation);exterior.Animate(w,.3f,body.transform.position+body.transform.forward*8,settings.effects);view.transform.position=body.transform.position+new Vector3(4,2.2f,-5);view.transform.LookAt(body.transform.position+Vector3.up*.1f);}
            }
            // Sweep into a wall using the identical motor, not a transform teleport.
            Place(new Vector3(30,1.2f,32));Aim(new Vector3(30,1.2f,39));float finish=Time.time+3;while(Time.time<finish){body.Move(ExosuitMotion(w,Vector3.forward,false,false,false,body.isGrounded,Time.deltaTime,ref vertical)*Time.deltaTime);Send(0,false);yield return null;}if(body.transform.position.z>36)throw new Exception("Exosuit crossed the solid test wall");
            w.exoMode=0;w.exoBoost=false;SaveStore.Write(Path.Combine(folder,"roundtrip.json"),g.state);var loaded=SaveStore.Read(Path.Combine(folder,"roundtrip.json"));if(loaded==null||loaded.players[0].exosuits!=3||loaded.players[0].exosuit!=2)throw new Exception("Exosuit persistence failed");
            var wire=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state))).Apply(null);if(wire.players[0].exosuit!=2||wire.players[0].exoEnergy!=w.exoEnergy)throw new Exception("Exosuit network snapshot failed");
            exoTestStatus=null;panel="exosuits";Lock(false);yield return new WaitForSeconds(6);
            exoTestStatus="TESTE CONCLUÍDO · EX-1 + EX-2\nDuas mãos térmicas, visão livre, propulsão e salvamento conferidos.";Debug.Log("EXOSUIT_LIVE_PASSED");panel="";exoLiveRunning=true;Lock(false);
            void Place(Vector3 pos){body.enabled=false;body.transform.position=pos;body.enabled=true;w.position=pos;vertical=0;}
            void Aim(Vector3 point){var d=point-view.transform.position;yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;body.transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);w.yaw=yaw;w.pitch=pitch;}
            void Send(int mode,bool boost){if(!g.Apply(0,new Command{kind="input",position=body.transform.position,yaw=yaw,pitch=pitch,mode=mode,boost=boost},Mathf.Max(.02f,Time.deltaTime)))throw new Exception("Live movement input refused");}
            IEnumerator Operate(int mode,float seconds){float until=Time.time+seconds;while(Time.time<until){Send(mode,false);yield return null;}Send(0,false);}
        }
    }
}
