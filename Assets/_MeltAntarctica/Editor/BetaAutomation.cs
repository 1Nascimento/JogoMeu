using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace MeltAntarctica.Editor
{
    // The open editor owns the project lock. A request file also allows safe automation
    // without forcibly closing the user's editor or deleting its lock file.
    [InitializeOnLoad]
    public static class BetaAutomation
    {
        static bool busy,refreshed;
        static double readyAt;
        static BetaAutomation() {readyAt=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/melt-build.request";
            if(busy||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(path))return;
            if(EditorApplication.timeSinceStartup<readyAt||(DateTime.UtcNow-File.GetLastWriteTimeUtc(path)).TotalSeconds<3)return;
            if(!refreshed) {refreshed=true;AssetDatabase.Refresh();readyAt=EditorApplication.timeSinceStartup+3;return;}
            File.Delete(path);busy=true;
            try {BetaBuilder.Build();File.WriteAllText("Logs/melt-automation-result.txt","SUCCESS");}
            catch(Exception e) {File.WriteAllText("Logs/melt-automation-result.txt",e.ToString());Debug.LogException(e);}
            finally {busy=false;refreshed=false;}
        }
    }
}
