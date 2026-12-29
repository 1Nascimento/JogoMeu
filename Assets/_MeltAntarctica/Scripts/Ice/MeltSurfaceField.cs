using System;
using UnityEngine;
namespace MeltAntarctica
{
    // Reconstruct edits with a radial, positive, compact kernel. Untouched landscape keeps its original
    // field; the cell masses, accounting, saves and multiplayer payload remain unchanged.
    public static class MeltSurfaceField
    {
        public static float Weight(float distanceSquared)
        {
            if(distanceSquared>=4)return 0;
            float t=1-Mathf.Sqrt(distanceSquared)*.5f;
            return t*t*t*t*(5-4*t);
        }
        public static float CubicPatch(ReadOnlySpan<float> data,float tx,float ty,float tz)
        {
            Span<float> rows=stackalloc float[4];Span<float> slices=stackalloc float[4];
            for(int z=0;z<4;z++){
                for(int y=0;y<4;y++){int b=z*16+y*4;rows[y]=VolumeWorld.Cubic(data[b],data[b+1],data[b+2],data[b+3],tx);}
                slices[z]=VolumeWorld.Cubic(rows[0],rows[1],rows[2],rows[3],ty);
            }
            return VolumeWorld.Cubic(slices[0],slices[1],slices[2],slices[3],tz);
        }
        // The mesher already has a dense snapshot. Read the same 4x4x4 patch in place,
        // rather than copying up to three patches onto the stack for every vertex.
        internal static float CubicPatch(float[] data,int origin,int sx,int sy,float tx,float ty,float tz)
        {
            Span<float> slices=stackalloc float[4];int plane=sx*sy;
            for(int z=0;z<4;z++){
                int b=origin+z*plane;
                float Row(int i)=>VolumeWorld.Cubic(data[i],data[i+1],data[i+2],data[i+3],tx);
                slices[z]=VolumeWorld.Cubic(Row(b),Row(b+sx),Row(b+2*sx),Row(b+3*sx),ty);
            }
            return VolumeWorld.Cubic(slices[0],slices[1],slices[2],slices[3],tz);
        }
        public static float Delta(ReadOnlySpan<float> data,float tx,float ty,float tz)
        {
            float sum=0,total=0;
            for(int z=0;z<4;z++)for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                float dx=x-1-tx,dy=y-1-ty,dz=z-1-tz,d=dx*dx+dy*dy+dz*dz;
                float w=Weight(d);sum+=data[z*16+y*4+x]*w;total+=w;
            }
            return sum/Mathf.Max(.00000001f,total);
        }
        internal static float Delta(float[] data,int origin,int sx,int sy,float tx,float ty,float tz)
        {
            Span<float> dx=stackalloc float[4],dy=stackalloc float[4],dz=stackalloc float[4];
            for(int i=0;i<4;i++){float x=i-1-tx,y=i-1-ty,z=i-1-tz;dx[i]=x*x;dy[i]=y*y;dz[i]=z*z;}
            float sum=0,total=0;int plane=sx*sy;
            for(int z=0;z<4;z++)for(int y=0;y<4;y++){
                if(dy[y]+dz[z]>=4)continue;int b=origin+z*plane+y*sx;
                for(int x=0;x<4;x++){float w=Weight(dx[x]+dy[y]+dz[z]);if(w<=0)continue;sum+=data[b+x]*w;total+=w;}
            }
            return sum/Mathf.Max(.00000001f,total);
        }
        struct KernelSample{public int x,y,z;public float weight;}
        static readonly KernelSample[][] halfWeights=CreateWeights(2), thirdWeights=CreateWeights(3);
        static KernelSample[][] CreateWeights(int detail){var result=new KernelSample[detail*detail*detail][];
            for(int phase=0;phase<result.Length;phase++){
                var a=new System.Collections.Generic.List<KernelSample>(32);float total=0;
                for(int z=0;z<4;z++)for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                    float dx=x-1-(phase%detail)/(float)detail,dy=y-1-((phase/detail)%detail)/(float)detail,dz=z-1-((phase/(detail*detail))%detail)/(float)detail;
                    float w=Weight(dx*dx+dy*dy+dz*dz);if(w<=0)continue;total+=w;a.Add(new KernelSample{x=x,y=y,z=z,weight=w});
                }
                var samples=a.ToArray();for(int i=0;i<samples.Length;i++)samples[i].weight/=total;result[phase]=samples;
            }return result;
        }
        public static int SupportCount(float[] data,int origin,int sx,int sy){int result=0;
            for(int z=0;z<4;z++)for(int y=0;y<4;y++)for(int x=0;x<4;x++)if(data[origin+(z*sy+y)*sx+x]>0)result++;return result;
        }
        public static float HalfDelta(float[] data,int origin,int sx,int sy,int phase)
            =>GridDelta(data,origin,sx,sy,phase,2);
        public static float GridDelta(float[] data,int origin,int sx,int sy,int phase,int detail)
        {
            var weights=(detail==3?thirdWeights:halfWeights)[phase];float result=0;int plane=sx*sy;
            foreach(var s in weights)result+=data[origin+s.z*plane+s.y*sx+s.x]*s.weight;
            return result;
        }
    }
    public sealed partial class VolumeWorld
    {
        public static float SurfaceBrushWeight(Vector3 offset,float reach)
        {
            float result=0,inv=1/(reach*reach);
            // Integrate eight subcell points rather than stamping heat at the 1 m cell centres.
            for(int z=-1;z<=1;z+=2)for(int y=-1;y<=1;y+=2)for(int x=-1;x<=1;x+=2){
                var p=offset+new Vector3(x*.25f,y*.25f,z*.25f);float f=Mathf.Max(0,1-p.sqrMagnitude*inv);result+=f*f;
            }return result*.125f;
        }
        public float ReferenceDensity(int id)
        {
            if(id<0||id>=Count||emptyFixture)return 0;int y=id/(NX*NZ),column=id%(NX*NZ);
            return Mathf.Clamp01(.5f+(tops[column]-(y+.5f))/16f);
        }
        float SampleTerrainDensity(Vector3 p)
        {
            float fx=p.x-IceLandscape.MinX-.5f,fy=p.y-.5f,fz=p.z-IceLandscape.Front-.5f;
            int x=Mathf.FloorToInt(fx),y=Mathf.FloorToInt(fy),z=Mathf.FloorToInt(fz);
            float tx=fx-x,ty=fy-y,tz=fz-z;
            Span<float> reference=stackalloc float[64];Span<float> delta=stackalloc float[64];Span<float> actual=stackalloc float[64];bool changed=false;int support=0;
            for(int k=0;k<4;k++)for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                int n=k*16+j*4+i,gx=x+i-1,gy=y+j-1,gz=z+k-1;
                // Match the mesher: rock continues below row zero.
                if(gy<0&&Valid(gx,0,gz))gy=0;
                if(!Valid(gx,gy,gz)){reference[n]=delta[n]=actual[n]=0;continue;}
                int id=Id(gx,gy,gz);var mass=Get(id);if(mass.Total>.000001f)support++;float r=ReferenceDensity(id);reference[n]=r;delta[n]=(!emptyFixture&&!edited[id])?0:NodeDensity(id,mass)-r;actual[n]=r+delta[n];changed|=Mathf.Abs(delta[n])>.0000001f;
            }
            float original=MeltSurfaceField.CubicPatch(reference,tx,ty,tz);
            if(!changed)return original;float filtered=original+MeltSurfaceField.Delta(delta,tx,ty,tz);
            return Mathf.Clamp01(support<6?Mathf.Max(MeltSurfaceField.CubicPatch(actual,tx,ty,tz),filtered):filtered);
        }
    }
}
