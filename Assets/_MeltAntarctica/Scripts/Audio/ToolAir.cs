using UnityEngine;
namespace MeltAntarctica
{
    // The sound of whatever is blowing heat: every tool and every exosuit has a voice of its own, one seamless loop
    // that spins up in volume and pitch together and winds down the same way. A voice being swapped out finishes its
    // own wind-down while the next one starts, so nothing cuts. The same component serves the local player (2D) and
    // the other players (3D): each source copies the spatial settings of the one it is attached to.
    public sealed class ToolAir:MonoBehaviour
    {
        // An ignition, when there is one, plays once over the spin-up.
        public readonly struct Spec{public readonly string clip,ignite;public readonly float rise,start,fall;public Spec(string clip,float rise,float start,float fall,string ignite=null){this.clip=clip;this.rise=rise;this.start=start;this.fall=fall;this.ignite=ignite;}}
        // Tools 0 to 4 use their own number; exosuits come after them.
        public static readonly Spec[] Voices={
            new Spec("Tool_0_Loop",.35f,.75f,.45f),new Spec("Tool_1_Loop",.55f,.65f,.70f),new Spec("Tool_2_Loop",.80f,.70f,1f),new Spec("Tool_3_Loop",.90f,.40f,1.30f),new Spec("Tool_4_Loop",.24f,.75f,.80f,"Tool_4_Ignite"),
            new Spec("Exo_1_Loop",.50f,.50f,.60f),new Spec("Exo_2_Loop",.85f,.40f,.90f)};
        public static int ExosuitVoice(int suit)=>4+suit;
        // The loops are already balanced against each other (the flamethrower is louder on purpose), so one level serves them all.
        public const float Level=.7f,IgniteGap=.5f;
        sealed class Voice{public Spec spec;public AudioSource main,ignite;public float open,igniteOpen,sinceIgnite=IgniteGap;public bool blowing;public bool Silent=>open<=0&&igniteOpen<=0;}
        readonly Voice[] voices=new Voice[Voices.Length];AudioSource template;int current=-1;float effects;bool driven,on;
        public int Current=>current;public int Ignitions{get;private set;}
        public bool Silent{get{foreach(var v in voices)if(v!=null&&!v.Silent)return false;return true;}}
        // The sources of a voice, or null while it has never sounded.
        public AudioSource Main(int voice)=>voices[voice]?.main;public AudioSource Ignite(int voice)=>voices[voice]?.ignite;
        public static ToolAir For(AudioSource source)
        {
            if(!source.TryGetComponent<ToolAir>(out var air)){air=source.gameObject.AddComponent<ToolAir>();air.template=source;source.Stop();source.playOnAwake=false;source.volume=0;}return air;
        }
        Voice Get(int index)
        {
            if(voices[index]!=null)return voices[index];var v=voices[index]=new Voice{spec=Voices[index]};v.main=Source(v.spec.clip,true);if(v.spec.ignite!=null)v.ignite=Source(v.spec.ignite,false);return v;
        }
        AudioSource Source(string clip,bool loop)
        {
            var s=gameObject.AddComponent<AudioSource>();s.clip=Resources.Load<AudioClip>("MeltSound/"+clip);s.spatialBlend=template.spatialBlend;s.minDistance=template.minDistance;s.maxDistance=template.maxDistance;s.rolloffMode=template.rolloffMode;s.dopplerLevel=template.dopplerLevel;
            s.playOnAwake=false;s.loop=loop;s.volume=0;s.priority=64;return s;
        }
        // Called every frame by whatever holds the tool. A frame without a call counts as released, so putting the
        // tool away or changing into a suit winds down like letting go of the button.
        public void Drive(bool use,int voice,float volume){driven=true;on=use;current=voice;effects=Mathf.Clamp01(volume);if(use)Get(voice);}
        void LateUpdate(){Step(Time.deltaTime);}
        public void Step(float dt)
        {
            if(!driven)on=false;driven=false;float gain=Level*effects*MeltSounds.Duck;
            for(int i=0;i<voices.Length;i++)if(voices[i]!=null)StepVoice(voices[i],on&&i==current,gain,dt);
        }
        void StepVoice(Voice v,bool blowing,float gain,float dt)
        {
            v.sinceIgnite+=dt;bool pressed=blowing&&!v.blowing;v.blowing=blowing;if(v.Silent&&!blowing)return;
            // Two players with the same tool would beat against each other; each loop starts somewhere of its own.
            if(v.open<=0&&blowing&&v.main.clip!=null){v.main.volume=0;v.main.timeSamples=Random.Range(0,v.main.clip.samples);v.main.Play();}
            v.open=Mathf.MoveTowards(v.open,blowing?1:0,dt/(blowing?v.spec.rise:v.spec.fall));float spin=Mathf.SmoothStep(0,1,v.open);v.main.volume=gain*spin;v.main.pitch=Mathf.Lerp(v.spec.start,1,spin);if(v.open<=0&&v.main.isPlaying)v.main.Stop();
            if(v.ignite==null)return;
            // The burst is not repeated by nervous clicking, and dies down with the flame when the button is released.
            v.igniteOpen=Mathf.MoveTowards(v.igniteOpen,0,blowing&&v.sinceIgnite<v.ignite.clip.length?0:dt/v.spec.fall);if(pressed&&v.sinceIgnite>=IgniteGap-.0001f){v.sinceIgnite=0;v.igniteOpen=1;Ignitions++;v.ignite.volume=gain;v.ignite.PlayOneShot(v.ignite.clip);}
            v.ignite.volume=gain*Mathf.SmoothStep(0,1,v.igniteOpen);if(v.igniteOpen<=0&&v.ignite.isPlaying)v.ignite.Stop();
        }
        void OnDisable(){foreach(var v in voices)if(v!=null){v.open=v.igniteOpen=0;v.blowing=false;v.main.Stop();if(v.ignite!=null)v.ignite.Stop();}driven=on=false;}
    }
}
