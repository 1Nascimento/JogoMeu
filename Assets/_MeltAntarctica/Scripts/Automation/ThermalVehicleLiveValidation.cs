using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        int liveThermalVehicle;
        IEnumerator ThermalVehicleLiveGuard(){var sequence=ThermalVehicleLiveScenario();while(true){bool more;try{more=sequence.MoveNext();}catch(Exception e){exoTestStatus="TESTE INTERROMPIDO\n"+e.Message;Debug.LogException(e);yield break;}if(!more)break;yield return sequence.Current;}}
        IEnumerator ThermalVehicleLiveScenario(){
            yield return null;Screen.SetResolution(800,450,FullScreenMode.Windowed);smoke=true;smokeEnd=float.MaxValue;StopGame();exoLiveRunning=true;automationDiagnostic=true;
            var g=new Expedition();var w=g.AddPlayer(0);g.state.secondRegion=true;var v=g.state.volume;var data=g.Automation.State;
            foreach(float cx in new[]{-20f,20f,0f})for(int z=cx==0?72:83;z<(cx==0?84:98);z++)for(int x=Mathf.RoundToInt(cx)+89;x<Mathf.RoundToInt(cx)+104;x++)for(int y=0;y<VolumeWorld.NY;y++)v.Set(VolumeWorld.Id(x,y,z),default,false);
            var plant=new MachineState{id=1,owner=0,kind=MachineKind.AdvancedPlant,packed=false,on=true,seedGranted=true,position=new Vector3(0,.16f,0),energy=15,stock=80};data.machines.Add(plant);
            var ships=new MachineState[2];var docks=new MachineState[2];
            for(int i=0;i<2;i++){float x=i==0?-20:20;var dock=docks[i]=new MachineState{id=2+i,owner=0,kind=MachineKind.VehicleDock,packed=false,on=true,plant=1,position=new Vector3(x,IceLandscape.Bedrock(x,12),12)};data.machines.Add(dock);var ship=ships[i]=new MachineState{id=4+i,owner=0,kind=i==0?MachineKind.ThermalCannon:MachineKind.AdvancedThermalCannon,packed=false,on=true,position=AutomationEngine.ThermalVehicleBerth(dock),chargeStation=dock.id,docked=true,vehicleVersion=1,aimPitch=75};ship.battery=g.Automation.Spec(ship).battery;data.machines.Add(ship);}data.nextId=6;
            var legacy=new MachineState{id=6,owner=0,kind=MachineKind.ThermalCannon,packed=false,position=new Vector3(0,.2f,15),autoMode=true,hasArea=true};data.machines.Add(legacy);data.nextId=7;g.Automation.Tick(.1f);if(legacy.vehicleVersion!=1||legacy.autoMode||legacy.hasArea||legacy.battery<=0)throw new Exception("Legacy cannon migration failed");data.machines.Remove(legacy);Debug.Log("AIRSHIP_LEGACY_MIGRATION_PASSED");
            w.position=ships[0].position+Vector3.right*4;RunFixture(g);panel="";Lock(false);yield return null;world.landscape.Sync(g.state,true);world.automation.Sync(g.state);Physics.SyncTransforms();view.transform.SetParent(null,true);toolRoot.gameObject.SetActive(false);
            if(ExosuitRules.Basic.heatPower!=1500||ExosuitRules.Advanced.heatPower!=2800)throw new Exception("Exosuit power configuration failed");
            if(g.Automation.Spec(ships[0]).workPower<=g.Automation.Spec(new MachineState{kind=MachineKind.AdvancedThermalDrone}).workPower)throw new Exception("ThermalVehicle weaker than drone");
            exoTestStatus="DIRIGÍVEIS INDUSTRIAIS · INSPEÇÃO AO VIVO\nBásico: um emissor. Avançado: três emissores e envelope maior.";
            for(int i=0;i<2;i++){liveThermalVehicle=ships[i].id;float until=Time.time+5;while(Time.time<until){Exterior(ships[i]);yield return null;}}
            double previousRemoved=0;
            for(int i=0;i<2;i++){
                var ship=ships[i];var dock=docks[i];var spec=g.Automation.Spec(ship);liveThermalVehicle=ship.id;w.position=ship.position+Vector3.right*(spec.radius+1);
                if(!g.Apply(0,new Command{kind="auto/operate",value=ship.id})||!g.Apply(0,new Command{kind="auto/dock",value=ship.id}))throw new Exception("Boarding/release refused");
                float cabinUntil=Time.time+4;exoTestStatus=spec.title+" · CABINE PILOTÁVEL\nInstrumentos exibem bateria, altitude, velocidade e consumo reais.";while(Time.time<cabinUntil){Cabin(ship);Send(ship,Vector3.zero,0,false);yield return null;}
                float altitude=ship.position.y+45;exoTestStatus=spec.title+" · DECOLAGEM E SUBIDA\nAceleração vertical, rotação e sustentação do envelope.";yield return Travel(ship,new Vector3(ship.position.x,altitude,ship.position.z),ship.yaw,35);
                Vector3 mountain=new Vector3(i==0?-48:52,altitude,i==0?38:48);float heading=Mathf.Atan2(mountain.x-ship.position.x,mountain.z-ship.position.z)*Mathf.Rad2Deg;
                exoTestStatus=spec.title+" · VOO SOBRE A MONTANHA\nDeslocamento com aceleração e colisão, sem teletransporte.";var start=ship.position;yield return Travel(ship,mountain,heading,35);if(Vector3.Distance(start,ship.position)<20)throw new Exception("No horizontal flight");
                exoTestStatus=spec.title+" · ESTABILIZAÇÃO\nComandos zerados: frenagem e manutenção da posição.";float stop=Time.time+3;while(Time.time<stop){Send(ship,Vector3.zero,0,false,true);Exterior(ship);yield return null;}if(ship.driveVelocity.magnitude>.4f)throw new Exception("Stabilisation failed");
                double before=w.meltedVolume;float battery=ship.battery;exoTestStatus=spec.title+" · DERRETIMENTO INFERIOR\nNeve, gelo, suporte e desprendimentos usam a simulação da partida.";
                float firing=Time.time+6;while(Time.time<firing){Send(ship,Vector3.zero,0,true);Exterior(ship);yield return null;}Send(ship,Vector3.zero,0,false);double removed=w.meltedVolume-before;if(removed<=.01||ship.battery>=battery)throw new Exception("Thermal/battery failure");
                if(i==0)previousRemoved=removed;
                exoTestStatus=spec.title+" · RETORNO MANUAL AO BERÇO\nAproximação, descida e alinhamento para atracação.";var home=AutomationEngine.ThermalVehicleBerth(dock);yield return Travel(ship,new Vector3(home.x,altitude,home.z),dock.yaw,40);yield return Travel(ship,home,dock.yaw,40);
                if(!g.Apply(0,new Command{kind="auto/dock",value=ship.id})||!ship.docked)throw new Exception("Docking refused: "+ship.message+" distance="+Vector3.Distance(ship.position,home));
                float beforeCharge=ship.battery,chargeUntil=Time.time+4;exoTestStatus=spec.title+" · ATRACAÇÃO E RECARGA\nAmarras alinhadas; energia transferida fisicamente da usina.";while(Time.time<chargeUntil){Exterior(ship);yield return null;}if(ship.battery<=beforeCharge+.001f)throw new Exception("No charging at mooring station");
                if(!g.Apply(0,new Command{kind="auto/operate",value=ship.id}))throw new Exception("Disembarkation failed");
                Debug.Log("AIRSHIP_LIVE kind="+i+" removed="+removed+" flightBattery="+(battery-ship.battery)+" charge="+(ship.battery-beforeCharge)+" altitude="+altitude+" emitters="+(i==0?1:3)+" docked="+ship.docked);
            }
            string folder=Path.Combine(Application.dataPath,"../../TestResults/ThermalVehicles");Directory.CreateDirectory(folder);SaveStore.Write(Path.Combine(folder,"roundtrip.json"),g.state);var saved=SaveStore.Read(Path.Combine(folder,"roundtrip.json"));if(saved==null||!saved.automation.Find(4).docked||saved.automation.Find(5).chargeStation!=3)throw new Exception("ThermalVehicle persistence failure");
            var remote=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state))).Apply(null);if(remote.automation.Find(5).battery!=ships[1].battery)throw new Exception("ThermalVehicle snapshot failure");
            exoTestStatus="TESTE CONCLUÍDO · DIRIGÍVEIS + ATRACAÇÃO\nVoo, estabilização, calor, recarga e persistência conferidos.";Debug.Log("AIRSHIP_LIVE_PASSED");
            void Send(MachineState ship,Vector3 controls,float turn,bool fire,bool brake=false){if(!g.Apply(0,new Command{kind="auto/drive",value=ship.id,position=controls,yaw=turn,mode=brake?1:0}))throw new Exception("Flight input rejected");if(!g.Apply(0,new Command{kind="auto/aim",value=ship.id,yaw=ship.yaw,pitch=85,heat=fire}))throw new Exception("Emitter aim rejected");}
            void Exterior(MachineState ship){bool large=ship.kind==MachineKind.AdvancedThermalCannon;view.transform.position=ship.position+new Vector3(large?17:12,large?12:8,large?-23:-17);view.transform.LookAt(ship.position+Vector3.up*(large?7:4.5f));}
            void Cabin(MachineState ship){view.transform.position=AutomationEngine.ThermalVehicleCabin(ship)+Vector3.up*.65f;view.transform.rotation=Quaternion.Euler(8,ship.yaw,0);}
            IEnumerator Travel(MachineState ship,Vector3 goal,float yawGoal,float timeout){float until=Time.time+timeout;while(Time.time<until){var error=goal-ship.position;if(error.magnitude<.7f&&ship.driveVelocity.magnitude<.65f&&Mathf.Abs(Mathf.DeltaAngle(ship.yaw,yawGoal))<8){Send(ship,Vector3.zero,0,false,true);yield break;}Vector3 velocity=Vector3.ClampMagnitude(error*.65f-ship.driveVelocity*.65f,specSpeed(ship));var local=Quaternion.Inverse(Quaternion.Euler(0,ship.yaw,0))*velocity;local.x/=specSpeed(ship);local.z/=specSpeed(ship);local.y/=(ship.kind==MachineKind.AdvancedThermalCannon?4.5f:5);Send(ship,local,Mathf.Clamp(Mathf.DeltaAngle(ship.yaw,yawGoal)/25,-1,1),false);Exterior(ship);yield return null;}throw new Exception("Flight approach timeout #"+ship.id+" position="+ship.position+" goal="+goal);}
            float specSpeed(MachineState ship)=>g.Automation.Spec(ship).speed;
        }
    }
}
