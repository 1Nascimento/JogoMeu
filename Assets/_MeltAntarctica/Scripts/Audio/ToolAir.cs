using UnityEngine;
namespace MeltAntarctica
{
    // The sound of whatever is blowing heat: every tool and every exosuit has a voice of its own, one seamless loop
    // that spins up in volume and pitch together and winds down the same way. A voice being swapped out finishes its
    // own wind-down while the next one starts, so nothing cuts. The same component serves the local player (2D) and
    // the other players (3D): each source copies the spatial settings of the one it is attached to.
    // A voice whose loop is not in the project yet (the flamethrower) keeps the two older layers of moving air.
    public sealed class ToolAir:MonoBehaviour
    {
        public readonly struct Spec{public readonly string clip;public readonly float rise,start,fall;public Spec(string clip,float rise,float start,float fall){this.clip=clip;this.rise=rise;this.start=start;this.fall=fall;}}
        // Tools 0 to 4 use their own number; exosuits come after them. The flamethrower's times wait for its loop.
        public static readonly Spec[] Voices={
            new Spec("Tool_0_Loop",.35f,.75f,.45f),new Spec("Tool_1_Loop",.55f,.65f,.70f),new Spec("Tool_2_Loop",.80f,.70f,1f),new Spec("Tool_3_Loop",.90f,.40f,1.30f),new Spec("Tool_4_Loop",.9f,.6f,1.1f),
            new Spec("Exo_1_Loop",.50f,.50f,.60f),new Spec("Exo_2_Loop",.85f,.40f,.90f)};
        public static int ExosuitVoice(int suit)=>4+suit;
        // The loops are already balanced against each other, so one level serves them all.
        public const float VoiceLevel=.7f;
        public const float LowIn=.9f,LowOut=1.1f,HighIn=1.7f,HighOut=.6f,Level=.6f,AirPitch=.85f,LowGain=1.15f,HighGain=.8f;
        sealed class Voice{public Spec spec;public AudioSource main,high;public float open,highOpen;public bool Silent=>open<=0&&highOpen<=0;}
        readonly Voice[] voices=new Voice[Voices.Length];AudioSource template;int current=-1;float effects;bool driven,on;
        public int Current=>current;
        public bool Silent{get{foreach(var v in voices)if(v!=null&&!v.Silent)return false;return true;}}
        // The sources of a voice, or null while it has never sounded. High only exists for the two-layer air.
        public AudioSource Main(int voice)=>voices[voice]?.main;public AudioSource High(int voice)=>voices[voice]?.high;
        public static ToolAir For(AudioSource source)
        {
            if(!source.TryGetComponent<ToolAir>(out var air)){air=source.gameObject.AddComponent<ToolAir>();air.template=source;source.Stop();source.playOnAwake=false;source.volume=0;}return air;
        }
        Voice Get(int index)
        {
            if(voices[index]!=null)return voices[index];var v=voices[index]=new Voice{spec=Voices[index]};var own=Resources.Load<AudioClip>("MeltSound/"+v.spec.clip);
            v.main=Source(own!=null?own:Resources.Load<AudioClip>("MeltSound/Tool_Air_Low_Loop"));if(own==null)v.high=Source(Resources.Load<AudioClip>("MeltSound/Tool_Air_High_Loop"));return v;
        }
        AudioSource Source(AudioClip clip)
        {
            var s=gameObject.AddComponent<AudioSource>();s.clip=clip;s.spatialBlend=template.spatialBlend;s.minDistance=template.minDistance;s.maxDistance=template.maxDistance;s.rolloffMode=template.rolloffMode;s.dopplerLevel=template.dopplerLevel;
            s.playOnAwake=false;s.loop=true;s.volume=0;s.priority=64;return s;
        }
        // Called every frame by whatever holds the tool. A frame without a call counts as released, so putting the
        // tool away or changing into a suit winds down like letting go of the button.
        public void Drive(bool use,int voice,float volume){driven=true;on=use;current=voice;effects=Mathf.Clamp01(volume);if(use)Get(voice);}
        void LateUpdate(){Step(Time.deltaTime);}
        public void Step(float dt)
        {
            if(!driven)on=false;driven=false;float gain=effects*MeltSounds.Duck;
            for(int i=0;i<voices.Length;i++){var v=voices[i];if(v==null)continue;bool blowing=on&&i==current;if(v.Silent&&!blowing)continue;if(v.high!=null)StepAir(v,blowing,gain,dt);else StepVoice(v,blowing,gain,dt);}
        }
        static void StepVoice(Voice v,bool blowing,float gain,float dt)
        {
            if(v.Silent)Begin(v.main);v.open=Mathf.MoveTowards(v.open,blowing?1:0,dt/(blowing?v.spec.rise:v.spec.fall));if(v.Silent){End(v.main);return;}
            float spin=Mathf.SmoothStep(0,1,v.open);v.main.volume=VoiceLevel*gain*spin;v.main.pitch=Mathf.Lerp(v.spec.start,1,spin);
        }
        // The low body comes in first and leaves last; the bright air opens slowly and closes quickly.
        static void StepAir(Voice v,bool blowing,float gain,float dt)
        {
            // Two open air layers started together would beat against each other; each starts somewhere of its own.
            if(v.Silent){Begin(v.main);Begin(v.high);}
            v.open=Mathf.MoveTowards(v.open,blowing?1:0,dt/(blowing?LowIn:LowOut));v.highOpen=Mathf.MoveTowards(v.highOpen,blowing?1:0,dt/(blowing?HighIn:HighOut));
            if(v.Silent){End(v.main);End(v.high);return;}
            v.main.pitch=v.high.pitch=AirPitch;v.main.volume=Level*gain*LowGain*Mathf.SmoothStep(0,1,v.open);v.high.volume=Level*gain*HighGain*Mathf.SmoothStep(0,1,v.highOpen);
        }
        static void Begin(AudioSource s){if(s.clip==null)return;s.volume=0;s.timeSamples=Random.Range(0,s.clip.samples);s.Play();}
        static void End(AudioSource s){s.volume=0;s.Stop();}
        void OnDisable(){foreach(var v in voices)if(v!=null){v.open=v.highOpen=0;End(v.main);if(v.high!=null)End(v.high);}driven=on=false;}
    }
}
