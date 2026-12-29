using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class ExpeditionSystemsTests
    {
        [UnityTest] public IEnumerator DemoBreakersExtractIceWithoutRetiredSnowMachines(){var game=new GameObject("Demo playtest regression").AddComponent<BetaGame>();yield return game.PlaytestDemoScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator DemoSnowLabCollapsesWhenUndercut(){var game=new GameObject("Snow lab regression").AddComponent<BetaGame>();yield return game.SnowLabScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator SnowOnAnUndercutMountainFaceComesDown(){var game=new GameObject("Snow slope regression").AddComponent<BetaGame>();yield return game.SnowSlopeScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordSnowSlope(){var game=new GameObject("Snow slope recording").AddComponent<BetaGame>();yield return game.SnowSlopeRecording();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator MeltingCarvesSmoothCavitiesOnFlatGroundAndMountains(){var game=new GameObject("Melt cavity regression").AddComponent<BetaGame>();yield return game.MeltCavityScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator FlameThrowerMeltsOnlyWhereItReachesWithoutDelay(){var game=new GameObject("Flame melt regression").AddComponent<BetaGame>();yield return game.FlameMeltScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator TwoHeatedPalmsKeepNeighbouringChunksInStep(){var game=new GameObject("Palm melt regression").AddComponent<BetaGame>();yield return game.FlameMeltScenario(false,true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordPalmMelt(){var game=new GameObject("Palm melt recording").AddComponent<BetaGame>();yield return game.FlameMeltScenario(true,true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator CutFreeMountainTopFallsAndLands(){var game=new GameObject("Cap fall regression").AddComponent<BetaGame>();yield return game.MountainCapFallScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordCapFall(){var game=new GameObject("Cap fall recording").AddComponent<BetaGame>();yield return game.MountainCapFallScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator VehicleSteersClimbsAndAimsThroughThirdPersonCamera(){var game=new GameObject("Vehicle drive regression").AddComponent<BetaGame>();yield return game.VehicleDriveScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordVehicleDrive(){var game=new GameObject("Vehicle drive recording").AddComponent<BetaGame>();yield return game.VehicleDriveScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordFlameMelt(){var game=new GameObject("Flame melt recording").AddComponent<BetaGame>();yield return game.FlameMeltScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordSaucerMeltCost(){var game=new GameObject("Saucer cost").AddComponent<BetaGame>();yield return game.BigBeamScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordCarMeltCost(){var game=new GameObject("Car cost").AddComponent<BetaGame>();yield return game.BigBeamScenario(false);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordDryerYard(){var game=new GameObject("Dryer yard recording").AddComponent<BetaGame>();yield return game.DryerYardScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest,Explicit] public IEnumerator RecordMeltCavity(){var game=new GameObject("Melt cavity recording").AddComponent<BetaGame>();yield return game.MeltCavityScenario(true);Object.Destroy(game.gameObject);yield return null;}
        [UnityTest] public IEnumerator LabIceBridgeBreaksFallsAndCanBeCleaned(){var game=new GameObject("Ice bridge regression").AddComponent<BetaGame>();yield return game.IceBridgeScenario();Object.Destroy(game.gameObject);yield return null;}
        [UnityTearDown] public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);yield return null;}
    }
}
