using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class LongSessionPerfProbe
    {
        // Takes about ten minutes: run on demand to compare how frame stages evolve over play time.
        [UnityTest,Explicit,Category("Performance"),Timeout(3600000)] public IEnumerator DemoCostStaysFlatOverSixMinutes(){
            var game=new GameObject("Long session probe").AddComponent<BetaGame>();yield return game.LongSessionProbe();Object.Destroy(game.gameObject);yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>())Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>())Object.Destroy(world.gameObject);yield return null;}
    }
}
