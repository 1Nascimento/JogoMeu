using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class AutomationNetworkingTests
    {
        [Test] public void HostValidatesPurchasesAndReplicatesMachinesCargoAndTasksToThreeClients()
        {
            using(var host=new LanSession())using(var a=new LanSession())using(var b=new LanSession())using(var c=new LanSession()){
                var game=new Expedition();game.AddPlayer(0);game.state.automation=new AutomationState();host.Host(game,true,0);a.Join("127.0.0.1",host.BoundPort);b.Join("127.0.0.1",host.BoundPort);c.Join("127.0.0.1",host.BoundPort);
                int frame=0;void Pump(int count){for(int i=0;i<count;i++){float time=frame++*.05f;host.Pump(time);a.Pump(time);b.Pump(time);c.Pump(time);Thread.Sleep(2);}}
                Pump(70);Assert.AreEqual(4,game.state.players.Length);game.Player(1).position=CentralLayout.Position(CentralStation.Shop);game.Player(1).money=3500;
                a.Send(new Command{kind="auto/buy",value=(int)MachineKind.Breaker});a.Send(new Command{kind="auto/buy",value=(int)MachineKind.Breaker});Pump(35);
                Assert.AreEqual(1,game.state.automation.machines.Count);Assert.AreEqual(0,game.Player(1).money);var robot=game.state.automation.machines[0];Assert.AreEqual(1,robot.owner);
                var worker=game.Player(0);worker.position=CentralLayout.Position(CentralStation.Shop);worker.money=2500;Assert.IsTrue(game.Apply(0,new Command{kind="auto/buy",value=0}));worker.money=250;Assert.IsTrue(game.Apply(0,new Command{kind="auto/buy",value=4}));
                var plant=game.state.automation.machines[1];var belt=game.state.automation.machines[2];plant.position=new Vector3(0,.16f,10);plant.yaw=180;plant.packed=false;plant.stock=2.5;plant.energy=.3f;belt.packed=false;belt.yaw=180;belt.position=AutomationPorts.Inlet(plant)-Quaternion.Euler(0,180,0)*AutomationPorts.BeltLocal(1,0);belt.next=plant.id;
                robot.packed=false;robot.position=new Vector3(-5,.16f,11);robot.plant=plant.id;robot.belt=belt.id;robot.cargo=1.125;robot.battery=.17f;robot.hasArea=true;robot.area=new Vector3(-4,1,25);game.state.automation.lots.Add(new IceLot{id=game.state.automation.nextLot++,belt=belt.id,ice=.375,progress=.37f});
                b.Send(new Command{kind="auto/pack",value=robot.id});Pump(40);Assert.IsFalse(robot.packed,"Other clients cannot pack someone else's robot");
                foreach(var peer in new[]{a,b,c}){Assert.AreEqual(3,peer.snapshot.automation.machines.Count);Assert.AreEqual(2.5,peer.snapshot.automation.Find(plant.id).stock);Assert.AreEqual(1.125,peer.snapshot.automation.Find(robot.id).cargo);Assert.AreEqual(.375,peer.snapshot.automation.lots[0].ice);Assert.AreEqual(.37f,peer.snapshot.automation.lots[0].progress);Assert.AreEqual(plant.id,peer.snapshot.automation.Find(robot.id).plant);Assert.IsTrue(peer.snapshot.automation.Find(robot.id).hasArea);}
            }
        }
        [Test] public void ClientsSeeManualAimAndHostAssignedAutomaticArea()
        {
            using(var host=new LanSession())using(var a=new LanSession())using(var b=new LanSession()){
                var game=new Expedition();game.state.volume=new VolumeWorld(new ThermalRules(),true);game.AddPlayer(0);game.state.automation=new AutomationState();host.Host(game,true,0);a.Join("127.0.0.1",host.BoundPort);b.Join("127.0.0.1",host.BoundPort);
                int frame=0;void Pump(int count){for(int i=0;i<count;i++){float time=frame++*.05f;host.Pump(time);a.Pump(time);b.Pump(time);Thread.Sleep(2);}}
                Pump(70);Assert.AreEqual(3,game.state.players.Length);var owner=game.Player(0);owner.position=CentralLayout.Position(CentralStation.Shop);game.InfiniteMoney=true;
                Assert.IsTrue(game.Apply(0,new Command{kind="auto/buy",value=(int)MachineKind.AdvancedThermalCannon}));var cannon=game.state.automation.machines[0];cannon.packed=false;cannon.position=new Vector3(0,.16f,18);
                Assert.IsTrue(game.Apply(0,new Command{kind="auto/buy",value=(int)MachineKind.AdvancedThermalCannon}));var automatic=game.state.automation.machines[1];automatic.autopilot=automatic.autoMode=true;automatic.packed=false;automatic.position=new Vector3(12,.16f,18);
                game.Player(1).position=game.Player(2).position=cannon.position+new Vector3(0,1,-1.5f);
                a.Send(new Command{kind="auto/operate",value=cannon.id});Pump(20);Assert.AreEqual(2,cannon.operatorSlot,"A teammate may operate the host's cannon");
                var area=new Command{kind="auto/area",value=automatic.id,position=new Vector3(12,0,30),radius=4};
                b.Send(new Command{kind="auto/operate",value=cannon.id});b.Send(new Command{kind="auto/aim",value=cannon.id,yaw=90,pitch=10});b.Send(area);Pump(20);
                Assert.AreEqual(2,cannon.operatorSlot,"Second operator refused");Assert.IsFalse(automatic.hasArea,"Only the owner configures the area");
                a.Send(new Command{kind="auto/aim",value=cannon.id,yaw=90,pitch=10});Pump(10);game.Automation.Tick(3);Assert.IsTrue(game.Apply(0,area));Pump(30);
                foreach(var peer in new[]{a,b}){var seen=peer.snapshot.automation.Find(cannon.id);Assert.AreEqual(2,seen.operatorSlot);Assert.AreEqual(90,seen.aimYaw,1);var automated=peer.snapshot.automation.Find(automatic.id);Assert.IsTrue(automated.SelfDriving&&automated.hasArea);Assert.AreEqual(area.position,automated.area);}
            }
        }
    }
}
