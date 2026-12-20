using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class AutomationRefinementTests
    {
        [Test] public void PassingNearReservedDockDoesNotClaimItFromTheApproachingRobot(){
            var g=Fixture();var a=g.state.automation;var p=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=16,position=new Vector3(0,.16f,40)};
            var belt=Belt(p,9);var first=new MachineState{id=2,kind=MachineKind.Breaker,packed=false,plant=1,belt=9,battery=.03f,returning=true,mode=MachineMode.Returning,position=AutomationPorts.Dock(p,0)+Vector3.right*2};
            var passing=new MachineState{id=3,kind=MachineKind.Breaker,packed=false,plant=1,belt=9,battery=.03f,returning=true,mode=MachineMode.Returning,position=AutomationPorts.Dock(p,0)+Vector3.forward*.75f};a.machines.AddRange(new[]{p,belt,first,passing});a.nextId=10;
            bool concurrent=false;for(int i=0;i<160;i++){g.Automation.Tick(.1f);concurrent|=first.mode==MachineMode.Charging&&passing.mode==MachineMode.Charging;}
            Assert.IsTrue(concurrent,first.message+" / "+passing.message);
        }
        [Test] public void ChargedRobotResumesItsMarkedWorkInsteadOfReturningToTheDock(){
            var g=Fixture();var a=g.state.automation;var p=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=16,position=new Vector3(0,.16f,40)};
            var belt=Belt(p,9);var m=new MachineState{id=2,kind=MachineKind.AdvancedBreaker,packed=false,plant=1,belt=9,battery=.03f,returning=true,mode=MachineMode.Charging,position=AutomationPorts.Dock(p,0),hasArea=true,area=new Vector3(14,1,52),areaRadius=5};a.machines.AddRange(new[]{p,belt,m});a.nextId=10;
            for(int z=127;z<=131;z++)for(int x=108;x<=111;x++)for(int y=0;y<2;y++)g.state.volume.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            bool charged=false,resumed=false;for(int i=0;i<1600;i++){g.Automation.Tick(.1f);charged|=m.battery>.76f;resumed|=charged&&a.extractedIce>0;}
            Assert.IsTrue(charged);Assert.IsTrue(resumed,m.message);Assert.Greater(a.extractedIce,0);
        }
        [Test] public void ReservoirShipmentSellsMoreThanTerminalCapacityWithoutDuplicatingWater(){
            var g=Fixture();var a=g.state.automation;
            var p=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=16,position=new Vector3(-12,.16f,40)};
            var tank=new MachineState{id=2,kind=MachineKind.Tank,packed=false,plant=1,pureWater=3000,output=3,position=new Vector3(0,.16f,40)};
            var seller=new MachineState{id=3,kind=MachineKind.Seller,packed=false,plant=1,pureWater=2000,position=new Vector3(5.5f,.16f,40)};
            a.machines.AddRange(new[]{p,tank,seller});a.nextId=4;g.Automation.Tick(1);Assert.AreEqual(3000,tank.pureWater);Assert.AreEqual(0,a.waterSold);
            g.Player(0).position=tank.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/transfer",value=2}));Assert.AreEqual(5000,a.SaleAvailable(seller));
            var restored=JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(a));restored.Validate();Assert.AreEqual(3000,restored.Find(2).transferRemaining);
            g.Player(0).position=seller.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/sale",value=3}));
            g.Automation.Tick(30);Assert.AreEqual(3000,a.waterSold,.01);Assert.LessOrEqual(seller.pureWater,2000);Assert.AreEqual(5000,a.waterSold+tank.pureWater+seller.pureWater,.01);
            g.Automation.Tick(25);Assert.AreEqual(5000,a.waterSold,.01);Assert.AreEqual(0,tank.transferRemaining,.0001);Assert.AreEqual(0,seller.pendingSaleLitres,.0001);
            tank.pureWater=100;g.Automation.Tick(1);Assert.AreEqual(100,tank.pureWater);Assert.AreEqual(5000,a.waterSold,.01);
        }
        [Test] public void SixRobotsClearTwoChargingDocksWithoutPilingUp(){
            var g=Fixture();var a=g.state.automation;var p=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=16,position=new Vector3(0,.16f,40)};a.machines.Add(p);a.machines.Add(Belt(p,9));
            for(int i=0;i<6;i++)a.machines.Add(new MachineState{id=i+2,kind=MachineKind.Breaker,packed=false,plant=1,belt=9,battery=.03f,returning=true,mode=MachineMode.Returning,position=i<2?AutomationPorts.Dock(p,i):p.Point(new Vector3(11.1f+(i%2)*2.6f,0,4.8f+(i/2)*2.6f))});a.nextId=10;
            for(int i=0;i<2400;i++)g.Automation.Tick(.1f);
            foreach(var m in a.machines)if(m.IsRobot){Assert.Greater(m.battery,.28f,"Robot #"+m.id+": "+m.message);Assert.IsFalse(m.leavingDock,"Robot #"+m.id+": "+m.message);for(int slot=0;slot<2;slot++)Assert.Greater(Vector3.Distance(m.position,AutomationPorts.Dock(p,slot)),2);}
        }
        [Test] public void SaleRequiresLocalAuthorizationAndStopsAfterTheRequestedLot(){
            var g=Fixture();var a=g.state.automation;
            var p=new MachineState{id=1,kind=MachineKind.Plant,packed=false,seedGranted=true,energy=4,position=new Vector3(-12,.16f,10)};
            var terminal=new MachineState{id=2,kind=MachineKind.Seller,packed=false,plant=1,pureWater=100,autoSell=true,position=new Vector3(0,.16f,10)};
            a.machines.AddRange(new[]{p,terminal});a.nextId=3;g.Automation.Tick(1);Assert.AreEqual(100,terminal.pureWater);Assert.AreEqual(0,a.waterSold);
            g.Player(0).position=new Vector3(50,1,10);Assert.IsFalse(g.Apply(0,new Command{kind="auto/sale",value=2}));
            g.Player(0).position=terminal.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/sale",value=2}));Assert.IsFalse(g.Apply(0,new Command{kind="auto/sale",value=2}));
            var restored=JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(a));restored.Validate();Assert.AreEqual(100,restored.Find(2).pendingSaleLitres);
            terminal.pureWater+=50;g.Automation.Tick(2);Assert.AreEqual(100,a.waterSold,.0001);Assert.AreEqual(50,terminal.pureWater,.0001);Assert.AreEqual(0,terminal.pendingSaleLitres,.0001);
            g.Automation.Tick(10);Assert.AreEqual(50,terminal.pureWater,.0001);
        }
        [Test] public void FullLoadedRobotAtDeliveryDoesNotReenterDockExitLoop(){
            var g=Fixture();var s=g.state.automation;
            var p=new MachineState{id=1,kind=MachineKind.Plant,packed=false,seedGranted=true,energy=4,position=new Vector3(0,.16f,10)};
            var belt=new MachineState{id=2,kind=MachineKind.Belt,packed=false,next=1,position=AutomationPorts.Inlet(p)-AutomationPorts.BeltLocal(1,0)};
            var r=new MachineState{id=3,kind=MachineKind.Breaker,packed=false,plant=1,belt=2,battery=s.rules.specs[2].battery,cargo=1,returning=true,position=AutomationPorts.Dump(belt)};
            s.machines.AddRange(new[]{p,belt,r});s.nextId=4;g.Automation.Tick(.1f);
            Assert.IsFalse(r.leavingDock);Assert.Less(r.cargo,1);Assert.Greater(s.lots.Count,0);
        }
        [Test] public void OccupiedDocksChargeTheirActualRobotsEvenWithCargoAndReversedQueueOrder(){
            var g=Fixture();var s=g.state.automation;var p=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=10,position=new Vector3(0,.16f,10)};
            var a=new MachineState{id=2,kind=MachineKind.Breaker,packed=false,plant=1,battery=.03f,cargo=1,returning=true,position=AutomationPorts.Dock(p,1)};var b=new MachineState{id=3,kind=MachineKind.Breaker,packed=false,plant=1,belt=9,battery=.03f,returning=true,position=AutomationPorts.Dock(p,0)};var belt=Belt(p,9);a.belt=9;s.machines.AddRange(new[]{p,belt,a,b});s.nextId=10;g.Automation.Tick(.1f);Assert.Greater(a.battery,.03f);Assert.Greater(b.battery,.03f);Assert.AreEqual(1,a.cargo);
        }
        static MachineState Belt(MachineState p,int id)=>new MachineState{id=id,kind=MachineKind.Belt,packed=false,next=p.id,yaw=p.yaw,position=AutomationPorts.Inlet(p)-AutomationPorts.BeltLocal(1,0)};
        static Expedition Fixture(){var g=new Expedition();g.AddPlayer(0);g.state.volume=new VolumeWorld(new ThermalRules(),true);g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,.16f,p.z);firm=true;return true;};return g;}
        [TestCase(MachineKind.Breaker)][TestCase(MachineKind.AdvancedBreaker)]
        public void LegacyAirborneRoversSettleEvenPausedAndUnassigned(MachineKind kind){
            var g=Fixture();var m=new MachineState{id=1,kind=kind,packed=false,on=false,position=new Vector3(8,6,10),airborne=true,battery=.01f,cargo=1.2};g.state.automation.machines.Add(m);g.state.automation.nextId=2;
            double cargo=m.cargo;g.Automation.Tick(.1f);Assert.IsFalse(m.airborne);Assert.Less(m.position.y,6);Assert.Greater(m.position.y,5,"Recovery must fall, not teleport");g.Automation.Tick(4);Assert.AreEqual(.16f,m.position.y,.001f);Assert.AreEqual(cargo,m.cargo);Assert.AreEqual(.01f,m.battery);Assert.AreEqual(0,g.Player(0).meltedVolume);
        }
        [TestCase(0)][TestCase(90)][TestCase(180)][TestCase(270)]
        public void HydraulicMeshPathEndsAtActualSocketsWithCorrectTangents(float yaw){
            var a=new MachineState{id=1,kind=MachineKind.Tank,packed=false,position=new Vector3(0,.16f,10),yaw=yaw};var b=new MachineState{id=2,kind=MachineKind.Purifier,packed=false,position=new Vector3(5.5f,.16f,10),yaw=yaw};
            Assert.IsTrue(AutomationPlumbing.TryPath(a,b,0,null,out var path,out string reason),reason);Assert.AreEqual(AutomationPlumbing.Outlet(a),path[0]);Assert.AreEqual(AutomationPlumbing.Input(b,a),path[path.Length-1]);
            Assert.Greater(Vector3.Dot((path[1]-path[0]).normalized,AutomationPlumbing.Outward(a,AutomationPlumbing.OutletLocal(a.kind))),.99f);
            Assert.Greater(Vector3.Dot((path[path.Length-2]-path[path.Length-1]).normalized,AutomationPlumbing.Outward(b,AutomationPlumbing.InputLocal(b,a))),.99f);
        }
        [Test] public void ObstructedOrPackedHydraulicsCannotTransferWaterOrConsumePumpEnergy(){
            var g=Fixture();var state=g.state.automation;var p=new MachineState{id=1,kind=MachineKind.Plant,packed=false,seedGranted=true,position=new Vector3(-12,.16f,10),energy=4};
            var a=new MachineState{id=2,kind=MachineKind.Tank,packed=false,plant=1,position=new Vector3(0,.16f,10),rawWater=300,output=3};var b=new MachineState{id=3,kind=MachineKind.Tank,packed=false,plant=1,position=new Vector3(5,.16f,10)};state.machines.AddRange(new[]{p,a,b});state.nextId=4;
            g.Automation.connectionClear=(path,from,to)=>false;g.Automation.Tick(1);Assert.AreEqual(300,a.rawWater);Assert.AreEqual(0,b.rawWater);Assert.AreEqual(0,p.consumedKW);StringAssert.Contains("obstruída",a.message);
            g.Automation.connectionClear=(path,from,to)=>true;g.Automation.Tick(1);Assert.Greater(b.rawWater,0);Assert.AreEqual(300,a.rawWater+b.rawWater,.00001);double before=b.rawWater;b.packed=true;g.Automation.Tick(1);Assert.AreEqual(before,b.rawWater);
        }
    }
}
