using UnityEngine;
namespace MeltAntarctica
{
    public sealed class EquipmentRig : MonoBehaviour
    {
        BetaWorld world;Transform model,fan,nozzle,valve;ParticleSystem jet,smoke;Light flameLight;AudioSource motor;int index;float age,trigger,reloadBlend;
        Material particleMaterial;
        Material smokeMaterial;AudioClip toolClip;Texture2D jetTexture;
        public void Configure(BetaWorld owner,int tool,AudioSource audio)
        {
            world=owner;index=tool;motor=audio;age=0;trigger=0;
            if(model!=null){model.gameObject.SetActive(false);Destroy(model.gameObject);}if(jet!=null){jet.gameObject.SetActive(false);Destroy(jet.gameObject);}if(smoke!=null){smoke.gameObject.SetActive(false);Destroy(smoke.gameObject);}if(flameLight!=null)Destroy(flameLight.gameObject);
            jet=null;smoke=null;flameLight=null;
            motor.Stop();Release();
            model=new GameObject("Tool model").transform;model.SetParent(transform,false);BuildModel(world,model,index,true);fan=model.Find("Fan");nozzle=model.Find("Emitter socket");valve=model.Find("Valve");
            toolClip=ExpeditionAudio.Tool(index);motor.clip=toolClip;motor.loop=true;motor.Play();motor.volume=0;
            particleMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(particleMaterial);if(index==4)particleMaterial.SetInt("_DstBlend",1);
            jetTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);pixels[y*32+x]=new Color(1,1,1,a*a);}jetTexture.SetPixels(pixels);jetTexture.Apply();particleMaterial.SetTexture("_BaseMap",jetTexture);
            jet=Emitter("Tool jet",index==4?400:180,particleMaterial);
            if(index==4){smokeMaterial=new Material(particleMaterial);smokeMaterial.SetInt("_DstBlend",10);smoke=Emitter("Combustion smoke",70,smokeMaterial);smoke.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;var smokeColor=smoke.colorOverLifetime;smokeColor.enabled=false;flameLight=new GameObject("Flame illumination").AddComponent<Light>();flameLight.transform.SetParent(transform,false);flameLight.color=new Color(1,.38f,.08f);flameLight.range=3.5f;flameLight.shadows=LightShadows.None;}
        }
        ParticleSystem Emitter(string name,int max,Material material)
        {
            var g=new GameObject(name);g.transform.SetParent(transform,false);var ps=g.AddComponent<ParticleSystem>();var main=ps.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=max;main.startLifetime=.5f;main.startSize=.1f;
            var e=ps.emission;e.rateOverTime=0;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=index==4?8:12;shape.radius=.035f;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.sortMode=ParticleSystemSortMode.Distance;
            renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=index==4?2.2f:1.2f;renderer.velocityScale=.035f;
            var noise=ps.noise;noise.enabled=true;noise.strength=index==4?.28f:.055f;noise.frequency=.6f;noise.scrollSpeed=1.3f;
            var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(index==4?new[]{new GradientColorKey(new Color(1,.94f,.5f),0),new GradientColorKey(new Color(1,.35f,.025f),.35f),new GradientColorKey(new Color(.45f,.055f,.01f),1)}:new[]{new GradientColorKey(new Color(.88f,.75f,.43f),0),new GradientColorKey(new Color(.8f,.91f,1),1)},new[]{new GradientAlphaKey(index==4?.8f:.14f,0),new GradientAlphaKey(0,1)});color.color=gradient;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.45f,1),new Keyframe(1,.5f)));return ps;
        }
        public void Animate(bool use,bool reload,float walking,float range,float radius,Vector3 aim,float effects)
        {
            if(!gameObject.activeInHierarchy)return;
            age+=Time.deltaTime;trigger=Mathf.MoveTowards(trigger,use?1:0,Time.deltaTime*9);reloadBlend=Mathf.MoveTowards(reloadBlend,reload?1:0,Time.deltaTime*4);
            float lift=1-Mathf.SmoothStep(0,1,age/.3f),vibrate=Mathf.Sin(Time.time*(index==4?19:42))*trigger*(index==4?.005f:.002f);
            transform.localPosition=new Vector3(index==4?.33f:.27f,(index==4?-.28f:-.25f)-lift*.42f-reloadBlend*.12f+Mathf.Sin(Time.time*9)*walking*.005f,index==4?.65f:.53f)+Vector3.up*vibrate;
            transform.localRotation=Quaternion.Euler(2+reloadBlend*32+Mathf.Sin(Time.time*7)*walking*.6f,Mathf.Sin(Time.time*5)*walking, -reloadBlend*28);
            if(fan!=null)fan.Rotate(0,0,Time.deltaTime*(use?2400:120),Space.Self);
            if(valve!=null)valve.localRotation=Quaternion.Euler(0,0,-reloadBlend*120+trigger*20);
            motor.volume=Mathf.Lerp(motor.volume,use?.24f*effects:0,Time.deltaTime*9);motor.pitch=Mathf.Lerp(motor.pitch,reload?.7f:1,Time.deltaTime*6);
            Vector3 origin=nozzle.position,dir=aim-origin;if(dir.sqrMagnitude<1)dir=transform.forward;jet.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(dir.normalized));
            float speed=Mathf.Max(index==4?12:8,range/1.25f);var main=jet.main;main.startSpeed=speed;main.startLifetime=Mathf.Clamp(Mathf.Min(range,dir.magnitude)/speed,.08f,1.25f);main.startSize=new ParticleSystem.MinMaxCurve(index==4?.13f:.035f,index==4?.42f:.09f+index*.025f);var shape=jet.shape;shape.angle=Mathf.Clamp(Mathf.Atan(radius/Mathf.Max(2,dir.magnitude))*Mathf.Rad2Deg,3,28);
            if(use){if(!jet.isPlaying)jet.Play();jet.Emit(index==4?5:2);}
            if(smoke!=null){smoke.transform.SetPositionAndRotation(origin+dir.normalized*.8f,Quaternion.Euler(-75,0,0));var s=smoke.main;s.startColor=new Color(.19f,.19f,.2f,.1f);s.startSize=.25f;s.startSpeed=.8f;s.startLifetime=1.2f;if(use){if(!smoke.isPlaying)smoke.Play();smoke.Emit(1);}}
            if(flameLight!=null){flameLight.transform.position=origin+dir.normalized*.5f;flameLight.intensity=trigger*(1.4f+.25f*Mathf.Sin(Time.time*37));}
        }
        void Release(){if(toolClip!=null)Destroy(toolClip);if(particleMaterial!=null)Destroy(particleMaterial);if(smokeMaterial!=null)Destroy(smokeMaterial);if(jetTexture!=null)Destroy(jetTexture);}
        void OnDestroy(){Release();}
        public static void BuildModel(BetaWorld w,Transform parent,int index,bool hands)
        {
            var pro=w.professional;var red=w.heatRed;
            var color=index==0?w.snow:index==1?pro:index==2?w.orange:index==3?red:w.orange;
            float size=index==1?1.32f:index==4?1.5f:1;parent.localScale=Vector3.one*size;
            VisualStyle.Shell(w,"Insulated body",Vector3.zero,index==4?.43f:.28f,index==0?.075f:index==1?.085f:.07f,color,parent);
            var grip=w.Shape(PrimitiveType.Capsule,"Ergonomic rubber grip",new Vector3(0,-.12f,-.04f),new Vector3(.07f,.1f,.08f),w.dark,false,parent);grip.transform.localRotation=Quaternion.Euler(-14,0,0);
            VisualStyle.Shell(w,"Nozzle",new Vector3(0,0,index==4?.22f:.15f),.11f,.053f,w.metal,parent);
            VisualStyle.Shell(w,"Dark outlet",new Vector3(0,0,index==4?.277f:.207f),.005f,.034f,w.dark,parent);
            VisualStyle.Shell(w,"Rear intake bezel",new Vector3(0,0,-.14f),.035f,.058f,w.metal,parent);
            for(int band=0;band<3;band++)VisualStyle.Shell(w,"Nozzle cooling ring",new Vector3(0,0,.12f+band*.025f),.012f,.057f,w.dark,parent);
            w.Shape(PrimitiveType.Sphere,"Status lamp",new Vector3(.025f,.063f,-.025f),Vector3.one*.018f,w.cyan,false,parent);
            var socket=new GameObject("Emitter socket").transform;socket.SetParent(parent,false);socket.localPosition=new Vector3(0,0,index==4?.28f:.21f);
            var rotor=new GameObject("Fan").transform;rotor.SetParent(parent,false);rotor.localPosition=new Vector3(0,0,-.125f);
            for(int i=0;i<4;i++){var blade=w.Shape(PrimitiveType.Cube,"Fan blade",Vector3.zero,new Vector3(.09f,.015f,.015f),w.metal,false,rotor);blade.transform.localRotation=Quaternion.Euler(0,0,i*45);}
            for(int i=0;i<3+index;i++)w.Shape(PrimitiveType.Cube,"Cooling vents",new Vector3(.063f,.018f,-.075f+i*.035f),new Vector3(.015f,.055f,.012f),index==1?w.cyan:w.dark,false,parent);
            w.Shape(PrimitiveType.Cube,"Power switch",new Vector3(.05f,-.06f,-.02f),new Vector3(.023f,.04f,.035f),w.orange,false,parent);
            if(index>=2)w.Shape(PrimitiveType.Cube,"Valve",new Vector3(.08f,.06f,-.09f),new Vector3(.07f,.018f,.018f),w.orange,false,parent);
            if(index>=2){w.Shape(PrimitiveType.Sphere,"Thermal shield",new Vector3(0,.06f,.04f),new Vector3(.19f,.025f,.16f),w.metal,false,parent);w.Shape(PrimitiveType.Sphere,"Energy chamber",new Vector3(-.085f,-.015f,-.07f),Vector3.one*.1f,w.cyan,false,parent);}
            if(index==4)for(int i=0;i<2;i++){w.Shape(PrimitiveType.Cylinder,"Fuel cylinder",new Vector3(i==0?-.12f:.12f,-.1f,-.14f),new Vector3(.075f,.16f,.075f),i==0?w.orange:w.metal,false,parent);w.Shape(PrimitiveType.Cylinder,"Tank band",new Vector3(i==0?-.12f:.12f,-.1f,-.14f),new Vector3(.08f,.025f,.08f),w.dark,false,parent);}
            if(hands){w.Shape(PrimitiveType.Capsule,"Insulated glove",new Vector3(.02f,-.14f,-.055f),new Vector3(.08f,.06f,.1f),w.metal,false,parent);var arm=w.Shape(PrimitiveType.Cylinder,"Expedition sleeve",new Vector3(.06f,-.24f,-.12f),new Vector3(.075f,.11f,.075f),w.orange,false,parent);arm.transform.localRotation=Quaternion.Euler(38,0,-15);}
            if(hands&&index==4)w.Shape(PrimitiveType.Capsule,"Support glove",new Vector3(-.11f,-.05f,.12f),new Vector3(.08f,.06f,.1f),w.metal,false,parent);
            foreach(var r in parent.GetComponentsInChildren<Renderer>())r.shadowCastingMode=hands?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
