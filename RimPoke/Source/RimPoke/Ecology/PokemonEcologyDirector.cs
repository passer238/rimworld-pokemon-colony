using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public static class PokemonEcologyDirector
    {
        private static readonly string[][] seasonalThemes =
        {
            new[] { "PKC_Butterfree", "PKC_Florges", "PKC_Kirlia", "PKC_Mareep", "PKC_Eevee" },
            new[] { "PKC_Growlithe", "PKC_Psyduck", "PKC_Dratini", "PKC_Miltank", "PKC_Pikachu" },
            new[] { "PKC_Gastly", "PKC_Murkrow", "PKC_Roselia", "PKC_Gible", "PKC_Eevee" },
            new[] { "PKC_Snorunt", "PKC_Lapras", "PKC_Glaceon", "PKC_Beldum", "PKC_Larvitar" }
        };

        public static int Now { get { return Find.TickManager.TicksGame; } }
        public static PokemonEcologyState State { get { return GameComponent_RimPoke.Instance.ecology; } }
        public static bool Enabled { get { return RimPokeMod.Settings.enableEcologyDirector; } }
        public static int Day { get { return GenDate.TicksPerDay; } }

        public static string Text(string key, params NamedArgument[] args)
        {
            return ("PKC_Eco" + key).Translate(args);
        }

        public static bool Reject(string key, out string reason, params NamedArgument[] args)
        {
            reason = Text(key, args);
            return false;
        }

        public static float Pace
        {
            get
            {
                RimPokeSettings settings = RimPokeMod.Settings;
                float mode = settings.ecologyDifficulty == EcologyDifficulty.Natural ? 0.72f
                    : settings.ecologyDifficulty == EcologyDifficulty.Collector ? 1.5f : 1f;
                return Mathf.Clamp(settings.surveySpeedMultiplier, 0.5f, 3f) * mode;
            }
        }

        public static bool Home(Map map)
        {
            return map != null && map.IsPlayerHome && Find.Maps.Contains(map);
        }

        public static int Slots(Map map)
        {
            if (map == null) return 0;
            int capacity = Mathf.Clamp(RimPokeMod.Settings.maxWildPokemonOnHomeMap, 4, 40);
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (!pawn.Dead && pawn.Faction == null && pawn.TryGetComp<CompPokemon>() != null) capacity--;
            }
            return Math.Max(0, capacity);
        }

        public static bool Entry(Map map, out IntVec3 cell, bool allowInterior = false)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;
            Pawn anchor = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => !p.Downed);
            Predicate<IntVec3> legal = c => c.Standable(map) && !c.Roofed(map)
                && (anchor == null || map.reachability.CanReach(anchor.Position, c, Verse.AI.PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors)));
            if (RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, legal))
                return true;
            return allowInterior && anchor != null
                && CellFinder.TryFindRandomCellNear(anchor.Position, map, 24, legal, out cell);
        }

        public static Pawn NewWild(PokemonHabitatDef habitat, Map map, int level = 0)
        {
            return NewWild(habitat.kind, map, level);
        }

        public static Pawn NewWild(PawnKindDef kind, Map map, int level = 0)
        {
            PawnGenerationRequest request = new PawnGenerationRequest(
                kind, null, PawnGenerationContext.NonPlayer, map.Tile,
                false, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            CompPokemon comp = pawn == null ? null : pawn.TryGetComp<CompPokemon>();
            if (comp != null && level > 0) comp.level = level;
            return pawn;
        }

        public static Pawn Spawn(PokemonHabitatDef habitat, Map map, IntVec3 cell, int level = 0, int stay = 0)
        {
            Pawn pawn = NewWild(habitat, map, level);
            if (pawn == null) return null;
            GenSpawn.Spawn(pawn, cell, map, WipeMode.Vanish);
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (stay > 0 && comp != null) comp.ecologyDepartureTick = Now + stay;
            return pawn;
        }

        public static void TickVisitors(Map map)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = pawns[i];
                if (pawn.Dead || pawn.Faction != null || pawn.Downed) continue;
                CompPokemon comp = pawn.TryGetComp<CompPokemon>();
                if (comp != null && comp.ecologyDepartureTick > 0 && Now >= comp.ecologyDepartureTick)
                {
                    pawn.ExitMap(false, Rot4.Invalid);
                }
            }
        }

        public static List<PokemonHabitatDef> MigrationPool(Map map, bool foreign, bool outbreak,
            Dictionary<string, int> exclusions = null)
        {
            string biome = map.Biome.defName;
            IReadOnlyList<PokemonHabitatDef> source = foreign
                ? PokemonHabitatCatalog.Regular : PokemonHabitatCatalog.InBiome(biome);
            float temperature = map.mapTemperature.OutdoorTemp;
            bool badWeather = map.weatherManager.curWeather != null && map.weatherManager.curWeather.snowRate > 0.7f;
            List<PokemonHabitatDef> result = new List<PokemonHabitatDef>();
            foreach (PokemonHabitatDef def in source)
            {
                string reason = null;
                if (!def.CanMigrate) reason = "special";
                else if (foreign && def.WeightIn(biome) > 0f) reason = "native";
                else if (outbreak && def.Pokemon.evolutionStage > 2) reason = "evolution stage";
                else if (foreign && badWeather && !def.habitatTags.Contains(PokemonHabitatTag.Snow)) reason = "weather";
                else if (temperature < def.species.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin) - 8
                    || temperature > def.species.GetStatValueAbstract(StatDefOf.ComfyTemperatureMax) + 8) reason = "temperature";
                if (reason == null) result.Add(def);
                else if (exclusions != null)
                {
                    int count;
                    exclusions.TryGetValue(reason, out count);
                    exclusions[reason] = count + 1;
                }
            }
            return result;
        }

        private static int SeasonIndex(Map map)
        {
            Season season = GenLocalDate.Season(map);
            if (season == Season.Spring) return 0;
            if (season == Season.Summer || season == Season.PermanentSummer) return 1;
            return season == Season.Fall ? 2 : 3;
        }

        public static PokemonHabitatDef ChooseMigration(Map map, bool seasonal, bool outbreak, out bool foreign)
        {
            foreign = false;
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            if (map == null || gc == null || Slots(map) <= 0) return null;

            RimPokeSettings settings = RimPokeMod.Settings;
            float chance = Enabled ? settings.foreignMigrationWeight : 0f;
            if (settings.ecologyDifficulty == EcologyDifficulty.Natural) chance *= 0.55f;
            chance = Mathf.Clamp(chance, 0f, 0.6f);
            bool preferForeign = !outbreak && Rand.Chance(chance);
            var candidates = MigrationPool(map, preferForeign, outbreak);
            if (candidates.Count == 0 && (preferForeign || !outbreak && chance > 0f))
            {
                preferForeign = !preferForeign;
                candidates = MigrationPool(map, preferForeign, outbreak);
            }

            foreign = preferForeign;
            string biome = map.Biome.defName;
            IReadOnlyList<string> recent = State.Recent(map);
            int season = SeasonIndex(map);
            string[] theme = seasonal ? seasonalThemes[season] : null;
            return PokemonEncounterSelector.Pick(candidates, d => PokemonEncounterSelector.Weight(
                d, biome, season, gc.IsCaught(d.species.defName), settings.uncaughtSpeciesWeight,
                settings.ecologyRepeatWeight, recent, theme), Rand.Value);
        }

        public static Pawn Migrate(Map map, bool seasonal, out int count)
        {
            count = 0;
            IntVec3 entry;
            if (!Entry(map, out entry)) return null;
            bool foreign;
            PokemonHabitatDef target = ChooseMigration(map, seasonal, false, out foreign);
            if (target == null || Slots(map) < 2) return null;

            int number = Math.Min(Slots(map), Rand.RangeInclusive(2, 4));
            Pawn first = null;
            for (int i = 0; i < number; i++)
            {
                IntVec3 cell;
                if (!CellFinder.TryFindRandomCellNear(entry, map, 5, c => c.Standable(map) && !c.Roofed(map), out cell))
                    cell = entry;
                Pawn pawn = Spawn(target, map, cell, 0, foreign ? 2 * Day : 0);
                if (pawn == null) continue;
                if (first == null) first = pawn;
                count++;
            }
            if (first != null) State.RecordMigration(map, target.species.defName);
            return first;
        }

        public static void SeasonMigration(Map map)
        {
            if (!Home(map)) return;
            int count;
            Pawn first = Migrate(map, true, out count);
            if (first != null)
                Messages.Message(Text("SeasonMigration", first.kindDef.LabelCap, count), first, MessageTypeDefOf.PositiveEvent);
        }

        [DebugAction("RimPoke", "Inspect ecology", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void InspectEcology()
        {
            Map map = Find.CurrentMap;
            if (map == null || GameComponent_RimPoke.Instance == null) return;
            var settings = RimPokeMod.Settings;
            int season = SeasonIndex(map);
            var info = new System.Text.StringBuilder("[RimPoke] Ecology for " + map.Biome.defName);
            info.AppendLine().Append("Available wild slots: ").Append(Slots(map));
            foreach (bool foreign in new[] { false, true })
            {
                var exclusions = new Dictionary<string, int>();
                var candidates = MigrationPool(map, foreign, false, exclusions);
                var best = candidates.Select(def => new
                {
                    Name = def.species.defName,
                    Weight = PokemonEncounterSelector.Weight(def, map.Biome.defName, season,
                        GameComponent_RimPoke.Instance.IsCaught(def.species.defName), settings.uncaughtSpeciesWeight,
                        settings.ecologyRepeatWeight, State.Recent(map), seasonalThemes[season])
                }).OrderByDescending(e => e.Weight).ThenBy(e => e.Name).Take(10);
                info.AppendLine().Append(foreign ? "Cross-region: " : "Local: ").Append(candidates.Count)
                    .Append(" | excluded: ").Append(string.Join(", ", exclusions.Select(e => e.Key + "=" + e.Value).ToArray()))
                    .Append(" | top 10: ").Append(string.Join(", ", best.Select(e => e.Name + "=" + e.Weight.ToString("F4")).ToArray()));
            }
            info.AppendLine().Append("Research: ").Append(State.missions.Count)
                .Append(" | field expeditions: ").Append(Find.Maps.Select(PokemonPassiveCaptureService.Board)
                    .Count(board => board != null && board.IsExpeditionActive))
                .Append(" | sites: ").Append(PokemonWorldHabitatService.Sites.Count())
                .Append(" | pending: ").Append(State.pending.Count);
            var pity = PokemonHabitatCatalog.All.Select(def => State.Record(def.species.defName))
                .Where(record => record != null && (record.lureFailures > 0 || record.passiveFailures > 0));
            info.AppendLine().Append("Lure / capture pity: ").Append(string.Join(", ", pity.Select(record =>
                record.species + "=" + record.lureFailures + "/" + record.passiveFailures).ToArray()));
            var missing = DefDatabase<PawnKindDef>.AllDefsListForReading.Select(kind => kind.race).Where(race =>
                race != null && race.GetCompProperties<CompProperties_Pokemon>() != null && PokemonHabitatCatalog.Find(race.defName) == null)
                .Select(race => race.defName).Distinct().ToArray();
            info.AppendLine().Append("Catalog: ").Append(PokemonHabitatCatalog.All.Count).Append("/1025 | missing: ")
                .Append(string.Join(", ", missing));
            Log.Message(info.ToString());
        }
    }

    public static class PokemonEncounterSelector
    {
        public static PokemonHabitatDef Pick(IReadOnlyList<PokemonHabitatDef> candidates,
            Func<PokemonHabitatDef, float> weight, float roll)
        {
            if (candidates.Count == 0) return null;
            float[] weights = new float[candidates.Count];
            float total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (!candidates[i].CanMigrate) continue;
                weights[i] = Mathf.Max(0, weight(candidates[i]));
                total += weights[i];
            }
            if (total <= 0) return null;
            float remaining = Mathf.Clamp01(roll) * total;
            PokemonHabitatDef last = null;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0) continue;
                last = candidates[i];
                remaining -= weights[i];
                if (remaining < 0) return last;
            }
            return last;
        }

        public static float Weight(PokemonHabitatDef def, string biome, int season, bool caught, float uncaughtWeight,
            float repeatWeight, IReadOnlyList<string> recent, string[] theme)
        {
            string name = def.species.defName;
            float local = def.WeightIn(biome);
            float weight = local > 0 ? local : Math.Max(0.001f, def.PeakWeight) * 0.60f;
            if (!caught) weight *= Mathf.Clamp(uncaughtWeight, 1f, 4f);
            if (recent != null && recent.Contains(name)) weight *= Mathf.Clamp(repeatWeight, 0.15f, 1f);
            if (theme != null && Array.IndexOf(theme, name) >= 0) weight *= 3f;
            if ((season == 3 && def.habitatTags.Contains(PokemonHabitatTag.Snow))
                || (season == 1 && def.habitatTags.Contains(PokemonHabitatTag.Tropical))) weight *= 1.4f;
            return weight;
        }

        public static bool LureSucceeds(float roll, float chance, int misses)
        {
            return misses >= 2 || roll < chance;
        }
    }
}
