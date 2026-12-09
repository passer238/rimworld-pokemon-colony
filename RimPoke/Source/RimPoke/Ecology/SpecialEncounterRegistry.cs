using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimPoke
{
    public static class SpecialEncounterRegistry
    {
        public static bool HasDirectTrial(PokemonHabitatDef target)
        {
            return target != null && !target.CanMigrate && !target.IsFossil && target.specialTemplate != PokemonSpecialTemplate.None
                && target.specialTemplate != PokemonSpecialTemplate.Evolution;
        }

        public static bool HasUncaughtDescendant(PokemonHabitatDef target)
        {
            var game = GameComponent_RimPoke.Instance;
            var pending = new List<ThingDef> { target.species };
            var visited = new HashSet<ThingDef>();
            for (int i = 0; i < pending.Count; i++)
            {
                ThingDef species = pending[i];
                if (!visited.Add(species)) continue;
                if (species != target.species && !game.IsCaught(species.defName)) return true;
                var props = species.GetCompProperties<CompProperties_Pokemon>();
                if (props == null) continue;
                var names = props.levelEvolutions.Select(rule => rule.targetDefName)
                    .Concat(props.stoneEvolutions.Select(rule => rule.targetDefName))
                    .Concat(new[] { props.evolvesToDefName });
                foreach (string name in names)
                {
                    PokemonHabitatDef descendant = PokemonHabitatCatalog.Find(name);
                    if (descendant != null) pending.Add(descendant.species);
                }
            }
            return false;
        }

        public static string Eligibility(PokemonHabitatDef target, bool paidTrial)
        {
            if (!HasDirectTrial(target)) return PokemonEcologyDirector.Text("EvolutionOnly");
            var gc = GameComponent_RimPoke.Instance;
            if (gc == null) return PokemonEcologyDirector.Text("NeedHome");
            string name = target.species.defName;
            if (gc.IsCaught(name) && !(paidTrial && HasUncaughtDescendant(target)))
                return PokemonEcologyDirector.Text("SpecialCaught");
            if (gc.ecology.pending.Any(thing => thing is Thing_FilledPokeBall &&
                ((Thing_FilledPokeBall)thing).ContainedPawn != null && ((Thing_FilledPokeBall)thing).ContainedPawn.def == target.species))
                return PokemonEcologyDirector.Text("AlreadyPending");
            PokemonSpecialEncounter record = gc.ecology.specialEncounters.Find(e => e.species == name);
            if (record == null) return null;
            if (record.siteId >= 0 || record.pawnId >= 0) return PokemonEcologyDirector.Text("AlreadyEncounter");
            int left = record.readyTick - PokemonEcologyDirector.Now;
            return left > 0 ? PokemonEcologyDirector.Text("Cooldown", left.ToStringTicksToPeriod()) : null;
        }

        private static PokemonSpecialEncounter Begin(PokemonHabitatDef target)
        {
            var list = PokemonEcologyDirector.State.specialEncounters;
            string name = target.species.defName;
            var encounter = list.Find(e => e.species == name);
            if (encounter == null)
            {
                encounter = new PokemonSpecialEncounter { species = name };
                list.Add(encounter);
            }
            encounter.readyTick = PokemonEcologyDirector.Now + PokemonSurveyService.Rules.specialCooldown;
            return encounter;
        }

        public static void RecordSite(PokemonHabitatDef target, int siteId)
        {
            Begin(target).siteId = siteId;
        }

        public static void RecordPawn(PokemonHabitatDef target, Pawn pawn)
        {
            var record = Begin(target);
            record.pawnId = pawn.thingIDNumber;
            record.daysActiveUntil = PokemonEcologyDirector.Now + PokemonEcologyDirector.Day * 3;
        }

        public static List<PokemonHabitatDef> LegacyPool(PokemonSpecialTemplate? template = null)
        {
            return PokemonHabitatCatalog.All.Where(d => HasDirectTrial(d) &&
                (template.HasValue ? d.specialTemplate == template.Value
                    : d.category == PokemonAcquisitionCategory.Legendary)
                && Eligibility(d, false) == null).ToList();
        }

        public static string TrialName(PokemonHabitatDef target)
        {
            return PokemonEcologyDirector.Text("Trial" + target.specialTemplate);
        }

        public static WeatherDef TrialWeather(PokemonHabitatDef target)
        {
            if (target.specialTemplate != PokemonSpecialTemplate.Weather) return null;
            var legacy = PokemonLegendQuestHelper.Routes.FirstOrDefault(route => route.kindDefName == target.kind.defName);
            string weather = legacy != null ? legacy.weatherDefName : target.species.defName == "PKC_Groudon" ? "Clear" : "RainyThunderstorm";
            return DefDatabase<WeatherDef>.GetNamedSilentFail(weather);
        }

        public static void ApplyChallenge(PokemonHabitatDef target, Pawn pawn, Map map, bool field)
        {
            WeatherDef weather = TrialWeather(target);
            if (weather != null) map.weatherManager.TransitionTo(weather);
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (target.specialTemplate == PokemonSpecialTemplate.Guardian || target.specialTemplate == PokemonSpecialTemplate.Ruin)
                comp.ApplyAlphaPromotion(pawn, false);
            if (target.specialTemplate == PokemonSpecialTemplate.Celestial || target.specialTemplate == PokemonSpecialTemplate.Paradox)
            {
                if (pawn.mindState != null && pawn.mindState.mentalStateHandler != null)
                    pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter);
            }
            if (field) comp.SetIvByIndex(Rand.Range(0, 6), 31);
            FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), map, 2.8f);
        }

        public static List<ThingDefCountClass> TrialCost(PokemonHabitatDef target, bool field)
        {
            var rules = PokemonSurveyService.Rules;
            var cost = PokemonSurveyService.Price(field ? rules.specialSiteCost : rules.beaconCost);
            ThingDef item = null;
            switch (target.specialTemplate)
            {
                case PokemonSpecialTemplate.Weather: item = DefDatabase<ThingDef>.GetNamed("PKC_SitrusBerry"); break;
                case PokemonSpecialTemplate.Guardian: item = DefDatabase<ThingDef>.GetNamed("PKC_GreatBall"); break;
                case PokemonSpecialTemplate.Ruin: item = ThingDefOf.Gold; break;
                case PokemonSpecialTemplate.Celestial: item = ThingDefOf.Plasteel; break;
                case PokemonSpecialTemplate.Mythical: item = DefDatabase<ThingDef>.GetNamed("PKC_LumBerry"); break;
                case PokemonSpecialTemplate.Ultra: item = DefDatabase<ThingDef>.GetNamed("PKC_BeastBall"); break;
                case PokemonSpecialTemplate.Paradox: item = ThingDefOf.Uranium; break;
                case PokemonSpecialTemplate.Gift: item = DefDatabase<ThingDef>.GetNamed("PKC_PokeCurry"); break;
            }
            if (item != null) cost.Add(new ThingDefCountClass(item, field ? 1 : 3));
            return cost;
        }

        public static string CheckHome(Map map, PokemonHabitatDef target)
        {
            if (!PokemonEcologyDirector.Enabled || !RimPokeMod.Settings.enableSpecialSpeciesHomePath)
                return PokemonEcologyDirector.Text("Disabled");
            if (!PokemonEcologyDirector.Home(map)) return PokemonEcologyDirector.Text("NeedHome");
            if (!HasDirectTrial(target)) return PokemonEcologyDirector.Text("EvolutionOnly");
            if (!PokemonEcologyDefOf.PKC_LegendarySignalResearch.IsFinished)
                return PokemonEcologyDirector.Text("Research", PokemonEcologyDefOf.PKC_LegendarySignalResearch.LabelCap);
            if (!PokemonSurveyService.HasBuilding(map, PokemonEcologyDefOf.PKC_LegendaryBeacon, true))
                return PokemonEcologyDirector.Text("PowerBuilding", PokemonEcologyDefOf.PKC_LegendaryBeacon.LabelCap);
            if (!PokemonSurveyService.HasPermit(target)) return PokemonEcologyDirector.Text("NeedPermit");
            string blocked = Eligibility(target, true);
            if (blocked != null) return blocked;
            if (target.specialTemplate != PokemonSpecialTemplate.Gift && PokemonEcologyDirector.Slots(map) <= 0)
                return PokemonEcologyDirector.Text("Capacity");
            return PokemonSurveyService.MissingCost(map, TrialCost(target, false));
        }

        public static bool TryHome(Map map, PokemonHabitatDef target, out string reason)
        {
            reason = CheckHome(map, target);
            if (reason != null) return false;
            bool gift = target.specialTemplate == PokemonSpecialTemplate.Gift;
            IntVec3 cell = IntVec3.Invalid;
            if (!gift && !PokemonEcologyDirector.Entry(map, out cell, true))
                return PokemonEcologyDirector.Reject("NoSpecialEntrance", out reason);
            List<ThingDefCountClass> cost = TrialCost(target, false);
            if (!PokemonSurveyService.Pay(map, cost, out reason)) return false;

            Pawn pawn;
            if (gift)
            {
                pawn = PokemonEcologyDirector.NewWild(target, map, 15);
                if (!PokemonPassiveCaptureService.Deliver(pawn, map, DefDatabase<ThingDef>.GetNamed("PKC_GreatBall"), false))
                    pawn = null;
                if (pawn != null) Begin(target);
            }
            else
            {
                pawn = PokemonEcologyDirector.Spawn(target, map, cell, 48 + target.researchTier * 4, 3 * PokemonEcologyDirector.Day);
                if (pawn != null)
                {
                    RecordPawn(target, pawn);
                    ApplyChallenge(target, pawn, map, false);
                }
            }
            if (pawn == null)
            {
                PokemonSurveyService.Refund(cost, map);
                return PokemonEcologyDirector.Reject("SpawnFailed", out reason);
            }
            PokemonSurveyService.SpendPermit(target);
            Find.LetterStack.ReceiveLetter(TrialName(target),
                PokemonEcologyDirector.Text(gift ? "GiftDone" : "SpecialArrived", target.species.LabelCap),
                LetterDefOf.PositiveEvent, pawn.Spawned ? new LookTargets(pawn) : new LookTargets());
            return true;
        }

        public static void Tick()
        {
            var list = PokemonEcologyDirector.State.specialEncounters;
            if (list.Count == 0) return;
            int now = PokemonEcologyDirector.Now;
            var world = Find.WorldObjects.AllWorldObjects;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var encounter = list[i];
                if (encounter.siteId >= 0 && !world.Any(w => w.ID == encounter.siteId))
                    encounter.siteId = -1;
                if (encounter.pawnId >= 0 && !Find.Maps.Any(map => map.mapPawns.AllPawnsSpawned.Any(pawn =>
                    pawn.thingIDNumber == encounter.pawnId && !pawn.Dead && pawn.Faction != Faction.OfPlayer)))
                    encounter.pawnId = -1;
                if (encounter.siteId < 0 && encounter.pawnId < 0 && now >= encounter.readyTick) list.RemoveAt(i);
            }
        }
    }
}
