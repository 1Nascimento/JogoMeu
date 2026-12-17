using UnityEngine;
namespace MeltAntarctica
{
    public static class StationSounds
    {
        static AudioClip door,click,confirm,charge,latch;
        public static AudioClip Door=>door!=null?door:door=Make("Door drive - original",1,0);
        public static AudioClip Click=>click!=null?click:click=Make("Console tactile click - original",.055f,1);
        public static AudioClip Confirm=>confirm!=null?confirm:confirm=Make("Station confirmation - original",.24f,2);
        public static AudioClip Charge=>charge!=null?charge:charge=Make("Recharge contactor - original",.45f,3);
        public static AudioClip Latch=>latch!=null?latch:latch=Make("Equipment latch - original",.13f,4);
        static AudioClip Make(string name,float seconds,int type){
            const int rate=22050;var data=new float[(int)(rate*seconds)];var rng=new System.Random(714+type);float low=0;
            for(int i=0;i<data.Length;i++){float t=i/(float)rate,n=(float)rng.NextDouble()*2-1;low=Mathf.Lerp(low,n,.06f);float s;
                if(type==0)s=.16f*Mathf.Sin(2*Mathf.PI*76*t)+.04f*Mathf.Sin(2*Mathf.PI*152*t)+low*.7f;
                else if(type==1)s=low*1.1f*Mathf.Exp(-t*65)+Mathf.Sin(t*2*Mathf.PI*220)*.08f*Mathf.Exp(-t*90);
                else if(type==2)s=.16f*Mathf.Sin(t*2*Mathf.PI*(t<.11f?520:690));
                else if(type==3)s=low*.55f+Mathf.Sin(t*2*Mathf.PI*(140+t*180))*.1f;
                else s=low*1.2f*Mathf.Exp(-t*25)+Mathf.Sin(t*2*Mathf.PI*160)*.12f*Mathf.Exp(-t*45);
                float fade=Mathf.Clamp01(t/.012f)*Mathf.Clamp01((seconds-t)/.035f);data[i]=s*fade;
            }
            var c=AudioClip.Create(name,data.Length,1,rate,false);c.SetData(data,0);return c;
        }
        public static bool TrySurface(ExpeditionState state,Vector3 bodyCenter,out FootSurface surface)
        {
            if(Physics.Raycast(bodyCenter+Vector3.up*.12f,Vector3.down,out var hit,1.45f,~0,QueryTriggerInteraction.Ignore)){
                var tag=hit.collider.GetComponentInParent<FootstepMaterial>();surface=tag!=null?tag.surface:ExpeditionAudio.SurfaceAt(state,hit.point);return true;
            }
            surface=FootSurface.Ground;return false;
        }
    }
}
