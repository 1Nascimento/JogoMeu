using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class ThermalSaucerTests
    {
        static Expedition Fixture(){var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);g.state.secondRegion=true;g.AddPlayer(0);g.InfiniteMoney=true;return g;}
        static MachineState Buy(Expedition g,MachineKind kind){g.Player(0).position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="auto/buy",value=(int)kind}),"Saucer is on sale");return g.state.automation.machines[g.state.automation.machines.Count-1];}
        static void Place(Expedition g,MachineState m,Vector3 p){g.Player(0).position=p+Vector3.right*4+Vector3.up;Assert.IsTrue(g.Automation.CanPlace(m,p,0,0,0,out string message),message);Assert.IsTrue(g.Apply(0,new Command{kind="auto/place",value=m.id,position=p,yaw=0}));}
        static void Fly(Expedition g,MachineState s,Vector3 wish,float lift,float seconds,bool fire=false){for(float t=0;t<seconds;t+=.1f){Assert.IsTrue(g.Apply(0,new Command{kind="auto/drive",value=s.id,position=new Vector3(wish.x,lift,wish.z),yaw=0}));Assert.IsTrue(g.Apply(0,new Command{kind="auto/aim",value=s.id,yaw=0,pitch=-90,heat=fire}));g.Tick(.1f);}}
        // Flies over a point and settles there, the way a pilot eases off the keys on arrival.
        static void Hover(Expedition g,MachineState s,Vector3 at){for(int i=0;i<400;i++){var to=at-s.position;to.y=0;if(to.magnitude<.6f&&s.driveVelocity.magnitude<.3f)return;Fly(g,s,Vector3.ClampMagnitude(to*.12f,1),0,.1f);}Assert.Fail("Could not settle over "+at+" at "+s.position);}
        static double Mass(VolumeWorld v){double t=0;for(int z=103;z<=108;z++)for(int x=93;x<=98;x++)for(int y=0;y<6;y++)t+=v.Get(x,y,z).Total;return t;}

        [Test] public void SaucerTakesOffFliesMeltsStraightDownAndLandsToLeave()
        {
            var g=Fixture();var v=g.state.volume;var s=Buy(g,MachineKind.ThermalSaucer);Assert.IsTrue(s.IsVehicle&&s.IsSaucer);
            Place(g,s,new Vector3(-.5f,.16f,12));g.Tick(.1f);float ground=s.position.y;
            g.Player(0).position=s.position+Vector3.right*3;Assert.IsTrue(g.Apply(0,new Command{kind="auto/operate",value=s.id}),s.message);
            Fly(g,s,Vector3.zero,1,3);Assert.Greater(s.position.y,ground+12,"Space climbs");Assert.IsTrue(s.airborne);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/operate",value=s.id}),"The pilot cannot jump out in flight");
            float battery=s.battery;Fly(g,s,Vector3.forward,0,1.6f);Fly(g,s,Vector3.zero,0,2.5f);
            Assert.Greater(s.position.z,24,"W flies forward");Assert.Less(s.driveVelocity.magnitude,.6f,"Releasing the keys glides to a stop");Assert.Less(s.battery,battery,"Hovering and flying drain the battery");
            // Ice block right under the saucer: the beam melts it from the top down.
            for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)for(int y=0;y<5;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            Hover(g,s,new Vector3(-.5f,0,27.5f));Fly(g,s,Vector3.zero,0,2);double before=Mass(v);double Layer(int y){double t=0;for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)t+=v.Get(x,y,z).ice;return t;}double top=Layer(4),bottom=Layer(0);
            // The full beam melts ~80 m³/s: a short burst is enough to see which layer goes first.
            Fly(g,s,Vector3.zero,0,.3f,true);Assert.AreEqual(MachineMode.Working,s.mode,s.message);
            // The wide beam also grazes the sides of this small block, but the top goes much faster than the base.
            Assert.Less(Layer(4),top-.1,"The top of the block melts first");Assert.Less(bottom-Layer(0),(top-Layer(4))*.25,"The base melts far less than the top");
            Fly(g,s,Vector3.zero,0,12,true);Assert.Less(Mass(v),before-5,"The beam keeps melting downward");Assert.Greater(g.Player(0).meltedVolume,5);
            Fly(g,s,Vector3.zero,0,.3f);Assert.AreNotEqual(MachineMode.Working,s.mode,"Releasing the button stops the beam");
            Fly(g,s,Vector3.zero,-1,12);Assert.IsFalse(s.airborne,"Ctrl descends until it lands");Assert.Less(s.position.y,ground+3);
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/operate",value=s.id}),"Landed: the pilot can step out "+s.message);Assert.AreEqual(0,s.operatorSlot);
        }
        [Test] public void SaucerStaysAboveTheTerrainAndInsideTheMap()
        {
            var g=Fixture();var v=g.state.volume;var s=Buy(g,MachineKind.ThermalSaucer);Place(g,s,new Vector3(-.5f,.16f,12));g.Tick(.1f);
            g.Player(0).position=s.position+Vector3.right*3;Assert.IsTrue(g.Apply(0,new Command{kind="auto/operate",value=s.id}));
            // A 20 m wall of ice ahead: flying into it lifts the saucer over the top instead of through it.
            for(int z=110;z<=116;z++)for(int x=80;x<=112;x++)for(int y=0;y<20;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(1,0),false);
            Fly(g,s,Vector3.zero,1,.5f);for(int i=0;i<60;i++){Fly(g,s,Vector3.forward,0,.1f);float wall=v.SurfaceHeight(s.position.x,s.position.z);Assert.GreaterOrEqual(s.position.y-AutomationEngine.SaucerBelly,wall-.05f,"Never inside the ice");}
            Fly(g,s,Vector3.left,1,30);Assert.Less(IceLandscape.OvalEdge(s.position.x,s.position.z),.98f,"The edge of the oval stops it");float under=v.SurfaceHeight(s.position.x,s.position.z);for(int i=0;i<8;i++){var p=s.position+Quaternion.Euler(0,i*45,0)*Vector3.forward*g.Automation.Spec(s).radius;under=Mathf.Max(under,v.SurfaceHeight(p.x,p.z),IceLandscape.Bedrock(p.x,p.z));}
            Assert.Less(s.position.y,under+AutomationEngine.SaucerCeiling+2,"It has a ceiling above the highest ground under the hull");
        }
        [Test] public void SaucerChargesOnTheVehicleDockAndSurvivesSave()
        {
            var g=Fixture();var plant=Buy(g,MachineKind.Plant);Place(g,plant,new Vector3(-20,.16f,30));plant.energy=4;
            var dock=Buy(g,MachineKind.VehicleDock);Place(g,dock,new Vector3(12,.16f,30));Assert.IsTrue(g.Apply(0,new Command{kind="auto/power",value=dock.id,target=plant.id}));
            var s=Buy(g,MachineKind.ThermalSaucer);Place(g,s,new Vector3(-.5f,.16f,12));Assert.IsTrue(g.Apply(0,new Command{kind="auto/vehicleLink",value=s.id,target=dock.id}));g.Tick(.1f);
            g.Player(0).position=s.position+Vector3.right*3;Assert.IsTrue(g.Apply(0,new Command{kind="auto/operate",value=s.id}));
            var berth=AutomationEngine.ThermalVehicleBerth(dock);Fly(g,s,Vector3.zero,1,1.5f);
            Hover(g,s,berth);Fly(g,s,Vector3.zero,-1,8);Assert.IsTrue(g.Apply(0,new Command{kind="auto/dock",value=s.id}),s.message+" d="+Vector2.Distance(new Vector2(s.position.x,s.position.z),new Vector2(berth.x,berth.z))+" air="+s.airborne+" v="+s.driveVelocity+" y="+s.position.y+" berth="+berth);Assert.IsTrue(s.docked);
            s.battery=1;for(int i=0;i<100;i++)g.Tick(.1f);Assert.Greater(s.battery,1,"The dock charges the saucer");
            string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"MeltSaucerTests",System.Guid.NewGuid()+".json");SaveStore.Write(path,g.state);var restored=SaveStore.Read(path).automation.Find(s.id);Assert.AreEqual(MachineKind.ThermalSaucer,restored.kind);Assert.IsTrue(restored.docked);
        }
    }
}
