using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    // Values are stored as integers in saves and snapshots, and index AutomationRules.specs.
    // Never reorder or delete: retired kinds keep their number and are converted on load.
    public enum MachineKind { Plant,AdvancedPlant,Breaker,AdvancedBreaker,Belt,RetiredMelter,RetiredVacuum,RetiredAdvancedVacuum,RetiredSnowStation,WaterMelter,Tank,Purifier,Seller,Splitter,Pipe,RetiredAdvancedMelter,ThermalDrone,AdvancedThermalDrone,DroneStation,ThermalCannon,AdvancedThermalCannon,VehicleDock,AutomaticThermalVehicle,ThermalSaucer }
    public enum MachineMode { Idle,Travel,Working,Unloading,Returning,Charging,Waiting,Blocked,Empty,NoEnergy }
    [Serializable] public sealed class MachineSpec
    {
        public string title;public int price;public float radius,battery,cargo,speed,workPower,driveKW,workKW,stock,energy,processRate,yieldKWh,outputKW,chargeKW,seed,beamRadius,hoverHeight,range;public int docks=1;
    }
    [Serializable] public sealed partial class AutomationRules
    {
        public float beltSpeed=1.1f,beltCapacity=2,lotSize=.4f,beltKW=1,manualCargo=6,manualEffort=8;
        public MachineSpec[] specs={
            new MachineSpec{title="Usina glacial básica",price=2500,radius=2.65f,stock=30,energy=4,processRate=.02f,yieldKWh=1,outputKW=60,chargeKW=30,seed=.6f},
            new MachineSpec{title="Usina glacial avançada",price=8000,radius=3.35f,stock=90,energy=16,processRate=.055f,yieldKWh=1.6f,outputKW=180,chargeKW=60,seed=1.2f,docks=2},
            new MachineSpec{title="Quebrador básico",price=3000,radius=.65f,battery=.32f,cargo=3,speed=2.1f,workPower=6,driveKW=3,workKW=12},
            new MachineSpec{title="Quebrador avançado",price=7500,radius=.85f,battery=.8f,cargo=8,speed=3,workPower=12,driveKW=5,workKW=20},
            new MachineSpec{title="Esteira modular · 5 m",price=200,radius=.48f},
            new MachineSpec{title="Derretedor polar (descontinuado)",price=15000,radius=.65f,battery=.5f,speed=2,workPower=15,driveKW=3,workKW=12}
        };
        public float iceLitres=900,rawPrice=.2f,purePrice=.55f,purificationYield=.9f,pipeFlow=120;
        public const int KindCount=24;
        // Largest work circle each machine may be given: basic models cover smaller sectors.
        public static float MaxAreaRadius(MachineKind k)=>k==MachineKind.Breaker?8:k==MachineKind.AdvancedBreaker?14:k==MachineKind.ThermalDrone?10:k==MachineKind.AdvancedThermalDrone?18:k==MachineKind.AdvancedThermalCannon?16:0;
        public AutomationRules(){ExpandCatalog();InstallThermalVehicles();} public void ExpandCatalog(){
            ExpandOriginal();if(specs==null||specs.Length<16||specs.Length>=KindCount)return;
            // Thermal drones replace the ground melters (5 and 15, refunded on load).
            var added=new[]{
                new MachineSpec{title="Drone termico basico",price=12000,radius=.7f,battery=.6f,speed=6,workPower=10,driveKW=2.5f,workKW=10,beamRadius=1.1f,hoverHeight=3},
                new MachineSpec{title="Drone termico avancado",price=32000,radius=1,battery=1.6f,speed=8,workPower=22,driveKW=4,workKW=20,beamRadius=2,hoverHeight=4},
                new MachineSpec{title="Estacao de drones",price=4000,radius=2.1f,chargeKW=25,docks=4},
                // Keep the retired basic vehicle's slot for loading older saves.
                new MachineSpec{title="Canhao termico basico",price=9000,radius=1.1f,speed=45,workPower=70,workKW=40,beamRadius=2.2f,range=40},
                new MachineSpec{title="Canhao termico avancado",price=28000,radius=1.4f,speed=90,workPower=140,workKW=75,beamRadius=3.2f,range=70},
                VehicleDockSpecification(),
                null,
                ThermalSaucerSpecification()
            };
            int start=specs.Length;Array.Resize(ref specs,KindCount);for(int i=start;i<KindCount;i++)specs[i]=added[i-16];
        }
        void ExpandOriginal(){
            if(specs==null||specs.Length!=6)return;
            specs[5].price=15000;iceLitres=900;rawPrice=.2f;purePrice=.55f;purificationYield=.9f;pipeFlow=120;
            var extra=new[]{
                // Retired snow-only machines: kept only so old saves can be refunded at their price.
                new MachineSpec{title="Aspirador basico (descontinuado)",price=3500,radius=.65f},
                new MachineSpec{title="Aspirador avancado (descontinuado)",price=8500,radius=.85f},
                new MachineSpec{title="Estacao de neve (descontinuada)",price=1000,radius=1.1f},
                new MachineSpec{title="Derretedor industrial",price=2000,radius=1.3f,stock=30,energy=0,processRate=.15f,workKW=12},
                new MachineSpec{title="Reservatorio",price=750,radius=1.15f,stock=3000,processRate=120,workKW=1},
                new MachineSpec{title="Purificador",price=2500,radius=1.1f,stock=2000,processRate=70,workKW=8},
                new MachineSpec{title="Terminal de venda",price=1500,radius=.85f,stock=2000,processRate=100,workKW=2},
                new MachineSpec{title="Divisor de esteira",price=800,radius=.9f,stock=4,processRate=.4f,workKW=1},
                new MachineSpec{title="Tubulacao - 5 m",price=100,radius=.35f,stock=500,processRate=120,workKW=1},
                new MachineSpec{title="Derretedor polar avancado (descontinuado)",price=35000,radius=.85f,battery=1.2f,speed=3.5f,workPower=24,driveKW=4,workKW=18}
            };
            Array.Resize(ref specs,16);Array.Copy(extra,0,specs,6,extra.Length);
        }
        public void Validate(){ExpandCatalog();InstallThermalVehicles();ApplyBalance();ApplyWaterBalance();if(specs==null||specs.Length!=KindCount)throw new InvalidDataException("Automation catalog");if(!Good(iceLitres,1,1000)||!Good(rawPrice,.001f,100)||!Good(purePrice,rawPrice,100)||!Good(purificationYield,.01f,1)||!Good(pipeFlow,1,10000))throw new InvalidDataException("Water parameters");foreach(var s in specs){if(s==null||string.IsNullOrEmpty(s.title)||s.title.Length>80||s.price<0||s.price>5000000||s.docks<1||s.docks>4)throw new InvalidDataException("Machine specification");foreach(float f in new[]{s.radius,s.battery,s.cargo,s.speed,s.workPower,s.driveKW,s.workKW,s.stock,s.energy,s.processRate,s.yieldKWh,s.outputKW,s.chargeKW,s.seed,s.beamRadius,s.hoverHeight,s.range})if(!Good(f,0,10000))throw new InvalidDataException("Machine parameter");}if(!Good(beltSpeed,.1f,10)||!Good(beltCapacity,.1f,20)||!Good(lotSize,.05f,2)||lotSize>beltCapacity||!Good(beltKW,.01f,20)||!Good(manualCargo,1,64)||!Good(manualEffort,.1f,40))throw new InvalidDataException("Logistics parameters");for(int i=0;i<specs.Length;i++){var s=specs[i];if(s.radius<.2f)throw new InvalidDataException("Footprint");if(i<2&&(s.stock<1||s.energy<.1f||s.processRate<=0||s.yieldKWh<=0||s.outputKW<=0||s.chargeKW<=0||s.seed>s.energy))throw new InvalidDataException("Plant parameters");if((i==2||i==3||i==16||i==17)&&(s.battery<.05f||s.speed<.1f||s.driveKW<=0||s.workKW<=0||s.workPower<=0))throw new InvalidDataException("Robot parameters");if((i==16||i==17)&&(s.beamRadius<.3f||s.hoverHeight<1.5f))throw new InvalidDataException("Drone parameters");if(i==18&&s.chargeKW<=0)throw new InvalidDataException("Drone station parameters");if((i==19||i==20||i==(int)MachineKind.AutomaticThermalVehicle)&&(s.battery<=0||s.driveKW<=0||s.workPower<=0||s.workKW<=0||s.speed<=0||s.range<10||s.beamRadius<.5f))throw new InvalidDataException("Cannon parameters");}}
        public static bool Good(float f,float low,float high)=>Expedition.Finite(f)&&f>=low&&f<=high;
        public static bool Good(double f,double low,double high)=>!double.IsNaN(f)&&!double.IsInfinity(f)&&f>=low&&f<=high;
    }
    [Serializable] public sealed class MachineState
    {
        public int id,owner,plant,belt,next,bend,transferTerminal;public MachineKind kind;public Vector3 position,area,goal,target;public bool taskComplete,chargeRequested;public double taskInitial,taskRemaining;public float yaw,areaRadius=4,battery,energy,generatedKW,consumedKW,animation,fallSpeed;public double cargo,stock,processedLitres,waterReserve,pendingSaleLitres,transferRemaining,rawWater,pureWater,soldLitres,revenue,saleRemainder;public int output,alternate;public int splitPercent=50;public bool transferPure;public bool autoSell,splitFallback=true;public bool packed=true,on=true,hasArea,seedGranted,returning,leavingDock,automaticArea,airborne;public MachineMode mode;public string message="No inventário";
        public bool IsPlant=>kind==MachineKind.Plant||kind==MachineKind.AdvancedPlant;
        public bool IsWaterPlant=>kind==MachineKind.WaterMelter;
        // Water plant upgrade: twice the ice per minute.
        public bool upgraded;
        // Smoothed sales income of a terminal, in $ per minute.
        public float saleRate;
        public bool IsBreaker=>kind==MachineKind.Breaker||kind==MachineKind.AdvancedBreaker;
        public static bool Retired(MachineKind k)=>k==MachineKind.RetiredVacuum||k==MachineKind.RetiredAdvancedVacuum||k==MachineKind.RetiredSnowStation||k==MachineKind.RetiredMelter||k==MachineKind.RetiredAdvancedMelter||k==MachineKind.ThermalCannon||k==MachineKind.Tank||k==MachineKind.Splitter||k==MachineKind.Pipe;
        public bool IsRobot=>IsBreaker;public bool IsDrone=>kind==MachineKind.ThermalDrone||kind==MachineKind.AdvancedThermalDrone;public bool IsDroneStation=>kind==MachineKind.DroneStation;public bool IsMobile=>IsRobot||IsDrone;
        // One thermal car: anyone can drive it, and the autopilot is an upgrade installed on it. With the pilot on
        // (autoMode) it works its map area by itself whenever nobody is at the wheel.
        public bool autopilot;
        public bool IsCar=>kind==MachineKind.AdvancedThermalCannon;
        public bool HasAutopilot=>IsCar&&autopilot;
        public bool SelfDriving=>HasAutopilot&&autoMode&&operatorSlot==0;
        public bool IsVehicle=>IsCannon;public bool IsVehicleDock=>kind==MachineKind.VehicleDock;public bool IsCannon=>IsCar||IsSaucer;public bool IsSaucer=>kind==MachineKind.ThermalSaucer;public bool UsesArea=>IsMobile||HasAutopilot;
        // Cannon turret: absolute aim (degrees) and the operator as player id + 1 (0 = nobody).
        public float aimYaw,aimPitch;public int operatorSlot;
        public Vector3 driveVelocity;public Vector3 groundNormal=Vector3.up;public float steering,wheelAngle;public float yawVelocity;public int chargeStation,vehicleVersion;public bool docked;
        // Energy priority: 0 automatic (by kind), 1 high, 2 medium, 3 low.
        public int priority;
        public static int DefaultPriority(MachineKind k)=>k==MachineKind.DroneStation||k==MachineKind.VehicleDock||k==MachineKind.ThermalCannon?2:k==MachineKind.AdvancedThermalCannon?3:1;
        public int EffectivePriority=>priority>=1&&priority<=3?priority:DefaultPriority(kind);
        public bool UsesPower=>IsRobot||kind==MachineKind.Belt||IsWater||IsDroneStation||IsVehicleDock;
        public static string PriorityName(int p)=>p==1?"Alta":p==2?"Média":"Baixa";
        // Share of the plant storage kept back from each tier, so higher tiers keep running when energy is short.
        public static float ReserveShare(int p)=>p==1?0:p==2?.25f:.5f;public bool autoMode; public bool IsWater=>(int)kind>=(int)MachineKind.WaterMelter&&(int)kind<=(int)MachineKind.Pipe; public bool AcceptsIce=>IsPlant||IsWaterPlant;
        public Quaternion Rotation=>(IsVehicle?Quaternion.FromToRotation(Vector3.up,groundNormal.sqrMagnitude>.1f?groundNormal.normalized:Vector3.up):Quaternion.identity)*Quaternion.Euler(0,yaw,0);
        public Vector3 Forward=>Rotation*Vector3.forward;
        public Vector3 Point(Vector3 local)=>position+Rotation*local;
    }
    [Serializable] public sealed class IceLot {public int id,belt;public double ice;public float progress;}
    [Serializable] public sealed class AutomationState
    {
        public int nextId=1,nextLot=1;public AutomationRules rules=AutomationCatalog.Load();public List<MachineState> machines=new List<MachineState>();public List<IceLot> lots=new List<IceLot>();public double extractedIce,discardedSnow,processedIce,generatedEnergy,spentEnergy,retiredRefund,waterProduced,waterPurified,waterSold,waterRevenue,waterWaste;
        public double SaleAvailable(MachineState terminal){double total=terminal.rawWater+terminal.pureWater;foreach(var m in machines)if(!m.packed&&m.transferTerminal==terminal.id)total+=m.transferRemaining;return total;}
        // This is a hot path for cargo, power and physical connections. Avoid a captured
        // predicate allocation on every lookup; keep first-match semantics after save/load.
        public MachineState Find(int id){for(int i=0;i<machines.Count;i++)if(machines[i].id==id)return machines[i];return null;}
        // The car that a player's next autopilot goes to: their first car without one.
        public MachineState PilotCandidate(int owner)=>machines.Find(m=>m.IsCar&&!m.autopilot&&m.owner==owner);
        // Remove retired machines from older saves, refund their catalogue price once
        // and clear links that pointed at them. Safe to run repeatedly.
        public int RetireDiscontinued(Worker[] players)
        {
            if(machines==null)return 0;DropOldBatches();var removed=new HashSet<int>();
            // The separate automatic car became the one thermal car with its autopilot already installed.
            foreach(var m in machines)if(m!=null&&m.kind==MachineKind.AutomaticThermalVehicle){m.kind=MachineKind.AdvancedThermalCannon;m.autopilot=m.autoMode=true;}
            for(int i=machines.Count-1;i>=0;i--){
                var m=machines[i];if(m==null||!MachineState.Retired(m.kind))continue;removed.Add(m.id);machines.RemoveAt(i);
                int index=(int)m.kind;int price=rules?.specs!=null&&index<rules.specs.Length&&rules.specs[index]!=null?Mathf.Clamp(rules.specs[index].price,0,5000000):0;
                Worker owner=null;if(players!=null)foreach(var w in players)if(w!=null&&w.id==m.owner)owner=w;if(owner==null&&players!=null)foreach(var w in players)if(w!=null&&w.id==0)owner=w;
                // Water and ice left inside are paid too, at the prices the save was played with.
                double contents=m.kind==MachineKind.Tank||m.kind==MachineKind.Pipe||m.kind==MachineKind.Splitter?Contents(m):0;if(AutomationRules.Good(contents,0,1000000))price+=(int)Math.Round(contents);
                if(owner!=null&&price>0){owner.money=(int)Math.Min(100000000L,(long)owner.money+price);retiredRefund+=price;}
            }
            if(removed.Count==0)return 0;
            foreach(var m in machines){if(m==null)continue;if(removed.Contains(m.belt))m.belt=0;if(removed.Contains(m.next))m.next=0;if(removed.Contains(m.output))m.output=0;if(removed.Contains(m.alternate))m.alternate=0;if(removed.Contains(m.plant))m.plant=0;}
            if(lots!=null)lots.RemoveAll(l=>l==null||removed.Contains(l.belt));
            Debug.Log("Retired "+removed.Count+" discontinued machine(s) from an older save; price refunded to owners.");return removed.Count;
        }
        double Contents(MachineState m)=>rules==null?0:Math.Max(0,m.rawWater)*rules.rawPrice+Math.Max(0,m.pureWater)*rules.purePrice+(m.kind==MachineKind.Splitter?Math.Max(0,m.stock)*rules.iceLitres*rules.rawPrice:0);
        // Sales are automatic now: batches that an older save had waiting go back to being ordinary stock.
        void DropOldBatches(){foreach(var m in machines)if(m!=null){m.transferTerminal=0;m.transferRemaining=0;m.pendingSaleLitres=0;m.alternate=0;}}
        public void Validate()
        {
            if(rules==null||machines==null||machines.Count>64||lots==null||lots.Count>256||nextId<1||nextLot<1)throw new InvalidDataException("Automation state");rules.Validate();var ids=new HashSet<int>();
            foreach(var m in machines){if(m==null||m.id<=0||m.id>=nextId||!ids.Add(m.id)||m.owner<0||m.owner>3||(int)m.kind<0||(int)m.kind>=AutomationRules.KindCount||MachineState.Retired(m.kind)||m.kind==MachineKind.AutomaticThermalVehicle||(int)m.mode<0||(int)m.mode>9||!Point(m.position)||!Point(m.area)||!Point(m.goal)||!Point(m.target)||!AutomationRules.Good(m.yaw,-360,360)||!AutomationRules.Good(m.areaRadius,1,40)||m.bend<-1||m.bend>1||m.message==null||m.message.Length>120)throw new InvalidDataException("Machine state");var s=rules.specs[(int)m.kind];if(!AutomationRules.Good(m.energy,0,s.energy+.001f)||!AutomationRules.Good(m.stock,0,s.stock+.001f)||!AutomationRules.Good(m.battery,0,s.battery+.001f)||!AutomationRules.Good(m.cargo,0,s.cargo+.001f)||!AutomationRules.Good(m.generatedKW,0,100000)||!AutomationRules.Good(m.consumedKW,0,100000)||!AutomationRules.Good(m.animation,0,100000)||!AutomationRules.Good(m.fallSpeed,0,30)||(m.IsPlant&&!m.seedGranted)||!AutomationRules.Good(m.aimYaw,-360,720)||!AutomationRules.Good(m.aimPitch,-90,90)||!AutomationRules.Good(m.driveVelocity.x,-25,25)||!AutomationRules.Good(m.driveVelocity.y,-30,30)||!AutomationRules.Good(m.driveVelocity.z,-25,25)||!AutomationRules.Good(m.yawVelocity,-45,45)||m.vehicleVersion<0||m.vehicleVersion>1||m.operatorSlot<0||m.operatorSlot>4||m.priority<0||m.priority>3)throw new InvalidDataException("Machine resources");}
            foreach(var m in machines){if(m.chargeStation!=0&&Find(m.chargeStation)?.IsVehicleDock!=true)throw new InvalidDataException("ThermalVehicle dock connection");if(m.plant!=0&&!(m.IsDrone?Find(m.plant)?.IsDroneStation??false:Find(m.plant)?.IsPlant??false)||m.belt!=0&&Find(m.belt)?.kind!=MachineKind.Belt||m.next!=0&&(Find(m.next)==null||(!Find(m.next).AcceptsIce&&Find(m.next).kind!=MachineKind.Belt)))throw new InvalidDataException("Machine connection");}
            foreach(var m in machines){foreach(double d in new[]{m.taskInitial,m.taskRemaining,m.waterReserve,m.processedLitres,m.pendingSaleLitres,m.transferRemaining,m.rawWater,m.pureWater,m.soldLitres,m.revenue,m.saleRemainder})if(!AutomationRules.Good(d,0,100000000))throw new InvalidDataException("Water resources");var cap=m.kind==MachineKind.WaterMelter?3000:rules.specs[(int)m.kind].stock;if(!AutomationRules.Good(m.rawWater,0,cap+.001)||!AutomationRules.Good(m.pureWater,0,cap+.001)||!AutomationRules.Good(m.saleRate,0,100000000)||m.kind!=MachineKind.Purifier&&m.rawWater>0&&m.pureWater>0)throw new InvalidDataException("Water capacity");if(m.transferTerminal!=0&&Find(m.transferTerminal)?.kind!=MachineKind.Seller||m.output!=0&&Find(m.output)==null||m.alternate!=0&&Find(m.alternate)==null||m.splitPercent<0||m.splitPercent>100)throw new InvalidDataException("Water connection");} var lotIds=new HashSet<int>();foreach(var lot in lots)if(lot==null||lot.id<=0||lot.id>=nextLot||!lotIds.Add(lot.id)||Find(lot.belt)?.kind!=MachineKind.Belt||!AutomationRules.Good(lot.ice,.000001f,rules.lotSize+.001f)||!AutomationRules.Good(lot.progress,0,1.00001f))throw new InvalidDataException("Conveyor cargo");
            var accounting=new[]{extractedIce,discardedSnow,processedIce,generatedEnergy,spentEnergy,retiredRefund,waterProduced,waterPurified,waterSold,waterRevenue,waterWaste};
            for(int i=0;i<accounting.Length;i++){double d=accounting[i];if(double.IsNaN(d)||double.IsInfinity(d)||d<0||d>100000000)throw new InvalidDataException("Automation accounting["+i+"]="+d.ToString("R"));}
        }
        static bool Point(Vector3 p)=>Expedition.Finite(p.x)&&Expedition.Finite(p.y)&&Expedition.Finite(p.z)&&Mathf.Abs(p.x)<250&&p.z>-120&&p.z<IceLandscape.Back+114&&p.y>=-1&&p.y<150;
    }
    public static class AutomationPorts
    {
        public const float CurveRadius=3.1830989f;
        public static Vector3 BeltLocal(float t,int bend){if(bend==0)return new Vector3(0,.72f,-2.5f+5*t);float a=t*Mathf.PI*.5f;return new Vector3(bend*CurveRadius*(1-Mathf.Cos(a)),.72f,-2.5f+CurveRadius*Mathf.Sin(a));}
        public static Vector3 Inlet(MachineState m)=>m.Point(m.AcceptsIce?new Vector3(0,.72f,m.kind==MachineKind.AdvancedPlant?-2.45f:m.IsPlant?-1.95f:-1.15f):BeltLocal(0,m.bend));
        public static Vector3 Outlet(MachineState m)=>m.Point(BeltLocal(1,m.bend));
        public static Vector3 OutDirection(MachineState m)=>Quaternion.Euler(0,m.yaw,0)*(m.bend==0?Vector3.forward:Vector3.right*m.bend);
        // Behind a belt's intake, or in front of the ice intake of a plant that is fed directly.
        public static Vector3 Dump(MachineState m)=>m.Point(new Vector3(0,0,m.kind==MachineKind.AdvancedPlant?-4.9f:m.IsPlant?-4.2f:m.IsWaterPlant?-3.3f:-3.9f));
        public static Vector3 Dock(MachineState p,int slot)=>p.Point(new Vector3((p.kind==MachineKind.AdvancedPlant?4.6f:3.6f),0,p.kind==MachineKind.AdvancedPlant?-1.1f+slot*2.2f:-.7f));
        public static Vector3 Exit(MachineState p)=>p.Point(new Vector3((p.kind==MachineKind.AdvancedPlant?4.6f:3.6f)+2.1f,0,-.7f));
        public static Vector3 Queue(MachineState p,int index)=>p.Point(new Vector3((p.kind==MachineKind.AdvancedPlant?4.6f:3.6f)+index%2*1.9f,0,2.5f+index/2*2.2f));
    }
}
