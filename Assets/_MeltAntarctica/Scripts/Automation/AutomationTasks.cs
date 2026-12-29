using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        float nextTaskProgress;int taskCursor,taskScanFrame=-1;System.Collections.Generic.IEnumerator<double> taskScan;MachineState taskMachine;Vector3 scanArea;float scanRadius;double scanSum;
        // A car calls the area done when only crumbs are left behind rocks, instead of driving around after them.
        const double CarLeftovers=.002;
        // True when another active robot is already working this spot, so robots spread out.
        bool Claimed(MachineState self,Vector3 target){foreach(var m in State.machines)if(m.id!=self.id&&!m.packed&&m.on&&m.hasArea&&(m.mode==MachineMode.Travel||m.mode==MachineMode.Working)&&m.target!=Vector3.zero&&Vector3.Distance(m.target,target)<Spec(self).radius+Spec(m).radius+.4f)return true;return false;}
        System.Func<Vector3,bool> WorkMask(MachineState m){var r=Cache(m);if(r.mask==null)r.mask=p=>r.tunnel?FlatDistance(p,r.digArea)<=TunnelRadius:FlatDistance(p,m.area)<=m.areaRadius;return r.mask;}
        // Ice too worn to be drawn cannot be seen or hit: counting it kept a cleared area from ever being done. The car
        // has its own allowance for leftovers.
        static float Work(MachineState m,VolumeWorld v,int id){var mass=v.Get(id);return mass.Total>0&&(m.IsCar||v.NodeDensity(id,mass)>=.5f)?mass.Total:0;}
        public double TaskMass(MachineState m){
            var v=game.state.volume;double sum=0;int x0=Mathf.Clamp(Mathf.FloorToInt(m.area.x-m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),x1=Mathf.Clamp(Mathf.CeilToInt(m.area.x+m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),z0=Mathf.Clamp(Mathf.FloorToInt(m.area.z-m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1),z1=Mathf.Clamp(Mathf.CeilToInt(m.area.z+m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){var p=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(FlatDistance(p,m.area)>m.areaRadius||!game.state.secondRegion&&p.z>=IceLandscape.Border-7)continue;for(int y=0;y<VolumeWorld.NY;y++)sum+=Work(m,v,VolumeWorld.Id(x,y,z));}
            foreach(var f in v.fragments.ToArray())foreach(var pair in new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int,FrozenMass>>(f.cells)){if(FlatDistance(f.ToWorld(VolumeWorld.Center(pair.Key)),m.area)>m.areaRadius)continue;sum+=pair.Value.Total;}return sum;
        }
        void UpdateTaskProgress(){
            if(State.machines.Count==0||clock<nextTaskProgress)return;if(navigation.incremental&&taskScanFrame==Time.frameCount)return;taskScanFrame=Time.frameCount;
            if(taskScan==null){for(int i=0;i<State.machines.Count;i++){taskCursor=(taskCursor+1)%State.machines.Count;var m=State.machines[taskCursor];if(!m.UsesArea||!m.hasArea||m.packed)continue;taskMachine=m;scanArea=m.area;scanRadius=m.areaRadius;taskScan=ScanTask(m).GetEnumerator();break;}if(taskScan==null)return;}
            long began=System.Diagnostics.Stopwatch.GetTimestamp();do{if(!taskScan.MoveNext()){taskScan.Dispose();taskScan=null;if(taskMachine.hasArea&&taskMachine.area==scanArea&&taskMachine.areaRadius==scanRadius){taskMachine.taskRemaining=scanSum;taskMachine.taskInitial=System.Math.Max(taskMachine.taskInitial,scanSum);taskMachine.taskComplete=scanSum<=(taskMachine.IsCar?taskMachine.taskInitial*CarLeftovers:0)+.00001;}nextTaskProgress=clock+.1f;break;}scanSum=taskScan.Current;
            }while(!navigation.incremental||(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency<.75);
        }
        System.Collections.Generic.IEnumerable<double> ScanTask(MachineState m){
            double sum=0;int columns=0;var area=scanArea;float radius=scanRadius;var v=game.state.volume;
            int x0=Mathf.Clamp(Mathf.FloorToInt(area.x-radius-IceLandscape.MinX),0,VolumeWorld.NX-1),x1=Mathf.Clamp(Mathf.CeilToInt(area.x+radius-IceLandscape.MinX),0,VolumeWorld.NX-1),z0=Mathf.Clamp(Mathf.FloorToInt(area.z-radius-IceLandscape.Front),0,VolumeWorld.NZ-1),z1=Mathf.Clamp(Mathf.CeilToInt(area.z+radius-IceLandscape.Front),0,VolumeWorld.NZ-1);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){var p=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(FlatDistance(p,area)>radius||!game.state.secondRegion&&p.z>=IceLandscape.Border-7)continue;for(int y=0;y<VolumeWorld.NY;y++)sum+=Work(m,v,VolumeWorld.Id(x,y,z));if(++columns%16==0)yield return sum;}
            foreach(var f in v.fragments.ToArray())foreach(var pair in new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int,FrozenMass>>(f.cells)){if(FlatDistance(f.ToWorld(VolumeWorld.Center(pair.Key)),area)<=radius)sum+=pair.Value.Total;if(++columns%64==0)yield return sum;}yield return sum;
        }
    }
}
