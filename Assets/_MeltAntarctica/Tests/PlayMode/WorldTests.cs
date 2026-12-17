using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace MeltAntarctica.Tests
{
    public class WorldTests
    {
        static Vector3 Target=new Vector3(0,0,12);
        static ToolSpec Fast=>new ToolSpec("fixture","fixture",0,10000000,10,1,1);
        [UnityTest] public IEnumerator FineCircularMeltAnimatesToSolidGround()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var world=new GameObject("Fine melt integration").AddComponent<BetaWorld>();world.Generate(g.state);
            float before=world.landscape.DisplayedAt(Target.x,Target.z);g.ApplyHeat(w,Target,Fast,.1f,1);yield return null;world.landscape.Sync(g.state);
            Assert.Less(world.landscape.DisplayedAt(Target.x,Target.z),before);Assert.Greater(world.landscape.DisplayedAt(Target.x,Target.z),0);
            float deadline=Time.realtimeSinceStartup+3;while(world.landscape.DisplayedAt(Target.x,Target.z)>0&&Time.realtimeSinceStartup<deadline){yield return null;world.landscape.Sync(g.state);}
            Assert.AreEqual(0,world.landscape.DisplayedAt(Target.x,Target.z));yield return new WaitForSecondsRealtime(.15f);world.landscape.Sync(g.state);Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(Target+Vector3.up*20,Vector3.down,out var ground,30));Assert.AreEqual(IceLandscape.Bedrock(Target.x,Target.z),ground.point.y,.035f);
            Assert.AreEqual(world.landscape.MeshRevision,world.landscape.CollisionRevision);Assert.IsFalse(IceLandscape.MeltableAt(g.state,Target.x,Target.z));
        }
        [UnityTest] public IEnumerator CentralHasSevenStationsAndAUsableEntrance()
        {
            var g=new Expedition();var world=new GameObject("Central integration").AddComponent<BetaWorld>();world.Generate(g.state);
            Assert.AreEqual(1,world.GetComponentsInChildren<MissionCentral>().Length);
            for(int i=1;i<=7;i++)Assert.AreEqual((CentralStation)i,CentralLayout.Nearby(CentralLayout.Position((CentralStation)i)));
            float until=Time.realtimeSinceStartup+.7f;while(Time.realtimeSinceStartup<until){world.central.AnimateDoor(CentralLayout.Spawn);yield return null;}
            Physics.SyncTransforms();Assert.IsFalse(Physics.SphereCast(CentralLayout.Spawn+Vector3.up*.3f,.25f,Vector3.forward,out var obstacle,10));
            Assert.IsTrue(Physics.Raycast(CentralLayout.Spawn+Vector3.up,Vector3.down,out var floor,4));Assert.AreEqual(.35f,floor.point.y,.02f);
            Assert.IsTrue(Physics.Raycast(new Vector3(0,100,-60),Vector3.down,out var snow,140));Assert.Greater(snow.point.y,25);
        }
        [UnityTest] public IEnumerator EquipmentModelsAndParticlesDiffer()
        {
            var g=new Expedition();var world=new GameObject("Equipment integration").AddComponent<BetaWorld>();world.Generate(g.state);
            var holder=new GameObject("Equipment holder");holder.transform.SetParent(world.transform);var audio=holder.AddComponent<AudioSource>();var rigObject=new GameObject("Rig");rigObject.transform.SetParent(holder.transform);var rig=rigObject.AddComponent<EquipmentRig>();
            rig.Configure(world,0,audio);yield return null;float basicScale=rig.transform.Find("Tool model").localScale.x;
            rig.Animate(true,false,0,5,.65f,Vector3.forward*5,0);Assert.Greater(rig.GetComponentInChildren<ParticleSystem>().particleCount,0);string sound=audio.clip.name;
            rig.Configure(world,1,audio);yield return null;Assert.Greater(rig.transform.Find("Tool model").localScale.x,basicScale);Assert.AreNotEqual(sound,audio.clip.name);
            rig.Configure(world,4,audio);yield return null;rig.Animate(true,false,0,16,3,Vector3.forward*16,0);
            Assert.AreEqual(2,rig.GetComponentsInChildren<ParticleSystem>().Length);Assert.IsNotNull(rig.GetComponentInChildren<Light>());Assert.Greater(rig.GetComponentInChildren<ParticleSystem>().particleCount,0);
        }
        [UnityTest] public IEnumerator SoloStartsInsideCentralWithReportCounters()
        {
            var game=new GameObject("Solo integration").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            Assert.IsNotNull(game.world.central);Assert.IsNotNull(game.world.GetComponentInChildren<CharacterController>());
            Assert.IsTrue(CentralLayout.Contains(game.session.snapshot.players[0].position));Assert.AreEqual(0,game.session.snapshot.players[0].ReportValue);
            Assert.AreEqual(IceLandscape.FineCount,game.session.snapshot.surface.Length);
        }
        [UnityTest] public IEnumerator AdjacentMeshesKeepSharedEdgeDuringSmoothMelting()
        {
            var g=new Expedition();g.state.surface[47*512+255]=.4f;var world=new GameObject("Mesh seam integration").AddComponent<BetaWorld>();world.Generate(g.state);
            var left=world.landscape.transform.Find("Continuous ice mesh 7,1").GetComponent<MeshFilter>().sharedMesh;
            var right=world.landscape.transform.Find("Continuous ice mesh 8,1").GetComponent<MeshFilter>().sharedMesh;
            g.state.surface[47*512+254]=0;
            for(int i=0;i<12;i++){yield return null;world.landscape.Sync(g.state);Assert.AreEqual(left.vertices[15*33+32].y,right.vertices[15*33].y,.00001f);}
        }
        [UnityTest] public IEnumerator CommandDeskUsesSavedArtworkAndLeavesApproachClear()
        {
            var game=new GameObject("Command desk main runtime entry").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            var desk=game.world.central.transform.Find("Command assembly Reports");Assert.IsNotNull(desk);
            var screen=Resources.Load<Material>("CommandArt/StationScreen");Assert.IsNotNull(screen);Assert.AreEqual(1024,screen.GetTexture("_BaseMap").width);
            foreach(var r in desk.GetComponentsInChildren<MeshRenderer>())if(r.enabled){Assert.IsNotNull(r.sharedMaterial);Assert.AreNotEqual("Hidden/InternalErrorShader",r.sharedMaterial.shader.name);}
            Physics.SyncTransforms();Assert.IsFalse(Physics.SphereCast(CentralLayout.Position(CentralStation.Reports)+Vector3.up*.3f,.2f,Vector3.back,out var obstacle,.5f));
        }
        [UnityTest] public IEnumerator SectorScreensUseDifferentLiveValues()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.energy=32;w.cleanedArea=12.5;w.cargo=210;
            var world=new GameObject("Sector screen integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;
            world.central.BindDisplays(g.state,0);var content=new System.Collections.Generic.HashSet<string>();int walls=0;
            foreach(var display in world.central.GetComponentsInChildren<SectorDisplay>()){
                if(display.identification){walls++;continue;}content.Add(display.Content);
                if(display.station==CentralStation.Energy)StringAssert.Contains("32 / 100",display.Content);
                if(display.station==CentralStation.Sales)StringAssert.Contains("210",display.Content);
            }
            Assert.AreEqual(7,walls);Assert.AreEqual(7,content.Count);Assert.IsNotNull(Resources.Load("CommandArt/StationSans SDF"));
        }
        [UnityTest] public IEnumerator DoorSoundDoesNotRetriggerOrDuplicateOnReversal()
        {
            var g=new Expedition();var world=new GameObject("Door sound integration").AddComponent<BetaWorld>();world.Generate(g.state);
            Vector3 near=new Vector3(0,1.25f,-15),far=new Vector3(0,1.25f,-25);float until=Time.realtimeSinceStartup+.7f;
            while(Time.realtimeSinceStartup<until){world.central.AnimateDoor(near);yield return null;}
            Assert.AreEqual(1,world.central.DoorAudioStarts);for(int i=0;i<5;i++){world.central.AnimateDoor(near);yield return null;}Assert.AreEqual(1,world.central.DoorAudioStarts);
            world.central.AnimateDoor(far);yield return null;int starts=world.central.DoorAudioStarts;world.central.AnimateDoor(near);Assert.AreEqual(starts,world.central.DoorAudioStarts);Assert.GreaterOrEqual(world.central.DoorReversals,1);
        }
        [UnityTest] public IEnumerator FootstepsFollowFloorCollisionAndPreserveOutsideSnow()
        {
            var g=new Expedition();var world=new GameObject("Floor audio integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;Physics.SyncTransforms();
            Assert.IsTrue(StationSounds.TrySurface(g.state,new Vector3(0,1.25f,-18),out var indoor));Assert.AreEqual(FootSurface.Metal,indoor);
            Vector3 outside=new Vector3(0,IceLandscape.Height(g.state,0,12)+.9f,12);Assert.IsTrue(StationSounds.TrySurface(g.state,outside,out var snow));Assert.AreEqual(FootSurface.Ice,snow);
            Assert.IsFalse(StationSounds.TrySurface(g.state,outside+Vector3.up*40,out _));Assert.AreEqual(.6f,StationAudioSettings.Load().interiorFootstepsMultiplier);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);
            foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);yield return null;
        }
    }
}
