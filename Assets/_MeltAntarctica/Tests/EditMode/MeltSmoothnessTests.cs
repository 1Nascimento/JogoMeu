using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    // A beam held on the terrain must lower the drawn surface a little at a time. Whole 1 m cells used to vanish
    // at once when half melted, so the surface dropped in steps of almost a metre: melting looked like blocks
    // disappearing instead of snow and ice wasting away.
    public class MeltSmoothnessTests
    {
        static int Top(VolumeWorld v,int x,int z){for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>.5f)return y;return -1;}
        static bool FlatSite(VolumeWorld v,out int fx,out int fz)
        {
            for(int z=112;z<VolumeWorld.NZ-8;z+=3)for(int x=16;x<176;x+=3){
                if(x>=50&&x<=150&&z<=40)continue;int t=Top(v,x,z);if(t<8)continue;bool flat=true;
                for(int dz=-5;dz<=5&&flat;dz++)for(int dx=-5;dx<=5;dx++)if(Mathf.Abs(Top(v,x+dx,z+dz)-t)>1){flat=false;break;}
                if(flat&&v.Get(x,t,z).snow>.3f&&v.Get(x,t-3,z).ice>.6f){fx=x;fz=z;return true;}
            }
            fx=fz=-1;return false;
        }
        static float Steps(VolumeWorld v,Vector3 centre,Vector3 beam,float depth,out float largest,out float total,out int steps,out float removed)
        {
            var offsets=new[]{Vector3.zero,new Vector3(.6f,0,0),new Vector3(-.6f,0,0),new Vector3(0,0,.6f),new Vector3(0,0,-.6f),new Vector3(.4f,0,.4f)};
            float[] last=new float[offsets.Length];for(int i=0;i<offsets.Length;i++)last[i]=v.SurfaceHeight(centre.x+offsets[i].x,centre.z+offsets[i].z);
            float start=last[0];largest=0;steps=0;removed=0;
            while(steps<6000&&start-last[0]<depth){
                steps++;removed+=v.Heat(centre-beam*6,beam,16,1.3f,.6f,true);v.ProcessSupport();v.ProcessSnow(.02f);
                for(int i=0;i<offsets.Length;i++){float h=v.SurfaceHeight(centre.x+offsets[i].x,centre.z+offsets[i].z);largest=Mathf.Max(largest,last[i]-h);last[i]=h;}
            }
            total=start-last[0];return largest;
        }
        [Test] public void HeldBeamLowersSnowAndIceGraduallyNotInBlocks()
        {
            var v=new VolumeWorld(new ThermalRules());Assert.IsTrue(FlatSite(v,out int x,out int z),"No flat snowy site");
            int top=Top(v,x,z);var centre=VolumeWorld.Center(VolumeWorld.Id(x,top,z));centre.y=v.SurfaceHeight(centre.x,centre.z);
            Steps(v,centre,Vector3.down,2.5f,out float largest,out float total,out int steps,out float removed);
            Debug.Log("MELT_SMOOTH site="+x+","+z+" depth="+total.ToString("F2")+" steps="+steps+" largestStep="+largest.ToString("F3")+" averageStep="+(total/Mathf.Max(1,steps)).ToString("F4")+" removedPerHeat="+(removed/(steps*.6f)).ToString("F4"));
            Assert.Greater(total,2f,"The beam did not dig");
            Assert.Less(largest,.2f,"The surface dropped in a block instead of melting gradually");
        }
    }
}
