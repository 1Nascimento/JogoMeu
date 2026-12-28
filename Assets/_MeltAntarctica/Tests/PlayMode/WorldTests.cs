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
        [UnityTest] public IEnumerator RuntimeChunksAndDetachedMassUseSavedLayerArtwork()
        {
            var g=new Expedition();var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};g.state.volume=v;g.state.secondRegion=true;
            for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(80,y,96),new FrozenMass(1,0),false);
            for(int x=80;x<=84;x++)for(int z=96;z<=99;z++)for(int y=4;y<=6;y++)v.Set(VolumeWorld.Id(x,y,z),y==6?new FrozenMass(0,1):new FrozenMass(1,0),false);
            var world=new GameObject("Layer artwork integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;
            var source=Resources.Load<Material>("FrozenSurface/FrozenLayers");var active=world.landscape.volumetric.FrozenMaterial;
            Assert.IsNotNull(source);Assert.AreEqual("Melt Antarctica/Volumetric Ice",active.shader.name);Assert.IsTrue(active.shader.isSupported);
            Assert.AreSame(source.GetTexture("_IceDetail"),active.GetTexture("_IceDetail"));Assert.AreSame(source.GetTexture("_SnowDetail"),active.GetTexture("_SnowDetail"));
            Assert.AreNotSame(active.GetTexture("_IceDetail"),active.GetTexture("_SnowDetail"));Assert.Greater(active.GetColor("_IceColor").b,active.GetColor("_IceColor").r*3);
            Assert.Greater(active.GetFloat("_IceSmoothness"),active.GetFloat("_SnowSmoothness")+.3f);
            for(int y=1;y<4;y++)v.MeltCell(VolumeWorld.Id(80,y,96),100);v.ProcessSupport();world.landscape.Sync(g.state,true);yield return null;
            Assert.AreEqual(1,v.fragments.Count);bool staticFound=false,fragmentFound=false;
            foreach(var r in world.landscape.GetComponentsInChildren<MeshRenderer>())if(r.GetComponent<MeltableVolume>()!=null){Assert.AreSame(active,r.sharedMaterial);Assert.AreEqual(1,r.sharedMaterials.Length);if(r.GetComponent<Rigidbody>()!=null)fragmentFound=true;else staticFound=true;}
            Assert.IsTrue(staticFound);Assert.IsTrue(fragmentFound);Assert.AreEqual(1,v.rules.snowResistance);Assert.AreEqual(4,v.rules.iceResistance);
        }

        [UnityTest] public IEnumerator CentralHasTwoStationsAndAUsableEntrance()
        {
            var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);var world=new GameObject("Central integration").AddComponent<BetaWorld>();world.Generate(g.state);
            Assert.AreEqual(1,world.GetComponentsInChildren<MissionCentral>().Length);
            Assert.AreEqual(2,CentralLayout.Stations.Length);foreach(var station in CentralLayout.Stations){Assert.AreEqual(station,CentralLayout.Nearby(CentralLayout.Position(station)));Assert.IsFalse(Physics.CheckSphere(CentralLayout.Position(station)+Vector3.up*.2f,.4f));}
            for(int i=1;i<=2;i++)Assert.IsNotNull(world.central.transform.Find("Exosuit exhibit "+i));for(int i=0;i<5;i++)Assert.IsNotNull(world.central.transform.Find("Tool exhibit "+i));
            float until=Time.realtimeSinceStartup+.7f;while(Time.realtimeSinceStartup<until){world.central.AnimateDoor(CentralLayout.Spawn);yield return null;}
            Physics.SyncTransforms();Assert.IsFalse(Physics.SphereCast(CentralLayout.Spawn+Vector3.up*.3f,.25f,Vector3.forward,out var obstacle,10));
            Assert.IsTrue(Physics.Raycast(CentralLayout.Spawn+Vector3.up,Vector3.down,out var floor,4));Assert.AreEqual(.35f,floor.point.y,.02f);
            Assert.IsTrue(Physics.Raycast(new Vector3(0,100,-72),Vector3.down,out var snow,140));Assert.Greater(snow.point.y,25);
        }
        [UnityTest] public IEnumerator EquipmentModelsAndParticlesDiffer()
        {
            var g=new Expedition();var world=new GameObject("Equipment integration").AddComponent<BetaWorld>();world.Generate(g.state);
            var holder=new GameObject("Equipment holder");holder.transform.SetParent(world.transform);var audio=holder.AddComponent<AudioSource>();var rigObject=new GameObject("Rig");rigObject.transform.SetParent(holder.transform);var rig=rigObject.AddComponent<EquipmentRig>();
            rig.Configure(world,0,audio);yield return null;float basicScale=rig.transform.Find("Tool model").localScale.x;
            rig.Animate(true,false,0,5,.65f,Vector3.forward*5,0);Assert.Greater(rig.GetComponentInChildren<ParticleSystem>().particleCount,0);var air=ToolAir.For(audio);Assert.AreEqual(0,air.Strength);
            rig.Configure(world,1,audio);yield return null;Assert.Greater(rig.transform.Find("Tool model").localScale.x,basicScale);rig.Animate(true,false,0,5,.65f,Vector3.forward*5,0);Assert.AreSame(air,ToolAir.For(audio));Assert.Greater(air.Strength,0);
            rig.Configure(world,4,audio);yield return null;rig.Animate(true,false,0,16,3,Vector3.forward*16,0);
            Assert.AreEqual(2,rig.GetComponentsInChildren<ParticleSystem>().Length);Assert.IsNotNull(rig.GetComponentInChildren<Light>());Assert.Greater(rig.GetComponentInChildren<ParticleSystem>().particleCount,0);
        }
        [UnityTest] public IEnumerator SoloStartsInsideCentralWithReportCounters()
        {
            var game=new GameObject("Solo integration").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            Assert.IsNotNull(game.world.central);Assert.IsNotNull(game.world.GetComponentInChildren<CharacterController>());
            Assert.IsTrue(CentralLayout.Contains(game.session.snapshot.players[0].position));
            Assert.IsTrue(game.session.authority.InfiniteMoney);int balance=game.session.snapshot.players[0].money;game.dinheiroInfinito=false;yield return null;Assert.IsFalse(game.session.authority.InfiniteMoney);Assert.AreEqual(balance,game.session.snapshot.players[0].money);Assert.AreEqual(0,game.session.snapshot.players[0].ReportValue);
            Assert.AreEqual(IceLandscape.FineCount,game.session.snapshot.surface.Length);
        }

        [UnityTest] public IEnumerator CommandDeskUsesSavedArtworkAndLeavesApproachClear()
        {
            var game=new GameObject("Command desk main runtime entry").AddComponent<BetaGame>();game.StartGame(false,false);yield return null;
            var desk=game.world.central.transform.Find("Command assembly Reports");Assert.IsNotNull(desk);
            var screen=Resources.Load<Material>("CommandArt/StationScreen");Assert.IsNotNull(screen);Assert.AreEqual(1024,screen.GetTexture("_BaseMap").width);
            foreach(var r in desk.GetComponentsInChildren<MeshRenderer>())if(r.enabled){Assert.IsNotNull(r.sharedMaterial);Assert.AreNotEqual("Hidden/InternalErrorShader",r.sharedMaterial.shader.name);}
            // Reports by the door on the right, equipment at the back: the way in and the last step to each desk are free.
            Physics.SyncTransforms();Vector3 lift=Vector3.up*.3f,reports=CentralLayout.Position(CentralStation.Reports),shop=CentralLayout.Position(CentralStation.Shop);
            Assert.Less(Vector3.Distance(CentralLayout.Spawn,reports),Vector3.Distance(CentralLayout.Spawn,shop));
            Assert.IsNotNull(game.world.central.transform.Find("Command assembly Shop"));
            Assert.IsFalse(Physics.SphereCast(reports+lift,.2f,Vector3.right,out _,.5f));Assert.IsFalse(Physics.SphereCast(shop+lift,.2f,Vector3.back,out _,.5f));
            foreach(var goal in new[]{reports,shop}){var way=goal-CentralLayout.Spawn;foreach(var hit in Physics.SphereCastAll(CentralLayout.Spawn+lift,.35f,way.normalized,way.magnitude))Assert.IsNotNull(hit.collider.GetComponentInParent<CharacterController>(),hit.collider.name);}
        }
        [UnityTest] public IEnumerator SectorScreensUseDifferentLiveValues()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.energy=32;w.cleanedArea=12.5;w.cargo=210;
            var world=new GameObject("Sector screen integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;
            world.central.BindDisplays(g.state,0);var content=new System.Collections.Generic.HashSet<string>();int walls=0;
            foreach(var display in world.central.GetComponentsInChildren<SectorDisplay>()){
                if(display.identification){walls++;continue;}content.Add(display.Content);
                if(display.station==CentralStation.Reports)StringAssert.Contains("310",display.Content);
            }
            Assert.AreEqual(2,walls);Assert.AreEqual(2,content.Count);Assert.IsNotNull(Resources.Load("CommandArt/StationSans SDF"));
        }
        [UnityTest] public IEnumerator DoorSoundDoesNotRetriggerOrDuplicateOnReversal()
        {
            var g=new Expedition();var world=new GameObject("Door sound integration").AddComponent<BetaWorld>();world.Generate(g.state);
            Vector3 near=new Vector3(0,1.25f,-15),far=new Vector3(0,1.25f,-25);float until=Time.realtimeSinceStartup+.7f;
            while(Time.realtimeSinceStartup<until){world.central.AnimateDoor(near);yield return null;}
            Assert.AreEqual(1,world.central.DoorAudioStarts);for(int i=0;i<5;i++){world.central.AnimateDoor(near);yield return null;}Assert.AreEqual(1,world.central.DoorAudioStarts);
            // Close for a moment (not a single frame: at a high frame rate one frame barely moves the door), then reverse.
            until=Time.realtimeSinceStartup+.15f;while(Time.realtimeSinceStartup<until){world.central.AnimateDoor(far);yield return null;}int starts=world.central.DoorAudioStarts;world.central.AnimateDoor(near);Assert.AreEqual(starts,world.central.DoorAudioStarts);Assert.GreaterOrEqual(world.central.DoorReversals,1);
        }
        [UnityTest] public IEnumerator FootstepsFollowFloorCollisionAndPreserveOutsideSnow()
        {
            var g=new Expedition();var world=new GameObject("Floor audio integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;Physics.SyncTransforms();
            Assert.IsTrue(StationSounds.TrySurface(g.state,new Vector3(0,1.25f,-18),out var indoor));Assert.AreEqual(FootSurface.Metal,indoor);
            Vector3 outside=new Vector3(0,IceLandscape.Height(g.state,0,12)+.9f,12);Assert.IsTrue(StationSounds.TrySurface(g.state,outside,out var snow));Assert.AreEqual(FootSurface.Ice,snow);
            Assert.IsFalse(StationSounds.TrySurface(g.state,outside+Vector3.up*40,out _));Assert.AreEqual(.4f,StationAudioSettings.Load().interiorFootstepsMultiplier);
        }
        [UnityTest]public IEnumerator CavityColliderIsOpenWhileRoofRemains()
        {
            var g=new Expedition();var volume=new VolumeWorld(new ThermalRules(),true);g.state.volume=volume;g.state.secondRegion=true;
            for(int z=90;z<=102;z++)for(int y=0;y<=10;y++)for(int x=90;x<=100;x++)volume.Set(VolumeWorld.Id(x,y,z),y==10?new FrozenMass(0,1):new FrozenMass(1,0),false);
            var world=new GameObject("Volumetric cavity collision").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;
            Vector3 ray=new Vector3(-.5f,3.5f,9);Physics.SyncTransforms();Assert.IsTrue(Physics.Raycast(ray,Vector3.forward,20));
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.SetParent(world.transform);obstacle.transform.position=ray+Vector3.forward*1.5f;obstacle.transform.localScale=Vector3.one;Physics.SyncTransforms();Assert.AreEqual(0,volume.Heat(ray,Vector3.forward,20,1,5,true,VolumetricLandscape.ObstacleDistance));Object.Destroy(obstacle);yield return null;Physics.SyncTransforms();
            for(int z=90;z<=102;z++)for(int y=2;y<=4;y++)for(int x=94;x<=96;x++)volume.MeltCell(VolumeWorld.Id(x,y,z),100);
            world.landscape.Sync(g.state,true);yield return null;Physics.SyncTransforms();Assert.IsFalse(Physics.Raycast(ray,Vector3.forward,20));
            Assert.IsTrue(Physics.Raycast(new Vector3(-.5f,24,18),Vector3.down,out var roof,30));Assert.Greater(roof.point.y,8);Assert.AreEqual(1,volume.Get(VolumeWorld.Id(95,9,96)).ice);
        }
        [UnityTest]public IEnumerator DetachedFragmentFallsThenMeltsAtNewPosition()
        {
            var g=new Expedition();var volume=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};g.state.volume=volume;g.state.secondRegion=true;
            for(int y=0;y<5;y++)volume.Set(VolumeWorld.Id(80,y,96),new FrozenMass(1,0),false);
            for(int x=80;x<=84;x++)for(int z=96;z<=99;z++)for(int y=5;y<=7;y++)volume.Set(VolumeWorld.Id(x,y,z),y==7?new FrozenMass(0,1):new FrozenMass(1,0),false);
            var world=new GameObject("Fragment physics integration").AddComponent<BetaWorld>();world.Generate(g.state);yield return null;
            for(int y=1;y<5;y++)volume.MeltCell(VolumeWorld.Id(80,y,96),100);volume.ProcessSupport();Assert.AreEqual(1,volume.fragments.Count);world.landscape.Sync(g.state,true);var fragment=volume.fragments[0];float initial=fragment.position.y,mass=fragment.Mass;double melted=volume.removedByRegion[0];
            float deadline=Time.realtimeSinceStartup+2;while(Time.realtimeSinceStartup<deadline){world.landscape.Sync(g.state);yield return null;}
            Assert.Less(fragment.position.y,initial-1);Assert.AreEqual(mass,fragment.Mass);Assert.AreEqual(melted,volume.removedByRegion[0]);Assert.AreEqual(1,world.landscape.GetComponentsInChildren<Rigidbody>().Length);
            float removed=volume.Heat(fragment.position+Vector3.back*5,Vector3.forward,10,1.5f,12,true);Assert.Greater(removed,0);Assert.AreEqual(mass-removed,fragment.Mass,.0001f);Assert.AreEqual(melted+removed,volume.removedByRegion[0],.0001);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            foreach(var world in Object.FindObjectsByType<BetaWorld>(FindObjectsSortMode.None))Object.Destroy(world.gameObject);
            foreach(var game in Object.FindObjectsByType<BetaGame>(FindObjectsSortMode.None))Object.Destroy(game.gameObject);yield return null;
        }
    }
}
