using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class SaveArchiveTests
    {
        string folder,save;
        [SetUp]public void Prepare(){folder=Path.Combine(Path.GetTempPath(),"MeltArchiveTests",Guid.NewGuid().ToString());save=Path.Combine(folder,"expedition-v1.json");Directory.CreateDirectory(folder);}
        [TearDown]public void Clean(){Directory.Delete(folder,true);}
        void Write(int money,int cells=0)
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.money=money;var v=g.state.volume;
            for(int id=0,n=0;n<cells&&id<VolumeWorld.Count;id++)if(v.Get(id).Total>0){v.MeltCell(id,float.MaxValue);n++;}
            g.RefreshVolumeProgress();SaveStore.Write(save,g.state);expected=(v.Progress(0)+v.Progress(1))/2;
        }
        float expected;
        [Test]public void MenuShowsMoneyAndMeltedShare()
        {
            Assert.IsFalse(SaveArchive.Exists(save));Assert.IsNull(SaveArchive.Peek(save));
            Write(12345,20000);var info=SaveArchive.Peek(save);Assert.AreEqual(12345,info.money);Assert.Greater(expected,.005f);Assert.AreEqual(expected,info.progress,.00001f);
        }
        [Test]public void SavesFromBeforeTheMenuStillShowTheirShare()
        {
            Write(77,20000);string json=File.ReadAllText(save);int at=json.IndexOf("\"savedProgress\":",StringComparison.Ordinal);Assert.Greater(at,0);
            File.WriteAllText(save,json.Remove(at,json.IndexOf(',',at)+1-at));Assert.IsFalse(File.ReadAllText(save).Contains("savedProgress"));
            var info=SaveArchive.Peek(save);Assert.AreEqual(77,info.money);Assert.AreEqual(expected,info.progress,.01f);Assert.IsNotNull(SaveStore.Read(save));
        }
        [Test]public void ArchivedExpeditionComesBackAndTheCurrentOneTakesItsPlace()
        {
            Write(500,300);string before=File.ReadAllText(save),kept=SaveArchive.Store(save);Assert.AreEqual(before,File.ReadAllText(kept));Assert.IsTrue(File.Exists(save),"Keeping a copy does not move the save");
            Write(9);Assert.AreEqual(1,SaveArchive.List(save).Count);SaveArchive.Restore(save,SaveArchive.List(save)[0].path);
            Assert.AreEqual(before,File.ReadAllText(save));Assert.AreEqual(500,SaveStore.Read(save).players[0].money);
            var left=SaveArchive.List(save);Assert.AreEqual(1,left.Count);Assert.AreEqual(9,left[0].money);
        }
        [Test]public void DeleteRefusesFilesOutsideTheArchive()
        {
            Write(1);string other=Path.Combine(folder,"settings-v1.json");File.WriteAllText(other,"{}");Assert.Throws<InvalidOperationException>(()=>SaveArchive.Delete(save,other));Assert.IsTrue(File.Exists(other));Assert.IsTrue(File.Exists(save));
        }
        [Test]public void CopiesInTheSameSecondDoNotReplaceEachOther()
        {
            Write(1);for(int i=0;i<3;i++)SaveArchive.Store(save);Assert.AreEqual(3,SaveArchive.List(save).Count);
        }
        [Test]public void BrokenSaveUsesItsBackupAndBrokenArchiveNeverReplacesTheSave()
        {
            Write(10);Write(20);File.WriteAllText(save,"{broken");Assert.AreEqual(10,SaveArchive.Peek(save).money);StringAssert.Contains("\"money\":10",File.ReadAllText(SaveArchive.Store(save)));
            Write(30);string bad=Path.Combine(folder,SaveArchive.Folder,"bad.json");File.WriteAllText(bad,"{broken");string before=File.ReadAllText(save);
            Assert.Throws<InvalidDataException>(()=>SaveArchive.Restore(save,bad));Assert.AreEqual(before,File.ReadAllText(save));Assert.AreEqual(1,SaveArchive.List(save).Count);
        }
    }
    public class TutorialTests
    {
        [Test]public void EachStepFollowsWhatThePlayerDid()
        {
            var g=new Expedition();var w=g.AddPlayer(0);TutorialStep Step()=>Tutorial.Step(g.state,w,Tutorial.Basics);int goal=Tutorial.Goal(w);
            Assert.AreEqual(TutorialStep.Earn,Step());w.meltedVolume=(goal-1)/CentralLayout.PayPerCubicMeter;Assert.AreEqual(TutorialStep.Earn,Step());
            w.meltedVolume=(goal+.5)/CentralLayout.PayPerCubicMeter;Assert.AreEqual(TutorialStep.Report,Step());
            w.position=CentralLayout.Position(CentralStation.Reports);Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(TutorialStep.Buy,Step());
            w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="upgrade",value=0}));Assert.AreEqual(TutorialStep.Done,Step());
        }
        [Test]public void BasicsComeFirstAndSkippingEndsEverything()
        {
            var g=new Expedition();var w=g.AddPlayer(0);for(int i=0;i<Tutorial.Basics;i++)Assert.AreEqual((TutorialStep)i,Tutorial.Step(g.state,w,i));
            Assert.AreEqual(TutorialStep.Done,Tutorial.Step(g.state,w,Tutorial.Skipped));w.upgrades[2]=1;Assert.AreEqual(TutorialStep.Done,Tutorial.Step(g.state,w,0));
        }
        [Test]public void OlderExpeditionsAlreadyKnowTheBasicsOnceTheyMelted()
        {
            var w=new Worker();Assert.AreEqual(0,Tutorial.Resume(w));w.meltedVolume=2;Assert.AreEqual(Tutorial.Basics,Tutorial.Resume(w));w.tutorial=2;Assert.AreEqual(2,Tutorial.Resume(w));w.tutorial=Tutorial.Skipped;Assert.AreEqual(Tutorial.Skipped,Tutorial.Resume(w));
        }
        [Test]public void AnEarlyReportKeepsAskingOnlyForWhatIsMissing()
        {
            var g=new Expedition();var w=g.AddPlayer(0);int goal=Tutorial.Goal(w);w.money=goal/2;w.reportsSent=1;Assert.AreEqual(TutorialStep.Earn,Tutorial.Step(g.state,w,Tutorial.Basics));
            w.meltedVolume=(goal-w.money+.5)/CentralLayout.PayPerCubicMeter;Assert.AreEqual(TutorialStep.Report,Tutorial.Step(g.state,w,Tutorial.Basics));
        }
        [Test]public void FreeMoneyStillWalksThroughTheSteps()
        {
            var g=new Expedition();var w=g.AddPlayer(0);g.InfiniteMoney=true;w.money=1000000;Assert.AreEqual(TutorialStep.Earn,Tutorial.Step(g.state,w,Tutorial.Basics));
            w.meltedVolume=(Tutorial.Goal(w)+.5)/CentralLayout.PayPerCubicMeter;Assert.AreEqual(TutorialStep.Report,Tutorial.Step(g.state,w,Tutorial.Basics));w.reportsSent=1;Assert.AreEqual(TutorialStep.Buy,Tutorial.Step(g.state,w,Tutorial.Basics));
        }
        [Test]public void AnyFirstPurchaseEndsIt()
        {
            foreach(var buy in new Action<Worker>[]{w=>w.owned|=2,w=>w.exosuits=1,w=>w.upgrades[4]=1}){var g=new Expedition();var w=g.AddPlayer(0);buy(w);Assert.AreEqual(TutorialStep.Done,Tutorial.Step(g.state,w,Tutorial.Basics));}
        }
    }
}
