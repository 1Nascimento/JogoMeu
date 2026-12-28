using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // Automated runs (-batchmode) never touch the files of the person who plays on this computer. Tests started
        // from the editor window set the override (see SaveFolderGuard), so they do not either.
        public static string SaveFolderOverride;
        static string SaveFolder()=>SaveFolderOverride??(Application.isBatchMode?Path.Combine(Application.temporaryCachePath,"batch-saves"):Application.persistentDataPath);
    }
}
