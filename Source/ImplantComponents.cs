using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ApogeeImplants
{
    public sealed class HediffCompProperties_ApogeeCharges : HediffCompProperties
    {
        public int maxCharges = 3;
        public int rechargeTicks = 1667;

        public HediffCompProperties_ApogeeCharges() => compClass = typeof(HediffComp_ApogeeCharges);
    }

    public sealed class HediffComp_ApogeeCharges : HediffComp
    {
        private int charges = 3;
        private int nextChargeTick;

        public int Charges => charges;

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (charges >= Props.maxCharges || nextChargeTick == 0 || Find.TickManager.TicksGame < nextChargeTick)
                return;

            charges++;
            nextChargeTick = charges < Props.maxCharges ? Find.TickManager.TicksGame + Props.rechargeTicks : 0;
        }

        private HediffCompProperties_ApogeeCharges Props => (HediffCompProperties_ApogeeCharges)props;

        public bool ConsumeCharge()
        {
            if (charges <= 0)
                return false;

            charges--;
            if (charges < Props.maxCharges)
                nextChargeTick = Find.TickManager.TicksGame + Props.rechargeTicks;
            return true;
        }

        public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            Pawn pawn = parent.pawn;
            if (pawn?.health?.summaryHealth != null
                && pawn.health.summaryHealth.SummaryHealthPercent <= 0.67f)
            {
                TandemEmergencyActivation.TryActivate(pawn);
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref charges, "charges", 3);
            Scribe_Values.Look(ref nextChargeTick, "nextChargeTick", 0);
        }
    }

    public sealed class HediffCompProperties_StimOverload : HediffCompProperties
    {
        public HediffCompProperties_StimOverload() => compClass = typeof(HediffComp_StimOverload);
    }

    public sealed class HediffComp_StimOverload : HediffComp
    {
        private int stimUses;
        private int restingTicks;

        public void RecordUse()
        {
            stimUses++;
            UpdateOverloadHediff();
            float breakChance = stimUses == 3 ? 0.3f : stimUses >= 4 ? 0.7f : 0f;
            if (breakChance > 0f && Rand.Chance(breakChance))
                parent.pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Berserk, forced: true);
            if (stimUses == 4)
                parent.pawn.TakeDamage(new DamageInfo(DamageDefOf.Cut, 0.5f, 0f, -1f, parent.pawn));
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            Pawn pawn = parent.pawn;
            if (pawn.IsHashIntervalTick(250) && pawn.CurJobDef == JobDefOf.LayDown
                && pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage >= 0.9f)
            {
                restingTicks += 250;
                if (restingTicks >= 10000)
                {
                    stimUses = 0;
                    restingTicks = 0;
                    UpdateOverloadHediff();
                }
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref stimUses, "stimUses", 0);
            Scribe_Values.Look(ref restingTicks, "restingTicks", 0);
        }

        private void UpdateOverloadHediff()
        {
            Pawn pawn = parent.pawn;
            Hediff first = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_OverloadTierOne);
            Hediff second = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_OverloadTierTwo);
            if (first != null)
                pawn.health.RemoveHediff(first);
            if (second != null)
                pawn.health.RemoveHediff(second);

            if (stimUses == 3)
                pawn.health.AddHediff(HediffDefOf.Apogee_OverloadTierOne);
            else if (stimUses >= 4)
                pawn.health.AddHediff(HediffDefOf.Apogee_OverloadTierTwo);
        }
    }

    public sealed class HediffCompProperties_TandemPump : HediffCompProperties
    {
        public HediffCompProperties_TandemPump() => compClass = typeof(HediffComp_TandemPump);
    }

    public sealed class HediffComp_TandemPump : HediffComp
    {
        private int readyAtTick;
        private bool recoveryPending;

        public bool TryEmergencySave()
        {
            int now = Find.TickManager.TicksGame;
            if (now < readyAtTick || IsHeadOrBrainDestroyed())
                return false;

            readyAtTick = now + 24 * 2500;
            recoveryPending = true;
            HealInjuries();
            parent.pawn.health.AddHediff(HediffDefOf.Tandem_Adrenaline);
            parent.pawn.health.AddHediff(HediffDefOf.Tandem_BleedClamp);
            return true;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (recoveryPending && Find.TickManager.TicksGame >= readyAtTick - 22 * 2500)
            {
                recoveryPending = false;
                parent.pawn.health.AddHediff(HediffDefOf.Tandem_CircuitEmergency);
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref readyAtTick, "readyAtTick", 0);
            Scribe_Values.Look(ref recoveryPending, "recoveryPending", false);
        }

        private bool IsHeadOrBrainDestroyed()
        {
            Pawn pawn = parent.pawn;
            return pawn.RaceProps.body.AllParts.Any(part =>
                (part.def == BodyPartDefOf.Head || part.def.defName == "Brain")
                && pawn.health.hediffSet.PartIsMissing(part));
        }

        private void HealInjuries()
        {
            foreach (Hediff injury in parent.pawn.health.hediffSet.hediffs
                         .Where(h => h is Hediff_Injury && !h.IsPermanent())
                         .ToList())
            {
                injury.Heal(injury.Severity * 0.3f);
            }
        }
    }

    public sealed class HediffCompProperties_FlowSurge : HediffCompProperties
    {
        public HediffCompProperties_FlowSurge() => compClass = typeof(HediffComp_FlowSurge);
    }

    public sealed class HediffComp_FlowSurge : HediffComp
    {
        private bool surgeWasActive;

        public void Activate()
        {
            Pawn pawn = parent.pawn;
            Hediff current = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Flow_Surge);
            if (current != null)
                pawn.health.RemoveHediff(current);
            pawn.health.AddHediff(HediffDefOf.Flow_Surge);
            surgeWasActive = true;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (!surgeWasActive || parent.pawn.health.hediffSet.HasHediff(HediffDefOf.Flow_Surge))
                return;

            surgeWasActive = false;
            parent.pawn.health.AddHediff(HediffDefOf.Flow_NeuroExhaustion);
            parent.pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtDefOf.Flow_NeuroMigraine);
        }

        public override void CompExposeData() => Scribe_Values.Look(ref surgeWasActive, "surgeWasActive", false);
    }

    public sealed class CompProperties_HydroDash : CompProperties_AbilityEffect
    {
        public int minimumRange = 6;
        public int maximumRange = 8;

        public CompProperties_HydroDash() => compClass = typeof(CompAbilityEffect_HydroDash);
    }

    public sealed class CompAbilityEffect_HydroDash : CompAbilityEffect
    {
        private new CompProperties_HydroDash Props => (CompProperties_HydroDash)props;

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            float distance = parent.pawn.Position.DistanceTo(target.Cell);
            bool inRange = distance >= Props.minimumRange && distance <= Props.maximumRange;
            if (!target.Cell.InBounds(parent.pawn.Map))
                return false;
            if (target.Pawn == null && !target.Cell.Walkable(parent.pawn.Map))
                return false;
            if (target.Pawn != null && !parent.pawn.HostileTo(target.Pawn))
                return false;
            Hediff implant = parent.pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_Endoskeleton);
            HediffComp_ApogeeCharges charges = implant?.TryGetComp<HediffComp_ApogeeCharges>();
            return inRange && charges != null && charges.Charges > 0 && base.Valid(target, showMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = parent.pawn;
            IntVec3 landing = target.Cell;
            if (target.Pawn != null)
            {
                var landingCells = GenRadial.RadialCellsAround(target.Cell, 1.5f, useCenter: false)
                    .Where(c => c.InBounds(pawn.Map) && c.Walkable(pawn.Map) && c.GetFirstPawn(pawn.Map) == null)
                    .OrderBy(c => c.DistanceTo(pawn.Position))
                    .ToList();
                if (landingCells.Count == 0)
                    return;
                landing = landingCells[0];
            }

            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_Endoskeleton);
            HediffComp_ApogeeCharges charges = implant?.TryGetComp<HediffComp_ApogeeCharges>();
            if (charges == null || charges.Charges <= 0)
                return;

            IntVec3 origin = pawn.Position;
            Map map = pawn.Map;
            if (!charges.ConsumeCharge())
                return;

            pawn.pather.StopDead();
            pawn.Position = landing;
            pawn.Notify_Teleported();
            FleckMaker.ThrowDustPuff(origin, map, 1.5f);
            ImplantVisualEffects.PlayHydroDashTrail(origin, landing, map);
            FleckMaker.ThrowDustPuff(landing, map, 1.5f);
            if (target.Pawn != null)
            {
                StatDef unarmedDamage = DefDatabase<StatDef>.GetNamedSilentFail("UnarmedDamage");
                float damage = unarmedDamage == null ? 10f : pawn.GetStatValue(unarmedDamage);
                target.Pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, damage * 2f, 6f, -1f, pawn));
            }
        }
    }

    public sealed class CompProperties_NeuroStim : CompProperties_AbilityEffect
    {
        public CompProperties_NeuroStim() => compClass = typeof(CompAbilityEffect_NeuroStim);
    }

    public sealed class CompAbilityEffect_NeuroStim : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = parent?.pawn ?? target.Pawn;
            if (pawn == null || pawn.health == null)
                return;

            FleckMaker.ThrowLightningGlow(pawn.DrawPos, pawn.Map, 1.1f);
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);
            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_Endoskeleton);
            implant?.TryGetComp<HediffComp_StimOverload>()?.RecordUse();
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_NeuroStimActive);
            if (existing != null)
                pawn.health.RemoveHediff(existing);
            Hediff existingBurst = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_NeuroStimBurst);
            if (existingBurst != null)
                pawn.health.RemoveHediff(existingBurst);
            pawn.health.AddHediff(HediffDefOf.Apogee_NeuroStimActive);
            pawn.health.AddHediff(HediffDefOf.Apogee_NeuroStimBurst);
        }
    }

    public sealed class HediffCompProperties_NeuroStimVisual : HediffCompProperties
    {
        public HediffCompProperties_NeuroStimVisual() => compClass = typeof(HediffComp_NeuroStimVisual);
    }

    public sealed class HediffComp_NeuroStimVisual : HediffComp
    {
        private int frame;

        public override void CompPostTick(ref float severityAdjustment)
        {
            Pawn pawn = parent.pawn;
            if (!pawn.IsHashIntervalTick(4))
                return;

            ImplantVisualEffects.PlayHeadFrame(pawn, "Apogee_NeuroLoop", frame, 0.6f);
            frame = (frame + 1) % 5;
        }
    }

    public sealed class HediffCompProperties_NeuroStimBurst : HediffCompProperties
    {
        public HediffCompProperties_NeuroStimBurst() => compClass = typeof(HediffComp_NeuroStimBurst);
    }

    public sealed class HediffComp_NeuroStimBurst : HediffComp
    {
        private int frame;
        private int elapsedTicks;

        public override void CompPostTick(ref float severityAdjustment)
        {
            elapsedTicks++;
            if (frame >= 5 || elapsedTicks % 3 != 0)
                return;

            ImplantVisualEffects.PlayHeadFrame(parent.pawn, "Apogee_NeuroCast", frame, 0.7f);
            frame++;
        }
    }

    public sealed class CompProperties_ManualFlowSurge : CompProperties_AbilityEffect
    {
        public CompProperties_ManualFlowSurge() => compClass = typeof(CompAbilityEffect_ManualFlowSurge);
    }

    public sealed class CompAbilityEffect_ManualFlowSurge : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = parent?.pawn ?? target.Pawn;
            if (pawn == null || pawn.health == null)
                return;

            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Flow_NeuroReactor);
            HediffComp_FlowSurge surge = implant?.TryGetComp<HediffComp_FlowSurge>();
            if (surge == null)
            {
                Log.Error($"Cannot activate {parent?.def?.defName}: the caster has no Flow neuro-reactor component.");
                return;
            }

            surge.Activate();
        }
    }

    public sealed class HediffCompProperties_IPU4Charge : HediffCompProperties
    {
        public HediffCompProperties_IPU4Charge() => compClass = typeof(HediffComp_IPU4Charge);
    }

    public sealed class HediffComp_IPU4Charge : HediffComp
    {
        private bool ready = true;
        private int reloadAtTick;

        public bool Ready => ready;

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (!ready && Find.TickManager.TicksGame >= reloadAtTick)
            {
                ready = true;
                reloadAtTick = 0;
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref ready, "ready", true);
            Scribe_Values.Look(ref reloadAtTick, "reloadAtTick", 0);
        }

        public void Consume()
        {
            ready = false;
            reloadAtTick = Find.TickManager.TicksGame + 132;
        }
    }

    public sealed class CompProperties_IPU4Salvo : CompProperties_AbilityEffect
    {
        public CompProperties_IPU4Salvo() => compClass = typeof(CompAbilityEffect_IPU4Salvo);
    }

    public sealed class CompAbilityEffect_IPU4Salvo : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn pawn = parent.pawn;
            if (pawn?.Map == null || !target.Cell.InBounds(pawn.Map))
                return false;

            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.IPU4_LauncherArm);
            HediffComp_IPU4Charge charge = implant?.TryGetComp<HediffComp_IPU4Charge>();
            float distance = pawn.Position.DistanceTo(target.Cell);
            return distance >= 4f && distance <= 32f && charge != null
                && charge.Ready
                && base.Valid(target, showMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = parent.pawn;
            if (pawn?.Map == null || !target.Cell.InBounds(pawn.Map))
                return;

            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.IPU4_LauncherArm);
            HediffComp_IPU4Charge charge = implant?.TryGetComp<HediffComp_IPU4Charge>();
            if (charge == null || !charge.Ready)
                return;

            ThingDef projectileDef = DefDatabase<ThingDef>.GetNamedSilentFail("Bullet_40x46mmGrenade_HE");
            if (projectileDef == null)
            {
                Log.Error("IPU4_Salvo cannot fire: Combat Extended projectile Bullet_40x46mmGrenade_HE is missing.");
                return;
            }

            object projectileProperties = projectileDef.projectile;
            Type propertiesType = projectileProperties.GetType();
            System.Reflection.PropertyInfo trajectoryWorkerProperty =
                AccessTools.Property(propertiesType, "TrajectoryWorker");
            Type collisionVerticalType = AccessTools.TypeByName("CombatExtended.CollisionVertical");
            Type utilityType = AccessTools.TypeByName("CombatExtended.CE_Utility");
            System.Reflection.ConstructorInfo collisionVerticalConstructor =
                collisionVerticalType == null ? null
                    : AccessTools.Constructor(collisionVerticalType, new[] { typeof(Thing) });
            System.Reflection.FieldInfo shotHeightField =
                collisionVerticalType == null ? null : AccessTools.Field(collisionVerticalType, "shotHeight");
            if (trajectoryWorkerProperty == null || collisionVerticalConstructor == null
                || shotHeightField == null || utilityType == null)
            {
                Log.Error("IPU4_Salvo cannot fire: Combat Extended trajectory API is unavailable.");
                return;
            }

            object trajectoryWorker = trajectoryWorkerProperty.GetValue(projectileProperties);
            if (trajectoryWorker == null)
            {
                Log.Error("IPU4_Salvo cannot fire: Combat Extended trajectory worker is missing.");
                return;
            }
            System.Reflection.MethodInfo shotAngleMethod = AccessTools.Method(
                trajectoryWorker.GetType(),
                "ShotAngle",
                new[] { propertiesType, typeof(Vector3), typeof(Vector3), typeof(float?) });
            System.Reflection.MethodInfo shotRotationMethod = AccessTools.Method(
                trajectoryWorker.GetType(),
                "ShotRotation",
                new[] { propertiesType, typeof(Vector3), typeof(Vector3) });
            System.Reflection.MethodInfo launchMethod = AccessTools.Method(
                utilityType,
                "LaunchProjectileCE",
                new[]
                {
                    typeof(ThingDef), typeof(Vector2), typeof(LocalTargetInfo), typeof(Pawn),
                    typeof(float), typeof(float), typeof(float), typeof(float)
                });
            if (shotAngleMethod == null || shotRotationMethod == null || launchMethod == null)
            {
                Log.Error("IPU4_Salvo cannot fire: Combat Extended launch methods are unavailable.");
                return;
            }

            object sourceVertical = collisionVerticalConstructor.Invoke(new object[] { pawn });
            float shotHeight = (float)shotHeightField.GetValue(sourceVertical);
            Vector3 sourcePosition = pawn.TrueCenter();
            sourcePosition.y = shotHeight;
            Vector3 targetPosition = target.Thing != null
                ? target.Thing.TrueCenter()
                : target.Cell.ToVector3Shifted();
            if (target.Thing != null)
            {
                object targetVertical = collisionVerticalConstructor.Invoke(new[] { target.Thing });
                targetPosition.y = (float)shotHeightField.GetValue(targetVertical);
            }

            float shotAngle = (float)shotAngleMethod.Invoke(
                trajectoryWorker, new object[] { projectileProperties, sourcePosition, targetPosition, null });
            float shotRotation = (float)shotRotationMethod.Invoke(
                trajectoryWorker, new object[] { projectileProperties, sourcePosition, targetPosition });
            launchMethod.Invoke(null, new object[]
            {
                projectileDef,
                new Vector2(sourcePosition.x, sourcePosition.z),
                target,
                pawn,
                shotAngle,
                shotRotation,
                shotHeight,
                projectileDef.projectile.speed
            });

            charge.Consume();
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);
        }
    }

    public sealed class HediffCompProperties_ZDT4Charges : HediffCompProperties
    {
        public HediffCompProperties_ZDT4Charges() => compClass = typeof(HediffComp_ZDT4Charges);
    }

    public sealed class HediffComp_ZDT4Charges : HediffComp
    {
        private int charges = 3;
        private int nextChargeTick;
        private bool overloaded;
        private int overloadUntilTick;

        public bool CanUse => !overloaded && charges > 0
            && Find.TickManager.TicksGame >= overloadUntilTick;

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (overloaded && Find.TickManager.TicksGame >= overloadUntilTick)
            {
                overloaded = false;
                Hediff overload = parent.pawn.health.hediffSet
                    .GetFirstHediffOfDef(HediffDefOf.ZDT4_TransceiverOverload);
                if (overload != null)
                    parent.pawn.health.RemoveHediff(overload);
            }

            if (!overloaded && charges < 3 && nextChargeTick != 0
                && Find.TickManager.TicksGame >= nextChargeTick)
            {
                charges++;
                nextChargeTick = charges < 3 ? Find.TickManager.TicksGame + 833 : 0;
            }
        }

        public bool Consume()
        {
            if (!CanUse)
                return false;
            charges--;
            if (charges < 3 && nextChargeTick == 0)
                nextChargeTick = Find.TickManager.TicksGame + 833;
            return true;
        }

        public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            if (dinfo.Def != DamageDefOf.EMP)
                return;
            charges = 0;
            nextChargeTick = 0;
            overloaded = true;
            overloadUntilTick = Find.TickManager.TicksGame + 2500;
            parent.pawn.health.AddHediff(HediffDefOf.ZDT4_TransceiverOverload);
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref charges, "charges", 3);
            Scribe_Values.Look(ref nextChargeTick, "nextChargeTick", 0);
            Scribe_Values.Look(ref overloaded, "overloaded", false);
            Scribe_Values.Look(ref overloadUntilTick, "overloadUntilTick", 0);
        }
    }

    public sealed class CompProperties_ZDT4Burnout : CompProperties_AbilityEffect
    {
        public CompProperties_ZDT4Burnout() => compClass = typeof(CompAbilityEffect_ZDT4Burnout);
    }

    public sealed class CompAbilityEffect_ZDT4Burnout : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn pawn = parent.pawn;
            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ZDT4_DecryptorTransceiver);
            HediffComp_ZDT4Charges charges = implant?.TryGetComp<HediffComp_ZDT4Charges>();
            if (charges == null || !charges.CanUse)
                return false;

            if (target.Pawn != null)
            {
                bool mech = target.Pawn.RaceProps.IsMechanoid;
                bool implanted = target.Pawn.health.hediffSet.hediffs.Any(h =>
                    h.def.countsAsAddedPartOrImplant || h is Hediff_Implant || h is Hediff_AddedPart);
                implanted |= target.Pawn.health.hediffSet.HasHediff(HediffDefOf.Apogee_Endoskeleton);
                if (!mech && !implanted)
                    return false;
            }
            else if (target.Thing != null)
            {
                if (!(target.Thing is Building_TurretGun))
                    return false;
            }

            float distance = pawn.Position.DistanceTo(target.Cell);
            return distance <= 45f && base.Valid(target, showMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = parent.pawn;
            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ZDT4_DecryptorTransceiver);
            HediffComp_ZDT4Charges charges = implant?.TryGetComp<HediffComp_ZDT4Charges>();
            if (charges == null || !charges.Consume())
                return;

            Thing thing = target.Thing;
            if (thing?.Map != null)
                ImplantVisualEffects.StartZDT4ApplicationAnimation(thing.Map, thing.Position);
            if (thing is Pawn victim)
            {
                victim.stances.stunner.StunFor(600, pawn, addBattleLog: false, showMote: false);
                Hediff dot = HediffMaker.MakeHediff(HediffDefOf.ZDT4_BurnoutActive, victim);
                victim.health.AddHediff(dot);
                HediffComp_ZDT4DoT dotComp = dot.TryGetComp<HediffComp_ZDT4DoT>();
                dotComp?.SetDamage(victim.RaceProps.IsMechanoid ? 15f : 7.5f);
            }
            else if (thing != null)
            {
                float perTick = 22.5f;
                thing.TakeDamage(new DamageInfo(DamageDefOf.Burn, perTick * 10f, 100f,
                    instigator: pawn));
            }
        }
    }

    public sealed class HediffCompProperties_ZDT4DoT : HediffCompProperties
    {
        public HediffCompProperties_ZDT4DoT() => compClass = typeof(HediffComp_ZDT4DoT);
    }

    public sealed class HediffComp_ZDT4DoT : HediffComp
    {
        private float damage = 7.5f;
        private Thing buildingTarget;
        private int elapsedTicks;
        private int burnAnimationFrame;

        public void SetDamage(float value) => damage = value;

        public void SetBuildingTarget(Thing target, float value)
        {
            buildingTarget = target;
            damage = value;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            elapsedTicks++;
            Pawn victim = parent?.pawn;
            if (victim != null && elapsedTicks % 3 == 0)
            {
                ImplantVisualEffects.PlayAttachedFrame(
                    victim, "Apogee_ZDT4Burn", burnAnimationFrame, 1.2f, new Vector3(0f, 0.35f, 0f));
                burnAnimationFrame = (burnAnimationFrame + 1) % 8;
            }

            if (elapsedTicks % 60 != 0)
                return;
            if (buildingTarget != null)
            {
                buildingTarget.TakeDamage(new DamageInfo(DamageDefOf.Burn, damage, 100f,
                    instigator: parent?.pawn));
                return;
            }
            if (victim == null)
                return;
            victim.TakeDamage(new DamageInfo(DamageDefOf.EMP, damage * 0.5f, 100f,
                instigator: null));
            victim.TakeDamage(new DamageInfo(DamageDefOf.Burn, damage * 0.5f, 100f,
                instigator: null));
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref damage, "damage", 7.5f);
            Scribe_References.Look(ref buildingTarget, "buildingTarget");
            Scribe_Values.Look(ref elapsedTicks, "elapsedTicks", 0);
            Scribe_Values.Look(ref burnAnimationFrame, "burnAnimationFrame", 0);
        }
    }

    internal static class ImplantVisualEffects
    {
        private sealed class ZDT4ApplicationAnimation
        {
            public Map Map;
            public IntVec3 Position;
            public int Frame;
            public int NextTick;
        }

        private static readonly List<ZDT4ApplicationAnimation> ZDT4ApplicationAnimations = new();

        public static void PlayAttachedFrame(Pawn pawn, string animation, int frame, float scale, Vector3 offset)
        {
            if (pawn.Map == null)
                return;

            FleckDef fleck = DefDatabase<FleckDef>.GetNamed(animation + frame);
            FleckMaker.AttachedOverlay(pawn, fleck, offset, scale, 0f);
        }

        public static void PlayFrame(Pawn pawn, string animation, int frame, float scale)
        {
            if (pawn.Map == null)
                return;

            FleckDef fleck = DefDatabase<FleckDef>.GetNamed(animation + frame);
            FleckMaker.Static(pawn.DrawPos, pawn.Map, fleck, scale);
        }

        public static void PlayHeadFrame(Pawn pawn, string animation, int frame, float scale)
        {
            PlayAttachedFrame(pawn, animation, frame, scale, new Vector3(0f, 0.65f, 0.15f));
        }

        public static void PlayHydroDashTrail(IntVec3 origin, IntVec3 destination, Map map)
        {
            if (map == null)
                return;

            Vector3 start = origin.ToVector3Shifted();
            Vector3 end = destination.ToVector3Shifted();
            float angle = (float)(Math.Atan2(start.z - end.z, end.x - start.x) * 180.0 / Math.PI);
            for (int segment = 0; segment < 8; segment++)
            {
                float fraction = (segment + 0.5f) / 8f;
                Vector3 position = start + (end - start) * fraction;
                FleckDef fleck = DefDatabase<FleckDef>.GetNamed("Apogee_HydroDash" + segment % 5);
                FleckCreationData data = FleckMaker.GetDataStatic(position, map, fleck, 1f);
                data.rotation = angle;
                map.flecks.CreateFleck(data);
            }
        }

        public static void StartZDT4ApplicationAnimation(Map map, IntVec3 position)
        {
            if (map == null)
                return;

            ZDT4ApplicationAnimations.Add(new ZDT4ApplicationAnimation
            {
                Map = map,
                Position = position,
                NextTick = Find.TickManager.TicksGame
            });
        }

        public static void TickZDT4ApplicationAnimations(Map map)
        {
            int now = Find.TickManager.TicksGame;
            for (int i = ZDT4ApplicationAnimations.Count - 1; i >= 0; i--)
            {
                ZDT4ApplicationAnimation animation = ZDT4ApplicationAnimations[i];
                if (animation.Map != map)
                    continue;
                if (animation.Frame >= 5)
                {
                    ZDT4ApplicationAnimations.RemoveAt(i);
                    continue;
                }
                if (now < animation.NextTick)
                    continue;

                FleckDef fleck = DefDatabase<FleckDef>.GetNamed("Apogee_ZDT4Hit" + animation.Frame);
                FleckMaker.Static(animation.Position.ToVector3Shifted(), map, fleck, 1.2f);
                animation.Frame++;
                animation.NextTick = now + 3;
            }
        }

    }

    [StaticConstructorOnStartup]
    internal static class ApogeeHarmony
    {
        static ApogeeHarmony()
        {
            new Harmony("cabakanegra.netizen.apogeeimplants").PatchAll(typeof(ApogeeHarmony).Assembly);
        }
    }

    [HarmonyPatch]
    internal static class PawnKillPatch
    {
        private static System.Reflection.MethodBase TargetMethod() => AccessTools.Method(typeof(Pawn), "Kill");

        private static bool Prefix(Pawn __instance, object[] __args)
        {
            Pawn killer = null;
            if (__args != null)
            {
                foreach (object argument in __args)
                {
                    if (argument is DamageInfo damageInfo)
                    {
                        killer = damageInfo.Instigator as Pawn;
                        if (killer != null)
                            break;
                    }
                }
            }

            if (killer != null && (__instance.RaceProps.Humanlike || __instance.RaceProps.IsMechanoid))
            {
                Hediff flow = killer.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Flow_NeuroReactor);
                if (flow?.TryGetComp<HediffComp_FlowSurge>() is HediffComp_FlowSurge surge)
                {
                    surge.Activate();
                    killer.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtDefOf.Flow_CombatEuphoria);
                }
            }

            return !TandemEmergencyActivation.TryActivate(__instance);
        }
    }

    internal static class TandemEmergencyActivation
    {
        public static bool TryActivate(Pawn pawn)
        {
            Hediff pump = pawn?.health?.hediffSet.GetFirstHediffOfDef(HediffDefOf.Tandem_IsotopePump);
            HediffComp_TandemPump emergency = pump?.TryGetComp<HediffComp_TandemPump>();
            if (emergency == null || !emergency.TryEmergencySave())
                return false;

            Messages.Message("Tandem emergency circuit engaged.", pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            return true;
        }
    }

    [HarmonyPatch]
    internal static class TandemDownedPatch
    {
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Pawn), "Notify_Downed");

        private static void Postfix(Pawn __instance) =>
            TandemEmergencyActivation.TryActivate(__instance);
    }

    [HarmonyPatch(typeof(Map), "MapUpdate")]
    internal static class ZDT4ApplicationAnimationTickPatch
    {
        private static void Postfix(Map __instance) =>
            ImplantVisualEffects.TickZDT4ApplicationAnimations(__instance);
    }

    [HarmonyPatch]
    internal static class MantisHandParryPatch
    {
        private static readonly System.Reflection.FieldInfo StatField =
            AccessTools.Field(typeof(StatWorker), "stat");

        private static System.Reflection.MethodBase TargetMethod()
        {
            StatDef parryStat = DefDatabase<StatDef>.GetNamedSilentFail("MeleeParryChance");
            System.Reflection.MethodBase workerMethod = parryStat?.Worker?.GetType().GetMethod(
                "GetValueUnfinalized",
                AccessTools.all,
                null,
                new[] { typeof(StatRequest), typeof(bool) },
                null);
            return workerMethod ?? AccessTools.Method(
                typeof(StatWorker), "GetValueUnfinalized", new[] { typeof(StatRequest), typeof(bool) });
        }

        private static void Postfix(
            StatWorker __instance,
            StatRequest req,
            ref float __result)
        {
            StatDef stat = StatField?.GetValue(__instance) as StatDef;
            Pawn pawn = req.Pawn;
            if (stat?.defName != "MeleeParryChance" || pawn?.health == null
                || !pawn.health.hediffSet.HasHediff(HediffDefOf.Apogee_MantisHand))
                return;

            __result += 0.25f;
        }
    }

    [HarmonyPatch(typeof(Hediff_Injury), "get_BleedRate")]
    internal static class TandemBleedRatePatch
    {
        private static void Postfix(Hediff_Injury __instance, ref float __result)
        {
            Pawn pawn = __instance.pawn;
            if (pawn == null)
                return;

            if (pawn.health.hediffSet.HasHediff(HediffDefOf.Tandem_BleedClamp))
                __result *= 0.2f;
            else if (pawn.health.hediffSet.HasHediff(HediffDefOf.Tandem_IsotopePump))
                __result *= 0.5f;
        }
    }

    [DefOf]
    internal static class HediffDefOf
    {
        public static HediffDef Apogee_Endoskeleton;
        public static HediffDef Apogee_MantisHand;
        public static HediffDef Apogee_NeuroStimActive;
        public static HediffDef Apogee_NeuroStimBurst;
        public static HediffDef Apogee_OverloadTierOne;
        public static HediffDef Apogee_OverloadTierTwo;
        public static HediffDef Tandem_IsotopePump;
        public static HediffDef Tandem_Adrenaline;
        public static HediffDef Tandem_CircuitEmergency;
        public static HediffDef Tandem_BleedClamp;
        public static HediffDef Flow_NeuroReactor;
        public static HediffDef Flow_Surge;
        public static HediffDef Flow_NeuroExhaustion;
        public static HediffDef THR9_ThermochemicalSplitter;
        public static HediffDef IPU4_LauncherArm;
        public static HediffDef SHOP2_BastionLeg;
        public static HediffDef KSL3_CyberLungs;
        public static HediffDef ASP7_AnalogCoprocessor;
        public static HediffDef ZDT4_DecryptorTransceiver;
        public static HediffDef ZDT4_BurnoutActive;
        public static HediffDef ZDT4_TransceiverOverload;

        static HediffDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HediffDefOf));
    }

    [DefOf]
    internal static class ThoughtDefOf
    {
        public static ThoughtDef Flow_CombatEuphoria;
        public static ThoughtDef Flow_NeuroMigraine;

        static ThoughtDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ThoughtDefOf));
    }
}
