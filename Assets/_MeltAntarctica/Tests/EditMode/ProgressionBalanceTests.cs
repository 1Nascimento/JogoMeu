using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public sealed class ProgressionBalanceTests
    {
        static MachineSpec Spec(AutomationRules rules,MachineKind kind)=>rules.specs[(int)kind];
        static AutomationRules Legacy(){var rules=new AutomationRules();rules.balanceVersion=2;rules.waterVersion=0;return rules;}

        [Test] public void VersionTwoMigratesTheWholeProgressionAndOnlyOnce()
        {
            var rules=Legacy();rules.Validate();
            Assert.AreEqual(4,rules.balanceVersion);
            Assert.AreEqual(12500,Spec(rules,MachineKind.ThermalDrone).price);
            Assert.AreEqual(65,Spec(rules,MachineKind.AdvancedThermalDrone).workPower);
            Assert.AreEqual(150000,Spec(rules,MachineKind.AdvancedThermalCannon).price);
            Assert.AreEqual(1100,Spec(rules,MachineKind.AdvancedThermalCannon).workPower);
            Assert.AreEqual(60000,Spec(rules,MachineKind.AutomaticThermalVehicle).price,"The autopilot is an upgrade for the car");
            Assert.AreEqual(600000,Spec(rules,MachineKind.ThermalSaucer).price);
            Assert.AreEqual(180,Spec(rules,MachineKind.ThermalSaucer).workKW);
            Assert.AreEqual(.4f,rules.rawPrice,1e-6f);Assert.AreEqual(.8f,rules.purePrice,1e-6f);
            Assert.AreEqual(7000,Spec(rules,MachineKind.Plant).price+Spec(rules,MachineKind.Breaker).price+Spec(rules,MachineKind.WaterMelter).price+Spec(rules,MachineKind.Seller).price,"First water line");
            Assert.AreEqual(900,rules.iceLitres);Assert.AreEqual(.9f,rules.purificationYield,1e-6f);
            string first=JsonUtility.ToJson(rules);rules.Validate();Assert.AreEqual(first,JsonUtility.ToJson(rules));
            // Current-version Inspector tuning remains tuning, not an every-frame reset.
            Spec(rules,MachineKind.ThermalDrone).price=13001;rules.Validate();
            Assert.AreEqual(13001,Spec(rules,MachineKind.ThermalDrone).price);
        }

        [Test] public void MigrationNeverReducesAnySavedStorageCapacity()
        {
            var rules=Legacy();
            Spec(rules,MachineKind.ThermalSaucer).battery=480;
            Spec(rules,MachineKind.AdvancedThermalDrone).battery=5;
            Spec(rules,MachineKind.AdvancedBreaker).cargo=11;
            var previous=new List<Vector4>();
            foreach(var s in rules.specs)previous.Add(new Vector4(s.battery,s.stock,s.energy,s.cargo));
            rules.Validate();
            for(int i=0;i<rules.specs.Length;i++){
                var s=rules.specs[i];Assert.GreaterOrEqual(s.battery,previous[i].x,"Battery "+i);
                Assert.GreaterOrEqual(s.stock,previous[i].y,"Stock "+i);
                Assert.GreaterOrEqual(s.energy,previous[i].z,"Energy "+i);
                Assert.GreaterOrEqual(s.cargo,previous[i].w,"Cargo "+i);
            }
        }

        [Serializable] public sealed class SaveProbe {public AutomationState automation;public Worker[] players;}
        [Test] public void LegacySnapshotKeepsOwnedMachinesResourcesAndBalances()
        {
            var a=new AutomationState{rules=Legacy(),nextId=6};
            a.machines.Add(new MachineState{id=1,owner=0,kind=MachineKind.AdvancedPlant,seedGranted=true,energy=15,stock=84});
            a.machines.Add(new MachineState{id=2,owner=0,kind=MachineKind.AdvancedBreaker,battery=.78f,cargo=7.75});
            a.machines.Add(new MachineState{id=3,owner=0,kind=MachineKind.Purifier,pureWater=299});
            a.machines.Add(new MachineState{id=4,owner=0,kind=MachineKind.AdvancedThermalCannon,battery=23.5f});
            a.machines.Add(new MachineState{id=5,owner=0,kind=MachineKind.ThermalSaucer,battery=359.5f});
            var original=new SaveProbe{automation=a,players=new[]{new Worker{id=0,money=123456,owned=31,exosuits=3,exosuit=2,exoEnergy=599}}};
            string machineJson=JsonUtility.ToJson(new MachineList{machines=a.machines});
            var restored=JsonUtility.FromJson<SaveProbe>(JsonUtility.ToJson(original));restored.automation.Validate();
            Assert.AreEqual(4,restored.automation.rules.balanceVersion);
            Assert.AreEqual(machineJson,JsonUtility.ToJson(new MachineList{machines=restored.automation.machines}));
            Assert.AreEqual(123456,restored.players[0].money);Assert.AreEqual(31,restored.players[0].owned);
            Assert.AreEqual(3,restored.players[0].exosuits);Assert.AreEqual(599,restored.players[0].exoEnergy);
        }
        [Serializable] public sealed class MachineList {public List<MachineState> machines;}

        [Test] public void RetirementRefundPricesAndOneTimeRefundArePreserved()
        {
            var rules=Legacy();var prices=new Dictionary<MachineKind,int>();
            foreach(MachineKind kind in Enum.GetValues(typeof(MachineKind)))if(MachineState.Retired(kind))prices[kind]=Spec(rules,kind).price;
            rules.Validate();foreach(var p in prices)Assert.AreEqual(p.Value,Spec(rules,p.Key).price,"Refund "+p.Key);
            var a=new AutomationState{rules=rules,nextId=2};a.machines.Add(new MachineState{id=1,kind=MachineKind.ThermalCannon,owner=0});
            var owner=new Worker{id=0,money=1234};Assert.AreEqual(1,a.RetireDiscontinued(new[]{owner}));
            Assert.AreEqual(1234+prices[MachineKind.ThermalCannon],owner.money);
            Assert.AreEqual(0,a.RetireDiscontinued(new[]{owner}));Assert.AreEqual(1234+prices[MachineKind.ThermalCannon],owner.money);
        }

        [Test] public void EarlyToolsStayCheapAndTheGameUsesTheSameNumbers()
        {
            var tools=EquipmentCatalog.Defaults();int[] prices={0,450,1500,4000,11000};float[] power={1,3.5f,10,25,60};
            var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentCatalog>("Assets/_MeltAntarctica/ScriptableObjects/Equipment.asset").tools;
            for(int i=0;i<tools.Length;i++){
                Assert.AreEqual(prices[i],tools[i].price);Assert.AreEqual(power[i],tools[i].power);
                Assert.AreEqual(tools[i].price,asset[i].price,"Scene catalog "+i);Assert.AreEqual(tools[i].power,asset[i].power,"Scene catalog "+i);
                Assert.AreEqual(tools[i].range,asset[i].range);Assert.AreEqual(tools[i].radius,asset[i].radius);Assert.AreEqual(tools[i].drain,asset[i].drain);
            }
            // All three upgrades of a tool together cost far less than the next one, and a doubled tool never beats it.
            for(int i=0;i<tools.Length;i++){
                int all=0;foreach(int c in ToolRules.Upgrades)all+=Expedition.UpgradePrice(new Worker{tool=i},c);
                Assert.Less(all,(i<4?tools[i+1].price:ExosuitRules.Basic.price)*.3f,"Upgrades of tool "+i);
                Assert.Less(ToolRules.Power(tools[i],1),i<4?tools[i+1].power:ExosuitRules.Basic.heatPower);
            }
            Assert.AreEqual(45000,ExosuitRules.Basic.price);Assert.AreEqual(110000,ExosuitRules.Advanced.price);
            // Finishing a small zone near the base pays half of what its ice pays; a big one keeps the old tenth, plus the cap.
            Assert.AreEqual(290,MapZones.Bonus(72));Assert.AreEqual(41500,MapZones.Bonus(50000),500);
            int last=0;for(double v=10;v<60000;v*=1.1){int b=MapZones.Bonus(v);Assert.GreaterOrEqual(b,last);last=b;}
        }

        [Test] public void ManualTiersAndAutomationPremiumHaveDistinctProgression()
        {
            var r=AutomationCatalog.Load();var tools=EquipmentCatalog.Defaults();
            for(int i=1;i<tools.Length;i++){Assert.Greater(tools[i].price,tools[i-1].price);Assert.Greater(tools[i].power,tools[i-1].power);}
            var basic=ExosuitRules.Basic;var advanced=ExosuitRules.Advanced;
            Assert.Greater(basic.heatPower,tools[4].power*2.75f,"Basic suit must exceed a fully power-upgraded flame thrower");
            Assert.GreaterOrEqual(advanced.heatPower,basic.heatPower*2);
            Assert.That(advanced.price,Is.InRange(basic.price*2,basic.price*3));
            var manual=Spec(r,MachineKind.AdvancedThermalCannon);var auto=Spec(r,MachineKind.AutomaticThermalVehicle);var saucer=Spec(r,MachineKind.ThermalSaucer);
            Assert.Greater(manual.price,advanced.price);Assert.Greater(manual.workPower,advanced.heatPower);
            Assert.That(auto.price,Is.InRange(manual.price/4,manual.price),"The autopilot carries its own premium on top of the car");
            Assert.Greater(saucer.price,manual.price+auto.price);Assert.Greater(saucer.workPower,manual.workPower);
            Assert.Greater(Spec(r,MachineKind.AdvancedThermalDrone).workPower,Spec(r,MachineKind.ThermalDrone).workPower*2);
            Assert.Greater(r.iceLitres*r.purificationYield*r.purePrice,r.iceLitres*r.rawPrice,"Purification remains worthwhile after losses");
        }
    }
}
