using System;
using UnityEngine;
namespace MeltAntarctica
{
    public enum FootSurface{Ice,Ground,Metal}
    public static class ExpeditionAudio
    {
        const int Rate=22050;
        public static FootSurface SurfaceAt(ExpeditionState state,Vector3 p)=>IceLandscape.CellAt(p.x,p.z)<0||IceLandscape.Thickness(state,p.x,p.z)>.04f?FootSurface.Ice:FootSurface.Ground;
        public static AudioClip Tool(int index)
        {
            int count=Rate*2;var data=new float[count];var rng=new System.Random(2087+index*123);float low=0,previous=0;
            for(int i=0;i<count;i++) {
                float t=i/(float)Rate,n=(float)rng.NextDouble()*2-1;low=Mathf.Lerp(low,n,index==4?.055f:.18f);float high=n-previous;previous=n;float s;
                switch(index){
                    case 0:s=.17f*Mathf.Sin(t*310*Mathf.PI*2)+.07f*Mathf.Sin(t*930*Mathf.PI*2)+high*.18f;break;
                    case 1:s=.16f*Mathf.Sin(t*165*Mathf.PI*2)+.04f*Mathf.Sin(t*660*Mathf.PI*2)+low*.8f+n*.1f;break;
                    case 2:s=(.18f*Mathf.Sin(t*98*Mathf.PI*2)+low*.9f)*(.8f+.2f*Mathf.Sin(t*24*Mathf.PI*2));break;
                    case 3:s=.13f*Mathf.Sin(t*240*Mathf.PI*2)+.08f*Mathf.Sin(t*480*Mathf.PI*2)+n*.09f+low*.25f;break;
                    default:s=low*1.5f+n*.13f+.12f*Mathf.Sin(t*44*Mathf.PI*2);if(Math.Abs(n)>.996f)s+=n*.3f;break;
                }
                data[i]=s*Mathf.Min(1,Mathf.Min(i/160f,(count-1-i)/160f));
            }
            var clip=AudioClip.Create("Original tool "+index,count,1,Rate,false);clip.SetData(data,0);return clip;
        }
        public static AudioClip Step(FootSurface surface,int variant)
        {
            float duration=surface==FootSurface.Ice?.42f:surface==FootSurface.Metal?.35f:.28f;var data=new float[(int)(Rate*duration)];var rng=new System.Random(140+(int)surface*71+variant*19);float low=0,soft=0;
            for(int i=0;i<data.Length;i++) {
                float t=i/(float)Rate,n=(float)rng.NextDouble()*2-1;low=Mathf.Lerp(low,n,.12f);float attack=Mathf.Clamp01(t/.006f),s;
                if(surface==FootSurface.Ice) {
                    // Two gentle compression/shuffle swells, without an impact tone or sharp onset.
                    soft=Mathf.Lerp(soft,low,.085f);
                    float press=Mathf.Exp(-Mathf.Pow((t-.095f-variant*.006f)/.067f,2));
                    float shuffle=Mathf.Exp(-Mathf.Pow((t-.22f)/.085f,2));
                    s=(soft*2.5f+low*.24f)*(.85f*press+.45f*shuffle);
                    attack=Mathf.SmoothStep(0,1,t/.04f)*Mathf.Clamp01((duration-t)/.06f);
                }
                else if(surface==FootSurface.Ground)s=low*.9f*Mathf.Exp(-t*15)+n*.1f*Mathf.Exp(-Mathf.Pow((t-.08f)*22,2));
                else {
                    float cushion=Mathf.Exp(-Mathf.Pow((t-.043f)/.033f,2));
                    float sole=Mathf.Exp(-Mathf.Pow((t-.11f)/.065f,2));
                    s=low*(.85f*cushion+.22f*sole)+Mathf.Sin(t*(78+variant*5)*Mathf.PI*2)*.075f*cushion;
                    attack=Mathf.SmoothStep(0,1,t/.018f);
                }
                data[i]=s*attack;
            }
            var clip=AudioClip.Create(surface+" step "+variant,data.Length,1,Rate,false);clip.SetData(data,0);return clip;
        }
    }
}
