using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class DomainTests
    {
        // Break-off tests opt into structural breaks, which the game keeps off.
        static VolumeWorld Empty()=>new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};
        [Test] public void SurfaceMaterialDataMatchesMassWithoutChangingGeometry()
        {
            var v=Empty();int id=VolumeWorld.Id(10,3,82);v.Set(id,new FrozenMass(.75f,.25f),false);
            Vector3Int start=new Vector3Int(8,1,80);Vector3 pivot=VolumeWorld.Center(id);
            var mixed=VolumeMesher.Build(v,start,4,4,4);var fragment=VolumeMesher.Build(v,start,4,4,4,v.Get,pivot);
            var coordinates=new System.Collections.Generic.List<Vector3>();fragment.GetUVs(0,coordinates);
            Assert.Greater(mixed.vertexCount,0);Assert.AreEqual(mixed.vertexCount,fragment.vertexCount);
            for(int i=0;i<mixed.vertexCount;i++){Assert.AreEqual(.25f,mixed.colors[i].g,.00001f);Assert.Less(Vector3.Distance(mixed.vertices[i],fragment.vertices[i]+pivot),.00001f);Assert.AreEqual(mixed.vertices[i],coordinates[i]);}
            v.Set(id,new FrozenMass(1,0),false);var ice=VolumeMesher.Build(v,start,4,4,4);
            v.Set(id,new FrozenMass(0,1),false);var snow=VolumeMesher.Build(v,start,4,4,4);
            CollectionAssert.AreEqual(ice.vertices,snow.vertices);CollectionAssert.AreEqual(mixed.vertices,ice.vertices);
            foreach(var c in ice.colors)Assert.AreEqual(0,c.g);foreach(var c in snow.colors)Assert.AreEqual(1,c.g);
            UnityEngine.Object.DestroyImmediate(mixed);UnityEngine.Object.DestroyImmediate(fragment);UnityEngine.Object.DestroyImmediate(ice);UnityEngine.Object.DestroyImmediate(snow);
        }
        [Test]public void SnowRevealsIceAtFourTimesThermalCost(){var v=Empty();int id=VolumeWorld.Id(8,2,80);v.Set(id,new FrozenMass(.5f,.5f));v.MeltCell(id,3);Assert.AreEqual(0,v.Get(id).snow,.00001f);Assert.AreEqual(.5f,v.Get(id).ice,.00001f);v.MeltCell(id,3);Assert.AreEqual(.375f,v.Get(id).ice,.00001f);}
        [Test]public void ThermalDoseIsIndependentOfSubdivision(){var a=Empty();var b=Empty();int id=VolumeWorld.Id(8,2,80);a.Set(id,new FrozenMass(1,0));b.Set(id,new FrozenMass(1,0));a.MeltCell(id,12);for(int i=0;i<100;i++)b.MeltCell(id,.12f);Assert.AreEqual(a.Get(id).ice,b.Get(id).ice,.00001f);}
        [Test]public void CutFreeIceFallsThroughTheGridOverTimeAndLands(){var v=new VolumeWorld(new ThermalRules(),true);for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,80),new FrozenMass(1,0),false);for(int x=9;x<=20;x++)v.Set(VolumeWorld.Id(x,3,80),new FrozenMass(1,0),false);v.MeltCell(VolumeWorld.Id(8,1,80),24);for(int i=0;i<10;i++){v.ProcessSupport();v.ProcessStructure();}Assert.AreEqual(1,v.FallingMasses,"The cut-free piece starts falling");v.ProcessSnow(.05f);Assert.AreEqual(1,v.Get(VolumeWorld.Id(15,3,80)).ice,"It does not jump down in one step");for(int i=0;i<40;i++){v.ProcessSupport();v.ProcessSnow(.05f);}Assert.AreEqual(0,v.FallingMasses,"It lands");Assert.AreEqual(0,v.fragments.Count,"No rigid slab is spawned");Assert.AreEqual(0,v.Get(VolumeWorld.Id(15,3,80)).Total);Assert.AreEqual(1,v.Get(VolumeWorld.Id(15,2,80)).ice,"It rests on the remaining column, one cell lower");Assert.AreEqual(1,v.Get(VolumeWorld.Id(8,0,80)).ice);}
        [Test]public void HeatStaysInsideTheBrushAroundTheHit(){var v=Empty();int front=VolumeWorld.Id(8,2,82),back=VolumeWorld.Id(8,2,87);for(int z=82;z<=87;z++)v.Set(VolumeWorld.Id(8,2,z),new FrozenMass(1,0));v.Heat(VolumeWorld.Center(VolumeWorld.Id(8,2,79)),Vector3.forward,8,3,3,true);Assert.Less(v.Get(front).ice,1);Assert.AreEqual(1,v.Get(back).ice,"Ice beyond the brush reach is untouched");Assert.AreEqual(1,v.Get(VolumeWorld.Id(8,2,84)).ice,"Heat works from the surface in: covered ice is not melted unseen");}
        [Test]public void RangeAndSolidObstacleAreRespected(){var v=Empty();int id=VolumeWorld.Id(8,2,82);v.Set(id,new FrozenMass(1,0));Vector3 origin=VolumeWorld.Center(VolumeWorld.Id(8,2,79));Assert.AreEqual(0,v.Heat(origin,Vector3.forward,1,3,10,true));Assert.AreEqual(0,v.Heat(origin,Vector3.forward,8,3,10,true,(o,d,r)=>1));Assert.AreEqual(1,v.Get(id).ice);}
        [Test]public void BaseRemovalNeverErasesRemoteTop(){var v=Empty();for(int y=0;y<12;y++)v.Set(VolumeWorld.Id(8,y,80),new FrozenMass(1,0),false);v.MeltCell(VolumeWorld.Id(8,1,80),24);Assert.AreEqual(1,v.Get(VolumeWorld.Id(8,11,80)).ice);}
        static VolumeWorld Beam(){var v=Empty();for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,80),new FrozenMass(1,0),false);for(int x=9;x<=20;x++)v.Set(VolumeWorld.Id(x,3,80),new FrozenMass(1,0),false);return v;}
        [Test]public void LateralConnectionAcrossChunksPreventsCollapse(){var v=Beam();v.Set(VolumeWorld.Id(20,2,80),new FrozenMass(1,0),false);v.MeltCell(VolumeWorld.Id(20,2,80),24);v.ProcessSupport();Assert.AreEqual(0,v.fragments.Count);Assert.AreEqual(1,v.Get(VolumeWorld.Id(20,3,80)).ice);}
        [Test]public void DisconnectedCoreCarriesItsSnowWithoutReward(){var v=Beam();int snow=VolumeWorld.Id(20,4,80);v.Set(snow,new FrozenMass(0,1),false);v.MeltCell(VolumeWorld.Id(8,1,80),24);for(int i=0;i<20;i++)v.ProcessSupport(10,16);Assert.AreEqual(1,v.fragments.Count);Assert.AreEqual(0,v.Get(snow).Total);Assert.AreEqual(1,v.fragments[0].Get(snow).snow);Assert.AreEqual(1,v.removedByRegion[0]);}
        [Test]public void SnowBridgeDoesNotSupportDetachedCore(){var v=Empty();for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(8,y,80),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(9,3,80),new FrozenMass(0,1),false);v.Set(VolumeWorld.Id(10,3,80),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(10,2,80),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(11,3,80),new FrozenMass(1,0),false);v.MeltCell(VolumeWorld.Id(10,2,80),24);v.ProcessSupport();Assert.Greater(v.fragments.Count,0);Assert.AreEqual(0,v.Get(VolumeWorld.Id(10,3,80)).ice);}
        [Test]public void UnsupportedCrumbsMeltAwayInsteadOfFloating(){var v=Empty();for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(8,y,80),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(9,3,80),new FrozenMass(1,0),false);double before=v.removedByRegion[0];v.Set(VolumeWorld.Id(8,3,80),default);v.ProcessSupport();Assert.AreEqual(0,v.fragments.Count);Assert.Greater(v.Get(VolumeWorld.Id(9,3,80)).Total,0,"The crumb fades, it does not vanish in one frame");v.ProcessSnow(1);Assert.AreEqual(0,v.Get(VolumeWorld.Id(9,3,80)).Total);Assert.AreEqual(1,v.removedByRegion[0]-before,1e-5);}
        [Test]public void FallenMaterialHasOnlyOneRemainingThermalBudget(){var v=Beam();v.MeltCell(VolumeWorld.Id(8,1,80),24);v.ProcessSupport();var f=v.fragments[0];float before=f.Mass;foreach(int cell in new System.Collections.Generic.List<int>(f.cells.Keys))v.MeltCell(cell,100,f);Assert.AreEqual(0,f.Mass);Assert.AreEqual(before+1,v.removedByRegion[0],.00001);Assert.AreEqual(0,v.MeltCell(VolumeWorld.Id(20,3,80),100,f));}
        [Test]public void UnlimitedMoneyOnlySkipsPayment(){var g=new Expedition();var w=g.AddPlayer(0);g.InfiniteMoney=true;w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="buy",value=4}));Assert.AreEqual(0,w.money);Assert.IsFalse(g.Apply(0,new Command{kind="buy",value=4}));w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="upgrade",value=0}));g.InfiniteMoney=false;Assert.IsFalse(g.Apply(0,new Command{kind="upgrade",value=1}));w.money=5000;int cost=g.UpgradeCost(w,1);Assert.IsTrue(g.Apply(0,new Command{kind="upgrade",value=1}));Assert.AreEqual(5000-cost,w.money);}
        [Test]public void UnlimitedModeNeverMovesStationsOrUpgradeCaps(){var g=new Expedition();var w=g.AddPlayer(0);g.InfiniteMoney=true;Assert.IsFalse(g.Apply(0,new Command{kind="buy",value=1}));w.position=CentralLayout.Position(CentralStation.Shop);w.upgrades[0]=5;Assert.IsFalse(g.Apply(0,new Command{kind="upgrade",value=0}));}
        [Test]public void ReportAlsoPaysRecoveredObjectsOnce(){var g=new Expedition();var w=g.AddPlayer(0);w.meltedVolume=2.5;w.cargo=210;Assert.IsFalse(g.Apply(0,new Command{kind="report"}));w.position=CentralLayout.Position(CentralStation.Reports);Assert.AreEqual(230,w.ReportValue);Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(230,w.money);Assert.AreEqual(0,w.cargo);Assert.IsFalse(g.Apply(0,new Command{kind="report"}));w.cargo=35;Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(265,w.money);}
        [Test]public void VolumeReportsArePaidOnce(){var g=new Expedition();var w=g.AddPlayer(0);w.meltedVolume=2.5;w.position=CentralLayout.Position(CentralStation.Reports);Assert.AreEqual(20,w.ReportValue);Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(20,w.money);Assert.IsFalse(g.Apply(0,new Command{kind="report"}));}
        [Test]public void SavesKeepRealBalanceButExcludeTestMode(){var g=new Expedition();var w=g.AddPlayer(0);w.money=321;w.meltedVolume=1.25;g.InfiniteMoney=true;string path=Path.Combine(Path.GetTempPath(),"MeltVolumeTests",Guid.NewGuid()+".json");SaveStore.Write(path,g.state);Assert.IsFalse(File.ReadAllText(path).Contains("infiniteMoney"));var s=SaveStore.Read(path);Assert.IsNotNull(s);Assert.IsFalse(s.infiniteMoney);Assert.AreEqual(321,s.players[0].money);Assert.AreEqual(1.25,s.players[0].meltedVolume);File.Delete(path);}
        [Test]public void VersionFourMigratesWithoutRetroactiveVolumeIncome(){var s=Expedition.Create(4);s.players=new[]{new Worker{id=0,money=654,cleanedArea=2}};var current=SaveStore.Migrate(s);Assert.AreEqual(5,current.version);Assert.AreEqual(654,current.players[0].money);Assert.AreEqual(0,current.players[0].meltedVolume);Assert.AreEqual(16,current.players[0].ReportValue);}
        [Test]public void SparseFieldPreservesExactZeroAndPartialMass(){var d=new System.Collections.Generic.Dictionary<int,FrozenMass>{{12,new FrozenMass(0,0)},{33,new FrozenMass(.1234567f,.2f)}};var restored=VolumeCodec.Decode(VolumeCodec.Encode(d));Assert.AreEqual(d[33].ice,restored[33].ice);Assert.AreEqual(0,restored[12].Total);Assert.Throws<InvalidDataException>(()=>VolumeCodec.Decode("invalid"));}
        [Test]public void InvalidResistanceCannotStartWorld(){Assert.Throws<InvalidDataException>(()=>new VolumeWorld(new ThermalRules{iceResistance=float.NaN}));}
        [Test]public void SnapshotCarriesAuthorityTestFlagAndMass(){var g=new Expedition();g.AddPlayer(0);g.InfiniteMoney=true;int id=VolumeWorld.At(new Vector3(0,1,12));g.state.volume.MeltCell(id,2);g.RefreshVolumeProgress();var wire=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state)));var received=wire.Apply(null);Assert.IsTrue(received.infiniteMoney);Assert.AreEqual(g.state.volume.Get(id).ice,received.volume.Get(id).ice);Assert.AreEqual(g.state.volume.removedByRegion[0],received.volume.removedByRegion[0]);}
        [Test]public void EquippedToolTickConsumesEnergyButPaysOnlyAfterReport()
        {
            var g=new Expedition();g.state.volume=Empty();g.state.secondRegion=true;foreach(var c in g.state.ice)c.loot=0;int id=VolumeWorld.Id(95,3,90);g.state.volume.Set(id,new FrozenMass(1,0));var w=g.AddPlayer(0);w.position=new Vector3(-.5f,2.85f,8.5f);w.heating=true;g.Tick(.1f);Assert.Greater(w.meltedVolume,0);Assert.Less(w.energy,100);Assert.AreEqual(0,w.money);
        }
        [Test]public void LocalHeatInputRecoversAfterLongFrameWithoutRelaxingRemoteValidation()
        {
            var g=new Expedition();g.state.volume=Empty();g.state.secondRegion=true;g.state.volume.Set(VolumeWorld.Id(95,3,90),new FrozenMass(1,0));var w=g.AddPlayer(0);
            w.position=new Vector3(-.5f,2.85f,0);var heat=new Command{kind="input",position=new Vector3(-.5f,2.85f,8.5f),yaw=0,pitch=0,heat=true};
            Assert.IsFalse(g.Apply(0,heat,.1f),"A remote movement packet must still respect the speed limit");
            using(var session=new LanSession()){session.Host(g,false);session.Send(heat);Assert.AreEqual(heat.position,w.position);Assert.IsTrue(w.heating);g.Tick(.1f);Assert.Greater(w.meltedVolume,0);
                session.Send(new Command{kind="input",position=new Vector3(-.5f,2.85f,3),heat=false});Assert.IsFalse(w.heating,"The release must also arrive after a long frame");
                var previous=w.position;session.Send(new Command{kind="input",position=new Vector3(float.NaN,2,3),heat=true});Assert.AreEqual(previous,w.position);Assert.IsFalse(w.heating);}
        }
        [Test]public void DemoToolsRecoverFromEmptyBatteryAndF4RestoresNormalConsumption()
        {
            var g=new Expedition();g.state.volume=Empty();g.state.secondRegion=true;g.state.volume.Set(VolumeWorld.Id(95,3,90),new FrozenMass(1,0));var w=g.AddPlayer(0);w.position=new Vector3(-.5f,2.85f,8.5f);w.heating=true;w.energy=0;
            g.DemoUnlimitedEquipment=true;g.InfiniteEnergy=true;g.Tick(.1f);Assert.Greater(w.meltedVolume,0);Assert.AreEqual(100,w.energy,.0001);
            double before=w.meltedVolume;g.InfiniteEnergy=false;w.energy=0;g.Tick(.1f);Assert.AreEqual(before,w.meltedVolume);Assert.AreEqual(0,w.energy);
            g.InfiniteEnergy=true;w.exosuits=1;w.exosuit=1;w.exoMode=2;w.exoEnergy=0;g.Tick(.1f);Assert.AreEqual(ExosuitRules.Basic.capacity,w.exoEnergy,.0001);
            Assert.IsFalse(new Expedition().UnlimitedEquipmentEnergy,"Normal games must not inherit demo equipment energy");
        }
        [Test]public void CorruptVolumeSnapshotDoesNotMutateLiveState()
        {
            var g=new Expedition();g.AddPlayer(0);var snapshot=NetSnapshot.From(g.state);snapshot.volume.revision++;snapshot.volume.cells="invalid compressed data";int revision=g.state.volume.revision;Assert.Throws<InvalidDataException>(()=>snapshot.Apply(g.state));Assert.AreEqual(revision,g.state.volume.revision);
        }
        [Test]public void SaveRestoresFragmentMassPoseAndStaticRemoval()
        {
            var g=new Expedition();g.AddPlayer(0);g.state.volume.structuralCollapse=true;int cap=VolumeWorld.Id(90,60,96),stem=VolumeWorld.Id(90,59,96);g.state.volume.Set(cap,new FrozenMass(.75f,.25f),false);g.state.volume.Set(stem,new FrozenMass(1,0),false);g.state.volume.Set(VolumeWorld.Id(91,60,96),new FrozenMass(1,0),false);g.state.volume.MeltCell(stem,100);g.state.volume.ProcessSupport();var f=g.state.volume.fragments[0];f.position+=Vector3.down*2;
            string path=Path.Combine(Path.GetTempPath(),"MeltVolumeTests",Guid.NewGuid()+".json");SaveStore.Write(path,g.state);var restored=SaveStore.Read(path);Assert.IsNotNull(restored);Assert.AreEqual(f.position,restored.volume.fragments[0].position);Assert.AreEqual(f.Mass,restored.volume.fragments[0].Mass);Assert.AreEqual(0,restored.volume.Get(cap).Total);File.Delete(path);
        }
        [Test]public void SideSnowIsNotLeftFloatingWhenCoreDetaches(){var v=Beam();int snow=VolumeWorld.Id(20,3,81);v.Set(snow,new FrozenMass(0,1),false);v.MeltCell(VolumeWorld.Id(8,1,80),24);for(int i=0;i<200;i++){v.ProcessSupport();v.ProcessSnow(VolumeWorld.SnowStep);}Assert.AreEqual(0,v.Get(snow).Total,"Side snow falls instead of floating");double total=0;foreach(var e in v.edits)total+=e.Value.snow;foreach(var f in v.fragments)foreach(var c in f.cells.Values)total+=c.snow;Assert.AreEqual(1,total,1e-4,"Snow is conserved");Assert.AreEqual(1,v.removedByRegion[0]);}
    }
}
