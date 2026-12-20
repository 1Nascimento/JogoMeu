using System;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public sealed class AutomaticThermalVehicleTests
    {
        static Expedition CreateExpedition()
        {
            var game = new Expedition();
            game.state.volume = new VolumeWorld(null, true);
            game.state.secondRegion = true;
            game.InfiniteMoney = true;
            game.AddPlayer(0).position = CentralLayout.Position(CentralStation.Shop);
            return game;
        }

        static Vector3 Rock(float x, float z) => new Vector3(x, IceLandscape.Bedrock(x, z), z);

        static MachineState Buy(Expedition game, MachineKind kind)
        {
            game.Player(0).position = CentralLayout.Position(CentralStation.Shop);
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/buy", value = (int)kind }));
            return game.Automation.State.machines[game.Automation.State.machines.Count - 1];
        }

        static void Place(Expedition game, MachineState m, Vector3 position)
        {
            game.Player(0).position = position + Vector3.up;
            Assert.That(game.Automation.CanPlace(m, position, 0, 0, 0, out string reason), Is.True, reason);
            Assert.That(game.Apply(0, new Command { kind = "auto/place", value = m.id, position = position }), Is.True);
        }

        static void Mark(Expedition game, MachineState m, Vector3 centre, float radius)
        {
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/area", value = m.id, position = centre, radius = radius }));
        }

        [Test]
        public void ClearsTheTopBeforeTheBaseAndFinishesTheArea()
        {
            var game = CreateExpedition();
            var volume = game.state.volume;
            var car = Buy(game, MachineKind.AutomaticThermalVehicle);
            var start = Rock(.5f, 7.5f);
            Place(game, car, start);
            for (int x = 95; x <= 97; x++)
            for (int z = 100; z <= 102; z++)
            for (int y = 0; y < 5; y++)
                volume.Set(VolumeWorld.Id(x, y, z), new FrozenMass(y == 4 ? 0 : 1, y == 4 ? 1 : 0), false);
            int baseCell = VolumeWorld.Id(96, 0, 101);
            int peak = VolumeWorld.Id(96, 4, 101);
            Mark(game, car, Rock(.5f, 23.5f), 4);

            for (int i = 0; i < 200 && volume.Get(peak).Total >= .999f; i++) game.Automation.Tick(.1f);
            Assert.That(volume.Get(peak).Total, Is.LessThan(.999f), car.message);
            Assert.That(volume.Get(baseCell).Total, Is.EqualTo(1), "The base must remain intact during the first layer.");
            Assert.That(car.position.z, Is.GreaterThan(start.z + .5f), "The automatic car should advance on the cleared approach.");
            for (int i = 0; i < 1400 && !car.taskComplete; i++)
            {
                game.Automation.Tick(.1f);
                Assert.That(car.position.y, Is.EqualTo(IceLandscape.Bedrock(car.position.x, car.position.z)).Within(.001f));
                int underCar = VolumeWorld.At(car.position + Vector3.up * .1f);
                Assert.That(volume.Get(underCar).Total, Is.Zero, "The car may not cross frozen terrain.");
            }
            Assert.IsTrue(car.taskComplete,
                $"{car.message}. Remaining {car.taskRemaining:F3} m³, car {car.position}, target {car.target}, pitch {car.aimPitch:F1}°.");
            Assert.That(game.Player(0).meltedVolume, Is.GreaterThan(40));
            Assert.That(game.Automation.State.extractedIce, Is.Zero);
            Assert.That(car.battery, Is.LessThan(game.Automation.Spec(car).battery * .5f));
            game.Automation.State.Validate();
        }

        [Test]
        public void TheAutomaticCarRejectsFrozenFootprintsAndManualControls()
        {
            var game = CreateExpedition();
            var car = Buy(game, MachineKind.AutomaticThermalVehicle);
            var position = Rock(.5f, 6.5f);
            int corner = VolumeWorld.At(position + new Vector3(1.5f, 0, 3));
            game.state.volume.Set(corner, new FrozenMass(1, 0), false);
            Assert.IsFalse(game.Automation.CanPlace(car, position, 0, 0, 0, out _));
            game.state.volume.Set(corner, default, false);
            Place(game, car, position);
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/operate", value = car.id }));
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/aim", value = car.id, heat = true }));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/taskCancel", value = car.id }));
            Assert.IsFalse(car.hasArea);
        }

        [Test]
        public void FindsAnotherFiringPositionWhenAnObstacleBlocksTheApproach()
        {
            var game = CreateExpedition();
            var car = Buy(game, MachineKind.AutomaticThermalVehicle);
            Place(game, car, Rock(.5f, 6.5f));
            for (int y = 0; y < 5; y++)
                game.state.volume.Set(VolumeWorld.Id(96, y, 102), new FrozenMass(1, 0), false);
            Mark(game, car, Rock(.5f, 24.5f), 3);

            // Model a 6 m wide wall on both the heat ray and the authority's vehicle sweep.
            const float wallZ = 12;
            game.HeatObstacle = (origin, direction, range) =>
            {
                if (Mathf.Abs(direction.z) < .001f) return range + 1;
                float distance = (wallZ - origin.z) / direction.z;
                return distance > 0 && distance < range && Mathf.Abs(origin.x + distance * direction.x) < 3
                    ? distance : range + 1;
            };
            game.Automation.vehicleClear = (from, to, radius, id) =>
            {
                if ((from.z - wallZ) * (to.z - wallZ) > 0 || Mathf.Abs(to.z - from.z) < .001f) return true;
                float x = Mathf.Lerp(from.x, to.x, (wallZ - from.z) / (to.z - from.z));
                return Mathf.Abs(x) >= 3 + radius;
            };
            float maxLateral = 0, lateralBeforeFirstHeat = -1;
            for (int i = 0; i < 1500 && !car.taskComplete; i++)
            {
                game.Automation.Tick(.1f);
                maxLateral = Mathf.Max(maxLateral, Mathf.Abs(car.position.x - .5f));
                if (lateralBeforeFirstHeat < 0 && game.Player(0).meltedVolume > 0) lateralBeforeFirstHeat = maxLateral;
            }
            Assert.That(car.taskComplete, Is.True, car.message);
            Assert.That(lateralBeforeFirstHeat, Is.GreaterThan(2), "An unobstructed stand requires a detour.");
        }

        [Test]
        public void ReturnsToItsLinkedStationBeforeRunningOutOfEnergy()
        {
            var game = CreateExpedition();
            var car = Buy(game, MachineKind.AutomaticThermalVehicle);
            Place(game, car, Rock(.5f, 9.5f));
            var plant = Buy(game, MachineKind.AdvancedPlant);
            Place(game, plant, Rock(16, 4));
            plant.energy = 12;
            var dock = Buy(game, MachineKind.VehicleDock);
            Place(game, dock, Rock(.5f, -3.5f));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/power", value = dock.id, target = plant.id }));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/vehicleLink", value = car.id, target = dock.id }));
            game.state.volume.Set(VolumeWorld.Id(96, 2, 102), new FrozenMass(1, 0), false);
            Mark(game, car, Rock(.5f, 24.5f), 3);
            car.vehicleVersion = 1;
            car.battery = 2;
            for (int i = 0; i < 450 && !car.docked; i++) game.Automation.Tick(.1f);
            Assert.That(car.docked, Is.True, car.message);
            Assert.That(car.position, Is.EqualTo(AutomationEngine.ThermalVehicleBerth(dock)));
            float beforeCharging = car.battery;
            game.Automation.Tick(1);
            Assert.That(car.battery, Is.GreaterThan(beforeCharging));
        }

        [Test]
        public void ClearsAnExposedNaturalCapBelowTheTraceThreshold()
        {
            var game = CreateExpedition();
            var volume = game.state.volume = new VolumeWorld();
            int residual = -1;
            for (int z = 74; z <= 108; z++)
            for (int x = 89; x <= 103; x++)
            for (int y = 0; y < VolumeWorld.NY; y++)
            {
                int id = VolumeWorld.Id(x, y, z);
                var mass = volume.Initial(id);
                if (mass.Total <= 0) continue;
                if (residual < 0 && z >= 100 && x >= 94 && x <= 98 && volume.NodeDensity(id, mass) < .5f)
                    residual = id;
                else volume.Set(id, default, false);
            }
            Assert.That(residual, Is.GreaterThanOrEqualTo(0), "The natural fixture needs a thin cap.");
            var car = Buy(game, MachineKind.AutomaticThermalVehicle);
            Place(game, car, Rock(.5f, 7.5f));
            Mark(game, car, VolumeWorld.Center(residual), 1);
            for (int i = 0; i < 300 && !car.taskComplete; i++) game.Automation.Tick(.1f);
            Assert.That(car.taskComplete, Is.True, car.message);
            Assert.That(volume.Get(residual).Total, Is.Zero);
        }

        [Test]
        public void RetiresTheBasicCarOnceAndKeepsTheManualAdvancedCar()
        {
            var game = CreateExpedition();
            var manual = Buy(game, MachineKind.AdvancedThermalCannon);
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/buy", value = (int)MachineKind.ThermalCannon }));
            var state = game.Automation.State;
            state.machines.Add(new MachineState { id = state.nextId++, kind = MachineKind.ThermalCannon });
            Array.Resize(ref state.rules.specs, 22);
            int price = state.rules.specs[(int)MachineKind.ThermalCannon].price;
            Assert.That(state.RetireDiscontinued(game.state.players), Is.EqualTo(1));
            Assert.That(state.RetireDiscontinued(game.state.players), Is.Zero);
            Assert.That(game.Player(0).money, Is.EqualTo(price));
            Assert.That(state.machines, Is.EqualTo(new[] { manual }));
            state.Validate();
            Assert.That(state.rules.specs[(int)MachineKind.AutomaticThermalVehicle].workPower,
                Is.EqualTo(state.rules.specs[(int)MachineKind.AdvancedThermalCannon].workPower));
            Place(game, manual, Rock(0, 6));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/operate", value = manual.id }));
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/area", value = manual.id, position = Rock(0, 15), radius = 4 }));
        }
    }
}
