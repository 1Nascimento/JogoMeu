using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class ModelGalleryTests
    {
        [UnityTest] public IEnumerator EveryMachineAndToolBuildsAVisibleModel(){var game=new GameObject("Model gallery").AddComponent<BetaGame>();yield return game.ModelGalleryScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordModelGalleryBefore(){var game=new GameObject("Model gallery before").AddComponent<BetaGame>();yield return game.ModelGalleryScenario("GalleryBefore",true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordModelGalleryAfter(){var game=new GameObject("Model gallery after").AddComponent<BetaGame>();yield return game.ModelGalleryScenario("GalleryAfter",true);Object.Destroy(game.gameObject);yield return null;}
    }
}
