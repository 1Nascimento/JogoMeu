using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class PerformanceWorldTests
    {
        [UnityTest] public IEnumerator DemoFleetLeavesChargingAndResumesWork(){
            var game=new GameObject("Fleet traffic regression").AddComponent<BetaGame>();yield return game.TrafficScenario();Object.Destroy(game.gameObject);yield return null;
        }
        [UnityTest] public IEnumerator ExpensiveNavigationContinuesAcrossFramesInsteadOfBlockingOneFrame(){
            int calls=0;var nav=new RobotNavigation{incremental=true};
            nav.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{calls++;long until=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/10000;while(System.Diagnostics.Stopwatch.GetTimestamp()<until){}floor=new Vector3(p.x,0,p.z);firm=true;return true;};
            var end=new Vector3(0,0,80);var path=nav.Find(Vector3.zero,end,.6f,1);
            Assert.IsNull(path);Assert.IsTrue(nav.Deferred);Assert.Less(calls,100,"Only a portion of the route should be evaluated in the first frame");
            for(int i=0;i<120&&nav.Deferred;i++){yield return null;path=nav.Find(Vector3.zero,end,.6f,1);}
            Assert.IsFalse(nav.Deferred);Assert.IsNotNull(path);Assert.AreEqual(end,path[path.Count-1]);
        }
        [UnityTest] public IEnumerator CachedPipesRevalidateOnChangesAndKeepTheirPhysicalObstructions(){
            var root=new GameObject("Pipe cache integration");var world=root.AddComponent<AutomationWorld>();var g=new Expedition();var s=g.Automation.State;
            var a=new MachineState{id=1,kind=MachineKind.WaterMelter,packed=false,position=new Vector3(0,.16f,100),output=2};var b=new MachineState{id=2,kind=MachineKind.Seller,packed=false,position=new Vector3(5.5f,.16f,100)};s.machines.AddRange(new[]{a,b});s.nextId=3;world.Bind(g.Automation);world.Sync(g.state);
            Assert.IsTrue(world.TryConnection(a,b,0,out var first,out _));long queries=GamePerformance.HydraulicQueries;for(int i=0;i<20;i++){Assert.IsTrue(world.TryConnection(a,b,0,out var next,out _));Assert.AreSame(first,next);}Assert.AreEqual(queries,GamePerformance.HydraulicQueries,"Unchanged connections must not repeat Physics queries");
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform);wall.transform.position=new Vector3(2.75f,2,100);wall.transform.localScale=new Vector3(1,5,8);Physics.SyncTransforms();world.InvalidateConnections();Assert.IsFalse(world.TryConnection(a,b,0,out _,out _));wall.SetActive(false);yield return new WaitForSecondsRealtime(.12f);Assert.IsTrue(world.TryConnection(a,b,0,out _,out _));b.packed=true;Assert.IsFalse(world.TryConnection(a,b,0,out _,out _));Object.Destroy(root);yield return null;
        }
        [UnityTest] public IEnumerator DetachedMassDoesNotWaitForDistantTerrainEdits(){
            var g=new Expedition();var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};g.state.volume=v;g.state.secondRegion=true;
            for(int y=0;y<5;y++)v.Set(VolumeWorld.Id(80,y,96),new FrozenMass(1,0),false);for(int x=80;x<=84;x++)for(int z=96;z<=99;z++)for(int y=5;y<=7;y++)v.Set(VolumeWorld.Id(x,y,z),y==7?new FrozenMass(0,1):new FrozenMass(1,0),false);
            var root=new GameObject("Local collision scheduling");var world=root.AddComponent<BetaWorld>();world.Generate(g.state);world.landscape.volumetric.maxChunksPerFrame=1;yield return null;
            for(int y=1;y<5;y++)v.MeltCell(VolumeWorld.Id(80,y,96),100);v.ProcessSupport();Assert.AreEqual(1,v.fragments.Count);var fragment=v.fragments[0];float initial=fragment.position.y;
            for(int i=0;i<70;i++){v.Mark(VolumeWorld.Id(150,0,222));world.landscape.Sync(g.state);yield return null;}
            var body=world.landscape.GetComponentInChildren<Rigidbody>();Assert.IsNotNull(body);Assert.IsFalse(body.isKinematic,"Distant edits must not keep a detached fragment suspended");float until=Time.realtimeSinceStartup+.7f;while(Time.realtimeSinceStartup<until){world.landscape.Sync(g.state);yield return null;}Assert.Less(fragment.position.y,initial-.4f);Object.Destroy(root);yield return null;
        }
        [UnityTest] public IEnumerator RigidVisualBatchPreservesGeometryMaterialAndMovingParent(){
            var root=new GameObject("Rigid wheel regression");var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var a=GameObject.CreatePrimitive(PrimitiveType.Cube);a.name="Fixed part A";a.transform.SetParent(root.transform,false);a.transform.localPosition=Vector3.left;a.GetComponent<MeshRenderer>().sharedMaterial=material;
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.name="Fixed part B";b.transform.SetParent(root.transform,false);b.transform.localPosition=Vector3.right;b.GetComponent<MeshRenderer>().sharedMaterial=material;
            var snow=GameObject.CreatePrimitive(PrimitiveType.Cube);snow.name="Roof snow";snow.transform.SetParent(root.transform,false);snow.GetComponent<MeshRenderer>().sharedMaterial=material;
            int triangles=a.GetComponent<MeshFilter>().sharedMesh.triangles.Length+b.GetComponent<MeshFilter>().sharedMesh.triangles.Length;
            Assert.AreEqual(1,IndustrialArt.BatchRigidChildren(root.transform));Assert.IsFalse(a.GetComponent<MeshRenderer>().enabled);Assert.IsFalse(b.GetComponent<MeshRenderer>().enabled);Assert.IsTrue(snow.GetComponent<MeshRenderer>().enabled);Assert.IsTrue(a.GetComponent<Collider>().enabled);
            var batch=root.transform.Find("Rigid visual batch "+material.name);Assert.IsNotNull(batch);Assert.AreSame(material,batch.GetComponent<MeshRenderer>().sharedMaterial);Assert.AreEqual(triangles,batch.GetComponent<MeshFilter>().sharedMesh.triangles.Length);
            root.transform.rotation=Quaternion.Euler(0,90,0);Assert.AreEqual(root.transform.rotation,batch.rotation);Object.Destroy(root);Object.Destroy(material);yield return null;
        }
        [UnityTest] public IEnumerator WorkAreaDoesNotRepeatUnchangedGroundQueriesAndRemapsImmediately(){
            var root=new GameObject("Work ring cache regression");var world=root.AddComponent<AutomationWorld>();var game=new Expedition();var m=new MachineState{id=1,kind=MachineKind.Breaker,packed=false,position=new Vector3(0,1,20),hasArea=true,area=new Vector3(0,1,20),areaRadius=3};game.state.automation.machines.Add(m);
            world.Sync(game.state);Assert.AreEqual(1,world.AreaRefreshes);long queries=GamePerformance.GroundQueries;
            for(int i=0;i<5;i++)world.Sync(game.state);Assert.AreEqual(queries,GamePerformance.GroundQueries);Assert.AreEqual(1,world.AreaRefreshes);
            m.areaRadius=4;world.Sync(game.state);Assert.AreEqual(2,world.AreaRefreshes);Assert.Greater(GamePerformance.GroundQueries,queries);Object.Destroy(root);yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup(){foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);yield return null;}
    }
}
