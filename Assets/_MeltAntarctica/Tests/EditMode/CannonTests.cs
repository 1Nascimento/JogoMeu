using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class CannonTests
    {
        static Expedition Fixture(){var g=new Expedition();g.state.volume=new VolumeWorld(new ThermalRules(),true);g.state.secondRegion=true;g.AddPlayer(0);g.AddPlayer(1);g.InfiniteMoney=true;g.Automation.navigation.ground=(Vector3 p,out Vector3 floor,out bool firm)=>{floor=new Vector3(p.x,.16f,p.z);firm=true;return Mathf.Abs(p.x)<94&&p.z>-6&&p.z<180;};return g;}
        static MachineState Buy(Expedition g,MachineKind kind){g.Player(0).position=CentralLayout.Position(CentralStation.Shop);Assert.IsTrue(g.Apply(0,new Command{kind="auto/buy",value=(int)kind}));return g.state.automation.machines[g.state.automation.machines.Count-1];}
        static void Place(Expedition g,MachineState m,Vector3 p,float yaw=0){g.Player(0).position=p+Vector3.up;Assert.IsTrue(g.Automation.CanPlace(m,p,yaw,0,0,out string message),message);Assert.IsTrue(g.Apply(0,new Command{kind="auto/place",value=m.id,position=p,yaw=yaw}));}
        static (MachineState plant,MachineState cannon) Battery(Expedition g,MachineKind kind)
        {
            var p=Buy(g,MachineKind.Plant);Place(g,p,new Vector3(0,.16f,10));p.energy=4;var c=Buy(g,kind);Place(g,c,new Vector3(0,.16f,18));
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/power",value=c.id,target=p.id}));return(p,c);
        }
        static Vector3 Block(VolumeWorld v){for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)for(int y=0;y<4;y++)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(.5f,.5f),false);return VolumeWorld.Center(VolumeWorld.Id(95,3,105));}
        static double Mass(VolumeWorld v){double t=0;for(int z=104;z<=107;z++)for(int x=94;x<=97;x++)for(int y=0;y<4;y++)t+=v.Get(x,y,z).Total;return t;}
        static Command AimAt(MachineState c,Vector3 point,bool fire){var aim=point-AutomationEngine.Pivot(c);return new Command{kind="auto/aim",value=c.id,yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,pitch=Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg,heat=fire};}

        [Test] public void ManualCannonFollowsOperatorAimAndPaysWithoutProducingIce()
        {
            var g=Fixture();var f=Battery(g,MachineKind.ThermalCannon);var v=g.state.volume;var target=Block(v);double before=Mass(v);
            g.Player(1).position=f.cannon.position+new Vector3(0,1,-1.5f);
            Assert.IsFalse(g.Apply(1,AimAt(f.cannon,target,true)),"Aim requires taking control first");
            for(int i=0;i<40;i++)g.Tick(.1f);Assert.AreEqual(0,g.Player(1).meltedVolume,"An idle basic cannon never fires");
            Assert.IsTrue(g.Apply(1,new Command{kind="auto/operate",value=f.cannon.id}),"Any crew member may operate");Assert.AreEqual(2,f.cannon.operatorSlot);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/operate",value=f.cannon.id}),"Second operator is refused while the first is at the console");
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/cannonMode",value=f.cannon.id}),"Basic cannon is manual only");
            for(int i=0;i<300;i++){Assert.IsTrue(g.Apply(1,AimAt(f.cannon,target,true)));g.Tick(.1f);}
            Assert.Greater(g.Player(1).meltedVolume,.05,f.cannon.message);Assert.Less(Mass(v),before);Assert.Greater(g.state.automation.spentEnergy,0);
            Assert.AreEqual(0,g.state.automation.extractedIce);Assert.AreEqual(0,f.plant.stock,1e-6,"Cannons never produce ice");
            g.Player(1).position=new Vector3(0,1,40);g.Tick(.1f);Assert.AreEqual(0,f.cannon.operatorSlot,"Walking away releases the cannon");
        }
        [Test] public void AdvancedCannonClearsItsAreaAutomaticallyFromThePlantSurplus()
        {
            var g=Fixture();var f=Battery(g,MachineKind.AdvancedThermalCannon);var v=g.state.volume;var target=Block(v);double before=Mass(v);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/area",value=f.cannon.id,position=new Vector3(0,0,95),radius=3}),"Area must be inside the cannon range");
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/area",value=f.cannon.id,position=new Vector3(target.x,0,target.z),radius=3}));
            for(int i=0;i<50;i++)g.Tick(.1f);Assert.AreEqual(0,g.Player(0).meltedVolume,"Manual mode waits for an operator");
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/cannonMode",value=f.cannon.id}));Assert.IsTrue(f.cannon.autoMode);
            float lowest=f.plant.energy;for(int i=0;i<3000&&!f.cannon.taskComplete;i++){g.Tick(.1f);lowest=Mathf.Min(lowest,f.plant.energy);}
            Assert.Greater(g.Player(0).meltedVolume,0,f.cannon.message);Assert.Less(Mass(v),before*.5,f.cannon.message);
            Assert.GreaterOrEqual(lowest,1-.0001f,"Automatic fire keeps a quarter of the plant storage for extraction");
            Assert.AreEqual(0,f.plant.stock,1e-6);Assert.AreEqual(0,g.state.automation.extractedIce);
        }
        [Test] public void EnergyPrioritiesDecideWhoRunsWhenThePlantIsLow()
        {
            var g=Fixture();var f=Battery(g,MachineKind.AdvancedThermalCannon);var v=g.state.volume;var target=Block(v);
            g.Apply(0,new Command{kind="auto/area",value=f.cannon.id,position=new Vector3(target.x,0,target.z),radius=3});g.Apply(0,new Command{kind="auto/cannonMode",value=f.cannon.id});
            Assert.AreEqual(3,f.cannon.EffectivePriority,"Automatic cannons default to low priority");f.plant.energy=1.5f;
            for(int i=0;i<30;i++)g.Tick(.1f);Assert.AreEqual(0,g.Player(0).meltedVolume,"Low priority keeps half of the plant for others");StringAssert.Contains("prioridades maiores",f.cannon.message);
            Assert.IsTrue(g.Apply(0,new Command{kind="auto/priority",value=f.cannon.id,target=1}));Assert.AreEqual(1,f.cannon.EffectivePriority);
            for(int i=0;i<30;i++)g.Tick(.1f);Assert.Greater(g.Player(0).meltedVolume,0,"High priority fires: "+f.cannon.message);
            Assert.IsFalse(g.Apply(0,new Command{kind="auto/priority",value=f.cannon.id,target=7}));Assert.IsFalse(g.Apply(0,new Command{kind="auto/priority",value=f.plant.id,target=1}),"Plants produce, they have no priority");
            var copy=JsonUtility.FromJson<ExpeditionState>(JsonUtility.ToJson(g.state));Assert.AreEqual(1,copy.automation.Find(f.cannon.id).priority);
        }
        [Test] public void CannonStateSurvivesSaveAndRejectsBadAim()
        {
            var g=Fixture();var f=Battery(g,MachineKind.AdvancedThermalCannon);g.Apply(0,new Command{kind="auto/cannonMode",value=f.cannon.id});f.cannon.aimYaw=123;f.cannon.aimPitch=20;
            var copy=JsonUtility.FromJson<ExpeditionState>(JsonUtility.ToJson(g.state));var c=copy.automation.Find(f.cannon.id);Assert.IsTrue(c.autoMode);Assert.AreEqual(123,c.aimYaw,1e-4);copy.automation.Validate();
            c.aimPitch=float.NaN;Assert.Throws<System.IO.InvalidDataException>(()=>copy.automation.Validate());
        }
    }
}
