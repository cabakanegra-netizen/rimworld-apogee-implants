using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ApogeeImplants
{
    public sealed class HediffCompProperties_ApogeeCharges : HediffCompProperties
    {
        public int maxCharges = 3;
        public int rechargeTicks = 2400;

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

            readyAtTick = now + 60000;
            recoveryPending = true;
            HealInjuries();
            parent.pawn.health.AddHediff(HediffDefOf.Tandem_Adrenaline);
            parent.pawn.health.AddHediff(HediffDefOf.Tandem_BleedClamp);
            return true;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (recoveryPending && Find.TickManager.TicksGame >= readyAtTick - 55000)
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
            return parent.pawn.health.hediffSet.PartIsMissing(BodyPartDefOf.Head)
                || parent.pawn.health.hediffSet.PartIsMissing(BodyPartDefOf.Brain);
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
        private CompProperties_HydroDash Props => (CompProperties_HydroDash)props;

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
            if (charges == null || !charges.ConsumeCharge())
                return;

            pawn.pather.StopDead();
            pawn.Position = landing;
            pawn.Notify_Teleported();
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
            Pawn pawn = parent.pawn;
            Hediff implant = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_Endoskeleton);
            implant?.TryGetComp<HediffComp_StimOverload>()?.RecordUse();
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Apogee_NeuroStimActive);
            if (existing != null)
                pawn.health.RemoveHediff(existing);
            pawn.health.AddHediff(HediffDefOf.Apogee_NeuroStimActive);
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
            Hediff implant = parent.pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Flow_NeuroReactor);
            implant?.TryGetComp<HediffComp_FlowSurge>()?.Activate();
        }
    }

    [StaticConstructorOnStartup]
    internal static class ApogeeHarmony
    {
        static ApogeeHarmony()
        {
            new Harmony("cabakanegra.netizen.apogeeimplants").PatchAll();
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

            Hediff pump = __instance.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Tandem_IsotopePump);
            HediffComp_TandemPump emergency = pump?.TryGetComp<HediffComp_TandemPump>();
            if (emergency == null || !emergency.TryEmergencySave())
                return true;

            Messages.Message("Tandem emergency circuit engaged.", __instance, MessageTypeDefOf.PositiveEvent, historical: false);
            return false;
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
        public static HediffDef Apogee_NeuroStimActive;
        public static HediffDef Apogee_OverloadTierOne;
        public static HediffDef Apogee_OverloadTierTwo;
        public static HediffDef Tandem_IsotopePump;
        public static HediffDef Tandem_Adrenaline;
        public static HediffDef Tandem_CircuitEmergency;
        public static HediffDef Tandem_BleedClamp;
        public static HediffDef Flow_NeuroReactor;
        public static HediffDef Flow_Surge;
        public static HediffDef Flow_NeuroExhaustion;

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
