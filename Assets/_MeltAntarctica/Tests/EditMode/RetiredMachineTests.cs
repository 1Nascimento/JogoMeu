using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class RetiredMachineTests
    {
        static Expedition Game(){var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);g.AddPlayer(0).money=1000;g.AddPlayer(1).money=500;return g;}
        static MachineState Add(AutomationState a,MachineKind kind,int owner=0){var m=new MachineState{id=a.nextId++,kind=kind,owner=owner,packed=false,position=new Vector3(a.nextId*4,.16f,10)};a.machines.Add(m);return m;}

        [Test] public void OldSnowMachinesAreRemovedRefundedOnceAndUnlinked(){
            var g=Game();var a=g.state.automation=new AutomationState();var plant=Add(a,MachineKind.Plant);plant.seedGranted=true;
            var station=Add(a,MachineKind.RetiredSnowStation);var vacuum=Add(a,MachineKind.RetiredVacuum,1);vacuum.belt=station.id;vacuum.plant=plant.id;var heavy=Add(a,MachineKind.RetiredAdvancedVacuum);heavy.packed=true;
            var melter=Add(a,MachineKind.WaterMelter);var purifier=Add(a,MachineKind.Purifier);melter.output=purifier.id;melter.alternate=station.id;station.output=melter.id;
            int removed=a.RetireDiscontinued(g.state.players);
            Assert.AreEqual(3,removed);foreach(var m in a.machines)Assert.IsFalse(MachineState.Retired(m.kind));
            Assert.AreEqual(1000+a.rules.specs[(int)MachineKind.RetiredSnowStation].price+a.rules.specs[(int)MachineKind.RetiredAdvancedVacuum].price,g.Player(0).money);
            Assert.AreEqual(500+a.rules.specs[(int)MachineKind.RetiredVacuum].price,g.Player(1).money);
            Assert.AreEqual(purifier.id,melter.output);Assert.AreEqual(0,melter.alternate);a.Validate();
            Assert.AreEqual(0,a.RetireDiscontinued(g.state.players));Assert.AreEqual(500+a.rules.specs[(int)MachineKind.RetiredVacuum].price,g.Player(1).money,"Refund must happen only once");
        }
        [Test] public void GroundMeltersFromOldSavesAreRefundedAtFullPrice(){
            var g=Game();var a=g.state.automation=new AutomationState();var plant=Add(a,MachineKind.Plant);plant.seedGranted=true;
            var basic=Add(a,MachineKind.RetiredMelter);basic.plant=plant.id;var advanced=Add(a,MachineKind.RetiredAdvancedMelter,1);advanced.plant=plant.id;
            Assert.AreEqual(2,a.RetireDiscontinued(g.state.players));Assert.AreEqual(1000+15000,g.Player(0).money);Assert.AreEqual(500+35000,g.Player(1).money);
            Assert.AreEqual(50000,a.retiredRefund,1e-6);a.Validate();
            g.Player(0).position=CentralLayout.Position(CentralStation.Shop);Assert.IsFalse(g.Apply(0,new Command{kind="auto/buy",value=(int)MachineKind.RetiredMelter}));Assert.IsTrue(g.Apply(0,new Command{kind="auto/buy",value=(int)MachineKind.ThermalDrone}));
        }
        [Test] public void OldWaterPiecesAreRefundedWithTheirContentsAndUpgradedMachinesStay(){
            var g=Game();var a=g.state.automation=new AutomationState();var rules=a.rules;rules.waterVersion=0;rules.rawPrice=.06f;rules.purePrice=.14f;
            var plant=Add(a,MachineKind.AdvancedPlant);plant.seedGranted=true;var breaker=Add(a,MachineKind.AdvancedBreaker);breaker.plant=plant.id;var melter=Add(a,MachineKind.WaterMelter);
            var tank=Add(a,MachineKind.Tank);tank.pureWater=1000;tank.output=melter.id;melter.output=tank.id;var pipe=Add(a,MachineKind.Pipe,1);var splitter=Add(a,MachineKind.Splitter);splitter.stock=1;
            int own=rules.specs[(int)MachineKind.Tank].price+rules.specs[(int)MachineKind.Splitter].price+140+54,other=rules.specs[(int)MachineKind.Pipe].price;
            Assert.AreEqual(3,a.RetireDiscontinued(g.state.players));Assert.AreEqual(1000+own,g.Player(0).money);Assert.AreEqual(500+other,g.Player(1).money);Assert.AreEqual(0,melter.output);
            a.Validate();Assert.AreEqual(1,rules.waterVersion);Assert.IsTrue(plant.IsPlant&&!AutomationEngine.CanUpgrade(plant));Assert.IsTrue(breaker.IsBreaker&&!AutomationEngine.CanUpgrade(breaker));Assert.AreEqual(plant.id,breaker.plant);
            Assert.AreEqual(0,a.RetireDiscontinued(g.state.players));Assert.AreEqual(1000+own,g.Player(0).money);
        }
        [Test] public void RetiredMachinesAreRejectedInLiveStateAndShop(){
            var g=Game();g.InfiniteMoney=true;var a=g.state.automation=new AutomationState();Add(a,MachineKind.RetiredVacuum);
            Assert.Throws<InvalidDataException>(()=>a.Validate());
            a.machines.Clear();g.Player(0).position=CentralLayout.Position(CentralStation.Shop);
            foreach(MachineKind kind in Enum.GetValues(typeof(MachineKind)))if(MachineState.Retired(kind))Assert.IsFalse(g.Apply(0,new Command{kind="auto/buy",value=(int)kind}),"Shop sold "+kind);
            Assert.AreEqual(0,a.machines.Count);
        }
        [Test] public void SaveWithSnowMachinesLoadsWithRefund(){
            var g=Game();var a=g.state.automation=new AutomationState();Add(a,MachineKind.Breaker);
            string path=Path.Combine(Path.GetTempPath(),"MeltRetiredTests",Guid.NewGuid()+".json");SaveStore.Write(path,g.state);
            var old=JsonUtility.FromJson<ExpeditionState>(File.ReadAllText(path));var legacy=new MachineState{id=old.automation.nextId++,kind=MachineKind.RetiredVacuum,owner=0,packed=true,cargo=2};old.automation.machines.Add(legacy);File.WriteAllText(path,JsonUtility.ToJson(old));
            var loaded=SaveStore.Read(path);Assert.IsNotNull(loaded);Assert.AreEqual(1,loaded.automation.machines.Count);Assert.AreEqual(MachineKind.Breaker,loaded.automation.machines[0].kind);
            Worker owner=null;foreach(var w in loaded.players)if(w.id==0)owner=w;Assert.AreEqual(1000+loaded.automation.rules.specs[(int)MachineKind.RetiredVacuum].price,owner.money);
        }
    }
}
