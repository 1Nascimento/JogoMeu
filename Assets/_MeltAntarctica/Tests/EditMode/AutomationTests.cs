using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class AutomationTests
    {
        [Test] public void RouteGoesAroundARidgeNarrowerThanItsOwnCells()
        {
            // Half-metre ridge, 30 cm wide, with one opening: both sides are level, so only the ground in between shows it.
            bool Ridge(Vector3 p)=>Mathf.Abs(p.x-2.05f)<.15f&&(p.z<5||p.z>8);
            var navigation=new RobotNavigation{ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,Ridge(p)?.5f:0,p.z);firm=true;return true;}};
            var path=navigation.Find(Vector3.zero,new Vector3(5,0,0),.65f,1);Assert.IsNotNull(path,"There is a way through the opening");
            Vector3 at=Vector3.zero;foreach(var point in path){while(Vector3.Distance(at,point)>.01f){at=Vector3.MoveTowards(at,point,.05f);Assert.IsFalse(Ridge(at),"Crosses the ridge at "+at);}}
        }
        [Test] public void DemoContainsAllMachinesAndBothWaterSaleChains()
        {
            var g=new Expedition();AutomationDemo.Prepare(g);var a=g.state.automation;
            foreach(MachineKind kind in Enum.GetValues(typeof(MachineKind)))if(MachineState.Retired(kind))Assert.IsFalse(a.machines.Exists(m=>m.kind==kind),"Retired "+kind);else if(kind==MachineKind.AutomaticThermalVehicle)Assert.IsTrue(a.machines.Exists(m=>m.HasAutopilot&&!m.packed),"Missing the car with its autopilot");else Assert.IsTrue(a.machines.Exists(m=>m.kind==kind&&!m.packed),"Missing "+kind);
            Assert.AreEqual(2,a.machines.FindAll(m=>m.IsRobot).Count);Assert.AreEqual(3,a.machines.FindAll(m=>m.IsDrone).Count);Assert.IsTrue(a.machines.Exists(m=>m.HasAutopilot&&m.hasArea));Assert.IsTrue(a.machines.Exists(m=>m.IsCar&&!m.autopilot&&!m.hasArea));Assert.AreEqual(2,a.machines.FindAll(m=>m.kind==MachineKind.Seller).Count);
            foreach(var m in a.machines){
                if(m.kind==MachineKind.Belt)Assert.IsNotNull(g.Automation.Root(m),"Disconnected belt "+m.id);
                if(m.IsRobot||m.IsWater||m.IsDroneStation||m.IsVehicleDock)Assert.IsTrue(a.Find(m.plant)?.IsPlant==true);if(m.IsDrone)Assert.IsTrue(a.Find(m.plant).IsDroneStation);
                if(m.IsVehicle)Assert.IsTrue(a.Find(m.chargeStation)?.IsVehicleDock==true);
                if(m.output!=0)Assert.LessOrEqual(Vector3.Distance(m.position,a.Find(m.output).position),AutomationPlumbing.MaxReach);
            }
            var sellers=a.machines.FindAll(m=>m.kind==MachineKind.Seller);int money=g.Player(0).money;
            g.Automation.Tick(1);Assert.Greater(a.waterProduced,0);Assert.Greater(a.waterPurified,0);g.Automation.Tick(10);
            Assert.Greater(g.Player(0).money,money);foreach(var seller in sellers)Assert.Greater(seller.soldLitres,0);
            Assert.Greater(a.processedIce,0);a.Validate();
            Assert.IsTrue(g.InfiniteEnergy);foreach(var p in a.machines)if(p.IsPlant)Assert.GreaterOrEqual(p.energy,g.Automation.Spec(p).energy*.75f-1e-4f);
            Assert.IsFalse(JsonUtility.FromJson<ExpeditionState>(JsonUtility.ToJson(g.state)).infiniteEnergy,"Demo energy never reaches a save");Assert.IsFalse(new Expedition().InfiniteEnergy);
        }
        static Expedition Fixture(){var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);g.state.secondRegion=true;g.AddPlayer(0);g.InfiniteMoney=true;g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,.16f,p.z);firm=true;return Mathf.Abs(p.x)<94&&p.z>-6&&p.z<180;};return g;}
        static MachineState Buy(Expedition g,MachineKind kind){var w=g.Player(0);w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="auto/buy",value=(int)kind}));return g.state.automation.machines[g.state.automation.machines.Count-1];}
        static void Place(Expedition g,MachineState m,Vector3 p,float yaw=180,int next=0,int bend=0){g.Player(0).position=p+Vector3.up;bool result=g.Automation.CanPlace(m,p,yaw,bend,next,out string message);Assert.IsTrue(result,message);Assert.IsTrue(g.Apply(0,new Command{kind="auto/place",value=m.id,position=p,yaw=yaw,target=next,mode=bend}));}
        [Test] public void SnowOnlyExtractionNeverRemovesIce(){
            var g=Fixture();int id=VolumeWorld.Id(90,1,102);g.state.volume.Set(id,new FrozenMass(.6f,.4f),false);
            var r=g.state.volume.ExtractCell(id,50,.2f,null,true);Assert.AreEqual(.2f,r.snow,.00001f);Assert.AreEqual(0,r.ice);Assert.AreEqual(.6f,g.state.volume.Get(id).ice,.00001f);
        }
        [Test] public void WaterLineConnectsItselfSellsAloneAndConservesLitres(){
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(-20,.16f,10));p.energy=4;
            var melter=Buy(g,MachineKind.WaterMelter);Place(g,melter,new Vector3(-8,.16f,10));
            var purifier=Buy(g,MachineKind.Purifier);Place(g,purifier,new Vector3(0,.16f,10));
            var seller=Buy(g,MachineKind.Seller);Place(g,seller,new Vector3(8,.16f,10));
            melter.stock=1;int money=g.Player(0).money;for(int i=0;i<4;i++)g.Automation.Tick(25);var a=g.state.automation;
            foreach(var m in new[]{melter,purifier,seller})Assert.AreEqual(p.id,m.plant,"Power reaches everything nearby");Assert.AreEqual(purifier.id,melter.output);Assert.AreEqual(seller.id,purifier.output);
            Assert.AreEqual(900,a.waterProduced,.01);Assert.AreEqual(810,a.waterSold,.01);Assert.AreEqual(money+(int)(810*a.rules.purePrice),g.Player(0).money,1);
            double held=0;foreach(var m in new[]{melter,purifier,seller})held+=m.rawWater+m.pureWater;Assert.AreEqual(a.waterProduced,held+a.waterWaste+a.waterSold,.01);Assert.Less(p.energy,4);
            var restored=JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(a));restored.Validate();Assert.AreEqual(a.waterSold,restored.waterSold,.00001);
            p.energy=0;melter.stock=1;double old=a.waterProduced;g.Automation.Tick(2);Assert.AreEqual(old,a.waterProduced);
            // Without the purifier the same plant connects straight to the terminal once it is within reach.
            p.energy=4;g.Player(0).position=purifier.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/pack",value=purifier.id}));g.Player(0).position=seller.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/pack",value=seller.id}));
            Place(g,seller,new Vector3(0,.16f,10));g.Automation.Tick(4);Assert.AreEqual(seller.id,melter.output);
        }
        [Test] public void EmptyPlantAlwaysRestartsByItself()
        {
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));p.energy=0;p.stock=0;g.Automation.Tick(20);
            Assert.Greater(p.energy,.05f,"A dead plant would leave the whole line stopped");double low=p.energy;for(int i=0;i<10;i++)g.Automation.Tick(30);Assert.Greater(p.energy,low);Assert.Less(p.energy,.35f,"Only enough to send a breaker for ice");
        }
        [Test] public void PlacedBreakerFindsIceFeedsBothPlantsAndEarnsMoney()
        {
            var g=Fixture();for(int z=108;z<=118;z++)for(int x=90;x<=102;x++)for(int y=0;y<=1;y++)g.state.volume.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));var water=Buy(g,MachineKind.WaterMelter);Place(g,water,new Vector3(-9,.16f,10));var seller=Buy(g,MachineKind.Seller);Place(g,seller,new Vector3(-17,.16f,10));
            var r=Buy(g,MachineKind.Breaker);Place(g,r,new Vector3(4,.16f,18));int money=g.Player(0).money;
            for(int i=0;i<4800&&g.state.automation.waterSold<2000;i++)g.Tick(.1f);
            Assert.Greater(g.state.automation.processedIce,0,r.message);Assert.Greater(g.state.automation.waterSold,1999,r.message+" / "+water.message+" / "+seller.message);Assert.Greater(g.Player(0).money,money+500);
        }
        [Test] public void UpgradesReplaceTheAdvancedMachinesInTheShop()
        {
            var g=Fixture();g.InfiniteMoney=false;var w=g.Player(0);w.money=1000000;w.position=CentralLayout.Position(CentralStation.Shop);var rules=g.state.automation.rules;
            foreach(var kind in new[]{MachineKind.AdvancedPlant,MachineKind.AdvancedBreaker,MachineKind.Tank,MachineKind.Splitter,MachineKind.Pipe})Assert.IsFalse(g.Apply(0,new Command{kind="auto/buy",value=(int)kind}),kind+" left the shop");
            foreach(var kind in new[]{MachineKind.Plant,MachineKind.Breaker,MachineKind.WaterMelter}){
                var m=Buy(g,kind);int before=w.money,price=AutomationEngine.UpgradePrice(rules,m);Assert.Greater(price,0);Assert.IsTrue(AutomationEngine.CanUpgrade(m));w.money=price-1;Assert.IsFalse(g.Apply(0,new Command{kind="auto/upgrade",value=m.id}));
                w.money=before;Assert.IsTrue(g.Apply(0,new Command{kind="auto/upgrade",value=m.id}));Assert.AreEqual(before-price,w.money);Assert.IsFalse(AutomationEngine.CanUpgrade(m));Assert.IsFalse(g.Apply(0,new Command{kind="auto/upgrade",value=m.id}),"One upgrade each");
            }
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/buy",value=(int)MachineKind.WaterMelter}),"One water plant per player");
            var restored=JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(g.state.automation));restored.Validate();Assert.IsTrue(restored.machines.Exists(m=>m.IsWaterPlant&&m.upgraded));
        }
        static (MachineState plant,MachineState belt,MachineState breaker) Chain(Expedition g)
        {
            var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));var b=Buy(g,MachineKind.Belt);Vector3 bp=AutomationPorts.Inlet(p)-Quaternion.Euler(0,180,0)*AutomationPorts.BeltLocal(1,0);Place(g,b,bp,180,p.id);
            var r=Buy(g,MachineKind.Breaker);Place(g,r,new Vector3(-3.2f,.16f,13));Assert.IsTrue(g.Apply(0,new Command{kind="auto/link",value=r.id,target=p.id,secondary=b.id}));
            g.Player(0).position=new Vector3(0,1,24);Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=r.id,position=new Vector3(0,1,29),radius=4}));return(p,b,r);
        }
        [Test] public void MechanicalRemovalCollectsOnlyIceAndPaysNoThermalCredit()
        {
            var g=Fixture();int id=VolumeWorld.Id(90,1,102);g.state.volume.Set(id,new FrozenMass(.6f,.4f),false);var result=g.state.volume.ExtractCell(id,16.8f,2);
            Assert.AreEqual(.6f,result.ice,.00001f);Assert.AreEqual(.4f,result.snow,.00001f);Assert.AreEqual(0,g.state.volume.Get(id).Total);Assert.AreEqual(0,g.Player(0).ReportValue);Assert.AreEqual(0,g.state.volume.ExtractCell(id,100,2).Total);
        }
        [Test] public void MechanicalResistanceAndCargoLimitAreIndependentOfThermalReward()
        {
            var g=Fixture();int a=VolumeWorld.Id(90,1,102),b=a+1;g.state.volume.Set(a,new FrozenMass(0,1),false);g.state.volume.Set(b,new FrozenMass(1,0),false);Assert.AreEqual(1,g.state.volume.ExtractCell(a,6,1).snow);Assert.AreEqual(.25f,g.state.volume.ExtractCell(b,6,1).ice);Assert.AreEqual(.1f,g.state.volume.ExtractCell(b,100,.1f).ice,.00001f);Assert.AreEqual(.65f,g.state.volume.Get(b).ice,.00001f);
        }
        [Test] public void GenerationUsesKilowattsAndStopsWithoutCapacity()
        {
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));p.energy=0;p.stock=1;g.Automation.Tick(1);Assert.AreEqual(.02f,p.energy,.00001f);Assert.AreEqual(.98f,p.stock,.00001f);Assert.AreEqual(72,p.generatedKW,.001f);
            p.energy=4;double stock=p.stock;g.Automation.Tick(2);Assert.AreEqual(stock,p.stock);p.energy=1;p.stock=0;g.Automation.Tick(1);Assert.AreEqual(0,p.generatedKW);Assert.AreEqual(1,p.energy);
        }
        [Test] public void StarterChargeSurvivesPackingAndSaveWithoutRenewal()
        {
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));p.energy=.123f;p.stock=2;g.Player(0).position=p.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/pack",value=p.id}));Place(g,p,new Vector3(8,.16f,10));Assert.AreEqual(.123f,p.energy);
            string file=Path.Combine(Path.GetTempPath(),"MeltAutoTests",Guid.NewGuid()+".json");SaveStore.Write(file,g.state);var restored=SaveStore.Read(file);Assert.IsNotNull(restored);Assert.AreEqual(.123f,restored.automation.Find(p.id).energy);Assert.AreEqual(2,restored.automation.Find(p.id).stock);Assert.IsTrue(restored.automation.Find(p.id).seedGranted);File.Delete(file);
        }
        [Test] public void UnlimitedMoneyOnlyBypassesMachinePurchasePayment()
        {
            var g=Fixture();g.Player(0).money=47;var p=Buy(g,MachineKind.Plant);Assert.AreEqual(47,g.Player(0).money);Assert.AreEqual(.6f,p.energy);g.InfiniteMoney=false;Assert.IsFalse(g.Apply(0,new Command{kind="auto/buy",value=0}));
        }
        [Test] public void PlacementRejectsSnowAndOverlapsWithoutSpendingResources()
        {
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));var q=Buy(g,MachineKind.Plant);Assert.IsFalse(g.Automation.CanPlace(q,p.position,0,0,0,out _));g.Automation.navigation.ground=(Vector3 x,out Vector3 point,out bool firm)=>{point=x;firm=false;return true;};Assert.IsFalse(g.Automation.CanPlace(q,new Vector3(12,.16f,10),0,0,0,out _));Assert.IsTrue(q.packed);Assert.AreEqual(0f,q.energy);
        }
        [Test] public void FullChainExtractsReturnsConveysAndProcessesRealMass()
        {
            var g=Fixture();for(int z=105;z<=109;z++)for(int x=93;x<=98;x++)for(int y=0;y<=1;y++)g.state.volume.Set(VolumeWorld.Id(x,y,z),y==1?new FrozenMass(.7f,.3f):new FrozenMass(1,0),false);
            var chain=Chain(g);bool collected=false,transit=false,charged=false;double initialEnergy=chain.plant.energy+chain.breaker.battery;
            for(int i=0;i<6000;i++){g.Tick(.1f);collected|=chain.breaker.cargo>0;transit|=g.state.automation.lots.Count>0;charged|=chain.breaker.battery>.25f;}
            var s=g.state.automation;Assert.IsTrue(charged,"No recharge: "+chain.breaker.message);Assert.IsTrue(collected,"No extraction: "+chain.breaker.message);Assert.IsTrue(transit,"No delivery: "+chain.breaker.message);Assert.Greater(s.processedIce,0);Assert.Greater(s.generatedEnergy,0);Assert.AreEqual(0,g.Player(0).meltedVolume);
            double material=chain.plant.stock+chain.breaker.cargo+s.processedIce;foreach(var lot in s.lots)material+=lot.ice;Assert.AreEqual(s.extractedIce,material,.0005);Assert.AreEqual(initialEnergy+s.generatedEnergy,chain.plant.energy+chain.breaker.battery+s.spentEnergy,.002);
        }
        [Test] public void BreakerDigsThroughSnowCoverAndCollectsOnlyTheIceBeneath()
        {
            var g=Fixture();
            // Ice core fully wrapped by snow-only cells: no ice face is exposed.
            for(int z=104;z<=110;z++)for(int x=92;x<=99;x++)for(int y=0;y<=2;y++){bool core=z>104&&z<110&&x>92&&x<99&&y<2;g.state.volume.Set(VolumeWorld.Id(x,y,z),core?new FrozenMass(1,0):new FrozenMass(0,1),false);}
            for(int z=92;z<=112;z++)for(int x=86;x<=106;x++)if(z<104||z>110||x<92||x>99)for(int y=0;y<=2;y++)Assert.AreEqual(0,g.state.volume.Get(x,y,z).Total);
            var chain=Chain(g);bool cleared=false,collected=false;
            for(int i=0;i<6000&&!collected;i++){g.Tick(.1f);cleared|=g.state.automation.discardedSnow>0;collected|=g.state.automation.extractedIce>0;}
            Assert.IsTrue(cleared,"Snow cover was not removed: "+chain.breaker.message);Assert.IsTrue(collected,"Buried ice was not collected: "+chain.breaker.message);
            Assert.AreEqual(g.state.automation.extractedIce,chain.breaker.cargo+chain.plant.stock+g.state.automation.processedIce+LotIce(g),.0005,"Only ice enters the cargo chain");
        }
        // A low sheet of ice, the edge of any yard: too high to climb, too low to have a wall to work from.
        static MachineState BreakerBeside(Expedition g,int depth,FrozenMass mass,int x0=92,int x1=100,int z0=104)
        {
            for(int z=z0;z<z0+depth;z++)for(int x=x0;x<=x1;x++)g.state.volume.Set(VolumeWorld.Id(x,0,z),mass,false);
            var c=Chain(g);c.plant.energy=8;c.plant.stock=0;c.breaker.battery=g.state.automation.rules.specs[(int)MachineKind.Breaker].battery;
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=c.breaker.id,position=new Vector3(0,1,29),radius=8}));var flat=g.Automation.navigation.ground;
            g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{bool ok=flat(p,out floor,out firm);floor.y=Mathf.Max(floor.y,g.state.volume.SurfaceHeight(p.x,p.z));return ok;};return c.breaker;
        }
        static float Left(Expedition g,int x0,int x1,int z0,int z1){float t=0;for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){int id=VolumeWorld.Id(x,0,z);if(g.state.volume.NodeDensity(id)>=.5f)t+=g.state.volume.Get(id).Total;}return t;}
        [TestCase(.8f)][TestCase(.65f)][TestCase(.52f)] public void BreakerClearsALowSheetWithoutTrappingItself(float height)
        {
            var g=Fixture();var r=BreakerBeside(g,7,new FrozenMass(height,0));Assert.Greater(Left(g,92,100,104,110),25);
            for(int i=0;i<9000&&Left(g,92,100,104,110)>0;i++){g.Tick(.1f);foreach(var m in g.state.automation.machines)if(m.IsPlant)m.stock=Math.Min(m.stock,2);}
            Assert.AreEqual(0,Left(g,92,100,104,110),.001f,r.message+" at "+r.position);Assert.Greater(g.state.automation.extractedIce,20);
        }
        [Test] public void BreakerClearsSnowWhenThereIsNoIce()
        {
            var g=Fixture();var r=BreakerBeside(g,4,new FrozenMass(0,.9f));
            for(int i=0;i<6000&&Left(g,92,100,104,107)>0;i++)g.Tick(.1f);
            Assert.AreEqual(0,Left(g,92,100,104,107),.001f,r.message+" at "+r.position);Assert.AreEqual(0,g.state.automation.extractedIce);Assert.AreEqual(0,r.cargo);
        }
        [Test] public void BreakerOpensAWayToAnAreaMarkedInsideTheIce()
        {
            var g=Fixture();var r=BreakerBeside(g,17,new FrozenMass(1,0),84,108);
            for(int z=104;z<=120;z++)for(int x=84;x<=108;x++)for(int y=1;y<4;y++)g.state.volume.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            // A route still being computed when the area is marked must not leave the breaker waiting for it forever.
            var nav=g.Automation.navigation;nav.incremental=true;for(int i=1;i<9;i++)nav.Find(r.position,r.position+Vector3.back*i*3,.5f,r.id);Assert.IsTrue(nav.Deferred);nav.incremental=false;
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=r.id,position=new Vector3(0,1,38),radius=3}));
            for(int i=0;i<1200&&g.state.automation.extractedIce<=0;i++)g.Tick(.1f);
            Assert.Greater(g.state.automation.extractedIce,0,r.message+" at "+r.position);
        }
        static double LotIce(Expedition g){double t=0;foreach(var lot in g.state.automation.lots)t+=lot.ice;return t;}
        [Test] public void BrokenAndPackedConveyorsPreserveTransitCargo()
        {
            var g=Fixture();var c=Chain(g);g.state.automation.lots.Add(new IceLot{id=g.state.automation.nextLot++,belt=c.belt.id,ice=.3f,progress=.6f});c.plant.packed=true;g.Automation.Tick(10);Assert.AreEqual(.6f,g.state.automation.lots[0].progress);c.belt.packed=true;g.Automation.Tick(10);Assert.AreEqual(.3f,g.state.automation.lots[0].ice);
        }
        [Test] public void FullStoreStopsBeltWithoutLosingOrConsumingIce()
        {
            var g=Fixture();var c=Chain(g);c.plant.stock=30;c.plant.energy=4;c.breaker.on=false;g.state.automation.lots.Add(new IceLot{id=g.state.automation.nextLot++,belt=c.belt.id,ice=.4f,progress=1});g.Automation.Tick(1);Assert.AreEqual(30,c.plant.stock);Assert.AreEqual(4,c.plant.energy);Assert.AreEqual(.4f,g.state.automation.lots[0].ice);StringAssert.Contains("cheio",c.belt.message);
        }
        [Test] public void EmptyBatteryAndBlockedPathsNeverTeleportOrDeleteCargo()
        {
            var g=Fixture();var c=Chain(g);c.breaker.battery=0;c.breaker.cargo=1;var before=c.breaker.position;g.Automation.Tick(10);Assert.AreEqual(before,c.breaker.position);Assert.AreEqual(1,c.breaker.cargo);Assert.AreEqual(MachineMode.NoEnergy,c.breaker.mode);
            c.breaker.battery=.3f;g.Automation.sceneClear=(a,b,r,id)=>false;g.Automation.Tick(10);Assert.AreEqual(before,c.breaker.position);Assert.AreEqual(1,c.breaker.cargo);
        }
        [Test] public void InvalidMachineSnapshotCannotMutateLiveState()
        {
            var g=Fixture();Buy(g,MachineKind.Plant);var packet=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state)));packet.automation.machines[0].energy=-1;Assert.Throws<InvalidDataException>(()=>packet.Apply(g.state));Assert.Greater(g.state.automation.machines[0].energy,0);
        }
        [Test] public void CurvedAndStraightSegmentsDeliverOneLotExactlyOnce()
        {
            var g=Fixture();var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));var curve=Buy(g,MachineKind.Belt);Vector3 pos=AutomationPorts.Inlet(p)-Quaternion.Euler(0,90,0)*AutomationPorts.BeltLocal(1,1);Place(g,curve,pos,90,p.id,1);
            var straight=Buy(g,MachineKind.Belt);pos=AutomationPorts.Inlet(curve)-Quaternion.Euler(0,90,0)*AutomationPorts.BeltLocal(1,0);Place(g,straight,pos,90,curve.id);
            g.state.automation.lots.Add(new IceLot{id=g.state.automation.nextLot++,belt=straight.id,ice=.4,progress=.8f});g.Automation.Tick(20);Assert.AreEqual(0,g.state.automation.lots.Count);Assert.AreEqual(.4,p.stock+g.state.automation.processedIce,.000001);
        }
        [Test] public void GenerationIsIndependentOfTickSubdivisionAndZeroTime()
        {
            var a=Fixture();var b=Fixture();var pa=Buy(a,MachineKind.Plant);var pb=Buy(b,MachineKind.Plant);Place(a,pa,new Vector3(0,.16f,10));Place(b,pb,new Vector3(0,.16f,10));pa.energy=pb.energy=0;pa.stock=pb.stock=2;a.Automation.Tick(10);for(int i=0;i<100;i++)b.Automation.Tick(.1f);Assert.AreEqual(pa.stock,pb.stock,.000001);Assert.AreEqual(pa.energy,pb.energy,.00001f);float energy=pa.energy;a.Automation.Tick(0);Assert.AreEqual(energy,pa.energy);
        }
        static (MachineState plant,MachineState station,MachineState drone) DroneFleet(Expedition g,MachineKind kind=MachineKind.ThermalDrone)
        {
            var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));p.energy=4;var st=Buy(g,MachineKind.DroneStation);Place(g,st,new Vector3(-8,.16f,12));Assert.IsTrue(g.Apply(0,new Command{kind="auto/power",value=st.id,target=p.id}));
            var d=Buy(g,kind);Place(g,d,new Vector3(-8,.16f,17));Assert.IsTrue(g.Apply(0,new Command{kind="auto/link",value=d.id,target=st.id}));return(p,st,d);
        }
        [Test] public void DroneChargesAtStationMeltsTopDownAndEarnsOnlyThermalCredit()
        {
            var g=Fixture();var f=DroneFleet(g);var v=g.state.volume;
            for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(.5f,.5f),false);
            g.Player(0).position=new Vector3(0,1,24);Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=f.drone.id,position=new Vector3(0,1,28),radius=3}));
            bool charged=false,flew=false,bottomIntactAtFirstMelt=false;double firstMelt=0;
            for(int i=0;i<3000;i++){g.Tick(.1f);charged|=f.drone.battery>.5f;flew|=f.drone.position.y>4;
                if(firstMelt==0&&g.Player(0).meltedVolume>0){firstMelt=g.Player(0).meltedVolume;bottomIntactAtFirstMelt=true;for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)bottomIntactAtFirstMelt&=v.Get(x,0,z).Total>=.999f;}}
            Assert.IsTrue(charged,"Drone did not recharge: "+f.drone.message);Assert.IsTrue(flew,"Drone did not fly over the block");
            Assert.Greater(g.Player(0).meltedVolume,0,f.drone.message);Assert.IsTrue(bottomIntactAtFirstMelt,"Melting must start at the top");
            Assert.AreEqual(0,g.state.automation.extractedIce);Assert.AreEqual(0,f.plant.stock,1e-6,"Drones never produce ice");Assert.Greater(g.state.automation.spentEnergy,0);
        }
        [Test] public void AreaRadiusRespectsEachMachineCapacityAndLockedSectors()
        {
            var g=Fixture();var basic=DroneFleet(g).drone;var advanced=Buy(g,MachineKind.AdvancedThermalDrone);Place(g,advanced,new Vector3(-6,.16f,17));g.Player(0).position=new Vector3(0,1,24);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/area",value=basic.id,position=new Vector3(0,1,40),radius=14}),"Basic drone covers smaller sectors");
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=advanced.id,position=new Vector3(0,1,40),radius=14}));
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=basic.id,position=new Vector3(0,1,40),radius=AutomationRules.MaxAreaRadius(MachineKind.ThermalDrone)}));
            Assert.Less(AutomationRules.MaxAreaRadius(MachineKind.Breaker),AutomationRules.MaxAreaRadius(MachineKind.AdvancedBreaker));
            g.state.secondRegion=false;Assert.IsFalse(g.Apply(0,new Command{kind="auto/area",value=advanced.id,position=new Vector3(0,1,IceLandscape.Border),radius=4}),"Locked sector");
        }
        [Test] public void FullNewFleetSurvivesSaveWithStateIntact()
        {
            var g=new Expedition();AutomationDemo.Prepare(g);g.Automation.Tick(5);var a=g.state.automation;
            var cannon=a.machines.Find(m=>m.HasAutopilot);var drone=a.machines.Find(m=>m.IsDrone);
            string file=Path.Combine(Path.GetTempPath(),"MeltAutoTests",Guid.NewGuid()+".json");SaveStore.Write(file,g.state);var saved=SaveStore.Read(file);File.Delete(file);
            Assert.IsNotNull(saved);var b=saved.automation;b.Validate();Assert.AreEqual(a.machines.Count,b.machines.Count);
            foreach(var m in a.machines){var r=b.Find(m.id);Assert.AreEqual(m.kind,r.kind);Assert.AreEqual(m.position.x,r.position.x,1e-4);Assert.AreEqual(m.plant,r.plant);Assert.AreEqual(m.hasArea,r.hasArea);Assert.AreEqual(m.areaRadius,r.areaRadius,1e-4);Assert.AreEqual(m.battery,r.battery,1e-5);Assert.AreEqual(m.energy,r.energy,1e-5);Assert.AreEqual(m.stock,r.stock,1e-6);}
            var c=b.Find(cannon.id);Assert.IsTrue(c.HasAutopilot&&c.hasArea);Assert.AreEqual(cannon.area,c.area);Assert.AreEqual(cannon.chargeStation,c.chargeStation);Assert.AreEqual(cannon.aimYaw,c.aimYaw,1e-4);Assert.AreEqual(0,c.operatorSlot);
            Assert.AreEqual(drone.mode,b.Find(drone.id).mode);Assert.IsFalse(saved.infiniteEnergy);Assert.IsFalse(saved.infiniteMoney);
        }
        [Test] public void DroneFinishesAreaAndParksOnItsPad()
        {
            var g=Fixture();var f=DroneFleet(g,MachineKind.AdvancedThermalDrone);var v=g.state.volume;
            for(int z=104;z<=105;z++)for(int x=94;x<=95;x++)v.Set(VolumeWorld.Id(x,0,z),new FrozenMass(.3f,.2f),false);
            g.Player(0).position=new Vector3(0,1,24);Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=f.drone.id,position=new Vector3(-1,1,27),radius=3}));
            for(int i=0;i<4000&&!(f.drone.taskComplete&&Vector3.Distance(f.drone.position,AutomationEngine.StationPad(f.station,0))<.2f);i++)g.Tick(.1f);
            Assert.IsTrue(f.drone.taskComplete,f.drone.message);for(int z=104;z<=105;z++)for(int x=94;x<=95;x++)Assert.AreEqual(0,v.Get(x,0,z).Total,1e-5);
            Assert.Less(Vector3.Distance(f.drone.position,AutomationEngine.StationPad(f.station,0)),.2f,"Drone returns to its pad: "+f.drone.message);
        }
        // On the real glacier melting leaves worn ice that is not drawn: drones used to aim at it and hover there forever.
        [Test] public void DronesClearNaturalIceWithoutStopping()
        {
            var g=new Expedition();g.AddPlayer(0);g.state.EnsureVolume();AutomationDemo.Prepare(g);var a=g.state.automation;a.machines.RemoveAll(m=>!m.IsPlant&&!m.IsDrone&&!m.IsDroneStation);
            var drones=a.machines.FindAll(m=>m.IsDrone);Assert.AreEqual(3,drones.Count);foreach(var d in drones)Assert.Greater(g.Automation.TaskMass(d),300);
            for(int i=0;i<12000&&!drones.TrueForAll(d=>d.taskComplete);i++){foreach(var p in a.machines)if(p.IsPlant)p.energy=4;g.Tick(.05f);}
            foreach(var d in drones){Assert.IsTrue(d.taskComplete,d.kind+" stopped with "+g.Automation.TaskMass(d)+" m3 left: "+d.message);Assert.AreEqual(0,g.Automation.TaskMass(d),.001);}
        }
        [Test] public void DroneLinksOnlyToStationsAndStationsOnlyToPlants()
        {
            var g=Fixture();var f=DroneFleet(g);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/link",value=f.drone.id,target=f.plant.id}));Assert.IsFalse(g.Apply(0,new Command{kind="auto/power",value=f.station.id,target=f.drone.id}));
            for(int i=0;i<3;i++){var extra=Buy(g,MachineKind.ThermalDrone);Place(g,extra,new Vector3(-12+i*2.5f,.16f,20));Assert.AreEqual(i<3,g.Apply(0,new Command{kind="auto/link",value=extra.id,target=f.station.id}));}
            var fifth=Buy(g,MachineKind.ThermalDrone);Place(g,fifth,new Vector3(-12,.16f,24));Assert.IsFalse(g.Apply(0,new Command{kind="auto/link",value=fifth.id,target=f.station.id}),"Four pads per station");
            var restored=JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(g.state.automation));restored.Validate();Assert.AreEqual(f.station.id,restored.Find(f.drone.id).plant);
        }
        [Test] public void SaveAndSnapshotPreserveTransitAndTaskAssociations()
        {
            var g=Fixture();var c=Chain(g);g.state.automation.lots.Add(new IceLot{id=g.state.automation.nextLot++,belt=c.belt.id,ice=.375,progress=.37f});c.breaker.cargo=1.125;c.breaker.battery=.17f;c.plant.stock=2.25;
            string file=Path.Combine(Path.GetTempPath(),"MeltAutoTests",Guid.NewGuid()+".json");SaveStore.Write(file,g.state);var saved=SaveStore.Read(file);Assert.IsNotNull(saved);Assert.AreEqual(1.125,saved.automation.Find(c.breaker.id).cargo);Assert.AreEqual(.375,saved.automation.lots[0].ice);Assert.AreEqual(.37f,saved.automation.lots[0].progress);Assert.AreEqual(c.plant.id,saved.automation.Find(c.breaker.id).plant);Assert.IsTrue(saved.automation.Find(c.breaker.id).hasArea);
            var wire=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state)));var client=wire.Apply(null);Assert.AreEqual(.375,client.automation.lots[0].ice);Assert.AreEqual(c.breaker.position,client.automation.Find(c.breaker.id).position);File.Delete(file);
        }
        [Test] public void ChargedRobotLeavesTheDockBeforeTheNextRobotCharges()
        {
            var g=Fixture();var c=Chain(g);var melt=Buy(g,MachineKind.Breaker);Place(g,melt,new Vector3(-5,.16f,6));Assert.IsTrue(g.Apply(0,new Command{kind="auto/link",value=melt.id,target=c.plant.id,secondary=c.belt.id}));
            c.breaker.position=AutomationPorts.Dock(c.plant,0);c.breaker.battery=.319f;c.breaker.returning=true;c.breaker.mode=MachineMode.Charging;melt.returning=true;melt.mode=MachineMode.Returning;
            for(int i=0;i<400;i++)g.Automation.Tick(.1f);Assert.IsFalse(c.breaker.leavingDock);Assert.Greater(AutomationEngine.FlatDistance(c.breaker.position,AutomationPorts.Dock(c.plant,0)),1.5f);Assert.Greater(melt.battery,.1f,melt.message);
        }
        [Test] public void ChargingRequiresPhysicalContactAtTheSameHeight()
        {
            var g=Fixture();var c=Chain(g);c.breaker.position=AutomationPorts.Dock(c.plant,0)+Vector3.up*8;c.breaker.battery=.01f;c.breaker.returning=true;c.breaker.mode=MachineMode.Returning;g.Automation.Tick(.1f);Assert.AreEqual(.01f,c.breaker.battery);Assert.Greater(c.breaker.position.y,7);Assert.Less(c.breaker.position.y,8.16f);
        }
        [Test] public void ExhaustedAndUnreachableAreasPauseWithoutInventingMaterial()
        {
            var g=Fixture();var c=Chain(g);c.breaker.battery=.3f;var before=c.breaker.position;g.Automation.Tick(1);
            Assert.AreEqual(MachineMode.Empty,c.breaker.mode);StringAssert.Contains("Área concluída",c.breaker.message);Assert.AreEqual(0,g.state.automation.extractedIce);Assert.AreEqual(before,c.breaker.position);
            g.state.volume.Set(VolumeWorld.Id(96,30,105),new FrozenMass(1,0),false);g.Automation.Tick(6);
            Assert.AreEqual(MachineMode.Blocked,c.breaker.mode);StringAssert.Contains("Sem acesso",c.breaker.message);Assert.AreEqual(0,c.breaker.cargo);Assert.AreEqual(0,g.Player(0).meltedVolume);Assert.AreEqual(before,c.breaker.position);
        }
        [Test] public void ManualCargoRecoveryRestartsACompletelyEmptyPlantAndRobot()
        {
            var g=Fixture();var c=Chain(g);c.plant.energy=0;c.plant.stock=0;c.breaker.battery=0;c.breaker.cargo=1.2;
            var w=g.Player(0);w.position=c.breaker.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/recoverCargo",value=c.breaker.id}));Assert.AreEqual(1.2,w.iceCargo);Assert.AreEqual(0,c.breaker.cargo);
            w.position=c.plant.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/feed",value=c.plant.id}));Assert.AreEqual(0,w.iceCargo);Assert.AreEqual(1.2,c.plant.stock);
            w.position=c.breaker.position+Vector3.up;Assert.IsTrue(g.Apply(0,new Command{kind="auto/pack",value=c.breaker.id}));Place(g,c.breaker,AutomationPorts.Dock(c.plant,0));Assert.AreEqual(0,c.breaker.battery);
            g.Automation.Tick(30);Assert.Greater(g.state.automation.generatedEnergy,.5);Assert.Greater(c.breaker.battery,.15f,c.breaker.message);Assert.IsTrue(c.plant.seedGranted);Assert.AreEqual(0,g.Player(0).ReportValue);
        }
    }
}
