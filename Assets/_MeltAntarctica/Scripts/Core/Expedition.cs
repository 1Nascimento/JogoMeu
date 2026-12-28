using System;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    [Serializable] public class ToolSpec
    {
        public string pt, en; public int price; public float power, range, radius, drain;
        public ToolSpec(string p, string e, int c, float h, float r, float a, float d) { pt=p; en=e; price=c; power=h; range=r; radius=a; drain=d; }
    }
    [Serializable] public class Worker
    {
        public int id, money, tool, owned=1, cargo, discoveries;
        public int[] upgrades = new int[30];
        public Vector3 position = new Vector3(0,1,-12);
        public float yaw, pitch, energy=100;public double iceCargo;
        public bool heating, reload;
        public int exosuits,exosuit,exoMode;public float exoEnergy=100;public bool exoBoost;
        public double cleanedArea,reportedArea,lastReportArea,meltedVolume,reportedVolume,lastReportVolume;
        public int pendingBonus,reportsSent,lastPayment;
        public int ReportValue=>Math.Max(0,(int)Math.Floor(cleanedArea*CentralLayout.PayPerSquareMeter)-(int)Math.Floor(reportedArea*CentralLayout.PayPerSquareMeter))+Math.Max(0,(int)Math.Floor(meltedVolume*CentralLayout.PayPerCubicMeter)-(int)Math.Floor(reportedVolume*CentralLayout.PayPerCubicMeter))+pendingBonus+cargo;
        public int Level(int category) => Level(tool,category);
        public int Level(int ofTool,int category) => upgrades[ofTool*6+category];
    }
    [Serializable] public class IceState
    {
        public int id, region, loot; public Vector3 position; public float size, resistance, remaining=1;
    }
    [Serializable] public class ExpeditionState
    {
        public int version=5; public IceState[] ice; public Worker[] players=Array.Empty<Worker>();public AutomationState automation;
        [NonSerialized] public float[] surface;
        public string surfaceData,volumeData;public ThermalRules thermalRules;public FrozenFragment[] frozenFragments;
        public double[] removedVolume,removedCells;
        [NonSerialized]public VolumeWorld volume;[NonSerialized]public bool infiniteMoney;[NonSerialized]public bool infiniteEnergy;
        public void EnsureVolume(){if(volume!=null)return;volume=new VolumeWorld(thermalRules??CryosphereSettings.LoadRules());thermalRules=volume.rules;if(!string.IsNullOrEmpty(volumeData))volume.ApplyEdits(VolumeCodec.Decode(volumeData),1);volume.QueueSavedSupport();if(removedVolume!=null)Array.Copy(removedVolume,volume.removedByRegion,Math.Min(2,removedVolume.Length));if(removedCells!=null)Array.Copy(removedCells,volume.removedByCell,Math.Min(IceLandscape.Count,removedCells.Length));if(frozenFragments!=null)foreach(var f in frozenFragments){f.cells=VolumeCodec.Decode(f.data);volume.fragments.Add(f);volume.nextFragment=Math.Max(volume.nextFragment,f.id+1);}}

        public bool secondRegion, coastReward, baseReward; public float elapsed;
        public float savedProgress; // written with each save, for the main menu
        public long zonesCleared; // one bit for each MapZones zone already finished and paid
        // 0: save from before three finds moved out of cells that never had ice. claimedFinds: which of those three it had already paid.
        // 1: save from before the old vehicle was on the map. vehicleCell: where it is buried, or -1 if this crew already had one.
        public int findLayout,claimedFinds,vehicleCell;
    }
    [Serializable] public class Command
    {
        public string kind; public int value,target,secondary,mode; public Vector3 position; public float yaw, pitch,radius; public bool heat, reload,boost;
    }
    public sealed partial class Expedition
    {
        public ExpeditionState state; public readonly ToolSpec[] tools;
        public bool InfiniteMoney {get=>state.infiniteMoney;set=>state.infiniteMoney=value;}
        // Demo-only: plants never drop below 75% (ice still tops them up). Never saved, so it cannot leak into a normal match.
        public bool InfiniteEnergy {get=>state.infiniteEnergy;set=>state.infiniteEnergy=value;}
        // Only the disposable demonstration enables this. It is not part of ExpeditionState
        // or of any save/network message. F4 still restores real consumption immediately.
        public bool DemoUnlimitedEquipment {get;set;}
        public bool UnlimitedEquipmentEnergy=>DemoUnlimitedEquipment&&InfiniteEnergy;
        public Func<Vector3,Vector3,float,float> HeatObstacle;
        AutomationEngine automation;public AutomationEngine Automation=>automation??(automation=new AutomationEngine(this));
        public Expedition(ToolSpec[] catalog=null) { tools=catalog??EquipmentCatalog.Defaults(); state=Create(); }
        // What each kind of find pays with the next report: tin, watch, probe, old vehicle, fossil, anomaly fragment.
        // The four in the base yard add up to about one heat blower, the fragment to a basic drone, and the whole
        // map to well under 1% of what melting it pays.
        static readonly int[] FindValues={0,150,400,600,3000,6000,15000};
        public static int FindValue(int kind)=>kind>0&&kind<FindValues.Length?FindValues[kind]:0;
        public const int VehicleKind=4,VehicleCell=2652;
        // Buried finds: map cell and kind. Every one of these cells starts with ice. The vehicle lies on the way inland from the base door.
        static readonly int[,] Finds={{973,1},{784,2},{794,3},{1204,3},{1646,3},{2407,2},{VehicleCell,VehicleKind},{3052,5},{3659,6}};
        // Where three of them used to be: outside the ice, so a new game found and paid them on its first tick.
        internal static readonly int[,] MovedFinds={{0,973},{397,784},{1142,1204}};
        public static ExpeditionState Create(int version=5,bool withSurface=true)
        {
            if(version==5||version==4||version==3) {
                var landscape=new ExpeditionState {version=version,findLayout=2,vehicleCell=VehicleCell,ice=new IceState[IceLandscape.Count],secondRegion=true};
                if(version>=4&&withSurface){landscape.surface=new float[IceLandscape.FineCount];Array.Fill(landscape.surface,1f);}
                for(int i=0;i<landscape.ice.Length;i++) {
                    Vector3 p=IceLandscape.Center(i);int region=i<IceLandscape.Columns*IceLandscape.CoastRows?0:1;
                    landscape.ice[i]=new IceState {id=i,region=region,position=p,size=IceLandscape.InitialDepth(p.x,p.z),resistance=region==0?1:4,loot=0};
                }
                // Sparse expedition landmarks, rather than a prize inside every ice cell.
                for(int k=0;k<Finds.GetLength(0);k++)landscape.ice[Finds[k,0]].loot=Finds[k,1];
                if(version==5&&withSurface)landscape.EnsureVolume();
                return landscape;
            }
            if(version==2) {
                var old=new ExpeditionState{version=2,ice=new IceState[480]};
                for(int i=0;i<480;i++) {
                    int row=i/24;var p=new Vector3(-54+(i%24+.5f)*4.5f,0,row<12?-6+(row+.5f)*3:30+(row-12+.5f)*4.25f);
                    float mountains=IceLandscape.Peak(p.x,p.z,-34,15,13,17,22)+IceLandscape.Peak(p.x,p.z,34,24,15,20,27)+IceLandscape.Peak(p.x,p.z,-23,51,16,15,24)+IceLandscape.Peak(p.x,p.z,42,55,16,18,18);
                    float folds=.65f*Mathf.Sin(p.x*.19f+p.z*.14f)+.4f*Mathf.Cos(p.x*.33f-p.z*.18f);
                    float depth=Mathf.Max(.8f,2.3f+mountains+folds);
                    old.ice[i]=new IceState{id=i,position=p,region=row<12?0:1,size=depth,resistance=row<12?1:4};
                }
                foreach(int i in new[]{0,66,104,171,229,307,378,445})old.ice[i].loot=1+i%6;
                return old;
            }
            var rng=new System.Random(2087); var s=new ExpeditionState { version=1,ice=new IceState[84] };
            for(int i=0;i<s.ice.Length;i++) {
                int region=i<60?0:1, n=region==0?i:i-60;
                s.ice[i]=new IceState { id=i,region=region,loot=i%4==0?1+(i/4)%6:0,
                    position=new Vector3((n%10-4.5f)*3.5f,0,(region==0?2:40)+(n/10)*3.7f),
                    size=1.8f+(float)rng.NextDouble()*1.2f,resistance=region==0?(i%3==0?3:1):8 };
            }
            return s;
        }
        public Worker AddPlayer(int id)
        {
            if(state.players.Length>=4) return null;
            var w=new Worker { id=id, position=CentralLayout.Spawn+Vector3.right*id };
            var list=new System.Collections.Generic.List<Worker>(state.players) { w }; state.players=list.ToArray(); return w;
        }
        public Worker Player(int id) => Array.Find(state.players,w=>w.id==id);
        public float Progress(int region)
        {
            if(state.volume!=null)return state.volume.Progress(region);
            float total=0,left=0; foreach(var c in state.ice) if(c.region==region) { float v=IceLandscape.Volume(c); total+=v; left+=v*c.remaining; }
            return total>0?1-left/total:0;
        }
        public static bool Finite(float n) => !float.IsNaN(n)&&!float.IsInfinity(n);
        public static bool ValidPosition(Vector3 p) => Finite(p.x)&&Finite(p.y)&&Finite(p.z)&&Mathf.Abs(p.x)<250&&p.z>-120&&p.z<IceLandscape.Back+114&&p.y>0&&p.y<150;
        public bool Apply(int id, Command c, float budget=.1f)
        {
            var w=Player(id); if(w==null||c==null) return false;
            if(c.kind!=null&&c.kind.StartsWith("exo/",StringComparison.Ordinal))return ApplyExosuit(w,c);
            if(c.kind!=null&&c.kind.StartsWith("auto/",StringComparison.Ordinal))return state.volume!=null&&!(w.exosuit>0&&c.kind=="auto/collect")&&Automation.Apply(w,c);
            if(c.kind=="input") return ApplyInput(w,c,budget,true);
            if(c.kind=="equip"&&c.value>=0&&c.value<tools.Length&&(w.owned&(1<<c.value))!=0) { w.tool=c.value; return true; }
            var station=c.kind=="buy"||c.kind=="upgrade"?CentralStation.Shop:c.kind=="report"?CentralStation.Reports:CentralStation.None;
            if(!CentralLayout.CanUse(w.position,station))return false;
            if(c.kind=="buy"&&c.value>0&&c.value<tools.Length) {
                int bit=1<<c.value; if((w.owned&bit)!=0||(!InfiniteMoney&&w.money<tools[c.value].price)) return false;
                if(!InfiniteMoney)w.money-=tools[c.value].price; w.owned|=bit; w.tool=c.value; return true;
            }
            if(c.kind=="upgrade"&&c.value>=0&&c.value<6) {
                int idx=w.tool*6+c.value, level=w.upgrades[idx], cost=UpgradeCost(w,c.value);
                if(level>=ToolRules.MaxLevel||(!InfiniteMoney&&w.money<cost)) return false; if(!InfiniteMoney)w.money-=cost; w.upgrades[idx]++; return true;
            }
            if(c.kind=="report"&&w.ReportValue>0) {
                int payment=w.ReportValue;if((long)w.money+payment>100000000)return false;
                w.lastReportVolume=w.meltedVolume-w.reportedVolume;w.reportedVolume=w.meltedVolume;w.lastReportArea=w.cleanedArea-w.reportedArea;w.reportedArea=w.cleanedArea;w.pendingBonus=0;w.cargo=0;w.lastPayment=payment;w.money+=payment;w.reportsSent++;return true;
            }
            return false;
        }
        // Upgrade prices come from melt-rate tests in the real voxel world (Dec 2026, three ice faces per case).
        // Base: the flame thrower's first power level pays itself back in about 10 minutes of melting. The four
        // tools before it are cheaper so that upgrades keep up with the quick start (see EquipmentCatalog).
        // Weight: what each category adds to the melt rate next to power, measured alone and taken out of a
        // maxed tool. Power doubles a tool; radius and efficiency only matter on the big tools; range and
        // capacity barely change the rate, so they are cheap conveniences (floor 8%).
        static readonly int[] UpgradeBase={30,60,120,250,900};
        static readonly float[,] UpgradeWeight={
            {1,.08f,.08f,.08f,.08f,.08f},
            {1,.08f,.08f,.08f,.08f,.08f},
            {1,.08f,.10f,.08f,.08f,.08f},
            {1,.08f,.25f,.10f,.08f,.08f},
            {1,.08f,.31f,.14f,.08f,.11f}};
        public int UpgradeCost(Worker w,int category)=>UpgradePrice(w,category);
        public static int UpgradePrice(Worker w,int category){int tool=Mathf.Clamp(w.tool,0,4);double cost=UpgradeBase[tool]*UpgradeWeight[tool,category]*Math.Pow(1.55,w.upgrades[w.tool*6+category]);return Math.Max(10,(int)Math.Round(cost/10)*10);}
        // A local CharacterController is already authoritative. During a long frame it can
        // move farther than a remote packet's speed budget; rejecting that pose permanently
        // desynchronizes the ray origin, aim and heat button from the local camera.
        internal bool ApplyLocalInput(Command c){var w=Player(0);return w!=null&&c!=null&&c.kind=="input"&&ApplyInput(w,c,0,false);}
        static bool ApplyInput(Worker w,Command c,float budget,bool limitRemoteMovement){
            if(!ValidPosition(c.position)||!Finite(c.yaw)||!Finite(c.pitch)||limitRemoteMovement&&Vector3.Distance(w.position,c.position)>(w.exosuit>0?18:11)*budget+.3f)return false;
            w.position=c.position;w.yaw=c.yaw%360;w.pitch=Mathf.Clamp(c.pitch,-85,85);w.heating=c.heat&&w.exosuit==0;w.reload=c.reload;w.exoMode=w.exosuit>0?Mathf.Clamp(c.mode,0,2):0;w.exoBoost=w.exosuit>0&&c.boost;return true;
        }
        public void Tick(float dt)
        {
            if(state.volume!=null){TickVolume(dt);return;}
            dt=Mathf.Clamp(dt,0,.1f); state.elapsed+=dt;
            foreach(var w in state.players) {
                var t=tools[w.tool]; float capacity=ToolRules.Capacity(w.Level(4));
                if(w.reload||!w.heating) { w.energy=Mathf.Min(capacity,w.energy+dt*(w.reload?ToolRules.ReloadRate:ToolRules.IdleRate)*ToolRules.RechargeFactor(w.Level(5))); continue; }
                if(w.energy<=0) continue;
                if(CentralLayout.Contains(w.position))continue;
                Vector3 origin=w.position+Vector3.up*.65f, dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;
                float range=ToolRules.Range(t,w.Level(1)), radius=ToolRules.Radius(t,w.Level(2));
                if(!IceLandscape.Trace(state,origin,dir,range,out var hit))continue;
                if(!IceLandscape.MeltableAt(state,hit.x,hit.z))continue;
                w.energy=Mathf.Max(0,w.energy-dt*t.drain/ToolRules.EfficiencyFactor(w.Level(3)));
                ApplyHeat(w,hit,t,dt,radius);
            }
            if(!state.secondRegion&&Progress(0)>=.65f) { state.secondRegion=true; foreach(var w in state.players) w.pendingBonus+=300; }
            if(!state.coastReward&&Progress(0)>=.99999f) { state.coastReward=true; foreach(var w in state.players) w.pendingBonus+=1000; }
            if(!state.baseReward&&Progress(1)>=.99999f) { state.baseReward=true; foreach(var w in state.players) w.pendingBonus+=2500; }
        }
        void TickVolume(float elapsed)
        {
            if(!Finite(elapsed)||elapsed<0||elapsed>30)throw new ArgumentOutOfRangeException(nameof(elapsed));if(elapsed==0)return;state.elapsed+=elapsed;int steps=Mathf.Max(1,Mathf.CeilToInt(elapsed/.025f));float dt=elapsed/steps;
            bool unlimited=UnlimitedEquipmentEnergy;
            for(int step=0;step<steps;step++)foreach(var w in state.players){
                float capacity=ToolRules.Capacity(w.Level(4));
                if(unlimited){w.energy=capacity;if(w.exosuit>0)w.exoEnergy=ExosuitRules.Spec(w.exosuit).capacity;}
                if(TickExosuit(w,dt)){if(unlimited)w.exoEnergy=ExosuitRules.Spec(w.exosuit).capacity;continue;}
                var t=tools[w.tool];
                if(w.reload||!w.heating){w.energy=Mathf.Min(capacity,w.energy+dt*(w.reload?ToolRules.ReloadRate:ToolRules.IdleRate)*ToolRules.RechargeFactor(w.Level(5)));continue;}
                if(w.energy<=0||CentralLayout.Contains(w.position))continue;
                Vector3 origin=w.position+Vector3.up*.65f,dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;float range=ToolRules.Range(t,w.Level(1)),radius=ToolRules.Radius(t,w.Level(2));
                state.volume.heatingPlayer=w.id;float activeDt=Mathf.Min(dt,w.energy*ToolRules.EfficiencyFactor(w.Level(3))/Mathf.Max(.01f,t.drain));
                float melted=state.volume.Heat(origin,dir,range,radius,activeDt*t.power*ToolRules.PowerFactor(w.Level(0)),state.secondRegion,HeatObstacle);
                if(melted>0){w.meltedVolume+=melted;if(!unlimited)w.energy=Mathf.Max(0,w.energy-activeDt*t.drain/ToolRules.EfficiencyFactor(w.Level(3)));}
            }
            Automation.Tick(elapsed);state.volume.ProcessSupport();state.volume.ProcessStructure();state.volume.ProcessSnow(elapsed);TickZones(elapsed);RefreshVolumeProgress();
        }
        readonly System.Collections.Generic.List<int> finishedZones=new System.Collections.Generic.List<int>();
        void TickZones(float elapsed)
        {
            if(state.players.Length==0)return;state.volume.SweepZones(elapsed,state.zonesCleared,finishedZones);
            foreach(int zone in finishedZones){
                state.zonesCleared|=1L<<zone;int share=MapZones.Share(MapZones.Bonus(state.volume.zoneInitial[zone]),state.players.Length);
                foreach(var w in state.players)w.pendingBonus=Math.Min(1000000,w.pendingBonus+share);
            }
        }
        public void RefreshVolumeProgress()
        {
            for(int i=0;i<state.ice.Length;i++){
                var c=state.ice[i];float before=c.remaining;c.remaining=state.volume.CellRemaining(i);
                if(before>0&&c.remaining==0&&c.loot>0&&state.volume.initialByCell[i]>0){int operatorId=state.volume.lastOperators.TryGetValue(i,out var owner)?owner:0;var w=Player(operatorId)??(state.players.Length==0?null:state.players[0]);if(w!=null){w.cargo+=FindValue(c.loot);w.discoveries|=1<<c.loot;}}
            }
            if(!state.secondRegion&&Progress(0)>=.65f){state.secondRegion=true;foreach(var w in state.players)w.pendingBonus+=300;}
            if(!state.coastReward&&Progress(0)>=.99999f){state.coastReward=true;foreach(var w in state.players)w.pendingBonus+=1000;}
            if(!state.baseReward&&Progress(1)>=.99999f){state.baseReward=true;foreach(var w in state.players)w.pendingBonus+=2500;}
        }
        public void ApplyHeat(Worker w,Vector3 hit,ToolSpec tool,float dt,float radius)
        {
                if(state.volume!=null){state.volume.heatingPlayer=w.id;Vector3 origin=hit+Vector3.up*(radius+1);float removed=state.volume.Heat(origin,Vector3.down,radius+3,radius,dt*tool.power*ToolRules.PowerFactor(w.Level(0)),state.secondRegion,HeatObstacle);w.meltedVolume+=removed;RefreshVolumeProgress();return;}
                int minX=Mathf.Clamp(Mathf.FloorToInt((hit.x-radius-IceLandscape.MinX)/IceLandscape.FineWidth),0,IceLandscape.FineColumns-1),maxX=Mathf.Clamp(Mathf.FloorToInt((hit.x+radius-IceLandscape.MinX)/IceLandscape.FineWidth),0,IceLandscape.FineColumns-1);
                int minZ=Mathf.Clamp(Mathf.FloorToInt((hit.z-radius-IceLandscape.Front)/IceLandscape.FineWidth),0,IceLandscape.FineRows-1),maxZ=Mathf.Clamp(Mathf.FloorToInt((hit.z+radius-IceLandscape.Front)/IceLandscape.FineWidth),0,IceLandscape.FineRows-1);
                var changed=new System.Collections.Generic.HashSet<int>();
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++) {
                    int id=z*IceLandscape.FineColumns+x,parent=IceLandscape.ParentCell(id);var ice=state.ice[parent];
                    if(state.surface[id]<=0||(ice.region==1&&!state.secondRegion))continue;
                    float influence=IceLandscape.Influence(id,hit.x,hit.z,radius);
                    if(influence<=0)continue;
                    var point=IceLandscape.FineCenter(id);float before=state.surface[id];
                    float after=Mathf.Max(0,before-dt*tool.power*ToolRules.PowerFactor(w.Level(0))*influence/(ice.resistance*IceLandscape.InitialDepth(point.x,point.z)*3));
                    if(after<.001f)after=0;state.surface[id]=after;
                    if(before>0&&after==0)w.cleanedArea+=IceLandscape.FineWidth*IceLandscape.FineWidth;
                    changed.Add(parent);
                }
                foreach(int id in changed){var ice=state.ice[id];float before=ice.remaining;IceLandscape.RefreshCell(state,id);if(before>0&&ice.remaining==0&&ice.loot>0){w.cargo+=FindValue(ice.loot);w.discoveries|=1<<ice.loot;}}
        }
    }
    public static class SaveStore
    {
        // Existing saves use the same X/Z origin, but a shorter Z stride in their voxel IDs.
        static void ExpandLegacyMap(ExpeditionState state)
        {
            int oldCount=IceLandscape.Columns*IceLandscape.LegacyRows;
            if(state==null||state.version<3||state.version>5||state.ice==null||state.ice.Length!=oldCount)return;
            var expanded=Expedition.Create(state.version,false).ice;
            // Legacy saves start at the old front edge (Shore): their cells sit ShoreRows further in now.
            int shift=IceLandscape.Columns*IceLandscape.ShoreRows;
            for(int i=0;i<oldCount;i++){var c=state.ice[i];if(c!=null)expanded[i+shift].remaining=c.remaining;}
            if(state.version==5){
                if(state.volume!=null)throw new InvalidDataException("Legacy map already decoded");
                if(!string.IsNullOrEmpty(state.volumeData))state.volumeData=VolumeCodec.Encode(VolumeCodec.Decode(state.volumeData,true));
                if(state.frozenFragments!=null)foreach(var f in state.frozenFragments)f.data=VolumeCodec.Encode(VolumeCodec.Decode(f.data,true));
                if(state.removedCells!=null){if(state.removedCells.Length!=oldCount)throw new InvalidDataException("Invalid legacy counters");var cells=new double[IceLandscape.Count];Array.Copy(state.removedCells,0,cells,shift,oldCount);state.removedCells=cells;}
            }
            if(state.version==4){
                int oldFine=oldCount*64;
                var prior=state.surface??SurfaceCodec.Decode(state.surfaceData,null,oldFine);
                if(prior.Length!=oldFine)throw new InvalidDataException("Invalid legacy surface");
                state.surface=new float[IceLandscape.FineCount];Array.Fill(state.surface,1f);Array.Copy(prior,0,state.surface,shift*64,oldFine);
            }
            state.ice=expanded;state.findLayout=1;state.claimedFinds=0;expanded[Expedition.VehicleCell].loot=0;
        }
        // Older saves keep the three moved finds in their former cells. One already paid stays paid and is not buried again.
        static void MoveFinds(ExpeditionState s)
        {
            if(s==null||s.version<3||s.version>5||s.findLayout!=0||s.ice==null||s.ice.Length!=IceLandscape.Count)return;
            var moved=Expedition.MovedFinds;
            for(int k=0;k<moved.GetLength(0);k++){var from=s.ice[moved[k,0]];var to=s.ice[moved[k,1]];if(from==null||to==null||from.loot!=1+moved[k,0]%6||to.loot!=0)throw new InvalidDataException("Invalid ice");}
            s.claimedFinds=0;
            for(int k=0;k<moved.GetLength(0);k++){var from=s.ice[moved[k,0]];if(from.remaining<=0)s.claimedFinds|=1<<k;else s.ice[moved[k,1]].loot=from.loot;from.loot=0;}
            s.findLayout=1;
        }
        // Older saves had no vehicle. It goes to its usual cell, or to the nearest one that still has ice.
        static void PlaceVehicle(ExpeditionState s)
        {
            if(s==null||s.version<3||s.version>5||s.findLayout!=1||s.ice==null||s.ice.Length!=IceLandscape.Count||s.players==null)return;
            foreach(var c in s.ice)if(c==null||c.loot==Expedition.VehicleKind)throw new InvalidDataException("Invalid ice");
            int cell=-1;
            if(!Array.Exists(s.players,w=>w!=null&&(w.discoveries&(1<<Expedition.VehicleKind))!=0)){
                var home=IceLandscape.Center(Expedition.VehicleCell);
                foreach(float covered in new[]{.5f,0}){
                    float nearest=float.MaxValue;
                    foreach(var c in s.ice){if(c.loot>0||c.size<.6f||c.remaining<=covered)continue;float d=(IceLandscape.Center(c.id)-home).sqrMagnitude;if(d<nearest){nearest=d;cell=c.id;}}
                    if(cell>=0)break;
                }
                // No ice left anywhere: it lies in the open and counts as found on the next tick.
                if(cell<0){cell=Expedition.VehicleCell;s.ice[cell].remaining=1;}
                s.ice[cell].loot=Expedition.VehicleKind;
            }
            s.vehicleCell=cell;s.findLayout=2;
        }
        // Gives a freshly created map the find positions of a loaded save.
        static void ApplyFinds(ExpeditionState s,int claimed,int vehicle)
        {
            s.ice[Expedition.VehicleCell].loot=0;s.vehicleCell=vehicle;if(vehicle>=0)s.ice[vehicle].loot=Expedition.VehicleKind;
            s.claimedFinds=claimed;for(int k=0;k<Expedition.MovedFinds.GetLength(0);k++)if((claimed&(1<<k))!=0)s.ice[Expedition.MovedFinds[k,1]].loot=0;
        }
        public static void Validate(ExpeditionState s)
        {
            ExpandLegacyMap(s);MoveFinds(s);PlaceVehicle(s);
            if(s==null||(s.version<1||s.version>5)||s.ice==null||s.ice.Length!=(s.version==1?84:s.version==2?480:IceLandscape.Count)||s.players==null||s.players.Length>4) throw new InvalidDataException("Invalid save schema");
            if((s.zonesCleared&~MapZones.All)!=0)throw new InvalidDataException("Invalid zones");
            if(s.version==5){if((s.removedVolume!=null&&s.removedVolume.Length!=2)||(s.removedCells!=null&&s.removedCells.Length!=IceLandscape.Count))throw new InvalidDataException("Invalid volume counters");s.EnsureVolume();s.thermalRules.Validate();VolumeSnapshot.From(s).Apply(Expedition.Create(5,false));}
            if(s.version==4){if(s.surface==null)s.surface=SurfaceCodec.Decode(s.surfaceData);if(s.surface.Length!=IceLandscape.FineCount)throw new InvalidDataException("Invalid fine surface");foreach(float f in s.surface)if(!Expedition.Finite(f)||f<0||f>1)throw new InvalidDataException("Invalid surface sample");}
            var canonical=Expedition.Create(s.version,false);
            if(s.version>=3){if(s.findLayout!=2||s.vehicleCell<-1||s.vehicleCell>=IceLandscape.Count||s.vehicleCell>=0&&s.vehicleCell!=Expedition.VehicleCell&&(canonical.ice[s.vehicleCell].loot>0||canonical.ice[s.vehicleCell].size<.6f)||s.claimedFinds<0||s.claimedFinds>=1<<Expedition.MovedFinds.GetLength(0))throw new InvalidDataException("Invalid finds");ApplyFinds(canonical,s.claimedFinds,s.vehicleCell);}
            for(int i=0;i<s.ice.Length;i++) {
                var c=s.ice[i]; var b=canonical.ice[i];
                if(c==null||c.id!=i||c.region!=b.region||c.position!=b.position||c.size!=b.size||c.resistance!=b.resistance||c.loot!=b.loot||!Expedition.Finite(c.remaining)||c.remaining<0||c.remaining>1) throw new InvalidDataException("Invalid ice");
            }
            ValidatePlayers(s.players);
            s.automation?.Validate();
        }
        public static void ValidatePlayers(Worker[] players)
        {
            if(players==null||players.Length>4)throw new InvalidDataException("Invalid crew");
            var ids=new System.Collections.Generic.HashSet<int>();
            foreach(var w in players) {
                if(w==null||!ids.Add(w.id)||w.id<0||w.id>3||w.money<0||w.money>100000000||w.cargo<0||w.cargo>1000000||w.tool<0||w.tool>4||w.owned<1||w.owned>31||(w.owned&(1<<w.tool))==0||w.upgrades==null||w.upgrades.Length!=30||!Expedition.ValidPosition(w.position)||!Expedition.Finite(w.energy)||w.energy<0||w.energy>225||!Expedition.Finite(w.yaw)||!Expedition.Finite(w.pitch)) throw new InvalidDataException("Invalid player");
                foreach(int n in w.upgrades) if(n<0||n>5) throw new InvalidDataException("Invalid upgrade");if(!AutomationRules.Good(w.iceCargo,0,64))throw new InvalidDataException("Invalid manual ice cargo");
                ExosuitRules.Validate(w);
                if(double.IsNaN(w.meltedVolume)||double.IsInfinity(w.meltedVolume)||w.meltedVolume<0||w.meltedVolume>3000000||double.IsNaN(w.reportedVolume)||w.reportedVolume<0||w.reportedVolume>w.meltedVolume)throw new InvalidDataException("Invalid volumetric report");
                if(double.IsNaN(w.cleanedArea)||double.IsInfinity(w.cleanedArea)||w.cleanedArea<0||w.cleanedArea>VolumeWorld.NX*VolumeWorld.NZ+1||double.IsNaN(w.reportedArea)||double.IsInfinity(w.reportedArea)||w.reportedArea<0||w.reportedArea>w.cleanedArea||w.pendingBonus<0||w.pendingBonus>1000000||w.reportsSent<0)throw new InvalidDataException("Invalid report counters");
            }
        }
        public static void Write(string path, ExpeditionState state)
        {
            Validate(state);if(state.volume!=null){state.volumeData=state.volume.Encode();state.thermalRules=state.volume.rules;state.removedVolume=(double[])state.volume.removedByRegion.Clone();state.removedCells=(double[])state.volume.removedByCell.Clone();state.savedProgress=(state.volume.Progress(0)+state.volume.Progress(1))*.5f;state.frozenFragments=state.volume.fragments.ToArray();foreach(var f in state.frozenFragments)f.data=VolumeCodec.Encode(f.cells);}
            if(state.version==4)state.surfaceData=SurfaceCodec.Encode(state.surface);Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp"; File.WriteAllText(tmp,JsonUtility.ToJson(state));
            if(File.Exists(path)) File.Replace(tmp,path,path+".bak"); else File.Move(tmp,path);
        }
        public static ExpeditionState Read(string path)
        {
            foreach(string p in new[]{path,path+".bak"}) try { var s=JsonUtility.FromJson<ExpeditionState>(File.ReadAllText(p)); s?.automation?.RetireDiscontinued(s.players); Validate(s);s=Migrate(s); foreach(var w in s.players) {w.heating=false;w.reload=false;w.exoMode=0;w.exoBoost=false;} return s; } catch(Exception e) when(e is IOException||e is ArgumentException||e is NullReferenceException) { }
            return null;
        }
        public static ExpeditionState Migrate(ExpeditionState old)
        {
            ExpandLegacyMap(old);MoveFinds(old);PlaceVehicle(old);
            // The old barrier between the coast and Station 02 is gone: the whole map is open from the start.
            if(old!=null)old.secondRegion=true;
            if(old.version==5){old.EnsureVolume();return old;}
            if(old.version==4){
                Validate(old);var converted=Expedition.Create();ApplyFinds(converted,old.claimedFinds,old.vehicleCell);converted.players=old.players;converted.elapsed=old.elapsed;converted.secondRegion=old.secondRegion;converted.coastReward=old.coastReward;converted.baseReward=old.baseReward;converted.zonesCleared=old.zonesCleared;
                for(int z=0;z<VolumeWorld.NZ;z++)for(int x=0;x<VolumeWorld.NX;x++){
                    float px=IceLandscape.MinX+x+.5f,pz=IceLandscape.Front+z+.5f,fraction=IceLandscape.Fraction(old.surface,px,pz);if(fraction>=.99999f)continue;
                    float top=IceLandscape.Bedrock(px,pz)+IceLandscape.InitialDepth(px,pz)*fraction;
                    for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(x,y,z);var before=converted.volume.Initial(id);if(before.Total<=0)continue;float remain=Mathf.Clamp(top-Mathf.Max(y,IceLandscape.Bedrock(px,pz)),0,before.Total),ratio=remain/before.Total;var after=new FrozenMass(before.ice*ratio,before.snow*ratio);if(after.Total<before.Total){converted.volume.Set(id,after,false);double removed=before.Total-after.Total;converted.volume.removedByRegion[VolumeWorld.Region(id)]+=removed;converted.volume.removedByCell[VolumeWorld.Parent(id)]+=removed;}}
                }
                for(int i=0;i<converted.ice.Length;i++)converted.ice[i].remaining=converted.volume.CellRemaining(i);return converted;
            }
            Validate(old);var current=Expedition.Create(4);if(old.version==3)ApplyFinds(current,old.claimedFinds,old.vehicleCell);current.players=old.players;current.elapsed=old.elapsed;
            current.secondRegion=old.secondRegion;current.coastReward=old.coastReward;current.baseReward=old.baseReward;
            for(int region=0;region<2;region++) {
                float total=0,left=0;foreach(var c in old.ice)if(c.region==region){float volume=old.version==1?c.size*c.size*c.size:old.version==2?c.size*4.5f*(c.id/24<12?3:4.25f):IceLandscape.Volume(c);total+=volume;left+=volume*c.remaining;}
                foreach(var c in current.ice)if(c.region==region)c.remaining=old.version==3?old.ice[c.id].remaining:left/total;
            }
            if(old.version<3){current.ice[Expedition.VehicleCell].loot=0;current.findLayout=1;PlaceVehicle(current);}
            for(int i=0;i<current.surface.Length;i++)current.surface[i]=current.ice[IceLandscape.ParentCell(i)].remaining;
            // Preserve income/equipment/collection; restart at camp rather than inside a new mountain.
            foreach(var w in current.players)w.position=CentralLayout.Spawn+Vector3.right*w.id;
            return Migrate(current);
        }
    }
}
