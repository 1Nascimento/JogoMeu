using System;
using System.IO;
using UnityEngine;

namespace MeltAntarctica.Editor
{
    public static class BetaTests
    {
        static int passed;
        static void Check(bool condition,string name) {if(!condition)throw new Exception("FAILED: "+name);passed++;Debug.Log("TEST_PASS "+name);}
        static void Aim(Expedition g,Worker w,IceState c) {w.position=new Vector3(c.position.x,IceLandscape.Height(g.state,c.position.x,c.position.z)+2,c.position.z);w.pitch=85;}
        public static void Run()
        {
            passed=0;var g=new Expedition();var w=g.AddPlayer(0);
            Check(g.tools.Length==5,"Five equipment definitions");
            Check(!g.Apply(0,new Command{kind="buy",value=1}),"Insufficient funds rejected");
            w.money=1000;Check(g.Apply(0,new Command{kind="buy",value=1})&&w.money==850,"Purchase charges server price");
            Check(!g.Apply(0,new Command{kind="buy",value=1})&&w.money==850,"Duplicate purchase rejected");
            Check(!g.Apply(0,new Command{kind="equip",value=4}),"Unowned tool rejected");
            Check(g.Apply(0,new Command{kind="upgrade",value=0})&&w.Level(0)==1,"Upgrade purchase");
            Check(!g.Apply(0,new Command{kind="upgrade",value=99}),"Invalid category rejected");
            Check(!g.Apply(0,new Command{kind="input",position=new Vector3(float.NaN,1,0)}),"NaN movement rejected");
            Check(!g.Apply(0,new Command{kind="input",position=new Vector3(40,1,0)}),"Teleport rejected");
            w.position=new Vector3(0,1,32);Check(!g.Apply(0,new Command{kind="buy",value=2}),"Remote purchase rejected");
            w.position=new Vector3(0,25,89);Check(g.Apply(0,new Command{kind="input",position=new Vector3(0,25,90)}),"No invisible region coordinate barrier");
            g=new Expedition();w=g.AddPlayer(0);var ice=g.state.ice[0];Aim(g,w,ice);w.heating=true;g.Tick(.1f);
            Check(ice.remaining<1&&ice.remaining>0,"Gradual melting");float first=1-ice.remaining;
            ice.remaining=1;ice.resistance*=2;g.Tick(.1f);Check(Mathf.Abs((1-ice.remaining)*2-first)<.0001f,"Thermal resistance");
            ice.remaining=.00000001f;Aim(g,w,ice);g.Tick(.1f);int cargo=w.cargo;g.Tick(.1f);Check(cargo>0&&w.cargo==cargo,"Discovery pays exactly once");
            w.position=new Vector3(0,1,-12);Check(g.Apply(0,new Command{kind="sell"})&&!g.Apply(0,new Command{kind="sell"}),"Cargo sale cannot duplicate");
            foreach(var c in g.state.ice)if(c.region==0)c.remaining=0;g.Tick(.1f);int balance=w.money;g.Tick(.1f);
            Check(g.state.secondRegion&&g.state.coastReward&&balance==w.money,"Region rewards once");Check(g.Progress(0)>.9999f,"Volume progress");
            g=new Expedition();w=g.AddPlayer(0);w.money=314;string path=Path.Combine(Path.GetFullPath("TestResults"),"test-save.json");
            SaveStore.Write(path,g.state);w.money=315;SaveStore.Write(path,g.state);Check(SaveStore.Read(path).players[0].money==315,"Save round trip");
            File.WriteAllText(path,"invalid");Check(SaveStore.Read(path).players[0].money==314,"Corrupt save backup recovery");
            var bad=Expedition.Create();bad.ice[0].remaining=float.NaN;bool rejected=false;try{SaveStore.Validate(bad);}catch(InvalidDataException){rejected=true;}Check(rejected,"Invalid save rejected");
            g=new Expedition();for(int i=0;i<4;i++)Check(g.AddPlayer(i)!=null,"Player slot "+i);Check(g.AddPlayer(4)==null,"Fifth player rejected");
            TestLan();
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/domain-tests.txt",passed+" assertions passed at "+DateTime.UtcNow.ToString("O"));Debug.Log("BETA_TESTS_PASSED "+passed);
        }
        static void TestLan()
        {
            var g=new Expedition();g.AddPlayer(0);
            using(var host=new LanSession())using(var c1=new LanSession())using(var c2=new LanSession())using(var c3=new LanSession()) {
                host.Host(g,true,0);c1.Join("127.0.0.1",host.BoundPort);c2.Join("127.0.0.1",host.BoundPort);c3.Join("127.0.0.1",host.BoundPort);
                for(int i=0;i<12;i++) {host.Pump(i*.21f);c1.Pump(i*.21f);c2.Pump(i*.21f);c3.Pump(i*.21f);}
                Check(g.state.players.Length==4&&c1.snapshot.players.Length==4&&c2.snapshot.players.Length==4&&c3.snapshot.players.Length==4,"Four peer TCP snapshot synchronization");
                var chunk=g.state.ice[0];var worker=g.Player(c1.localId);Aim(g,worker,chunk);
                c1.Send(new Command{kind="input",position=worker.position,pitch=85,heat=true});
                for(int i=0;i<8;i++) {System.Threading.Thread.Sleep(10);host.Pump(2.8f+i*.21f);g.Tick(.1f);c1.Pump(2.8f+i*.21f);c2.Pump(2.8f+i*.21f);c3.Pump(2.8f+i*.21f);}
                host.Pump(4.7f);for(int i=0;i<8;i++){System.Threading.Thread.Sleep(3);c1.Pump(4.7f);c2.Pump(4.7f);c3.Pump(4.7f);}
                Check(chunk.remaining<1&&Mathf.Abs(c2.snapshot.ice[0].remaining-chunk.remaining)<.00001f,"Network melt progress replicated to other client");
                worker.position=new Vector3(0,1,-12);worker.heating=false;
                c1.Send(new Command{kind="buy",value=4});System.Threading.Thread.Sleep(3);host.Pump(5);Check(g.Player(c1.localId).owned==1,"Network unauthorized purchase rejected");
                c2.Dispose();host.Pump(5.1f);Check(g.state.players.Length==3,"Network disconnect removes player");
                using(var invalid=new System.Net.Sockets.TcpClient()) {
                    invalid.Connect("127.0.0.1",host.BoundPort);byte[] oversized=BitConverter.GetBytes(int.MaxValue);invalid.GetStream().Write(oversized,0,4);System.Threading.Thread.Sleep(3);host.Pump(5.3f);
                    Check(g.state.players.Length==3,"Oversized network frame disconnects sender");
                }
            }
        }
    }
}
