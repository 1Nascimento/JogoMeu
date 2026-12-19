using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class PlaytestRegressionTests
    {
        [Test] public void CrowdedMapGroupsMachinesButKeepsSelectedRobotVisible(){
            var machines=new List<MachineState>();for(int i=1;i<=24;i++)machines.Add(new MachineState{id=i,kind=MachineKind.Vacuum,packed=false,position=new Vector3(i*.05f,0,30)});
            var layout=new MapMarkerLayout();var view=new AutomationMapView();var bounds=new Rect(20,86,916,584);layout.Build(machines,view,bounds,20);Assert.AreEqual(2,layout.groups.Count);int represented=0;MapMarkerGroup selected=null,grouped=null;
            foreach(var group in layout.groups){represented+=group.machines.Count;if(group.selected)selected=group;else grouped=group;}Assert.AreEqual(24,represented);Assert.IsNotNull(selected);Assert.AreEqual(20,selected.machines[0].id);Assert.GreaterOrEqual(Vector2.Distance(selected.screen,grouped.screen),33);
            layout.Build(machines,view,bounds,21);Assert.AreEqual(2,layout.groups.Count);Assert.IsTrue(layout.groups.Exists(g=>g.selected&&g.machines[0].id==21));
        }
        [Test] public void MapLabelsNeverOverlapReservedMarkersOrEachOther(){
            var labels=new MapLabelLayout();var bounds=new Rect(0,0,300,220);var icon=new Rect(100,100,30,30);labels.Reserve(icon);var accepted=new List<Rect>();for(int i=0;i<15;i++)if(labels.Place(new Rect(110,100,120,24),bounds,out var placed)){Assert.IsFalse(placed.Overlaps(icon));foreach(var previous in accepted)Assert.IsFalse(previous.Overlaps(placed));Assert.IsTrue(bounds.Contains(placed.min));Assert.LessOrEqual(placed.xMax,bounds.xMax);Assert.LessOrEqual(placed.yMax,bounds.yMax);accepted.Add(placed);}Assert.Greater(accepted.Count,1);
        }
        [Test] public void ThinSnowIsOpaqueAtTheSurfaceAndDisappearsWhenCollected(){
            var v=new VolumeWorld(new ThermalRules(),true);int id=VolumeWorld.Id(100,3,45);v.Set(id,new FrozenMass(.98f,.02f),false);var point=VolumeWorld.Center(id);point.y=3.99f;
            Assert.Greater(v.SurfaceSnowCoverage(point,Vector3.up),.9f);Assert.AreEqual(0,v.SurfaceSnowCoverage(new Vector3(point.x,2,point.z),Vector3.left));v.ExtractCell(id,100,5,null,true);Assert.AreEqual(.98f,v.Get(id).ice,.000001);Assert.AreEqual(0,v.SurfaceSnowCoverage(point,Vector3.up));
        }
        [Test] public void CoveredOriginalMountainSamplesDoNotAlternateToBareIce(){
            var v=new VolumeWorld();int samples=0,missing=0;string missingPoints="";
            for(float z=32.25f;z<76;z+=2.7f)for(float x=30.25f;x<76;x+=2.7f){float depth=IceLandscape.InitialDepth(x,z);if(depth<2||depth>69)continue;float height=IceLandscape.Bedrock(x,z)+depth;float dx=IceLandscape.InitialDepth(x+.25f,z)-IceLandscape.InitialDepth(x-.25f,z),dz=IceLandscape.InitialDepth(x,z+.25f)-IceLandscape.InitialDepth(x,z-.25f);var normal=new Vector3(-dx*2,1,-dz*2).normalized;if(v.SurfaceSnowCoverage(new Vector3(x,height,z),normal)<.16f){missing++;missingPoints+=" "+new Vector3(x,height,z)+" normal="+normal;}samples++;}
            Assert.Greater(samples,100);Assert.AreEqual(0,missing,"Unremoved snow must remain a continuous cover on the original mountain:"+missingPoints);
        }
        [Test] public void VacuumWithoutWallContactCannotHoldASidewaysPoseAboveBareGround(){
            var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);var a=g.Automation.State;g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,.16f,p.z);firm=true;return true;};
            var m=new MachineState{id=1,kind=MachineKind.Vacuum,packed=false,on=false,climbing=true,surfaceNormal=Vector3.forward,position=new Vector3(0,1,40),battery=.3f,cargo=1};a.machines.Add(m);a.nextId=2;
            for(int i=0;i<20;i++)g.Automation.Tick(.1f);Assert.IsFalse(m.climbing);Assert.AreEqual(Vector3.up,m.surfaceNormal);Assert.AreEqual(.16f,m.position.y,.001f);Assert.AreEqual(1,m.cargo);Assert.AreEqual(.3f,m.battery);
        }
    }
}
