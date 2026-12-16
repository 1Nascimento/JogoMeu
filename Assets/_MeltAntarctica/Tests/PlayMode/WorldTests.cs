using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class WorldTests
    {
        [UnityTest] public IEnumerator MeltingShrinksVisualAndColliderThenRevealsLoot()
        {
            var g=new Expedition();var world=new GameObject("World test").AddComponent<BetaWorld>();world.Generate(g.state);world.Sync(g.state,0);yield return null;
            var chunk=g.state.ice[0];float before=world.ice[0].localScale.y;chunk.remaining=.125f;world.Sync(g.state,0);
            Assert.AreEqual(before*.5f,world.ice[0].localScale.y,.001f);Assert.IsTrue(world.loot[0].activeSelf);
            Assert.IsNotNull(world.ice[0].GetComponent<Collider>());chunk.remaining=0;world.Sync(g.state,0);Assert.IsFalse(world.ice[0].gameObject.activeSelf);
            Object.Destroy(world.gameObject);yield return null;
        }
        [UnityTest] public IEnumerator SoloEntryCreatesControllablePlayerAndWorld()
        {
            var game=new GameObject("Game integration test").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            Assert.IsNotNull(game.world);Assert.IsTrue(game.session.IsHost);Assert.AreEqual(1,game.session.snapshot.players.Length);
            Assert.IsNotNull(game.world.GetComponentInChildren<CharacterController>());Assert.AreEqual(84,game.world.ice.Length);
            Object.Destroy(game.world.gameObject);Object.Destroy(game.gameObject);yield return null;
        }
    }
}
