using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public sealed partial class AutomationEngine
    {
        // The autopilot of the thermal car. It drives over rock, snow or ice wherever the ground is level enough, and
        // melts the highest face it can see inside its area, so the mountain comes down from the top.
        // The hull is 3.5 by 7.6 m: ground is sampled on a circle that covers the wheels during a turn.
        const float AutopilotFootprint = 3.2f, AutopilotMaxTilt = 1.9f, AutopilotClearance = 1.75f, AutopilotMinTarget = 5;
        // Heat stays within this depth below the target, so the base is never eaten while the top still stands.
        const float AutopilotBand = 6;
        // The beam sweeps around the target like a driver would: held still it empties the nearest cells and wastes heat.
        const float AutopilotSweep = 3.5f;
        const float AutopilotLowYield = 3;
        // It never misses, so at full power it would nearly match a driver. This leaves it at about 70% of one on tall mountains.
        const float AutopilotPower = .85f;
        internal const float AutomaticMinPitch = -60;
        static readonly float[] StandGaps = { 6, 12, 20, 30 };

        sealed class VehiclePlan
        {
            public readonly List<Vector3> peaks = new List<Vector3>(), survey = new List<Vector3>();
            public readonly Dictionary<int, float> rejected = new Dictionary<int, float>();
            public List<Vector3> path;
            public int step, column, probe, alternative;
            public float nextSurvey, nextDockRoute, lastMelt, dwellUntil;
            public bool surveying, routePending, returning, hasTarget, steady, clearing;
            public Vector3 routeGoal, target;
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
            point = requested;
            firm = false;
            const float margin = AutopilotFootprint + 1.2f;
            if (requested.x - margin <= IceLandscape.MinX || requested.x + margin >= IceLandscape.MaxX ||
                requested.z - margin <= -48 || requested.z + margin >= IceLandscape.Back ||
                !game.state.secondRegion && requested.z + margin >= IceLandscape.Border - 7) return false;
            if (!Surface(requested, out point, out _)) return false;
            float min = point.y, max = point.y;
            for (int i = 0; i < 8; i++)
            {
                var edge = requested + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * AutopilotFootprint;
                if (!Surface(edge, out var floor, out _) || CentralLayout.Contains(floor + Vector3.up)) return false;
                min = Mathf.Min(min, floor.y);
                max = Mathf.Max(max, floor.y);
                if (max - min > AutopilotMaxTilt) return false;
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

        // Lists the top cell of every column of the area, highest first. Runs a few columns per tick.
        void SurveyVehicleArea(MachineState m, VehiclePlan plan)
        {
            if (!plan.surveying)
            {
                plan.column = 0;
                plan.survey.Clear();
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
                if (!InVehicleArea(m, VolumeWorld.Center(VolumeWorld.Id(x, 0, z)))) continue;
                int top = FrozenTop(x, z);
                if (top >= 0) plan.survey.Add(VolumeWorld.Center(VolumeWorld.Id(x, top, z)));
            }
            if (plan.column < count) return;

            foreach (var fragment in surveyedTerrain.fragments)
            foreach (var cell in fragment.cells)
            {
                var point = fragment.ToWorld(VolumeWorld.Center(cell.Key));
                if (point.y >= 0 && InVehicleArea(m, point)) plan.survey.Add(point);
            }
            // Inside a layer, start next to where the cannon already points, so little time goes into turning it.
            var stand = m.position;
            float aim = m.aimYaw;
            float Turn(Vector3 p) => Mathf.Abs(Mathf.DeltaAngle(aim, Mathf.Atan2(p.x - stand.x, p.z - stand.z) * Mathf.Rad2Deg));
            plan.survey.Sort((a, b) =>
            {
                int layer = Mathf.FloorToInt(b.y * .5f).CompareTo(Mathf.FloorToInt(a.y * .5f));
                return layer != 0 ? layer : Turn(a).CompareTo(Turn(b));
            });
            plan.peaks.Clear();
            plan.peaks.AddRange(plan.survey);
            plan.surveying = false;
            plan.probe = plan.alternative = 0;
            plan.nextSurvey = clock + 2;
        }

        bool CanAimFrom(MachineState m, Vector3 stand, Vector3 point)
        {
            var pivot = stand + Pivot(m) - m.position;
            var delta = point - pivot;
            float length = delta.magnitude, pitch = Mathf.Atan2(delta.y, FlatDistance(point, pivot)) * Mathf.Rad2Deg;
            if (FlatDistance(stand, point) < AutopilotMinTarget || length > Spec(m).range - .5f || pitch < AutomaticMinPitch || pitch > CannonMaxPitch) return false;
            var direction = delta / length;
            for (float d = 2.2f; d < length - 1.15f; d += .65f)
            {
                var sample = pivot + direction * d;
                if (sample.y < IceLandscape.Bedrock(sample.x, sample.z) || surveyedTerrain.NodeDensity(VolumeWorld.At(sample)) >= .5f)
                    return false;
            }
            return game.HeatObstacle == null || game.HeatObstacle(pivot + direction * 2.2f, direction, length - 2.2f) >= length - 2.48f;
        }

        // Walks down the list from the highest column to the first face in sight, a few sight lines per tick.
        // Returns false with the list exhausted when nothing can be hit from here.
        bool ChooseVehicleTarget(MachineState m, VehiclePlan plan)
        {
            int budget = navigation.incremental ? 24 : plan.peaks.Count;
            for (; budget > 0 && plan.probe < plan.peaks.Count; plan.probe++, budget--)
            {
                var peak = plan.peaks[plan.probe];
                int cell = VolumeWorld.At(peak);
                if (cell >= 0 && plan.rejected.TryGetValue(cell, out float until) && clock < until || !StillFrozen(peak)) continue;
                if (!CanAimFrom(m, m.position, peak)) continue;
                // The beam may land on a lip in front of the column: aim at what it really hits.
                var pivot = Pivot(m);
                var sight = peak - pivot;
                if (surveyedTerrain.Trace(pivot, sight, sight.magnitude, out var hit, out var struck,false) && struck == null && (hit - peak).sqrMagnitude > 4)
                {
                    peak = hit + sight.normalized * .3f;
                    if (!StillFrozen(peak) || FlatDistance(peak, m.position) < AutopilotMinTarget ||
                        plan.rejected.TryGetValue(VolumeWorld.At(peak), out until) && clock < until) continue;
                }
                TakeVehicleTarget(plan, peak, false);
                return true;
            }
            return false;
        }

        void TakeVehicleTarget(VehiclePlan plan, Vector3 target, bool clearing)
        {
            plan.target = target;
            plan.clearing = clearing;
            plan.dwellUntil = clock + 4;
            plan.lastMelt = clock;
        }

        bool StillFrozen(Vector3 point)
        {
            int cell = VolumeWorld.At(point);
            if (cell >= 0 && surveyedTerrain.Get(cell).Total > .000001f) return true;
            foreach (var fragment in surveyedTerrain.fragments) if (fragment.Contains(point)) return true;
            return false;
        }

        // Heat stays in the area, except for the ice in front of it that hides it from the car.
        bool VehicleHeatMask(MachineState m, VehiclePlan plan, Vector3 point) =>
            plan.clearing ? (point - plan.target).sqrMagnitude < 25 : point.y >= plan.target.y - AutopilotBand &&
            (InVehicleArea(m, point) || FlatDistance(point, m.position) < FlatDistance(plan.target, m.position) + 1.5f && FlatDistance(point, m.area) < FlatDistance(m.position, m.area));

        void AutomaticVehicle(MachineState m, float dt)
        {
            BindVehicleSurvey();
            InitializeManualVehicle(m);
            var spec = Spec(m);
            m.driveVelocity = Vector3.zero;
            m.consumedKW = m.generatedKW = m.yawVelocity = m.steering = 0;
            if (game.UnlimitedEquipmentEnergy) m.battery = spec.battery;
            if (!m.docked)
            {
                SettleVehicle(m, dt);
                if (m.airborne) { Status(m, MachineMode.Idle, "Reacomodando as rodas no terreno"); return; }
            }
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
                Status(m, MachineMode.Idle, m.taskComplete ? "Área concluída" : "Piloto automático pronto · marque a área no mapa");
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
            if (FollowVehicleRoute(m, plan, dt)) return;

            if (!plan.hasTarget)
            {
                if (plan.surveying || plan.peaks.Count == 0)
                {
                    if (!plan.surveying && clock < plan.nextSurvey) { Status(m, MachineMode.Waiting, "Conferindo a área"); return; }
                    SurveyVehicleArea(m, plan);
                    if (plan.surveying || plan.peaks.Count == 0) { Status(m, MachineMode.Waiting, "Conferindo a área"); return; }
                }
                plan.hasTarget = ChooseVehicleTarget(m, plan);
                if (!plan.hasTarget)
                {
                    if (plan.probe < plan.peaks.Count) Status(m, MachineMode.Waiting, "Procurando a face mais alta");
                    else FindVehicleFiringPosition(m, plan);
                    return;
                }
            }
            WorkFromStand(m, plan, dt);
        }

        void WorkFromStand(MachineState m, VehiclePlan plan, float dt)
        {
            // The face changes as it melts: pick the highest one again once this cell is gone.
            if (!plan.clearing && !StillFrozen(plan.target)) NextVehicleTarget(plan);
            var aim = plan.target - Pivot(m);
            var side = Vector3.Cross(Vector3.up, aim).normalized;
            // Narrower up close, where the turret could not keep up with the same width.
            float sweep = plan.steady ? 0 : Mathf.Min(AutopilotSweep, aim.magnitude * .2f);
            aim += side * (Mathf.Sin(clock * 2.1f) * sweep) + Vector3.down * ((1 - Mathf.Cos(clock * 1.3f)) * sweep * .35f);
            float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            m.aimYaw = Mathf.Repeat(Mathf.MoveTowardsAngle(m.aimYaw, yaw, 65 * dt), 360);
            m.aimPitch = Mathf.MoveTowards(m.aimPitch, pitch, 45 * dt);
            if (Mathf.Abs(Mathf.DeltaAngle(m.aimYaw, yaw)) > 4 || Mathf.Abs(m.aimPitch - pitch) > 4)
            {
                plan.lastMelt = clock;
                Status(m, MachineMode.Idle, "Apontando o canhão");
                return;
            }
            var origin = Muzzle(m);
            float range = Mathf.Min(Spec(m).range, Vector3.Distance(origin, plan.target) + AutopilotSweep + 1.15f);
            float removed = FireThermalVehicle(m, game.Player(m.owner) ?? game.Player(0), dt * AutopilotPower, range, plan.mask, VolumeWorld.At(plan.target));
            m.target = ThermalVehicleImpact(surveyedTerrain, origin, Aim(m), range);
            // Little left around the target: hold the beam still on it. If that does not finish it either, move on.
            if (removed > AutopilotLowYield * dt) { plan.lastMelt = clock; plan.steady = false; }
            if (!plan.steady && clock - plan.lastMelt > .5f) { plan.steady = true; plan.dwellUntil = clock + 1.6f; }
            if (plan.hasTarget && plan.steady && clock > plan.dwellUntil)
            {
                int cell = VolumeWorld.At(plan.target);
                if (plan.rejected.Count > 256) plan.rejected.Clear();
                if (cell >= 0) plan.rejected[cell] = clock + 8;
                NextVehicleTarget(plan);
                return;
            }
            Status(m, MachineMode.Working, plan.clearing ? "Abrindo caminho até a área" : "Derretendo de cima para baixo");
        }

        // Moves on down the list; when it is a couple of seconds old, survey again so new tops are seen.
        void NextVehicleTarget(VehiclePlan plan)
        {
            plan.hasTarget = false;
            if (clock >= plan.nextSurvey) { plan.peaks.Clear(); plan.nextSurvey = 0; }
        }

        void FindVehicleFiringPosition(MachineState m, VehiclePlan plan)
        {
            // Nothing in sight from here. First look for a stand that sees a good part of the area; failing that, melt
            // through whatever hides it; only then settle for a stand that sees anything at all. A few per tick.
            const int stands = 32;
            bool any = plan.alternative >= stands;
            for (int probe = 0; probe < 2 && plan.alternative < (any ? stands * 2 : stands); probe++)
            {
                int index = plan.alternative++ % stands;
                var direction = m.position - m.area;
                direction.y = 0;
                if (direction.sqrMagnitude < .01f) direction = Vector3.back;
                var stand = m.area + Quaternion.Euler(0, 45 * (index % 8), 0) * direction.normalized * (m.areaRadius + StandGaps[index / 8]);
                if (FlatDistance(stand, m.position) < 1.6f || !AutomaticGround(stand, out var floor, out _)) continue;
                int seen = 0;
                for (int i = 0; i < 8; i++) if (CanAimFrom(m, floor, plan.peaks[(plan.peaks.Count - 1) * i / 7])) seen++;
                if (seen < (any ? 1 : 3)) continue;
                plan.routeGoal = floor;
                plan.routePending = true;
                Status(m, MachineMode.Waiting, "Calculando rota");
                return;
            }
            if (plan.alternative < stands || any && plan.alternative < stands * 2) return;
            var pivot = Pivot(m);
            var nearest = plan.peaks[0];
            foreach (var peak in plan.peaks) if ((peak - pivot).sqrMagnitude < (nearest - pivot).sqrMagnitude) nearest = peak;
            var sight = nearest - pivot;
            if (!any && FlatDistance(nearest, m.position) >= AutopilotMinTarget && surveyedTerrain.Trace(pivot, sight, Mathf.Min(sight.magnitude, Spec(m).range - 1), out var wall, out _, false) &&
                FlatDistance(wall, m.position) >= 3)
            {
                TakeVehicleTarget(plan, wall + sight.normalized * .3f, true);
                plan.hasTarget = true;
                plan.nextSurvey = 0;
                return;
            }
            if (!any) { plan.alternative = stands; return; }
            plan.peaks.Clear();
            plan.nextSurvey = clock + 5;
            Status(m, MachineMode.Blocked, "Sem caminho até a área · assuma o volante e aproxime o carro");
        }

        bool FollowVehicleRoute(MachineState m, VehiclePlan plan, float dt)
        {
            if (plan.routePending)
            {
                plan.path = vehicleNavigation.Find(m.position, plan.routeGoal, AutopilotClearance, m.id);
                if (vehicleNavigation.Deferred) return true;
                plan.routePending = false;
                plan.step = 0;
                if (plan.path == null) return false;
            }
            if (plan.path == null) return false;
            while (plan.step < plan.path.Count && FlatDistance(m.position, plan.path[plan.step]) < .07f) plan.step++;
            if (plan.step == plan.path.Count)
            {
                // Arrived: look at the area again from here.
                plan.path = null;
                plan.hasTarget = false;
                plan.peaks.Clear();
                plan.nextSurvey = 0;
                return false;
            }

            var direction = plan.path[plan.step] - m.position;
            direction.y = 0;
            float goalYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float change = Mathf.DeltaAngle(m.yaw, goalYaw);
            m.steering = Mathf.Clamp(change / 28, -1, 1);
            m.yaw = Mathf.Repeat(Mathf.MoveTowardsAngle(m.yaw, goalYaw, 45 * dt), 360);
            Status(m, plan.returning ? MachineMode.Returning : MachineMode.Travel, plan.returning ? "Retornando à estação" : "Piloto automático a caminho");
            if (Mathf.Abs(change) > 8) return true;

            var spec = Spec(m);
            float speed = Mathf.Min(4.5f, spec.speed);
            float travel = Mathf.Min(direction.magnitude, speed * dt, m.battery * 3600 * spec.speed / spec.driveKW);
            var next = m.position + direction.normalized * travel;
            if (!AutomaticGround(next, out var floor, out _) || !ClearAutomaticVehicle(m.position, floor, AutopilotClearance, m.id))
            {
                plan.path = null;
                vehicleNavigation.Invalidate(m.id);
                plan.hasTarget = false;
                Status(m, MachineMode.Blocked, "Passagem bloqueada · recalculando");
                return true;
            }
            if (VehicleSupport(m, floor, m.yaw, out var rest, out _)) floor.y = rest.y;
            m.driveVelocity = Vector3.ClampMagnitude((floor - m.position) / dt, 20);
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
            if (!AutomaticGround(berth, out var floor, out _))
            {
                Status(m, MachineMode.Blocked, "Sem caminho até a estação de recarga");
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
