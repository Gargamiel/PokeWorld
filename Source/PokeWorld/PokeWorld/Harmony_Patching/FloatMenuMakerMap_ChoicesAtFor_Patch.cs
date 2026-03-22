using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace PokeWorld
{
    class PokemonFloatMenuOptionProvider : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool IgnoreFogged => true;

        public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
        {
            return PokemonFloatMenuProviderUtility.CanControlPokemon(pawn, requireDraftedMaster: true);
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
        {
            foreach (FloatMenuOption option in PokemonFloatMenuProviderUtility.GetAttackOptions(context.FirstSelectedPawn, clickedThing, context))
            {
                yield return option;
            }
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            yield break;
        }

        protected override FloatMenuOption GetSingleOption(FloatMenuContext context)
        {
            return PokemonFloatMenuProviderUtility.GotoLocationOption(context.ClickedCell, context.FirstSelectedPawn);
        }
    }

    static class PokemonFloatMenuProviderUtility
    {
        public static bool CanControlPokemon(Pawn pawn, bool requireDraftedMaster)
        {
            if (pawn == null || !pawn.Spawned || pawn.Faction != Faction.OfPlayer || pawn.InMentalState || pawn.TryGetComp<CompPokemon>() == null)
            {
                return false;
            }

            if (pawn.playerSettings == null || pawn.playerSettings.Master == null)
            {
                return false;
            }

            return !requireDraftedMaster || PokemonMasterUtility.IsPokemonMasterDrafted(pawn);
        }

        public static IEnumerable<FloatMenuOption> GetAttackOptions(Pawn pawn, Thing clickedThing, FloatMenuContext context)
        {
            if (!CanControlPokemon(pawn, requireDraftedMaster: true) || clickedThing == null || !ClickedThingIsAttackTarget(clickedThing, context))
            {
                yield break;
            }

            LocalTargetInfo attackTarg = clickedThing;
            FloatMenuOption rangedOption = GetRangedAttackOption(pawn, attackTarg, context.ClickedCell);
            if (rangedOption != null)
            {
                yield return rangedOption;
            }

            FloatMenuOption meleeOption = GetMeleeAttackOption(pawn, attackTarg, context.ClickedCell);
            if (meleeOption != null)
            {
                yield return meleeOption;
            }
        }

        public static FloatMenuOption GotoLocationOption(IntVec3 clickCell, Pawn pawn)
        {
            if (!CanControlPokemon(pawn, requireDraftedMaster: true) || pawn.Map == null || !clickCell.IsValid || !clickCell.InBounds(pawn.Map))
            {
                return null;
            }

            int numCells = GenRadial.NumCellsInRadius(2.9f);
            for (int i = 0; i < numCells; i++)
            {
                IntVec3 gotoCell = GenRadial.RadialPattern[i] + clickCell;
                if (!gotoCell.Standable(pawn.Map))
                {
                    continue;
                }

                if (gotoCell == pawn.Position)
                {
                    return null;
                }

                if (!pawn.CanReach(gotoCell, PathEndMode.OnCell, Danger.Deadly))
                {
                    return new FloatMenuOption("CannotGoNoPath".Translate(), null);
                }

                if (IntVec3Utility.DistanceTo(clickCell, pawn.playerSettings.Master.Position) > PokemonMasterUtility.GetMasterObedienceRadius(pawn))
                {
                    return new FloatMenuOption("PW_CannotGoTooFarFromMaster".Translate(), null);
                }

                Action action = delegate
                {
                    IntVec3 destination = PokemonRCellFinder.BestOrderedGotoDestNear(gotoCell, pawn);
                    Job job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("PW_PokemonGotoForced"), destination);
                    job.playerForced = true;
                    if (pawn.Map.exitMapGrid.IsExitCell(clickCell))
                    {
                        job.exitMapOnArrival = true;
                    }
                    else if (!pawn.Map.IsPlayerHome && !pawn.Map.exitMapGrid.MapUsesExitGrid && CellRect.WholeMap(pawn.Map).IsOnEdge(clickCell, 3) && pawn.Map.Parent.GetComponent<FormCaravanComp>() != null && MessagesRepeatAvoider.MessageShowAllowed("MessagePlayerTriedToLeaveMapViaExitGrid-" + pawn.Map.uniqueID, 60f))
                    {
                        if (pawn.Map.Parent.GetComponent<FormCaravanComp>().CanFormOrReformCaravanNow)
                        {
                            Messages.Message("MessagePlayerTriedToLeaveMapViaExitGrid_CanReform".Translate(), pawn.Map.Parent, MessageTypeDefOf.RejectInput, historical: false);
                        }
                        else
                        {
                            Messages.Message("MessagePlayerTriedToLeaveMapViaExitGrid_CantReform".Translate(), pawn.Map.Parent, MessageTypeDefOf.RejectInput, historical: false);
                        }
                    }

                    if (pawn.jobs.TryTakeOrderedJob(job))
                    {
                        FleckMaker.Static(destination, pawn.Map, FleckDefOf.FeedbackGoto);
                    }
                };

                return new FloatMenuOption("GoHere".Translate(), action, MenuOptionPriority.GoHere)
                {
                    autoTakeable = true,
                    autoTakeablePriority = 10f
                };
            }

            return null;
        }

        private static bool ClickedThingIsAttackTarget(Thing clickedThing, FloatMenuContext context)
        {
            foreach (LocalTargetInfo target in GenUI.TargetsAt(context.clickPosition, TargetingParameters.ForAttackAny(), thingsOnly: true))
            {
                if (target.Thing == clickedThing)
                {
                    return true;
                }
            }

            return false;
        }

        private static FloatMenuOption GetMeleeAttackOption(Pawn pawn, LocalTargetInfo attackTarg, IntVec3 clickCell)
        {
            string failStr;
            Action meleeAct = PokemonFloatMenuUtility.GetMeleeAttackAction(pawn, attackTarg, out failStr);
            Pawn targetPawn = attackTarg.Thing as Pawn;
            string label = targetPawn == null || !targetPawn.Downed ? "MeleeAttack".Translate(attackTarg.Thing.Label, attackTarg.Thing) : "MeleeAttackToDeath".Translate(attackTarg.Thing.Label, attackTarg.Thing);
            MenuOptionPriority priority = !attackTarg.HasThing || !pawn.HostileTo(attackTarg.Thing) ? MenuOptionPriority.VeryLow : MenuOptionPriority.AttackEnemy;
            FloatMenuOption option = new FloatMenuOption(string.Empty, null, priority, null, attackTarg.Thing);
            if (meleeAct == null)
            {
                label = label + ": " + failStr.CapitalizeFirst();
            }
            else if (IntVec3Utility.DistanceTo(clickCell, pawn.playerSettings.Master.Position) > PokemonMasterUtility.GetMasterObedienceRadius(pawn))
            {
                label = "PW_CannotAttackTooFarFromMaster".Translate();
            }
            else
            {
                option.autoTakeable = !attackTarg.HasThing || attackTarg.Thing.HostileTo(Faction.OfPlayer);
                option.autoTakeablePriority = 30f;
                option.action = delegate
                {
                    FleckMaker.Static(attackTarg.Thing.DrawPos, attackTarg.Thing.Map, FleckDefOf.FeedbackMelee);
                    meleeAct();
                };
            }

            option.Label = label;
            return option;
        }

        private static FloatMenuOption GetRangedAttackOption(Pawn pawn, LocalTargetInfo attackTarg, IntVec3 clickCell)
        {
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null || comp.moveTracker == null || !PokemonAttackGizmoUtility.CanUseAnyRangedVerb(pawn))
            {
                return null;
            }

            string failStr;
            Action rangedAct = PokemonFloatMenuUtility.GetRangedAttackAction(pawn, attackTarg, out failStr);
            string label = "FireAt".Translate(attackTarg.Thing.Label, attackTarg.Thing);
            FloatMenuOption option = new FloatMenuOption(string.Empty, null, MenuOptionPriority.High, null, attackTarg.Thing);
            if (rangedAct == null)
            {
                label = label + ": " + failStr;
            }
            else if (IntVec3Utility.DistanceTo(clickCell, pawn.playerSettings.Master.Position) > PokemonMasterUtility.GetMasterObedienceRadius(pawn))
            {
                label = "PW_CannotGoTooFarFromMaster".Translate();
            }
            else
            {
                option.autoTakeable = !attackTarg.HasThing || attackTarg.Thing.HostileTo(Faction.OfPlayer);
                option.autoTakeablePriority = 40f;
                option.action = delegate
                {
                    FleckMaker.Static(attackTarg.Thing.DrawPos, attackTarg.Thing.Map, FleckDefOf.FeedbackShoot);
                    rangedAct();
                };
            }

            option.Label = label;
            return option;
        }
    }

    [HarmonyPatch(typeof(FloatMenuMakerMap), "Init")]
    class FloatMenuMakerMap_ChoicesAtFor_Patch
    {
        private static readonly FieldInfo ProvidersField = AccessTools.Field(typeof(FloatMenuMakerMap), "providers");
        private static readonly FloatMenuOptionProvider PokemonProvider = new PokemonFloatMenuOptionProvider();

        public static void Postfix()
        {
            if (ProvidersField == null)
            {
                return;
            }

            IList providers = ProvidersField.GetValue(null) as IList;
            if (providers == null)
            {
                return;
            }

            foreach (object provider in providers)
            {
                if (provider is PokemonFloatMenuOptionProvider)
                {
                    return;
                }
            }

            providers.Add(PokemonProvider);
        }
    }
}
