using UnityEngine;
namespace MeltAntarctica
{
    public sealed class MissionCentral : MonoBehaviour
    {
        Transform leftDoor,rightDoor;float opening;AudioSource doorSound,doorMechanics;float effects=1;StationAudioSettings audioSettings;
        public int DoorAudioStarts{get;private set;}public int DoorReversals{get;private set;}int doorDirection;
        public void SetEffects(float value){effects=value;}
        Font labelFont;Material labelMaterial;SectorDisplay[] displays;
        public void Generate(BetaWorld w)
        {
            audioSettings=StationAudioSettings.Load();
            var drive=new GameObject("Central door drive audio");drive.transform.SetParent(transform,false);drive.transform.localPosition=new Vector3(0,2,-13);doorSound=drive.AddComponent<AudioSource>();doorSound.clip=StationSounds.Door;doorSound.loop=true;doorSound.playOnAwake=false;doorSound.spatialBlend=1;doorSound.minDistance=2;doorSound.maxDistance=13;doorSound.rolloffMode=AudioRolloffMode.Linear;
            doorMechanics=drive.AddComponent<AudioSource>();doorMechanics.playOnAwake=false;doorMechanics.spatialBlend=1;doorMechanics.minDistance=2;doorMechanics.maxDistance=13;doorMechanics.rolloffMode=AudioRolloffMode.Linear;
            labelFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");string characters="0123456789 / CENTRAL DE MISSÃO OPERAÇÃO DEGELO CHEFIA RELATÓRIOS AO FUNDO ·";for(int i=1;i<=7;i++)characters+=CentralLayout.Title((CentralStation)i);labelFont.RequestCharactersInTexture(characters,48,FontStyle.Normal);
            labelMaterial=new Material(Shader.Find("Melt Antarctica/World Text"));labelMaterial.SetTexture("_MainTex",labelFont.material.mainTexture);Font.textureRebuilt+=RefreshFont;
            var structure=BetaWorld.Material("Central painted panels",new Color(.18f,.28f,.34f),.45f);
            var floor=BetaWorld.Material("Central steel floor",new Color(.12f,.17f,.21f),.35f);
            VisualStyle.Finish(floor,1);
            var glazing=BetaWorld.Material("Polar glazing",new Color(.08f,.25f,.32f),.85f);
            var ceiling=BetaWorld.Material("Central interior ivory",new Color(.64f,.72f,.75f));
            w.Shape(PrimitiveType.Cube,"Central floor",new Vector3(0,.175f,-24),new Vector3(28,.35f,22),floor,true,transform);
            w.Shape(PrimitiveType.Cube,"Central roof",new Vector3(0,5.85f,-24),new Vector3(28.8f,.3f,22.8f),structure,true,transform);
            w.Shape(PrimitiveType.Cube,"Roof snow",new Vector3(0,6.1f,-24),new Vector3(29,.25f,23),w.snow,false,transform);
            w.Shape(PrimitiveType.Cube,"Rear wall",new Vector3(0,3,-35),new Vector3(28,5.6f,.4f),structure,true,transform);
            foreach(float x in new[]{-14f,14f}) {
                w.Shape(PrimitiveType.Cube,"Side wall",new Vector3(x,3,-24),new Vector3(.4f,5.6f,22),structure,true,transform);
                for(int i=0;i<5;i++)w.Shape(PrimitiveType.Cube,"Interior support",new Vector3(x*.96f,3,-32+i*4),new Vector3(.22f,5.5f,.22f),w.orange,false,transform);
            }
            foreach(float x in new[]{-8f,8f}) {
                w.Shape(PrimitiveType.Cube,"Front wall",new Vector3(x,3,-13),new Vector3(12,5.6f,.4f),structure,true,transform);
                w.Shape(PrimitiveType.Cube,"Front window",new Vector3(x,3.4f,-12.76f),new Vector3(8,1.5f,.08f),glazing,false,transform);
                w.Shape(PrimitiveType.Cube,"Window interior",new Vector3(x,3.4f,-13.25f),new Vector3(8,1.5f,.08f),w.metal,false,transform);
            }
            // Rounded exterior ribs, corner columns and illuminated entrance.
            foreach(float x in new[]{-13.6f,13.6f}) {
                w.Shape(PrimitiveType.Cylinder,"Rounded structural column",new Vector3(x,3,-13),new Vector3(.8f,2.9f,.8f),w.metal,true,transform);
                w.Shape(PrimitiveType.Capsule,"Roof side fairing",new Vector3(x,5.9f,-24),new Vector3(1.2f,6,1.2f),structure,false,transform).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            for(int rib=0;rib<9;rib++)foreach(float x in new[]{-14.23f,14.23f})
                w.Shape(PrimitiveType.Cylinder,"Exterior panel rib",new Vector3(x,3,-15-rib*2.2f),new Vector3(.16f,2.6f,.16f),w.metal,false,transform);
            w.Shape(PrimitiveType.Capsule,"Entrance canopy",new Vector3(0,5.9f,-11.8f),new Vector3(1.1f,3.2f,2.7f),w.orange,false,transform).transform.localRotation=Quaternion.Euler(0,0,90);
            w.Shape(PrimitiveType.Cube,"Door header",new Vector3(0,4.9f,-13),new Vector3(4,1.8f,.5f),w.orange,true,transform);
            leftDoor=w.Shape(PrimitiveType.Cube,"Automatic door left",new Vector3(-.95f,2.15f,-13),new Vector3(1.85f,3.6f,.2f),w.metal,true,transform).transform;
            rightDoor=w.Shape(PrimitiveType.Cube,"Automatic door right",new Vector3(.95f,2.15f,-13),new Vector3(1.85f,3.6f,.2f),w.metal,true,transform).transform;
            w.Shape(PrimitiveType.Cube,"Door stripe",new Vector3(0,0,-.6f),new Vector3(.08f,.8f,.2f),w.orange,false,leftDoor);
            w.Shape(PrimitiveType.Cube,"Door stripe",new Vector3(0,0,-.6f),new Vector3(.08f,.8f,.2f),w.orange,false,rightDoor);
            w.Shape(PrimitiveType.Cube,"Central sign board",new Vector3(0,6.8f,-12.8f),new Vector3(19,1.05f,.22f),w.metal,false,transform);
            Sign("CENTRAL DE MISSÃO  /  OPERAÇÃO DEGELO",new Vector3(0,6.8f,-12.6f),180,.15f,w.orange.color);
            Sign("CHEFIA · RELATÓRIOS AO FUNDO",new Vector3(0,4.6f,-33.6f),180,.08f,Color.white);
            for(int i=1;i<=7;i++) {
                var station=(CentralStation)i;var p=CentralLayout.Position(station);bool left=p.x<0,right=p.x>0;
                Color color=i==4?new Color(.25f,.65f,1):i==3?new Color(.25f,.85f,.48f):i==2?new Color(.95f,.64f,.12f):w.orange.color;
                var accent=BetaWorld.Material("Sector "+station,color,.35f);
                w.Shape(PrimitiveType.Cube,"Floor zone "+station,new Vector3(p.x,.365f,p.z),new Vector3(4,.025f,3.3f),accent,false,transform);
                Vector3 desk=left?p+Vector3.left*2:right?p+Vector3.right*2:p+Vector3.back*1.5f;
                desk.y=.9f;w.Shape(PrimitiveType.Cube,"Counter "+station,desk,new Vector3(left||right?1.2f:4,1.1f,left||right?3:1.1f),w.metal,true,transform);
                w.Shape(PrimitiveType.Cube,"Counter top",desk+Vector3.up*.65f,new Vector3(left||right?1.4f:4.2f,.12f,left||right?3.2f:1.3f),ceiling,true,transform);
                Vector3 screen=desk+Vector3.up*1.1f;var monitor=w.Shape(PrimitiveType.Cube,"Terminal display "+station,screen,new Vector3(left||right?.12f:2.8f,1,left||right?1.6f:.12f),w.cyan,false,transform);
                VisualStyle.Finish(monitor.GetComponent<Renderer>().sharedMaterial,2);
                // Sculpted console supports, physical controls and small status lamps.
                var pedestal=w.Shape(PrimitiveType.Cylinder,"Console pedestal",desk+Vector3.down*.1f,new Vector3(.7f,.5f,.7f),accent,false,transform);
                for(int button=0;button<4;button++) {
                    Vector3 bp=desk+new Vector3(left?.65f:right?-.65f:-.7f+button*.42f,.74f,left||right?-.6f+button*.4f:.45f);
                    w.Shape(PrimitiveType.Sphere,"Console control",bp,new Vector3(.13f,.04f,.13f),button==0?accent:w.cyan,false,transform);
                }
                Vector3 label=left?new Vector3(-12.5f,3.7f,p.z):right?new Vector3(12.5f,3.7f,p.z):new Vector3(0,3.8f,-34.6f);
                w.Shape(PrimitiveType.Cube,"Sector sign board",label+(left?Vector3.left:right?Vector3.right:Vector3.back)*.12f,left||right?new Vector3(.12f,.65f,4):new Vector3(6.8f,.65f,.12f),w.metal,false,transform);
                Sign(i.ToString("D2")+"  /  "+CentralLayout.Title(station),label,left?-90:right?90:180,left||right?.043f:.064f,Color.white);
                if(station==CentralStation.Shop)for(int k=0;k<3;k++) {
                    var mount=new GameObject("Equipment showcase "+k).transform;mount.SetParent(transform);mount.localPosition=desk+new Vector3(.3f,.8f,-.8f+k*.8f);mount.localRotation=Quaternion.Euler(0,90,0);EquipmentRig.BuildModel(w,mount,k,false);
                }
                if(station==CentralStation.Sales)w.Shape(PrimitiveType.Cube,"Recovery shipping crate",new Vector3(10.6f,.75f,-33),new Vector3(1.6f,.8f,1.2f),w.orange,true,transform);
                if(station==CentralStation.Collection)for(int k=0;k<3;k++)w.Shape(PrimitiveType.Sphere,"Archive recovered sample",desk+new Vector3(-.35f,1,-.8f+k*.8f),Vector3.one*.25f,w.cyan,false,transform);
            }
            for(int i=0;i<3;i++) {
                float z=-18-i*6;w.Shape(PrimitiveType.Cube,"Ceiling light housing",new Vector3(0,5.55f,z),new Vector3(10,.14f,.55f),ceiling,false,transform);
                var light=new GameObject("Interior light").AddComponent<Light>();light.transform.SetParent(transform);light.transform.localPosition=new Vector3(0,4.8f,z);light.type=LightType.Point;light.color=new Color(.82f,.91f,1);light.intensity=2.5f;light.range=12;light.shadows=LightShadows.None;
                w.Shape(PrimitiveType.Cube,"Aisle guide",new Vector3(0,.37f,z),new Vector3(.1f,.02f,4),w.orange,false,transform);
            }
            CentralFinish.Apply(w,transform);displays=GetComponentsInChildren<SectorDisplay>();
            var mast=w.Shape(PrimitiveType.Cylinder,"Central radio mast",new Vector3(-8,9,-28),new Vector3(.09f,3,.09f),w.metal,true,transform);
            w.Shape(PrimitiveType.Sphere,"Radio beacon",new Vector3(-8,12,-28),Vector3.one*.3f,w.orange,false,transform);
            IndustrialArt.BatchRigidChildren(transform,6);
        }
        void Sign(string text,Vector3 position,float yaw,float size,Color color)
        {
            if(!text.StartsWith("CENTRAL DE MISSÃO"))return;
            var g=new GameObject(text);g.transform.SetParent(transform);g.transform.localPosition=position;g.transform.localRotation=Quaternion.Euler(0,yaw,0);var t=g.AddComponent<TextMesh>();t.text=text;t.fontSize=48;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.color=color;
            t.font=labelFont;g.GetComponent<Renderer>().sharedMaterial=labelMaterial;
        }
        void RefreshFont(Font font){if(font==labelFont&&labelMaterial!=null)labelMaterial.SetTexture("_MainTex",labelFont.material.mainTexture);}
        void OnDestroy(){Font.textureRebuilt-=RefreshFont;if(labelMaterial!=null)Destroy(labelMaterial);}
        public void BindDisplays(ExpeditionState state,int localId){foreach(var display in displays)display.Bind(state,localId);}
        public void AnimateDoor(Vector3 player)
        {
            float target=Vector3.Distance(player,new Vector3(0,1.25f,-13))<6?1:0;
            int direction=Mathf.Abs(target-opening)<.001f?0:target>opening?1:-1;
            if(direction!=0){
                if(doorDirection!=0&&doorDirection!=direction)DoorReversals++;
                if(doorDirection==0){doorSound.Play();doorMechanics.PlayOneShot(StationSounds.Unseal,(audioSettings==null?.24f:audioSettings.doorVolume)*effects*.7f);DoorAudioStarts++;}
                doorSound.pitch=direction>0?1:.86f;
                doorSound.volume=(audioSettings==null?.24f:audioSettings.doorVolume)*effects*(.45f+.55f*Mathf.Sin(opening*Mathf.PI));
            }else if(doorDirection!=0){doorSound.Stop();doorMechanics.PlayOneShot(StationSounds.Stop,(audioSettings==null?.24f:audioSettings.doorVolume)*effects*.7f);}
            doorDirection=direction;float previous=opening;opening=Mathf.MoveTowards(opening,target,Time.deltaTime*2.2f);
            if(opening!=previous){leftDoor.localPosition=new Vector3(-.95f-opening*2.1f,2.15f,-13);rightDoor.localPosition=new Vector3(.95f+opening*2.1f,2.15f,-13);}
        }
    }
}
