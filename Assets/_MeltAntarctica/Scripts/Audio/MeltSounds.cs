using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Everything the ice answers with: a faint fizz, drops and ticks where heat meets it, and the crack and fall of
    // a big piece that came loose. One per world. Sources are pooled and nothing is allocated per frame.
    public sealed class MeltSounds:MonoBehaviour
    {
        public const float FizzLevel=.16f*ToolAir.Level,DropsPerSecond=3.5f,TicksPerSecond=5,MinDropGap=.08f,MinTickGap=.04f,DropTail=1.2f;
        public const float CollapseInterval=4,FallDelay=.65f,CollapseReach=90,DuckReach=45,DuckLevel=.6f;
        sealed class Contact{public AudioSource fizz;public Vector3 at;public bool hot;public float open,cold=DropTail+1,nextDrop,nextTick;}
        // Plays every clip once before any repeats.
        sealed class Bag
        {
            readonly AudioClip[] clips;readonly System.Random random;int next;
            public Bag(string name,int count,System.Random r){random=r;clips=new AudioClip[count];for(int i=0;i<count;i++)clips[i]=Load(name+"_"+(i+1).ToString("D2"));next=count;}
            public AudioClip Draw()
            {
                if(next>=clips.Length){var last=clips[clips.Length-1];for(int i=clips.Length-1;i>0;i--)Swap(i,random.Next(i+1));if(clips[0]==last)Swap(0,1+random.Next(clips.Length-1));next=0;}
                return clips[next++];
            }
            void Swap(int a,int b){var c=clips[a];clips[a]=clips[b];clips[b]=c;}
        }
        static MeltSounds active;
        readonly System.Random random=new System.Random();readonly Dictionary<int,Contact> contacts=new Dictionary<int,Contact>();
        AudioSource[] small,cracks,falls;AudioSource chime;AudioClip fizzClip,plim;Bag drops,ticks,crackClips,fallClips;
        VolumeWorld watched;int heardFall;float clock,nextCollapse,duckUntil,duck=1;Vector3 listener;bool listening;
        public float Effects{get;private set;}=.8f;
        public int DropsPlayed{get;private set;}public int TicksPlayed{get;private set;}public int CollapsesPlayed{get;private set;}
        public AudioClip LastDrop{get;private set;}
        // How far the tool air steps back while a big piece breaks and falls.
        public static float Duck=>active==null?1:active.duck;
        // The short bell for a finished zone. Quiet and flat (2D); follows the effects volume. False when no world is loaded.
        public static bool PlayZoneClear(float volume=1)
        {
            if(active==null||active.plim==null)return false;active.chime.PlayOneShot(active.plim,Mathf.Clamp01(volume)*active.Effects);return true;
        }
        static AudioClip Load(string name)=>Resources.Load<AudioClip>("MeltSound/"+name);
        void Awake()
        {
            active=this;fizzClip=Load("Ice_Fizz_Loop");plim=Load("Zone_Clear_Plim");
            drops=new Bag("Ice_Drop",12,random);ticks=new Bag("Ice_Tick",8,random);crackClips=new Bag("Ice_Crack",3,random);fallClips=new Bag("Snow_Fall",3,random);
            small=Pool("Ice drop",14,7,45,160);cracks=Pool("Ice crack",2,14,160,40);falls=Pool("Snow fall",2,14,160,40);
            chime=Source("Zone clear",1,1,48);chime.spatialBlend=0;
        }
        AudioSource[] Pool(string name,int count,float near,float far,int priority){var pool=new AudioSource[count];for(int i=0;i<count;i++)pool[i]=Source(name,near,far,priority);return pool;}
        AudioSource Source(string name,float near,float far,int priority)
        {
            var g=new GameObject(name);g.transform.SetParent(transform,false);var s=g.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=1;s.dopplerLevel=0;s.minDistance=near;s.maxDistance=far;s.priority=priority;return s;
        }
        public void Listen(Vector3 at,float effects){listener=at;listening=true;Effects=Mathf.Clamp01(effects);}
        // Reported every frame for each player. A player that stops reporting counts as not heating.
        public void Heat(int player,bool touching,Vector3 at)
        {
            if(!contacts.TryGetValue(player,out var c)){if(!touching)return;c=new Contact{fizz=Source("Ice fizz",7,45,128)};c.fizz.clip=fizzClip;c.fizz.loop=true;c.fizz.volume=0;contacts[player]=c;}
            c.hot=touching;if(touching)c.at=at;
        }
        static readonly RaycastHit[] hits=new RaycastHit[24];
        // Same rules the simulation uses to melt: a wall or machine in front takes the heat, and the second region
        // does not melt before it opens.
        public static bool Reaches(ExpeditionState state,Vector3 from,Vector3 at)
        {
            if(!state.secondRegion&&at.z>=IceLandscape.Border-7)return false;
            var way=at-from;float distance=way.magnitude-.08f;if(distance<=0)return true;
            int count=Physics.RaycastNonAlloc(from,way.normalized,hits,distance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var c=hits[i].collider;if(c.GetComponentInParent<MeltableVolume>()!=null)continue;if(c.GetComponentInParent<AutomationActor>()!=null&&c.bounds.Contains(from))continue;return false;}
            return true;
        }
        // Hears the pieces the simulation dropped since the last call. A new or loaded world starts silent.
        public void Watch(VolumeWorld volume)
        {
            if(volume==null)return;if(volume!=watched){watched=volume;heardFall=volume.fallSerial;return;}
            if(volume.fallSerial==heardFall)return;heardFall=volume.fallSerial;Collapse(volume.fallFrom,volume.fallTo,volume.fallMass);
        }
        public bool Collapse(Vector3 from,Vector3 to,float mass)
        {
            if(mass<VolumeWorld.BigPiece||clock<nextCollapse)return false;float away=listening?Vector3.Distance(from,listener):0;if(away>CollapseReach)return false;
            nextCollapse=clock+CollapseInterval;CollapsesPlayed++;float size=Mathf.InverseLerp(VolumeWorld.BigPiece,150,mass),gain=Mathf.Lerp(.55f,.75f,size)*Effects,pitch=Mathf.Lerp(1.06f,.92f,size);
            Play(cracks,crackClips.Draw(),from,gain,pitch*Range(.97f,1.03f),0);var fall=fallClips.Draw();Play(falls,fall,to,gain,pitch*Range(.97f,1.03f),FallDelay);
            if(away<=DuckReach)duckUntil=clock+FallDelay+(fall==null?1:fall.length*.7f);return true;
        }
        static bool Play(AudioSource[] pool,AudioClip clip,Vector3 at,float volume,float pitch,float delay)
        {
            // A busy pool skips the sound: cutting one that is still ringing would click.
            foreach(var s in pool)if(!s.isPlaying){s.transform.position=at;s.clip=clip;s.volume=volume;s.pitch=pitch;if(delay>0)s.PlayDelayed(delay);else s.Play();return true;}return false;
        }
        float Range(float a,float b)=>a+(b-a)*(float)random.NextDouble();
        // Irregular gaps like real dripping: a shortest gap plus an exponential wait, keeping the average rate.
        float Gap(float perSecond,float shortest)=>shortest+Mathf.Min(1.2f,-(1/perSecond-shortest)*Mathf.Log(1-(float)random.NextDouble()*.999f));
        void LateUpdate(){Step(Time.deltaTime);}
        public void Step(float dt)
        {
            clock+=dt;duck=Mathf.MoveTowards(duck,clock<duckUntil?DuckLevel:1,dt*(clock<duckUntil?2.5f:.6f));
            foreach(var pair in contacts){var c=pair.Value;
                if(c.hot){if(c.cold>DropTail){c.nextDrop=Range(MinDropGap,.35f);c.nextTick=Range(MinTickGap,.2f);}c.cold=0;}else c.cold+=dt;
                c.open=Mathf.MoveTowards(c.open,c.hot?1:0,dt/(c.hot?.5f:.7f));
                if(c.open>0){c.fizz.transform.position=c.at;c.fizz.volume=FizzLevel*Effects*Mathf.SmoothStep(0,1,c.open);if(!c.fizz.isPlaying)c.fizz.Play();}else if(c.fizz.isPlaying){c.fizz.volume=0;c.fizz.Stop();}
                if(c.cold<=DropTail){
                    // After the heat leaves, the last drops thin out.
                    c.nextDrop-=dt*(c.hot?1:1-.6f*c.cold/DropTail);
                    if(c.nextDrop<=0){c.nextDrop=Gap(DropsPerSecond,MinDropGap);var clip=drops.Draw();if(Play(small,clip,Near(c.at),Range(.25f,.6f)*Effects,Range(.88f,1.14f),0)){DropsPlayed++;LastDrop=clip;}}
                }
                if(c.hot){c.nextTick-=dt;if(c.nextTick<=0){c.nextTick=Gap(TicksPerSecond,MinTickGap);if(Play(small,ticks.Draw(),Near(c.at),Range(.05f,.14f)*Effects,Range(.9f,1.15f),0))TicksPlayed++;}}
                c.hot=false;
            }
        }
        Vector3 Near(Vector3 at)=>at+new Vector3(Range(-.5f,.5f),Range(-.3f,.1f),Range(-.5f,.5f));
        void OnDestroy(){if(active==this)active=null;}
    }
}
