using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class CannonTests
    {
        static Expedition Fixture()
        {
            var game = new Expedition();
            game.state.volume = new VolumeWorld(null, true);
            game.state.secondRegion = true;
            game.AddPlayer(0);
            game.AddPlayer(1);
            return game;
        }

        static MachineState Add(Expedition game, MachineKind kind, Vector3 position)
        {
            var state = game.Automation.State;
            var machine = new MachineState { id = state.nextId++, kind = kind, packed = false, position = position };
            machine.battery = game.Automation.Spec(machine).battery;
            state.machines.Add(machine);
            return machine;
        }

        [Test]
        public void ManualCannonFollowsOperatorAimAndPaysWithoutProducingIce()
        {
            var game = Fixture();
            var car = Add(game, MachineKind.AdvancedThermalCannon, new Vector3(0, .16f, 10));
            var volume = game.state.volume;
            for (int z = 104; z <= 107; z++)
            for (int x = 94; x <= 97; x++)
            for (int y = 0; y < 4; y++)
                volume.Set(VolumeWorld.Id(x, y, z), new FrozenMass(.5f, .5f), false);
            var target = VolumeWorld.Center(VolumeWorld.Id(95, 3, 105));
            var driver = game.Player(1);
            driver.position = car.position + new Vector3(0, 1, -1.5f);
            Assert.IsFalse(game.Apply(1, new Command { kind = "auto/aim", value = car.id, heat = true }));
            Assert.IsTrue(game.Apply(1, new Command { kind = "auto/operate", value = car.id }));
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/operate", value = car.id }));
            for (int i = 0; i < 150 && driver.meltedVolume < .05; i++)
            {
                var d = target - AutomationEngine.Pivot(car);
                Assert.IsTrue(game.Apply(1, new Command { kind = "auto/aim", value = car.id, heat = true,
                    yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg,
                    pitch = Mathf.Atan2(d.y, AutomationEngine.FlatDistance(target, AutomationEngine.Pivot(car))) * Mathf.Rad2Deg }));
                game.Automation.Tick(.1f);
            }
            Assert.That(driver.meltedVolume, Is.GreaterThanOrEqualTo(.05), car.message);
            Assert.That(game.Automation.State.extractedIce, Is.Zero);
            Assert.That(car.battery, Is.LessThan(game.Automation.Spec(car).battery));
        }

        [Test]
        public void DockPriorityControlsChargingFromThePlantReserve()
        {
            var game = Fixture();
            var plant = Add(game, MachineKind.Plant, new Vector3(-8, .16f, 10));
            plant.energy = 1.5f;
            plant.seedGranted = true;
            var dock = Add(game, MachineKind.VehicleDock, new Vector3(0, .16f, 10));
            dock.plant = plant.id;
            var car = Add(game, MachineKind.AdvancedThermalCannon, AutomationEngine.ThermalVehicleBerth(dock));
            car.battery = 1;
            car.docked = true;
            car.chargeStation = dock.id;
            car.vehicleVersion = 1;
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/priority", value = dock.id, target = 3 }));
            game.Automation.Tick(1);
            Assert.That(car.battery, Is.EqualTo(1));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/priority", value = dock.id, target = 1 }));
            game.Automation.Tick(1);
            Assert.That(car.battery, Is.GreaterThan(1));
        }

        [Test]
        public void CannonStateSurvivesSerializationAndRejectsBadAim()
        {
            var game = Fixture();
            var car = Add(game, MachineKind.AdvancedThermalCannon, new Vector3(0, .16f, 10));
            car.aimYaw = 123;
            car.aimPitch = 20;
            var copy = JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(game.Automation.State));
            var restored = copy.Find(car.id);
            Assert.IsTrue(restored.IsManualVehicle);
            Assert.That(restored.aimYaw, Is.EqualTo(123));
            copy.Validate();
            restored.aimPitch = float.NaN;
            Assert.Throws<InvalidDataException>(() => copy.Validate());
        }
    }
}
