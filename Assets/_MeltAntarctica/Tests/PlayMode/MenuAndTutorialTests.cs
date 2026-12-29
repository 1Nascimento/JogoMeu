using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class MenuAndTutorialTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;string folder,save;
        static T Get<T>(BetaGame g,string name)=>(T)typeof(BetaGame).GetField(name,Private).GetValue(g);
        static object Call(BetaGame g,string name,params object[] args)=>typeof(BetaGame).GetMethod(name,Private).Invoke(g,args);
        static int TutorialState(BetaGame g)=>Get<PersonalSettings>(g,"settings").tutorial;
        static BetaGame Open()=>new GameObject("Menu fixture").AddComponent<BetaGame>();
        void WriteSave(int money){var e=new Expedition();var w=e.AddPlayer(0);w.money=money;w.owned=3;SaveStore.Write(save,e.state);}
        [SetUp]public void Prepare(){folder=Path.Combine(Path.GetTempPath(),"MeltMenuTests",Guid.NewGuid().ToString());Directory.CreateDirectory(folder);save=Path.Combine(folder,"expedition-v1.json");BetaGame.SaveFolderOverride=folder;}
        [UnityTearDown]public IEnumerator Clean()
        {
            foreach(var w in UnityEngine.Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))UnityEngine.Object.Destroy(w.gameObject);
            foreach(var g in UnityEngine.Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))UnityEngine.Object.Destroy(g.gameObject);
            yield return null;BetaGame.SaveFolderOverride=SaveFolderGuard.Folder;Directory.Delete(folder,true);
        }
        [UnityTest]public IEnumerator NewExpeditionAsksFirstAndKeepsTheOldOne()
        {
            WriteSave(4321);string before=File.ReadAllText(save);var g=Open();yield return null;
            Call(g,"NewGame",false);Assert.IsNull(g.session,"Nothing starts before the answer");Assert.AreEqual("newgame",Get<string>(g,"panel"));Assert.AreEqual(before,File.ReadAllText(save));Assert.IsEmpty(SaveArchive.List(save));
            Call(g,"ConfirmNewGame");yield return null;Assert.IsNotNull(g.session);Assert.AreEqual(1,g.session.snapshot.players[0].owned);
            Call(g,"StopGame");Assert.AreEqual(1,SaveArchive.Peek(save)==null?0:SaveStore.Read(save).players[0].owned,"The new expedition is the saved one now");
            var kept=SaveArchive.List(save);Assert.AreEqual(1,kept.Count);Assert.AreEqual(before,File.ReadAllText(kept[0].path));
            Call(g,"RestoreGame",kept[0]);Assert.AreEqual(before,File.ReadAllText(save));Assert.AreEqual("main",Get<string>(g,"panel"));
            g.StartGame(false,true);yield return null;Assert.AreEqual(4321,g.session.snapshot.players[0].money);
        }
        [UnityTest]public IEnumerator WithoutASaveTheGameStartsAtOnce()
        {
            var g=Open();yield return null;Call(g,"NewGame",false);Assert.IsNotNull(g.session);Assert.AreEqual("",Get<string>(g,"panel"));
        }
        [UnityTest]public IEnumerator UnreadableSaveIsNotReplacedByContinue()
        {
            File.WriteAllText(save,"{broken");var g=Open();yield return null;g.StartGame(false,true);yield return null;
            Assert.IsNull(g.session);Assert.AreEqual("main",Get<string>(g,"panel"));Assert.AreEqual("{broken",File.ReadAllText(save));
        }
        [UnityTest]public IEnumerator RoomThatCannotOpenDoesNotTouchTheSave()
        {
            WriteSave(4321);string before=File.ReadAllText(save);TcpListener busy=null;
            // Another copy of the game may already hold the port, which is just as good here.
            try{busy=new TcpListener(IPAddress.Any,28787){ExclusiveAddressUse=true};busy.Start();}catch(SocketException){busy=null;}
            try{var g=Open();yield return null;g.StartGame(true,false);Assert.IsNull(g.session,"The room must not open for this test to mean anything");Assert.AreEqual(before,File.ReadAllText(save));}finally{busy?.Stop();}
        }
        [UnityTest]public IEnumerator TutorialGoesAwayForGoodAfterTheFirstPurchase()
        {
            var g=Open();g.dinheiroInfinito=false;yield return null;g.StartGame(false,false);yield return null;var game=g.session.authority;var w=game.Player(0);
            Assert.IsTrue(Get<bool>(g,"tutorialShown"));Assert.AreEqual(TutorialStep.Melt,Get<TutorialStep>(g,"tutorialStep"));
            Assert.IsTrue(Get<bool>(g,"tutorialIceFound"));var ice=Get<Vector3>(g,"tutorialIce");Assert.Less(Vector3.Distance(ice,new Vector3(0,0,-9)),14,"The first ice is right outside the door");Assert.IsFalse(CentralLayout.Contains(ice));
            w.meltedVolume=(Tutorial.Goal(w)+.5)/CentralLayout.PayPerCubicMeter;yield return null;yield return null;Assert.AreEqual(TutorialStep.Report,Get<TutorialStep>(g,"tutorialStep"));
            foreach(var station in CentralLayout.Stations)Assert.Less(Vector3.Distance((Vector3)Call(g,"TutorialComputer",station),CentralLayout.Position(station)),3.2f,"The light sits on the computer, wherever it is");
            w.money=Tutorial.Goal(w);w.reportedVolume=w.meltedVolume;yield return null;yield return null;Assert.AreEqual(TutorialStep.Buy,Get<TutorialStep>(g,"tutorialStep"));
            w.upgrades[0]=1;yield return null;yield return null;Assert.AreEqual(Tutorial.Finished,TutorialState(g));Assert.IsFalse(Get<bool>(g,"tutorialShown"));
            Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();yield return null;again.StartGame(false,false);yield return null;Assert.AreEqual(Tutorial.Finished,TutorialState(again));Assert.IsFalse(Get<bool>(again,"tutorialShown"));
        }
        // What happened to the first player: an empty expedition on disk and settings from before the tutorial.
        [UnityTest]public IEnumerator EmptySaveStillGetsTheTutorial([Values]bool resume,[Values(0,1)]int version)
        {
            var e=new Expedition();e.AddPlayer(0);SaveStore.Write(save,e.state);
            File.WriteAllText(Path.Combine(folder,"settings-v1.json"),version==0?"{\"english\":false}":"{\"english\":false,\"tutorial\":2,\"tutorialVersion\":1}");
            var g=Open();yield return null;g.dinheiroInfinito=false;
            if(resume)g.StartGame(false,true);else{Call(g,"NewGame",false);Call(g,"ConfirmNewGame");}
            yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"));Assert.AreEqual(TutorialStep.Melt,Get<TutorialStep>(g,"tutorialStep"));
        }
        [UnityTest]public IEnumerator AdvancedExpeditionShowsNoTipsAndOffStaysOff()
        {
            WriteSave(10);var g=Open();yield return null;g.StartGame(false,true);yield return null;yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));Assert.AreEqual(Tutorial.On,TutorialState(g));
            g.StartGame(false,false);yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"));
            Call(g,"SetTutorial",Tutorial.Finished);yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));
            Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();yield return null;again.StartGame(false,false);yield return null;yield return null;Assert.IsFalse(Get<bool>(again,"tutorialShown"));
        }
        [UnityTest]public IEnumerator UnfinishedTutorialGoesOnAfterContinue()
        {
            var g=Open();g.dinheiroInfinito=false;yield return null;g.StartGame(false,false);yield return null;Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();again.dinheiroInfinito=false;yield return null;again.StartGame(false,true);yield return null;Assert.IsTrue(Get<bool>(again,"tutorialShown"));
        }
    }
}
