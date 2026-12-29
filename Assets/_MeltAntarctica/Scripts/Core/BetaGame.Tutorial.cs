using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MeltAntarctica
{
    // First steps: one small goal at a time under the money, a light on the thing it talks about, and then nothing more in
    // that expedition. It never holds the player back.
    public sealed partial class BetaGame
    {
        const float TutorialTick=1.4f,TutorialGoodbye=6,TutorialHold=.8f;const int TutorialRing=30;
        TutorialStep tutorialStep;bool tutorialShown,tutorialStarted,tutorialIceFound,tutorialLast;int tutorialBasics,tutorialIceCell;string tutorialDone="";
        float tutorialDoneUntil,tutorialSince,tutorialWalked,tutorialTurned,tutorialRecharged,tutorialRead,tutorialSkip,tutorialYaw,tutorialPitch,tutorialEnergy,nextTutorialIce;
        Vector3 tutorialIce,tutorialAt;readonly Vector3[] tutorialRing=new Vector3[TutorialRing];GUIStyle tutorialTitle,tutorialKey,tutorialSmall;
        void ResetTutorial(){tutorialShown=tutorialStarted=tutorialIceFound=tutorialLast=false;tutorialBasics=0;tutorialDoneUntil=nextTutorialIce=tutorialWalked=tutorialTurned=tutorialRecharged=tutorialRead=tutorialSkip=0;}
        // The tutorial belongs to the expedition: each one shows it until its first purchase. Versions 1 and 2 also turned
        // it off by themselves (a save file on disk, completed once), so an old "off" does not mean the player asked for it.
        void PrepareTutorial(){if(settings.tutorialVersion>2)return;settings.tutorialVersion=3;settings.tutorial=Tutorial.On;}
        // Kept with the expedition, so Continue goes on from the same step. In someone else's room it only lives here.
        void SetTutorialBasics(int value){tutorialBasics=value;var mine=session.authority?.Player(session.localId);if(mine!=null)mine.tutorial=value;}
        void UpdateTutorial(Worker me)
        {
            if(demoMode||smoke||exoSpectator||settings.tutorial==Tutorial.Off){tutorialShown=false;return;}
            if(!tutorialStarted){tutorialStarted=true;SetTutorialBasics(Tutorial.Resume(me));tutorialAt=body.transform.position;tutorialYaw=yaw;tutorialPitch=pitch;tutorialEnergy=me.energy;tutorialSince=Time.unscaledTime;}
            if(tutorialShown){
                WatchBasics(me);
                bool hold=panel==""&&Keyboard.current!=null&&Keyboard.current.tKey.isPressed;tutorialSkip=hold?tutorialSkip+Time.unscaledDeltaTime:0;
                if(tutorialSkip>=TutorialHold){SkipTutorial();return;}
            }
            var step=Tutorial.Step(session.snapshot,me,tutorialBasics);if(step==TutorialStep.Done&&!tutorialShown)return;
            if(tutorialShown&&step>tutorialStep){
                tutorialLast=step==TutorialStep.Done;tutorialDone=TutorialTitle(tutorialStep,me);tutorialDoneUntil=Time.unscaledTime+(tutorialLast?TutorialGoodbye:TutorialTick);
                // The payment and the purchase already have their own sound.
                if(tutorialStep<TutorialStep.Report)feedback.PlayOneShot(StationSounds.Confirm,(stationAudio==null?.2f:stationAudio.confirmationVolume)*settings.effects);
            }
            if(!tutorialShown||step!=tutorialStep)tutorialSince=Mathf.Max(Time.unscaledTime,tutorialDoneUntil);
            tutorialStep=step;tutorialShown=step!=TutorialStep.Done;
            if(step==TutorialStep.Melt&&Time.unscaledTime>=nextTutorialIce){nextTutorialIce=Time.unscaledTime+.5f;UpdateTutorialIce();}
        }
        void SkipTutorial(){SetTutorialBasics(Tutorial.Skipped);tutorialShown=false;tutorialDoneUntil=0;}
        void WatchBasics(Worker me)
        {
            var at=body.transform.position;float moved=Vector3.Distance(new Vector3(at.x,0,at.z),new Vector3(tutorialAt.x,0,tutorialAt.z));tutorialAt=at;
            float turned=Mathf.Abs(Mathf.DeltaAngle(tutorialYaw,yaw))+Mathf.Abs(pitch-tutorialPitch);tutorialYaw=yaw;tutorialPitch=pitch;
            float gained=me.energy-tutorialEnergy;tutorialEnergy=me.energy;bool done=false;
            if(tutorialStep==TutorialStep.Move){if(moved<2)tutorialWalked+=moved;tutorialTurned+=turned;done=tutorialWalked>=Tutorial.WalkMetres&&tutorialTurned>=Tutorial.TurnDegrees;}
            else if(tutorialStep==TutorialStep.Melt)done=me.meltedVolume>=Tutorial.FirstMelt;
            else if(tutorialStep==TutorialStep.Recharge){if(me.reload&&gained>0)tutorialRecharged+=gained;done=me.reload&&me.energy>=ToolRules.Capacity(me.Level(4))-.5f||tutorialRecharged>=Tutorial.RechargeAmount;}
            else if(tutorialStep==TutorialStep.Map){if(panel==""&&Time.unscaledTime>=tutorialSince)tutorialRead+=Time.unscaledDeltaTime;done=tutorialRead>=Tutorial.MapSeconds;}
            if(done)SetTutorialBasics((int)tutorialStep+1);
        }
        float TutorialProgress(Worker me)
        {
            switch(tutorialStep){
                case TutorialStep.Move:return (Mathf.Clamp01(tutorialWalked/Tutorial.WalkMetres)+Mathf.Clamp01(tutorialTurned/Tutorial.TurnDegrees))/2;
                case TutorialStep.Melt:return Mathf.Clamp01((float)(me.meltedVolume/Tutorial.FirstMelt));
                case TutorialStep.Recharge:return Mathf.Clamp01(Mathf.Max(tutorialRecharged/Tutorial.RechargeAmount,me.reload?me.energy/ToolRules.Capacity(me.Level(4)):0));
                case TutorialStep.Map:return Mathf.Clamp01(tutorialRead/Tutorial.MapSeconds);
                case TutorialStep.Earn:return Mathf.Clamp01(Tutorial.Earned(me,session.snapshot.infiniteMoney)/(float)Mathf.Max(1,Tutorial.Goal(me)));
                default:return -1;
            }
        }
        string TutorialTitle(TutorialStep step,Worker me)
        {
            switch(step){
                case TutorialStep.Move:return Text("Ande e olhe em volta","Walk and look around");
                case TutorialStep.Melt:return Text("Derreta a neve marcada","Melt the marked snow");
                case TutorialStep.Recharge:return Text("Recarregue a bateria","Recharge the battery");
                case TutorialStep.Map:return Text("Conheça o mapa","Get to know the map");
                case TutorialStep.Earn:return Text("Junte $ ","Earn $ ")+Tutorial.Goal(me)+Text(" derretendo"," by melting");
                case TutorialStep.Report:return Text("Envie o relatório e receba","Send the report and get paid");
                default:return Text("Compre sua primeira melhoria","Buy your first upgrade");
            }
        }
        string TutorialHint(Worker me,out string keys)
        {
            keys="";bool low=me.exosuit==0&&me.energy<15;
            switch(tutorialStep){
                case TutorialStep.Move:keys="W A S D";return Text("e o mouse para olhar","and the mouse to look");
                case TutorialStep.Recharge:keys="R";return Text("Segure para encher. Sem bateria, nada derrete.","Hold to refill. No battery, no melting.");
                case TutorialStep.Map:return Text("Você é a seta. A % mostra quanto da zona já derreteu.","You are the arrow. The % is how much of the zone has melted.");
                case TutorialStep.Report:keys="E";return Text("No computador de relatórios, dentro da base.","At the reports computer, inside the base.");
                case TutorialStep.Buy:keys="E";return Text("No computador de equipamentos, no fundo da base.","At the equipment computer, at the back of the base.");
            }
            if(low){keys="R";return Text("Bateria fraca: segure para recarregar.","Low battery: hold to recharge.");}
            if(tutorialStep==TutorialStep.Earn)return Text("O valor a receber cresce aqui em cima: $ ","The amount to be paid grows above: $ ")+Mathf.Min(Tutorial.Goal(me),Tutorial.Earned(me,session.snapshot.infiniteMoney))+" / "+Tutorial.Goal(me);
            keys=Text("Botão esquerdo","Left button");return Text("Segure mirando no círculo.","Hold, aiming at the circle.");
        }
        // One marked spot at a time: it only moves when its ice is gone or the player has walked away from it.
        void UpdateTutorialIce()
        {
            var volume=session.snapshot.volume;if(volume==null){tutorialIceFound=false;return;}
            var here=body.transform.position;bool inside=CentralLayout.Contains(here);
            if(tutorialIceFound&&DrawnIce(volume,tutorialIceCell)&&(inside||Vector3.Distance(here,tutorialIce)<16))return;
            var from=inside?new Vector3(0,0,-9):here+body.transform.forward*3;tutorialIceFound=FindTutorialIce(volume,from,out tutorialIceCell);if(!tutorialIceFound)return;
            var c=VolumeWorld.Center(tutorialIceCell);tutorialIce=new Vector3(c.x,c.y+.6f,c.z);
            // The circle lies on the surface as drawn, bumps included.
            for(int i=0;i<TutorialRing;i++){
                float a=i*Mathf.PI*2/TutorialRing;var p=tutorialIce+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*1.3f;
                tutorialRing[i]=Physics.Raycast(p+Vector3.up*3,Vector3.down,out var hit,6,~0,QueryTriggerInteraction.Ignore)?hit.point+Vector3.up*.06f:p;
            }
        }
        static bool DrawnIce(VolumeWorld volume,int id){var mass=volume.Get(id);return mass.Total>0&&volume.NodeDensity(id,mass)>=.5f;}
        static bool FindTutorialIce(VolumeWorld volume,Vector3 from,out int cell)
        {
            cell=-1;int cx=Mathf.FloorToInt(from.x-IceLandscape.MinX),cz=Mathf.FloorToInt(from.z-IceLandscape.Front);
            for(int r=0;r<=40;r++){
                float best=float.MaxValue;
                for(int dz=-r;dz<=r;dz++)for(int dx=-r;dx<=r;dx+=Mathf.Abs(dz)==r||r==0?1:2*r){
                    int x=cx+dx,z=cz+dz;if(x<0||z<0||x>=VolumeWorld.NX||z>=VolumeWorld.NZ||MapZones.OfColumn(z*VolumeWorld.NX+x)<0||dx*dx+dz*dz>=best)continue;
                    for(int y=VolumeWorld.NY-1;y>=0;y--){int id=VolumeWorld.Id(x,y,z);if(!DrawnIce(volume,id))continue;best=dx*dx+dz*dz;cell=id;break;}
                }
                if(best<float.MaxValue)return true;
            }
            return false;
        }
        // The computer itself, wherever the base puts it.
        Vector3 TutorialComputer(CentralStation station)
        {
            var desk=world.central==null?null:world.central.transform.Find("Command assembly "+station);
            return desk!=null?desk.TransformPoint(new Vector3(-.1f,2.13f,-.29f)):CentralLayout.Position(station)+Vector3.up;
        }
        bool TutorialTarget(out Vector3 target)
        {
            target=tutorialIce;if(tutorialStep==TutorialStep.Melt)return tutorialIceFound;
            if(tutorialStep<TutorialStep.Report)return false;
            target=TutorialComputer(tutorialStep==TutorialStep.Report?CentralStation.Reports:CentralStation.Shop);return true;
        }
        void DrawTutorial(Worker me)
        {
            bool done=Time.unscaledTime<tutorialDoneUntil;if(!tutorialShown&&!done)return;
            if(tutorialTitle==null){
                tutorialTitle=new GUIStyle(bodyStyle){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=false};tutorialSmall=new GUIStyle(small){fontSize=11,wordWrap=false,alignment=TextAnchor.MiddleRight};
                tutorialKey=new GUIStyle(small){fontSize=13,fontStyle=FontStyle.Bold,wordWrap=false,alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
            }
            MapArt();Color orange=new Color(1,.4f,.15f),aqua=new Color(.27f,.9f,.89f),dim=new Color(.2f,.3f,.36f);
            // Each new step slides in from the side.
            float slide=done?0:1-Mathf.Clamp01((Time.unscaledTime-tutorialSince)/.35f),x=24-60*slide*slide,y=192+28*Mathf.Max(0,session.snapshot.players.Length-1),height=done?74:136;
            Box(new Rect(x,y,360,height),new Color(.025f,.065f,.1f,.94f));Box(new Rect(x,y,4,height),done?aqua:orange);
            int steps=(int)TutorialStep.Done,current=done&&tutorialLast?steps:(int)tutorialStep;
            GUI.color=done?aqua:orange;GUI.Label(new Rect(x+18,y+9,120,18),"TUTORIAL",small);GUI.color=Color.white;
            float beat=.65f+.35f*Mathf.Sin(Time.unscaledTime*5);
            for(int i=0;i<steps;i++)Box(new Rect(x+176+i*24,y+15,19,5),i<current?aqua:i==current&&!done?new Color(orange.r,orange.g,orange.b,beat):dim);
            if(done){
                GUI.color=aqua;GUI.Label(new Rect(x+18,y+32,335,28),tutorialLast?Text("Tutorial concluído. Boa expedição!","Tutorial complete. Good luck out there!"):"✓  "+tutorialDone,tutorialTitle);GUI.color=Color.white;return;
            }
            GUI.Label(new Rect(x+18,y+31,335,28),TutorialTitle(tutorialStep,me),tutorialTitle);
            string hint=TutorialHint(me,out string keys);float at=x+18;
            if(keys!="")foreach(string key in tutorialStep==TutorialStep.Move?keys.Split(' '):new[]{keys})at+=DrawKey(at,y+62,key)+5;
            if(at>x+18)at+=5;GUI.Label(new Rect(at,y+(keys==""?60:64),x+350-at,38),hint,small);
            float progress=TutorialProgress(me);if(progress>=0)Bar(x+18,y+103,324,progress,aqua);
            GUI.color=new Color(1,1,1,.6f);GUI.Label(new Rect(x+142,y+113,200,18),Text("Segure T para pular","Hold T to skip"),tutorialSmall);GUI.color=Color.white;
            if(tutorialSkip>0)Box(new Rect(x,y+height-3,360*Mathf.Clamp01(tutorialSkip/TutorialHold),3),orange);
            // What the step talks about lights up on the screen itself.
            if(tutorialStep==TutorialStep.Recharge)PulseFrame(new Rect(36,134,312,20));
            else if(tutorialStep==TutorialStep.Map)PulseFrame(new Rect(1008,24,248,332));
            else if(tutorialStep==TutorialStep.Earn)PulseFrame(new Rect(34,153,342,25));
            if(tutorialStep==TutorialStep.Melt&&tutorialIceFound)DrawTutorialRing();
            if(TutorialTarget(out var target))DrawTutorialLight(target);
        }
        // Inside the computers, the button of the current step.
        void DrawTutorialButton(Worker me)
        {
            if(!tutorialShown||me==null)return;
            if(panel=="report"&&tutorialStep==TutorialStep.Report)PulseFrame(new Rect(414,384,712,51));
            if(panel=="shop"&&tutorialStep==TutorialStep.Buy)PulseFrame(new Rect(1034,268,142,51));
        }
        float DrawKey(float x,float y,string key)
        {
            float width=Mathf.Max(26,tutorialKey.CalcSize(new GUIContent(key)).x+14);
            Box(new Rect(x,y,width,26),new Color(.55f,.68f,.75f));Box(new Rect(x+1,y+1,width-2,22),new Color(.1f,.2f,.27f));GUI.Label(new Rect(x,y,width,24),key,tutorialKey);return width;
        }
        void PulseFrame(Rect r)
        {
            float beat=.5f+.5f*Mathf.Sin(Time.unscaledTime*5),grow=2*beat;var color=new Color(1,.4f,.15f,.45f+.55f*beat);r=new Rect(r.x-grow,r.y-grow,r.width+2*grow,r.height+2*grow);
            Box(new Rect(r.x,r.y,r.width,2),color);Box(new Rect(r.x,r.yMax-2,r.width,2),color);Box(new Rect(r.x,r.y+2,2,r.height-4),color);Box(new Rect(r.xMax-2,r.y+2,2,r.height-4),color);
        }
        void DrawTutorialRing()
        {
            var old=GUI.color;
            for(int i=0;i<TutorialRing;i++){
                var at=view.WorldToViewportPoint(tutorialRing[i]);if(at.z<.3f||at.z>45)continue;
                float size=Mathf.Clamp(70/at.z,3,14),lit=.45f+.55f*Mathf.Repeat(i/(float)TutorialRing*3-Time.unscaledTime*.8f,1);
                GUI.color=new Color(1,.4f,.15f,lit);GUI.DrawTexture(new Rect(at.x*1280-size/2,(1-at.y)*720-size/2,size,size),mapCircle);
            }
            GUI.color=old;
        }
        void DrawTutorialLight(Vector3 target)
        {
            // Close enough to see the thing itself: the light would only be in the way.
            float distance=Vector3.Distance(target,view.transform.position);if(distance<(tutorialStep==TutorialStep.Melt?5:2.5f))return;
            MapArt();MiniStyles();EnsureMinimap();Color orange=new Color(1,.4f,.15f);float beat=Mathf.Repeat(Time.unscaledTime*.8f,1);var old=GUI.color;
            var local=view.transform.InverseTransformPoint(target);var at=view.WorldToViewportPoint(target);var spot=new Vector2(at.x*1280,(1-at.y)*720);
            if(local.z>0&&spot.x>280&&spot.x<1000&&spot.y>130&&spot.y<600){
                float halo=16+30*beat;GUI.color=new Color(orange.r,orange.g,orange.b,.55f*(1-beat));GUI.DrawTexture(new Rect(spot.x-halo/2,spot.y-halo/2,halo,halo),mapCircle);
                GUI.color=new Color(.03f,.08f,.12f,.9f);GUI.DrawTexture(new Rect(spot.x-8,spot.y-8,16,16),mapCircle);GUI.color=orange;GUI.DrawTexture(new Rect(spot.x-6,spot.y-6,12,12),mapCircle);
                GUI.color=Color.white;GUI.Label(new Rect(spot.x-30,spot.y+12,60,20),Mathf.RoundToInt(distance)+" m",miniNorth);
            }else{
                // Out of sight: an arrow on the side to turn to.
                var side=new Vector2(local.x,-local.y);if(local.z<=0)side=new Vector2(local.x>=0?1:-1,0);if(side.sqrMagnitude<.0001f)side=Vector2.right;side.Normalize();
                float reach=Mathf.Min(360/Mathf.Max(.0001f,Mathf.Abs(side.x)),230/Mathf.Max(.0001f,Mathf.Abs(side.y)));var edge=new Vector2(640,360)+side*reach;float size=30+4*Mathf.Sin(beat*Mathf.PI*2);
                Turned(miniArrow,new Rect(edge.x-size/2,edge.y-size/2,size,size),edge,Mathf.Atan2(side.x,-side.y)*Mathf.Rad2Deg,orange);
            }
            GUI.color=old;
        }
    }
}
