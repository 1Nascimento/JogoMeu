using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class DomainTests
    {
        [Test] public void CatalogHasFiveIncreasingPowerTiers()
        {
            var tools=EquipmentCatalog.Defaults();Assert.AreEqual(5,tools.Length);
            for(int i=1;i<tools.Length;i++){Assert.Greater(tools[i].power,tools[i-1].power);Assert.Greater(tools[i].price,tools[i-1].price);}
        }
        [Test] public void ConcurrentDiscoveryCannotPayTwice()
        {
            var game=new Expedition();var ice=game.state.ice[0];ice.remaining=.000001f;
            for(int i=0;i<4;i++){var w=game.AddPlayer(i);w.position=ice.position+new Vector3(0,1,-3);w.heating=true;}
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
            var g=new Expedition();var w=g.AddPlayer(0);var ice=g.state.ice[0];w.position=ice.position+new Vector3(0,1,-3);w.heating=true;w.energy=0;
            g.Tick(.1f);Assert.AreEqual(1,ice.remaining);w.reload=true;g.Tick(.1f);Assert.Greater(w.energy,0);w.reload=false;g.Tick(.1f);Assert.Less(ice.remaining,1);
        }
        [Test] public void InvalidDirectionAndUnknownPeerAreRejected()
        {
            var g=new Expedition();var w=g.AddPlayer(0);
            Assert.IsFalse(g.Apply(7,new Command{kind="sell"}));Assert.IsFalse(g.Apply(0,new Command{kind="input",position=w.position,yaw=float.PositiveInfinity}));
        }
    }
}
