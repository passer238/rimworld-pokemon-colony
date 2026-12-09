using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public static class PokemonSurveyService
    {
        public const int StationQueueSize = 3;
        public static PokemonEcologyRulesDef Rules { get { return PokemonEcologyDefOf.PKC_EcologyRules; } }

        public static PokemonSurveyStatus Status(PokemonHabitatDef target)
        {
            var game = GameComponent_RimPoke.Instance;
            string species = target.species.defName;
            var record = game.ecology.Record(species);
            var status = record == null ? PokemonSurveyStatus.Unknown : record.status;
            return game.IsSeen(species) && status < PokemonSurveyStatus.Located ? PokemonSurveyStatus.Located : status;
        }

        public static bool HasPermit(PokemonHabitatDef target)
        {
            var record = PokemonEcologyDirector.State.Record(target.species.defName);
            return record != null && record.permits > 0;
        }

        public static void AddPermit(PokemonHabitatDef target)
        {
            var record = PokemonEcologyDirector.State.Record(target.species.defName, true);
            record.status = PokemonSurveyStatus.Tracked;
            record.permits = Math.Min(3, record.permits + 1);
        }

        public static void SpendPermit(PokemonHabitatDef target)
        {
            PokemonEcologyDirector.State.Record(target.species.defName).permits--;
        }

        public static bool HasBuilding(Map map, ThingDef def, bool needsPower = false)
        {
            if (!PokemonEcologyDirector.Home(map) || def == null) return false;
            return map.listerThings.ThingsOfDef(def).Any(thing => thing.Spawned && thing.Faction == Faction.OfPlayer
                && (!needsPower || thing.TryGetComp<CompPowerTrader>() != null && thing.TryGetComp<CompPowerTrader>().PowerOn));
        }

        public static List<ThingDefCountClass> Price(IEnumerable<ThingDefCountClass> baseCost)
        {
            float factor = RimPokeMod.Settings.ecologyDifficulty == EcologyDifficulty.Collector ? 0.7f
                : RimPokeMod.Settings.ecologyDifficulty == EcologyDifficulty.Natural ? 1.25f : 1f;
            return baseCost.Select(item => new ThingDefCountClass(item.thingDef, Mathf.Max(1, Mathf.CeilToInt(item.count * factor)))).ToList();
        }

        public static string PriceLabel(IEnumerable<ThingDefCountClass> cost)
        {
            return string.Join(" · ", cost.Select(item => item.thingDef.LabelCap + " ×" + item.count).ToArray());
        }

        private static bool Available(Thing thing)
        {
            return thing.Spawned && !thing.IsForbidden(Faction.OfPlayer) && !thing.Position.Fogged(thing.Map)
                && thing.Position.InBounds(thing.Map) && thing.IsInAnyStorage();
        }

        public static string MissingCost(Map map, IEnumerable<ThingDefCountClass> price)
        {
            foreach (var bill in price.GroupBy(item => item.thingDef))
            {
                int required = bill.Sum(item => item.count);
                int available = map.listerThings.ThingsOfDef(bill.Key).Where(Available).Sum(thing => thing.stackCount);
                if (available < required)
                    return PokemonEcologyDirector.Text("Missing", bill.Key.LabelCap, required, available);
            }
            return null;
        }

        public static bool Pay(Map map, IEnumerable<ThingDefCountClass> price, out string reason)
        {
            reason = MissingCost(map, price);
            if (reason != null) return false;
            foreach (var bill in price.GroupBy(item => item.thingDef))
            {
                int remaining = bill.Sum(item => item.count);
                var stacks = map.listerThings.ThingsOfDef(bill.Key).Where(Available).ToList();
                foreach (Thing stack in stacks)
                {
                    int used = Math.Min(stack.stackCount, remaining);
                    stack.SplitOff(used).Destroy(DestroyMode.Vanish);
                    remaining -= used;
                    if (remaining == 0) break;
                }
            }
            return true;
        }

        public static void Refund(IEnumerable<ThingDefCountClass> price, Map map)
        {
            if (price == null) return;
            foreach (var item in price)
            {
                if (item.thingDef == null) continue;
                int left = item.count;
                while (left > 0)
                {
                    Thing stack = ThingMaker.MakeThing(item.thingDef);
                    stack.stackCount = Math.Min(left, item.thingDef.stackLimit);
                    left -= stack.stackCount;
                    if (PokemonEcologyDirector.Home(map) && GenPlace.TryPlaceThing(stack, map.Center, map, ThingPlaceMode.Near)) continue;
                    PokemonEcologyDirector.State.pending.TryAdd(stack);
                }
            }
        }

        public static IReadOnlyList<PokemonHabitatDef> RegionPool(string biome, PokemonHabitatTag tag)
        {
            if (!string.IsNullOrEmpty(biome))
                return PokemonHabitatCatalog.InBiome(biome);
            return PokemonHabitatCatalog.WithTag(tag);
        }

        public static int Scout(Map map, string biome, PokemonHabitatTag tag, int seed)
        {
            bool specialResearch = PokemonEcologyDefOf.PKC_LegendarySignalResearch.IsFinished;
            var candidates = RegionPool(biome, tag).Where(d =>
                (d.CanMigrate || specialResearch && SpecialEncounterRegistry.HasDirectTrial(d))
                && Status(d) < PokemonSurveyStatus.Located).ToList();
            if (candidates.Count == 0) return 0;

            var random = new System.Random(seed);
            int limit = Math.Min(candidates.Count, random.Next(3, specialResearch ? 9 : 7));
            // Resolve some previous rumors on every pass, even where the pool is still large.
            var rumors = candidates.Where(d => Status(d) == PokemonSurveyStatus.Rumored).ToList();
            for (int i = 0; i < limit; i++)
            {
                var pool = i % 2 == 0 && rumors.Count > 0 ? rumors : candidates;
                var target = pool[random.Next(pool.Count)];
                PokemonEcologyDirector.State.Raise(target.species.defName, Status(target) == PokemonSurveyStatus.Rumored
                    ? PokemonSurveyStatus.Located : PokemonSurveyStatus.Rumored);
                candidates.Remove(target);
                rumors.Remove(target);
            }
            Messages.Message(PokemonEcologyDirector.Text("ScoutDone", limit), MessageTypeDefOf.PositiveEvent);
            return limit;
        }

        public static List<ThingDefCountClass> Cost(EcologyMissionKind kind)
        {
            switch (kind)
            {
                case EcologyMissionKind.ScoutRegion: return Price(Rules.scoutCost);
                case EcologyMissionKind.TrackSpecies: return Price(Rules.trackCost);
                case EcologyMissionKind.LureMigration: return Price(Rules.lureCost);
                default: return Price(Rules.specialSurveyCost);
            }
        }

        public static int Duration(EcologyMissionKind kind, PokemonHabitatDef target)
        {
            int ticks = kind == EcologyMissionKind.ScoutRegion ? Rules.scoutTicks
                : kind == EcologyMissionKind.TrackSpecies ? Rules.trackTicks
                : kind == EcologyMissionKind.LureMigration ? Rules.lureTicks : Rules.specialSurveyTicks;
            if (kind == EcologyMissionKind.TrackSpecies && target != null && target.IsRareRegular) ticks += 15000;
            return Math.Max(2500, Mathf.RoundToInt(ticks / PokemonEcologyDirector.Pace));
        }

        public static PokemonEcologyMission NextResearch(Map map)
        {
            return PokemonEcologyDirector.State.missions.FirstOrDefault(m => m.mapId == map.uniqueID && m.workRemaining > 0f);
        }

        public static string Check(Map map, EcologyMissionKind kind, PokemonHabitatDef target, string biome, PokemonHabitatTag tag)
        {
            if (!PokemonEcologyDirector.Enabled) return PokemonEcologyDirector.Text("Disabled");
            if (!PokemonEcologyDirector.Home(map)) return PokemonEcologyDirector.Text("NeedHome");
            var research = kind == EcologyMissionKind.SpecialInvestigation
                ? PokemonEcologyDefOf.PKC_LegendarySignalResearch : PokemonEcologyDefOf.PKC_EcologyObservation;
            if (!research.IsFinished) return PokemonEcologyDirector.Text("Research", research.LabelCap);
            if (!HasBuilding(map, PokemonEcologyDefOf.PKC_EcologyStation))
                return PokemonEcologyDirector.Text("Building", PokemonEcologyDefOf.PKC_EcologyStation.LabelCap);
            var missions = PokemonEcologyDirector.State.missions;
            if (missions.Count(m => m.mapId == map.uniqueID) >= StationQueueSize)
                return PokemonEcologyDirector.Text("QueueFull", StationQueueSize);
            if (kind == EcologyMissionKind.ScoutRegion)
            {
                if (!RegionPool(biome, tag).Any(d => Status(d) < PokemonSurveyStatus.Located
                    && (d.CanMigrate || PokemonEcologyDefOf.PKC_LegendarySignalResearch.IsFinished
                        && SpecialEncounterRegistry.HasDirectTrial(d))))
                    return PokemonEcologyDirector.Text("NoClues");
                if (missions.Any(m => m.kind == kind && m.region == biome && m.tag == tag))
                    return PokemonEcologyDirector.Text("AlreadyRunning");
                return MissingCost(map, Cost(kind));
            }
            if (target == null) return PokemonEcologyDirector.Text("SelectTarget");
            if (target.IsFossil) return PokemonEcologyDirector.Text("FossilOnly");
            if (kind == EcologyMissionKind.SpecialInvestigation)
            {
                if (!SpecialEncounterRegistry.HasDirectTrial(target)) return PokemonEcologyDirector.Text("EvolutionOnly");
            }
            else if (!target.CanMigrate) return PokemonEcologyDirector.Text("OrdinaryOnly");
            if (Status(target) < PokemonSurveyStatus.Rumored) return PokemonEcologyDirector.Text("NeedClue");
            string species = target.species.defName;
            if (missions.Any(m => m.species == species && m.kind == kind))
                return PokemonEcologyDirector.Text("AlreadyRunning");
            PokemonSurveyRecord record = PokemonEcologyDirector.State.Record(species);
            if (kind == EcologyMissionKind.LureMigration)
            {
                if (record == null || record.permits <= 0) return PokemonEcologyDirector.Text("NeedPermit");
                if (record.lureReady > PokemonEcologyDirector.Now)
                    return PokemonEcologyDirector.Text("Cooldown", (record.lureReady - PokemonEcologyDirector.Now).ToStringTicksToPeriod());
            }
            else if (record != null && record.permits >= 3)
                return PokemonEcologyDirector.Text("PermitFull");
            return MissingCost(map, Cost(kind));
        }

        public static bool Start(Map map, EcologyMissionKind kind, PokemonHabitatDef target, string biome,
            PokemonHabitatTag tag, out string reason)
        {
            reason = Check(map, kind, target, biome, tag);
            if (reason != null) return false;
            var price = Cost(kind);
            if (!Pay(map, price, out reason)) return false;
            string species = target == null ? null : target.species.defName;
            var mission = new PokemonEcologyMission
            {
                id = PokemonEcologyDirector.State.NewMissionId(), mapId = map.uniqueID,
                species = species, region = biome, tag = tag, kind = kind, status = EcologyMissionStatus.Running,
                start = PokemonEcologyDirector.Now, finish = PokemonEcologyDirector.Now + Duration(kind, target), seed = Rand.Int,
                cost = price
            };
            if (kind == EcologyMissionKind.LureMigration)
                SpendPermit(target);
            else
                mission.workRemaining = mission.workTotal = Duration(kind, target) * 0.40f;
            PokemonEcologyDirector.State.missions.Add(mission);
            return true;
        }

        public static void Cancel(PokemonEcologyMission mission, Map home)
        {
            if (!PokemonEcologyDirector.State.missions.Remove(mission)) return;
            mission.status = EcologyMissionStatus.Cancelled;
            if (mission.kind == EcologyMissionKind.LureMigration)
            {
                PokemonHabitatDef target = PokemonHabitatCatalog.Find(mission.species);
                if (target != null) AddPermit(target);
            }
            Refund(mission.cost, home);
        }

        private static bool FinishLure(Map map, PokemonEcologyMission mission, PokemonHabitatDef target)
        {
            if (!PokemonEcologyDirector.Enabled || PokemonEcologyDirector.Slots(map) <= 0)
                return false;
            IntVec3 entry;
            if (!PokemonEcologyDirector.Entry(map, out entry, true))
                return false;
            var record = PokemonEcologyDirector.State.Record(mission.species, true);
            float roll = (float)new System.Random(mission.seed).NextDouble();
            if (PokemonEncounterSelector.LureSucceeds(roll, Rules.lureChance, record.lureFailures))
            {
                Pawn pawn = PokemonEcologyDirector.Spawn(target, map, entry, stay: 2 * PokemonEcologyDirector.Day);
                if (pawn == null) return false;
                record.lureFailures = 0;
                Messages.Message(PokemonEcologyDirector.Text("LureDone", target.species.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                record.lureFailures++;
                Messages.Message(PokemonEcologyDirector.Text("LureMiss", target.species.LabelCap, record.lureFailures), MessageTypeDefOf.NeutralEvent);
            }
            record.lureReady = PokemonEcologyDirector.Now + Mathf.RoundToInt(Rules.lureCooldown /
                (RimPokeMod.Settings.ecologyDifficulty == EcologyDifficulty.Collector ? 1.5f : 1f));
            return true;
        }

        public static string WaitingReason(Map map)
        {
            if (!PokemonEcologyDirector.Enabled) return PokemonEcologyDirector.Text("Disabled");
            return PokemonEcologyDirector.Slots(map) <= 0 ? PokemonEcologyDirector.Text("Capacity")
                : PokemonEcologyDirector.Text("NoEntrance");
        }

        public static void Tick()
        {
            var state = PokemonEcologyDirector.State;
            for (int i = state.missions.Count - 1; i >= 0; i--)
            {
                var mission = state.missions[i];
                if (mission == null)
                {
                    state.missions.RemoveAt(i);
                    continue;
                }
                Map home = Find.Maps.Find(m => m.uniqueID == mission.mapId && m.IsPlayerHome);
                if (home == null || !HasBuilding(home, PokemonEcologyDefOf.PKC_EcologyStation))
                {
                    Cancel(mission, home ?? Find.AnyPlayerHomeMap);
                    Messages.Message(PokemonEcologyDirector.Text("SurveyRefund"), MessageTypeDefOf.NeutralEvent);
                    continue;
                }
                PokemonHabitatDef target = PokemonHabitatCatalog.Find(mission.species);
                if (target != null && target.IsFossil)
                {
                    Cancel(mission, home);
                    Messages.Message(PokemonEcologyDirector.Text("FossilRefund"), MessageTypeDefOf.NeutralEvent);
                    continue;
                }
                if (mission.workTotal > 0f ? mission.workRemaining > 0f : PokemonEcologyDirector.Now < mission.finish) continue;
                if (mission.kind != EcologyMissionKind.ScoutRegion && target == null)
                {
                    Cancel(mission, home);
                    continue;
                }
                if (mission.kind == EcologyMissionKind.LureMigration)
                {
                    if (!FinishLure(home, mission, target))
                    {
                        mission.status = EcologyMissionStatus.Waiting;
                        continue;
                    }
                }
                else if (mission.kind == EcologyMissionKind.ScoutRegion)
                {
                    if (Scout(home, mission.region, mission.tag, mission.seed) == 0)
                    {
                        Cancel(mission, home);
                        continue;
                    }
                }
                else
                {
                    AddPermit(target);
                    if (mission.kind == EcologyMissionKind.SpecialInvestigation)
                        Find.LetterStack.ReceiveLetter(PokemonEcologyDirector.Text("SpecialReport"),
                            PokemonEcologyDirector.Text("TrackDone", target.species.LabelCap), LetterDefOf.PositiveEvent);
                    else Messages.Message(PokemonEcologyDirector.Text("TrackDone", target.species.LabelCap), MessageTypeDefOf.PositiveEvent);
                }
                mission.status = EcologyMissionStatus.Completed;
                state.missions.RemoveAt(i);
            }
        }
    }
}
