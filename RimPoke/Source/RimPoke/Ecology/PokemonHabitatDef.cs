using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimPoke
{
    public enum PokemonHabitatTag
    {
        Forest, Wetland, Tropical, Snow, Desert, Mountain, Cave, Coast, Ruins, Magnetic
    }

    public enum PokemonAcquisitionCategory
    {
        Regular, RareRegular, Legendary, Mythical, UltraBeast,
        ParadoxOrRareSpecial, GiftOrEvolutionSpecial, Fossil
    }

    public enum PokemonSpecialTemplate
    {
        None, Weather, Guardian, Ruin, Celestial, Mythical, Ultra, Paradox, Gift, Evolution
    }

    public class PokemonBiomeWeight
    {
        public string biome;
        public float weight;
    }

    public class PokemonHabitatDef : Def
    {
        public ThingDef species;
        public PawnKindDef kind;
        public List<PokemonHabitatTag> habitatTags = new List<PokemonHabitatTag>();
        public List<PokemonBiomeWeight> regions = new List<PokemonBiomeWeight>();
        public List<ThingDef> fossilItems = new List<ThingDef>();
        public PokemonAcquisitionCategory category;
        public PokemonSpecialTemplate specialTemplate;
        public int researchTier = 1;

        public CompProperties_Pokemon Pokemon { get { return this.species.GetCompProperties<CompProperties_Pokemon>(); } }
        public bool CanMigrate
        {
            get
            {
                CompProperties_Pokemon props = this.Pokemon;
                return this.specialTemplate == PokemonSpecialTemplate.None && props != null
                    && !props.isLegendary && !props.isRareSpecial
                    && (this.category == PokemonAcquisitionCategory.Regular
                        || this.category == PokemonAcquisitionCategory.RareRegular);
            }
        }

        public bool IsRareRegular { get { return this.category == PokemonAcquisitionCategory.RareRegular; } }
        public bool IsFossil { get { return this.category == PokemonAcquisitionCategory.Fossil; } }

        public float WeightIn(string biome)
        {
            for (int i = 0; i < this.regions.Count; i++)
            {
                if (this.regions[i].biome == biome) return this.regions[i].weight;
            }
            return 0f;
        }

        public float PeakWeight { get; internal set; }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (this.species == null || this.kind == null || this.kind.race != this.species || this.Pokemon == null)
            {
                yield return "Invalid Pokémon race or pawn kind.";
                yield break;
            }

            if (this.CanMigrate != (this.regions.Count > 0))
                yield return "Only ordinary species may have natural biome weights.";
            bool special = this.Pokemon.isLegendary || this.Pokemon.isRareSpecial;
            if (special != (!this.CanMigrate && !this.IsFossil))
                yield return "Ecology category disagrees with species metadata.";
            if (this.IsFossil ? this.specialTemplate != PokemonSpecialTemplate.None : this.fossilItems.Count > 0)
                yield return "Fossil revival items require the Fossil category without a special trial.";
            if (!this.IsFossil && this.specialTemplate != PokemonSpecialTemplate.Evolution && this.habitatTags.Count == 0)
                yield return "Encounter requires at least one habitat tag.";
        }
    }

    public static class PokemonHabitatCatalog
    {
        private static readonly PokemonHabitatDef[] empty = new PokemonHabitatDef[0];
        private static List<PokemonHabitatDef> all;
        private static List<PokemonHabitatDef> regular;
        private static Dictionary<string, PokemonHabitatDef> bySpecies;
        private static Dictionary<string, List<PokemonHabitatDef>> byBiome;
        private static Dictionary<PokemonHabitatTag, List<PokemonHabitatDef>> byTag;
        private static Dictionary<string, List<PokemonHabitatDef>> evolutionSources;

        public static IReadOnlyList<PokemonHabitatDef> All { get { Ensure(); return all; } }
        public static IReadOnlyList<PokemonHabitatDef> Regular { get { Ensure(); return regular; } }

        public static PokemonHabitatDef Find(string species)
        {
            Ensure();
            PokemonHabitatDef result;
            return species != null && bySpecies.TryGetValue(species, out result) ? result : null;
        }

        public static IReadOnlyList<PokemonHabitatDef> InBiome(string biome)
        {
            Ensure();
            List<PokemonHabitatDef> entries;
            return biome != null && byBiome.TryGetValue(biome, out entries)
                ? (IReadOnlyList<PokemonHabitatDef>)entries : empty;
        }

        public static IReadOnlyList<PokemonHabitatDef> WithTag(PokemonHabitatTag tag)
        {
            Ensure();
            List<PokemonHabitatDef> entries;
            return byTag.TryGetValue(tag, out entries) ? (IReadOnlyList<PokemonHabitatDef>)entries : empty;
        }

        public static IReadOnlyList<PokemonHabitatDef> EvolutionSources(string species)
        {
            Ensure();
            List<PokemonHabitatDef> entries;
            return species != null && evolutionSources.TryGetValue(species, out entries)
                ? (IReadOnlyList<PokemonHabitatDef>)entries : empty;
        }

        private static void AddIndex<TKey>(Dictionary<TKey, List<PokemonHabitatDef>> index, TKey key, PokemonHabitatDef def)
        {
            List<PokemonHabitatDef> entries;
            if (!index.TryGetValue(key, out entries)) index.Add(key, entries = new List<PokemonHabitatDef>());
            if (!entries.Contains(def)) entries.Add(def);
        }

        private static void Ensure()
        {
            if (all != null) return;
            bySpecies = new Dictionary<string, PokemonHabitatDef>(StringComparer.Ordinal);
            byBiome = new Dictionary<string, List<PokemonHabitatDef>>(StringComparer.Ordinal);
            byTag = new Dictionary<PokemonHabitatTag, List<PokemonHabitatDef>>();
            evolutionSources = new Dictionary<string, List<PokemonHabitatDef>>(StringComparer.Ordinal);
            all = new List<PokemonHabitatDef>();
            regular = new List<PokemonHabitatDef>();
            foreach (PokemonHabitatDef def in DefDatabase<PokemonHabitatDef>.AllDefsListForReading)
            {
                if (def.species == null || def.kind == null || def.kind.race != def.species || def.Pokemon == null) continue;
                if (bySpecies.ContainsKey(def.species.defName))
                {
                    Log.Warning("[RimPoke] Duplicate habitat for " + def.species.defName);
                    continue;
                }
                bySpecies.Add(def.species.defName, def);
                all.Add(def);
                foreach (PokemonHabitatTag tag in def.habitatTags) AddIndex(byTag, tag, def);
                if (def.CanMigrate)
                {
                    regular.Add(def);
                    foreach (PokemonBiomeWeight region in def.regions) AddIndex(byBiome, region.biome, def);
                    def.PeakWeight = def.regions.Count > 0 ? def.regions.Max(r => r.weight) : 0.002f;
                }
                CompProperties_Pokemon props = def.Pokemon;
                if (!string.IsNullOrEmpty(props.evolvesToDefName))
                    AddIndex(evolutionSources, props.evolvesToDefName, def);
                foreach (PokemonLevelEvolution rule in props.levelEvolutions)
                {
                    if (!string.IsNullOrEmpty(rule.targetDefName)) AddIndex(evolutionSources, rule.targetDefName, def);
                }
                foreach (PokemonStoneEvolution rule in props.stoneEvolutions)
                {
                    if (!string.IsNullOrEmpty(rule.targetDefName)) AddIndex(evolutionSources, rule.targetDefName, def);
                }
            }
            all.Sort((a, b) => a.Pokemon.speciesId.CompareTo(b.Pokemon.speciesId));
        }
    }
}
