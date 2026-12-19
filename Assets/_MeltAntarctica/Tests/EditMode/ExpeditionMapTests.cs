using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class ExpeditionMapTests
    {
        [Test] public void WorkMaskPreventsMechanicalOrThermalRemovalOutsideTheCircle(){
            var v=new VolumeWorld(new ThermalRules(),true);int id=VolumeWorld.Id(100,0,45);v.Set(id,new FrozenMass(.5f,.5f),false);var p=VolumeWorld.Center(id);var before=v.Get(id);
            Assert.AreEqual(0,v.Extract(p+Vector3.up*2,Vector3.down,3,100,5,true,null,true,point=>false).Total);
            Assert.AreEqual(0,v.Heat(p+Vector3.up*2,Vector3.down,3,1,100,true,null,point=>false));Assert.AreEqual(before.ice,v.Get(id).ice);Assert.AreEqual(before.snow,v.Get(id).snow);
        }
        public static VolumeWorld Mountain(){var v=new VolumeWorld(new ThermalRules(),true);for(int z=45;z<=51;z++)for(int x=100;x<=108;x++)for(int y=0;y<=6;y++)v.Set(VolumeWorld.Id(x,y,z),y==6?new FrozenMass(0,1):new FrozenMass(1,0),false);return v;}
        [Test] public void SurveyRevealsRealIceAndThenGroundWhenSnowIsRemoved(){
            var v=new VolumeWorld(new ThermalRules(),true);int ice=VolumeWorld.Id(100,0,45),snow=VolumeWorld.Id(100,1,45);v.Set(ice,new FrozenMass(1,0),false);v.Set(snow,new FrozenMass(0,1),false);var map=new AutomationMapData(v);
            while(map.Pending>0)map.Step(2048,false);var white=(Color)map.Pixel(100,45);v.MeltCell(snow,100);Assert.Greater(map.Pending,0);map.Step(512,false);var blue=(Color)map.Pixel(100,45);Assert.Greater(white.r,blue.r+.3f);Assert.Greater(blue.b,blue.r+.2f);v.MeltCell(ice,100);map.Step(512,false);var ground=(Color)map.Pixel(100,45);Assert.Less(ground.b,blue.b);map.Dispose();
        }
        [Test] public void MapZoomPanAndCoordinateRoundTripRemainConsistent(){
            var map=new AutomationMapView();var rect=new Rect(20,86,916,584);var world=new Vector3(14,0,52);var pixel=map.WorldToGui(world,rect);Assert.Less(Vector3.Distance(world,map.GuiToWorld(pixel,rect)),.0001f);map.Scroll(-8);map.Animate(1);Assert.Greater(map.zoom,2);var before=map.centre;map.Pan(new Vector2(50,20),rect);Assert.AreNotEqual(before,map.centre);Assert.Less(Vector3.Distance(world,map.GuiToWorld(map.WorldToGui(world,rect),rect)),.0001f);
        }
        [Test] public void SurfacePathClimbsIceWithoutChangingAnyMaterial(){
            var v=Mountain();var crawler=new SurfaceCrawler(v);var from=new Vector3(1,.16f,42);var to=crawler.Top(9,42);List<SurfacePose> path=null;foreach(var result in crawler.Plan(from,to,.65f,1))if(result!=null)path=result;
            Assert.IsNotNull(path);Assert.Greater(to.y,5);bool vertical=false,boost=false;for(int i=0;i<path.Count;i++){vertical|=Vector3.Dot(path[i].normal,Vector3.up)<.5f;boost|=path[i].boost;if(i>0)Assert.IsTrue(crawler.Sweep(path[i-1].centre,path[i].centre,.65f,1));}Assert.IsTrue(vertical);Assert.IsTrue(boost);Assert.AreEqual(1,v.Get(100,0,45).ice);Assert.AreEqual(1,v.Get(100,6,45).snow);
        }
        [Test] public void HorizontalAreaIncludesSnowAtEveryHeightAndSurvivesSnapshot(){
            var g=new Expedition();g.AddPlayer(0);g.state.volume=Mountain();var m=new MachineState{id=1,kind=MachineKind.Vacuum,packed=false,position=new Vector3(1,.16f,42)};g.Automation.State.machines.Add(m);g.state.automation.nextId=2;
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=1,position=new Vector3(8,0,42),radius=6}));Assert.Greater(m.taskInitial,20);Assert.AreEqual(g.Automation.TaskMass(m),m.taskRemaining);
            var client=JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(g.state))).Apply(null);Assert.AreEqual(m.area,client.automation.Find(1).area);Assert.AreEqual(m.taskInitial,client.automation.Find(1).taskInitial);
        }
    }
}
