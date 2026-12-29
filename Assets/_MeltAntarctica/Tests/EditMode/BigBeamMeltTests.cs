using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class BigBeamMeltTests
    {
        // The flying saucer, the thermal car and the dryer melting a big ice mountain together, with fixed steps.
        // Speed-ups of the beams and the heat brush must leave the melted shape exactly as it was: this is the
        // fingerprint of the cells around the mountain from before they were made.
        [Test] public void BigBeamsMeltExactlyAsBefore()
        {
            var v=new VolumeWorld(new ThermalRules());
            int Top(int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
            int bx=-1,bz=-1,best=0;for(int z=112;z<VolumeWorld.NZ-12;z+=3)for(int x=16;x<176;x+=3){if(x>=50&&x<=150&&z<=112)continue;int t=Top(x,z);if(t>best){best=t;bx=x;bz=z;}}
            var top=VolumeWorld.Center(VolumeWorld.Id(bx,best,bz));var m=new MachineState{position=top+Vector3.up*14};int low=Top(bx-8,bz);var stand=VolumeWorld.Center(VolumeWorld.Id(bx-9,Mathf.Max(0,low),bz))+Vector3.up*1.5f;
            const float dt=1f/30;double removed=0;var sw=System.Diagnostics.Stopwatch.StartNew();
            for(int f=0;f<150;f++){
                m.position=top+Vector3.up*14+new Vector3(Mathf.Sin(f*.02f)*4,0,Mathf.Cos(f*.017f)*3);float power=3600*dt;
                removed+=v.Heat(AutomationEngine.SaucerEmitter(m),Vector3.down,AutomationEngine.SaucerBeamRange,6.5f,power*.4f,true,null,null,false);
                for(int i=0;i<6;i++)removed+=v.Heat(AutomationEngine.SaucerLens(m,i),AutomationEngine.SaucerLensDirection(m,i),AutomationEngine.SaucerBeamRange,6.5f*.6f,power*.1f,true,null,null,false);
                float yaw=Mathf.Sin(f*.03f)*20;var aim=(Quaternion.Euler(0,yaw,0)*(top-Vector3.up*4-stand)).normalized;
                for(int i=0;i<3;i++){var side=Quaternion.LookRotation(aim)*new Vector3((i-1)*.6f,0,0);removed+=v.Heat(stand+side,aim,40,4.2f,260*dt/3,true,null,null,false);}
                // The player's dryer too, which also reads the drawn surface.
                removed+=v.Heat(stand+Vector3.up,(top-stand).normalized,10,1.2f,dt*20,true);
                v.ProcessSupport();v.ProcessStructure();v.ProcessSnow(dt);}
            long hash=17;double mass=0;for(int z=bz-30;z<=bz+30;z++)for(int y=0;y<VolumeWorld.NY;y++)for(int x=bx-30;x<=bx+30;x++){if(!VolumeWorld.Valid(x,y,z))continue;var c=v.Get(x,y,z);mass+=c.Total;hash=hash*31+(long)Mathf.Round(c.Total*100000)+(long)Mathf.Round(c.ice*700000);}
            Debug.Log("BIG_BEAM_HASH removed="+removed.ToString("F4")+" mass="+mass.ToString("F4")+" hash="+hash+" ms="+sw.ElapsedMilliseconds);
            Assert.AreEqual(4098312378648996513L,hash,"The melted shape changed");
        }
    }
}
