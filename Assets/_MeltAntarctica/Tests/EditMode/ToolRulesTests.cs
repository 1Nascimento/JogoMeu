using NUnit.Framework;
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
            switch(category){
                case 0:return (float)(Melt()/Step/IcePerHeat);
                case 1:
                    float low=1,high=60;while(high-low>.02f){float d=(low+high)/2;Stand(d);w.energy=50;if(Melt()>0)low=d;else high=d;}return low;
                case 2:Assert.Greater(Melt(),0);return game.state.volume.heatSpots[0].w;
                case 3:float full=Full();w.energy=full;Melt();return full*Step/(full-w.energy);
                case 4:return Full();
                default:float target=Full();w.energy=0;w.reload=true;float time=0;while(w.energy<target&&time<20){game.Tick(Step);time+=Step;}w.reload=false;return time;
            }
        }
        float Full(){w.energy=0;w.reload=true;w.heating=false;for(int i=0;i<10;i++)game.Tick(1);w.reload=false;return w.energy;}
        [Test]public void UpgradeValuesMatchTheSimulationBeforeAndAfterEveryPurchase([NUnit.Framework.Range(0,4)]int tool,[NUnit.Framework.Range(0,5)]int category)
        {
            string[] unit={""," m"," m"," s","%"," s"};float[] tolerance={.01f,.35f,.0001f,.02f,.01f,.045f};
            w.owned=31;w.tool=tool;w.upgrades[tool*6+4]=category==4?0:2;var spec=game.tools[tool];
            for(int level=0;level<=ToolRules.MaxLevel;level++){
                float now=ToolRules.Value(spec,w,category,level),real=Measure(category);
                Assert.AreEqual(now,real,category<1||category==3?now*tolerance[category]:tolerance[category],"level "+level);
                string text=ToolRules.UpgradeText(spec,w,category,false);
                if(level==ToolRules.MaxLevel){Assert.AreEqual(ToolRules.Number(now,false)+unit[category],text);break;}
                string next=ToolRules.Number(ToolRules.Value(spec,w,category,level+1),false);Assert.AreNotEqual(ToolRules.Number(now,false),next,"a purchase always shows");
                Assert.AreEqual(ToolRules.Number(now,false)+" → "+next+unit[category],text);
                w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(game.Apply(0,new Command{kind="upgrade",value=category}));Assert.AreEqual(level+1,w.Level(category));
            }
            w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsFalse(game.Apply(0,new Command{kind="upgrade",value=category}));
        }
        [Test]public void ChangingARuleChangesWhatIsShown()
        {
            var a=new ToolSpec("a","a",0,8,8.5f,1.1f,6.5f);var b=new ToolSpec("b","b",0,16,9.5f,2.2f,13);w.tool=2;
            Assert.AreEqual("8 → 10,8",ToolRules.UpgradeText(a,w,0,false));Assert.AreEqual("16 → 21,6",ToolRules.UpgradeText(b,w,0,false));Assert.AreEqual("16 → 21.6",ToolRules.UpgradeText(b,w,0,true));
            for(int i=1;i<4;i++)Assert.AreNotEqual(ToolRules.UpgradeText(a,w,i,false),ToolRules.UpgradeText(b,w,i,false));
            string use=ToolRules.UpgradeText(a,w,3,false),fill=ToolRules.UpgradeText(a,w,5,false);w.upgrades[2*6+4]=3;Assert.AreNotEqual(use,ToolRules.UpgradeText(a,w,3,false));Assert.AreNotEqual(fill,ToolRules.UpgradeText(a,w,5,false));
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
