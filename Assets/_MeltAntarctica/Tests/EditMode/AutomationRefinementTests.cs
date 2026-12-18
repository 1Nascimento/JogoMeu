using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class AutomationRefinementTests
    {
        static Expedition Fixture(){var g=new Expedition();g.AddPlayer(0);g.state.volume=new VolumeWorld(new ThermalRules(),true);g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,.16f,p.z);firm=true;return true;};return g;}
        [TestCase(MachineKind.Breaker)][TestCase(MachineKind.AdvancedBreaker)][TestCase(MachineKind.Vacuum)][TestCase(MachineKind.AdvancedVacuum)][TestCase(MachineKind.Melter)][TestCase(MachineKind.AdvancedMelter)]
        public void LegacyAirborneRoversSettleEvenPausedAndUnassigned(MachineKind kind){
            var g=Fixture();var m=new MachineState{id=1,kind=kind,packed=false,on=false,position=new Vector3(8,6,10),airborne=true,battery=.01f,cargo=kind==MachineKind.Melter||kind==MachineKind.AdvancedMelter?0:1.2};g.state.automation.machines.Add(m);g.state.automation.nextId=2;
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
