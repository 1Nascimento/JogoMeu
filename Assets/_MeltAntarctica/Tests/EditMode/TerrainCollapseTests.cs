using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class TerrainCollapseTests
    {
        static double Mass(VolumeWorld v){double total=0;foreach(var e in v.edits)total+=e.Value.Total;return total;}
        [Test] public void LargeUndercutMassSettlesOnTheGridWithoutLosingMaterial()
        {
            var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};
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
            var v=new VolumeWorld{structuralCollapse=true};int x=161,z=80,top=0;for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Initial(VolumeWorld.Id(x,y,z)).Total>0){top=y;break;}
            int air=VolumeWorld.Id(x,top+2,z);Assert.AreEqual(0,v.Initial(air).Total);Assert.Less(v.NodeDensity(air),.5f);
            v.Set(air,new FrozenMass(1,0),false);Assert.GreaterOrEqual(v.NodeDensity(air),.5f);
        }
        [Test] public void SmallDetachedPiecesStillFallAsBodies()
        {
            var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,8),new FrozenMass(1,0),false);for(int x=9;x<=14;x++)v.Set(VolumeWorld.Id(x,3,8),new FrozenMass(1,0),false);
            v.Set(VolumeWorld.Id(8,3,8),default);for(int i=0;i<20;i++)v.ProcessSupport();Assert.AreEqual(1,v.fragments.Count);Assert.AreEqual(0,v.lastSettledCells);
        }
        [Test] public void RestingFragmentReturnsToTheGridWithAllItsMass()
        {
            var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,8),new FrozenMass(1,0),false);for(int x=9;x<=14;x++)v.Set(VolumeWorld.Id(x,3,8),new FrozenMass(.6f,.4f),false);
            v.Set(VolumeWorld.Id(8,3,8),default);for(int i=0;i<20;i++)v.ProcessSupport();var f=v.fragments[0];double before=Mass(v)+6;
            // The piece fell three cells and came to rest on the floor, one cell of it overlapping the pillar.
            f.position+=new Vector3(-1,-3,0);double written=v.Embed(f);
            Assert.AreEqual(0,v.fragments.Count);Assert.AreEqual(6,written,1e-4);Assert.AreEqual(before,Mass(v),1e-4,"No mass is created or lost");
            foreach(var e in v.edits)Assert.LessOrEqual(e.Value.Total,1.0001f,"Overlap rises instead of overfilling a cell");
            Assert.Greater(v.Get(9,0,8).Total,0);for(int i=0;i<20;i++)v.ProcessSupport();Assert.AreEqual(0,v.fragments.Count,"Embedded debris rests on the floor");
        }
        [Test] public void SupportChecksPauseAtTheFragmentCapInsteadOfRepeating()
        {
            var rules=new ThermalRules{maxFragments=1};var v=new VolumeWorld(rules,true){structuralCollapse=true};
            for(int k=0;k<2;k++){int z=8+k*6;for(int y=0;y<=3;y++)v.Set(VolumeWorld.Id(8,y,z),new FrozenMass(1,0),false);for(int x=9;x<=12;x++)v.Set(VolumeWorld.Id(x,3,z),new FrozenMass(1,0),false);v.Set(VolumeWorld.Id(8,3,z),default);}
            for(int i=0;i<20;i++)v.ProcessSupport();Assert.AreEqual(1,v.fragments.Count);Assert.Greater(v.PendingSupport,0,"The second piece waits");
            v.Embed(v.fragments[0]);for(int i=0;i<20;i++)v.ProcessSupport();Assert.AreEqual(1,v.fragments.Count,"Freed capacity lets the waiting piece detach");
        }
    }
}
