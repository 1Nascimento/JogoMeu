using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class TerrainCollapseTests
    {
        static double Mass(VolumeWorld v){double total=0;foreach(var e in v.edits)total+=e.Value.Total;return total;}
        [Test] public void LargeUndercutMassSettlesOnTheGridWithoutLosingMaterial()
        {
            var v=new VolumeWorld(new ThermalRules(),true);
            for(int z=20;z<=22;z++)for(int x=20;x<=22;x++)for(int y=0;y<=1;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            for(int z=14;z<28;z++)for(int x=14;x<28;x++){for(int y=2;y<=9;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(x,10,z),new FrozenMass(0,1),false);}
            double before=Mass(v);
            for(int z=20;z<=22;z++)for(int x=20;x<=22;x++)v.Set(VolumeWorld.Id(x,1,z),default);
            double removed=before-Mass(v);
            for(int i=0;i<60;i++)v.ProcessSupport();
            Assert.AreEqual(0,v.fragments.Count,"A large mass must not become overlapping physics bodies");
            Assert.AreEqual(1,v.lastSettledDrop);Assert.AreEqual(14*14*9,v.lastSettledCells);
            Assert.AreEqual(before-removed,Mass(v),.001,"Settling only moves material");
            Assert.AreEqual(1,v.Get(14,1,14).ice,1e-5);Assert.AreEqual(1,v.Get(14,8,14).ice,1e-5);Assert.AreEqual(0,v.Get(14,9,14).ice,1e-5);
            Assert.AreEqual(1,v.Get(27,9,27).snow,1e-5,"Snow cap travels with its core");Assert.AreEqual(0,v.Get(27,10,27).Total,1e-5);
            for(int i=0;i<60;i++)v.ProcessSupport();
            Assert.AreEqual(1,v.Get(14,1,14).ice,1e-5,"Settled mass is supported and stays put");Assert.AreEqual(0,v.fragments.Count);
        }
        [Test] public void MaterialSettledIntoInitialAirIsRenderedSolid()
        {
            var v=new VolumeWorld();int x=161,z=80,top=0;for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Initial(VolumeWorld.Id(x,y,z)).Total>0){top=y;break;}
            int air=VolumeWorld.Id(x,top+2,z);Assert.AreEqual(0,v.Initial(air).Total);Assert.Less(v.NodeDensity(air),.5f);
            v.Set(air,new FrozenMass(1,0),false);Assert.GreaterOrEqual(v.NodeDensity(air),.5f);
        }
        [Test] public void SmallDetachedPiecesStillFallAsBodies()
        {
            var v=new VolumeWorld(new ThermalRules(),true);for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,8),new FrozenMass(1,0),false);for(int x=9;x<=14;x++)v.Set(VolumeWorld.Id(x,3,8),new FrozenMass(1,0),false);
            v.Set(VolumeWorld.Id(8,3,8),default);for(int i=0;i<20;i++)v.ProcessSupport();Assert.AreEqual(1,v.fragments.Count);Assert.AreEqual(0,v.lastSettledCells);
        }
    }
}
