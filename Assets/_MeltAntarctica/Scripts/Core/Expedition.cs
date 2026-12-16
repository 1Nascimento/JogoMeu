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
        public float yaw, pitch, energy=100;
        public bool heating, reload;
        public double cleanedArea,reportedArea,lastReportArea;
        public int pendingBonus,reportsSent,lastPayment;
        public int ReportValue=>Math.Max(0,(int)Math.Floor(cleanedArea*CentralLayout.PayPerSquareMeter)-(int)Math.Floor(reportedArea*CentralLayout.PayPerSquareMeter))+pendingBonus;
        public int Level(int category) => upgrades[tool*6+category];
    }
    [Serializable] public class IceState
    {
        public int id, region, loot; public Vector3 position; public float size, resistance, remaining=1;
    }
    [Serializable] public class ExpeditionState
    {
        public int version=4; public IceState[] ice; public Worker[] players=Array.Empty<Worker>();
        [NonSerialized] public float[] surface;
        public string surfaceData;
        public bool secondRegion, coastReward, baseReward; public float elapsed;
    }
    [Serializable] public class Command
    {
        public string kind; public int value; public Vector3 position; public float yaw, pitch; public bool heat, reload;
    }
    public sealed class Expedition
    {
        public ExpeditionState state; public readonly ToolSpec[] tools;
        public Expedition(ToolSpec[] catalog=null) { tools=catalog??EquipmentCatalog.Defaults(); state=Create(); }
        public static ExpeditionState Create(int version=4,bool withSurface=true)
        {
            if(version==4||version==3) {
                var landscape=new ExpeditionState {version=version,ice=new IceState[IceLandscape.Count]};
                if(version==4&&withSurface){landscape.surface=new float[IceLandscape.FineCount];Array.Fill(landscape.surface,1f);}
                for(int i=0;i<landscape.ice.Length;i++) {
                    Vector3 p=IceLandscape.Center(i);int region=i<IceLandscape.Columns*IceLandscape.CoastRows?0:1;
                    landscape.ice[i]=new IceState {id=i,region=region,position=p,size=IceLandscape.InitialDepth(p.x,p.z),resistance=region==0?1:4,loot=0};
                }
                // Sparse expedition landmarks, rather than a prize inside every ice cell.
                foreach(int id in new[]{0,397,794,1142,1646,2407,3052,3659})landscape.ice[id].loot=1+(id%6);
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
            float total=0,left=0; foreach(var c in state.ice) if(c.region==region) { float v=IceLandscape.Volume(c); total+=v; left+=v*c.remaining; }
            return total>0?1-left/total:0;
        }
        public static bool Finite(float n) => !float.IsNaN(n)&&!float.IsInfinity(n);
        public static bool ValidPosition(Vector3 p) => Finite(p.x)&&Finite(p.y)&&Finite(p.z)&&Mathf.Abs(p.x)<250&&p.z>-120&&p.z<300&&p.y>0&&p.y<150;
        public bool Apply(int id, Command c, float budget=.1f)
        {
            var w=Player(id); if(w==null||c==null) return false;
            if(c.kind=="input") {
                if(!ValidPosition(c.position)||!Finite(c.yaw)||!Finite(c.pitch)||Vector3.Distance(w.position,c.position)>11*budget+.3f) return false;
                w.position=c.position; w.yaw=c.yaw%360; w.pitch=Mathf.Clamp(c.pitch,-85,85); w.heating=c.heat; w.reload=c.reload; return true;
            }
            if(c.kind=="equip"&&c.value>=0&&c.value<tools.Length&&(w.owned&(1<<c.value))!=0) { w.tool=c.value; return true; }
            var station=c.kind=="buy"?CentralStation.Shop:c.kind=="upgrade"?CentralStation.Upgrades:c.kind=="sell"?CentralStation.Sales:c.kind=="report"?CentralStation.Reports:c.kind=="recharge"?CentralStation.Energy:CentralStation.None;
            if(!CentralLayout.CanUse(w.position,station))return false;
            if(c.kind=="buy"&&c.value>0&&c.value<tools.Length) {
                int bit=1<<c.value; if((w.owned&bit)!=0||w.money<tools[c.value].price) return false;
                w.money-=tools[c.value].price; w.owned|=bit; w.tool=c.value; return true;
            }
            if(c.kind=="upgrade"&&c.value>=0&&c.value<6) {
                int idx=w.tool*6+c.value, level=w.upgrades[idx], cost=UpgradeCost(w,c.value);
                if(level>=5||w.money<cost) return false; w.money-=cost; w.upgrades[idx]++; return true;
            }
            if(c.kind=="sell"&&w.cargo>0) { w.money+=w.cargo; w.cargo=0; return true; }
            if(c.kind=="report"&&w.ReportValue>0) {
                int payment=w.ReportValue;if((long)w.money+payment>100000000)return false;
                w.lastReportArea=w.cleanedArea-w.reportedArea;w.reportedArea=w.cleanedArea;w.pendingBonus=0;w.lastPayment=payment;w.money+=payment;w.reportsSent++;return true;
            }
            if(c.kind=="recharge"){w.energy=100+25*w.Level(4);return true;}
            return false;
        }
        public int UpgradeCost(Worker w,int category) => (int)(65*(w.tool+1)*Math.Pow(1.8,w.upgrades[w.tool*6+category]));
        public void Tick(float dt)
        {
            dt=Mathf.Clamp(dt,0,.1f); state.elapsed+=dt;
            foreach(var w in state.players) {
                var t=tools[w.tool]; float capacity=100+25*w.Level(4);
                if(w.reload||!w.heating) { w.energy=Mathf.Min(capacity,w.energy+dt*(w.reload?35:8)*(1+w.Level(5)*.25f)); continue; }
                if(w.energy<=0) continue;
                if(CentralLayout.Contains(w.position))continue;
                Vector3 origin=w.position+Vector3.up*.65f, dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;
                float range=t.range+w.Level(1)*1.5f, radius=t.radius*(1+w.Level(2)*.22f);
                if(!IceLandscape.Trace(state,origin,dir,range,out var hit))continue;
                if(!IceLandscape.MeltableAt(state,hit.x,hit.z))continue;
                w.energy=Mathf.Max(0,w.energy-dt*t.drain/(1+w.Level(3)*.3f));
                ApplyHeat(w,hit,t,dt,radius);
            }
            if(!state.secondRegion&&Progress(0)>=.65f) { state.secondRegion=true; foreach(var w in state.players) w.pendingBonus+=300; }
            if(!state.coastReward&&Progress(0)>=.99999f) { state.coastReward=true; foreach(var w in state.players) w.pendingBonus+=1000; }
            if(!state.baseReward&&Progress(1)>=.99999f) { state.baseReward=true; foreach(var w in state.players) w.pendingBonus+=2500; }
        }
        public void ApplyHeat(Worker w,Vector3 hit,ToolSpec tool,float dt,float radius)
        {
                int minX=Mathf.Clamp(Mathf.FloorToInt((hit.x-radius-IceLandscape.MinX)/IceLandscape.FineWidth),0,511),maxX=Mathf.Clamp(Mathf.FloorToInt((hit.x+radius-IceLandscape.MinX)/IceLandscape.FineWidth),0,511);
                int minZ=Mathf.Clamp(Mathf.FloorToInt((hit.z-radius-IceLandscape.Front)/IceLandscape.FineWidth),0,511),maxZ=Mathf.Clamp(Mathf.FloorToInt((hit.z+radius-IceLandscape.Front)/IceLandscape.FineWidth),0,511);
                var changed=new System.Collections.Generic.HashSet<int>();
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++) {
                    int id=z*512+x,parent=IceLandscape.ParentCell(id);var ice=state.ice[parent];
                    if(state.surface[id]<=0||(ice.region==1&&!state.secondRegion))continue;
                    float influence=IceLandscape.Influence(id,hit.x,hit.z,radius);
                    if(influence<=0)continue;
                    var point=IceLandscape.FineCenter(id);float before=state.surface[id];
                    float after=Mathf.Max(0,before-dt*tool.power*(1+w.Level(0)*.35f)*influence/(ice.resistance*IceLandscape.InitialDepth(point.x,point.z)*3));
                    if(after<.001f)after=0;state.surface[id]=after;
                    if(before>0&&after==0)w.cleanedArea+=IceLandscape.FineWidth*IceLandscape.FineWidth;
                    changed.Add(parent);
                }
                foreach(int id in changed){var ice=state.ice[id];float before=ice.remaining;IceLandscape.RefreshCell(state,id);if(before>0&&ice.remaining==0&&ice.loot>0){w.cargo+=ice.loot*35;w.discoveries|=1<<ice.loot;}}
        }
    }
    public static class SaveStore
    {
        public static void Validate(ExpeditionState s)
        {
            if(s==null||(s.version<1||s.version>4)||s.ice==null||s.ice.Length!=(s.version==1?84:s.version==2?480:IceLandscape.Count)||s.players==null||s.players.Length>4) throw new InvalidDataException("Invalid save schema");
            if(s.version==4){if(s.surface==null)s.surface=SurfaceCodec.Decode(s.surfaceData);if(s.surface.Length!=IceLandscape.FineCount)throw new InvalidDataException("Invalid fine surface");foreach(float f in s.surface)if(!Expedition.Finite(f)||f<0||f>1)throw new InvalidDataException("Invalid surface sample");}
            var canonical=Expedition.Create(s.version,false);
            for(int i=0;i<s.ice.Length;i++) {
                var c=s.ice[i]; var b=canonical.ice[i];
                if(c==null||c.id!=i||c.region!=b.region||c.position!=b.position||c.size!=b.size||c.resistance!=b.resistance||c.loot!=b.loot||!Expedition.Finite(c.remaining)||c.remaining<0||c.remaining>1) throw new InvalidDataException("Invalid ice");
            }
            ValidatePlayers(s.players);
        }
        public static void ValidatePlayers(Worker[] players)
        {
            if(players==null||players.Length>4)throw new InvalidDataException("Invalid crew");
            var ids=new System.Collections.Generic.HashSet<int>();
            foreach(var w in players) {
                if(w==null||!ids.Add(w.id)||w.id<0||w.id>3||w.money<0||w.money>100000000||w.cargo<0||w.cargo>1000000||w.tool<0||w.tool>4||w.owned<1||w.owned>31||(w.owned&(1<<w.tool))==0||w.upgrades==null||w.upgrades.Length!=30||!Expedition.ValidPosition(w.position)||!Expedition.Finite(w.energy)||w.energy<0||w.energy>225||!Expedition.Finite(w.yaw)||!Expedition.Finite(w.pitch)) throw new InvalidDataException("Invalid player");
                foreach(int n in w.upgrades) if(n<0||n>5) throw new InvalidDataException("Invalid upgrade");
                if(double.IsNaN(w.cleanedArea)||double.IsInfinity(w.cleanedArea)||w.cleanedArea<0||w.cleanedArea>36865||double.IsNaN(w.reportedArea)||double.IsInfinity(w.reportedArea)||w.reportedArea<0||w.reportedArea>w.cleanedArea||w.pendingBonus<0||w.pendingBonus>1000000||w.reportsSent<0)throw new InvalidDataException("Invalid report counters");
            }
        }
        public static void Write(string path, ExpeditionState state)
        {
            Validate(state);if(state.version==4)state.surfaceData=SurfaceCodec.Encode(state.surface);Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp"; File.WriteAllText(tmp,JsonUtility.ToJson(state));
            if(File.Exists(path)) File.Replace(tmp,path,path+".bak"); else File.Move(tmp,path);
        }
        public static ExpeditionState Read(string path)
        {
            foreach(string p in new[]{path,path+".bak"}) try { var s=JsonUtility.FromJson<ExpeditionState>(File.ReadAllText(p)); Validate(s);s=Migrate(s); foreach(var w in s.players) {w.heating=false;w.reload=false;} return s; } catch(Exception e) when(e is IOException||e is ArgumentException||e is NullReferenceException) { }
            return null;
        }
        public static ExpeditionState Migrate(ExpeditionState old)
        {
            if(old.version==4)return old;
            Validate(old);var current=Expedition.Create();current.players=old.players;current.elapsed=old.elapsed;
            current.secondRegion=old.secondRegion;current.coastReward=old.coastReward;current.baseReward=old.baseReward;
            for(int region=0;region<2;region++) {
                float total=0,left=0;foreach(var c in old.ice)if(c.region==region){float volume=old.version==1?c.size*c.size*c.size:old.version==2?c.size*4.5f*(c.id/24<12?3:4.25f):IceLandscape.Volume(c);total+=volume;left+=volume*c.remaining;}
                foreach(var c in current.ice)if(c.region==region)c.remaining=old.version==3?old.ice[c.id].remaining:left/total;
            }
            for(int i=0;i<current.surface.Length;i++)current.surface[i]=current.ice[IceLandscape.ParentCell(i)].remaining;
            // Preserve income/equipment/collection; restart at camp rather than inside a new mountain.
            foreach(var w in current.players)w.position=CentralLayout.Spawn+Vector3.right*w.id;
            return current;
        }
    }
}
