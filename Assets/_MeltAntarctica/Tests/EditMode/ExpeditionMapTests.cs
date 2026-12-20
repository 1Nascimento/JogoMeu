using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class ExpeditionMapTests
    {
        [Test] public void ExpandedInteriorHasValidTerrainAndMeltableChunks(){
            Assert.AreEqual(IceLandscape.Rows*3,VolumeWorld.NZ);Assert.AreEqual(0,VolumeWorld.NZ%VolumeWorld.Chunk);
            var world=new VolumeWorld(new ThermalRules(),true);int id=VolumeWorld.Id(96,2,VolumeWorld.NZ-5);var p=VolumeWorld.Center(id);
            Assert.AreEqual(id,VolumeWorld.At(p));Assert.AreEqual(1,VolumeWorld.Region(id));Assert.AreEqual(IceLandscape.CellAt(p.x,p.z),VolumeWorld.Parent(id));
            Assert.GreaterOrEqual(IceLandscape.FineAt(p.x,p.z),IceLandscape.FineCount/2);Assert.IsTrue(Expedition.ValidPosition(p));
            world.Set(id,new FrozenMass(1,0),false);Assert.IsTrue(world.dirty.Contains(new Vector3Int(96/8,0,(VolumeWorld.NZ-5)/8)));
            Assert.Greater(world.MeltCell(id,100),0);Assert.AreEqual(0,world.Get(id).Total);
            var view=new AutomationMapView();var rect=new Rect(20,86,916,584);Assert.IsTrue(rect.Contains(view.WorldToGui(p,rect)));
        }
        [Test] public void LegacyVolumeSaveKeepsOriginalVoxelCoordinates(){
            var state=Expedition.Create(5,false);System.Array.Resize(ref state.ice,IceLandscape.Columns*IceLandscape.LegacyRows);
            int oldDepth=IceLandscape.LegacyRows*3,x=13,y=2,z=140,legacyId=(y*oldDepth+z)*VolumeWorld.NX+x;
            var edits=new Dictionary<int,FrozenMass>{{legacyId,new FrozenMass(.25f,.1f)}};state.volumeData=VolumeCodec.Encode(edits);
            state.removedCells=new double[state.ice.Length];state.removedCells[z/3*IceLandscape.Columns+x/3]=.5;
            SaveStore.Validate(state);Assert.AreEqual(IceLandscape.Count,state.ice.Length);Assert.AreEqual(.25f,state.volume.Get(VolumeWorld.Id(x,y,z+IceLandscape.ShoreRows*3)).ice);
            Assert.AreEqual(.5,state.volume.removedByCell[(z/3+IceLandscape.ShoreRows)*IceLandscape.Columns+x/3]);Assert.AreEqual(1,state.ice[state.ice.Length-1].remaining);
        }
        [Test] public void WorkMaskPreventsMechanicalOrThermalRemovalOutsideTheCircle(){
            var v=new VolumeWorld(new ThermalRules(),true);int id=VolumeWorld.Id(100,0,117);v.Set(id,new FrozenMass(.5f,.5f),false);var p=VolumeWorld.Center(id);var before=v.Get(id);
            Assert.AreEqual(0,v.Extract(p+Vector3.up*2,Vector3.down,3,100,5,true,null,true,point=>false).Total);
            Assert.AreEqual(0,v.Heat(p+Vector3.up*2,Vector3.down,3,1,100,true,null,point=>false));Assert.AreEqual(before.ice,v.Get(id).ice);Assert.AreEqual(before.snow,v.Get(id).snow);
        }
        public static VolumeWorld Mountain(){var v=new VolumeWorld(new ThermalRules(),true);for(int z=117;z<=123;z++)for(int x=100;x<=108;x++)for(int y=0;y<=6;y++)v.Set(VolumeWorld.Id(x,y,z),y==6?new FrozenMass(0,1):new FrozenMass(1,0),false);return v;}
        [Test] public void SurveyRevealsRealIceAndThenGroundWhenSnowIsRemoved(){
            var v=new VolumeWorld(new ThermalRules(),true);int ice=VolumeWorld.Id(100,0,117),snow=VolumeWorld.Id(100,1,117);v.Set(ice,new FrozenMass(1,0),false);v.Set(snow,new FrozenMass(0,1),false);var map=new AutomationMapData(v);
            while(map.Pending>0)map.Step(2048,false);var white=(Color)map.Pixel(100,117);v.MeltCell(snow,100);Assert.Greater(map.Pending,0);map.Step(512,false);var blue=(Color)map.Pixel(100,117);Assert.Greater(white.r,blue.r+.3f);Assert.Greater(blue.b,blue.r+.2f);v.MeltCell(ice,100);map.Step(512,false);var ground=(Color)map.Pixel(100,117);Assert.Less(ground.b,blue.b);map.Dispose();
        }
        [Test] public void MapZoomPanAndCoordinateRoundTripRemainConsistent(){
            var map=new AutomationMapView();var rect=new Rect(20,86,916,584);var world=new Vector3(14,0,52);var pixel=map.WorldToGui(world,rect);Assert.Less(Vector3.Distance(world,map.GuiToWorld(pixel,rect)),.0001f);map.Scroll(-8);map.Animate(1);Assert.Greater(map.zoom,2);var before=map.centre;map.Pan(new Vector2(50,20),rect);Assert.AreNotEqual(before,map.centre);Assert.Less(Vector3.Distance(world,map.GuiToWorld(map.WorldToGui(world,rect),rect)),.0001f);
        }
        [Test] public void HorizontalAreaIncludesMaterialAtEveryHeightAndSurvivesSnapshot(){
            var g=new Expedition();g.AddPlayer(0);g.state.volume=Mountain();var m=new MachineState{id=1,kind=MachineKind.ThermalDrone,packed=false,position=new Vector3(1,.16f,42)};g.Automation.State.machines.Add(m);g.state.automation.nextId=2;
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=1,position=new Vector3(8,0,42),radius=6}));Assert.Greater(m.taskInitial,20);Assert.AreEqual(g.Automation.TaskMass(m),m.taskRemaining);
            var client=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state))).Apply(null);Assert.AreEqual(m.area,client.automation.Find(1).area);Assert.AreEqual(m.taskInitial,client.automation.Find(1).taskInitial);
        }
    }
}
