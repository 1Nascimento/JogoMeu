using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // What heat does to the look of snow and ice: the surface turns wet, darker and glossy around the contact, dries
    // over a few seconds once the heat leaves, and a few faint wisps of vapor rise. Appearance only: how much melts is
    // decided elsewhere. One per world; the wet spots go to the ice shader and nothing is allocated per frame.
    public sealed class MeltLook:MonoBehaviour
    {
        public const int MaxSpots=16;public const float WetSeconds=.8f,DrySeconds=5;const int MaxWisps=70;
        sealed class Contact{public Vector3 at;public float radius,next;public bool hot;}
        readonly Vector4[] spots=new Vector4[MaxSpots];readonly float[] amounts=new float[MaxSpots];readonly Vector4[] drawnSpots=new Vector4[MaxSpots];readonly float[] drawnAmounts=new float[MaxSpots];
        readonly Dictionary<int,Contact> contacts=new Dictionary<int,Contact>();readonly System.Random random=new System.Random();
        ParticleSystem vapor;Material material;Texture2D wisp;bool shown;
        static readonly int SpotsId=Shader.PropertyToID("_MeltWetSpots"),AmountsId=Shader.PropertyToID("_MeltWetAmounts"),BoundsId=Shader.PropertyToID("_MeltWetBounds"),CountId=Shader.PropertyToID("_MeltWetCount");
        public int WispsEmitted{get;private set;}
        // How wet the surface is at a point, 0 to 1, as the shader draws it (without its ragged edge).
        public float WetnessAt(Vector3 p){float dry=1;for(int i=0;i<MaxSpots;i++)if(amounts[i]>0)dry*=1-amounts[i]*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.15f,1,Vector3.Distance(p,spots[i])/spots[i].w));return 1-dry;}
        void Awake()
        {
            var g=new GameObject("Melt vapor wisps");g.transform.SetParent(transform,false);vapor=g.AddComponent<ParticleSystem>();vapor.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=vapor.main;main.loop=true;main.playOnAwake=false;main.maxParticles=MaxWisps;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startSpeed=0;
            var emission=vapor.emission;emission.enabled=false;var shape=vapor.shape;shape.enabled=false;
            // Fades in and out, widens as it rises, turns a little and drifts: no hard start, no pop.
            var color=vapor.colorOverLifetime;color.enabled=true;var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.25f),new GradientAlphaKey(.55f,.6f),new GradientAlphaKey(0,1)});color.color=fade;
            var size=vapor.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(1,1)));
            var turn=vapor.rotationOverLifetime;turn.enabled=true;turn.z=new ParticleSystem.MinMaxCurve(-.35f,.35f);
            var noise=vapor.noise;noise.enabled=true;noise.strength=.16f;noise.frequency=.7f;noise.scrollSpeed=.3f;noise.quality=ParticleSystemNoiseQuality.Medium;
            material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(material);wisp=Wisp();material.SetTexture("_BaseMap",wisp);
            var renderer=vapor.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;vapor.Play();Upload();
        }
        // A torn, soft tuft: uneven inside and empty well before the edge, so it never reads as a round puff.
        static Texture2D Wisp()
        {
            const int n=64;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1,bend=(Mathf.PerlinNoise(v*1.6f+3,7)-.5f)*.7f,r=Mathf.Sqrt((u+bend)*(u+bend)*2.6f+v*v);
                float body=Mathf.SmoothStep(1,0,r),torn=Mathf.PerlinNoise(x*.075f+11,y*.045f+5)*.7f+Mathf.PerlinNoise(x*.17f+2,y*.1f+9)*.3f,edge=Mathf.SmoothStep(0,1,(1-Mathf.Max(Mathf.Abs(u),Mathf.Abs(v)))*4);
                pixels[y*n+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(body*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.72f,torn))*edge)));}
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Vapor wisp",wrapMode=TextureWrapMode.Clamp};t.SetPixels32(pixels);t.Apply(true,true);return t;
        }
        // Reported every frame for each player, with the same rule as the sounds: heat really on snow or ice.
        public void Heat(int player,bool touching,Vector3 at,float radius)
        {
            if(!contacts.TryGetValue(player,out var c)){if(!touching)return;contacts[player]=c=new Contact();}
            c.hot=touching;if(touching){c.at=at;c.radius=radius;}
        }
        void LateUpdate(){Step(Time.deltaTime);}
        public void Step(float dt)
        {
            for(int i=0;i<MaxSpots;i++)if(amounts[i]>0)amounts[i]=Mathf.Max(0,amounts[i]-dt/DrySeconds);
            foreach(var pair in contacts){var c=pair.Value;if(!c.hot)continue;c.hot=false;Wet(c,dt);Rise(c,dt);}
            Upload();
        }
        void Wet(Contact c,float dt)
        {
            // Stay on the nearest spot while the beam lingers; moving on leaves it behind to dry.
            // The heat itself spreads past the beam (VolumeWorld.HeatSpread), and so does the damp.
            float reach=c.radius*1.6f+1.1f,near=reach*.35f;int chosen=-1,driest=0;
            for(int i=0;i<MaxSpots;i++){if(amounts[i]<amounts[driest])driest=i;if(amounts[i]<=0)continue;float d=Vector3.Distance(spots[i],c.at);if(d<near){near=d;chosen=i;}}
            if(chosen<0){chosen=driest;amounts[chosen]=0;spots[chosen]=new Vector4(c.at.x,c.at.y,c.at.z,reach);}
            // The surface sinks as it melts, so the spot follows it slowly.
            var s=spots[chosen];float follow=1-Mathf.Exp(-dt*1.5f);var p=Vector3.Lerp(s,c.at,follow);spots[chosen]=new Vector4(p.x,p.y,p.z,Mathf.Lerp(s.w,reach,follow));
            amounts[chosen]=Mathf.Min(1,amounts[chosen]+dt/WetSeconds+dt/DrySeconds);
        }
        void Rise(Contact c,float dt)
        {
            c.next-=dt;if(c.next>0)return;c.next=Range(.6f,1.4f)/(5+Mathf.Min(c.radius,3)*2.5f);
            float spread=c.radius*.55f,big=Mathf.Lerp(.4f,1.1f,Mathf.InverseLerp(.3f,3,c.radius));var e=new ParticleSystem.EmitParams();
            e.position=c.at+new Vector3(Range(-spread,spread),.08f,Range(-spread,spread));e.velocity=new Vector3(Range(-.06f,.14f),Range(.35f,.7f),Range(-.08f,.08f));
            e.startLifetime=Range(.9f,1.6f);e.startSize=big*Range(.7f,1.3f);e.rotation=Range(-35,35);e.startColor=new Color(.92f,.95f,.98f,Range(.5f,.75f));vapor.Emit(e,1);WispsEmitted++;
        }
        float Range(float a,float b)=>a+(b-a)*(float)random.NextDouble();
        void Upload()
        {
            // One sphere around every wet spot: the rest of the ice skips the whole calculation, and inside it only wet spots are visited.
            Vector3 low=Vector3.one*1e6f,high=-low;bool any=false;int count=0;for(int i=0;i<MaxSpots;i++){if(amounts[i]<=0)continue;any=true;drawnSpots[count]=spots[i];drawnAmounts[count++]=amounts[i];Vector3 p=spots[i],r=Vector3.one*spots[i].w;low=Vector3.Min(low,p-r);high=Vector3.Max(high,p+r);}
            if(!any&&!shown)return;shown=any;var centre=(low+high)*.5f;Shader.SetGlobalVector(BoundsId,any?new Vector4(centre.x,centre.y,centre.z,(high-low).magnitude*.5f*1.15f):Vector4.zero);
            Shader.SetGlobalVectorArray(SpotsId,drawnSpots);Shader.SetGlobalFloatArray(AmountsId,drawnAmounts);Shader.SetGlobalFloat(CountId,count);
        }
        void OnDestroy(){Shader.SetGlobalVector(BoundsId,Vector4.zero);if(material!=null)Destroy(material);if(wisp!=null)Destroy(wisp);}
    }
}
