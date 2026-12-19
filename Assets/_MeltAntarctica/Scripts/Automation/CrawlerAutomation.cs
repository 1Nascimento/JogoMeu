using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        sealed class CrawlTrip {public SurfaceCrawler nav;public IEnumerator<List<SurfacePose>> search;public List<SurfacePose> path;public int step,revision;public Vector3 goal;public float retry,unsupportedTime;}
        readonly Dictionary<int,CrawlTrip> crawlers=new Dictionary<int,CrawlTrip>();int crawlFrame=-1;long crawlBegan;public Func<Vector3,Vector3,float,int,bool> crawlerClear;public Func<float,float,float> crawlerTop;public Func<Vector3,float,int,bool> crawlerBodyFree;public SurfaceProbe crawlerProbe;
        bool CrawlBudget(){if(!navigation.incremental)return true;if(crawlFrame!=Time.frameCount){crawlFrame=Time.frameCount;crawlBegan=System.Diagnostics.Stopwatch.GetTimestamp();}return (System.Diagnostics.Stopwatch.GetTimestamp()-crawlBegan)*1000.0/System.Diagnostics.Stopwatch.Frequency<2;}
        bool MoveCrawler(MachineState m,Vector3 destination,float dt){
            m.boost=0;var normal=m.surfaceNormal.sqrMagnitude>.1f?m.surfaceNormal.normalized:Vector3.up;
            if(Vector3.Distance(m.position,destination)<.3f){m.position=destination;m.surfaceNormal=Vector3.up;m.climbing=m.position.y>IceLandscape.Bedrock(m.position.x,m.position.z)+1;m.boost=0;return true;}
            if(m.battery<=.000001f){Status(m,MachineMode.NoEnergy,"Sem energia · recuperação manual");return false;}
            if(!crawlers.TryGetValue(m.id,out var trip)){trip=new CrawlTrip();crawlers[m.id]=trip;}
            if(Vector3.Distance(trip.goal,destination)>.4f){trip.search?.Dispose();trip.search=null;trip.path=null;trip.goal=destination;trip.retry=0;}
            if(trip.path==null){
                if(clock<trip.retry)return false;
                if(trip.search==null){trip.nav=new SurfaceCrawler(game.state.volume){physicalClear=CrawlerClear,fragmentTop=crawlerTop,bodyFree=crawlerBodyFree,probe=crawlerProbe};trip.search=trip.nav.Plan(m.position,destination,Spec(m).radius,m.id,normal).GetEnumerator();trip.revision=game.state.volume.revision;}
                do{if(!CrawlBudget())break;if(!trip.search.MoveNext()){trip.search.Dispose();trip.search=null;if(trip.path==null){trip.retry=clock+1;Status(m,MachineMode.Blocked,"Recalculando acesso à superfície");return false;}break;}if(trip.search.Current!=null)trip.path=trip.search.Current;}while(trip.path==null);
                if(trip.path==null){m.message="Calculando rota de escalada";return false;}trip.search?.Dispose();trip.search=null;trip.step=0;
            }
            if(trip.step>=trip.path.Count){trip.path=null;return false;}
            var pose=trip.path[trip.step];Vector3 centre=m.position+normal*.95f;var delta=pose.centre-centre;
            if(delta.magnitude<.12f){if(Vector3.Angle(normal,pose.normal)>6){var turn=Vector3.Slerp(normal,pose.normal,Mathf.Clamp01(dt*5));m.surfaceNormal=turn;m.position=centre-turn*.95f;m.climbing=true;m.boost=pose.boost?1:0;return false;}m.surfaceNormal=pose.normal;m.position=pose.Foot;m.climbing=Vector3.Angle(pose.normal,Vector3.up)>25||m.position.y>IceLandscape.Bedrock(m.position.x,m.position.z)+1;m.boost=pose.boost?1:0;trip.step++;return false;}
            float slope=Vector3.Angle(pose.normal,Vector3.up);float speed=Spec(m).speed*(slope>50?.4f:.75f);float travel=Mathf.Min(delta.magnitude,speed*dt);Vector3 next=centre+delta.normalized*travel;
            if(!trip.nav.Sweep(centre,next,Spec(m).radius,m.id)){trip.path=null;trip.retry=clock+.3f;m.message="Superfície alterada · recalculando";return false;}
            foreach(var other in State.machines)if(other.id!=m.id&&other.IsRobot&&!other.packed&&Vector3.Distance(next,other.position+(other.surfaceNormal.sqrMagnitude>.1f?other.surfaceNormal:Vector3.up)*.95f)<Spec(m).radius+Spec(other).radius+.15f&&Vector3.Distance(next,other.position+Vector3.up*.95f)<Vector3.Distance(centre,other.position+Vector3.up*.95f)){trip.path=null;trip.retry=clock+.4f;m.message="Aguardando passagem na encosta";return false;}
            bool assist=pose.boost||slope>55;float energy=travel/Mathf.Max(.1f,speed)*Spec(m).driveKW*(assist?1.8f:1)/3600;if(energy>m.battery){Status(m,MachineMode.NoEnergy,"Reserva insuficiente · recuperação manual");return false;}
            Use(m,energy);Vector3 n=Vector3.Slerp(normal,pose.normal,Mathf.Clamp01(dt*5));m.surfaceNormal=n;m.position=next-n*.95f;m.climbing=Vector3.Angle(n,Vector3.up)>8||m.position.y>IceLandscape.Bedrock(m.position.x,m.position.z)+1;m.boost=assist?1:0;
            var tangent=Vector3.ProjectOnPlane(delta,n);if(tangent.sqrMagnitude>.001f){m.surfaceForward=tangent.normalized;m.yaw=Mathf.Repeat(Mathf.Atan2(tangent.x,tangent.z)*Mathf.Rad2Deg,360);}m.animation=(m.animation+travel)%10000;m.message=assist?"Escalando · propulsores auxiliares":m.climbing?"Escalando superfície":"Seguindo rota de superfície";return false;
        }
        bool HasCrawlerSupport(MachineState m,float dt){
            var normal=m.surfaceNormal.sqrMagnitude>.1f?m.surfaceNormal.normalized:Vector3.up;var centre=m.position+normal*.95f;
            bool contact;if(crawlerProbe!=null){contact=crawlerProbe(centre,-normal,1.25f,out var hit,out var actualNormal)&&Vector3.Distance(hit,centre)>.55f&&Vector3.Angle(actualNormal,normal)<24;}else contact=game.state.volume.Trace(centre,-normal,1.25f,out _,out _);
            if(contact){if(crawlers.TryGetValue(m.id,out var supported))supported.unsupportedTime=0;return true;}
            if(m.boost>.1f&&m.on&&crawlers.TryGetValue(m.id,out var trip)){trip.unsupportedTime+=dt;if(trip.unsupportedTime<1.8f)return true;}
            return false;
        }
        bool CrawlerClear(Vector3 from,Vector3 to,float r,int id){
            if(crawlerClear!=null&&!crawlerClear(from,to,r,id))return false;
            foreach(var other in State.machines)if(other.id!=id&&other.IsRobot&&!other.packed){var c=other.position+(other.surfaceNormal.sqrMagnitude>.1f?other.surfaceNormal:Vector3.up)*.95f;for(int i=1;i<=3;i++)if(Vector3.Distance(Vector3.Lerp(from,to,i/3f),c)<r+Spec(other).radius+.15f&&Vector3.Distance(to,c)<Vector3.Distance(from,c)-.005f)return false;}
            foreach(var m in State.machines)if(!m.packed&&m.id!=id&&!m.IsRobot){
                float height=m.IsPlant?3.4f:m.kind==MachineKind.Tank?3.2f:1.8f;
                if((m.IsPlant||m.IsWater&&m.kind!=MachineKind.Pipe)&&Mathf.Min(from.y,to.y)<m.position.y+height+r&&FlatDistance(to,m.position)<Spec(m).radius+r)return false;
            }return true;
        }
        bool Claimed(MachineState self,Vector3 target){foreach(var m in State.machines)if(m.id!=self.id&&!m.packed&&m.on&&m.hasArea&&(m.mode==MachineMode.Travel||m.mode==MachineMode.Working)&&m.target!=Vector3.zero&&Vector3.Distance(m.target,target)<Spec(self).radius+Spec(m).radius+.4f)return true;return false;}
        bool FindSnowWork(MachineState m){
            var v=game.state.volume;int minX=Mathf.Clamp(Mathf.FloorToInt(m.area.x-m.areaRadius-IceLandscape.MinX),0,191),maxX=Mathf.Clamp(Mathf.CeilToInt(m.area.x+m.areaRadius-IceLandscape.MinX),0,191),minZ=Mathf.Clamp(Mathf.FloorToInt(m.area.z-m.areaRadius-IceLandscape.Front),0,191),maxZ=Mathf.Clamp(Mathf.CeilToInt(m.area.z+m.areaRadius-IceLandscape.Front),0,191);
            Vector3 best=default,top=default;float score=float.MaxValue;bool exists=false;
            for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++){
                Vector3 p=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(FlatDistance(p,m.area)>m.areaRadius||!game.state.secondRegion&&p.z>=IceLandscape.Border-7)continue;
                for(int y=VolumeWorld.NY-1;y>=0;y--){int id=VolumeWorld.Id(x,y,z);var mass=v.Get(id);if(mass.Total<=.000001f)continue;if(mass.snow<=.000001f)break;exists=true;p.y=y+.5f;
                    if(Claimed(m,p))break;float distance=Vector3.Distance(m.position,p);if(clock<Cache(m).avoidUntil&&Vector3.Distance(p,Cache(m).avoidTarget)<1.5f)break;if(distance<score){score=distance;best=p;top=new Vector3(p.x,crawlerTop!=null?crawlerTop(p.x,p.z):v.SurfaceHeight(p.x,p.z),p.z);}break;
                }
            }
            foreach(var f in v.fragments)foreach(var pair in f.cells){if(pair.Value.snow<=.000001f)continue;var p=f.ToWorld(VolumeWorld.Center(pair.Key));if(FlatDistance(p,m.area)>m.areaRadius)continue;exists=true;if(Claimed(m,p))continue;float distance=Vector3.Distance(m.position,p);if(distance>=score)continue;if(v.Trace(p+Vector3.up*2.5f,Vector3.down,4,out var hit,out var fragment)&&fragment==f){score=distance;best=p;top=hit;}}
            if(score<float.MaxValue){var plant=State.Find(m.plant);var spec=Spec(m);float outward=(FlatDistance(m.position,top)/(.75f*spec.speed)+Mathf.Abs(m.position.y-top.y)*1.8f/(.4f*spec.speed))*spec.driveKW/3600;float inward=(FlatDistance(top,plant.position)/(.75f*spec.speed)+Mathf.Max(0,top.y-plant.position.y)*1.8f/(.4f*spec.speed))*spec.driveKW/3600;float required=outward+inward*1.8f+.015f;if(m.battery<required){if(required>spec.battery*.98f){Status(m,MachineMode.Blocked,"Rota além da autonomia · aproxime a usina");return false;}m.chargeRequested=true;m.returning=true;Status(m,MachineMode.Returning,"Preparando bateria para escalada e retorno");return false;}m.target=best;m.goal=top;Status(m,MachineMode.Travel,"Neve localizada · calculando escalada");return true;}
            Status(m,exists?MachineMode.Waiting:MachineMode.Empty,exists?"Neve reservada por outro robô":"Área concluída · sem neve acessível");m.taskRemaining=TaskMass(m);m.taskComplete=m.taskRemaining<=.00001;if(m.cargo>.00001){m.returning=true;Status(m,MachineMode.Returning,"Retornando com a neve coletada");}else if(!exists&&!m.taskComplete)Status(m,MachineMode.Blocked,"Neve coberta por gelo · aguardando acesso");return false;
        }
    }
}
