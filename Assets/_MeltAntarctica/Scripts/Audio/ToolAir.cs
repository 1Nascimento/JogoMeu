using UnityEngine;
namespace MeltAntarctica
{
    // The heat tool's sound: two seamless layers of moving air. The low body comes in first and leaves last; the
    // bright air opens slowly and closes quickly. Both keep running while a tool is swapped, so nothing restarts
    // or cuts. The same component serves the local player (2D) and the other players (3D): the second layer
    // copies the spatial settings of the source it is attached to.
    public sealed class ToolAir:MonoBehaviour
    {
        public const float LowIn=.9f,LowOut=1.1f,HighIn=1.7f,HighOut=.6f,Level=.6f,StrongestPitch=.85f;
        AudioSource low,high;float lowOpen,highOpen,strength,target,effects;bool driven,on;
        public AudioSource Low=>low;public AudioSource High=>high;
        public bool Silent=>lowOpen<=0&&highOpen<=0;public float Strength=>target;
        public static float PitchFor(float strength)=>Mathf.Lerp(1,StrongestPitch,strength);
        public static ToolAir For(AudioSource source)
        {
            if(!source.TryGetComponent<ToolAir>(out var air)){air=source.gameObject.AddComponent<ToolAir>();air.Setup(source);}return air;
        }
        void Setup(AudioSource source)
        {
            low=source;high=gameObject.AddComponent<AudioSource>();
            low.Stop();low.clip=Resources.Load<AudioClip>("MeltSound/Tool_Air_Low_Loop");high.clip=Resources.Load<AudioClip>("MeltSound/Tool_Air_High_Loop");
            high.spatialBlend=low.spatialBlend;high.minDistance=low.minDistance;high.maxDistance=low.maxDistance;high.rolloffMode=low.rolloffMode;high.dopplerLevel=low.dopplerLevel;
            foreach(var s in new[]{low,high}){s.playOnAwake=false;s.loop=true;s.volume=0;s.priority=64;}
        }
        // Called every frame by whatever holds the tool. A frame without a call counts as released, so putting the
        // tool away or changing into a suit fades out like letting go of the button.
        public void Drive(bool use,float toolStrength,float volume){driven=true;on=use;target=Mathf.Clamp01(toolStrength);effects=Mathf.Clamp01(volume);}
        void LateUpdate(){Step(Time.deltaTime);}
        public void Step(float dt)
        {
            if(!driven)on=false;driven=false;
            // Two open air layers started together would beat against each other; each starts somewhere of its own.
            if(on&&Silent){strength=target;Begin(low);Begin(high);}
            lowOpen=Mathf.MoveTowards(lowOpen,on?1:0,dt/(on?LowIn:LowOut));highOpen=Mathf.MoveTowards(highOpen,on?1:0,dt/(on?HighIn:HighOut));
            if(Silent){if(low.isPlaying){low.volume=0;low.Stop();}if(high.isPlaying){high.volume=0;high.Stop();}return;}
            strength=Mathf.MoveTowards(strength,target,dt*2);
            float gain=Level*effects*MeltSounds.Duck;low.pitch=high.pitch=PitchFor(strength);
            low.volume=gain*Mathf.Lerp(.8f,1.15f,strength)*Mathf.SmoothStep(0,1,lowOpen);high.volume=gain*Mathf.Lerp(1,.8f,strength)*Mathf.SmoothStep(0,1,highOpen);
        }
        static void Begin(AudioSource s){if(s.clip==null)return;s.volume=0;s.timeSamples=Random.Range(0,s.clip.samples);s.Play();}
        void OnDisable(){lowOpen=highOpen=0;driven=on=false;}
    }
}
