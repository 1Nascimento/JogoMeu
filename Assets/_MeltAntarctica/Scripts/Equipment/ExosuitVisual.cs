using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class ExosuitVisual:MonoBehaviour
    {
        int suit;bool first;GameObject model;Transform left,right;readonly ParticleSystem[] flames=new ParticleSystem[2];readonly List<ParticleSystem> jets=new List<ParticleSystem>();Transform[] legs,fingers;Quaternion[] fingerRest;
        AudioSource burn,thrust;Material particles;Texture2D soft;AudioClip heatClip,boostClip;float gait;
        public int Suit=>suit;
        public int FlameEmitterCount=>(flames[0]!=null?1:0)+(flames[1]!=null?1:0);
        public Rect HandViewportRect(Camera camera,bool leftSide){var hand=leftSide?left:right;float x0=1,y0=1,x1=0,y1=0;bool found=false;
            foreach(var filter in hand.GetComponentsInChildren<MeshFilter>()){var renderer=filter.GetComponent<Renderer>();if(renderer==null||!renderer.enabled||filter.sharedMesh==null)continue;var b=filter.sharedMesh.bounds;for(int i=0;i<8;i++){var p=camera.WorldToViewportPoint(filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));if(p.z<=camera.nearClipPlane)continue;found=true;x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);y0=Mathf.Min(y0,p.y);y1=Mathf.Max(y1,p.y);}}
            return found?Rect.MinMaxRect(Mathf.Clamp01(x0),Mathf.Clamp01(y0),Mathf.Clamp01(x1),Mathf.Clamp01(y1)):default;
        }
        public Bounds LocalHandBounds{get{var bounds=new Bounds();bool found=false;if(model!=null)foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){var renderer=filter.GetComponent<Renderer>();if(renderer==null||!renderer.enabled||filter.sharedMesh==null)continue;var b=filter.sharedMesh.bounds;for(int i=0;i<8;i++){var p=transform.InverseTransformPoint(filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));if(!found){bounds=new Bounds(p,Vector3.zero);found=true;}else bounds.Encapsulate(p);}}return bounds;}}
        public void Configure(int value,bool firstPerson){
            Release();suit=value;first=firstPerson;model=ExosuitModels.Build(value,firstPerson);model.transform.SetParent(transform,false);
            var legList=new List<Transform>();var digitList=new List<Transform>();var emitters=new Transform[2];foreach(var t in model.GetComponentsInChildren<Transform>()){if(t.name=="Valve Left hand")left=t;if(t.name=="Valve Right hand")right=t;if(t.name=="Left palm emitter")emitters[0]=t;if(t.name=="Right palm emitter")emitters[1]=t;if(t.name.EndsWith(" leg"))legList.Add(t);if(t.name.StartsWith("Valve Finger "))digitList.Add(t);}legs=legList.ToArray();fingers=digitList.ToArray();fingerRest=new Quaternion[fingers.Length];for(int i=0;i<fingers.Length;i++)fingerRest[i]=fingers[i].localRotation;
            particles=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(particles);soft=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);pixels[y*32+x]=new Color(1,1,1,a*a);}soft.SetPixels(pixels);soft.Apply();particles.SetTexture("_BaseMap",soft);
            for(int i=0;i<2;i++){var flame=flames[i]=Emitter(i==0?"Left palm fire":"Right palm fire",emitters[i],Vector3.zero);var fireRenderer=flame.GetComponent<ParticleSystemRenderer>();fireRenderer.renderMode=ParticleSystemRenderMode.Stretch;fireRenderer.lengthScale=2;fireRenderer.velocityScale=.035f;
                var colors=flame.colorOverLifetime;colors.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.94f,.56f),0),new GradientColorKey(new Color(1,.32f,.025f),.45f),new GradientColorKey(new Color(.5f,.07f,.015f),1)},new[]{new GradientAlphaKey(.72f,0),new GradientAlphaKey(.45f,.5f),new GradientAlphaKey(0,1)});colors.color=gradient;}
            foreach(var t in model.GetComponentsInChildren<Transform>())if(t.name=="Thruster"){var jet=Emitter("Vector thrust exhaust",t,new Vector3(0,-.24f,0));jet.transform.localRotation=Quaternion.Euler(90,0,0);jets.Add(jet);}
            if(first){foreach(float side in new[]{-1f,1f}){var jet=Emitter("Peripheral boost plume",model.transform,new Vector3(side*.55f,-.55f,.45f));jet.transform.localRotation=Quaternion.Euler(90,0,0);jets.Add(jet);}}
            boostClip=BoostSound();heatClip=ExpeditionAudio.Tool(4);burn=Audio(heatClip);thrust=Audio(boostClip);
        }
        ParticleSystem Emitter(string name,Transform parent,Vector3 at){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;var ps=g.AddComponent<ParticleSystem>();var main=ps.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=.3f;main.startSize=.1f;main.startSpeed=5;main.maxParticles=120;var e=ps.emission;e.rateOverTime=0;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=9;shape.radius=.035f;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=particles;ps.Stop();return ps;}
        AudioSource Audio(AudioClip clip){var source=model.AddComponent<AudioSource>();source.clip=clip;source.loop=true;source.volume=0;source.spatialBlend=first?0:1;source.minDistance=2;source.maxDistance=22;source.Play();return source;}
        static AudioClip BoostSound(){const int rate=22050;var data=new float[rate];var random=new System.Random(91);float low=0;for(int i=0;i<data.Length;i++){float t=i/(float)rate;low=Mathf.Lerp(low,(float)random.NextDouble()*2-1,.12f);float pulse=Mathf.Sin(2*Mathf.PI*86*t);data[i]=low*.5f+pulse*.025f*(1+.2f*Mathf.Sin(2*Mathf.PI*14*t));}var clip=AudioClip.Create("EX vector thrust",rate,1,rate,false);clip.SetData(data,0);return clip;}
        static void Plume(ParticleSystem ps,bool active,Color color,float speed,float size,float lifetime,int count){var main=ps.main;main.startColor=color;main.startSpeed=speed;main.startSize=size;main.startLifetime=lifetime;if(active){if(!ps.isPlaying)ps.Play();ps.Emit(count);}else if(ps.isPlaying)ps.Stop(true,ParticleSystemStopBehavior.StopEmitting);}
        public void Animate(Worker w,float walking,Vector3 aim,float effects){
            if(model==null||!isActiveAndEnabled)return;bool powered=w.exoEnergy>.1f&&!w.reload&&!CentralLayout.Contains(w.position);bool heating=powered&&w.exoMode>0,boost=powered&&w.exoBoost;
            gait+=Time.deltaTime*walking*8;for(int i=0;i<legs.Length;i++)legs[i].localRotation=Quaternion.Euler(Mathf.Sin(gait+i*Mathf.PI)*walking*16,0,0);
            if(first){float bob=Mathf.Sin(gait)*walking*.004f;left.localPosition=new Vector3(-.3f,-.32f+bob,.54f);right.localPosition=new Vector3(.3f,-.32f-bob,.54f);}
            else{left.localRotation=Quaternion.Euler(w.pitch*.65f,0,0);right.localRotation=Quaternion.Euler(w.pitch*.65f,0,0);}
            for(int i=0;i<fingers.Length;i++)fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,fingerRest[i]*Quaternion.Euler(heating?-9:6,0,0),Time.deltaTime*7);
            foreach(var flame in flames){var dir=aim-flame.transform.position;if(dir.sqrMagnitude>.01f)flame.transform.rotation=Quaternion.LookRotation(dir);float distance=Mathf.Min(dir.magnitude,ExosuitRules.Spec(suit).range);Plume(flame,heating&&effects>.05f,Color.white,18,suit==2?.15f:.105f,Mathf.Clamp(distance/18,.06f,.8f),3);}
            foreach(var jet in jets)Plume(jet,boost&&effects>.05f,new Color(.3f,.72f,1,.6f),7,suit==2?.15f:.12f,.22f,3);
            burn.volume=Mathf.Lerp(burn.volume,heating?.22f*effects:0,Time.deltaTime*10);thrust.volume=Mathf.Lerp(thrust.volume,boost?.2f*effects:0,Time.deltaTime*8);
        }
        void Release(){if(model!=null){model.SetActive(false);Destroy(model);}jets.Clear();if(particles!=null)Destroy(particles);if(soft!=null)Destroy(soft);if(heatClip!=null)Destroy(heatClip);if(boostClip!=null)Destroy(boostClip);}
        void OnDestroy(){Release();}
    }
}
