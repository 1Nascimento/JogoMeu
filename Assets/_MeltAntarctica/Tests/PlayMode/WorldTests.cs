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
            Assert.IsNotNull(world.landscape.GetComponentInChildren<MeshCollider>().sharedMesh);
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
            Assert.IsNotNull(game.world.landscape);Assert.Greater(game.world.landscape.SurfaceMesh.vertexCount,1000);
            Object.Destroy(game.world.gameObject);Object.Destroy(game.gameObject);yield return null;
        }
        [UnityTest] public IEnumerator MeltAnimationInterpolatesThenLeavesEmptyGround()
        {
            var g=new Expedition();var world=new GameObject("Animation test").AddComponent<BetaWorld>();world.Generate(g.state);
            int id=1004;g.state.ice[id].remaining=0;yield return null;world.landscape.Sync(g.state);
            Assert.Greater(world.landscape.DisplayedFraction(id),0);Assert.Less(world.landscape.DisplayedFraction(id),1);
            float deadline=Time.realtimeSinceStartup+3;
            while(world.landscape.DisplayedFraction(id)>0&&Time.realtimeSinceStartup<deadline){yield return null;world.landscape.Sync(g.state);}
            Assert.AreEqual(0,world.landscape.DisplayedFraction(id));
            Assert.IsFalse(IceLandscape.MeltableAt(g.state,g.state.ice[id].position.x,g.state.ice[id].position.z));
            var p=g.state.ice[id].position;yield return new WaitForSecondsRealtime(.12f);world.landscape.Sync(g.state);Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(p+Vector3.up*30,Vector3.down,out var ground,40));Assert.AreEqual(IceLandscape.Bedrock(p.x,p.z),ground.point.y,.05f);
            Assert.IsTrue(Physics.Raycast(new Vector3(108,100,25),Vector3.down,out var hit,150));Assert.Greater(hit.point.y,35);
            Assert.IsTrue(Physics.Raycast(new Vector3(0,100,-36),Vector3.down,out var frontWall,150));Assert.Greater(frontWall.point.y,25);
            Object.Destroy(world.gameObject);yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);
            foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);
            yield return null;
        }
    }
}
