using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class DomainTests
    {
        static void Aim(Expedition g,Worker w,IceState c) {w.position=new Vector3(c.position.x,IceLandscape.Height(g.state,c.position.x,c.position.z)+2,c.position.z);w.pitch=85;}
        [Test] public void CatalogHasFiveIncreasingPowerTiers()
        {
            var tools=EquipmentCatalog.Defaults();Assert.AreEqual(5,tools.Length);
            for(int i=1;i<tools.Length;i++){Assert.Greater(tools[i].power,tools[i-1].power);Assert.Greater(tools[i].price,tools[i-1].price);}
        }
        [Test] public void ConcurrentDiscoveryCannotPayTwice()
        {
            var game=new Expedition();var ice=game.state.ice[0];ice.remaining=.000001f;
            for(int i=0;i<4;i++){var w=game.AddPlayer(i);Aim(game,w,ice);w.heating=true;}
            game.Tick(.1f);int count=0;foreach(var w in game.state.players)if(w.cargo>0)count++;
            Assert.AreEqual(1,count);Assert.AreEqual(0,ice.remaining);
        }
        [Test] public void MaxUpgradeAndInsufficientFundsAreEnforced()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.money=100000;
            for(int i=0;i<5;i++)Assert.IsTrue(g.Apply(0,new Command{kind="upgrade",value=0}));
            int balance=w.money;Assert.IsFalse(g.Apply(0,new Command{kind="upgrade",value=0}));Assert.AreEqual(balance,w.money);
            w.money=0;Assert.IsFalse(g.Apply(0,new Command{kind="buy",value=4}));
        }
        [Test] public void EmptyBatteryPreventsHeatAndRechargeRestoresIt()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var ice=g.state.ice[0];Aim(g,w,ice);w.heating=true;w.energy=0;
            g.Tick(.1f);Assert.AreEqual(1,ice.remaining);w.reload=true;g.Tick(.1f);Assert.Greater(w.energy,0);w.reload=false;g.Tick(.1f);Assert.Less(ice.remaining,1);
        }
        [Test] public void InvalidDirectionAndUnknownPeerAreRejected()
        {
            var g=new Expedition();var w=g.AddPlayer(0);
            Assert.IsFalse(g.Apply(7,new Command{kind="sell"}));Assert.IsFalse(g.Apply(0,new Command{kind="input",position=w.position,yaw=float.PositiveInfinity}));
        }
        [Test] public void LandscapeHasMountainsAndContinuousCellBoundaries()
        {
            var g=new Expedition();float min=100,max=0;
            foreach(var c in g.state.ice){float h=IceLandscape.Height(g.state,c.position.x,c.position.z);min=Mathf.Min(min,h);max=Mathf.Max(max,h);}
            Assert.Greater(max-min,15);
            float edge=IceLandscape.MinX+IceLandscape.Width*8;
            Assert.Less(Mathf.Abs(IceLandscape.Height(g.state,edge-.0001f,12)-IceLandscape.Height(g.state,edge+.0001f,12)),.01f);
            Assert.Less(Mathf.Abs(IceLandscape.Height(g.state,0,IceLandscape.Border-.0001f)-IceLandscape.Height(g.state,0,IceLandscape.Border+.0001f)),.01f);
            int finds=0;foreach(var c in g.state.ice)if(c.loot>0)finds++;Assert.Less(finds,10);
        }
        [Test] public void LegacySaveMigrationPreservesEconomyAndRegionalProgress()
        {
            var old=Expedition.Create(1);old.players=new[]{new Worker{id=0,money=1234,owned=3,tool=1}};
            foreach(var c in old.ice)c.remaining=c.region==0?.4f:.8f;
            var migrated=SaveStore.Migrate(old);SaveStore.Validate(migrated);
            Assert.AreEqual(3,migrated.version);Assert.AreEqual(IceLandscape.Count,migrated.ice.Length);Assert.AreEqual(1234,migrated.players[0].money);
            var g=new Expedition{state=migrated};Assert.AreEqual(.6f,g.Progress(0),.001f);Assert.AreEqual(.2f,g.Progress(1),.001f);
        }
        [Test] public void ClearedGroundCannotMeltAgainSpendEnergyOrPayMoney()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var cell=g.state.ice[1000];cell.remaining=0;Aim(g,w,cell);w.energy=55;w.heating=true;
            float ground=IceLandscape.Height(g.state,cell.position.x,cell.position.z);g.Tick(.1f);
            Assert.AreEqual(0,cell.remaining);Assert.AreEqual(55,w.energy);Assert.AreEqual(0,w.money);
            Assert.AreEqual(IceLandscape.Bedrock(cell.position.x,cell.position.z),ground,.001f);
            Assert.IsFalse(IceLandscape.MeltableAt(g.state,cell.position.x,cell.position.z));
        }
        [Test] public void MapIsLargerAndSnowWallsReplaceOldCoordinateLimits()
        {
            Assert.Greater((IceLandscape.MaxX-IceLandscape.MinX)*(IceLandscape.Back-IceLandscape.Front),30000);
            Assert.Greater(IceLandscape.OutsideHeight(108,25),40);
            var g=new Expedition();var w=g.AddPlayer(0);w.position=new Vector3(54,2,20);
            Assert.IsTrue(g.Apply(0,new Command{kind="input",position=new Vector3(55,2,20)}));
            w.position=new Vector3(0,25,90);Assert.IsTrue(g.Apply(0,new Command{kind="input",position=new Vector3(0,25,91)}));
        }
        [Test] public void VersionTwoSaveMigrationRetainsPurchasesAndClearedRegions()
        {
            var old=Expedition.Create(2);old.players=new[]{new Worker{id=0,money=875,tool=2,owned=7}};
            foreach(var c in old.ice)if(c.region==0)c.remaining=0;old.secondRegion=true;old.coastReward=true;
            var migrated=SaveStore.Migrate(old);SaveStore.Validate(migrated);
            Assert.AreEqual(3,migrated.version);Assert.AreEqual(875,migrated.players[0].money);Assert.AreEqual(7,migrated.players[0].owned);
            foreach(var c in migrated.ice)if(c.region==0)Assert.AreEqual(0,c.remaining);
        }
    }
}
