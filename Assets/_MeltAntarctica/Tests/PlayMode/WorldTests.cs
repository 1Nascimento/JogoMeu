using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class WorldTests
    {
        [UnityTest] public IEnumerator MeltingLowersContinuousSurfaceAndRefreshesCollision()
        {
            var g=new Expedition();var world=new GameObject("World test").AddComponent<BetaWorld>();world.Generate(g.state);world.Sync(g.state,0);yield return null;
            var chunk=g.state.ice[150];float before=IceLandscape.Height(g.state,chunk.position.x,chunk.position.z);
            chunk.remaining=.125f;world.landscape.Sync(g.state,true);
            Assert.Less(IceLandscape.Height(g.state,chunk.position.x,chunk.position.z),before);
            Assert.AreEqual(world.landscape.MeshRevision,world.landscape.CollisionRevision);
            Assert.IsNotNull(world.landscape.GetComponent<MeshCollider>().sharedMesh);
            Assert.AreEqual(1,world.GetComponentsInChildren<FrozenLandscape>().Length);
            foreach(var ice in g.state.ice)ice.remaining=0;world.landscape.Sync(g.state,true);
            Assert.AreEqual(IceLandscape.Bedrock(chunk.position.x,chunk.position.z),IceLandscape.Height(g.state,chunk.position.x,chunk.position.z),.001f);
            Assert.IsTrue(world.landscape.gameObject.activeSelf);
            Object.Destroy(world.gameObject);yield return null;
        }
        [UnityTest] public IEnumerator SoloEntryCreatesControllablePlayerAndWorld()
        {
            var game=new GameObject("Game integration test").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            Assert.IsNotNull(game.world);Assert.IsTrue(game.session.IsHost);Assert.AreEqual(1,game.session.snapshot.players.Length);
            Assert.IsNotNull(game.world.GetComponentInChildren<CharacterController>());Assert.AreEqual(IceLandscape.Count,game.session.snapshot.ice.Length);
            Assert.IsNotNull(game.world.landscape);Assert.Greater(game.world.landscape.SurfaceMesh.vertexCount,5000);
            Object.Destroy(game.world.gameObject);Object.Destroy(game.gameObject);yield return null;
        }
    }
}
