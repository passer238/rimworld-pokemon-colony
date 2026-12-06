using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // PokeWorld 精灵变体：闪光与性别贴图（高清 256/512 贴图已直接合并至主目录）。
    // 贴图目录：Textures/Things/Pawn/Pokemon|PokemonShiny|PokemonGender/<Species>/。
    public static class PokemonSpriteVariants
    {
        private static readonly object ExistsLock = new object();
        private static readonly Dictionary<string, bool> ExistsCache = new Dictionary<string, bool>(StringComparer.Ordinal);

        private static bool Exists(string texPath)
        {
            if (string.IsNullOrEmpty(texPath)) return false;
            bool ok;
            lock (ExistsLock)
            {
                if (ExistsCache.TryGetValue(texPath, out ok)) return ok;
            }
            ok = ContentFinder<Texture2D>.Get(texPath + "_south", false) != null;
            lock (ExistsLock)
            {
                ExistsCache[texPath] = ok;
            }
            return ok;
        }

        public static string SpeciesFolder(Pawn pawn)
        {
            if (pawn == null || pawn.def == null || string.IsNullOrEmpty(pawn.def.defName)) return "";
            string dn = pawn.def.defName;
            if (string.Equals(dn, "PKC_PorygonTwo", StringComparison.Ordinal)) return "Porygon2";
            if (dn.StartsWith("PKC_", StringComparison.Ordinal)) return dn.Substring(4);
            return dn;
        }

        public static bool HasShinyTexture(Pawn pawn)
        {
            string folder = SpeciesFolder(pawn);
            if (string.IsNullOrEmpty(folder)) return false;
            string shiny = "Things/Pawn/PokemonShiny/" + folder + "/" + folder + "_Shiny";
            return Exists(shiny) || Exists(shiny + "_Male") || Exists(shiny + "_Female");
        }

        public static bool TryGetVariantPath(Pawn pawn, CompPokemon comp, out string path)
        {
            path = null;
            string folder = SpeciesFolder(pawn);
            if (string.IsNullOrEmpty(folder)) return false;

            if (comp != null && comp.isShiny)
            {
                string shiny = "Things/Pawn/PokemonShiny/" + folder + "/" + folder + "_Shiny";
                if (pawn.gender == Gender.Male && Exists(shiny + "_Male"))
                {
                    path = shiny + "_Male";
                    return true;
                }
                if (pawn.gender == Gender.Female && Exists(shiny + "_Female"))
                {
                    path = shiny + "_Female";
                    return true;
                }
                if (Exists(shiny))
                {
                    path = shiny;
                    return true;
                }
            }

            if (pawn.gender == Gender.Male)
            {
                string male = "Things/Pawn/PokemonGender/" + folder + "/" + folder + "_Male";
                if (Exists(male))
                {
                    path = male;
                    return true;
                }
            }
            else if (pawn.gender == Gender.Female)
            {
                string female = "Things/Pawn/PokemonGender/" + folder + "/" + folder + "_Female";
                if (Exists(female))
                {
                    path = female;
                    return true;
                }
            }

            return false;
        }
    }
}