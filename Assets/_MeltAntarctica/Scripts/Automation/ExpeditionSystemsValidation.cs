using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        public IEnumerator ExpeditionSystemsScenario(bool captures,bool natural=false,bool fleet=false){
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StopGame();var g=new Expedition();g.AddPlayer(0);g.state.volume=new VolumeWorld(new ThermalRules(),true);g.state.secondRegion=true;var v=g.state.volume;
            double initialIce=0;for(int z=45;z<=51;z++)for(int x=100;x<=108;x++){float r=Mathf.Pow((x-104)/4.5f,2)+Mathf.Pow((z-48)/3.5f,2);if(natural&&r>=1)continue;int height=natural?2+Mathf.FloorToInt(5*Mathf.Sqrt(1-r)):6;for(int y=0;y<=height;y++){v.Set(VolumeWorld.Id(x,y,z),y==height?new FrozenMass(0,1):new FrozenMass(1,0),false);if(y<height)initialIce++;}}
            var a=g.Automation.State;var plant=new MachineState{id=1,kind=MachineKind.AdvancedPlant,packed=false,seedGranted=true,energy=16,stock=20,position=new Vector3(-10,IceLandscape.Bedrock(-10,40),40)};
            var station=new MachineState{id=2,kind=MachineKind.SnowStation,packed=false,plant=1,position=new Vector3(-3,IceLandscape.Bedrock(-3,33),33)};
            var robot=new MachineState{id=3,kind=MachineKind.Vacuum,packed=false,plant=1,belt=2,battery=.12f,hasArea=true,area=new Vector3(8,0,42),areaRadius=natural?3:6,position=new Vector3(1,IceLandscape.Bedrock(1,42),42)};a.machines.AddRange(new[]{plant,station,robot});a.nextId=4;MachineState other=null;if(fleet){other=new MachineState{id=4,kind=MachineKind.Vacuum,packed=false,plant=1,belt=2,battery=.12f,hasArea=true,area=robot.area,areaRadius=robot.areaRadius,position=new Vector3(1,IceLandscape.Bedrock(1,44),44)};a.machines.Add(other);a.nextId=5;}robot.taskInitial=robot.taskRemaining=g.Automation.TaskMass(robot);RunFixture(g);panel="capture";yield return null;
            string folder=Path.Combine(Application.dataPath,"../../TestResults/ExpeditionSystems",natural?"Natural":"Steep");Directory.CreateDirectory(folder);toolRoot.gameObject.SetActive(false);view.transform.position=new Vector3(-7,10,30);view.transform.LookAt(new Vector3(7,3,43));if(captures)CaptureWorldFrame(Path.Combine(folder,"before.png"));
            bool climbed=false,removed=false,delivered=false,recharged=false,resumed=false,changed=false,otherWorked=!fleet;float highest=robot.position.y;var surveyTest=new AutomationMapData(v);while(surveyTest.Pending>0)surveyTest.Step(2048,false);
            for(int i=0;i<7000;i++){
                float oldBattery=robot.battery;g.Tick(.1f);world.automation.Sync(g.state);highest=Mathf.Max(highest,robot.position.y);
                if(!climbed&&highest>4){climbed=true;if(captures)CaptureWorldFrame(Path.Combine(folder,"climbing.png"));}
                removed|=a.collectedSnow>.05;delivered|=station.snowStock>.05;recharged|=robot.mode==MachineMode.Charging&&robot.battery>oldBattery+.000001f;resumed|=delivered&&robot.mode==MachineMode.Working;
                otherWorked|=other!=null&&other.mode==MachineMode.Working;
                if(i%4==0){world.landscape.Sync(g.state);surveyTest.Step();yield return null;}
                if(!changed&&removed){if(!g.Apply(0,new Command{kind="auto/area",value=robot.id,position=new Vector3(9,0,43),radius=natural?3:6}))throw new Exception("Live area edit refused");changed=true;}
                if(climbed&&removed&&delivered&&recharged&&resumed&&otherWorked&&i>1200)break;
                if(i%1000==0)Debug.Log("EXPEDITION_STAGE t="+(i*.1f)+" pos="+robot.position+" status="+robot.message+" snow="+a.collectedSnow+" cargo="+robot.cargo+" normal="+robot.surfaceNormal+" climbing="+robot.climbing+" battery="+robot.battery);
            }
            double ice=0;for(int z=45;z<=51;z++)for(int x=100;x<=108;x++)for(int y=0;y<VolumeWorld.NY;y++)ice+=v.Get(x,y,z).ice;foreach(var f in v.fragments)foreach(var mass in f.cells.Values)ice+=mass.ice;
            world.landscape.Sync(g.state,true);if(captures)CaptureWorldFrame(Path.Combine(folder,"after.png"));while(surveyTest.Pending>0)surveyTest.Step(2048,false);surveyTest.texture.SetPixels32(surveyTest.texture.GetPixels32());surveyTest.texture.Apply();surveyTest.Dispose();
            OpenAutomationMap(robot.id,true);UpdateAutomationMap();mapView.Scroll(-5);mapView.Animate(.2f);mapView.Pan(new Vector2(24,10),mapViewport);if(mapView.zoom<=1)throw new Exception("Map zoom did not update");CloseAutomationMap();panel="capture";
            string file=Path.Combine(folder,"roundtrip.json");SaveStore.Write(file,g.state);var saved=SaveStore.Read(file);if(saved==null||saved.automation.Find(3).area!=robot.area)throw new Exception("Area persistence failed");
            Debug.Log("EXPEDITION_RESULT natural="+natural+" climbed="+climbed+" highest="+highest+" snow="+a.collectedSnow+" ice="+ice+"/"+initialIce+" delivered="+delivered+" recharge="+recharged+" resumed="+resumed+" secondWorker="+otherWorked+" map=True edit="+changed+" reload=True");
            if(!climbed||!removed||!delivered||!recharged||!resumed||!otherWorked||Math.Abs(ice-initialIce)>.0001||a.extractedIce!=0)throw new Exception("Incomplete mountain snow automation");
        }
    }
}
