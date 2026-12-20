using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        int liveThermalVehicle;

        IEnumerator ThermalVehicleLiveGuard()
        {
            var sequence = ThermalVehicleLiveScenario();
            while (true)
            {
                bool more;
                try { more = sequence.MoveNext(); }
                catch (Exception e) { exoTestStatus = "TESTE INTERROMPIDO\n" + e.Message; Debug.LogException(e); yield break; }
                if (!more) yield break;
                yield return sequence.Current;
            }
        }

        IEnumerator ThermalVehicleLiveScenario()
        {
            yield return null;
            Screen.SetResolution(800, 450, FullScreenMode.Windowed);
            smoke = true;
            smokeEnd = float.MaxValue;
            StopGame();
            exoLiveRunning = true;
            automationDiagnostic = true;

            var game = new Expedition();
            game.state.secondRegion = true;
            game.state.volume = new VolumeWorld(null, true);
            var worker = game.AddPlayer(0);
            var state = game.Automation.State;
            var manual = AddCar(MachineKind.AdvancedThermalCannon, -14, 9);
            var automatic = AddCar(MachineKind.AutomaticThermalVehicle, .5f, 7.5f);
            for (int z = 100; z <= 103; z++)
            for (int x = 94; x <= 98; x++)
            for (int y = 0; y < 6; y++)
                game.state.volume.Set(VolumeWorld.Id(x, y, z), new FrozenMass(y < 5 ? 1 : 0, y == 5 ? 1 : 0), false);
            worker.position = manual.position + new Vector3(3, 1, 0);
            RunFixture(game);
            panel = "";
            Lock(false);
            yield return null;
            world.landscape.Sync(game.state, true);
            world.automation.Sync(game.state);
            Physics.SyncTransforms();
            view.transform.SetParent(null, true);
            toolRoot.gameObject.SetActive(false);

            liveThermalVehicle = manual.id;
            if (!game.Apply(0, new Command { kind = "auto/operate", value = manual.id }) ||
                !game.Apply(0, new Command { kind = "auto/operate", value = manual.id }))
                throw new Exception("Cabine manual indisponível");
            exoTestStatus = "CARRO TÉRMICO AVANÇADO\nA versão manual continua disponível.";
            float until = Time.time + 4;
            while (Time.time < until) { Follow(manual); yield return null; }

            if (!game.Apply(0, new Command { kind = "auto/area", value = automatic.id, position = new Vector3(.5f, .16f, 23.5f), radius = 4 }))
                throw new Exception("Área automática recusada");
            liveThermalVehicle = automatic.id;
            exoTestStatus = "CARRO TÉRMICO AUTOMÁTICO\nAvanço em rocha firme e degelo por camadas.";
            until = Time.time + 55;
            while (!automatic.taskComplete && Time.time < until)
            {
                Follow(automatic);
                yield return null;
            }
            if (!automatic.taskComplete) throw new Exception(automatic.message);
            var wire = JsonUtility.FromJson<NetSnapshot>(JsonUtility.ToJson(NetSnapshot.From(game.state))).Apply(null);
            if (!wire.automation.Find(automatic.id).taskComplete) throw new Exception("O snapshot perdeu a tarefa concluída");
            string folder = Path.Combine(Application.dataPath, "../../TestResults/ThermalVehicles");
            Directory.CreateDirectory(folder);
            SaveStore.Write(Path.Combine(folder, "roundtrip.json"), game.state);
            exoTestStatus = "TESTE CONCLUÍDO\nCarro manual disponível e área automática concluída.";
            Debug.Log("THERMAL_VEHICLES_LIVE_PASSED melted=" + worker.meltedVolume);

            MachineState AddCar(MachineKind kind, float x, float z)
            {
                var car = new MachineState { id = state.nextId++, kind = kind, packed = false,
                    position = new Vector3(x, IceLandscape.Bedrock(x, z), z), vehicleVersion = 1 };
                car.battery = game.Automation.Spec(car).battery;
                state.machines.Add(car);
                return car;
            }

            void Follow(MachineState car)
            {
                view.transform.position = car.position + new Vector3(9, 8, -14);
                view.transform.LookAt(car.position + Vector3.up * 2 + Vector3.forward * 5);
            }
        }
    }
}
