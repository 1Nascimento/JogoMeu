using System;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        bool FindAirWork(MachineState m,bool sector)
        {
            var v=game.state.volume;float best=float.MaxValue;Vector3 chosen=default;bool found=false;
            int step=sector?4:1;
            int minX=sector?1:Mathf.Clamp(Mathf.FloorToInt(m.area.x-m.areaRadius-IceLandscape.MinX),1,190);
            int maxX=sector?190:Mathf.Clamp(Mathf.CeilToInt(m.area.x+m.areaRadius-IceLandscape.MinX),1,190);
            int minZ=sector?1:Mathf.Clamp(Mathf.FloorToInt(m.area.z-m.areaRadius-IceLandscape.Front),1,190);
            int maxZ=sector?190:Mathf.Clamp(Mathf.CeilToInt(m.area.z+m.areaRadius-IceLandscape.Front),1,190);
            for(int z=minZ;z<=maxZ;z+=step)for(int x=minX;x<=maxX;x+=step){
                if(!sector&&FlatDistance(VolumeWorld.Center(VolumeWorld.Id(x,0,z)),m.area)>m.areaRadius)continue;
                for(int y=VolumeWorld.NY-1;y>=0;y--){int id=VolumeWorld.Id(x,y,z);var mass=v.Get(id);if(mass.Total<=.001f)continue;
                    Vector3 p=VolumeWorld.Center(id);if(!game.state.secondRegion&&(VolumeWorld.Region(id)==1||Mathf.Abs(p.z-IceLandscape.Border)<7))break;
                    if(m.IsVacuum&&mass.snow<=.001f)break;
                    bool reserved=State.machines.Exists(other=>other.id!=m.id&&other.IsRobot&&!other.packed&&other.on&&(other.mode==MachineMode.Travel||other.mode==MachineMode.Working)&&Vector3.Distance(other.target,p)<2);
                    if(reserved)break;
                    float cost=Vector3.Distance(m.position,p)+(m.IsBreaker&&mass.snow>0?3:0);if(cost<best){best=cost;chosen=p;found=true;}break;
                }
            }
            if(!found)return false;
            if(sector){m.area=chosen;m.areaRadius=6;m.hasArea=true;}
            m.target=chosen;m.goal=chosen+Vector3.up*1.9f;m.airborne=true;var route=Cache(m);route.path=null;route.flightPlanned=false;Status(m,MachineMode.Travel,"Superficie superior localizada");return true;
        }
        bool FlyMove(MachineState m,Vector3 destination,float dt)
        {
            var s=Spec(m);var route=Cache(m);Vector3 delta=destination-m.position;
            if(delta.magnitude<.18f){m.position=destination;route.flightPlanned=false;return true;}
            if(m.battery<=.000001f){Status(m,MachineMode.NoEnergy,"Sem bateria");return false;}
            if(!route.flightPlanned||Vector3.Distance(route.flightGoal,destination)>.25f){
                route.flightGoal=destination;route.flightHeight=Mathf.Max(m.position.y,destination.y)+1.8f;
                int samples=Mathf.Clamp(Mathf.CeilToInt(FlatDistance(m.position,destination)/3),1,80);
                for(int i=0;i<=samples;i++){Vector3 sample=Vector3.Lerp(m.position,destination,i/(float)samples);if(sample.z>=IceLandscape.Front)route.flightHeight=Mathf.Max(route.flightHeight,game.state.volume.SurfaceHeight(sample.x,sample.z)+2.3f);}
                route.flightPlanned=true;
            }
            Vector3 waypoint=destination;
            if(FlatDistance(m.position,destination)>.15f){if(m.position.y<route.flightHeight-.12f)waypoint=new Vector3(m.position.x,route.flightHeight,m.position.z);else waypoint=new Vector3(destination.x,route.flightHeight,destination.z);}
            Vector3 next=Vector3.MoveTowards(m.position,waypoint,s.speed*dt);float distance=Vector3.Distance(m.position,next);
            bool blocked=sceneClear!=null&&!sceneClear(m.position,next,s.radius,m.id)||game.state.volume.SampleDensity(next+Vector3.up*.5f)>=.5f;
            foreach(var other in State.machines)if(other.IsRobot&&!other.packed&&other.id!=m.id&&Vector3.Distance(other.position,next)<s.radius+Spec(other).radius&&Vector3.Distance(other.position,next)<Vector3.Distance(other.position,m.position))blocked=true;
            if(blocked){route.flightPlanned=false;Status(m,MachineMode.Blocked,"Voo bloqueado - recalculando");return false;}
            float need=distance/s.speed*s.driveKW*1.25f/3600;if(need>m.battery){Status(m,MachineMode.NoEnergy,"Sem bateria");return false;}
            Use(m,need);m.position=next;m.airborne=true;m.animation=(m.animation+distance)%10000;
            if(FlatDistance(next,destination)>.2f)m.yaw=Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360);return false;
        }
        MachineState IceReceiver(MachineState belt){var ids=new System.Collections.Generic.HashSet<int>();var n=belt;while(n!=null&&!n.packed&&n.on&&ids.Add(n.id)){if(n.AcceptsIce)return n;if(n.kind!=MachineKind.Belt)return null;n=State.Find(n.next);}return null;}
        bool ApplyWater(Worker worker,MachineState m,Command c)
        {
            var target=State.Find(c.target);
            if(c.kind=="auto/power"){
                if(target==null||!target.IsPlant||target.packed||!Own(worker,target))return false;
                m.plant=target.id;return true;
            }
            if(c.kind=="auto/sale"&&m.kind==MachineKind.Seller){m.autoSell=!m.autoSell;return true;}
            if(c.kind=="auto/fallback"&&m.kind==MachineKind.Splitter){m.splitFallback=!m.splitFallback;return true;} if(c.kind=="auto/split"&&m.kind==MachineKind.Splitter&&c.target>=0&&c.target<=100){m.splitPercent=c.target;return true;}
            if(c.kind!="auto/output"&&c.kind!="auto/alternate")return false;
            if(c.target==0){if(c.kind=="auto/output")m.output=0;else m.alternate=0;return true;}
            if(target==null||target.packed||target.id==m.id||!Own(worker,target)||Vector3.Distance(m.position,target.position)>7)return false;
            bool compatible=m.kind==MachineKind.SnowStation?target.kind==MachineKind.WaterMelter:
                m.kind==MachineKind.Splitter?target.IsPlant||target.kind==MachineKind.WaterMelter:
                m.kind==MachineKind.WaterMelter||m.kind==MachineKind.Tank||m.kind==MachineKind.Pipe||m.kind==MachineKind.Purifier?
                target.kind==MachineKind.Pipe||target.kind==MachineKind.Tank||target.kind==MachineKind.Purifier||target.kind==MachineKind.Seller:false;
            if(!compatible||c.kind=="auto/alternate"&&m.kind!=MachineKind.Splitter)return false;
            var cursor=target;for(int i=0;i<64&&cursor!=null;i++){if(cursor.id==m.id)return false;cursor=State.Find(cursor.output);}
            if(cursor!=null)return false;
            if(c.kind=="auto/output")m.output=target.id;else m.alternate=target.id;return true;
        }
        bool WaterPower(MachineState m,float dt,float kw)
        {
            var p=State.Find(m.plant);if(p==null||!p.IsPlant||p.packed||!p.on)return false;
            float need=kw*dt/3600f;
            // Essential conveyors and charger have already drawn power this tick.
            if(p.energy-need<Mathf.Min(.12f,Spec(p).energy*.1f)||p.consumedKW+kw>Spec(p).outputKW)return false;
            p.energy-=need;p.consumedKW+=kw;m.consumedKW+=kw;State.spentEnergy+=need;return true;
        }
        MachineState WaterTarget(MachineState m,int id){var t=State.Find(id);return t!=null&&!t.packed&&t.on&&Vector3.Distance(m.position,t.position)<=7?t:null;}
        double WaterCapacity(MachineState m)=>m.kind==MachineKind.WaterMelter?3000:Spec(m).stock;
        double WaterRoom(MachineState t,bool pure)
        {
            if(t==null||t.kind!=MachineKind.Pipe&&t.kind!=MachineKind.Tank&&t.kind!=MachineKind.Purifier&&t.kind!=MachineKind.Seller)return 0;
            if(pure&&t.kind==MachineKind.Purifier)return 0;
            if(t.kind!=MachineKind.Purifier&&(pure?t.rawWater:t.pureWater)>.000001)return 0;
            return Math.Max(0,WaterCapacity(t)-(pure?t.pureWater:t.rawWater));
        }
        void SendWater(MachineState m,MachineState t,bool pure,float dt)
        {
            double amount=Math.Min(pure?m.pureWater:m.rawWater,Math.Min(WaterRoom(t,pure),State.rules.pipeFlow*dt));
            if(amount<=0||!WaterPower(m,dt,1))return;
            if(pure){m.pureWater-=amount;t.pureWater+=amount;}else{m.rawWater-=amount;t.rawWater+=amount;}
            m.mode=MachineMode.Working;m.message="Transferindo agua";
        }
        double SendIce(MachineState m,MachineState t,double requested)
        {
            if(t==null||!t.AcceptsIce||t.kind==MachineKind.Splitter)return 0;
            double amount=Math.Min(m.stock,Math.Min(requested,Math.Max(0,Spec(t).stock-t.stock-(t.kind==MachineKind.WaterMelter?t.snowStock:0))));
            m.stock-=amount;t.stock+=amount;return amount;
        }
        void WaterTick(float dt)
        {
            foreach(var m in State.machines){if(!m.IsWater||m.packed)continue;
                m.consumedKW=0;m.mode=MachineMode.Waiting;m.message=m.on?"Aguardando recursos ou energia":"Pausado";if(!m.on)continue;
                var s=Spec(m);var target=WaterTarget(m,m.output);
                switch(m.kind){
                    case MachineKind.SnowStation:
                        if(target!=null&&target.kind==MachineKind.WaterMelter){double n=Math.Min(m.snowStock,Math.Min(s.processRate*dt,Math.Max(0,Spec(target).stock-target.snowStock-target.stock)));if(n>0&&WaterPower(m,dt,s.workKW)){m.snowStock-=n;target.snowStock+=n;Active(m,"Descarregando neve",dt);}}break;
                    case MachineKind.WaterMelter:
                        bool snow=m.snowStock>0;double rate=snow?State.rules.snowLitres:State.rules.iceLitres;
                        double volume=Math.Min(snow?m.snowStock:m.stock,Math.Min(s.processRate*dt*(snow?1:.45),Math.Max(0,WaterCapacity(m)-m.rawWater)/rate));
                        if(volume>0&&WaterPower(m,dt,s.workKW)){if(snow)m.snowStock-=volume;else m.stock-=volume;double litres=volume*rate;m.rawWater+=litres;State.waterProduced+=litres;Active(m,"Derretendo material",dt);}SendWater(m,target,false,dt);break;
                    case MachineKind.Purifier:
                        double input=Math.Min(m.rawWater,Math.Min(s.processRate*dt,Math.Max(0,s.stock-m.pureWater)/State.rules.purificationYield));
                        if(input>0&&WaterPower(m,dt,s.workKW)){m.rawWater-=input;double purified=input*State.rules.purificationYield;m.pureWater+=purified;State.waterPurified+=purified;State.waterWaste+=input-purified;Active(m,"Purificando",dt);}SendWater(m,target,true,dt);break;
                    case MachineKind.Pipe:case MachineKind.Tank:
                        SendWater(m,target,m.pureWater>0,dt);break;
                    case MachineKind.Splitter:
                        if(m.stock>0&&WaterPower(m,dt,s.workKW)){double amount=Math.Min(m.stock,s.processRate*dt);var alternate=WaterTarget(m,m.alternate);double a=SendIce(m,target,amount*m.splitPercent/100),b=SendIce(m,alternate,amount*(100-m.splitPercent)/100);if(m.splitFallback){double remaining=amount-a-b;if(remaining>0){remaining-=SendIce(m,target,remaining);if(remaining>0)SendIce(m,alternate,remaining);}}Active(m,"Distribuindo gelo",dt);}break;
                    case MachineKind.Seller:
                        if(!m.autoSell)break;var player=game.Player(m.owner)??game.Player(0);if(player==null)break;
                        bool pure=m.pureWater>0;double sold=Math.Min(pure?m.pureWater:m.rawWater,s.processRate*dt);double price=pure?State.rules.purePrice:State.rules.rawPrice;
                        if(sold<=0||player.money+Math.Floor(m.saleRemainder+sold*price)>100000000||!WaterPower(m,dt,s.workKW))break;
                        if(pure)m.pureWater-=sold;else m.rawWater-=sold;
                        double income=sold*price;m.saleRemainder+=income;int pay=(int)Math.Floor(m.saleRemainder);m.saleRemainder-=pay;player.money+=pay;m.revenue+=income;m.soldLitres+=sold;State.waterSold+=sold;State.waterRevenue+=income;Active(m,"Venda automatica",dt);break;
                }
            }
        }
        static void Active(MachineState m,string message,float dt){m.mode=MachineMode.Working;m.message=message;m.animation=(m.animation+dt)%10000;}
    }
}
