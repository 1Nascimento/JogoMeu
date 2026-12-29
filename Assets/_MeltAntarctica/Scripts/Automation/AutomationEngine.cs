using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        readonly Expedition game;public readonly RobotNavigation navigation=new RobotNavigation();
        public Func<Vector3,float,int,bool> placementClear;public Func<Vector3,Vector3,float,int,bool> sceneClear;
        public MachineGround supportGround;public Func<Vector3[],int,int,bool> connectionClear;
        public MachineConnection connectionRoute;public Action connectionsChanged;
        sealed class Route {public List<Vector3> path;public List<(Vector3 target,Vector3 stand,float cost)> workChoices;public int step;public Vector3 goal;public float retry,nextSearch,stalled;public System.Func<Vector3,bool> mask;public bool parking;public int dockSlot=-1,emptyAttempts,delivery,jams;public Vector3 avoidTarget,workArea;public float avoidUntil,workRadius,parkRetry;public readonly List<(Vector3 at,float until)> jamSpots=new List<(Vector3 at,float until)>(),deadAreas=new List<(Vector3 at,float until)>(),deadSnow=new List<(Vector3 at,float until)>(),deadDigs=new List<(Vector3 at,float until)>();public bool workSnow,tunnel,shut,leaving;public Vector3 digArea,digWay;}
        readonly Dictionary<int,Route> routes=new Dictionary<int,Route>();readonly HashSet<int> poweredBelts=new HashSet<int>();
        float clock;readonly Dictionary<int,float> manualCooldown=new Dictionary<int,float>();public AutomationState State=>game.state.automation;
        public AutomationEngine(Expedition owner){game=owner;game.state.automation=game.state.automation??new AutomationState();navigation.ground=DefaultGround;navigation.clear=WalkClear;}
        // True when walking from a to b gets closer to a spot where the wheels already stopped.
        static bool Hits(Vector3 a,Vector3 b,Vector3 spot){Vector2 way=new Vector2(b.x-a.x,b.z-a.z),off=new Vector2(spot.x-a.x,spot.z-a.z);float along=way.x*off.x+way.y*off.y;if(along<=0||way.sqrMagnitude<.000001f)return false;return (off-way*Mathf.Min(1,along/way.sqrMagnitude)).magnitude<Mathf.Min(.28f,off.magnitude-.001f);}
        bool WalkClear(Vector3 from,Vector3 to,float radius,int id)
        {
            if(sceneClear!=null&&!sceneClear(from,to,radius,id))return false;
            // A robot already touching something (a face that crept in, a machine placed beside it) may still move away from it.
            float inside=game.state.volume.SampleDensity(from+Vector3.up*.7f);if(routes.TryGetValue(id,out var own))foreach(var jam in own.jamSpots)if(clock<jam.until&&Hits(from,to,jam.at))return false;
            for(int i=0;i<=3;i++){Vector3 p=Vector3.Lerp(from,to,i/3f);if(CentralLayout.Contains(p+Vector3.up))return false;
                foreach(var m in State.machines)if(!m.packed&&m.id!=id&&!m.IsRobot){
                    if((m.IsPlant||m.IsDroneStation||m.IsCannon||m.IsWater)&&i>0&&FlatDistance(p,m.position)<Mathf.Min(Spec(m).radius+radius,FlatDistance(from,m.position)))return false;
                    if(m.kind==MachineKind.Belt)for(int j=0;j<=10;j++)if(FlatDistance(p,m.Point(AutomationPorts.BeltLocal(j/10f,m.bend)))<radius+.42f)return false;
                }
                foreach(var m in State.machines)if(!m.packed&&m.id!=id&&m.IsRobot&&FlatDistance(p,m.position)<radius+Spec(m).radius+.15f&&FlatDistance(to,m.position)<FlatDistance(from,m.position)-.005f)return false;
                if(i>0&&game.state.volume.SampleDensity(p+Vector3.up*.7f)>=Mathf.Max(.5f,inside))return false;
            }return true;
        }
        bool DefaultGround(Vector3 p,out Vector3 point,out bool firm){point=p;firm=false;if(p.x<-95||p.x>95||p.z<-50||p.z>IceLandscape.Back-1)return false;float bed=IceLandscape.Bedrock(p.x,p.z);point.y=p.z<IceLandscape.Front?.22f:game.state.volume.SurfaceHeight(p.x,p.z);firm=point.y<bed+.16f;return true;}
        public MachineSpec Spec(MachineState m)=>State.rules.specs[(int)m.kind];
        Route Cache(MachineState m){if(!routes.TryGetValue(m.id,out var r)){r=new Route();routes[m.id]=r;}return r;}
        static void Status(MachineState m,MachineMode mode,string text){m.mode=mode;m.message=text;}
        public bool Own(Worker w,MachineState m)=>m!=null&&(w.id==0||m.owner==w.id);
        public float EnergyFloor(MachineState power,MachineState consumer)=>Spec(power).energy*MachineState.ReserveShare(consumer.EffectivePriority);
        bool Near(Worker w,MachineState m)=>Vector3.Distance(w.position,m.position+Vector3.up*.6f)<(m.IsPlant?Mathf.Max(4,Spec(m).radius+1.6f):4);
        public bool Apply(Worker w,Command c)
        {
            if(c.kind=="auto/buy"){
                if(!CentralLayout.CanUse(w.position,CentralStation.Shop)||c.value<0||c.value>=State.rules.specs.Length||MachineState.Retired((MachineKind)c.value)||(MachineKind)c.value!=MachineKind.AutomaticThermalVehicle&&State.machines.Count>=64||UpgradedOnly((MachineKind)c.value)||WaterPlantLimit(w,(MachineKind)c.value))return false;var s=State.rules.specs[c.value];if(!game.InfiniteMoney&&w.money<s.price)return false;
                // The autopilot is not a machine: it is installed on a car of the buyer that has none yet.
                if((MachineKind)c.value==MachineKind.AutomaticThermalVehicle){var car=State.PilotCandidate(w.id);if(car==null)return false;if(!game.InfiniteMoney)w.money-=s.price;car.autopilot=car.autoMode=true;if(car.operatorSlot==0)Status(car,MachineMode.Idle,"Piloto automático instalado · marque a área no mapa");return true;}
                if(!game.InfiniteMoney)w.money-=s.price;var m=new MachineState{id=State.nextId++,owner=w.id,kind=(MachineKind)c.value,autoSell=false,splitPercent=50,splitFallback=true};if(m.IsPlant){m.energy=State.machines.Exists(a=>a.IsPlant)?0:s.seed;m.seedGranted=true;}if(m.IsMobile)m.battery=Mathf.Min(.02f,s.battery);State.machines.Add(m);return true;
            }
            if(c.kind=="auto/collect"){
                if(manualCooldown.TryGetValue(w.id,out float ready)&&clock<ready)return false;manualCooldown[w.id]=clock+.2f;
                if(w.iceCargo>=State.rules.manualCargo||CentralLayout.Contains(w.position)||w.energy<1)return false;
                Vector3 origin=w.position+Vector3.up*.65f,dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;game.state.volume.heatingPlayer=w.id;
                var removed=game.state.volume.Extract(origin,dir,3,State.rules.manualEffort*.2f,(float)(State.rules.manualCargo-w.iceCargo),game.state.secondRegion,game.HeatObstacle);if(removed.Total<=0)return false;w.iceCargo+=removed.ice;w.energy-=1;State.extractedIce+=removed.ice;State.discardedSnow+=removed.snow;game.RefreshVolumeProgress();return true;
            }
            // Any crew member may operate a cannon; ownership still governs configuration.
            if(c.kind=="auto/operate"||c.kind=="auto/aim"||c.kind=="auto/drive"||c.kind=="auto/dock"){var gun=State.Find(c.value);return gun!=null&&(gun.IsCar||gun.IsSaucer)&&!gun.packed&&ApplyCannon(w,gun,c);}
            var machine=State.Find(c.value);if(!Own(w,machine))return false;
            if(c.kind=="auto/place"){
                if(!machine.packed||Vector3.Distance(w.position,c.position)>20||!CanPlace(machine,c.position,c.yaw,c.mode,c.target,out _))return false;
                machine.position=c.position;machine.yaw=c.yaw;machine.bend=c.mode;machine.next=machine.kind==MachineKind.Belt?c.target:0;machine.packed=false;machine.on=true;if(machine.IsCannon){machine.aimYaw=c.yaw;machine.aimPitch=8;turrets.Remove(machine.id);automaticVehicles.Remove(machine.id);}Status(machine,MachineMode.Idle,"Pronto");routes.Remove(machine.id);flights.Remove(machine.id);if(machine.IsBreaker&&!machine.hasArea)machine.automaticArea=true;nextLinks=0;connectionsChanged?.Invoke();return true;
            }
            if(c.kind=="auto/pack"){
                if(machine.IsVehicleDock&&State.machines.Exists(v=>v.IsVehicle&&v.docked&&v.chargeStation==machine.id))return false;
                if(machine.packed||!Near(w,machine)||machine.IsVehicle&&(machine.operatorSlot>0||!machine.docked&&machine.position.y>FlightFloor(machine.position,1.5f)))return false;machine.packed=true;machine.operatorSlot=0;machine.generatedKW=machine.consumedKW=0;if(machine.IsCar){machine.docked=false;machine.driveVelocity=Vector3.zero;automaticVehicles.Remove(machine.id);}Status(machine,MachineMode.Idle,"No inventário · recursos preservados");routes.Remove(machine.id);nextLinks=0;connectionsChanged?.Invoke();return true;
            }
            if(c.kind=="auto/upgrade")return Upgrade(w,machine);
            if(machine.packed)return false;
            if(c.kind=="auto/taskCancel"&&machine.UsesArea){turrets.Remove(machine.id);flights.Remove(machine.id);automaticVehicles.Remove(machine.id);machine.hasArea=false;machine.automaticArea=false;machine.on=false;machine.taskComplete=false;routes.Remove(machine.id);Status(machine,MachineMode.Idle,"Tarefa cancelada");return true;}
            if(c.kind=="auto/pilot"&&machine.HasAutopilot){machine.autoMode=!machine.autoMode;if(machine.autoMode)machine.on=true;automaticVehicles.Remove(machine.id);if(machine.operatorSlot==0)Status(machine,MachineMode.Idle,machine.autoMode?"Piloto automático ligado":"Piloto automático desligado");return true;}
            if(c.kind=="auto/priority"&&machine.UsesPower&&c.target>=0&&c.target<=3){machine.priority=c.target;return true;}
            if(c.kind=="auto/automatic"&&machine.IsBreaker){machine.on=true;machine.hasArea=false;machine.automaticArea=true;machine.taskComplete=false;routes.Remove(machine.id);Status(machine,MachineMode.Idle,"Procurando gelo por perto");return true;}
            if(c.kind=="auto/toggle"){machine.on=!machine.on;routes.Remove(machine.id);Status(machine,MachineMode.Idle,machine.on?"Pronto":"Pausado");return true;}
            if(c.kind=="auto/link"&&machine.IsDrone)return LinkDrone(w,machine,State.Find(c.target));
            if(machine.IsCannon&&ApplyCannon(w,machine,c))return true;
            if(c.kind=="auto/power"&&(machine.IsWater||machine.IsDroneStation||machine.IsVehicleDock)){var power=State.Find(c.target);if(power==null||!power.IsPlant||power.packed||!Own(w,power))return false;machine.plant=power.id;Status(machine,MachineMode.Idle,"Conectada à usina #"+power.id);return true;}
            if(c.kind=="auto/link"&&machine.IsRobot){
                var plant=State.Find(c.target);var belt=State.Find(c.secondary);if(plant==null||!plant.IsPlant||plant.packed||!Own(w,plant))return false;
                // The belt is optional: without one the breaker unloads straight into the plants.
                if(c.secondary!=0&&(belt==null||belt.kind!=MachineKind.Belt||Root(belt)?.id!=plant.id))return false;
                machine.plant=plant.id;machine.belt=belt?.id??0;routes.Remove(machine.id);Status(machine,MachineMode.Idle,"Associação confirmada");return true;
            }
            if(c.kind=="auto/connect"&&machine.kind==MachineKind.Belt){var next=State.Find(c.target);if(next==null||(!next.AcceptsIce&&next.kind!=MachineKind.Belt)||next.id==machine.id||Vector3.Distance(AutomationPorts.Outlet(machine),AutomationPorts.Inlet(next))>.4f)return false;int old=machine.next;machine.next=next.id;if(Root(machine)==null){machine.next=old;return false;}return true;}
            if(c.kind=="auto/area"&&machine.UsesArea&&(!machine.IsCannon||FlatDistance(c.position,machine.position)<=Spec(machine).range)&&AutomationRules.Good(c.radius,1,AutomationRules.MaxAreaRadius(machine.kind))&&Expedition.ValidPosition(c.position+Vector3.up*.1f)&&c.position.x>-95&&c.position.x<95&&c.position.z>IceLandscape.Front+1&&c.position.z<IceLandscape.Back-1&&(game.state.secondRegion||c.position.z+c.radius<IceLandscape.Border-7)){
                machine.area=c.position;machine.areaRadius=c.radius;machine.hasArea=true;machine.automaticArea=false;machine.taskComplete=false;
                machine.taskInitial=machine.taskRemaining=machine.IsCar?0:TaskMass(machine);
                if(machine.IsCar){machine.on=machine.autoMode=true;automaticVehicles.Remove(machine.id);}
                routes.Remove(machine.id);flights.Remove(machine.id);Status(machine,MachineMode.Idle,"Área marcada");return true;
            }
            if(c.kind=="auto/feed"&&machine.AcceptsIce&&Near(w,machine)){
                double amount=Math.Min(w.iceCargo,Spec(machine).stock-machine.stock);if(amount<=.00001f)return false;w.iceCargo-=amount;machine.stock+=amount;return true;
            }
            if(c.kind=="auto/recoverCargo"&&machine.IsBreaker&&Near(w,machine)){
                double amount=Math.Min(machine.cargo,State.rules.manualCargo-w.iceCargo);if(amount<=.00001f)return false;machine.cargo-=amount;w.iceCargo+=amount;return true;
            }return false;
        }
        public bool CanPlace(MachineState item,Vector3 position,float yaw,int bend,int nextId,out string reason)
        {
            reason="Solo inválido";if(!Expedition.ValidPosition(position+Vector3.up)||!Expedition.Finite(yaw)||yaw<0||yaw>=360||bend<-1||bend>1||CentralLayout.Contains(position+Vector3.up))return false;
            var probe=new MachineState{id=item.id,kind=item.kind,position=position,yaw=yaw,bend=bend,next=nextId};var samples=new List<Vector3>();
            if(item.kind==MachineKind.Belt){for(int i=0;i<=12;i++)samples.Add(probe.Point(AutomationPorts.BeltLocal(i/12f,bend))-Vector3.up*.72f);}
            else{samples.Add(position);for(int i=0;i<8;i++)samples.Add(position+Quaternion.Euler(0,i*45,0)*Vector3.forward*Spec(item).radius);if(item.IsPlant){for(int i=0;i<Spec(item).docks;i++)samples.Add(AutomationPorts.Dock(probe,i));samples.Add(AutomationPorts.Exit(probe));}}
            var next=State.Find(nextId);if(item.kind==MachineKind.Belt&&(next==null||next.packed||(!next.AcceptsIce&&next.kind!=MachineKind.Belt)||Vector3.Distance(AutomationPorts.Outlet(probe),AutomationPorts.Inlet(next))>.4f)){reason="Encaixe a saída na entrada de uma esteira ou usina";return false;}
            if(item.kind!=MachineKind.Belt)foreach(var other in State.machines)if(other.id!=item.id&&!other.packed&&other.kind!=MachineKind.Belt&&!other.IsDrone&&!item.IsDrone&&FlatDistance(position,other.position)<Spec(item).radius+Spec(other).radius+.08f){reason="Sobreposição com equipamento";return false;}
            if(item.kind==MachineKind.Belt&&(Root(next)==null||Vector3.Dot(AutomationPorts.OutDirection(probe),next.Forward)<.95f)){reason="Alinhe a seta com a entrada · Q gira, roda do mouse faz a curva";return false;}
            for(int i=0;i<samples.Count;i++){
                Vector3 p=samples[i];if(navigation.ground==null||!navigation.ground(p,out var floor,out bool firm)||!firm||Mathf.Abs(floor.y-position.y)>.22f){reason="Exige rocha firme e nivelada · remova a neve/gelo";return false;}
                if(CentralLayout.Contains(floor+Vector3.up)||Mathf.Abs(floor.x)<2.3f&&floor.z>-17&&floor.z<-9){reason="Mantenha livre a entrada da central";return false;}
                if(placementClear!=null&&!placementClear(floor,item.kind==MachineKind.Belt?.42f:.25f,item.id)){reason="Obstáculo na área";return false;}
                foreach(var other in State.machines){if(other.id==item.id||other.packed||other.IsDrone)continue;if(other.id==nextId&&item.kind==MachineKind.Belt&&i>=9)continue;
                    if(other.kind==MachineKind.Belt){for(int j=0;j<=10;j++)if(FlatDistance(floor,other.Point(AutomationPorts.BeltLocal(j/10f,other.bend)))<(item.kind==MachineKind.Belt?.8f:Spec(item).radius+.4f)){reason="Sobreposição com esteira";return false;}}
                    else if(FlatDistance(floor,other.position)<Spec(other).radius+(item.kind==MachineKind.Belt?.42f:0)){reason="Sobreposição com equipamento";return false;}
                }
            }
            reason="Posição válida";return true;
        }
        readonly HashSet<int> rootVisited=new HashSet<int>();
        public MachineState Root(MachineState belt)
        {
            var visited=rootVisited;visited.Clear();var node=belt;
            while(node!=null&&!node.packed&&node.on&&visited.Add(node.id)){
                if(node.IsPlant)return node;if(node.AcceptsIce){var power=State.Find(node.plant);return power!=null&&power.IsPlant&&!power.packed&&power.on?power:null;}if(node.kind!=MachineKind.Belt)return null;var next=State.Find(node.next);
                if(next==null||Vector3.Distance(AutomationPorts.Outlet(node),AutomationPorts.Inlet(next))>.4f||Vector3.Dot(AutomationPorts.OutDirection(node),next.Forward)<.95f)return null;node=next;
            }return null;
        }
        public static float FlatDistance(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
        bool AtDock(MachineState robot,MachineState plant){for(int i=0;i<Spec(plant).docks;i++)if(Vector3.Distance(robot.position,AutomationPorts.Dock(plant,i))<.4f)return true;return false;}
        List<MachineState> ChargeQueue(MachineState plant)
        {
            var result=State.machines.FindAll(m=>m.IsRobot&&!m.packed&&m.on&&!m.leavingDock&&m.plant==plant.id&&(m.returning||m.mode==MachineMode.Returning||m.mode==MachineMode.Charging||m.mode==MachineMode.NoEnergy)&&m.battery<Spec(m).battery*.98f&&(m.chargeRequested||m.battery<Reserve(m,plant)+.008f||m.mode==MachineMode.Charging||AtDock(m,plant)||m.returning&&m.cargo<.00001));
            result.Sort((a,b)=>AtDock(a,plant)!=AtDock(b,plant)?(AtDock(a,plant)?-1:1):a.IsBreaker!=b.IsBreaker?(a.IsBreaker?-1:1):a.id.CompareTo(b.id));return result;
        }
        public void Tick(float elapsed)
        {
            if(!Expedition.Finite(elapsed)||elapsed<0||elapsed>30)throw new ArgumentOutOfRangeException(nameof(elapsed));if(elapsed==0)return;
            int steps=Mathf.Max(1,Mathf.CeilToInt(elapsed/.1f));float dt=elapsed/steps;
            for(int step=0;step<steps;step++){
                clock+=dt;poweredBelts.Clear();if(clock>=nextLinks){nextLinks=clock+3;LinkMachines();}if(game.InfiniteEnergy)foreach(var plant in State.machines)if(plant.IsPlant&&!plant.packed)plant.energy=Mathf.Max(plant.energy,Spec(plant).energy*.75f);foreach(var plant in State.machines)if(plant.IsPlant&&!plant.packed)Power(plant,dt);
                Conveyors(dt);using(GamePerformance.Water.Auto())WaterTick(dt);foreach(var robot in State.machines)if(robot.IsRobot&&!robot.packed)Robot(robot,dt);
                foreach(var station in State.machines)if(station.IsDroneStation&&!station.packed)Station(station,dt);foreach(var drone in State.machines)if(drone.IsDrone&&!drone.packed)Drone(drone,dt);foreach(var dock in State.machines)if(dock.IsVehicleDock&&!dock.packed)ThermalVehicleStation(dock,dt);foreach(var cannon in State.machines)if(cannon.IsVehicle&&!cannon.packed){if(cannon.SelfDriving)AutomaticVehicle(cannon,dt);else Cannon(cannon,dt);}UpdateTaskProgress();
            }
        }
        void Power(MachineState p,float dt)
        {
            var s=Spec(p);p.generatedKW=p.consumedKW=0;if(!p.on){p.message="Pausado";return;}
            float process=(float)Math.Min(p.stock,Math.Min(s.processRate*dt,(s.energy-p.energy)/s.yieldKWh));
            if(process>0){p.stock-=process;float produced=process*s.yieldKWh;p.energy=Mathf.Min(s.energy,p.energy+produced);p.generatedKW=produced*3600/dt;State.processedIce+=process;State.generatedEnergy+=produced;}
            // A small emergency generator: a base that ran completely dry can always start again by itself.
            else if(p.stock<=.00001&&p.energy<EmergencyCharge){float trickle=EmergencyKW*dt/3600;p.energy+=trickle;p.generatedKW=EmergencyKW;State.generatedEnergy+=trickle;}
            float allowance=s.outputKW*dt/3600;
            foreach(var belt in State.machines)if(belt.kind==MachineKind.Belt&&!belt.packed&&belt.on&&Root(belt)?.id==p.id){
                var receiver=IceReceiver(belt);if(receiver==null||receiver.stock>=Spec(receiver).stock-State.rules.lotSize)continue;
                float need=State.rules.beltKW*dt/3600;if(p.energy-EnergyFloor(p,belt)+.0000001f<need||allowance+.0000001f<need)continue;
                p.energy=Mathf.Max(0,p.energy-need);allowance-=need;p.consumedKW+=need*3600/dt;State.spentEnergy+=need;poweredBelts.Add(belt.id);
            }
            var queue=ChargeQueue(p);
            for(int i=0;i<s.docks;i++){
                var robot=queue.Find(r=>Vector3.Distance(r.position,AutomationPorts.Dock(p,i))<.4f);if(robot==null)continue;
                float need=Mathf.Min(Spec(robot).battery-robot.battery,Mathf.Min(s.chargeKW*dt/3600,Mathf.Min(allowance,p.energy-EnergyFloor(p,robot))));
                if(need<=0)continue;p.energy-=need;allowance-=need;robot.battery+=need;p.consumedKW+=need*3600/dt;
            }
            p.message=p.energy>=s.energy-.0001f?"Armazenamento cheio":p.stock<=.00001f?"Sem gelo · aceita entrega manual":"Processando cristais glaciais";
            p.animation=(p.animation+dt*(p.generatedKW>0?1:0))%10000;
        }
        double BeltLoad(int id){double sum=0;foreach(var lot in State.lots)if(lot.belt==id)sum+=lot.ice;return sum;}
        bool AddLot(MachineState belt,double ice)
        {
            if(State.lots.Count>=256||BeltLoad(belt.id)+ice>State.rules.beltCapacity+.000001f||State.lots.Exists(l=>l.belt==belt.id&&l.progress<.17f))return false;
            State.lots.Add(new IceLot{id=State.nextLot++,belt=belt.id,ice=ice});return true;
        }
        readonly List<IceLot> orderedLots=new List<IceLot>(),deliveredLots=new List<IceLot>();
        void Conveyors(float dt)
        {
            var ordered=orderedLots;ordered.Clear();ordered.AddRange(State.lots);ordered.Sort((a,b)=>b.progress.CompareTo(a.progress));var delivered=deliveredLots;delivered.Clear();
            foreach(var belt in State.machines)if(belt.kind==MachineKind.Belt&&!belt.packed){var root=Root(belt);belt.message=!belt.on?"Pausada":root==null?"Conexão interrompida":IceReceiver(belt).stock>=Spec(IceReceiver(belt)).stock-State.rules.lotSize?"Depósito cheio":!poweredBelts.Contains(belt.id)?"Sem energia":"Transportando → usina";belt.mode=poweredBelts.Contains(belt.id)&&root!=null?MachineMode.Working:MachineMode.Waiting;if(belt.mode==MachineMode.Working)belt.animation=(belt.animation+dt*State.rules.beltSpeed)%10000;}
            foreach(var lot in ordered){var belt=State.Find(lot.belt);if(belt==null||belt.packed||!poweredBelts.Contains(belt.id))continue;var plant=Root(belt);if(plant==null)continue;
                float limit=1;foreach(var front in State.lots)if(front!=lot&&front.belt==lot.belt&&front.progress>lot.progress)limit=Mathf.Min(limit,front.progress-.17f);
                lot.progress=Mathf.Max(lot.progress,Mathf.Min(limit,lot.progress+State.rules.beltSpeed*dt/5));if(lot.progress<.99999f)continue;
                var next=State.Find(belt.next);if(next.AcceptsIce){if(next.stock+lot.ice<=Spec(next).stock+.000001f){next.stock+=lot.ice;delivered.Add(lot);}}
                else if(BeltLoad(next.id)+lot.ice<=State.rules.beltCapacity+.000001f&&!State.lots.Exists(l=>l.belt==next.id&&l.progress<.17f)){lot.belt=next.id;lot.progress=0;}
            }
            foreach(var lot in delivered)State.lots.Remove(lot);ordered.Clear();delivered.Clear();
        }
        void Use(MachineState m,float energy){float used=Mathf.Min(m.battery,energy);m.battery-=used;State.spentEnergy+=used;}
        bool Move(MachineState m,Vector3 destination,float dt)
        {
            var r=Cache(m);var s=Spec(m);
            if(FlatDistance(m.position,destination)<.27f){if(navigation.Ground(destination,out var floor)&&Mathf.Abs(floor.y-m.position.y)<.4f){m.position=floor;return true;}Status(m,MachineMode.Blocked,"Destino em outro nível · sem acesso");return false;}
            if(m.battery<=.000001f){Status(m,MachineMode.NoEnergy,"Sem energia · recolha e leve à usina");return false;}
            if(r.path==null||Vector3.Distance(r.goal,destination)>.4f){
                if(clock<r.retry){if(r.shut&&m.IsBreaker)DigOut(m,r.digWay,dt);return false;}r.goal=destination;r.step=0;r.path=navigation.Find(m.position,destination,s.radius,m.id);r.retry=clock+2;
                if(r.path==null&&navigation.Deferred){r.retry=clock+.03f;m.message="Planejando trajeto";return false;}
                r.shut=r.path==null;r.digWay=destination;if(r.path==null){Status(m,MachineMode.Blocked,"Sem acesso · caminho bloqueado");return false;}
            }
            if(r.step>=r.path.Count){r.path=null;return false;}Vector3 goal=r.path[r.step],delta=goal-m.position;delta.y=0;
            if(delta.magnitude<.18f){r.step++;return false;}Vector3 next=m.position+delta.normalized*Mathf.Min(delta.magnitude,s.speed*dt);
            if(!navigation.Ground(next,out var ground)||Mathf.Abs(ground.y-m.position.y)>.4f||navigation.clear!=null&&!navigation.clear(m.position,ground,s.radius,m.id)){
                r.path=null;r.retry=clock+.2f;navigation.Invalidate(m.id);
                // Two robots nose to nose keep refusing each other's detour: the newer one backs off, or both if that is not enough.
                // The search samples the ground more coarsely than the wheels do: remember the exact spot, or it proposes the same route forever.
                r.jams++;if(r.jams>2){r.jamSpots.RemoveAll(j=>j.until<clock);if(r.jamSpots.Count>5)r.jamSpots.RemoveAt(0);r.jamSpots.Add((next,clock+20));}MachineState facing=null;foreach(var o in State.machines)if(o.id!=m.id&&!o.packed&&o.IsRobot&&FlatDistance(o.position,m.position)<s.radius+Spec(o).radius+.4f&&(facing==null||FlatDistance(o.position,m.position)<FlatDistance(facing.position,m.position)))facing=o;
                if(facing!=null&&r.jams>(m.id>facing.id?1:6)&&YieldToTraffic(m,facing,destination,Mathf.Max(dt,.25f)))return false;
                // A breaker breaks what stops its wheels instead of looking for a way around it forever.
                if(m.IsBreaker&&r.jams>2){r.shut=true;r.digWay=next;r.retry=clock+1;}
                Status(m,MachineMode.Blocked,"Trajeto alterado · buscando desvio");return false;
            }
            foreach(var other in State.machines)if(other.id!=m.id&&!other.packed&&other.IsRobot&&FlatDistance(ground,other.position)<s.radius+Spec(other).radius+.12f&&FlatDistance(ground,other.position)<FlatDistance(m.position,other.position)){
                r.stalled+=dt;if(r.stalled>.7f){if(YieldToTraffic(m,other,destination,dt))return false;r.path=null;r.retry=clock+.15f;navigation.Invalidate(m.id);Status(m,MachineMode.Blocked,"Passagem ocupada · buscando desvio");}else m.message="Aguardando passagem";return false;
            }
            float distance=FlatDistance(m.position,ground),need=distance/s.speed*s.driveKW/3600;if(need>m.battery){Status(m,MachineMode.NoEnergy,"Sem energia · recuperação manual");return false;}
            Use(m,need);m.position=ground;m.yaw=Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360);m.animation=(m.animation+distance)%10000;r.stalled=0;r.jams=0;return false;
        }
        // Full or low on battery at the bottom of its own trench: it breaks a way out towards where it is going. The
        // bucket has no part in it, so what comes loose is thrown aside.
        void DigOut(MachineState m,Vector3 destination,float dt)
        {
            var s=Spec(m);float active=Mathf.Min(dt,m.battery*3600/s.workKW);if(active<=0)return;
            Vector3 origin=m.position+Vector3.up*.95f,way=destination-m.position;way.y=0;way.Normalize();
            // Walls first, then the low ice ahead, near and then as far as it reaches, and last what it stands on.
            int tries=digTurns.Length*6;
            for(int i=0;i<=tries;i++){
                float up=i%3==0?1.2f:i%3==1?.35f:-.1f,reach=i<digTurns.Length*3?1.7f:2.9f;
                var dir=i==tries?Vector3.down:(m.position+Quaternion.Euler(0,digTurns[i/3%digTurns.Length],0)*way*reach+Vector3.up*up-origin).normalized;
                if(game.state.volume.ExtractTarget(origin,dir,reach+.9f,game.state.secondRegion,out _,game.HeatObstacle)<0)continue;
                game.state.volume.heatingPlayer=m.owner;var loose=game.state.volume.Extract(origin,dir,reach+.9f,s.workPower*active,100,game.state.secondRegion,game.HeatObstacle);
                if(loose.Total<=0)continue;State.discardedSnow+=loose.Total;Use(m,s.workKW*active/3600);if(i<tries)m.yaw=Mathf.Repeat(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,360);m.message="Abrindo saída no gelo";return;
            }
            // Nothing left to break within reach: roll straight on, to what is.
            Vector3 next=m.position+way*Mathf.Min(s.speed*dt,FlatDistance(m.position,destination));float need=FlatDistance(m.position,next)/s.speed*s.driveKW/3600;
            if(need>m.battery||!navigation.Ground(next,out var ground)||Mathf.Abs(ground.y-m.position.y)>.4f||navigation.clear!=null&&!navigation.clear(m.position,ground,s.radius,m.id)||State.machines.Exists(o=>o.id!=m.id&&!o.packed&&o.IsRobot&&FlatDistance(ground,o.position)<s.radius+Spec(o).radius+.12f))return;
            Use(m,need);m.position=ground;m.yaw=Mathf.Repeat(Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg,360);m.message="Abrindo saída no gelo";
        }
        static readonly float[] digTurns={0,35,-35,70,-70};
        float Reserve(MachineState m,MachineState plant)=>Mathf.Max(Spec(m).battery*.18f,FlatDistance(m.position,plant.position)/Spec(m).speed*Spec(m).driveKW/3600*1.8f+.008f);
        void Robot(MachineState m,float dt)
        {
            // Legacy saves may contain a flying wheeled robot. Settle it under gravity,
            // even when paused, unpowered or unassigned; never teleport it to a job.
            m.airborne=false;
            var support=supportGround??navigation.ground;
            if(support!=null&&support(m.position,out var under,out _)){
                float gap=m.position.y-under.y;
                if(gap>.035f){m.fallSpeed=Mathf.Min(15,m.fallSpeed+9.8f*dt);m.position.y=Mathf.Max(under.y,m.position.y-m.fallSpeed*dt);Cache(m).path=null;Status(m,MachineMode.Blocked,"Apoio alterado · estabilizando no solo");return;}
                if(gap>=-.4f)m.position.y=under.y;
            }
            m.fallSpeed=0;
            if(!m.on){m.message="Pausado";return;}var plant=State.Find(m.plant);if(plant==null||plant.packed||!plant.on){Status(m,MachineMode.Waiting,"Associe uma usina ativa");return;}
            var s=Spec(m);var route=Cache(m);
            if(m.returning&&!m.chargeRequested&&!m.leavingDock&&m.mode!=MachineMode.Charging&&!AtDock(m,plant)&&route.dockSlot<0&&m.cargo<.00001&&m.battery>Reserve(m,plant)+.025f){m.returning=false;route.path=null;Status(m,MachineMode.Idle,"Bateria suficiente · retomando trabalho");}
            // With the plant empty nobody waits for a full battery: a partial one is enough to go and bring it ice.
            float leaveAt=plant.energy<=.03f?Mathf.Min(s.battery*.98f,Reserve(m,plant)+.14f):s.battery*.98f;
            if(!m.leavingDock&&AtDock(m,plant)&&m.battery>=leaveAt){m.returning=false;m.chargeRequested=false;m.leavingDock=true;RememberDock(m,plant);route.path=null;Status(m,MachineMode.Idle,"Recarga concluída · liberando posto");}
            if(m.leavingDock){Status(m,MachineMode.Travel,"Liberando ponto de recarga");if(Move(m,DockExit(m,plant),dt)){m.leavingDock=false;route.dockSlot=-1;route.path=null;route.retry=0;route.parking=!m.hasArea;Status(m,MachineMode.Idle,"Posto liberado");}return;}
            var belt=State.Find(m.belt);
            if(belt!=null&&Root(belt)?.id!=plant.id)belt=null;
            bool returning=m.returning||m.mode==MachineMode.Returning||m.mode==MachineMode.Charging||m.mode==MachineMode.NoEnergy||m.mode==MachineMode.Unloading;
            bool needsCharge=m.chargeRequested||m.battery<Reserve(m,plant)+.008f||m.mode==MachineMode.Charging;
            if(!needsCharge&&m.IsBreaker&&m.cargo>.00001f&&(returning||m.cargo>=s.cargo-.0001f||m.battery<Reserve(m,plant)+.008f||!m.hasArea)){
                m.returning=true;var receiver=Receiver(m,plant);if(belt==null||IceReceiver(belt)?.id!=receiver.id)belt=FirstBelt(receiver);var intake=belt??receiver;
                var queue=State.machines.FindAll(r=>r.IsBreaker&&!r.packed&&r.on&&Cache(r).delivery==receiver.id&&r.cargo>.00001f&&(r.returning||r.cargo>=Spec(r).cargo-.0001f||r.mode==MachineMode.Returning||r.mode==MachineMode.Unloading||r.battery<Reserve(r,plant)+.008f));// Whoever is closest unloads first, so a robot far away never holds back the ones already waiting.
                Vector3 tip=AutomationPorts.Dump(intake);queue.Sort((a,b)=>{int near=FlatDistance(a.position,tip).CompareTo(FlatDistance(b.position,tip));return near!=0?near:a.id.CompareTo(b.id);});int index=Mathf.Max(0,queue.IndexOf(m));
                Vector3 dock=tip-intake.Forward*(index*2.1f);Status(m,MachineMode.Returning,index==0?"Retornando para descarga":"Fila de descarga");
                if(!Move(m,dock,dt))return;if(index>0)return;Status(m,MachineMode.Unloading,"Descarregando gelo");m.yaw=Mathf.Repeat(intake.yaw+180,360);
                double amount=Math.Min(m.cargo,State.rules.lotSize);if(belt!=null?AddLot(belt,amount):Unload(receiver,ref amount,dt)){m.cargo-=amount;if(m.cargo<=.00000001){m.cargo=0;route.delivery=0;m.returning=false;route.path=null;route.nextSearch=0;Status(m,MachineMode.Idle,"Entrega concluída · retomando trabalho");}}
                else m.message=receiver.stock>=Spec(receiver).stock-.01f?"Depósito cheio · carga preservada":"Esteira ocupada · aguardando";return;
            }
            if(returning||m.chargeRequested||m.battery<Reserve(m,plant)+.008f){
                m.returning=true;Status(m,MachineMode.Returning,"Retornando para recarga");int slot=ReserveDock(m,plant);var queue=ChargeQueue(plant);int index=Mathf.Max(0,queue.IndexOf(m));
                Vector3 dock=slot>=0?AutomationPorts.Dock(plant,slot):WaitingPoint(plant,index);
                if(!Move(m,dock,dt))return;if(slot<0){m.message="Fila de recarga · aguardando posto livre";return;}
                Status(m,MachineMode.Charging,plant.energy<=.000001f?"Sem energia na usina · entregue gelo":plant.energy<=EnergyFloor(plant,m)+.000001f?"Energia reservada a prioridades maiores · aguardando":"Recarregando fisicamente na usina");
                if(m.battery>=leaveAt){m.returning=false;m.chargeRequested=false;m.leavingDock=true;Status(m,MachineMode.Idle,"Bateria pronta · liberando posto");route.path=null;}return;
            }
            if(clock>=route.parkRetry&&(m.mode==MachineMode.Empty||!m.hasArea)&&FlatDistance(m.position,AutomationPorts.Exit(plant))<1.4f)route.parking=true;
            if(route.parking){Status(m,MachineMode.Travel,"Liberando corredor da recarga");var park=plant.Point(new Vector3((plant.kind==MachineKind.AdvancedPlant?4.6f:3.6f)+7.5f+(m.id%2)*2.4f,0,-4.5f-(m.id%3)*2.4f));if(Move(m,park,dt)){route.parking=false;route.path=null;route.retry=0;Status(m,MachineMode.Idle,"Corredor livre · retomando trabalho");route.nextSearch=0;}else if(m.mode==MachineMode.Blocked){route.parking=false;route.parkRetry=clock+15;route.path=null;route.nextSearch=clock+.5f;Status(m,MachineMode.Idle,"Estacionamento indisponível · buscando trabalho");}return;}
            if(!m.hasArea&&!m.automaticArea){Status(m,MachineMode.Empty,"Defina uma área no mapa");return;}
            if(!m.hasArea){if(clock<route.nextSearch)return;m.automaticArea=true;if(!FindAnyArea(m)){if(!navigation.Deferred)Status(m,MachineMode.Empty,NothingNear);route.nextSearch=clock+(navigation.Deferred?.05f:5);return;}}
            // No way to any work from here: go back to the plant, breaking a way out if need be, and start from there.
            if(route.leaving){
                if(!route.shut)Status(m,MachineMode.Travel,"Voltando para perto da usina");
                if(FlatDistance(m.position,plant.position)>HomeRadius&&!Move(m,AutomationPorts.Exit(plant),dt))return;
                route.leaving=false;route.path=null;route.nextSearch=0;Status(m,MachineMode.Idle,"Procurando outro caminho");
            }
            if(m.mode!=MachineMode.Working&&m.mode!=MachineMode.Travel){if(clock<route.nextSearch)return;if(!FindWork(m)){if(!navigation.Deferred&&m.mode==MachineMode.Blocked&&m.IsBreaker&&FlatDistance(m.position,plant.position)>HomeRadius){route.leaving=true;route.path=null;route.retry=0;}route.nextSearch=clock+(navigation.Deferred?.05f:5);return;}}
            {Status(m,MachineMode.Travel,"Indo à face acessível");if(!Move(m,m.goal,dt)){if(m.mode==MachineMode.Blocked){route.nextSearch=clock+.5f;route.avoidTarget=m.target;route.avoidUntil=clock+8;route.workChoices=null;}return;}}
            Vector3 origin=m.position+Vector3.up*.95f,dir=(m.target-origin).normalized;m.yaw=Mathf.Repeat(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,360);if(Vector3.Distance(origin,m.target)>3.5f){Status(m,MachineMode.Idle,"Procurando outra face");return;}
            float available=Mathf.Max(0,m.battery-Reserve(m,plant)),active=Mathf.Min(dt,available*3600/s.workKW);if(active<=0){Status(m,MachineMode.Returning,"Reserva para retorno");return;}
            game.state.volume.heatingPlayer=m.owner;float removed=0,lastIce=0;
            {var amount=game.state.volume.Extract(origin,dir,3.5f,s.workPower*active,(float)(s.cargo-m.cargo),game.state.secondRegion,game.HeatObstacle,false,WorkMask(m));m.cargo+=amount.ice;State.extractedIce+=amount.ice;State.discardedSnow+=amount.snow;removed=amount.Total;lastIce=amount.ice;}
            if(removed>0){route.emptyAttempts=0;Use(m,s.workKW*active/3600);Status(m,MachineMode.Working,!m.IsBreaker?"Derretendo superfície visível":route.tunnel?"Abrindo caminho até a área":lastIce>0?"Quebrando e coletando gelo":"Removendo neve do caminho");}
            else {if(++route.emptyAttempts>=2){route.avoidTarget=m.target;route.avoidUntil=clock+12;route.emptyAttempts=0;route.workChoices=null;}Status(m,MachineMode.Idle,"Reposicionando cabeçote");route.nextSearch=clock+.4f;route.path=null;}
        }
        bool FindWork(MachineState m)
        {
            // Ice first, which is what pays; with no ice left to reach, the snow goes too.
            var cache=Cache(m);navigation.NewSearch();
            if(cache.tunnel){if(Tunnel(m))return true;if(navigation.Deferred)return false;cache.tunnel=false;}
            bool snow=cache.workChoices!=null&&cache.workSnow;
            if(FindGroundWork(m,snow))return true;if(navigation.Deferred)return false;
            if(m.automaticArea){if(FindAnyArea(m))return true;if(!navigation.Deferred)Status(m,m.cargo>0?MachineMode.Returning:MachineMode.Empty,m.cargo>0?"Área concluída · retornando com carga":NothingNear);return false;}
            if(!m.IsBreaker)return false;if(!snow){if(FindGroundWork(m,true))return true;if(navigation.Deferred)return false;}
            if(m.mode!=MachineMode.Blocked)return false;
            cache.tunnel=true;if(Tunnel(m))return true;if(!navigation.Deferred)cache.tunnel=false;return false;
        }
        const float TunnelRadius=3,HomeRadius=7;
        // Farther than this from its plant a breaker works from cleared ground only: walking over the glacier it could reach
        // places from which, once loaded, there was no way back.
        const float IceWalk=15;
        // An area marked behind ice has no way in: open one, straight from the power plant, by breaking whatever is first
        // on that line. It always starts at the plant so every trip continues the same passage.
        bool Tunnel(MachineState m)
        {
            var cache=Cache(m);if(cache.workChoices!=null&&(FindGroundWork(m,true)||navigation.Deferred))return cache.workChoices==null;
            var plant=State.Find(m.plant);if(plant==null)return false;Vector3 way=m.area-plant.position;way.y=0;float length=way.magnitude;
            // The whole width of the robot, not just the middle: it could not follow a passage narrower than itself.
            float half=Spec(m).radius+.7f;Vector3 forward=way/length,side=new Vector3(forward.z,0,-forward.x);int tries=0;cache.deadDigs.RemoveAll(a=>a.until<clock);
            for(float d=Spec(plant).radius;d<length;d+=.5f)foreach(float across in new[]{0,-.5f,.5f,-1f,1f}){
                var p=plant.position+forward*d+side*(across*half);float bed=IceLandscape.Bedrock(p.x,p.z);
                foreach(float up in new[]{.45f,.95f,1.6f}){
                    p.y=bed+up;if(game.state.volume.SampleDensity(p)<.5f||cache.deadDigs.Exists(a=>FlatDistance(a.at,p)<1.5f))continue;
                    cache.digArea=p;if(FindGroundWork(m,true))return true;if(navigation.Deferred||++tries>=4)return false;break;
                }
            }return false;
        }
        const string NothingNear="Nada ao alcance · leve para perto da neve ou marque uma área no mapa";
        // Whatever can be hit from where the robot already stands needs no route. Without this, a breaker that dug a
        // narrow trench into a low sheet of ice stood in it unable to climb out, with ice all around it.
        bool FindWorkHere(MachineState m,bool snow)
        {
            var volume=game.state.volume;var cache=Cache(m);var inside=WorkMask(m);Vector3 origin=m.position+Vector3.up*.95f,best=default;float nearest=float.MaxValue;
            var at=VolumeWorld.Grid(Mathf.Max(0,VolumeWorld.At(new Vector3(m.position.x,.5f,m.position.z))));int floor=Mathf.FloorToInt(m.position.y);float lowest=LowestWork(m.position);
            for(int z=Mathf.Max(0,at.z-4);z<=Mathf.Min(VolumeWorld.NZ-1,at.z+4);z++)for(int x=Mathf.Max(0,at.x-4);x<=Mathf.Min(VolumeWorld.NX-1,at.x+4);x++)for(int y=Mathf.Max(0,floor-1);y<=Mathf.Min(VolumeWorld.NY-1,floor+4);y++){
                int id=VolumeWorld.Id(x,y,z);var mass=volume.Get(id);if(mass.Total<=0||!game.state.secondRegion&&VolumeWorld.Region(id)==1)continue;
                Vector3 point=VolumeWorld.Center(id);float distance=Vector3.Distance(origin,point);if(distance>=nearest||distance>3.4f||!inside(point)||volume.NodeDensity(id,mass)<.5f)continue;
                if(m.IsBreaker&&!snow&&mass.ice<=0&&!IceNear(volume,x,y,z)||point.y<lowest||clock<cache.avoidUntil&&Vector3.Distance(point,cache.avoidTarget)<1.1f||Claimed(m,point))continue;
                if(volume.ExtractTarget(origin,(point-origin).normalized,3.5f,game.state.secondRegion,out _,game.HeatObstacle,false,inside)<0)continue;
                nearest=distance;best=point;
            }
            if(nearest>3.4f)return false;cache.path=null;cache.step=0;cache.goal=m.goal=m.position;m.target=best;Status(m,MachineMode.Travel,"Face acessível localizada");return true;
        }
        // On rock it may break everything down to the ground. Standing on ice it leaves alone what holds it up, or it
        // would sink into a pit of its own making.
        static float LowestWork(Vector3 stand)=>stand.y<IceLandscape.Bedrock(stand.x,stand.z)+.35f?-1:stand.y-.1f;
        bool FindGroundWork(MachineState m,bool snow=false)
        {
            var cache=Cache(m);if(cache.workChoices!=null){m.area=cache.workArea;m.areaRadius=cache.workRadius;m.hasArea=true;return ResolveGroundWork(m,cache.workChoices,true);}
            navigation.NewSearch();cache.workSnow=snow;if(FindWorkHere(m,snow))return true;
            var volume=game.state.volume;var choices=new List<(Vector3 target,Vector3 stand,float cost)>();bool exists=false;
            var inside=WorkMask(m);var home=State.Find(m.plant);
            void Candidate(Vector3 point,Vector3 normal){
                if(Claimed(m,point))return;
                if(clock<cache.avoidUntil&&Vector3.Distance(point,cache.avoidTarget)<2.2f)return;
                Vector3 stand=point+normal*2.05f;if(!navigation.Ground(stand,out stand)||Mathf.Abs(point.y-(stand.y+.95f))>2.3f||point.y<LowestWork(stand)||m.IsBreaker&&LowestWork(stand)>0&&(home==null||FlatDistance(stand,home.position)>IceWalk))return;
                // One option for each place: ten faces of the same unreachable corner would hide every other way in.
                float cost=FlatDistance(m.position,stand);if(choices.Count>=6&&cost>=choices[choices.Count-1].cost||choices.Exists(c=>c.cost<=cost&&FlatDistance(c.stand,stand)<2.4f))return;
                foreach(var other in State.machines)if(other.id!=m.id&&!other.packed&&other.IsRobot&&FlatDistance(stand,other.position)<Spec(m).radius+Spec(other).radius+.3f)return;
                Vector3 origin=stand+Vector3.up*.95f,dir=(point-origin).normalized;if(Vector3.Distance(point,origin)>3.4f||!volume.Trace(origin,dir,3.5f,out var hit,out _,false)||Vector3.Distance(hit,point)>1.1f||volume.ExtractTarget(origin,dir,3.5f,game.state.secondRegion,out _,game.HeatObstacle,false,inside)<0)return;
                if(navigation.clear!=null&&!navigation.clear(stand,stand+Vector3.up*.01f,Spec(m).radius,m.id))return;
                choices.RemoveAll(c=>FlatDistance(c.stand,stand)<2.4f);choices.Add((point,stand,cost));choices.Sort((a,b)=>a.cost.CompareTo(b.cost));if(choices.Count>6)choices.RemoveAt(6);
            }
            Vector3 centre=cache.tunnel?cache.digArea:m.area;float reach=cache.tunnel?TunnelRadius:m.areaRadius;
            int minX=Mathf.Clamp(Mathf.FloorToInt(centre.x-reach-IceLandscape.MinX),0,VolumeWorld.NX-1),maxX=Mathf.Clamp(Mathf.CeilToInt(centre.x+reach-IceLandscape.MinX),0,VolumeWorld.NX-1),minZ=Mathf.Clamp(Mathf.FloorToInt(centre.z-reach-IceLandscape.Front),0,VolumeWorld.NZ-1),maxZ=Mathf.Clamp(Mathf.CeilToInt(centre.z+reach-IceLandscape.Front),0,VolumeWorld.NZ-1);
            foreach(var p in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right}){
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++){
                    if(!inside(VolumeWorld.Center(VolumeWorld.Id(x,0,z))))continue;
                    for(int y=0;y<VolumeWorld.NY;y++){
                        int id=VolumeWorld.Id(x,y,z);var mass=volume.Get(id);if(mass.Total<=0||!game.state.secondRegion&&VolumeWorld.Region(id)==1)continue;
                        // Ice too worn to be drawn cannot be hit either: it is neither work nor an obstacle.
                        if(volume.NodeDensity(id,mass)<.5f)continue;if(!m.IsBreaker||snow||mass.ice>0)exists=true;
                        Vector3 point=VolumeWorld.Center(id);if(point.y<m.position.y-.5f||point.y>m.position.y+3.1f)continue;
                        int neighbor=VolumeWorld.At(point+p);if(neighbor>=0&&volume.Get(neighbor).Total>0&&volume.NodeDensity(neighbor,volume.Get(neighbor))>=.5f)continue;
                        // Breakers dig through snow that covers ice (discarding it) but
                        // leave snow far from any ice for when no ice can be reached.
                        if(m.IsBreaker&&!snow&&mass.ice<=0&&!IceNear(volume,x,y,z))continue;Candidate(point,p);
                    }
                }
            }
            foreach(var f in volume.fragments){int budget=160;foreach(int id in f.cells.Keys){if(--budget<0)break;Vector3 p=f.ToWorld(VolumeWorld.Center(id));if(!inside(p))continue;exists=true;Vector3 n=m.position-p;n.y=0;if(n.sqrMagnitude<.01f)n=Vector3.back;Candidate(p,n.normalized);}}
            return ResolveGroundWork(m,choices,exists);
        }
        static bool IceNear(VolumeWorld volume,int x,int y,int z)
        {
            for(int k=Mathf.Max(0,z-2);k<=Mathf.Min(VolumeWorld.NZ-1,z+2);k++)for(int j=Mathf.Max(0,y-2);j<=Mathf.Min(VolumeWorld.NY-1,y+2);j++)for(int i=Mathf.Max(0,x-2);i<=Mathf.Min(VolumeWorld.NX-1,x+2);i++)if(volume.Get(i,j,k).ice>0)return true;
            return false;
        }
        bool ResolveGroundWork(MachineState m,List<(Vector3 target,Vector3 stand,float cost)> choices,bool exists)
        {
            var cache=Cache(m);cache.workChoices=null;
            while(choices.Count>0){var choice=choices[0];var path=navigation.Find(m.position,choice.stand,Spec(m).radius,m.id);if(path==null){if(navigation.Deferred){cache.workChoices=choices;cache.workArea=m.area;cache.workRadius=m.areaRadius;Status(m,MachineMode.Waiting,"Planejando trajeto");return false;}choices.RemoveAt(0);continue;}var route=Cache(m);route.path=path;route.step=0;route.goal=choice.stand;m.goal=choice.stand;m.target=choice.target;Status(m,MachineMode.Travel,"Face acessível localizada");return true;}
            if(!exists){Status(m,MachineMode.Empty,"Área concluída · sem material");if(m.IsBreaker&&m.cargo>0)Status(m,MachineMode.Returning,"Área concluída · retornando com carga");}
            else Status(m,MachineMode.Blocked,"Sem acesso · mude o quebrador de lugar ou marque outra área");
            // Route searches span many frames, so an automatic breaker must remember which places already failed.
            if(cache.tunnel)cache.deadDigs.Add((cache.digArea,clock+30));
            else if(m.automaticArea)(cache.workSnow?cache.deadSnow:cache.deadAreas).Add((m.area,clock+90));return false;
        }
    }
}
