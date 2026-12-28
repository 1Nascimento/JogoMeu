using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MeltAntarctica.Tests
{
    public class AutomationWorldTests
    {
        [UnityTest] public IEnumerator DemoHasPhysicalPipelinesGroundedRoversAndSurvivesReload()
        {
            var game=new GameObject("Grounded water automation integration").AddComponent<BetaGame>();yield return game.RefinementScenario(false);Assert.IsTrue(game.RefinementPassed);
            Assert.AreEqual(3,game.world.automation.PhysicalConnectionCount,"Demo pipes: water plant, purifier and terminal, plus the raw line");
            foreach(var actor in game.world.GetComponentsInChildren<AutomationActor>())foreach(var t in actor.GetComponentsInChildren<Transform>(true))Assert.AreNotEqual("Fan propulsion rotor",t.name);
            foreach(var link in game.world.automation.GetComponentsInChildren<AutomationConnectionActor>()){Assert.IsNotNull(link.GetComponentInChildren<MeshFilter>());Assert.IsNotNull(link.GetComponentInChildren<CapsuleCollider>());}
        }
        [UnityTest] public IEnumerator HydraulicRoutingRejectsAnActualWallAndUsesTheSameSocketPathAsRendering()
        {
            var root=new GameObject("Physical route test");var world=root.AddComponent<AutomationWorld>();var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Hydraulic test wall";wall.transform.position=new Vector3(2.75f,2,100);wall.transform.localScale=new Vector3(1,5,8);Physics.SyncTransforms();
            var a=new MachineState{id=1,kind=MachineKind.WaterMelter,packed=false,position=new Vector3(0,.16f,100)};var b=new MachineState{id=2,kind=MachineKind.Seller,packed=false,position=new Vector3(5.5f,.16f,100)};
            Assert.IsFalse(AutomationPlumbing.TryPath(a,b,0,world.ConnectionClear,out _,out _));wall.SetActive(false);Physics.SyncTransforms();Assert.IsTrue(AutomationPlumbing.TryPath(a,b,0,world.ConnectionClear,out var path,out _));var mesh=AutomationModels.Connection(root.transform,path,true);Assert.IsNotNull(mesh.GetComponentInChildren<MeshFilter>());Assert.AreEqual(AutomationPlumbing.Outlet(a),path[0]);Assert.AreEqual(AutomationPlumbing.Input(b,a),path[path.Length-1]);Object.Destroy(root);Object.Destroy(wall);yield return null;
        }
        [UnityTest] public IEnumerator WaterPipeConnectsWhateverWayTheMachinesFace()
        {
            var main=new GameObject("Pipe facing fixture").AddComponent<BetaGame>();main.StartGame(false,false);yield return null;var state=main.session.authority.Automation.State;var world=main.world.automation;
            foreach(var pair in new[]{(MachineKind.WaterMelter,MachineKind.Seller),(MachineKind.WaterMelter,MachineKind.Purifier),(MachineKind.Purifier,MachineKind.Seller)}){
                state.machines.Clear();var a=new MachineState{id=state.nextId++,kind=pair.Item1,packed=false,position=new Vector3(-6,.22f,-6)};var b=new MachineState{id=state.nextId++,kind=pair.Item2,packed=false,position=new Vector3(0,.22f,-6)};state.machines.Add(a);state.machines.Add(b);
                for(int i=0;i<16;i++){
                    a.yaw=i%4*90;b.yaw=i/4*90;for(int f=0;f<3;f++){world.Sync(main.session.authority.state);yield return null;}
                    foreach(var actor in main.world.GetComponentsInChildren<AutomationActor>()){var m=actor.id==a.id?a:b;actor.transform.SetPositionAndRotation(m.position,Quaternion.Euler(0,m.yaw,0));}Physics.SyncTransforms();world.InvalidateConnections();
                    Assert.IsTrue(world.TryConnection(a,b,0,out _,out string reason),a.kind+" yaw "+a.yaw+" to "+b.kind+" yaw "+b.yaw+": "+reason);
                }
            }
        }
        [UnityTest] public IEnumerator MainSceneOperationSurvivesWorldReconstruction()
        {
            var game=new GameObject("Automation full runtime integration").AddComponent<BetaGame>();yield return game.AutomationScenario(false);
            Assert.IsTrue(game.AutomationScenarioPassed,game.AutomationScenarioResult);Assert.AreEqual(8,game.world.automation.ActorCount,"Plants, belts, breakers, drone station and drone");
            foreach(var actor in game.world.GetComponentsInChildren<AutomationActor>()){
                Assert.IsNotNull(actor.GetComponentInChildren<MeshFilter>());Assert.IsNotNull(actor.GetComponent<AudioSource>());
                foreach(var renderer in actor.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled){Assert.IsNotNull(renderer.sharedMaterial);Assert.AreNotEqual("Hidden/InternalErrorShader",renderer.sharedMaterial.shader.name);if(renderer.sharedMaterial.IsKeywordEnabled("_NORMALMAP")){var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;Assert.AreEqual(mesh.vertexCount,mesh.tangents.Length,"Normal texture missing tangent basis: "+renderer.name);}}
            }
        }
        [UnityTest] public IEnumerator SavedArtworkAndSoundsAreDistinctAndUsed()
        {
            var main=new GameObject("Automation appearance fixture").AddComponent<BetaGame>();main.StartGame(false,false);yield return null;var g=main.session.authority;var state=g.Automation.State;
            for(int i=0;i<6;i++){var m=new MachineState{id=state.nextId++,kind=(MachineKind)i,packed=false,position=new Vector3(-22+i*7,.22f,-6),seedGranted=i<2,energy=i<2?.2f:0};state.machines.Add(m);}
            main.world.automation.Sync(g.state);Assert.AreEqual(6,main.world.automation.ActorCount);
            foreach(string name in new[]{"White","Yellow","Teal","Steel","Rubber","Belt"}){var material=Resources.Load<Material>("Automation/"+name);Assert.IsNotNull(material);Assert.IsNotNull(material.GetTexture("_BaseMap"));Assert.IsNotNull(material.GetTexture("_BumpMap"));Assert.IsNotNull(material.GetTexture("_MetallicGlossMap"));}
            var clips=new System.Collections.Generic.HashSet<string>();for(int i=0;i<7;i++){var clip=AutomationSounds.Clip(i);clips.Add(clip.name);var data=new float[clip.samples];clip.GetData(data,0);double energy=0;foreach(float f in data)energy+=f*f;Assert.Greater(energy,1);}
            Assert.AreEqual(7,clips.Count);
            var robot=state.machines[2];var actor=System.Array.Find(main.world.GetComponentsInChildren<AutomationActor>(),a=>a.id==robot.id);var parts=actor.GetComponentsInChildren<Transform>(true);var rotor=System.Array.Find(parts,t=>t.name=="Fan breaker rotor");var bed=System.Array.Find(parts,t=>t.name=="Valve dump bed");Assert.IsNotNull(rotor);Assert.IsNotNull(bed);
            robot.mode=MachineMode.Working;robot.target=robot.position+Vector3.forward*3+Vector3.up;g.state.elapsed=.2f;main.world.automation.Sync(g.state);Quaternion initial=rotor.localRotation;g.state.elapsed=.3f;main.world.automation.Sync(g.state);Assert.Greater(Quaternion.Angle(initial,rotor.localRotation),30);
            robot.mode=MachineMode.Unloading;robot.cargo=3;main.world.automation.Sync(g.state);Assert.Greater(Quaternion.Angle(Quaternion.identity,bed.localRotation),15);int visible=0;foreach(var p in parts)if(p.name.StartsWith("Load ice ")&&p.gameObject.activeSelf)visible++;Assert.AreEqual(6,visible);
            robot.on=false;main.world.automation.Sync(g.state);Assert.IsFalse(actor.GetComponent<AudioSource>().isPlaying);
        }
        [UnityTearDown] public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);yield return null;}
    }
}
