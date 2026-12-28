using UnityEngine;
namespace MeltAntarctica
{
    public enum FootSurface{Ice,Ground,Metal}
    public static class ExpeditionAudio
    {
        const int Rate=22050;
        public static FootSurface SurfaceAt(ExpeditionState state,Vector3 p)=>IceLandscape.CellAt(p.x,p.z)<0||IceLandscape.Thickness(state,p.x,p.z)>.04f?FootSurface.Ice:FootSurface.Ground;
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
