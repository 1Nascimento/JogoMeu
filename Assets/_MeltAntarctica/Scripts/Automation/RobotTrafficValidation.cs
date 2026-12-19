using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        public IEnumerator TrafficScenario()
        {
            smoke=true;automationDiagnostic=true;smokeEnd=float.MaxValue;StartAutomationDemo();panel="capture";Lock(false);smokeEnd=float.MaxValue;yield return null;
            var g=session.authority;var robots=g.state.automation.machines.FindAll(m=>m.IsRobot);var charged=new HashSet<int>();var departed=new HashSet<int>();var worked=new HashSet<int>();
            foreach(var m in robots){m.battery=g.Automation.Spec(m).battery*.18f;m.cargo=0;m.returning=true;m.mode=MachineMode.Returning;}
            for(int i=0;i<6000;i++){
                g.Tick(.1f);world.automation.Sync(g.state);
                foreach(var m in robots){if(m.battery>=g.Automation.Spec(m).battery*.97f)charged.Add(m.id);if(charged.Contains(m.id)&&!m.leavingDock&&AutomationEngine.FlatDistance(m.position,AutomationPorts.Dock(g.state.automation.Find(m.plant),0))>4)departed.Add(m.id);if(departed.Contains(m.id)&&m.mode==MachineMode.Working)worked.Add(m.id);}
                if(i%4==0){world.landscape.Sync(g.state);yield return null;}
                if(i>2000&&charged.Count==robots.Count&&departed.Count==robots.Count&&worked.Count==robots.Count)break;
            }
            foreach(var m in robots)Debug.Log("TRAFFIC_ROBOT #"+m.id+" charged="+charged.Contains(m.id)+" departed="+departed.Contains(m.id)+" worked="+worked.Contains(m.id)+" battery="+m.battery+" pos="+m.position+" status="+m.message);
            Debug.Log("TRAFFIC_RESULT charged="+charged.Count+" departed="+departed.Count+" worked="+worked.Count);
            if(robots.Count==0||charged.Count!=robots.Count||departed.Count!=robots.Count)throw new Exception("Robots did not complete charging and leave the dock");
            if(worked.Count!=robots.Count)throw new Exception("Robots did not resume accessible work");
        }
    }
}
