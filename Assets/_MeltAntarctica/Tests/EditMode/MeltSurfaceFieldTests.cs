using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests {
    public sealed class MeltSurfaceFieldTests {
        [Test] public void RadialKernelHasNoPreferredAxis(){foreach(float r in new[]{.1f,.3f,.7f,1.1f,1.6f}){
            float a=MeltSurfaceField.Weight(r*r);var p=new Vector3(r,0,0);var q=Quaternion.Euler(31,53,17)*p;
            Assert.AreEqual(a,MeltSurfaceField.Weight(q.sqrMagnitude),Mathf.Max(.00001f,a*.00001f));}}
        [Test] public void CachedHalfStepWeightsMatchContinuousField(){var values=new float[64];for(int i=0;i<64;i++)values[i]=Mathf.Sin(i*1.27f);
            for(int phase=0;phase<8;phase++)Assert.AreEqual(MeltSurfaceField.Delta(values,(phase&1)*.5f,((phase>>1)&1)*.5f,((phase>>2)&1)*.5f),MeltSurfaceField.HalfDelta(values,0,4,4,phase),.000001f);}
        [Test] public void ThirdStepCacheMatchesContinuousField(){var values=new float[64];for(int i=0;i<64;i++)values[i]=Mathf.Cos(i*.7f);
            for(int phase=0;phase<27;phase++)Assert.AreEqual(MeltSurfaceField.Delta(values,(phase%3)/3f,((phase/3)%3)/3f,(phase/9)/3f),MeltSurfaceField.GridDelta(values,0,4,4,phase,3),.000001f);}
        [Test] public void UniformMeltStaysUniform(){var values=new float[64];for(int i=0;i<64;i++)values[i]=-.3f;Assert.AreEqual(-.3f,MeltSurfaceField.Delta(values,.13f,.55f,.71f),.000001f);}
        [Test] public void PositiveKernelCannotInventDensityBeyondItsInputs(){var values=new float[64];for(int i=0;i<64;i++)values[i]=(i%3)*.3f-.4f;
            for(float t=.03f;t<1;t+=.07f)Assert.That(MeltSurfaceField.Delta(values,t,t*.6f,t*.8f),Is.InRange(-.4f,.2f));}
    }
}
