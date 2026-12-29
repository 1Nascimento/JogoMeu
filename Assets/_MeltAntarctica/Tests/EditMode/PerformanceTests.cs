using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class PerformanceTests
    {
        [Test] public void FpsMeterUsesElapsedTimeAndCachesItsLabelBetweenRefreshes(){var meter=new FrameRateMeter();meter.Sample(.01);string first=meter.Text;Assert.IsFalse(meter.Sample(.01));Assert.AreSame(first,meter.Text);meter.Sample(.1);Assert.IsTrue(meter.Sample(.13));Assert.AreEqual(16,meter.Fps,.0001);Assert.AreEqual(62.5,meter.Milliseconds,.0001);string ready=meter.Text;meter.Sample(.01);Assert.AreSame(ready,meter.Text);Assert.IsFalse(meter.Sample(double.NaN));Assert.IsFalse(meter.Sample(double.PositiveInfinity));Assert.IsFalse(meter.Sample(0));meter.Reset();Assert.AreEqual(0,meter.Fps);}
        [Test] public void FpsPreferenceRoundTripsWithoutChangingTheFrameLimitOrQuality(){var old=JsonUtility.FromJson<PersonalSettings>("{\"fps\":60,\"quality\":2}");Assert.IsFalse(old.showFps);old.showFps=true;var loaded=JsonUtility.FromJson<PersonalSettings>(JsonUtility.ToJson(old));Assert.IsTrue(loaded.showFps);Assert.AreEqual(60,loaded.fps);Assert.AreEqual(2,loaded.quality);}
        static VolumeWorld Fixture(int mode){var v=new VolumeWorld(new ThermalRules(),true);for(int z=102;z<=106;z++)for(int x=90;x<=96;x++)for(int y=0;y<5;y++){if(mode==1&&x>91&&x<95&&y<3)continue;v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(y==4?.2f:1,y==4?.8f:0),false);}return v;}
        static string Signature(Mesh m){using(var s=new MemoryStream()){using(var w=new BinaryWriter(s,System.Text.Encoding.UTF8,true)){w.Write(m.vertexCount);foreach(var p in m.vertices){w.Write(p.x);w.Write(p.y);w.Write(p.z);}foreach(var p in m.normals){w.Write(p.x);w.Write(p.y);w.Write(p.z);}foreach(var c in m.colors){w.Write(c.r);w.Write(c.g);w.Write(c.b);w.Write(c.a);}var uv=new System.Collections.Generic.List<Vector3>();m.GetUVs(0,uv);foreach(var p in uv){w.Write(p.x);w.Write(p.y);w.Write(p.z);}foreach(int i in m.triangles)w.Write(i);}using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(s.ToArray())).Replace("-","").ToLowerInvariant();}}
        // Golden signatures were exported by Unity from the smooth mesher of d559325, as optimised in 975b1f9.
        [TestCase(0,"8acf837c484ee21e1085b0d63b0a5eec1c77c3e794989a6a0f7ad7fc447d3eef")]
        [TestCase(1,"55dda8aa9280000d3f6ff5661c999602225c3a46aca89d1b556cd3a5919aa38d")]
        [TestCase(2,"a720f2b52afce5d40a4802f7bcf5cbc10c01d580091dc0c671261a833def630c")]
        public void ReusedMeshingBuffersPreserveThePreviousTerrainExactly(int mode,string expected){var v=Fixture(mode);var start=new Vector3Int(88,-1,100);Func<int,FrozenMass> fetch=mode==2?v.Get:(Func<int,FrozenMass>)null;var offset=mode==2?new Vector3(3,1,4):Vector3.zero;var mesh=VolumeMesher.Build(v,start,12,8,10,fetch,offset);Assert.AreEqual(expected,Signature(mesh));var other=VolumeMesher.Build(Fixture(1),start,14,12,14);Assert.AreEqual(expected,Signature(mesh),"Scratch buffers must not modify an already uploaded mesh");var reused=VolumeMesher.Build(v,start,12,8,10,fetch,offset,mesh);Assert.AreSame(mesh,reused);Assert.AreEqual(expected,Signature(reused));UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(other);}
        [Test] public void DirectNavigationStillDetoursAroundAnObstacle(){var nav=new RobotNavigation();nav.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,0,p.z);firm=true;return true;};bool Clear(Vector3 a,Vector3 b,float radius,int id){float min=Mathf.Min(a.x,b.x),max=Mathf.Max(a.x,b.x);return !(min<=5.2f&&max>=4.8f&&Mathf.Min(Mathf.Abs(a.z),Mathf.Abs(b.z))<2);};nav.clear=Clear;var path=nav.Find(Vector3.zero,new Vector3(10,0,0),.5f,1);Assert.IsNotNull(path);Vector3 previous=Vector3.zero;foreach(var point in path){Assert.IsTrue(Clear(previous,point,.5f,1));Assert.AreEqual(0,point.y);previous=point;}Assert.AreEqual(new Vector3(10,0,0),previous);}
    }
}
