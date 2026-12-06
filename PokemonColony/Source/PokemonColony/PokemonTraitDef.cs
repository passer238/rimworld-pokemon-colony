using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PokemonColony
{
    public class PokemonTraitDef : Def
    {
        public string traitId = "";
    }

    public static class PokemonTraitCatalog
    {
        private static Dictionary<string, PokemonTraitDef> byZhLabel;

        private static void EnsureIndex()
        {
            if (byZhLabel != null)
            {
                return;
            }
            byZhLabel = new Dictionary<string, PokemonTraitDef>(StringComparer.Ordinal);
            List<PokemonTraitDef> all = DefDatabase<PokemonTraitDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                PokemonTraitDef td = all[i];
                if (td != null && !string.IsNullOrEmpty(td.label) && !byZhLabel.ContainsKey(td.label))
                {
                    byZhLabel[td.label] = td;
                }
            }
        }

        public static PokemonTraitDef GetByLabel(string traitZhName)
        {
            if (string.IsNullOrEmpty(traitZhName))
            {
                return null;
            }
            EnsureIndex();
            PokemonTraitDef d;
            return byZhLabel.TryGetValue(traitZhName, out d) ? d : null;
        }

        public static string GetDescription(string traitZhName)
        {
            PokemonTraitDef td = GetByLabel(traitZhName);
            if (td != null && !string.IsNullOrEmpty(td.description))
            {
                return td.description;
            }
            return PokemonAbilityHelper.GetAbilityDesc(traitZhName);
        }
    }
}
