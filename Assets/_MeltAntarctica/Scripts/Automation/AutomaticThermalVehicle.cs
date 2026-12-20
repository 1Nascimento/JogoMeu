using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        // The advanced hull is 3.5 by 7.6 m. This radius also covers its corners during a turn.
        const float AutomaticFootprint = 4.25f;
        const float AutomaticBurst = .18f;
        internal const float AutomaticMinPitch = -60;
        static readonly float[] FiringDistances = { 9, 16, 26, 40 };

        sealed class VehiclePlan
        {
            public readonly List<Vector3> peaks = new List<Vector3>();
            public List<Vector3> path;
            public int step, column, layer = -1, alternative;
            public float nextSurvey, nextAdvance, nextBurst, nextDockRoute;
            public bool surveying, routePending, returning, hasTarget;
            public Vector3 routeGoal, target, failedTarget;
            public float avoidUntil;
            public Func<Vector3, bool> mask;
        }

        readonly Dictionary<int, VehiclePlan> automaticVehicles = new Dictionary<int, VehiclePlan>();
        readonly RobotNavigation vehicleNavigation = new RobotNavigation();
        readonly Dictionary<int, int> frozenColumnTops = new Dictionary<int, int>();
        VolumeWorld surveyedTerrain;
        int vehicleSurveyFrame = -1, vehicleSurveyBudget;

        void BindVehicleSurvey()
        {
            if (ReferenceEquals(surveyedTerrain, game.state.volume)) return;
            if (surveyedTerrain != null) surveyedTerrain.Changed -= InvalidateVehicleColumn;
            surveyedTerrain = game.state.volume;
            surveyedTerrain.Changed += InvalidateVehicleColumn;
            frozenColumnTops.Clear();
            automaticVehicles.Clear();
            vehicleNavigation.ground = AutomaticGround;
            vehicleNavigation.clear = ClearAutomaticVehicle;
        }

        void InvalidateVehicleColumn(int id)
        {
            var cell = VolumeWorld.Grid(id);
            frozenColumnTops.Remove(cell.z * VolumeWorld.NX + cell.x);
        }

        int FrozenTop(int x, int z)
        {
            int key = z * VolumeWorld.NX + x;
            if (frozenColumnTops.TryGetValue(key, out int top)) return top;
            for (top = VolumeWorld.NY - 1; top >= 0; top--)
                if (surveyedTerrain.Get(x, top, z).Total > .000001f) break;
            frozenColumnTops[key] = top;
            return top;
        }

        bool AutomaticGround(Vector3 requested, out Vector3 point, out bool firm)
        {
            BindVehicleSurvey();
            point = requested;
            firm = false;
            float margin = AutomaticFootprint + .71f;
            if (requested.x - margin <= IceLandscape.MinX || requested.x + margin >= IceLandscape.MaxX ||
                requested.z - margin <= IceLandscape.Front || requested.z + margin >= IceLandscape.Back ||
                !game.state.secondRegion && requested.z + margin >= IceLandscape.Border - 7) return false;

            int firstX = Mathf.FloorToInt(requested.x - margin - IceLandscape.MinX);
            int lastX = Mathf.FloorToInt(requested.x + margin - IceLandscape.MinX);
            int firstZ = Mathf.FloorToInt(requested.z - margin - IceLandscape.Front);
            int lastZ = Mathf.FloorToInt(requested.z + margin - IceLandscape.Front);
            float min = IceLandscape.Bedrock(requested.x, requested.z), max = min;
            point.y = min;
            for (int z = firstZ; z <= lastZ; z++)
            for (int x = firstX; x <= lastX; x++)
            {
                float px = IceLandscape.MinX + x + .5f, pz = IceLandscape.Front + z + .5f;
                float dx = px - requested.x, dz = pz - requested.z;
                if (dx * dx + dz * dz > margin * margin) continue;
                if (FrozenTop(x, z) >= 0 || CentralLayout.Contains(new Vector3(px, point.y + 1, pz))) return false;
                float rock = IceLandscape.Bedrock(px, pz);
                min = Mathf.Min(min, rock);
                max = Mathf.Max(max, rock);
                if (max - min > 1.05f) return false;
            }
            firm = true;
            return true;
        }

        bool ClearAutomaticVehicle(Vector3 from, Vector3 to, float radius, int id)
        {
            foreach (var m in State.machines)
            {
                if (m.id == id || m.packed || m.IsDrone || m.IsVehicleDock) continue;
                float clearance = radius + Spec(m).radius;
                if (FlatDistance(to, m.position) < clearance && FlatDistance(to, m.position) <= FlatDistance(from, m.position))
                    return false;
            }
            return vehicleClear == null || vehicleClear(from, to, radius, id);
        }

        static bool InVehicleArea(MachineState m, Vector3 point)
        {
            float dx = point.x - m.area.x, dz = point.z - m.area.z;
            return dx * dx + dz * dz <= m.areaRadius * m.areaRadius;
        }

        void SurveyVehicleArea(MachineState m, VehiclePlan plan)
        {
            if (!plan.surveying)
            {
                plan.column = 0;
                plan.layer = -1;
                plan.peaks.Clear();
                plan.surveying = true;
            }

            int x0 = Mathf.Max(0, Mathf.FloorToInt(m.area.x - m.areaRadius - IceLandscape.MinX));
            int x1 = Mathf.Min(VolumeWorld.NX - 1, Mathf.FloorToInt(m.area.x + m.areaRadius - IceLandscape.MinX));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(m.area.z - m.areaRadius - IceLandscape.Front));
            int z1 = Mathf.Min(VolumeWorld.NZ - 1, Mathf.FloorToInt(m.area.z + m.areaRadius - IceLandscape.Front));
            int width = x1 - x0 + 1, count = width * (z1 - z0 + 1);
            if (navigation.incremental && vehicleSurveyFrame != Time.frameCount)
            {
                vehicleSurveyBudget = 256;
                vehicleSurveyFrame = Time.frameCount;
            }
            int chunk = navigation.incremental ? Mathf.Min(96, vehicleSurveyBudget) : count;
            int stop = Mathf.Min(count, plan.column + chunk);
            if (navigation.incremental) vehicleSurveyBudget -= stop - plan.column;
            for (; plan.column < stop; plan.column++)
            {
                int x = x0 + plan.column % width, z = z0 + plan.column / width;
                var point = VolumeWorld.Center(VolumeWorld.Id(x, 0, z));
                if (!InVehicleArea(m, point)) continue;
                int top = FrozenTop(x, z);
                if (top < 0 || top < plan.layer) continue;
                // The volumetric density is sampled at cell centres. Aim there and
                // reselect the cap whenever its highest cell disappears.
                AddPeak(plan, VolumeWorld.Center(VolumeWorld.Id(x, top, z)), top);
            }
            if (plan.column < count) return;

            foreach (var fragment in surveyedTerrain.fragments)
            foreach (var cell in fragment.cells)
            {
                var point = fragment.ToWorld(VolumeWorld.Center(cell.Key));
                if (point.y >= 0 && InVehicleArea(m, point)) AddPeak(plan, point, Mathf.FloorToInt(point.y));
            }
            plan.peaks.Sort((a, b) => (a - m.position).sqrMagnitude.CompareTo((b - m.position).sqrMagnitude));
            plan.surveying = false;
            plan.alternative = 0;
        }

        static void AddPeak(VehiclePlan plan, Vector3 point, int layer)
        {
            if (layer < plan.layer) return;
            if (layer > plan.layer)
            {
                plan.layer = layer;
                plan.peaks.Clear();
            }
            plan.peaks.Add(point);
        }

        bool CanAimFrom(MachineState m, Vector3 stand, Vector3 point)
        {
            var pivot = stand + Pivot(m) - m.position;
            var delta = point - pivot;
            float length = delta.magnitude, pitch = Mathf.Atan2(delta.y, FlatDistance(point, pivot)) * Mathf.Rad2Deg;
            if (length < 3 || length > Spec(m).range - .5f || pitch < AutomaticMinPitch || pitch > CannonMaxPitch) return false;
            var direction = delta / length;
            for (float d = 2.2f; d < length - 1.15f; d += .65f)
            {
                var sample = pivot + direction * d;
                if (sample.y < IceLandscape.Bedrock(sample.x, sample.z) || surveyedTerrain.NodeDensity(VolumeWorld.At(sample)) >= .5f)
                    return false;
            }
            return game.HeatObstacle == null || game.HeatObstacle(pivot + direction * 2.2f, direction, length - 2.2f) >= length - 2.48f;
        }

        bool ChooseVehicleTarget(MachineState m, VehiclePlan plan)
        {
            int probes = 0;
            foreach (var peak in plan.peaks)
            {
                if (clock < plan.avoidUntil && (peak - plan.failedTarget).sqrMagnitude < .5f) continue;
                if (CanAimFrom(m, m.position, peak))
                {
                    plan.target = peak;
                    return true;
                }
                if (++probes >= 12) break;
            }
            return false;
        }

        bool VehicleHeatMask(MachineState m, VehiclePlan plan, Vector3 point)
        {
            if (point.y < plan.layer || !InVehicleArea(m, point)) return false;
            int id = VolumeWorld.At(point);
            if (id < 0) return false;
            var cell = VolumeWorld.Grid(id);
            // Heat is enabled only in the highest surveyed layer and on each exposed column cap.
            return cell.y >= FrozenTop(cell.x, cell.z);
        }

        void AutomaticVehicle(MachineState m, float dt)
        {
            BindVehicleSurvey();
            var spec = Spec(m);
            if (m.vehicleVersion == 0)
            {
                m.vehicleVersion = 1;
                m.battery = Mathf.Max(m.battery, spec.battery * .5f);
            }
            m.autoMode = true;
            m.operatorSlot = 0;
            m.airborne = false;
            m.driveVelocity = Vector3.zero;
            m.consumedKW = m.generatedKW = m.yawVelocity = m.steering = 0;
            if (game.UnlimitedEquipmentEnergy) m.battery = spec.battery;
            if (!m.on) { Status(m, MachineMode.Idle, "Pausado"); return; }
            if (!automaticVehicles.TryGetValue(m.id, out var plan))
            {
                plan = new VehiclePlan();
                plan.mask = point => VehicleHeatMask(m, plan, point);
                automaticVehicles.Add(m.id, plan);
            }

            var dock = State.Find(m.chargeStation);
            bool hasDock = dock != null && dock.IsVehicleDock && !dock.packed && dock.on;
            if (m.docked)
            {
                if (!m.hasArea || m.taskComplete || m.battery < spec.battery * .95f) return;
                m.docked = false;
                plan.returning = false;
                plan.path = null;
            }
            if (m.battery <= .00001f) { Status(m, MachineMode.NoEnergy, "Bateria vazia · recolha e posicione perto de uma estação"); return; }
            if (!m.hasArea || m.taskComplete)
            {
                Status(m, MachineMode.Idle, m.taskComplete ? "Área concluída" : "Marque a área pelo mapa de automação");
                return;
            }
            vehicleNavigation.incremental = navigation.incremental;
            if (hasDock && (plan.returning || m.battery < spec.battery * .12f))
            {
                ReturnAutomaticVehicle(m, plan, dock, dt);
                return;
            }
            if (!hasDock && m.battery < spec.battery * .12f)
            {
                Status(m, MachineMode.NoEnergy, "Bateria baixa · associe uma estação de recarga ativa");
                return;
            }
            if (plan.returning)
            {
                plan.returning = plan.routePending = false;
                plan.path = null;
            }
            if (!AutomaticGround(m.position, out _, out _))
            {
                Status(m, MachineMode.Blocked, "Aguardando solo firme em toda a área do veículo");
                return;
            }
            if (FollowVehicleRoute(m, plan, dt)) return;

            if (!plan.hasTarget)
            {
                if (clock < plan.nextSurvey) { Status(m, MachineMode.Waiting, "Procurando face superior acessível"); return; }
                if (plan.surveying || plan.peaks.Count == 0)
                {
                    SurveyVehicleArea(m, plan);
                    if (plan.surveying || plan.peaks.Count == 0)
                    {
                        if (!plan.surveying) plan.nextSurvey = clock + .6f;
                        Status(m, MachineMode.Waiting, "Verificando a próxima camada");
                        return;
                    }
                }
                plan.hasTarget = ChooseVehicleTarget(m, plan);
                if (!plan.hasTarget)
                {
                    FindVehicleFiringPosition(m, plan);
                    return;
                }
            }
            WorkFromFirmGround(m, plan, dt);
        }

        void WorkFromFirmGround(MachineState m, VehiclePlan plan, float dt)
        {
            var offset = plan.target - m.position;
            offset.y = 0;
            if (clock >= plan.nextAdvance && offset.magnitude > 11)
            {
                plan.nextAdvance = clock + .65f;
                var ahead = m.position + offset.normalized * 1.8f;
                var middle = (m.position + ahead) * .5f;
                if (AutomaticGround(ahead, out var floor, out _) && AutomaticGround(middle, out _, out _) &&
                    ClearAutomaticVehicle(m.position, floor, 1.75f, m.id) && CanAimFrom(m, floor, plan.target))
                {
                    plan.path = new List<Vector3> { floor };
                    plan.step = 0;
                    return;
                }
            }

            var aim = plan.target - Pivot(m);
            float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            if (pitch < AutomaticMinPitch || pitch > CannonMaxPitch) { RejectVehicleTarget(plan); return; }
            m.aimYaw = Mathf.Repeat(Mathf.MoveTowardsAngle(m.aimYaw, yaw, 65 * dt), 360);
            m.aimPitch = Mathf.MoveTowards(m.aimPitch, pitch, 45 * dt);
            if (Mathf.Abs(Mathf.DeltaAngle(m.aimYaw, yaw)) > .5f || Mathf.Abs(m.aimPitch - pitch) > .5f)
            {
                Status(m, MachineMode.Idle, "Alinhando o canhão com a camada superior");
                return;
            }
            if (clock < plan.nextBurst) return;
            plan.nextBurst = clock + AutomaticBurst;
            var origin = Muzzle(m);
            float range = Mathf.Min(Spec(m).range, Vector3.Distance(origin, plan.target) + 1.15f);
            int targetId = VolumeWorld.At(plan.target);
            float removed = FireThermalVehicle(m, game.Player(m.owner) ?? game.Player(0), AutomaticBurst, range, plan.mask, targetId);
            m.target = plan.target;
            if (removed <= 0)
            {
                RejectVehicleTarget(plan);
                Status(m, MachineMode.Waiting, "Buscando outra face da camada superior");
                return;
            }
            Status(m, MachineMode.Working, "Degelo da camada superior");
            if (targetId >= 0 && surveyedTerrain.Get(targetId).Total <= .000001f)
            {
                plan.hasTarget = false;
                plan.peaks.Clear();
                plan.avoidUntil = 0;
            }
        }

        void RejectVehicleTarget(VehiclePlan plan)
        {
            plan.failedTarget = plan.target;
            plan.avoidUntil = clock + 2;
            plan.hasTarget = false;
        }

        void FindVehicleFiringPosition(MachineState m, VehiclePlan plan)
        {
            // Probe a few stands per tick. The existing A* only sees cleared bedrock through AutomaticGround.
            int alternatives = 32 * Mathf.Min(plan.peaks.Count, 3);
            for (int probe = 0; probe < 3 && plan.alternative < alternatives; probe++)
            {
                int index = plan.alternative++;
                var target = plan.peaks[index % Mathf.Min(plan.peaks.Count, 3)];
                index /= Mathf.Min(plan.peaks.Count, 3);
                var direction = m.position - target;
                direction.y = 0;
                if (direction.sqrMagnitude < .01f) direction = Vector3.back;
                var stand = target + Quaternion.Euler(0, 45 * (index % 8), 0) * direction.normalized * FiringDistances[index / 8];
                if (FlatDistance(stand, m.position) < 1.6f || !AutomaticGround(stand, out var floor, out _) ||
                    !CanAimFrom(m, floor, target)) continue;
                plan.routeGoal = floor;
                plan.routePending = true;
                Status(m, MachineMode.Waiting, "Calculando rota pela rocha exposta");
                return;
            }
            if (plan.alternative < alternatives) return;
            plan.peaks.Clear();
            plan.nextSurvey = clock + 1.25f;
            Status(m, MachineMode.Blocked, "Sem posição acessível para o topo · aguardando abertura");
        }

        bool FollowVehicleRoute(MachineState m, VehiclePlan plan, float dt)
        {
            if (plan.routePending)
            {
                plan.path = vehicleNavigation.Find(m.position, plan.routeGoal, 1.75f, m.id);
                if (vehicleNavigation.Deferred) return true;
                plan.routePending = false;
                plan.step = 0;
                if (plan.path == null) return false;
            }
            if (plan.path == null) return false;
            while (plan.step < plan.path.Count && FlatDistance(m.position, plan.path[plan.step]) < .07f) plan.step++;
            if (plan.step == plan.path.Count) { plan.path = null; return false; }

            var direction = plan.path[plan.step] - m.position;
            direction.y = 0;
            float goalYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float change = Mathf.DeltaAngle(m.yaw, goalYaw);
            m.steering = Mathf.Clamp(change / 28, -1, 1);
            m.yaw = Mathf.Repeat(Mathf.MoveTowardsAngle(m.yaw, goalYaw, 30 * dt), 360);
            Status(m, plan.returning ? MachineMode.Returning : MachineMode.Travel, plan.returning ? "Retornando à estação" : "Avançando sobre rocha firme");
            if (Mathf.Abs(change) > 8) return true;

            var spec = Spec(m);
            float speed = Mathf.Min(2.6f, spec.speed);
            float travel = Mathf.Min(direction.magnitude, speed * dt, m.battery * 3600 * spec.speed / spec.driveKW);
            var next = m.position + direction.normalized * travel;
            if (!AutomaticGround(next, out var floor, out _) || !ClearAutomaticVehicle(m.position, floor, 1.75f, m.id))
            {
                plan.path = null;
                vehicleNavigation.Invalidate(m.id);
                plan.nextAdvance = clock + 1;
                plan.hasTarget = false;
                Status(m, MachineMode.Blocked, "Passagem bloqueada · recalculando");
                return true;
            }
            m.driveVelocity = (floor - m.position) / dt;
            m.position = floor;
            m.animation = (m.animation + travel) % 10000;
            m.wheelAngle = Mathf.Repeat(m.wheelAngle + travel / .62f * Mathf.Rad2Deg, 360);
            float used = Mathf.Min(m.battery, spec.driveKW * travel / spec.speed / 3600);
            m.battery -= used;
            m.consumedKW = used * 3600 / dt;
            State.spentEnergy += used;
            return true;
        }

        void ReturnAutomaticVehicle(MachineState m, VehiclePlan plan, MachineState dock, float dt)
        {
            if (!plan.returning)
            {
                plan.returning = true;
                plan.path = null;
                plan.routePending = false;
                plan.hasTarget = false;
                plan.peaks.Clear();
            }
            var berth = ThermalVehicleBerth(dock);
            if (!AutomaticGround(berth, out var floor, out _) || !AutomaticGround(m.position, out _, out _))
            {
                Status(m, MachineMode.Blocked, "Estação sem acesso por rocha firme");
                return;
            }
            if (State.machines.Exists(other => other.id != m.id && other.IsVehicle && other.docked && other.chargeStation == dock.id))
            {
                Status(m, MachineMode.Waiting, "Aguardando vaga na estação");
                return;
            }
            if (FlatDistance(m.position, berth) <= .15f)
            {
                m.position = berth;
                m.yaw = dock.yaw;
                m.docked = true;
                Status(m, MachineMode.Charging, "Estacionado · recarregando");
                return;
            }
            if (FollowVehicleRoute(m, plan, dt)) return;
            if (clock < plan.nextDockRoute) { Status(m, MachineMode.Waiting, "Procurando caminho livre até a estação"); return; }
            plan.nextDockRoute = clock + 1.5f;
            plan.routeGoal = floor;
            plan.routePending = true;
            Status(m, MachineMode.Waiting, "Calculando rota para a estação");
        }
    }
}
