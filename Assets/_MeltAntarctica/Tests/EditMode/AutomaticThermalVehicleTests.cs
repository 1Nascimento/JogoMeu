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

        static MachineState BuyPiloted(Expedition game)
        {
            var car = Buy(game, MachineKind.AdvancedThermalCannon);
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/buy", value = (int)MachineKind.AutomaticThermalVehicle }));
            Assert.IsTrue(car.HasAutopilot);
            return car;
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
            var car = BuyPiloted(game);
            var start = Rock(.5f, 7.5f);
            Place(game, car, start);
            for (int x = 95; x <= 97; x++)
            for (int z = 100; z <= 102; z++)
            for (int y = 0; y < 9; y++)
                volume.Set(VolumeWorld.Id(x, y, z), new FrozenMass(y == 8 ? 0 : 1, y == 8 ? 1 : 0), false);
            int baseCell = VolumeWorld.Id(96, 0, 101);
            int peak = VolumeWorld.Id(96, 8, 101);
            Mark(game, car, Rock(.5f, 23.5f), 4);

            for (int i = 0; i < 200 && volume.Get(peak).Total >= .999f; i++) game.Automation.Tick(.1f);
            Assert.That(volume.Get(peak).Total, Is.LessThan(.999f), car.message);
            Assert.That(volume.Get(baseCell).Total, Is.EqualTo(1), "The base must remain intact during the first layer.");
            for (int i = 0; i < 1400 && !car.taskComplete; i++)
            {
                game.Automation.Tick(.1f);
                Assert.That(car.position.y, Is.EqualTo(IceLandscape.Bedrock(car.position.x, car.position.z)).Within(.3f));
            }
            Assert.IsTrue(car.taskComplete,
                $"{car.message}. Remaining {car.taskRemaining:F3} m³, car {car.position}, target {car.target}, pitch {car.aimPitch:F1}°.");
            Assert.That(game.Player(0).meltedVolume, Is.GreaterThan(40));
            Assert.That(game.Automation.State.extractedIce, Is.Zero);
            Assert.That(car.battery, Is.LessThan(game.Automation.Spec(car).battery * .5f));
            game.Automation.State.Validate();
        }

        [Test]
        public void TheAutopilotIsAnUpgradeForACarThatHasNone()
        {
            var game = CreateExpedition();
            var pilot = new Command { kind = "auto/buy", value = (int)MachineKind.AutomaticThermalVehicle };
            game.InfiniteMoney = false;
            var rules = game.Automation.State.rules;
            int carPrice = rules.specs[(int)MachineKind.AdvancedThermalCannon].price, pilotPrice = rules.specs[(int)MachineKind.AutomaticThermalVehicle].price;
            game.Player(0).money = carPrice + pilotPrice * 2;
            Assert.IsFalse(game.Apply(0, pilot), "There is no car to install it on.");
            var car = Buy(game, MachineKind.AdvancedThermalCannon);
            Assert.IsFalse(car.UsesArea);
            Assert.IsTrue(game.Apply(0, pilot));
            Assert.IsTrue(car.HasAutopilot && car.SelfDriving && car.UsesArea);
            Assert.That(game.Automation.State.machines.Count, Is.EqualTo(1), "The autopilot is not a machine.");
            Assert.That(game.Player(0).money, Is.EqualTo(pilotPrice));
            Assert.IsFalse(game.Apply(0, pilot), "The only car already has it.");
            Assert.That(game.Player(0).money, Is.EqualTo(pilotPrice));
            game.Automation.State.Validate();
        }

        [Test]
        public void ADriverTakesOverAndThePilotResumesWhenTheyLeave()
        {
            var game = CreateExpedition();
            var car = BuyPiloted(game);
            Place(game, car, Rock(.5f, 7.5f));
            for (int x = 88; x <= 104; x++)
            for (int z = 98; z <= 114; z++)
            for (int y = 0; y < 10; y++)
                game.state.volume.Set(VolumeWorld.Id(x, y, z), new FrozenMass(1, 0), false);
            Mark(game, car, Rock(.5f, 28.5f), 8);
            for (int i = 0; i < 80; i++) game.Automation.Tick(.1f);
            double piloted = game.Player(0).meltedVolume;
            Assert.That(piloted, Is.GreaterThan(1), car.message);

            game.Player(0).position = car.position + Vector3.up;
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/operate", value = car.id }));
            Assert.IsFalse(car.SelfDriving);
            double boarded = game.Player(0).meltedVolume;
            for (int i = 0; i < 50; i++) game.Automation.Tick(.1f);
            Assert.That(game.Player(0).meltedVolume, Is.EqualTo(boarded), "Only the driver fires while on board.");
            var from = car.position;
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(game.Apply(0, new Command { kind = "auto/drive", value = car.id, position = new Vector3(0, 0, -1) }));
                game.Automation.Tick(.1f);
            }
            Assert.That(car.position.z, Is.LessThan(from.z - .5f), "The driver has the wheel.");
            for (int i = 0; i < 40; i++) game.Automation.Tick(.1f);
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/operate", value = car.id }), car.message);
            Assert.IsTrue(car.SelfDriving && car.hasArea);
            for (int i = 0; i < 100; i++) game.Automation.Tick(.1f);
            Assert.That(game.Player(0).meltedVolume, Is.GreaterThan(boarded + 1), car.message);

            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/pilot", value = car.id }));
            double off = game.Player(0).meltedVolume;
            for (int i = 0; i < 50; i++) game.Automation.Tick(.1f);
            Assert.That(game.Player(0).meltedVolume, Is.EqualTo(off), "A switched-off pilot leaves the car parked.");
        }

        [Test]
        public void ThePilotWorksFromSnowAndFinishesEvenTheFilmOnTheRock()
        {
            var game = CreateExpedition();
            game.state.volume = new VolumeWorld();
            game.DemoUnlimitedEquipment = true;
            var car = BuyPiloted(game);
            car.packed = false;
            car.position = new Vector3(0, game.state.volume.SurfaceHeight(0, 30), 30);
            Mark(game, car, new Vector3(0, 0, 54), 14);
            float seconds = 0;
            for (; seconds < 120 && !car.taskComplete; seconds += .1f) game.Tick(.1f);
            Assert.IsTrue(car.taskComplete, car.message + " left=" + car.taskRemaining + " of " + car.taskInitial);
            Assert.That((game.state.volume.removedByRegion[0] + game.state.volume.removedByRegion[1]) / seconds, Is.GreaterThan(20), car.message);
        }

        [Test]
        public void AnOldAutomaticCarBecomesACarWithItsPilotInstalled()
        {
            var game = CreateExpedition();
            var state = game.Automation.State;
            state.rules.balanceVersion = 2;
            state.rules.specs[(int)MachineKind.AdvancedThermalCannon].title = "Canhão térmico veicular avançado";
            state.machines.Add(new MachineState { id = state.nextId++, kind = MachineKind.AutomaticThermalVehicle, packed = false, vehicleVersion = 1,
                position = Rock(0, 10), area = Rock(0, 25), areaRadius = 6, hasArea = true, autoMode = true, battery = 10 });
            var copy = JsonUtility.FromJson<AutomationState>(JsonUtility.ToJson(state));
            Assert.That(copy.RetireDiscontinued(game.state.players), Is.Zero);
            copy.Validate();
            var car = copy.machines[0];
            Assert.IsTrue(car.IsCar && car.SelfDriving && car.hasArea);
            Assert.That(car.battery, Is.EqualTo(10));
            Assert.That(copy.rules.specs[(int)MachineKind.AdvancedThermalCannon].title, Is.EqualTo("Carro térmico"));
        }

        [Test]
        public void FindsAnotherFiringPositionWhenAnObstacleBlocksTheApproach()
        {
            var game = CreateExpedition();
            var car = BuyPiloted(game);
            Place(game, car, Rock(.5f, 6.5f));
            for (int y = 0; y < 5; y++)
                game.state.volume.Set(VolumeWorld.Id(96, y, 102), new FrozenMass(1, 0), false);
            Mark(game, car, Rock(.5f, 24.5f), 3);

            // Model a 6 m wide wall on both the heat ray and the authority's vehicle sweep.
            const float wallZ = 15;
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
            var car = BuyPiloted(game);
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
            var car = BuyPiloted(game);
            Place(game, car, Rock(.5f, 7.5f));
            Mark(game, car, VolumeWorld.Center(residual), 1);
            for (int i = 0; i < 300 && !car.taskComplete; i++) game.Automation.Tick(.1f);
            Assert.That(car.taskComplete, Is.True, car.message);
            Assert.That(volume.Get(residual).Total, Is.Zero);
        }

        [Test]
        public void RetiresTheBasicCarOnceAndKeepsTheThermalCar()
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
            Place(game, manual, Rock(0, 6));
            Assert.IsTrue(game.Apply(0, new Command { kind = "auto/operate", value = manual.id }));
            Assert.IsFalse(game.Apply(0, new Command { kind = "auto/area", value = manual.id, position = Rock(0, 15), radius = 4 }));
        }
    }
}
