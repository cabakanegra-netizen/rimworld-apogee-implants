using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ApogeeImplants
{
    public sealed class CompProperties_KS3Swarm : CompProperties
    {
        public CompProperties_KS3Swarm() => compClass = typeof(CompKS3Swarm);
    }

    public sealed class HediffCompProperties_KS3WorkAssist : HediffCompProperties
    {
        public HediffCompProperties_KS3WorkAssist() => compClass = typeof(HediffComp_KS3WorkAssist);
    }

    public sealed class HediffComp_KS3WorkAssist : HediffComp
    {
        public override void CompPostTick(ref float severityAdjustment)
        {
            Pawn pawn = parent?.pawn;
            bool active = pawn?.CurJob?.workGiverDef != null
                && pawn.apparel?.WornApparel.Any(apparel =>
                    apparel.TryGetComp<CompKS3Swarm>()?.HasNearbyDrones() == true) == true;
            if (!active)
                pawn?.health?.RemoveHediff(parent);
        }
    }

    public sealed class CompKS3Swarm : ThingComp
    {
        private const int DroneCount = 3;
        private const int ComponentsPerDrone = 2;
        private const int SteelPerDrone = 75;
        private List<Thing> drones = new();
        private Pawn wearer;
        private bool initialSpawnComplete;

        public override void Notify_Equipped(Pawn pawn)
        {
            base.Notify_Equipped(pawn);
            wearer = pawn;
            EnsureDroneCount();
        }

        public override void Notify_Unequipped(Pawn pawn)
        {
            Deactivate();
            base.Notify_Unequipped(pawn);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref wearer, "wearer");
            Scribe_Collections.Look(ref drones, "drones", LookMode.Reference);
            Scribe_Values.Look(ref initialSpawnComplete, "initialSpawnComplete", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                drones ??= new List<Thing>();
        }

        public void EnsureDroneCount()
        {
            if (wearer is not { Spawned: true, Dead: false, Destroyed: false })
                return;

            drones.RemoveAll(drone => drone == null || drone.Destroyed);
            while (drones.Count < DroneCount)
            {
                if (initialSpawnComplete && !ConsumeReplacementResources())
                {
                    return;
                }

                ThingDef droneDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apogee_KS3Drone");
                if (droneDef == null)
                {
                    Log.Error("KS-3 swarm drone ThingDef is missing.");
                    return;
                }

                Thing drone = ThingMaker.MakeThing(droneDef);
                CompKS3DroneAI ai = drone.TryGetComp<CompKS3DroneAI>();
                if (ai == null)
                {
                    Log.Error("KS-3 swarm drone is missing its AI component.");
                    drone.Destroy(DestroyMode.Vanish);
                    return;
                }

                IntVec3 spawnCell = GetFollowCell(drones.Count);
                GenSpawn.Spawn(drone, spawnCell, wearer.Map);
                ai.SetOwner(wearer, parent, this, drones.Count);
                drones.Add(drone);
            }
            initialSpawnComplete = drones.Count == DroneCount;
        }

        public void UpdateWorkAssist()
        {
            if (!IsWornByLivingPawn() || wearer.Map == null || !HasActiveWorkJob())
            {
                SetWorkAssist(false);
                return;
            }

            bool nearbyDrone = drones.Any(drone =>
                drone is { Spawned: true, Destroyed: false }
                && drone.Map == wearer.Map
                && drone.Position.DistanceTo(wearer.Position) <= 1.5f);
            SetWorkAssist(nearbyDrone);
        }

        public bool HasNearbyDrones()
        {
            return IsWornByLivingPawn() && wearer.Map != null
                && drones.Any(drone =>
                    drone is { Spawned: true, Destroyed: false }
                    && drone.Map == wearer.Map
                    && drone.Position.DistanceTo(wearer.Position) <= 1.5f);
        }

        public void Deactivate()
        {
            SetWorkAssist(false);
            foreach (Thing drone in drones.ToList())
            {
                if (drone != null && !drone.Destroyed)
                    drone.Destroy(DestroyMode.Vanish);
            }
            drones.Clear();
            wearer = null;
            initialSpawnComplete = false;
        }

        internal bool IsWornByLivingPawn()
        {
            return wearer is { Spawned: true, Dead: false, Destroyed: false }
                && wearer.apparel?.WornApparel.Contains(parent as Apparel) == true;
        }

        internal IntVec3 GetFollowCell(int index)
        {
            IntVec3[] cells = GenRadial.RadialCellsAround(wearer.Position, 1.5f, useCenter: false)
                .Where(cell => cell.InBounds(wearer.Map)
                    && cell.DistanceTo(wearer.Position) >= 1f
                    && cell.DistanceTo(wearer.Position) <= 1.5f)
                .ToArray();

            if (cells.Length == 0)
                return wearer.Position;

            return cells[index % cells.Length];
        }

        private bool HasActiveWorkJob() =>
            wearer.CurJob != null && wearer.CurJob.workGiverDef != null;

        private void SetWorkAssist(bool active)
        {
            if (wearer?.health == null)
                return;

            HediffDef assistDef = DefDatabase<HediffDef>.GetNamedSilentFail("Apogee_KS3WorkAssist");
            if (assistDef == null)
            {
                Log.ErrorOnce("KS-3 work-assist HediffDef is missing.", 837461);
                return;
            }

            Hediff assist = wearer.health.hediffSet.GetFirstHediffOfDef(assistDef);
            if (active && assist == null)
                wearer.health.AddHediff(assistDef);
            else if (!active && assist != null)
                wearer.health.RemoveHediff(assist);
        }

        private bool ConsumeReplacementResources()
        {
            Map map = wearer?.Map;
            ThingDef componentsDef = DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial");
            ThingDef steelDef = DefDatabase<ThingDef>.GetNamedSilentFail("Steel");
            if (map == null || componentsDef == null || steelDef == null)
            {
                Log.ErrorOnce("KS-3 replacement resources are unavailable.", 837462);
                return false;
            }

            if (AvailableCount(map, componentsDef) < ComponentsPerDrone
                || AvailableCount(map, steelDef) < SteelPerDrone)
                return false;

            ConsumeFromMap(map, componentsDef, ComponentsPerDrone, wearer);
            ConsumeFromMap(map, steelDef, SteelPerDrone, wearer);
            return true;
        }

        private int AvailableCount(Map map, ThingDef def) =>
            map.listerThings.ThingsOfDef(def)
                .Where(thing => thing.Spawned && !thing.IsForbidden(wearer))
                .Sum(thing => thing.stackCount);

        private static void ConsumeFromMap(Map map, ThingDef def, int count, Pawn pawn)
        {
            foreach (Thing stack in map.listerThings.ThingsOfDef(def)
                         .Where(thing => thing.Spawned && !thing.IsForbidden(pawn)).ToList())
            {
                int taken = Math.Min(count, stack.stackCount);
                stack.SplitOff(taken).Destroy(DestroyMode.Vanish);
                count -= taken;
                if (count == 0)
                    return;
            }
        }
    }

    public sealed class CompProperties_KS3DroneAI : CompProperties
    {
        public CompProperties_KS3DroneAI() => compClass = typeof(CompKS3DroneAI);
    }

    public sealed class CompKS3DroneAI : ThingComp
    {
        private const int UpdateInterval = 10;
        private const int FireCooldownTicks = 90;
        private const int MaxEnergyCharges = 4;
        private const int EnergyRechargeTicks = 150;
        private const float AttackRange = 24f;
        private Pawn wearer;
        private Thing belt;
        private CompKS3Swarm swarm;
        private int formationIndex;
        private int nextShotTick;
        private int energyCharges = MaxEnergyCharges;
        private int nextEnergyTick;
        private float rotation;
        private Vector3 visualPosition;
        private bool hasVisualPosition;
        private Thing currentTarget;

        public float Rotation => rotation;
        public Vector3 DrawPosition => hasVisualPosition ? visualPosition : parent.DrawPos;

        public void SetOwner(Pawn pawn, Thing apparel, CompKS3Swarm sourceSwarm, int index)
        {
            wearer = pawn;
            belt = apparel;
            swarm = sourceSwarm;
            formationIndex = index;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref wearer, "wearer");
            Scribe_References.Look(ref belt, "belt");
            Scribe_Values.Look(ref formationIndex, "formationIndex", 0);
            Scribe_Values.Look(ref nextShotTick, "nextShotTick", 0);
            Scribe_Values.Look(ref energyCharges, "energyCharges", MaxEnergyCharges);
            Scribe_Values.Look(ref nextEnergyTick, "nextEnergyTick", 0);
            Scribe_Values.Look(ref rotation, "rotation", 0f);
            Scribe_Values.Look(ref visualPosition, "visualPosition");
            Scribe_Values.Look(ref hasVisualPosition, "hasVisualPosition", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                swarm = belt?.TryGetComp<CompKS3Swarm>();
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!hasVisualPosition)
            {
                visualPosition = parent.DrawPos;
                hasVisualPosition = true;
            }

            if (!parent.IsHashIntervalTick(UpdateInterval))
            {
                MoveTowardFormation();
                return;
            }

            if (wearer is not { Spawned: true, Dead: false, Destroyed: false }
                || belt is not Apparel apparel
                || wearer.apparel?.WornApparel.Contains(apparel) != true)
            {
                swarm?.Deactivate();
                if (!parent.Destroyed)
                    parent.Destroy(DestroyMode.Vanish);
                return;
            }

            if (parent.Map != wearer.Map)
            {
                MoveToCell(wearer.Map, wearer.Position);
                visualPosition = wearer.Position.ToVector3Shifted();
            }

            swarm?.EnsureDroneCount();
            RechargeEnergy();
            currentTarget = FindTarget();
            if (currentTarget != null)
            {
                TurnToward(currentTarget);
                if (Find.TickManager.TicksGame >= nextShotTick && energyCharges > 0)
                    FireAt(currentTarget);
            }
            else
            {
                rotation = Mathf.LerpAngle(rotation, wearer.Rotation.AsAngle, 0.15f);
            }

            MoveTowardFormation();
            swarm?.UpdateWorkAssist();
        }

        private Thing FindTarget()
        {
            if (wearer?.Map == null)
                return null;

            IEnumerable<Thing> pawns = wearer.Map.mapPawns.AllPawnsSpawned
                .Where(pawn => pawn != wearer && !pawn.Downed && pawn.HostileTo(wearer)
                    && pawn.Position.DistanceTo(parent.Position) <= AttackRange)
                .Cast<Thing>();
            IEnumerable<Thing> turrets = wearer.Map.listerThings.AllThings
                .Where(thing => thing.def.building?.IsTurret == true
                    && thing.Faction != null
                    && wearer.Faction != null
                    && thing.Faction.HostileTo(wearer.Faction)
                    && thing.Position.DistanceTo(parent.Position) <= AttackRange);

            return pawns.Concat(turrets)
                .Where(thing => GenSight.LineOfSight(parent.Position, thing.Position, wearer.Map))
                .OrderBy(thing => thing.Position.DistanceTo(parent.Position))
                .FirstOrDefault();
        }

        private void TurnToward(Thing target)
        {
            Vector3 delta = target.DrawPos - DrawPosition;
            float targetAngle = Mathf.Atan2(delta.z, delta.x) * Mathf.Rad2Deg - 90f;
            rotation = Mathf.LerpAngle(rotation, targetAngle, 0.2f);
        }

        private void FireAt(Thing target)
        {
            ThingDef projectileDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apogee_KS3_4x22Projectile");
            if (projectileDef == null)
            {
                Log.ErrorOnce("KS-3 drone projectile Def is missing.", 837463);
                return;
            }

            if (!CEProjectileLauncher.TryLaunch(projectileDef, new LocalTargetInfo(target), wearer, parent))
                return;

            energyCharges--;
            nextShotTick = Find.TickManager.TicksGame + FireCooldownTicks;
            if (energyCharges < MaxEnergyCharges && nextEnergyTick == 0)
                nextEnergyTick = Find.TickManager.TicksGame + EnergyRechargeTicks;
        }

        private void RechargeEnergy()
        {
            if (energyCharges >= MaxEnergyCharges || nextEnergyTick == 0
                || Find.TickManager.TicksGame < nextEnergyTick)
                return;

            energyCharges++;
            nextEnergyTick = energyCharges < MaxEnergyCharges
                ? Find.TickManager.TicksGame + EnergyRechargeTicks
                : 0;
        }

        private void MoveTowardFormation()
        {
            if (wearer?.Map == null)
                return;

            IntVec3 destination = swarm?.GetFollowCell(formationIndex) ?? wearer.Position;
            Vector3 goal = destination.ToVector3Shifted();
            visualPosition = Vector3.MoveTowards(visualPosition, goal, 0.08f);
            IntVec3 currentCell = visualPosition.ToIntVec3();
            if (currentCell != parent.Position && currentCell.InBounds(wearer.Map))
                MoveToCell(wearer.Map, currentCell);
        }

        private void MoveToCell(Map map, IntVec3 destination)
        {
            if (map == null || !destination.InBounds(map))
                return;
            if (parent.Spawned)
                parent.DeSpawn(DestroyMode.Vanish);
            GenSpawn.Spawn(parent, destination, map);
        }
    }

    public sealed class KS3DroneThing : ThingWithComps
    {
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            CompKS3DroneAI ai = this.TryGetComp<CompKS3DroneAI>();
            if (ai != null)
                drawLoc = ai.DrawPosition;
            drawLoc.y = AltitudeLayer.Pawn.AltitudeFor() + 0.35f;
            Graphic.DrawWorker(drawLoc, Rot4.North, def, this, ai?.Rotation ?? 0f);
            Comps_PostDraw();
        }
    }

    internal static class CEProjectileLauncher
    {
        public static bool TryLaunch(
            ThingDef projectileDef,
            LocalTargetInfo target,
            Pawn launcher,
            Thing firingSource = null)
        {
            object projectileProperties = projectileDef?.projectile;
            if (projectileProperties == null || launcher?.Map == null || !target.IsValid)
                return false;

            firingSource ??= launcher;
            Type propertiesType = projectileProperties.GetType();
            Type collisionVerticalType = AccessTools.TypeByName("CombatExtended.CollisionVertical");
            Type utilityType = AccessTools.TypeByName("CombatExtended.CE_Utility");
            System.Reflection.PropertyInfo trajectoryWorkerProperty =
                AccessTools.Property(propertiesType, "TrajectoryWorker");
            System.Reflection.ConstructorInfo collisionVerticalConstructor =
                collisionVerticalType == null ? null
                    : AccessTools.Constructor(collisionVerticalType, new[] { typeof(Thing) });
            System.Reflection.FieldInfo shotHeightField =
                collisionVerticalType == null ? null : AccessTools.Field(collisionVerticalType, "shotHeight");
            object trajectoryWorker = trajectoryWorkerProperty?.GetValue(projectileProperties);
            System.Reflection.MethodInfo shotAngleMethod = trajectoryWorker == null ? null
                : AccessTools.Method(trajectoryWorker.GetType(), "ShotAngle",
                    new[] { propertiesType, typeof(Vector3), typeof(Vector3), typeof(float?) });
            System.Reflection.MethodInfo shotRotationMethod = trajectoryWorker == null ? null
                : AccessTools.Method(trajectoryWorker.GetType(), "ShotRotation",
                    new[] { propertiesType, typeof(Vector3), typeof(Vector3) });
            System.Reflection.MethodInfo launchMethod = AccessTools.Method(
                utilityType,
                "LaunchProjectileCE",
                new[]
                {
                    typeof(ThingDef), typeof(Vector2), typeof(LocalTargetInfo), typeof(Pawn),
                    typeof(float), typeof(float), typeof(float), typeof(float)
                });

            if (collisionVerticalConstructor == null || shotHeightField == null
                || shotAngleMethod == null || shotRotationMethod == null || launchMethod == null)
            {
                Log.ErrorOnce("Cannot fire: Combat Extended projectile API is unavailable.", 837464);
                return false;
            }

            object sourceVertical = collisionVerticalConstructor.Invoke(new object[] { firingSource });
            float shotHeight = (float)shotHeightField.GetValue(sourceVertical);
            Vector3 source = firingSource.DrawPos;
            source.y = shotHeight;
            Vector3 destination = target.Thing != null
                ? target.Thing.DrawPos
                : target.Cell.ToVector3Shifted();
            if (target.Thing != null)
            {
                object targetVertical = collisionVerticalConstructor.Invoke(new[] { target.Thing });
                destination.y = (float)shotHeightField.GetValue(targetVertical);
            }

            float angle = (float)shotAngleMethod.Invoke(trajectoryWorker,
                new object[] { projectileProperties, source, destination, null });
            float rotation = (float)shotRotationMethod.Invoke(trajectoryWorker,
                new object[] { projectileProperties, source, destination });
            launchMethod.Invoke(null, new object[]
            {
                projectileDef,
                new Vector2(source.x, source.z),
                target,
                launcher,
                angle,
                rotation,
                shotHeight,
                projectileDef.projectile.speed
            });
            return true;
        }
    }

}
