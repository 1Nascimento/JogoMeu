using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class BuriedFindTests
    {
        static readonly int[] Old={0,397,1142},New={973,784,1204};
        static void MeltCell(Expedition g,int cell)
        {
            int cx=cell%IceLandscape.Columns*3,cz=cell/IceLandscape.Columns*3;
            for(int y=0;y<VolumeWorld.NY;y++)for(int z=0;z<3;z++)for(int x=0;x<3;x++)g.state.volume.MeltCell(VolumeWorld.Id(cx+x,y,cz+z),10000);
            g.RefreshVolumeProgress();
        }
        // Rewrites a state the way saves looked before the finds moved: former cells, and no layout fields in the file.
        static ExpeditionState LoadAsOldSave(Expedition g,bool paid)
        {
            string path=Path.Combine(Path.GetTempPath(),"MeltFindTests",Guid.NewGuid()+".json");SaveStore.Write(path,g.state);
            for(int k=0;k<3;k++){g.state.ice[New[k]].loot=0;g.state.ice[Old[k]].loot=1+Old[k]%6;g.state.ice[Old[k]].remaining=paid?0:1;}
            g.state.findLayout=0;string json=JsonUtility.ToJson(g.state),fields=",\"findLayout\":0,\"claimedFinds\":0";StringAssert.Contains(fields,json);
            File.WriteAllText(path,json.Replace(fields,""));var loaded=SaveStore.Read(path);Assert.IsNotNull(loaded);
            SaveStore.Write(path,loaded);var again=SaveStore.Read(path);File.Delete(path);Assert.IsNotNull(again);return again;
        }
        [Test]public void NewGameStartsWithNothingFoundOrDue()
        {
            var g=new Expedition();var w=g.AddPlayer(0);for(int i=0;i<5;i++)g.Tick(.1f);
            Assert.AreEqual(0,w.cargo);Assert.AreEqual(0,w.discoveries);Assert.AreEqual(0,w.ReportValue);
        }
        [Test]public void EveryFindStartsCoveredByIce()
        {
            var g=new Expedition();int finds=0;
            foreach(var c in g.state.ice)if(c.loot>0){finds++;Assert.Greater(g.state.volume.initialByCell[c.id],4,"cell "+c.id);Assert.Greater(g.state.volume.SurfaceHeight(c.position.x,c.position.z),.8f,"cell "+c.id);}
            Assert.AreEqual(8,finds);
        }
        [Test]public void MovedFindsArePaidOnceWhenTheirIceMelts()
        {
            var g=new Expedition();var w=g.AddPlayer(0);g.Tick(.1f);int due=0;
            for(int k=0;k<3;k++){MeltCell(g,New[k]);due+=35*(1+Old[k]%6);Assert.AreEqual(due,w.cargo,"cell "+New[k]);}
            Assert.AreEqual(14,w.discoveries);w.position=CentralLayout.Position(CentralStation.Reports);
            Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(210,w.money);
            g.RefreshVolumeProgress();Assert.AreEqual(0,w.cargo);Assert.IsFalse(g.Apply(0,new Command{kind="report"}));
        }
        [Test]public void OldSaveKeepsWhatWasPaidAndNeverPaysItAgain()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.money=321;w.cargo=70;w.discoveries=14;
            var loaded=LoadAsOldSave(g,true);var p=loaded.players[0];Assert.AreEqual(321,p.money);Assert.AreEqual(70,p.cargo);Assert.AreEqual(14,p.discoveries);
            g.state=loaded;g.Tick(.1f);foreach(int cell in New)MeltCell(g,cell);Assert.AreEqual(70,p.cargo);
            MeltCell(g,794);Assert.AreEqual(175,p.cargo);
        }
        [Test]public void OldSaveNotYetPaidGetsTheMovedFinds()
        {
            var g=new Expedition();g.AddPlayer(0);var loaded=LoadAsOldSave(g,false);g.state=loaded;var p=loaded.players[0];
            g.Tick(.1f);Assert.AreEqual(0,p.cargo);MeltCell(g,1204);Assert.AreEqual(105,p.cargo);
        }
        [Test]public void VersionFourSaveWithOldFindsStillConverts()
        {
            var s=Expedition.Create(4);for(int k=0;k<3;k++){s.ice[New[k]].loot=0;s.ice[Old[k]].loot=1+Old[k]%6;}
            s.ice[397].remaining=0;s.findLayout=0;s.players=new[]{new Worker{id=0,money=654,discoveries=4}};
            var current=SaveStore.Migrate(s);SaveStore.Validate(current);Assert.AreEqual(654,current.players[0].money);Assert.AreEqual(4,current.players[0].discoveries);
            Assert.AreEqual(0,current.ice[784].loot);Assert.AreEqual(1,current.ice[973].loot);Assert.AreEqual(3,current.ice[1204].loot);
        }
        [Test]public void TamperedFindPositionsAreRejected()
        {
            var s=new Expedition().state;s.ice[5].loot=6;Assert.Throws<InvalidDataException>(()=>SaveStore.Validate(s));
        }
    }
}
