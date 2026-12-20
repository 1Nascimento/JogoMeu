using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        // A thermal vehicle driven like a player would: steering with A/D on flat snow, climbing a steep mountain
        // slope, then stopping and melting the mountain with the cannon pointed through the third-person camera.
        public IEnumerator VehicleDriveScenario(bool record=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;
            var g=new Expedition();var w=g.AddPlayer(0);g.state.secondRegion=true;var v=g.state.volume;var data=g.Automation.State;
            string directory=Path.Combine(Application.dataPath,"../../TestResults/VehicleDrive"),frames=Path.Combine(directory,"frames");
            Directory.CreateDirectory(directory);if(record){if(Directory.Exists(frames))Directory.Delete(frames,true);Directory.CreateDirectory(frames);}
            int frame=0;void Shot(){if(record&&frame<420)CaptureJpg(Path.Combine(frames,"f"+(frame++).ToString("000")+".jpg"),960,540);}
            // The steepest run of snow, 16 m long, that still rises steadily without a sheer step.
            float H(Vector3 p)=>v.SurfaceHeight(p.x,p.z);
            Vector3 start=Vector3.zero;float heading=0,bestRise=0,steepest=0;
            for(float z=IceLandscape.Shore;z<170;z+=4)for(float x=-80;x<80;x+=4)for(int a=0;a<8;a++){
                var dir=Quaternion.Euler(0,a*45,0)*Vector3.forward;var p=new Vector3(x,0,z);float h0=H(p),prev=h0,maxStep=0;bool ok=true;
                for(int s=1;s<=8;s++){var q=p+dir*(s*2);if(Mathf.Abs(q.x)>88||q.z<IceLandscape.Shore-6||q.z>178){ok=false;break;}float h=H(q);float step=h-prev;if(step<.2f||step>1.6f){ok=false;break;}maxStep=Mathf.Max(maxStep,step);prev=h;}
                if(!ok)continue;float rise=prev-h0;float flat=Mathf.Abs(H(p-dir*6)-h0);if(flat>2.5f)continue;if(rise>bestRise){bestRise=rise;start=p-dir*6;heading=a*45;steepest=Mathf.Atan(maxStep/2)*Mathf.Rad2Deg;}}
            if(bestRise<6)throw new Exception("No steep slope found, best rise "+bestRise);
            start.y=H(start);
            var ship=new MachineState{id=1,owner=0,kind=MachineKind.AdvancedThermalCannon,packed=false,on=true,position=start,yaw=heading,vehicleVersion=1,aimYaw=heading};ship.battery=g.Automation.Spec(ship).battery;data.machines.Add(ship);data.nextId=2;
            w.position=ship.position+Quaternion.Euler(0,heading,0)*Vector3.right*3;
            RunFixture(g);panel="";Lock(false);yield return null;world.landscape.Sync(g.state,true);world.automation.Sync(g.state);Physics.SyncTransforms();yield return null;
            if(!g.Apply(0,new Command{kind="auto/operate",value=ship.id}))throw new Exception("Boarding refused: "+ship.message);
            vehicleScripted=true;yaw=heading;pitch=14;toolRoot.gameObject.SetActive(false);body.enabled=false;
            void Drive(float throttle,float steer,bool fire,Vector3? aimAt=null,bool brake=false){
                g.Apply(0,new Command{kind="auto/drive",value=ship.id,position=new Vector3(0,0,throttle),yaw=steer,mode=brake?1:0});
                var aimPoint=VehicleChaseCamera(ship);var aim=CannonAimAt(ship,aimAt??aimPoint);g.Apply(0,new Command{kind="auto/aim",value=ship.id,yaw=aim.x,pitch=aim.y,heat=fire});}
            IEnumerator Run(float seconds,Func<float> throttle,Func<float> steer,bool fire=false,bool brake=false){float until=Time.time+seconds;while(Time.time<until){float dt=Mathf.Min(.05f,Time.deltaTime);Drive(throttle(),steer(),fire,null,brake);g.Tick(dt);world.landscape.Sync(g.state);world.automation.Sync(g.state);yield return null;Shot();}}
            // 1. The climb: W held, A/D used to keep the nose pointing up the slope.
            var top=start+Quaternion.Euler(0,heading,0)*Vector3.forward*22;float low=ship.position.y,high=low,maxSlope=0;
            yield return Run(12,()=>1,()=>{float want=Mathf.Atan2(top.x-ship.position.x,top.z-ship.position.z)*Mathf.Rad2Deg;float err=Mathf.DeltaAngle(ship.yaw,want);high=Mathf.Max(high,ship.position.y);maxSlope=Mathf.Max(maxSlope,Mathf.Acos(Mathf.Clamp01(ship.groundNormal.y))*Mathf.Rad2Deg);return Mathf.Abs(err)<4?0:Mathf.Sign(err);});
            float climbed=high-low;
            // 2. Stop on the slope and melt the snow ahead with the cannon, aimed through the camera.
            yield return Run(1.5f,()=>0,()=>0,false,true);
            pitch=24;double before=w.meltedVolume;yield return Run(4,()=>0,()=>0,true,true);double melted=w.meltedVolume-before;
            // 3. A/D steering: hold D, then A, while driving on.
            float yaw0=ship.yaw;yield return Run(1.2f,()=>1,()=>1);float turned=Mathf.Abs(Mathf.DeltaAngle(yaw0,ship.yaw));
            yield return Run(1.2f,()=>1,()=>-1);
            string line="slope="+bestRise.ToString("F1")+"m/16m steepest="+steepest.ToString("F0")+"deg turned="+turned.ToString("F0")+" climbed="+climbed.ToString("F1")+" maxGroundSlope="+maxSlope.ToString("F0")+" melted="+melted.ToString("F2")+" battery="+ship.battery.ToString("F2")+" message="+ship.message+" frames="+frame;
            vehicleScripted=false;Debug.Log("VEHICLE_DRIVE "+line);File.WriteAllText(Path.Combine(directory,"report.txt"),line);
            if(turned<15)throw new Exception("A/D did not steer the vehicle ("+line+")");
            if(climbed<bestRise*.6f)throw new Exception("The vehicle could not climb the slope ("+line+")");
            if(melted<=.05)throw new Exception("The cannon aimed through the camera melted nothing ("+line+")");
        }
    }
}
