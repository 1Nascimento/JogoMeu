using System;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        bool FindAnyArea(MachineState m)
        {
            var cache=Cache(m);if(cache.workChoices!=null&&cache.workSnow)return FindGroundArea(m,true);
            return FindGroundArea(m,false)||!navigation.Deferred&&m.IsBreaker&&FindGroundArea(m,true);
        }
        bool FindGroundArea(MachineState m,bool snow)
        {
            navigation.NewSearch();
            // Search nearby material at wheel-accessible height, not the mountain tops.
            var candidates=new System.Collections.Generic.List<Vector3>();var volume=game.state.volume;
            var grid=VolumeWorld.Grid(Mathf.Max(0,VolumeWorld.At(new Vector3(m.position.x,0,m.position.z))));
            int span=m.IsBreaker?40:24;
            for(int z=Mathf.Max(1,grid.z-span);z<=Mathf.Min(VolumeWorld.NZ-2,grid.z+span);z+=4)
            for(int x=Mathf.Max(1,grid.x-span);x<=Mathf.Min(190,grid.x+span);x+=4)
            for(int y=Mathf.Max(0,Mathf.FloorToInt(m.position.y-.5f));y<=Mathf.Min(VolumeWorld.NY-1,Mathf.CeilToInt(m.position.y+3));y++){
                int id=VolumeWorld.Id(x,y,z);var mass=volume.Get(id);if((m.IsBreaker&&!snow?mass.ice:mass.Total)<=.001f||volume.NodeDensity(id,mass)<.5f||!game.state.secondRegion&&VolumeWorld.Region(id)==1)continue;
                var p=VolumeWorld.Center(id);if(FlatDistance(m.position,p)>span+2)continue;candidates.Add(p);break;
            }
            candidates.Sort((a,b)=>FlatDistance(m.position,a).CompareTo(FlatDistance(m.position,b)));
            var dead=snow?Cache(m).deadSnow:Cache(m).deadAreas;dead.RemoveAll(a=>a.until<clock);candidates.RemoveAll(p=>dead.Exists(a=>FlatDistance(a.at,p)<4));
            var oldArea=m.area;float oldRadius=m.areaRadius;bool oldMarked=m.hasArea;var tried=new System.Collections.Generic.List<Vector3>();
            foreach(var p in candidates){if(tried.Exists(a=>FlatDistance(a,p)<6))continue;tried.Add(p);m.area=p;m.areaRadius=6;m.hasArea=true;if(FindGroundWork(m,snow))return true;if(navigation.Deferred||tried.Count>=8)break;}
            m.area=oldArea;m.areaRadius=oldRadius;m.hasArea=oldMarked;return false;
        }
        MachineState IceReceiver(MachineState belt){var n=belt;for(int i=0;i<64&&n!=null&&!n.packed&&n.on;i++){if(n.AcceptsIce)return n;if(n.kind!=MachineKind.Belt)return null;n=State.Find(n.next);}return null;}
        // Breakers keep the power plant fed first, then bring everything else to the water plant.
        static bool NeedsIce(MachineState power,MachineSpec s)=>power.stock<2||power.stock<8&&power.energy<s.energy*.3f;
        MachineState Receiver(MachineState m,MachineState power)
        {
            bool Room(MachineState t)=>t.stock<Spec(t).stock-.05f;
            var route=Cache(m);var kept=State.Find(route.delivery);
            if(kept!=null&&!kept.packed&&kept.on&&(kept.id==power.id||kept.IsWaterPlant&&kept.plant==power.id)&&Room(kept))return kept;
            MachineState water=null;foreach(var t in State.machines)if(t.IsWaterPlant&&!t.packed&&t.on&&t.plant==power.id&&(water==null||Room(t)&&!Room(water)||Room(t)==Room(water)&&FlatDistance(t.position,m.position)<FlatDistance(water.position,m.position)))water=t;
            var chosen=water==null||NeedsIce(power,Spec(power))||!Room(water)&&Room(power)?power:water;
            if(route.delivery!=chosen.id){route.delivery=chosen.id;route.path=null;}return chosen;
        }
        // Power plants and breakers are one machine each, with one upgrade. The upgraded form keeps the number of the
        // former advanced model, so older saves that own one simply have it already upgraded.
        public static bool UpgradedOnly(MachineKind k)=>k==MachineKind.AdvancedPlant||k==MachineKind.AdvancedBreaker;
        public static MachineKind UpgradeOf(MachineKind k)=>k==MachineKind.Plant?MachineKind.AdvancedPlant:k==MachineKind.Breaker?MachineKind.AdvancedBreaker:k;
        public static bool CanUpgrade(MachineState m)=>UpgradeOf(m.kind)!=m.kind||m.IsWaterPlant&&!m.upgraded;
        public static int UpgradePrice(AutomationRules rules,MachineState m)=>m.IsWaterPlant?rules.waterUpgradePrice:Math.Max(0,rules.specs[(int)UpgradeOf(m.kind)].price-rules.specs[(int)m.kind].price);
        // Ice melted per second: this is what caps the income of a line.
        public static float WaterRate(MachineSpec s,MachineState m)=>s.processRate*(m.upgraded?2:1);
        bool Upgrade(Worker w,MachineState m)
        {
            var next=UpgradeOf(m.kind);int price=UpgradePrice(State.rules,m);if(!CanUpgrade(m)||!m.packed&&!Near(w,m)||!game.InfiniteMoney&&w.money<price)return false;
            var old=m.kind;m.kind=next;if(m.IsPlant&&!m.packed&&!CanPlace(m,m.position,m.yaw,0,0,out _)){m.kind=old;return false;}
            if(m.IsWaterPlant)m.upgraded=true;if(!game.InfiniteMoney)w.money-=price;routes.Remove(m.id);nextLinks=0;connectionsChanged?.Invoke();return true;
        }
        // One water plant per player: its melting rate caps how much a line can earn, whatever the number of breakers.
        public bool WaterPlantLimit(Worker w,MachineKind kind)=>kind==MachineKind.WaterMelter&&!game.InfiniteMoney&&State.machines.Exists(m=>m.IsWaterPlant&&m.owner==w.id);
        const float EmergencyCharge=.3f,EmergencyKW=20;
        // How far a power plant reaches by itself.
        public const float PowerReach=40;
        float nextLinks;
        // Machines connect themselves when they stand close enough: ice intake first, then the water route
        // plant > purifier (if there is one) > terminal. Valid links are kept, so this is safe to repeat.
        void LinkMachines()
        {
            foreach(var m in State.machines){if(m.packed)continue;
                if(m.kind==MachineKind.Belt&&(m.next==0||State.Find(m.next)?.packed!=false)){m.next=0;foreach(var t in State.machines)if(t.id!=m.id&&!t.packed&&(t.AcceptsIce||t.kind==MachineKind.Belt)&&Vector3.Distance(AutomationPorts.Outlet(m),AutomationPorts.Inlet(t))<=.4f){m.next=t.id;if(Root(m)!=null)break;m.next=0;}}
            }
            foreach(var m in State.machines)if(!m.packed&&m.kind==MachineKind.Purifier)LinkWater(m,Nearest(m,MachineKind.Seller,m.output));
            foreach(var m in State.machines)if(!m.packed&&m.IsWaterPlant)LinkWater(m,Nearest(m,MachineKind.Purifier,m.output)??Nearest(m,MachineKind.Seller,m.output));
            foreach(var m in State.machines){if(m.packed)continue;
                if(m.IsDrone){if(State.Find(m.plant)?.IsDroneStation!=true){MachineState pad=null;foreach(var t in State.machines)if(t.IsDroneStation&&!t.packed&&SameOwner(t,m)&&State.machines.FindAll(d=>d.IsDrone&&d.plant==t.id).Count<Spec(t).docks&&Closer(t,pad,m,PowerReach))pad=t;if(pad!=null){m.plant=pad.id;flights.Remove(m.id);}}continue;}
                if(!m.IsBreaker&&!m.IsWater&&!m.IsDroneStation&&!m.IsVehicleDock)continue;var power=State.Find(m.plant);if(power!=null&&power.IsPlant&&!power.packed)continue;
                power=null;foreach(var t in State.machines)if(t.IsPlant&&!t.packed&&SameOwner(t,m)&&Closer(t,power,m,m.IsBreaker?PowerReach*2:PowerReach))power=t;
                if(power==null){if(State.Find(m.plant)==null)m.plant=0;continue;}m.plant=power.id;m.belt=0;routes.Remove(m.id);
            }
        }
        static bool Closer(MachineState t,MachineState best,MachineState to,float reach){float d=FlatDistance(t.position,to.position);return d<=reach&&(best==null||d<FlatDistance(best.position,to.position));}
        static bool SameOwner(MachineState a,MachineState b)=>a.owner==b.owner||a.owner==0;
        void LinkWater(MachineState m,MachineState target){int id=target?.id??0;if(m.output==id)return;m.output=id;connectionsChanged?.Invoke();}
        MachineState Nearest(MachineState from,MachineKind kind,int current)
        {
            bool Fits(MachineState t)=>t!=null&&t.kind==kind&&!t.packed&&t.on&&SameOwner(t,from)&&(kind!=MachineKind.Purifier||State.Find(t.output)?.kind==MachineKind.Seller)&&AutomationEngine.FlatDistance(from.position,t.position)<=AutomationPlumbing.MaxReach&&TryConnection(from,t,0,out _,out _);
            var kept=State.Find(current);if(Fits(kept))return kept;MachineState best=null;
            foreach(var t in State.machines)if(t.kind==kind&&(best==null||FlatDistance(t.position,from.position)<FlatDistance(best.position,from.position))&&Fits(t))best=t;return best;
        }
        // The free end of the conveyor that feeds a plant, if it has one.
        MachineState FirstBelt(MachineState receiver){foreach(var b in State.machines)if(b.kind==MachineKind.Belt&&!b.packed&&IceReceiver(b)?.id==receiver.id&&Root(b)!=null&&!State.machines.Exists(o=>o.kind==MachineKind.Belt&&!o.packed&&o.next==b.id))return b;return null;}
        // Without a conveyor the breaker tips its load straight into the plant's intake.
        bool Unload(MachineState plant,ref double amount,float dt){amount=Math.Min(amount,Math.Min(UnloadRate*dt,Spec(plant).stock-plant.stock));if(amount<=.0000001)return false;plant.stock+=amount;return true;}
        const double UnloadRate=1.2;
        // What placing this machine here will connect to, shown while the player chooses the spot.
        public string LinkHint(MachineState item,Vector3 position)
        {
            string Find(MachineKind a,MachineKind b,string found,string missing){MachineState best=null;foreach(var t in State.machines)if(!t.packed&&t.id!=item.id&&(t.kind==a||t.kind==b)&&SameOwner(t,item)&&(best==null||FlatDistance(t.position,position)<FlatDistance(best.position,position)))best=t;
                return best==null?missing:FlatDistance(best.position,position)<=AutomationPlumbing.MaxReach?found:"Longe demais: fique a até "+AutomationPlumbing.MaxReach.ToString("F0")+" m da linha de água";}
            switch(item.kind){
                case MachineKind.WaterMelter:return Find(MachineKind.Purifier,MachineKind.Seller,"O cano se liga sozinho aqui","Depois coloque o terminal de venda a até "+AutomationPlumbing.MaxReach.ToString("F0")+" m");
                case MachineKind.Purifier:return Find(MachineKind.WaterMelter,MachineKind.Seller,"O cano se liga sozinho aqui","Coloque perto da usina de água e do terminal");
                case MachineKind.Seller:return Find(MachineKind.WaterMelter,MachineKind.Purifier,"O cano se liga sozinho aqui","Coloque perto da usina de água");
                case MachineKind.Breaker:case MachineKind.AdvancedBreaker:return State.machines.Exists(t=>!t.packed&&t.IsPlant&&SameOwner(t,item))?"Ele começa a trabalhar sozinho":"Vai precisar de uma usina de energia";
                case MachineKind.Plant:case MachineKind.AdvancedPlant:return "Liga sozinha tudo a até "+PowerReach.ToString("F0")+" m";
                default:return "Posição válida";
            }
        }
        bool WaterPower(MachineState m,float dt,float kw)
        {
            var p=State.Find(m.plant);if(p==null||!p.IsPlant||p.packed||!p.on){m.message="Coloque uma usina de energia a até "+PowerReach.ToString("F0")+" m";return false;}
            float need=kw*dt/3600f;
            // Essential conveyors and charger have already drawn power this tick.
            if(p.energy-need<Mathf.Max(Mathf.Min(.12f,Spec(p).energy*.1f),EnergyFloor(p,m))||p.consumedKW+kw>Spec(p).outputKW){m.message="Sem energia · amplie a usina ou espere gelo";return false;}
            p.energy-=need;p.consumedKW+=kw;m.consumedKW+=kw;State.spentEnergy+=need;return true;
        }
        bool TryConnection(MachineState from,MachineState to,int slot,out Vector3[] points,out string reason)=>connectionRoute!=null?connectionRoute(from,to,slot,out points,out reason):AutomationPlumbing.TryPath(from,to,slot,connectionClear,out points,out reason);
        // Says whether the terminal is missing or the pipe has no room to reach it.
        string NoTerminal(MachineState m)=>State.machines.Exists(t=>t.kind==MachineKind.Seller&&!t.packed&&t.on&&SameOwner(t,m)&&FlatDistance(t.position,m.position)<=AutomationPlumbing.MaxReach)?"O cano não passa · afaste ou gire as máquinas":"Coloque um terminal de venda a até "+AutomationPlumbing.MaxReach.ToString("F0")+" m";
        MachineState WaterTarget(MachineState m){var t=State.Find(m.output);return t!=null&&!t.packed&&t.on&&TryConnection(m,t,0,out _,out _)?t:null;}
        double WaterCapacity(MachineState m)=>m.IsWaterPlant?3000:Spec(m).stock;
        double WaterRoom(MachineState t,bool pure)
        {
            if(t.kind==MachineKind.Purifier)return pure?0:Math.Max(0,WaterCapacity(t)-t.rawWater);
            if(t.kind!=MachineKind.Seller||(pure?t.rawWater:t.pureWater)>.000001)return 0;
            return Math.Max(0,WaterCapacity(t)-(pure?t.pureWater:t.rawWater));
        }
        void SendWater(MachineState m,MachineState t,bool pure,float dt)
        {
            if(t==null)return;double amount=Math.Min(pure?m.pureWater:m.rawWater,Math.Min(WaterRoom(t,pure),State.rules.pipeFlow*dt));if(amount<=0)return;
            if(pure){m.pureWater-=amount;t.pureWater+=amount;}else{m.rawWater-=amount;t.rawWater+=amount;}
        }
        void WaterTick(float dt)
        {
            foreach(var m in State.machines){if(!m.IsWater||m.packed)continue;
                m.consumedKW=0;m.mode=MachineMode.Waiting;if(!m.on){m.message="Pausado";m.saleRate=0;continue;}
                var s=Spec(m);var target=m.kind==MachineKind.Seller?null:WaterTarget(m);
                switch(m.kind){
                    case MachineKind.WaterMelter:
                        double volume=Math.Min(m.stock,Math.Min(WaterRate(s,m)*dt,Math.Max(0,WaterCapacity(m)-m.rawWater)/State.rules.iceLitres));
                        m.message=target==null?NoTerminal(m):m.stock<=.00001?"Esperando gelo dos quebradores":volume<=0?"Água cheia · esperando a venda":m.message;
                        if(volume>0&&WaterPower(m,dt,s.workKW*(m.upgraded?2:1))){m.stock-=volume;double litres=volume*State.rules.iceLitres;m.rawWater+=litres;State.waterProduced+=litres;Active(m,target==null?m.message:"Derretendo gelo",dt);}
                        SendWater(m,target,false,dt);break;
                    case MachineKind.Purifier:
                        m.message=target==null?NoTerminal(m):"Esperando água da usina";
                        double input=Math.Min(m.rawWater,Math.Min(s.processRate*dt,Math.Max(0,s.stock-m.pureWater)/State.rules.purificationYield));
                        if(input>0&&WaterPower(m,dt,s.workKW)){m.rawWater-=input;double purified=input*State.rules.purificationYield;m.pureWater+=purified;m.processedLitres+=purified;State.waterPurified+=purified;State.waterWaste+=input-purified;Active(m,"Purificando",dt);}
                        SendWater(m,target,true,dt);break;
                    case MachineKind.Seller:Sell(m,s,dt);break;
                }
            }
        }
        void Sell(MachineState m,MachineSpec s,float dt)
        {
            double income=0;var player=game.Player(m.owner)??game.Player(0);bool pure=m.pureWater>0;double stock=pure?m.pureWater:m.rawWater,sold=Math.Min(stock,s.processRate*dt),price=pure?State.rules.purePrice:State.rules.rawPrice;
            m.message="Esperando água";
            if(sold>0&&player!=null&&player.money+Math.Floor(m.saleRemainder+sold*price)<=100000000&&WaterPower(m,dt,s.workKW)){
                if(pure)m.pureWater-=sold;else m.rawWater-=sold;income=sold*price;m.saleRemainder+=income;int pay=(int)Math.Floor(m.saleRemainder);m.saleRemainder-=pay;player.money+=pay;
                m.revenue+=income;m.soldLitres+=sold;State.waterSold+=sold;State.waterRevenue+=income;Active(m,pure?"Vendendo água purificada":"Vendendo água bruta",dt);
            }
            // Deliveries come in loads, so the displayed income is averaged over about two minutes.
            m.saleRate+=((float)(income/dt*60)-m.saleRate)*Mathf.Min(1,dt/120);if(m.saleRate<.01f)m.saleRate=0;
        }
        static void Active(MachineState m,string message,float dt){m.mode=MachineMode.Working;m.message=message;m.animation=(m.animation+dt)%10000;}
    }
    public sealed partial class AutomationRules
    {
        // Separate from the general balance version: this one belongs to the simplified water line.
        public int waterVersion,waterUpgradePrice;
        const int WaterVersion=1;
        void ApplyWaterBalance()
        {
            if(waterVersion>=WaterVersion||specs==null||specs.Length<KindCount)return;
            MachineSpec S(MachineKind k)=>specs[(int)k];
            S(MachineKind.Plant).title="Usina de energia";S(MachineKind.AdvancedPlant).title="Usina de energia melhorada";S(MachineKind.Breaker).title="Quebrador";S(MachineKind.AdvancedBreaker).title="Quebrador melhorado";
            var water=S(MachineKind.WaterMelter);water.title="Usina de água";water.price=1500;water.stock=Mathf.Max(water.stock,40);water.processRate=.07f;water.workKW=12;
            var purifier=S(MachineKind.Purifier);purifier.price=5000;purifier.processRate=300;purifier.workKW=8;
            var seller=S(MachineKind.Seller);seller.price=500;seller.processRate=400;seller.workKW=2;
            S(MachineKind.Breaker).price=2500;
            pipeFlow=400;rawPrice=.4f;purePrice=.8f;waterUpgradePrice=8000;waterVersion=WaterVersion;
        }
    }
}
