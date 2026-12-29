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
        // The hair dryer on the thin snow of the base yard: the hole must open round and shallow-walled, not as a
        // square with straight walls (the field around the surface was so flat that any melt jumped to the next node).
        [Test] public void SmallBeamOpensARoundHoleInThinSnow()
        {
            var v=new VolumeWorld(new ThermalRules());int sx=-1,sz=-1;
            for(int z=6;z<66&&sx<0;z+=2)for(int x=40;x<150;x+=2){int t=Top(v,x,z);if(t<0)continue;var m=v.Get(x,t,z);if(m.ice>0||m.snow<.5f)continue;bool flat=true;
                for(int dz=-4;dz<=4&&flat;dz++)for(int dx=-4;dx<=4;dx++){int u=Top(v,x+dx,z+dz);if(u!=t||v.Get(x+dx,t,z+dz).ice>0){flat=false;break;}}if(flat){sx=x;sz=z;break;}}
            Assert.Greater(sx,0,"No thin snow yard found");
            var c=VolumeWorld.Center(VolumeWorld.Id(sx,Top(v,sx,sz),sz))+Vector3.zero;// Measured on the surface the player sees, the one a player's beam stops on.
            float Seen(float x,float z)=>v.Trace(new Vector3(x,40,z),Vector3.down,60,out var hit,out _)?hit.y:0;float start=Seen(c.x,c.z);c.y=start;
            for(int i=0;i<400;i++){v.Heat(c+Vector3.up*3,Vector3.down,8,.65f,.06f,true);v.ProcessSupport();v.ProcessSnow(.02f);}
            float depth=start-Seen(c.x,c.z);
            // Where the rim crosses half the depth, in 16 directions: a square puts its corners much further out
            // than its sides. The wall width is how far the slope runs from 20% to 80% of the depth.
            float near=float.MaxValue,far=0,wall=0;
            for(int k=0;k<16;k++){float a=k*Mathf.PI/8;float r20=0,r50=0,r80=0;for(float r=0;r<4;r+=.02f){float d=start-Seen(c.x+Mathf.Cos(a)*r,c.z+Mathf.Sin(a)*r);if(r80==0&&d<depth*.8f)r80=r;if(r50==0&&d<depth*.5f)r50=r;if(d<depth*.2f){r20=r;break;}}
                near=Mathf.Min(near,r50);far=Mathf.Max(far,r50);wall+=(r20-r80)/16;}
            float worst=far-near;
            Debug.Log("MELT_ROUND site="+sx+","+sz+" depth="+depth.ToString("F2")+" rimSpread="+worst.ToString("F2")+" wallWidth="+wall.ToString("F2"));
            Assert.Greater(depth,.2f,"The dryer did not melt");
            Assert.Less(worst,.3f,"The hole is not round: its corners reach further than its sides, like a square");Assert.Greater(wall,.35f,"The hole has straight vertical walls");
        }
        // Thin snow lying on the lowest rock of the map: a partly melted sheet must still reach the ground. The
        // cells under the bottom row of the grid were read as air, so the snow was drawn as a slab with its own
        // underside a few tenths of a metre above the rock, floating with a shadow beneath it.
        [Test] public void ThinSnowOnTheLowestRockStaysOnTheGround()
        {
            var v=new VolumeWorld(new ThermalRules());int sx=-1,sz=-1;
            for(int z=6;z<66&&sx<0;z+=2)for(int x=40;x<150;x+=2){if(Top(v,x,z)!=0)continue;bool flat=true;
                for(int dz=-4;dz<=4&&flat;dz++)for(int dx=-4;dx<=4;dx++)if(Top(v,x+dx,z+dz)!=0){flat=false;break;}if(flat){sx=x;sz=z;break;}}
            Assert.Greater(sx,0,"No thin snow on the lowest rock found");
            var c=VolumeWorld.Center(VolumeWorld.Id(sx,0,sz));c.y=v.SurfaceHeight(c.x,c.z);
            for(int i=0;i<120;i++){v.Heat(c+Vector3.up*3,Vector3.down,8,.65f,.06f,true);v.ProcessSupport();v.ProcessSnow(.02f);}
            var start=new Vector3Int(sx-4,-1,sz-4);var mesh=VolumeMesher.Build(v,start,9,3,9);
            var vertices=mesh.vertices;var normals=mesh.normals;int floating=0;float worst=0;
            for(int i=0;i<vertices.Length;i++){var p=vertices[i];if(normals[i].y>-.3f)continue;
                float gap=p.y-IceLandscape.Bedrock(p.x,p.z);if(gap>.05f){floating++;worst=Mathf.Max(worst,gap);}}
            Debug.Log("THIN_FLOAT site="+sx+","+sz+" floating="+floating+" worstGap="+worst.ToString("F2"));
            Assert.AreEqual(0,floating,"Snow is drawn with an underside above the rock, floating ("+worst.ToString("F2")+" m)");
        }
        // What the player sees is what the beam hits: after a cavity is dug, a beam aimed at the drawn snow must stop
        // on it, not pass through snow whose cells were already melted and leave it standing.
        [Test] public void BeamStopsOnTheSnowThePlayerSees()
        {
            var v=new VolumeWorld(new ThermalRules());Assert.IsTrue(FlatSite(v,out int x,out int z),"No flat snowy site");
            int top=Top(v,x,z);var centre=VolumeWorld.Center(VolumeWorld.Id(x,top,z));centre.y=v.SurfaceHeight(centre.x,centre.z);
            var eye=centre+new Vector3(-6,2.2f,0);
            for(int i=0;i<500;i++){float t=i*.05f;var aim=centre+new Vector3(Mathf.Sin(t*.9f)*1.6f,-.4f,Mathf.Sin(t*1.3f)*2f);v.Heat(eye,(aim-eye).normalized,16,1.3f,.5f,true);v.ProcessSupport();v.ProcessSnow(.02f);}
            var start=new Vector3Int(x-7,Mathf.Max(-1,top-8),z-7);var mesh=VolumeMesher.Build(v,start,15,11,15);var vs=mesh.vertices;var tr=mesh.triangles;
            float MeshHit(Vector3 o,Vector3 d){float best=float.MaxValue;for(int i=0;i<tr.Length;i+=3){Vector3 a0=vs[tr[i]],e1=vs[tr[i+1]]-a0,e2=vs[tr[i+2]]-a0,pv=Vector3.Cross(d,e2);float det=Vector3.Dot(e1,pv);if(Mathf.Abs(det)<1e-7f)continue;float inv=1/det;var tv=o-a0;float u=Vector3.Dot(tv,pv)*inv;if(u<0||u>1)continue;var q=Vector3.Cross(tv,e1);float w=Vector3.Dot(d,q)*inv;if(w<0||u+w>1)continue;float dist=Vector3.Dot(e2,q)*inv;if(dist>0&&dist<best)best=dist;}return best;}
            int seen=0,missed=0;float worst=0;
            for(int k=-6;k<=6;k++)for(int j=-6;j<=6;j++){var aim=centre+new Vector3(j*.35f,-1,k*.35f);var d=(aim-eye).normalized;float m=MeshHit(eye,d);if(m>14)continue;seen++;
                bool hit=v.Trace(eye,d,16,out var at,out _);float gap=hit?Vector3.Distance(eye,at)-m:99;if(gap>.35f){missed++;worst=Mathf.Max(worst,gap);}}
            Debug.Log("SEEN_HIT site="+x+","+z+" seen="+seen+" missed="+missed+" worstGap="+worst.ToString("F2"));
            Assert.Greater(seen,50,"The cavity was not in view");
            Assert.LessOrEqual(missed,seen/20,"The beam went through snow the player sees ("+missed+" of "+seen+", worst "+worst.ToString("F2")+" m deeper)");
            UnityEngine.Object.DestroyImmediate(mesh);
        }
        // A thin layer the cells still hold, on the lowest rock, must melt under a beam. The smoothed field thins it
        // below the surface threshold; when the trace read that field the beam went through and Heat returned 0.
        [Test] public void BeamMeltsAThinFilmLeftOnTheLowestRock()
        {
            var v=new VolumeWorld(new ThermalRules());int sx=-1,sz=-1;
            for(int z=6;z<66&&sx<0;z+=2)for(int x=40;x<150;x+=2){if(Top(v,x,z)!=0)continue;bool flat=true;
                for(int dz=-4;dz<=4&&flat;dz++)for(int dx=-4;dx<=4;dx++)if(Top(v,x+dx,z+dz)!=0){flat=false;break;}if(flat){sx=x;sz=z;break;}}
            Assert.Greater(sx,0,"No thin snow on the lowest rock found");
            double film=0;for(int dz=-3;dz<=3;dz++)for(int dx=-3;dx<=3;dx++){int id=VolumeWorld.Id(sx+dx,0,sz+dz);v.Set(id,new FrozenMass(0,.6f),false);film+=.6f;}
            var c=VolumeWorld.Center(VolumeWorld.Id(sx,0,sz));Assert.GreaterOrEqual(v.NodeDensity(VolumeWorld.Id(sx,0,sz)),.5f,"The cells should still hold this layer");
            float removed=0;for(int i=0;i<200;i++){removed+=v.Heat(c+Vector3.up*3,Vector3.down,8,.65f,.06f,true);v.ProcessSupport();v.ProcessSnow(.02f);}
            Debug.Log("THIN_FILM site="+sx+","+sz+" removed="+removed.ToString("F3")+" centre="+v.Get(sx,0,sz).Total.ToString("F3"));
            Assert.Greater(removed,.1f,"The beam passed through the film without melting it");Assert.Less(v.Get(sx,0,sz).Total,.3f,"Most of the layer under the beam is gone");
        }
    }
}
