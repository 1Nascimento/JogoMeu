using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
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
        static TutorialStep Step(BetaGame g)=>Get<TutorialStep>(g,"tutorialStep");
        static IEnumerator Until(Func<bool> done,float seconds,string what){float end=Time.realtimeSinceStartup+seconds;while(!done()&&Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(done(),what);}
        Keyboard keys;Mouse mouse;InputSettings.EditorInputBehaviorInPlayMode focus;InputSettings.BackgroundBehavior background;
        void Hands(){focus=InputSystem.settings.editorInputBehaviorInPlayMode;background=InputSystem.settings.backgroundBehavior;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();InputSystem.EnableDevice(keys);InputSystem.EnableDevice(mouse);keys.MakeCurrent();mouse.MakeCurrent();}
        void Press(params Key[] pressed){keys.MakeCurrent();InputSystem.QueueStateEvent(keys,new KeyboardState(pressed));}
        [TearDown]public void HandsOff(){if(keys==null)return;InputSystem.RemoveDevice(keys);InputSystem.RemoveDevice(mouse);keys=null;InputSystem.settings.editorInputBehaviorInPlayMode=focus;InputSystem.settings.backgroundBehavior=background;}
        // The whole tutorial with a real keyboard and mouse, from the first step to the goodbye.
        [UnityTest]public IEnumerator TutorialWalksThroughEveryStepAndEndsAtTheFirstPurchase()
        {
            Hands();var g=Open();yield return null;g.StartGame(false,false);yield return null;yield return null;var game=g.session.authority;var w=game.Player(0);
            Assert.AreEqual(TutorialStep.Move,Step(g));float end=Time.realtimeSinceStartup+10;
            while(Step(g)==TutorialStep.Move&&Time.realtimeSinceStartup<end){Press(Key.W);InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(30,0)});yield return null;}
            Press();Assert.AreEqual(TutorialStep.Melt,Step(g),"Walking and looking with W and the mouse");
            yield return Until(()=>Get<bool>(g,"tutorialIceFound"),3,"A marked spot");var ice=Get<Vector3>(g,"tutorialIce");Assert.IsFalse(CentralLayout.Contains(ice));Assert.Less(Vector3.Distance(ice,new Vector3(0,0,-9)),25,"The marked snow is close to the door");
            var body=Get<CharacterController>(g,"body");body.enabled=false;body.transform.position=ice+new Vector3(0,.8f,-2.6f);body.enabled=true;yield return null;yield return null;
            end=Time.realtimeSinceStartup+60;
            while(Step(g)==TutorialStep.Melt&&Time.realtimeSinceStartup<end){
                // Held on the marked circle, following it if it moves on.
                var way=Get<Vector3>(g,"tutorialIce")-Get<Camera>(g,"view").transform.position;typeof(BetaGame).GetField("yaw",Private).SetValue(g,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg);typeof(BetaGame).GetField("pitch",Private).SetValue(g,-Mathf.Atan2(way.y,new Vector2(way.x,way.z).magnitude)*Mathf.Rad2Deg);
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));yield return null;
            }
            InputSystem.QueueStateEvent(mouse,new MouseState());Assert.AreEqual(TutorialStep.Recharge,Step(g),"Melting the marked snow with the left button, melted "+w.meltedVolume+" energy "+w.energy);Debug.Log("TUTORIAL_MELT energy="+w.energy+" seconds="+(60-end+Time.realtimeSinceStartup));w.energy=50;
            end=Time.realtimeSinceStartup+20;while(Step(g)==TutorialStep.Recharge&&Time.realtimeSinceStartup<end){Press(Key.R);yield return null;}
            Press();Assert.AreEqual(TutorialStep.Map,Step(g),"Recharged with R");Assert.AreEqual((int)TutorialStep.Map,w.tutorial,"Kept with the expedition");
            yield return Until(()=>Step(g)==TutorialStep.Earn,Tutorial.MapSeconds+6,"Read the map");
            w.meltedVolume=(Tutorial.Goal(w)+.5)/CentralLayout.PayPerCubicMeter;yield return null;yield return null;Assert.AreEqual(TutorialStep.Report,Step(g));
            foreach(var station in CentralLayout.Stations)Assert.Less(Vector3.Distance((Vector3)Call(g,"TutorialComputer",station),CentralLayout.Position(station)),3.2f,"The light sits on the computer, wherever it is");
            w.money=Tutorial.Goal(w);w.reportedVolume=w.meltedVolume;yield return null;yield return null;Assert.AreEqual(TutorialStep.Buy,Step(g));
            w.upgrades[0]=1;yield return null;yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));Assert.IsTrue(Get<bool>(g,"tutorialLast"));
            Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();yield return null;again.StartGame(false,true);yield return null;yield return null;Assert.IsFalse(Get<bool>(again,"tutorialShown"),"Never again in this expedition");
        }
        [UnityTest]public IEnumerator HoldingTSkipsThisExpeditionButNotTheNext()
        {
            Hands();var g=Open();yield return null;g.StartGame(false,false);yield return null;yield return null;Press(Key.T);yield return null;Press();yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"),"A tap is not enough");
            float end=Time.realtimeSinceStartup+5;while(Get<bool>(g,"tutorialShown")&&Time.realtimeSinceStartup<end){Press(Key.T);yield return null;}
            Press();Assert.IsFalse(Get<bool>(g,"tutorialShown"));Call(g,"StopGame");
            g.StartGame(false,true);yield return null;yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"),"Still skipped after Continue");
            g.StartGame(false,false);yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"));
        }
        // What happened to the first player: an empty expedition on disk and settings from before the tutorial.
        [UnityTest]public IEnumerator EmptySaveStillGetsTheTutorial([Values]bool resume,[Values(0,1)]int version)
        {
            var e=new Expedition();e.AddPlayer(0);SaveStore.Write(save,e.state);
            File.WriteAllText(Path.Combine(folder,"settings-v1.json"),version==0?"{\"english\":false}":"{\"english\":false,\"tutorial\":2,\"tutorialVersion\":1}");
            var g=Open();yield return null;
            if(resume)g.StartGame(false,true);else{Call(g,"NewGame",false);Call(g,"ConfirmNewGame");}
            yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"));Assert.AreEqual(TutorialStep.Move,Get<TutorialStep>(g,"tutorialStep"));
        }
        // As played from the editor: the Beta scene, and the tips already completed in an earlier expedition.
        [UnityTest]public IEnumerator PlayingTheSceneShowsTheTipsInEveryNewExpedition()
        {
            WriteSave(10);File.WriteAllText(Path.Combine(folder,"settings-v1.json"),"{\"english\":false,\"fps\":0,\"fpsVersion\":2,\"tutorial\":2,\"tutorialVersion\":2}");
            yield return SceneManager.LoadSceneAsync("Beta",LoadSceneMode.Additive);yield return null;
            var g=UnityEngine.Object.FindAnyObjectByType<BetaGame>();
            for(int round=0;round<2;round++){
                Call(g,"NewGame",false);Call(g,"ConfirmNewGame");yield return null;yield return null;
                Assert.IsTrue(Get<bool>(g,"tutorialShown"),"Expedition "+round);Assert.AreEqual(TutorialStep.Move,Get<TutorialStep>(g,"tutorialStep"));Assert.AreEqual("",Get<string>(g,"panel"));
                g.session.authority.Player(0).upgrades[0]=1;yield return null;yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));Call(g,"StopGame");
            }
            yield return SceneManager.UnloadSceneAsync("Beta");
        }
        [UnityTest]public IEnumerator AdvancedExpeditionShowsNoTipsAndOffStaysOff()
        {
            WriteSave(10);var g=Open();yield return null;g.StartGame(false,true);yield return null;yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));Assert.AreEqual(Tutorial.On,TutorialState(g));
            g.StartGame(false,false);yield return null;yield return null;Assert.IsTrue(Get<bool>(g,"tutorialShown"));
            Get<PersonalSettings>(g,"settings").tutorial=Tutorial.Off;Call(g,"WriteSettings");yield return null;Assert.IsFalse(Get<bool>(g,"tutorialShown"));
            Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();yield return null;again.StartGame(false,false);yield return null;yield return null;Assert.IsFalse(Get<bool>(again,"tutorialShown"));
        }
        [UnityTest]public IEnumerator DeletingAsksFirstAndRemovesOnlyTheChosenExpedition()
        {
            WriteSave(111);SaveArchive.Store(save);WriteSave(222);SaveArchive.Store(save);WriteSave(333);string current=File.ReadAllText(save);var g=Open();yield return null;
            var chosen=SaveArchive.List(save).Find(k=>k.money==111);Call(g,"AskDelete",chosen.path,"","oldgames");Assert.AreEqual("deletegame",Get<string>(g,"panel"));Assert.AreEqual(2,SaveArchive.List(save).Count,"Nothing goes before the answer");
            Call(g,"DeleteGame");var left=SaveArchive.List(save);Assert.AreEqual(1,left.Count);Assert.AreEqual(222,left[0].money);Assert.AreEqual(current,File.ReadAllText(save));Assert.AreEqual("oldgames",Get<string>(g,"panel"));
            Call(g,"AskDelete",save,"","main");Call(g,"DeleteGame");Assert.IsFalse(SaveArchive.Exists(save),"The backup goes too");Assert.AreEqual(1,SaveArchive.List(save).Count);Assert.IsFalse(Get<bool>(g,"menuHasSave"));Assert.AreEqual("main",Get<string>(g,"panel"));
            Call(g,"AskDelete",left[0].path,"","oldgames");Call(g,"DeleteGame");Assert.IsEmpty(SaveArchive.List(save));Assert.AreEqual("main",Get<string>(g,"panel"));
        }
        [UnityTest]public IEnumerator FreeMoneyOnlyInTheDemonstration()
        {
            WriteSave(4321);var g=Open();yield return null;g.StartGame(false,true);yield return null;yield return null;var w=g.session.authority.Player(0);
            Assert.IsFalse(g.session.authority.InfiniteMoney);Assert.AreEqual(4321,w.money);Assert.AreEqual(3,w.owned,"What was bought stays");
            w.tool=0;w.position=CentralLayout.Position(CentralStation.Shop);int price=Expedition.UpgradePrice(w,0);Assert.IsTrue(g.session.authority.Apply(0,new Command{kind="upgrade",value=0}));Assert.AreEqual(4321-price,w.money);
            g.StartGame(false,false);yield return null;yield return null;Assert.IsFalse(g.session.authority.InfiniteMoney);
            g.StartAutomationDemo();yield return null;yield return null;Assert.IsTrue(g.session.authority.InfiniteMoney);
            g.StartGame(false,true);yield return null;yield return null;Assert.IsFalse(g.session.authority.InfiniteMoney,"Leaving the demonstration turns it off");
        }
        [UnityTest]public IEnumerator UnfinishedTutorialGoesOnFromTheSameStep()
        {
            var g=Open();yield return null;g.StartGame(false,false);yield return null;Call(g,"SetTutorialBasics",3);yield return null;Call(g,"StopGame");UnityEngine.Object.Destroy(g.gameObject);yield return null;
            var again=Open();yield return null;again.StartGame(false,true);yield return null;yield return null;Assert.IsTrue(Get<bool>(again,"tutorialShown"));Assert.AreEqual(TutorialStep.Map,Step(again));
        }
    }
}
