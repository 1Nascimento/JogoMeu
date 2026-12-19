using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class FrameProfileTests
    {
        // Runs the demo base uncapped and writes a ranked frame-cost report to TestResults/FrameProfile.
        [UnityTest,Explicit,Category("Performance")] public IEnumerator ProfileDemoFrame(){var game=new GameObject("Frame profile").AddComponent<BetaGame>();yield return game.FrameProfileScenario(12,System.Environment.GetEnvironmentVariable("MELT_PROFILE_LABEL")??"profile");Object.Destroy(game.gameObject);yield return null;}
    }
}
