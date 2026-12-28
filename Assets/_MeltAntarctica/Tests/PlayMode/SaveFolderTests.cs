using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    // Runs before every play mode test of this assembly, with or without -batchmode.
    [SetUpFixture]public class SaveFolderGuard
    {
        public static string Folder;
        [OneTimeSetUp]public void UseATemporaryFolder(){Folder=Path.Combine(Path.GetTempPath(),"MeltPlayModeSaves",Guid.NewGuid().ToString());Directory.CreateDirectory(Folder);BetaGame.SaveFolderOverride=Folder;}
        [OneTimeTearDown]public void Leave(){BetaGame.SaveFolderOverride=null;if(Directory.Exists(Folder))Directory.Delete(Folder,true);}
    }
    public class SaveFolderTests
    {
        static readonly string Real=Path.GetFullPath(Application.persistentDataPath);
        static string Field(BetaGame g,string name)=>Path.GetFullPath((string)typeof(BetaGame).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(g));
        static DateTime Written(string file)=>File.GetLastWriteTimeUtc(Path.Combine(Real,file));
        [UnityTest]public IEnumerator TestsNeverWriteTheRealSave()
        {
            Assert.AreEqual(SaveFolderGuard.Folder,BetaGame.SaveFolderOverride,"Every play mode test must start with the temporary folder");DateTime save=Written("expedition-v1.json"),settings=Written("settings-v1.json");
            var g=new GameObject("Save folder fixture").AddComponent<BetaGame>();yield return null;
            StringAssert.StartsWith(Path.GetFullPath(SaveFolderGuard.Folder),Field(g,"savePath"));StringAssert.StartsWith(Path.GetFullPath(SaveFolderGuard.Folder),Field(g,"settingsPath"));
            // A whole game, stopped the way the menu does it, which writes the save.
            g.StartGame(false,false);yield return null;string mine=Field(g,"savePath");if(File.Exists(mine))File.Delete(mine);
            typeof(BetaGame).GetMethod("StopGame",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(g,null);Assert.IsTrue(File.Exists(mine));
            Assert.AreEqual(save,Written("expedition-v1.json"));Assert.AreEqual(settings,Written("settings-v1.json"));UnityEngine.Object.Destroy(g.gameObject);yield return null;
        }
        [Test]public void BatchModeAloneIsEnoughToLeaveTheRealSave()
        {
            if(!Application.isBatchMode)Assert.Ignore("Only means something in an automated run");
            string before=BetaGame.SaveFolderOverride;BetaGame.SaveFolderOverride=null;
            try{var g=new GameObject("Batch save folder fixture").AddComponent<BetaGame>();StringAssert.DoesNotStartWith(Real,Field(g,"savePath"));StringAssert.DoesNotStartWith(Real,Field(g,"settingsPath"));UnityEngine.Object.Destroy(g.gameObject);}
            finally{BetaGame.SaveFolderOverride=before;}
        }
    }
}
