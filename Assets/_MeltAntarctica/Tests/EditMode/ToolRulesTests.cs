using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    // The numbers on the shop screen against what the simulation really does with them.
    public class ToolRulesTests
    {
        const float Step=.02f;
        const int X0=70,X1=100,Y0=10,Y1=40,Z0=100,Z1=106;
        static readonly Vector3 Eye=new Vector3(IceLandscape.MinX+85.5f,25.5f,0);
        Expedition game;Worker w;float face;
        [SetUp]public void Wall()
        {
            game=new Expedition();game.state.volume=new VolumeWorld(new ThermalRules(),true);game.state.secondRegion=true;foreach(var c in game.state.ice)c.loot=0;
            w=game.AddPlayer(0);game.InfiniteMoney=true;Refill();
            Assert.IsTrue(game.state.volume.Trace(Eye+Vector3.forward*(IceLandscape.Front+Z0-5),Vector3.forward,20,out var hit,out _));face=hit.z;
        }
        void Refill(){for(int z=Z0;z<=Z1;z++)for(int y=Y0;y<=Y1;y++)for(int x=X0;x<=X1;x++)game.state.volume.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);}
        void Stand(float distance){w.position=Eye-Vector3.up*.65f+Vector3.forward*(face-distance);w.yaw=w.pitch=0;}
        double Melt(){Refill();game.state.volume.heatSpots.Clear();double before=w.meltedVolume;w.heating=true;w.reload=false;game.Tick(Step);w.heating=false;return w.meltedVolume-before;}
        // Ice melted per unit of heat, straight from the ice rules.
        double IcePerHeat=>VolumeWorld.IceMeltPace/(game.state.volume.rules.iceResistance*game.state.volume.rules.heatPerCubicMeter);
        float Measure(int category)
        {
            var tool=game.tools[w.tool];Stand(2);w.energy=50;
            if(category==ToolRules.PowerUpgrade)return (float)(Melt()/Step/IcePerHeat);
            if(category==ToolRules.RadiusUpgrade){Assert.Greater(Melt(),0);return game.state.volume.heatSpots[0].w;}
            float full=Full();w.energy=full;Melt();return full*Step/(full-w.energy);
        }
        float Full(){w.energy=0;w.reload=true;w.heating=false;for(int i=0;i<10;i++)game.Tick(1);w.reload=false;return w.energy;}
        [Test]public void UpgradeValuesMatchTheSimulationBeforeAndAfterTheOnlyPurchase([NUnit.Framework.Range(0,4)]int tool,[Values(0,2,4)]int category)
        {
            string unit=category==0?"":category==4?" s":" m";w.owned=31;w.tool=tool;var spec=game.tools[tool];
            float now=ToolRules.Value(spec,category,0),next=ToolRules.Value(spec,category,1);Assert.Greater(next,now);
            Assert.AreEqual(now,Measure(category),now*.02f);string a=ToolRules.Number(now,false),b=ToolRules.Number(next,false);Assert.AreNotEqual(a,b,"a purchase always shows");
            Assert.AreEqual(a+" → "+b+unit,ToolRules.UpgradeText(spec,w,category,false));
            w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(game.Apply(0,new Command{kind="upgrade",value=category}));Assert.AreEqual(1,w.Level(category));
            Assert.AreEqual(next,Measure(category),next*.02f);Assert.AreEqual(b+unit,ToolRules.UpgradeText(spec,w,category,false));
            w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsFalse(game.Apply(0,new Command{kind="upgrade",value=category}),"bought once");
        }
        [Test]public void ThereAreOnlyThreeUpgradesAndABiggerBatteryRefillsAsFast()
        {
            w.position=CentralLayout.Position(CentralStation.Shop);foreach(int c in new[]{-1,1,3,5,6})Assert.IsFalse(game.Apply(0,new Command{kind="upgrade",value=c}));
            float Fill(){float target=Full(),time=0;w.energy=0;w.reload=true;while(w.energy<target&&time<20){game.Tick(Step);time+=Step;}w.reload=false;return time;}
            float small=Fill();Assert.AreEqual(ToolRules.FillSeconds(0),small,.05f);w.upgrades[4]=1;Assert.AreEqual(200,Full(),.01f);Assert.AreEqual(small,Fill(),.05f);
        }
        [Test]public void OldLevelsBecomeSingleUpgradesAndTheExtraMoneyComesBack()
        {
            var s=game.state;s.upgradeRules=0;w.money=1000;w.energy=225;w.owned=31;w.tool=4;
            for(int c=0;c<6;c++)w.upgrades[24+c]=5;   // Flame thrower with everything.
            w.upgrades[0]=1;                            // One $30 power level on the first dryer.
            w.upgrades[6+3]=2;                          // Efficiency only: becomes the battery.
            w.upgrades[12+1]=3;                         // Range only: just money back.
            ToolUpgrades.Migrate(s);
            CollectionAssert.AreEqual(new[]{1,0,1,0,1,0},new ArraySegment<int>(w.upgrades,24,6));Assert.AreEqual(1,w.upgrades[0]);Assert.AreEqual(1,w.upgrades[6+4]);Assert.AreEqual(0,w.upgrades[12+1]);
            foreach(int level in w.upgrades)Assert.That(level,Is.InRange(0,1));Assert.AreEqual(3*2-1,w.upgrades.Sum());
            Assert.Greater(w.money,1000+10000,"a maxed flame thrower cost more than the new three");Assert.Less(w.money,1000+20000);Assert.AreEqual(200,w.energy);
            int money=w.money;ToolUpgrades.Migrate(s);Assert.AreEqual(money,w.money,"only once");Assert.AreEqual(1,s.upgradeRules);
        }
        [Test]public void AnOldSaveFileIsConvertedWhenRead()
        {
            var g=new Expedition();var p=g.AddPlayer(0);p.money=500;p.upgrades[0]=5;p.upgrades[5]=2;string path=Path.Combine(Path.GetTempPath(),"MeltUpgradeTests",Guid.NewGuid()+".json");
            SaveStore.Write(path,g.state);string json=File.ReadAllText(path);StringAssert.Contains("\"upgradeRules\":1",json);File.WriteAllText(path,json.Replace("\"upgradeRules\":1,","").Replace(",\"upgradeRules\":1",""));
            var old=SaveStore.Read(path);Assert.IsNotNull(old);var r=old.players[0];Assert.AreEqual(1,r.upgrades[0]);Assert.AreEqual(1,r.upgrades[4]);Assert.AreEqual(0,r.upgrades[5]);Assert.Greater(r.money,500);
            SaveStore.Write(path,old);var again=SaveStore.Read(path);Assert.AreEqual(r.money,again.players[0].money);File.Delete(path);
        }
        [Test]public void ChangingARuleChangesWhatIsShown()
        {
            var a=new ToolSpec("a","a",0,8,8.5f,1.1f,6.5f);var b=new ToolSpec("b","b",0,16,9.5f,2.2f,13);w.tool=2;
            Assert.AreEqual("8 → 16",ToolRules.UpgradeText(a,w,0,false));Assert.AreEqual("2,2 → 3,3 m",ToolRules.UpgradeText(b,w,2,false));Assert.AreEqual("2.2 → 3.3 m",ToolRules.UpgradeText(b,w,2,true));
            foreach(int i in ToolRules.Upgrades)Assert.AreNotEqual(ToolRules.UpgradeText(a,w,i,false),ToolRules.UpgradeText(b,w,i,false));
            var machine=new MachineSpec{workPower=25};Assert.AreEqual(25,ToolRules.Force(machine,MachineKind.ThermalDrone));machine.workPower=50;Assert.AreEqual(50,ToolRules.Force(machine,MachineKind.ThermalDrone));
        }
        [Test]public void SuitsAndVehiclesUseTheSameStrengthScaleAsTheTools()
        {
            for(int suit=1;suit<=2;suit++){w.exosuit=suit;w.exosuits=3;w.exoMode=2;w.exoEnergy=100;Stand(4);Assert.AreEqual(ExosuitRules.Spec(suit).heatPower,Melt()/Step/IcePerHeat,ExosuitRules.Spec(suit).heatPower*.01f);}
            var engine=game.Automation;var fire=typeof(AutomationEngine).GetMethod("FireThermalVehicle",BindingFlags.Instance|BindingFlags.NonPublic);Assert.IsNotNull(fire);
            {var kind=MachineKind.AdvancedThermalCannon;
                var spec=game.state.automation.rules.specs[(int)kind];var m=new MachineState{kind=kind,battery=spec.battery,position=Eye+Vector3.forward*(face-15)};
                Refill();const float time=.005f;float melted=(float)fire.Invoke(engine,new object[]{m,null,time,spec.range,null,-1});
                Assert.AreEqual(ToolRules.Force(spec,kind),melted/time/IcePerHeat,ToolRules.Force(spec,kind)*.01f,kind.ToString());
            }
        }
        [Test]public void BreakerStrengthIsTheHeatThatClearsTheSameIce()
        {
            foreach(var kind in new[]{MachineKind.Breaker,MachineKind.AdvancedBreaker}){
                var spec=new Expedition().Automation.State.rules.specs[(int)kind];var volume=game.state.volume;var from=Eye+Vector3.forward*(face-2);
                Refill();float broken=volume.Extract(from,Vector3.forward,3.5f,spec.workPower*Step,10,true).ice;Refill();float melted=volume.Heat(from,Vector3.forward,3.5f,1,ToolRules.Force(spec,kind)*Step,true);
                Assert.Greater(broken,0);Assert.AreEqual(broken,melted,broken*.01f);
            }
            var rules=new AutomationRules();foreach(var kind in new[]{MachineKind.Plant,MachineKind.Belt,MachineKind.WaterMelter,MachineKind.Tank,MachineKind.Purifier,MachineKind.Seller,MachineKind.DroneStation,MachineKind.VehicleDock,MachineKind.AutomaticThermalVehicle})Assert.AreEqual(0,ToolRules.Force(rules.specs[(int)kind],kind),kind.ToString());
        }
    }
}
