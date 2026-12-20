using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class IceStructureTests
    {
        static void Run(VolumeWorld v,int ticks=200){for(int i=0;i<ticks;i++){v.ProcessSupport();v.ProcessStructure();v.ProcessSnow(.1f);if(i>5&&v.PendingStructure==0&&v.PendingSupport==0&&v.SnowAwake==0)break;}}
        static double GridIce(VolumeWorld v){double t=0;foreach(var e in v.edits)t+=e.Value.ice;return t;}
        static double FragmentIce(VolumeWorld v){double t=0;foreach(var f in v.fragments)foreach(var c in f.cells.Values)t+=c.ice;return t;}
        static void Fill(VolumeWorld v,int x0,int x1,int y0,int y1,int z0,int z1,FrozenMass m){for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)v.Set(VolumeWorld.Id(x,y,z),m,false);}
        static VolumeWorld Bridge(){var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};var ice=new FrozenMass(1,0);Fill(v,40,42,0,4,81,82,ice);Fill(v,40,42,0,4,97,98,ice);Fill(v,40,42,5,6,81,98,ice);Fill(v,40,42,7,7,81,98,new FrozenMass(0,1));return v;}

        [Test] public void BridgeWithinReachStands()
        {
            var v=Bridge();v.Set(VolumeWorld.Id(41,7,89),default);Run(v);
            Assert.AreEqual(0,v.fragments.Count,"A 14 m span between two pillars holds");Assert.AreEqual(1,v.Get(41,5,90).ice,1e-6);
        }
        [Test] public void LosingAPillarBreaksOffTheOverhangAndItStaysMeltable()
        {
            var v=Bridge();double before=GridIce(v);for(int y=0;y<=4;y++)for(int z=97;z<=98;z++)for(int x=40;x<=42;x++)v.Set(VolumeWorld.Id(x,y,z),default);double removed=30;
            Run(v);
            Assert.Greater(v.fragments.Count,0,"The unsupported end broke off as a falling block");
            Assert.AreEqual(1,v.Get(41,5,90).ice,1e-6,"Ice within 8 m of the remaining pillar stays");Assert.AreEqual(0,v.Get(41,5,96).Total,1e-6,"Ice beyond reach is gone from the bridge");
            Assert.AreEqual(before-removed,GridIce(v)+FragmentIce(v),1e-3,"No ice is lost when it breaks");
            var f=v.fragments[0];int cell=-1;foreach(var c in f.cells)if(c.Value.ice>0){cell=c.Key;break;}
            float melted=v.MeltCell(cell,1000,f);Assert.Greater(melted,0,"Falling ice can still be melted");
            float back=v.Embed(f);Assert.Greater(back,0);Assert.Greater(GridIce(v),before-removed-60,"Landed ice returns to the terrain to be cleaned");
        }
        [Test] public void InNormalPlayALostPillarDropsTheOverhangThroughTheGridWithoutRigidSlabs()
        {
            var v=new VolumeWorld(new ThermalRules(),true);var ice=new FrozenMass(1,0);Fill(v,40,42,0,4,81,82,ice);Fill(v,40,42,0,4,97,98,ice);Fill(v,40,42,5,6,81,98,ice);
            double before=GridIce(v);for(int y=0;y<=4;y++)for(int z=97;z<=98;z++)for(int x=40;x<=42;x++)v.Set(VolumeWorld.Id(x,y,z),default);double removed=30;
            for(int i=0;i<600;i++){v.ProcessSupport();v.ProcessStructure();v.ProcessSnow(.1f);if(i>5&&v.PendingStructure==0&&v.PendingSupport==0&&v.SnowAwake==0&&v.FallingMasses==0)break;}
            Assert.AreEqual(0,v.fragments.Count,"Normal play never spawns rigid slabs");
            Assert.AreEqual(1,v.Get(41,5,90).ice,1e-6,"Ice within 8 m of the remaining pillar stays");
            Assert.AreEqual(0,v.Get(41,5,96).Total,1e-6,"The unsupported end left the bridge");
            Assert.Greater(v.Get(41,0,96).Total,0,"It fell to the ground below and became terrain");
            Assert.AreEqual(before-removed,GridIce(v),1e-3,"No ice is lost when it falls");
        }
        [Test] public void WideTunnelRoofCavesInButANarrowOneHolds()
        {
            var v=new VolumeWorld(new ThermalRules(),true){structuralCollapse=true};Fill(v,10,49,0,11,82,121,new FrozenMass(1,0));
            for(int z=82;z<=121;z++)for(int y=1;y<=5;y++)for(int x=13;x<=18;x++)v.Set(VolumeWorld.Id(x,y,z),default);
            Run(v,400);Assert.AreEqual(0,v.fragments.Count,"A 6 m tunnel keeps its roof");Assert.AreEqual(1,v.Get(15,6,102).ice,1e-6);
            for(int z=82;z<=121;z++)for(int y=1;y<=5;y++)for(int x=22;x<=45;x++)v.Set(VolumeWorld.Id(x,y,z),default);
            Run(v,800);Assert.AreEqual(0,v.Get(33,6,102).Total,1e-6,"The middle of a 24 m wide roof came down");Assert.AreEqual(1,v.Get(23,6,102).ice,1e-6,"Roof next to the wall stays");
        }
    }
}
