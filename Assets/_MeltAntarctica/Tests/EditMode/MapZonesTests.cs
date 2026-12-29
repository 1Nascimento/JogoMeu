using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
namespace MeltAntarctica.Tests
{
    public class MapZonesTests
    {
        const int Layer=VolumeWorld.NX*VolumeWorld.NZ;
        // Empties a zone except for what "keep" says should stay in a cell.
        static void Clear(VolumeWorld v,int zone,Func<int,int,float> keep=null)
        {
            for(int c=0;c<Layer;c++)if(MapZones.OfColumn(c)==zone)for(int y=0;y<VolumeWorld.NY;y++){int id=y*Layer+c;var m=v.Get(id);if(m.Total<=0)continue;float left=keep==null?0:Mathf.Min(m.Total,keep(c,y));v.Set(id,left<=0?default:new FrozenMass(left,0),false);}
        }
        static double Count(VolumeWorld v,int zone){double sum=0;for(int c=0;c<Layer;c++)if(MapZones.OfColumn(c)==zone)for(int y=0;y<VolumeWorld.NY;y++)sum+=v.Get(y*Layer+c).Total;return sum;}
        static int Zone(string name){for(int z=0;z<MapZones.Count;z++)if(MapZones.Name(z,false)==name)return z;throw new Exception(name);}
        static ExpeditionState Reload(ExpeditionState s,Func<string,string> edit=null)
        {
            string path=Path.Combine(Path.GetTempPath(),"MeltZoneTests",Guid.NewGuid()+".json");Directory.CreateDirectory(Path.GetDirectoryName(path));SaveStore.Write(path,s);
            if(edit!=null)File.WriteAllText(path,edit(File.ReadAllText(path)));var loaded=SaveStore.Read(path);File.Delete(path);return loaded;
        }
        [Test]public void EveryPieceOfIceBelongsToOneConnectedNamedZone()
        {
            var v=new Expedition().state.volume;double all=0,zoned=0;foreach(double d in v.initialByCell)all+=d;foreach(double d in v.zoneInitial){Assert.Greater(d,30);zoned+=d;}
            Assert.AreEqual(all,zoned,all*.0005,"Ice outside every zone could never be finished");
            var names=new HashSet<string>();for(int z=0;z<MapZones.Count;z++)foreach(bool en in new[]{false,true}){string n=MapZones.Name(z,en);Assert.IsTrue(names.Add(n),n);foreach(string secret in new[]{"cidade","city","ruína","ruin"})StringAssert.DoesNotContain(secret,n.ToLowerInvariant());}
            var seen=new bool[Layer];var bodies=new int[MapZones.Count];
            for(int start=0;start<Layer;start++){
                int zone=MapZones.OfColumn(start),size=0;double ice=0;if(zone<0||seen[start])continue;var open=new Stack<int>();open.Push(start);seen[start]=true;
                while(open.Count>0){int c=open.Pop(),x=c%VolumeWorld.NX;size++;for(int y=0;y<VolumeWorld.NY;y++)ice+=v.Get(y*Layer+c).Total;foreach(int n in new[]{x>0?c-1:-1,x<VolumeWorld.NX-1?c+1:-1,c-VolumeWorld.NX,c+VolumeWorld.NX})if(n>=0&&n<Layer&&!seen[n]&&MapZones.OfColumn(n)==zone){seen[n]=true;open.Push(n);}}
                if(ice>.01)bodies[zone]++;
            }
            foreach(int b in bodies)Assert.LessOrEqual(b,1,"A zone with ice is one piece of land");
            Assert.AreEqual(-1,MapZones.At(0,-20),"The base is not a zone");Assert.AreEqual(-1,MapZones.At(500,0));
        }
        [Test]public void ZoneCounterFollowsMeltingSavingAndSnapshots()
        {
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;var random=new System.Random(4);
            for(int i=0;i<400;i++){int x=random.Next(20,170),z=random.Next(5,300);for(int y=0;y<VolumeWorld.NY;y++)if(random.Next(3)>0)v.MeltCell(VolumeWorld.Id(x,y,z),random.Next(1,4000));}
            for(int i=0;i<10;i++)g.Tick(.1f);
            var peer=Expedition.Create();NetSnapshot.From(g.state).Apply(peer);var loaded=Reload(g.state);Assert.IsNotNull(loaded);double touched=0;
            for(int z=0;z<MapZones.Count;z++){double real=Count(v,z);touched+=v.zoneInitial[z]-real;Assert.AreEqual(real,v.zoneLeft[z],.02,MapZones.Name(z,false));Assert.AreEqual(Count(peer.volume,z),peer.volume.zoneLeft[z],.02);Assert.AreEqual(real,peer.volume.zoneLeft[z],.5);Assert.AreEqual(Count(loaded.volume,z),loaded.volume.zoneLeft[z],.02);}
            Assert.Greater(touched,100);
            // A later snapshot that brings ice back must bring the percentage back too.
            NetSnapshot.From(new Expedition().state).Apply(peer);for(int z=0;z<MapZones.Count;z++)Assert.AreEqual(peer.volume.zoneInitial[z],peer.volume.zoneLeft[z],.02);
        }
        [Test]public void EveryZoneReachesOneHundredWhenEmptied()
        {
            var g=new Expedition();g.AddPlayer(0);for(int z=0;z<MapZones.Count;z++){Clear(g.state.volume,z);Assert.AreEqual(0,g.state.volume.zoneLeft[z],.02,MapZones.Name(z,false));}
            g.Tick(.1f);Assert.AreEqual(MapZones.All,g.state.zonesCleared);double pay=0,starter=0;foreach(double d in g.state.volume.zoneInitial){double p=d*CentralLayout.PayPerCubicMeter;pay+=p;starter+=Math.Min(p*MapZones.StarterShare,MapZones.StarterCap);}
            Assert.AreEqual(pay*.1+starter,g.Player(0).pendingBonus-3500,pay*.004,"All zones together add ten percent of what the ice pays, plus the starter part");
        }
        [Test]public void LastThinRemainsMeltAloneAndPayOnce()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var v=g.state.volume;int zone=Zone("Primeira Encosta");
            // Leaves a film over part of the zone: under 3% in total.
            double budget=v.zoneInitial[zone]*.025,left=0;var kept=new HashSet<int>();
            Clear(v,zone,(c,y)=>{if(kept.Contains(c)||left>=budget)return 0;kept.Add(c);left+=.2f;return .2f;});
            Assert.GreaterOrEqual(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);Assert.Greater(v.zoneLeft[zone],1);Assert.IsFalse(MapZones.Cleared(g.state.zonesCleared,zone));
            float seconds=0;while(!MapZones.Cleared(g.state.zonesCleared,zone)&&seconds<30){g.Tick(.1f);seconds+=.1f;}
            Assert.Less(seconds,30);Assert.Greater(seconds,.25f,"It melts, it does not vanish");Assert.AreEqual(MapZones.Bonus(v.zoneInitial[zone]),w.pendingBonus);
            for(int i=0;i<30;i++)g.Tick(.1f);Assert.AreEqual(MapZones.Bonus(v.zoneInitial[zone]),w.pendingBonus);
            w.position=CentralLayout.Position(CentralStation.Reports);int due=w.ReportValue,before=w.money;Assert.GreaterOrEqual(due,w.pendingBonus);Assert.IsTrue(g.Apply(0,new Command{kind="report"}));Assert.AreEqual(before+due,w.money);Assert.AreEqual(0,w.pendingBonus);
        }
        // On shallow ground the ice too worn to be drawn is well over 3% of the zone: nobody can see it or hit it.
        [Test]public void IceThatCannotBeSeenNeverHoldsAZoneBack([Values("Pátio da Base","Primeira Encosta","Colinas Baixas")]string name)
        {
            var g=new Expedition();var w=g.AddPlayer(0);var v=g.state.volume;int zone=Zone(name),shown=-1;
            float Hidden(int c,int y){int id=y*Layer+c;float all=v.Get(id).Total;for(float part=.6f;part>.05f;part-=.05f)if(all*part>VolumeWorld.MinRemainder&&v.NodeDensity(id,new FrozenMass(all*part,0))<.5f)return all*part;return 0;}
            // While a tenth of the columns is still on screen, the undrawn ice waits too.
            Clear(v,zone,(c,y)=>c%10==0?9:Hidden(c,y));Assert.Less(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);
            double left=v.zoneLeft[zone];for(int i=0;i<100;i++)g.Tick(.1f);Assert.AreEqual(left,v.zoneLeft[zone],.05);Assert.IsFalse(MapZones.Cleared(g.state.zonesCleared,zone));
            // A speck or two too small to aim at must not hold it back either.
            for(int c=0;c<Layer;c++)if(c%10==0&&MapZones.OfColumn(c)==zone){bool speck=shown<0;for(int y=0;y<VolumeWorld.NY;y++){int id=y*Layer+c;var m=v.Get(id);if(m.Total<=0)continue;if(speck&&m.Total>.3f&&v.NodeDensity(id,m)>=.5f){shown=c;continue;}v.Set(id,default,false);}}
            Assert.GreaterOrEqual(shown,0);Assert.Less(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);
            float seconds=0;while(!MapZones.Cleared(g.state.zonesCleared,zone)&&seconds<60){g.Tick(.1f);seconds+=.1f;}
            Assert.Less(seconds,60);Assert.AreEqual(MapZones.Bonus(v.zoneInitial[zone]),w.pendingBonus);
        }
        // Seen in a full playthrough: a wisp of faint ice hanging 27 m up, 2.3 m in all, with one cell barely drawn.
        [Test]public void TallFaintWispsMeltAlone()
        {
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;int zone=Zone("Dorso da Baleia"),tall=-1;
            for(int c=0;c<Layer&&tall<0;c++)if(MapZones.OfColumn(c)==zone&&v.Get(20*Layer+c).Total>=1)tall=c;Assert.GreaterOrEqual(tall,0);
            Clear(v,zone,(c,y)=>c==tall&&y>5&&y<=20?(y==12?.55f:.2f):0);Assert.Greater(v.zoneLeft[zone],VolumeWorld.ThinRemainder);
            float seconds=0;while(!MapZones.Cleared(g.state.zonesCleared,zone)&&seconds<60){g.Tick(.1f);seconds+=.1f;}Assert.Less(seconds,60);
        }
        [Test]public void ScrapsOutsideEveryZoneMeltOnceAllZonesAreClear()
        {
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;for(int z=0;z<MapZones.Count;z++)Clear(v,z);
            var worn=new HashSet<int>();Clear(v,-1,(c,y)=>worn.Add(c)?.3f:0);
            double Left(){double sum=0;for(int c=0;c<Layer;c++)for(int y=0;y<VolumeWorld.NY;y++)sum+=v.Get(y*Layer+c).Total;return sum;}
            Assert.Greater(Left(),1,"There is ice outside the zones");float seconds=0;
            while(Left()>=.02&&seconds<90){for(int i=0;i<20;i++)g.Tick(.1f);seconds+=2;}
            Assert.Less(seconds,90);
        }
        // Seen in a real game: the drawn surface is smoothed over neighbouring cells, so an uneven film whose own cells are
        // just above the threshold leaves bare rock on screen. The map kept it white and the zone stopped at 77%.
        [Test]public void FilmHiddenBySmoothingIsNeitherMappedNorHoldsTheZone()
        {
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;int zone=Zone("Pátio da Base"),x0=999,x1=0,z0=999,z1=0;var random=new System.Random(3);
            for(int c=0;c<Layer;c++)if(MapZones.OfColumn(c)==zone){int x=c%VolumeWorld.NX,z=c/VolumeWorld.NX;x0=Math.Min(x0,x-3);x1=Math.Max(x1,x+3);z0=Math.Min(z0,z-3);z1=Math.Max(z1,z+3);}
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){float part=.15f+.65f*(float)random.NextDouble();for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(x,y,z);var m=v.Get(id);if(m.Total>0)v.Set(id,new FrozenMass(0,y==0?m.Total*part:0),false);}}
            var map=new AutomationMapData(v);var body=new GameObject("Film");var collider=body.AddComponent<MeshCollider>();int hidden=0,first=-1;
            // Whatever is still drawn is melted, round by round, as a player would, and the map must follow the screen.
            for(int round=0;round<30;round++){
                while(map.Pending>0)map.Step(4096,false);var mesh=VolumeMesher.Build(v,new Vector3Int(x0-2,0,z0-2),x1-x0+5,8,z1-z0+5,null,Vector3.zero);collider.sharedMesh=null;if(mesh.vertexCount>0)collider.sharedMesh=mesh;Physics.SyncTransforms();
                var drawn=new List<int>();hidden=0;int wrong=0;
                for(int z=z0+2;z<=z1-2;z++)for(int x=x0+2;x<=x1-2;x++){
                    var from=new Vector3(IceLandscape.MinX+x+.5f,30,IceLandscape.Front+z+.5f);bool seen=mesh.vertexCount>0&&collider.Raycast(new Ray(from,Vector3.down),out var hit,40)&&hit.point.y>v.GroundHeight(x,z)+VolumeWorld.BareGround;
                    var p=(Color)map.Pixel(x,z);bool white=p.b>=p.r;if(white)drawn.Add(z*VolumeWorld.NX+x);if(white!=seen)wrong++;else if(!seen&&v.Get(x,0,z).Total>0)hidden++;}
                UnityEngine.Object.DestroyImmediate(mesh);if(first<0){first=drawn.Count;Debug.Log("FILM drawn="+first+" hidden="+hidden+" wrong="+wrong+" of "+(x1-x0-3)*(z1-z0-3));}Assert.LessOrEqual(wrong,(x1-x0-3)*(z1-z0-3)*.03f,"Only the very edge of a patch may differ");
                if(drawn.Count==0)break;foreach(int c in drawn)v.Set(c,default,false);
            }
            UnityEngine.Object.DestroyImmediate(body);map.Dispose();Assert.Greater(hidden,20,"A film is left that nobody can see");Assert.Less(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);
            float seconds=0;while(!MapZones.Cleared(g.state.zonesCleared,zone)&&seconds<60){g.Tick(.1f);seconds+=.1f;}Assert.Less(seconds,60);
        }
        [Test]public void ThickBlocksAndUnfinishedZonesWaitForThePlayer()
        {
            var g=new Expedition();var w=g.AddPlayer(0);var v=g.state.volume;int zone=Zone("Enseada Leste"),other=Zone("Baixada Clara"),block=-1;
            for(int c=0;c<Layer&&block<0;c++)if(MapZones.OfColumn(c)==zone){float h=0;for(int y=0;y<VolumeWorld.NY;y++)h+=v.Get(y*Layer+c).Total;if(h>4)block=c;}
            Assert.GreaterOrEqual(block,0);Clear(v,zone,(c,y)=>c==block?1:0);double thick=v.zoneLeft[zone];Assert.Greater(thick,VolumeWorld.ThinRemainder);Assert.GreaterOrEqual(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);
            // 90% clear: nothing may melt by itself yet.
            int n=0;Clear(v,other,(c,y)=>n++%8==0?1:0);Assert.Less(v.ZoneProgress(other),VolumeWorld.ZoneFinish);double unfinished=v.zoneLeft[other];
            for(int i=0;i<100;i++)g.Tick(.1f);Assert.AreEqual(thick,v.zoneLeft[zone],.05);Assert.AreEqual(unfinished,v.zoneLeft[other],1);Assert.AreEqual(0,g.state.zonesCleared);Assert.AreEqual(0,w.pendingBonus);
            Clear(v,zone);g.Tick(.1f);Assert.IsTrue(MapZones.Cleared(g.state.zonesCleared,zone));
        }
        [Test]public void CrewSplitsTheBonusAndEveryoneSeesTheZone()
        {
            using(var host=new LanSession())using(var a=new LanSession())using(var b=new LanSession()){
                var game=new Expedition();game.AddPlayer(0);host.Host(game,true,0);a.Join("127.0.0.1",host.BoundPort);b.Join("127.0.0.1",host.BoundPort);
                int frame=0;void Pump(int count){for(int i=0;i<count;i++){float time=frame++*.05f;host.Pump(time);a.Pump(time);b.Pump(time);Thread.Sleep(2);}}
                Pump(70);Assert.AreEqual(3,game.state.players.Length);int zone=Zone("Pátio Oeste"),total=MapZones.Bonus(game.state.volume.zoneInitial[zone]);
                Clear(game.state.volume,zone);game.Tick(.1f);Pump(40);int each=MapZones.Share(total,3);Assert.That(each*3,Is.InRange(total,total+2));
                foreach(var w in game.state.players)Assert.AreEqual(each,w.pendingBonus);
                foreach(var peer in new[]{a,b}){Assert.IsTrue(MapZones.Cleared(peer.snapshot.zonesCleared,zone));Assert.AreEqual(1,peer.snapshot.volume.ZoneProgress(zone),.001f);Assert.AreEqual(each,peer.snapshot.players[1].pendingBonus);}
            }
        }
        [Test]public void SavesKeepPaidZonesAndOldSavesArePaidOnce()
        {
            var g=new Expedition();var w=g.AddPlayer(0);w.money=77;int zone=Zone("Pátio Leste");Clear(g.state.volume,zone);
            string field=",\"zonesCleared\":0";var old=Reload(g.state,json=>{StringAssert.Contains(field,json);return json.Replace(field,"");});Assert.IsNotNull(old,"A save from before the zones still loads");Assert.AreEqual(0,old.zonesCleared);
            g.state=old;w=old.players[0];Assert.AreEqual(77,w.money);g.Tick(.1f);int bonus=MapZones.Bonus(old.volume.zoneInitial[zone]);Assert.IsTrue(MapZones.Cleared(old.zonesCleared,zone));Assert.AreEqual(bonus,w.pendingBonus);
            var again=Reload(old);Assert.AreEqual(old.zonesCleared,again.zonesCleared);g.state=again;g.Tick(.1f);Assert.AreEqual(bonus,again.players[0].pendingBonus);
            Assert.Throws<InvalidDataException>(()=>Reload(again,json=>json.Replace("\"zonesCleared\":"+again.zonesCleared,"\"zonesCleared\":-1")),"A broken file is refused");
        }
        [Test]public void WatchingTheZonesCostsAlmostNothing()
        {
            var g=new Expedition();g.AddPlayer(0);var v=g.state.volume;var done=new List<int>();int zone=Zone("Dorso da Baleia");int n=0;Clear(v,zone,(c,y)=>y<2&&n++%4==0?.3f:0);
            Assert.GreaterOrEqual(v.ZoneProgress(zone),VolumeWorld.ZoneFinish);var watch=new System.Diagnostics.Stopwatch();double worst=0;int ticks=0;
            while(v.zoneLeft[zone]>.02&&ticks<4000){watch.Restart();v.SweepZones(.1f,0,done);worst=Math.Max(worst,watch.Elapsed.TotalMilliseconds);ticks++;}
            Debug.Log("ZONE_SWEEP worstMs="+worst.ToString("F2")+" ticks="+ticks);Assert.Less(ticks,900,"A large zone finishes within a minute and a half");Assert.Less(worst,40);
        }
    }
}
