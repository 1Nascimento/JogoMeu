using System;
using System.IO;
using UnityEngine;
namespace MeltAntarctica.Editor
{
    public static class BetaTests
    {
        static int passed;
        static void Check(bool condition,string name){if(!condition)throw new Exception("FAILED: "+name);passed++;Debug.Log("TEST_PASS "+name);}
        static void Aim(Expedition g,Worker w,Vector3 point){w.position=new Vector3(point.x,IceLandscape.Height(g.state,point.x,point.z)+2,point.z);w.pitch=85;}
        public static void Run()
        {
            passed=0;var g=new Expedition();var w=g.AddPlayer(0);w.position=CentralLayout.Position(CentralStation.Shop);
            Check(g.tools.Length==5,"Five equipment profiles");
            Check(!g.Apply(0,new Command{kind="buy",value=1}),"Insufficient funds rejected");
            w.money=1000;Check(g.Apply(0,new Command{kind="buy",value=1})&&w.money==850,"Purchase uses authoritative price at shop");
            Check(!g.Apply(0,new Command{kind="buy",value=1})&&w.money==850,"Duplicate purchase rejected");
            Check(!g.Apply(0,new Command{kind="equip",value=4}),"Unowned equipment rejected");
            Check(!g.Apply(0,new Command{kind="upgrade",value=0}),"Wrong central counter rejected");
            w.position=CentralLayout.Position(CentralStation.Upgrades);Check(g.Apply(0,new Command{kind="upgrade",value=0})&&w.Level(0)==1,"Upgrade purchased in workshop");
            Check(!g.Apply(0,new Command{kind="upgrade",value=99}),"Invalid category rejected");
            Check(!g.Apply(0,new Command{kind="input",position=new Vector3(float.NaN,1,0)}),"NaN position rejected");
            Check(!g.Apply(0,new Command{kind="input",position=new Vector3(40,1,0)}),"Teleport rejected");
            w.position=new Vector3(0,1,32);Check(!g.Apply(0,new Command{kind="buy",value=2}),"Outdoor purchase rejected");
            w.position=new Vector3(0,25,89);Check(g.Apply(0,new Command{kind="input",position=new Vector3(0,25,90)}),"No invisible region coordinate lock");
            g=new Expedition();w=g.AddPlayer(0);var point=new Vector3(0,0,12);Aim(g,w,point);w.heating=true;g.Tick(.1f);
            int changed=0;foreach(float f in g.state.surface)if(f<1)changed++;
            Check(changed>0,"Gradual circular heat changes fine surface");Check(w.money==0,"Melting never pays instant money");
            var fast=new ToolSpec("test","test",0,10000000,10,1,1);g.ApplyHeat(w,point,fast,.1f,1);
            Check(w.cleanedArea>0,"Completed fine surface accumulates square metres");double area=w.cleanedArea;g.ApplyHeat(w,point,fast,.1f,1);Check(w.cleanedArea==area,"Cleared area cannot be credited twice");
            Check(!g.Apply(0,new Command{kind="report"}),"Outdoor report rejected");
            w.position=CentralLayout.Position(CentralStation.Reports);int expected=w.ReportValue;
            Check(g.Apply(0,new Command{kind="report"})&&w.money==expected&&w.reportedArea==w.cleanedArea,"Report pays recorded area inside command");
            Check(!g.Apply(0,new Command{kind="report"})&&w.money==expected,"Report duplicate payout rejected");
            w.cargo=45;Check(!g.Apply(0,new Command{kind="sell"}),"Sales rejected at report desk");w.position=CentralLayout.Position(CentralStation.Sales);
            Check(g.Apply(0,new Command{kind="sell"})&&!g.Apply(0,new Command{kind="sell"}),"Cargo sale only once at recovery desk");
            w.energy=1;w.position=CentralLayout.Position(CentralStation.Energy);Check(g.Apply(0,new Command{kind="recharge"})&&w.energy==100,"Central recharge service");
            g=new Expedition();w=g.AddPlayer(0);w.money=314;w.cleanedArea=2.25;string path=Path.Combine(Path.GetFullPath("TestResults"),"test-save.json");
            SaveStore.Write(path,g.state);w.money=315;SaveStore.Write(path,g.state);var loaded=SaveStore.Read(path);
            Check(loaded.players[0].money==315&&loaded.surface.Length==IceLandscape.FineCount&&loaded.players[0].cleanedArea==2.25,"Save round trip retains fine surface and report");
            File.WriteAllText(path,"invalid");Check(SaveStore.Read(path).players[0].money==314,"Corrupt save backup recovery");
            var bad=Expedition.Create();bad.surface[0]=float.NaN;bool rejected=false;try{SaveStore.Validate(bad);}catch(InvalidDataException){rejected=true;}Check(rejected,"Invalid fine surface rejected");
            g=new Expedition();for(int i=0;i<4;i++)Check(g.AddPlayer(i)!=null,"Player slot "+i);Check(g.AddPlayer(4)==null,"Fifth player rejected");TestLan();
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/domain-tests.txt",passed+" assertions passed at "+DateTime.UtcNow.ToString("O"));Debug.Log("BETA_TESTS_PASSED "+passed);
        }
        static void TestLan()
        {
            var g=new Expedition();g.AddPlayer(0);
            using(var host=new LanSession())using(var c1=new LanSession())using(var c2=new LanSession())using(var c3=new LanSession()) {
                host.Host(g,true,0);c1.Join("127.0.0.1",host.BoundPort);c2.Join("127.0.0.1",host.BoundPort);c3.Join("127.0.0.1",host.BoundPort);
                for(int i=0;i<12;i++){System.Threading.Thread.Sleep(3);host.Pump(i*.21f);c1.Pump(i*.21f);c2.Pump(i*.21f);c3.Pump(i*.21f);}
                Check(g.state.players.Length==4&&c1.snapshot?.players.Length==4&&c2.snapshot?.players.Length==4&&c3.snapshot?.players.Length==4,"Four peers receive compressed surface");
                var worker=g.Player(c1.localId);Aim(g,worker,new Vector3(0,0,12));c1.Send(new Command{kind="input",position=worker.position,pitch=85,heat=true});
                for(int i=0;i<8;i++){System.Threading.Thread.Sleep(10);host.Pump(2.8f+i*.21f);g.Tick(.1f);c1.Pump(2.8f+i*.21f);c2.Pump(2.8f+i*.21f);c3.Pump(2.8f+i*.21f);}
                host.Pump(4.7f);for(int i=0;i<8;i++){System.Threading.Thread.Sleep(3);c1.Pump(4.7f);c2.Pump(4.7f);c3.Pump(4.7f);}
                bool melted=false;foreach(float f in c2.snapshot.surface)if(f<1){melted=true;break;}
                Check(melted,"Circular heat replicated to another client");Check(g.Player(c1.localId).money==0,"Network heat grants no automatic cash");
                worker.position=CentralLayout.Position(CentralStation.Shop);worker.heating=false;c1.Send(new Command{kind="buy",value=4});System.Threading.Thread.Sleep(3);host.Pump(5);Check(g.Player(c1.localId).owned==1,"Unauthorized network purchase rejected");
                c2.Dispose();host.Pump(5.1f);Check(g.state.players.Length==3,"Network disconnect removes player");
                using(var invalid=new System.Net.Sockets.TcpClient()){invalid.Connect("127.0.0.1",host.BoundPort);byte[] bytes=BitConverter.GetBytes(int.MaxValue);invalid.GetStream().Write(bytes,0,4);System.Threading.Thread.Sleep(3);host.Pump(5.3f);Check(g.state.players.Length==3,"Oversized packet rejected");}
            }
        }
    }
}
