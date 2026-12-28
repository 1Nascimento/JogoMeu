using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class SnowPhysicsTests
    {
        static double Snow(VolumeWorld v){double t=0;foreach(var e in v.edits)t+=e.Value.snow;return t;}
        static double Ice(VolumeWorld v){double t=0;foreach(var e in v.edits)t+=e.Value.ice;return t;}
        static void Run(VolumeWorld v,int passes=400){for(int i=0;i<passes;i++){v.ProcessSupport();v.ProcessSnow(VolumeWorld.SnowStep);if(v.SnowAwake==0&&i>4)break;}}
        static float Column(VolumeWorld v,int x,int z){float h=0;for(int y=0;y<VolumeWorld.NY;y++)h+=v.Get(x,y,z).Total;return h;}

        [Test] public void SnowFallsWhenTheIceBeneathItIsRemoved()
        {
            var v=new VolumeWorld(new ThermalRules(),true);for(int z=91;z<=93;z++)for(int x=19;x<=21;x++){for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(x,4,z),new FrozenMass(0,1),false);}
            Run(v,10);Assert.AreEqual(9,Snow(v),1e-5);for(int z=91;z<=93;z++)for(int x=19;x<=21;x++)Assert.AreEqual(1,v.Get(x,4,z).snow,1e-5,"Snow on a flat ice platform stays put");double removed=v.removedByRegion[0];
            for(int y=3;y>=1;y--)v.Set(VolumeWorld.Id(20,y,92),default);Run(v);
            Assert.AreEqual(0,v.Get(20,4,92).Total,1e-5,"No floating snow");Assert.AreEqual(0,v.fragments.Count,"Snow never becomes a rigid body");
            Assert.AreEqual(9,Snow(v),1e-4,"All the snow is still there");Assert.AreEqual(1,v.Get(20,1,92).snow,1e-4,"It fills the shaft down to the remaining ice");Assert.AreEqual(1,v.Get(20,0,92).ice,1e-6);
            Assert.AreEqual(removed,v.removedByRegion[0],1e-9,"Falling snow is not counted as removed");
        }
        [Test] public void SnowSlidesOffSteepSidesAndPilesAtItsReposeAngle()
        {
            // Snow dumped from above (already loose) forms a cone.
            var v=new VolumeWorld(new ThermalRules(),true){snowSliding=true};for(int y=0;y<8;y++){v.Set(VolumeWorld.Id(40,y+12,112),new FrozenMass(0,1),false);v.WakeSnow(VolumeWorld.Id(40,y+12,112));}
            Run(v,2000);Assert.AreEqual(8,Snow(v),1e-3,"Sliding conserves snow");Assert.Less(Column(v,40,40),8f,"The tower spread out");
            for(int z=106;z<=118;z++)for(int x=34;x<=46;x++){float h=Column(v,x,z);foreach(var d in new[]{new Vector2Int(1,0),new Vector2Int(0,1)})Assert.LessOrEqual(Mathf.Abs(h-Column(v,x+d.x,z+d.y)),1.05f,"Pile steeper than 45 degrees at "+x+","+z);}
            Assert.AreEqual(0,v.SnowAwake,"The pile comes to rest");
        }
        [Test] public void SnowSlidingOffAnIceLedgeAccumulatesBelowAndStaysRemovable()
        {
            var v=new VolumeWorld(new ThermalRules(),true){snowSliding=true};
            for(int x=50;x<=53;x++)for(int y=0;y<6;y++)v.Set(VolumeWorld.Id(x,y,122),new FrozenMass(1,0),false);for(int x=50;x<=53;x++)v.Set(VolumeWorld.Id(x,6,122),new FrozenMass(0,1),false);
            for(int y=1;y<6;y++)v.Set(VolumeWorld.Id(53,y,122),default);Run(v,800);
            Assert.AreEqual(4,Snow(v),1e-3);float low=0;for(int x=40;x<=66;x++)for(int y=0;y<=2;y++)for(int z=112;z<=132;z++)low+=v.Get(x,y,z).snow;Assert.AreEqual(3,low,1e-3,"The undercut snow and the disturbed snow near the cut gathered at the foot");for(int x=51;x<=53;x++)Assert.AreEqual(0,v.Get(x,6,122).Total,1e-5,"Nothing left perched near the cut");Assert.AreEqual(1,v.Get(50,6,122).snow,1e-5,"A disturbance only reaches a few cells");Assert.AreEqual(0,v.Get(53,6,122).Total,1e-5);
            int target=-1;for(int x=40;x<=66&&target<0;x++)for(int y=0;y<=2&&target<0;y++)for(int z=112;z<=132&&target<0;z++)if(v.Get(x,y,z).snow>.05f)target=VolumeWorld.Id(x,y,z);Assert.GreaterOrEqual(target,0);float before=v.Get(target).snow;Assert.Greater(before,0);float melted=v.MeltCell(target,1000);Assert.AreEqual(before,melted,1e-4,"Fallen snow melts like any snow");Assert.Greater(v.removedByRegion[0],0);
        }
        [Test] public void DemoSnowLabStandsStillUntilUndercut()
        {
            var g=new Expedition();AutomationDemo.Prepare(g);var v=g.state.volume;SnowLab.Build(v);
            double LabSnow(){double t=0;for(int z=SnowLab.MinZ-6;z<=SnowLab.MaxZ+6;z++)for(int x=SnowLab.MinX-6;x<=SnowLab.MaxX+6;x++)for(int y=0;y<VolumeWorld.NY;y++)t+=v.Get(x,y,z).snow;return t;}
            int f=Mathf.CeilToInt(v.GroundHeight(38,89));double start=LabSnow();
            for(int i=0;i<300;i++){v.ProcessSupport();v.ProcessSnow(VolumeWorld.SnowStep);}
            Assert.AreEqual(1,v.Get(32,f+7,84).snow,1e-5,"Pillar cap rests");Assert.AreEqual(1,v.Get(38,f+7,85).snow,1e-5,"Ledge snow rests");Assert.AreEqual(start,LabSnow(),1e-3);
            // Melt away the ledge's overhang: its snow drops to the floor and is still there to clear.
            double removed=v.removedByRegion[0];for(int z=83;z<=87;z++)for(int x=37;x<=39;x++)v.MeltCell(VolumeWorld.Id(x,f+6,z),1000);double meltedIce=v.removedByRegion[0]-removed;
            for(int i=0;i<600;i++){v.ProcessSupport();v.ProcessSnow(VolumeWorld.SnowStep);}
            Assert.AreEqual(0,v.Get(38,f+7,85).Total,1e-5,"Snow does not float where the ledge was");double floor=0;for(int z=79;z<=91;z++)for(int x=33;x<=43;x++)for(int y=f;y<=f+2;y++)floor+=v.Get(x,y,z).snow;Assert.Greater(floor,11,"Most of it landed on the floor around the ledge");
            Assert.AreEqual(start,LabSnow(),1e-3,"Falling snow keeps its volume");Assert.AreEqual(15,meltedIce,1e-3);Assert.AreEqual(0,v.fragments.Count);
        }
        [Test] public void LargeSnowfallIsSpreadOverBoundedPasses()
        {
            var v=new VolumeWorld(new ThermalRules(),true);for(int z=132;z<162;z++)for(int x=60;x<90;x++)for(int y=10;y<16;y++){v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(0,1),false);v.WakeSnow(VolumeWorld.Id(x,y,z));}
            double worst=0;int passes=0;var sw=new System.Diagnostics.Stopwatch();
            for(;passes<4000&&v.SnowAwake>0;passes++){sw.Restart();v.SnowPass();worst=System.Math.Max(worst,sw.Elapsed.TotalMilliseconds);}
            Debug.Log("SNOW_STRESS cells=5400 passes="+passes+" worstPassMs="+worst.ToString("F2"));
            Assert.AreEqual(0,v.SnowAwake,"The avalanche settles");Assert.AreEqual(5400,Snow(v),.05,"No snow is lost");Assert.Less(worst,40,"Each pass stays within its cell budget");
            for(int z=132;z<162;z++)for(int x=60;x<90;x++)Assert.AreEqual(0,v.Get(x,15,z).Total,1e-5,"Nothing left hanging");
        }
        [Test] public void PlacedSnowRestsUntilSomethingNearbyIsRemoved()
        {
            var v=new VolumeWorld(new ThermalRules(),true);for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(70,y,142),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(70,4,142),new FrozenMass(0,1),false);v.Set(VolumeWorld.Id(71,4,142),new FrozenMass(0,1),false);
            Run(v,50);Assert.AreEqual(1,v.Get(71,4,142).snow,1e-5,"Untouched snow keeps the shape it was built with");
            v.MeltCell(VolumeWorld.Id(70,3,142),1000);Run(v);Assert.AreEqual(0,v.Get(71,4,142).Total,1e-5,"Once disturbed, unsupported snow comes down");Assert.AreEqual(2,Snow(v),1e-4);
        }
        [Test] public void AQuietWorldDoesNoSnowWork()
        {
            var v=new VolumeWorld(new ThermalRules());int revision=v.revision;v.ProcessSnow(1);Assert.AreEqual(0,v.SnowAwake);Assert.AreEqual(revision,v.revision);
            var ice=new VolumeWorld(new ThermalRules(),true);for(int y=0;y<3;y++)ice.Set(VolumeWorld.Id(9,y,81),new FrozenMass(.6f,.4f),false);Run(ice);Assert.AreEqual(.4f,ice.Get(9,2,81).snow,1e-5,"Snow bound in ice cells stays");
        }
    }
}
