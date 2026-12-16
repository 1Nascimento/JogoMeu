using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class DomainTests
    {
        static Vector3 Target=new Vector3(0,0,12);
        static void Aim(Expedition g,Worker w,Vector3 p,float above=2){w.position=new Vector3(p.x,IceLandscape.Height(g.state,p.x,p.z)+above,p.z);w.pitch=85;}
        static int Changed(float[] values){int n=0;foreach(float f in values)if(f<1)n++;return n;}
        [Test] public void ToolsHaveDistinctIncreasingRangeAndRadius()
        {
            var tools=EquipmentCatalog.Defaults();Assert.AreEqual(5,tools.Length);
            for(int i=1;i<5;i++){Assert.Greater(tools[i].range,tools[i-1].range);Assert.Greater(tools[i].radius,tools[i-1].radius);Assert.Greater(tools[i].power,tools[i-1].power);}
        }
        [Test] public void BrushChangesOnlyPointsInsideCircularFootprint()
        {
            var g=new Expedition();var w=g.AddPlayer(0);float radius=.65f;g.ApplyHeat(w,Target,g.tools[0],.1f,radius);int affected=0;
            for(int i=0;i<g.state.surface.Length;i++)if(g.state.surface[i]<1){affected++;var p=IceLandscape.FineCenter(i);Assert.Less(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(Target.x,Target.z)),radius);}
            Assert.Greater(affected,0);Assert.Less(affected,30);Assert.AreEqual(0,w.money);
        }
        [Test] public void LargerEquipmentCleansLargerCircularArea()
        {
            var small=new Expedition();var large=new Expedition();var a=small.AddPlayer(0);var b=large.AddPlayer(0);
            small.ApplyHeat(a,Target,small.tools[0],.1f,small.tools[0].radius);large.ApplyHeat(b,Target,large.tools[4],.1f,large.tools[4].radius);
            Assert.Greater(Changed(large.state.surface),Changed(small.state.surface)*8);
        }
        [Test] public void ShortToolCannotReachSurfaceThatLongToolCan()
        {
            var g=new Expedition();var w=g.AddPlayer(0);Aim(g,w,Target,5.5f);w.heating=true;g.Tick(.1f);Assert.AreEqual(0,Changed(g.state.surface));
            w.tool=1;w.owned=3;g.Tick(.1f);Assert.Greater(Changed(g.state.surface),0);Assert.AreEqual(0,w.money);
        }
        [Test] public void RepeatedHeatDoesNotPayOrCreditClearedAreaTwice()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var fast=new ToolSpec("fixture","fixture",0,10000000,10,1,1);
            g.ApplyHeat(w,Target,fast,.1f,1);double area=w.cleanedArea;Assert.Greater(area,0);Assert.AreEqual(0,w.money);
            g.ApplyHeat(w,Target,fast,.1f,1);Assert.AreEqual(area,w.cleanedArea);Assert.AreEqual(0,w.money);
        }
        [Test] public void ReportsPayOnlyInsideCommandAndNeverDuplicate()
        {
            var g=new Expedition();var w=g.AddPlayer(0);g.ApplyHeat(w,Target,new ToolSpec("fixture","fixture",0,10000000,10,1,1),.1f,1);
            double area=w.cleanedArea;int expected=(int)Math.Floor(area*CentralLayout.PayPerSquareMeter);
            w.position=new Vector3(0,1,12);Assert.IsFalse(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(0,w.money);
            w.position=CentralLayout.Position(CentralStation.Reports);Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(expected,w.money);Assert.AreEqual(area,w.reportedArea);
            Assert.IsFalse(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(expected,w.money);
        }
        [Test] public void ServicesRejectOutsideOrWrongDesk()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.money=10000;w.cargo=100;w.cleanedArea=1;
            w.position=new Vector3(-14.2f,1.25f,-19);Assert.IsFalse(g.Apply(0,new Command{kind="buy",value=1}));
            w.position=CentralLayout.Position(CentralStation.Progress);Assert.IsFalse(g.Apply(0,new Command{kind="buy",value=1}));Assert.IsFalse(g.Apply(0,new Command{kind="report"}));Assert.IsFalse(g.Apply(0,new Command{kind="sell"}));
            w.position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="buy",value=1}));Assert.IsFalse(g.Apply(0,new Command{kind="upgrade",value=0}));
            w.position=CentralLayout.Position(CentralStation.Upgrades);Assert.IsTrue(g.Apply(0,new Command{kind="upgrade",value=0}));
        }
        [Test] public void ClearedGroundDoesNotConsumeEnergy()
        {
            var g=new Expedition();var w=g.AddPlayer(0);g.ApplyHeat(w,Target,new ToolSpec("fixture","fixture",0,10000000,10,4,1),.1f,4);double area=w.cleanedArea;Aim(g,w,Target);w.energy=55;w.heating=true;
            g.Tick(.1f);Assert.AreEqual(55,w.energy);Assert.AreEqual(area,w.cleanedArea);Assert.IsFalse(IceLandscape.MeltableAt(g.state,Target.x,Target.z));
        }
        [Test] public void CompressedSurfacePreservesZerosAndRejectsCorruption()
        {
            var s=Expedition.Create();s.surface[10]=0;s.surface[20]=.31415f;string encoded=SurfaceCodec.Encode(s.surface);var decoded=SurfaceCodec.Decode(encoded);
            Assert.AreEqual(0,decoded[10]);Assert.AreEqual(s.surface[20],decoded[20],1f/65535);Assert.Throws<InvalidDataException>(()=>SurfaceCodec.Decode("broken"));
        }
        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void OlderSaveMigratesToFineSurfaceAndCentral(int version)
        {
            var old=Expedition.Create(version);old.players=new[]{new Worker{id=0,money=1234,owned=3,tool=1}};foreach(var c in old.ice)c.remaining=c.region==0?0:.8f;
            var current=SaveStore.Migrate(old);SaveStore.Validate(current);Assert.AreEqual(4,current.version);Assert.AreEqual(1234,current.players[0].money);Assert.IsTrue(CentralLayout.Contains(current.players[0].position));
            for(int i=0;i<current.surface.Length;i++)if(IceLandscape.ParentCell(i)<IceLandscape.Columns*IceLandscape.CoastRows)Assert.AreEqual(0,current.surface[i]);
            Assert.AreEqual(0,current.players[0].ReportValue);
        }
        [Test] public void FinancialCountersAndSurfaceSurviveSave()
        {
            var g=new Expedition();var w=g.AddPlayer(0);g.ApplyHeat(w,Target,new ToolSpec("fixture","fixture",0,10000000,10,1,1),.1f,1);
            string folder=Path.Combine(Path.GetTempPath(),"MeltAntarcticaTests");Directory.CreateDirectory(folder);string path=Path.Combine(folder,Guid.NewGuid()+".json");
            SaveStore.Write(path,g.state);var restored=SaveStore.Read(path);Assert.AreEqual(w.cleanedArea,restored.players[0].cleanedArea);Assert.AreEqual(0,IceLandscape.Fraction(restored.surface,0,12));
            File.Delete(path);
        }
        [Test] public void IceGroundAndCentralStepsHaveDifferentWaveforms()
        {
            var a=ExpeditionAudio.Step(FootSurface.Ice,0);var b=ExpeditionAudio.Step(FootSurface.Ground,0);var c=ExpeditionAudio.Step(FootSurface.Metal,0);var x=new float[512];var y=new float[512];var z=new float[512];a.GetData(x,0);b.GetData(y,0);c.GetData(z,0);
            double ab=0,ac=0;for(int i=0;i<512;i++){ab+=Math.Abs(x[i]-y[i]);ac+=Math.Abs(x[i]-z[i]);}Assert.Greater(ab,1);Assert.Greater(ac,1);UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);UnityEngine.Object.DestroyImmediate(c);
        }
        [Test] public void FiveToolMotorsAreDifferent()
        {
            var previous=new float[512];for(int tool=0;tool<5;tool++){var clip=ExpeditionAudio.Tool(tool);var samples=new float[512];clip.GetData(samples,0);if(tool>0){double delta=0;for(int i=0;i<512;i++)delta+=Math.Abs(samples[i]-previous[i]);Assert.Greater(delta,1);}previous=samples;UnityEngine.Object.DestroyImmediate(clip);}
        }
        [Test] public void NaNAndUnownedToolsRemainRejected()
        {
            var g=new Expedition();var w=g.AddPlayer(0);Assert.IsFalse(g.Apply(0,new Command{kind="input",position=new Vector3(float.NaN,1,0)}));Assert.IsFalse(g.Apply(0,new Command{kind="equip",value=4}));
        }
        [Test] public void FineInterpolationIsContinuousAcrossSampleBoundaries()
        {
            var s=Expedition.Create();for(int z=40;z<55;z++)for(int x=245;x<265;x++)s.surface[z*512+x]=(x+z)%3==0?0:.7f;
            float boundary=IceLandscape.FineCenter(47*512+255).x;
            for(float z=11;z<13;z+=.1f)Assert.Less(Mathf.Abs(IceLandscape.Fraction(s.surface,boundary-.00001f,z)-IceLandscape.Fraction(s.surface,boundary+.00001f,z)),.001f);
        }
    }
}
