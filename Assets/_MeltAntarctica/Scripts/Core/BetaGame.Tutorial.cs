using System;
using UnityEngine;
namespace MeltAntarctica
{
    // First steps: one small goal under the money, a light on the thing it talks about, and then nothing ever again.
    public sealed partial class BetaGame
    {
        const float TutorialTick=1.6f;
        TutorialStep tutorialStep;bool tutorialShown;string tutorialDone="";float tutorialDoneUntil,nextTutorialIce;Vector3 tutorialIce;bool tutorialIceFound;GUIStyle tutorialTitle;
        void ResetTutorial(){tutorialShown=tutorialIceFound=false;tutorialDoneUntil=nextTutorialIce=0;}
        // Version 1 turned the tips off for anyone with a save file, even an empty one. A save says nothing about the
        // player: the tips show in any expedition still without its first purchase, until one is made or they are turned off.
        void PrepareTutorial(){if(settings.tutorialVersion>1)return;settings.tutorialVersion=2;settings.tutorial=Tutorial.On;}
        void SetTutorial(int value){settings.tutorial=value;try{WriteSettings();}catch(Exception e){Debug.LogException(e);}}
        void UpdateTutorial(Worker me)
        {
            if(demoMode||smoke||exoSpectator||settings.tutorial==Tutorial.Finished){tutorialShown=false;return;}
            var step=Tutorial.Step(session.snapshot,me);
            // An expedition already past the first purchase shows nothing and leaves the tips for a later one.
            if(step==TutorialStep.Done&&!tutorialShown)return;
            if(tutorialShown&&step>tutorialStep){
                tutorialDone=TutorialTitle(tutorialStep);tutorialDoneUntil=Time.unscaledTime+TutorialTick;
                // The payment and the purchase already have their own sound.
                if(tutorialStep==TutorialStep.Melt)feedback.PlayOneShot(StationSounds.Confirm,(stationAudio==null?.2f:stationAudio.confirmationVolume)*settings.effects);
            }
            tutorialStep=step;tutorialShown=step!=TutorialStep.Done;if(!tutorialShown){SetTutorial(Tutorial.Finished);return;}
            if(step==TutorialStep.Melt&&Time.unscaledTime>=nextTutorialIce){nextTutorialIce=Time.unscaledTime+.5f;tutorialIceFound=FindTutorialIce(out tutorialIce);}
        }
        string TutorialTitle(TutorialStep step)=>step==TutorialStep.Melt?Text("Derreta neve e gelo lá fora","Melt snow and ice outside"):step==TutorialStep.Report?Text("Envie o relatório e receba","Send the report and get paid"):Text("Compre sua primeira melhoria","Buy your first upgrade");
        string TutorialHint(Worker me)
        {
            if(tutorialStep==TutorialStep.Report)return Text("Computador de relatórios, na base · tecla E","Reports computer, at base · E key");
            if(tutorialStep==TutorialStep.Buy)return Text("Computador de equipamentos, na base · tecla E","Equipment computer, at base · E key");
            if(me.exosuit==0&&me.energy<15)return Text("Bateria fraca: segure R para recarregar","Low battery: hold R to recharge");
            int goal=Tutorial.Goal(me);return Text("Segure o botão esquerdo do mouse · $ ","Hold the left mouse button · $ ")+Mathf.Min(goal,Tutorial.Earned(me,session.snapshot.infiniteMoney))+" / "+goal;
        }
        // Nearest ice that is still drawn: around the player, or in front of the door while they are inside.
        bool FindTutorialIce(out Vector3 point)
        {
            point=default;var volume=session.snapshot.volume;if(volume==null)return false;
            var from=CentralLayout.Contains(body.transform.position)?new Vector3(0,0,-9):body.transform.position;
            int cx=Mathf.FloorToInt(from.x-IceLandscape.MinX),cz=Mathf.FloorToInt(from.z-IceLandscape.Front);
            for(int r=0;r<=40;r++){
                float best=float.MaxValue;
                for(int dz=-r;dz<=r;dz++)for(int dx=-r;dx<=r;dx+=Mathf.Abs(dz)==r||r==0?1:2*r){
                    int x=cx+dx,z=cz+dz;if(x<0||z<0||x>=VolumeWorld.NX||z>=VolumeWorld.NZ||MapZones.OfColumn(z*VolumeWorld.NX+x)<0||dx*dx+dz*dz>=best)continue;
                    for(int y=VolumeWorld.NY-1;y>=0;y--){int id=VolumeWorld.Id(x,y,z);var mass=volume.Get(id);if(mass.Total<=0||volume.NodeDensity(id,mass)<.5f)continue;
                        best=dx*dx+dz*dz;var c=VolumeWorld.Center(id);point=new Vector3(c.x,c.y+.6f,c.z);break;}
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
            if(tutorialStep==TutorialStep.Melt){target=tutorialIce;return tutorialIceFound;}
            target=TutorialComputer(tutorialStep==TutorialStep.Report?CentralStation.Reports:CentralStation.Shop);return true;
        }
        void DrawTutorial(Worker me)
        {
            bool done=Time.unscaledTime<tutorialDoneUntil;if(!tutorialShown&&!done)return;
            if(tutorialTitle==null)tutorialTitle=new GUIStyle(bodyStyle){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=false};
            Color orange=new Color(1,.4f,.15f),aqua=new Color(.27f,.9f,.89f);float y=192+28*Mathf.Max(0,session.snapshot.players.Length-1);
            Box(new Rect(24,y,360,done?44:66),new Color(.025f,.065f,.1f,.92f));Box(new Rect(24,y,4,done?44:66),done?aqua:orange);
            if(done){GUI.color=aqua;GUI.Label(new Rect(42,y+9,335,28),"✓  "+tutorialDone,tutorialTitle);GUI.color=Color.white;return;}
            GUI.Label(new Rect(42,y+8,335,28),TutorialTitle(tutorialStep),tutorialTitle);GUI.Label(new Rect(42,y+36,335,24),TutorialHint(me),small);
            if(TutorialTarget(out var target))DrawTutorialLight(target);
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
