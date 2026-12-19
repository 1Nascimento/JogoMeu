using System;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        bool FindGroundArea(MachineState m)
        {
            // Search nearby material at wheel-accessible height, not the mountain tops.
            var candidates=new System.Collections.Generic.List<Vector3>();var volume=game.state.volume;
            var grid=VolumeWorld.Grid(Mathf.Max(0,VolumeWorld.At(new Vector3(m.position.x,0,m.position.z))));
            for(int z=Mathf.Max(1,grid.z-24);z<=Mathf.Min(190,grid.z+24);z+=4)
            for(int x=Mathf.Max(1,grid.x-24);x<=Mathf.Min(190,grid.x+24);x+=4)
            for(int y=Mathf.Max(0,Mathf.FloorToInt(m.position.y-.5f));y<=Mathf.Min(VolumeWorld.NY-1,Mathf.CeilToInt(m.position.y+3));y++){
                int id=VolumeWorld.Id(x,y,z);var mass=volume.Get(id);if(mass.Total<=.001f||m.IsVacuum&&mass.snow<=.001f||!game.state.secondRegion&&VolumeWorld.Region(id)==1)continue;
                var p=VolumeWorld.Center(id);if(FlatDistance(m.position,p)>26)continue;candidates.Add(p);break;
            }
            candidates.Sort((a,b)=>FlatDistance(m.position,a).CompareTo(FlatDistance(m.position,b)));
            var oldArea=m.area;float oldRadius=m.areaRadius;bool oldMarked=m.hasArea;var tried=new System.Collections.Generic.List<Vector3>();
            foreach(var p in candidates){if(tried.Exists(a=>FlatDistance(a,p)<6))continue;tried.Add(p);m.area=p;m.areaRadius=6;m.hasArea=true;if(FindGroundWork(m))return true;if(navigation.Deferred||tried.Count>=8)break;}
            m.area=oldArea;m.areaRadius=oldRadius;m.hasArea=oldMarked;return false;
        }
        MachineState IceReceiver(MachineState belt){var ids=new System.Collections.Generic.HashSet<int>();var n=belt;while(n!=null&&!n.packed&&n.on&&ids.Add(n.id)){if(n.AcceptsIce)return n;if(n.kind!=MachineKind.Belt)return null;n=State.Find(n.next);}return null;}
        bool ApplyWater(Worker worker,MachineState m,Command c)
        {
            var target=State.Find(c.target);
            if(c.kind=="auto/power"){
                if(target==null||!target.IsPlant||target.packed||!Own(worker,target))return false;
                m.plant=target.id;return true;
            }
            if(c.kind=="auto/transfer"&&m.kind==MachineKind.Tank){var terminal=SaleTerminal(m);if(!Near(worker,m)||!m.on||terminal==null||!Own(worker,terminal)||m.transferRemaining>.000001||m.rawWater+m.pureWater<=.000001)return false;m.transferTerminal=terminal.id;m.transferPure=m.pureWater>0;m.transferRemaining=m.rawWater+m.pureWater;return true;}
            if(c.kind=="auto/sale"&&m.kind==MachineKind.Seller){if(!Near(worker,m)||!m.on||m.pendingSaleLitres>.000001||State.SaleAvailable(m)<=.000001)return false;m.autoSell=false;m.pendingSaleLitres=State.SaleAvailable(m);m.message="Lote autorizado para venda";return true;}
            if(c.kind=="auto/fallback"&&m.kind==MachineKind.Splitter){m.splitFallback=!m.splitFallback;return true;} if(c.kind=="auto/split"&&m.kind==MachineKind.Splitter&&c.target>=0&&c.target<=100){m.splitPercent=c.target;return true;}
            if(c.kind!="auto/output"&&c.kind!="auto/alternate")return false;
            if(c.target==0){if(c.kind=="auto/output")m.output=0;else m.alternate=0;return true;}
            if(target==null||target.packed||target.id==m.id||!Own(worker,target)||Vector3.Distance(m.position,target.position)>7)return false;
            if(c.kind=="auto/alternate"&&m.kind!=MachineKind.Splitter||!TryConnection(m,target,c.kind=="auto/alternate"?1:0,out _,out _))return false;
            var cursor=target;for(int i=0;i<64&&cursor!=null;i++){if(cursor.id==m.id)return false;cursor=State.Find(cursor.output);}
            if(cursor!=null)return false;
            if(c.kind=="auto/output")m.output=target.id;else m.alternate=target.id;connectionsChanged?.Invoke();return true;
        }
        MachineState SaleTerminal(MachineState source,bool validate=true)
        {
            var seen=new System.Collections.Generic.HashSet<int>();var node=source;
            while(node!=null&&seen.Add(node.id)){
                var next=State.Find(node.output);if(next==null||next.packed||validate&&(!next.on||!TryConnection(node,next,0,out _,out _)))return null;
                if(next.kind==MachineKind.Seller)return next;if(next.kind!=MachineKind.Pipe)return null;node=next;
            }return null;
        }
        void TransferLot(MachineState source,float dt)
        {
            var terminal=SaleTerminal(source);if(terminal==null||terminal.id!=source.transferTerminal){source.message="Transferência pausada · confira a tubulação";return;}
            double stock=source.transferPure?source.pureWater:source.rawWater;
            double amount=Math.Min(source.transferRemaining,Math.Min(stock,Math.Min(WaterRoom(terminal,source.transferPure),State.rules.pipeFlow*dt)));
            if(amount<=0){source.message="Lote aguardando espaço no terminal";return;}if(!WaterPower(source,dt,1)){source.message="Transferência aguardando energia";return;}
            if(source.transferPure){source.pureWater-=amount;terminal.pureWater+=amount;}else{source.rawWater-=amount;terminal.rawWater+=amount;}
            source.transferRemaining=Math.Max(0,source.transferRemaining-amount);Active(source,"Enviando lote ao terminal #"+terminal.id,dt);
            if(source.transferRemaining<=.000001){source.transferRemaining=0;source.transferTerminal=0;}
        }
        bool WaterPower(MachineState m,float dt,float kw)
        {
            var p=State.Find(m.plant);if(p==null||!p.IsPlant||p.packed||!p.on)return false;
            float need=kw*dt/3600f;
            // Essential conveyors and charger have already drawn power this tick.
            if(p.energy-need<Mathf.Min(.12f,Spec(p).energy*.1f)||p.consumedKW+kw>Spec(p).outputKW)return false;
            p.energy-=need;p.consumedKW+=kw;m.consumedKW+=kw;State.spentEnergy+=need;return true;
        }
        bool TryConnection(MachineState from,MachineState to,int slot,out Vector3[] points,out string reason)=>connectionRoute!=null?connectionRoute(from,to,slot,out points,out reason):AutomationPlumbing.TryPath(from,to,slot,connectionClear,out points,out reason);
        MachineState WaterTarget(MachineState m,int id){var t=State.Find(id);return t!=null&&t.on&&TryConnection(m,t,id==m.alternate?1:0,out _,out _)?t:null;}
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
            double available=Math.Max(0,(pure?m.pureWater:m.rawWater)-m.waterReserve);double amount=Math.Min(available,Math.Min(WaterRoom(t,pure),State.rules.pipeFlow*dt));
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
                if(m.output!=0&&target==null){m.message="Saída desconectada ou tubulação obstruída";m.mode=MachineMode.Blocked;}
                switch(m.kind){
                    case MachineKind.SnowStation:
                        if(target!=null&&target.kind==MachineKind.WaterMelter){double n=Math.Min(m.snowStock,Math.Min(s.processRate*dt,Math.Max(0,Spec(target).stock-target.snowStock-target.stock)));if(n>0&&WaterPower(m,dt,s.workKW)){m.snowStock-=n;target.snowStock+=n;Active(m,"Descarregando neve",dt);}}break;
                    case MachineKind.WaterMelter:
                        bool snow=m.snowStock>0;double rate=snow?State.rules.snowLitres:State.rules.iceLitres;
                        double volume=Math.Min(snow?m.snowStock:m.stock,Math.Min(s.processRate*dt*(snow?1:.45),Math.Max(0,WaterCapacity(m)-m.rawWater)/rate));
                        if(volume>0&&WaterPower(m,dt,s.workKW)){if(snow)m.snowStock-=volume;else m.stock-=volume;double litres=volume*rate;m.rawWater+=litres;State.waterProduced+=litres;Active(m,"Derretendo material",dt);}SendWater(m,target,false,dt);break;
                    case MachineKind.Purifier:
                        double input=Math.Min(m.rawWater,Math.Min(s.processRate*dt,Math.Max(0,s.stock-m.pureWater)/State.rules.purificationYield));
                        if(input>0&&WaterPower(m,dt,s.workKW)){m.rawWater-=input;double purified=input*State.rules.purificationYield;m.pureWater+=purified;m.processedLitres+=purified;State.waterPurified+=purified;State.waterWaste+=input-purified;Active(m,"Purificando",dt);}SendWater(m,target,true,dt);break;
                    case MachineKind.Tank:
                        if(m.transferRemaining>.000001){TransferLot(m,dt);break;}if(SaleTerminal(m,false)!=null){m.message="Armazenando água · envie um lote pelo painel";break;}
                        SendWater(m,target,m.pureWater>0,dt);break;
                    case MachineKind.Pipe:
                        SendWater(m,target,m.pureWater>0,dt);break;
                    case MachineKind.Splitter:
                        if(m.stock>0&&WaterPower(m,dt,s.workKW)){double amount=Math.Min(m.stock,s.processRate*dt);var alternate=WaterTarget(m,m.alternate);double a=SendIce(m,target,amount*m.splitPercent/100),b=SendIce(m,alternate,amount*(100-m.splitPercent)/100);if(m.splitFallback){double remaining=amount-a-b;if(remaining>0){remaining-=SendIce(m,target,remaining);if(remaining>0)SendIce(m,alternate,remaining);}}Active(m,"Distribuindo gelo",dt);}break;
                    case MachineKind.Seller:
                        m.autoSell=false;if(m.pendingSaleLitres<=.000001){m.pendingSaleLitres=0;m.message="Armazenando água · venda manual no terminal";break;}var player=game.Player(m.owner)??game.Player(0);if(player==null)break;
                        bool pure=m.pureWater>0;double sold=Math.Min(m.pendingSaleLitres,Math.Min(pure?m.pureWater:m.rawWater,s.processRate*dt));double price=pure?State.rules.purePrice:State.rules.rawPrice;
                        if(sold<=0){m.message="Lote autorizado · aguardando água do reservatório";break;}if(player.money+Math.Floor(m.saleRemainder+sold*price)>100000000||!WaterPower(m,dt,s.workKW))break;
                        if(pure)m.pureWater-=sold;else m.rawWater-=sold;
                        m.pendingSaleLitres=Math.Max(0,m.pendingSaleLitres-sold);double income=sold*price;m.saleRemainder+=income;int pay=(int)Math.Floor(m.saleRemainder);m.saleRemainder-=pay;player.money+=pay;m.revenue+=income;m.soldLitres+=sold;State.waterSold+=sold;State.waterRevenue+=income;Active(m,"Vendendo lote autorizado",dt);break;
                }
            }
        }
        static void Active(MachineState m,string message,float dt){m.mode=MachineMode.Working;m.message=message;m.animation=(m.animation+dt)%10000;}
    }
}
