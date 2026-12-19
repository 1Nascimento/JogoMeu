using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class ExpeditionSystemsTests
    {
        [UnityTest] public IEnumerator DemoVacuumsWorkWithoutUnsupportedSidewaysPoses(){var game=new GameObject("Demo playtest regression").AddComponent<BetaGame>();yield return game.PlaytestDemoScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator VacuumClimbsIceCollectsOnlySnowReturnsAndResumes(){var game=new GameObject("Mountain expedition integration").AddComponent<BetaGame>();yield return game.ExpeditionSystemsScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator TwoVacuumsShareANaturalMountainAndFollowEditedAreas(){var game=new GameObject("Shared snow mountain integration").AddComponent<BetaGame>();yield return game.ExpeditionSystemsScenario(true,true,true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTearDown] public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);yield return null;}
    }
}
