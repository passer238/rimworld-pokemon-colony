using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    internal static class PokemonMoveTags
    {
        public const string Contact = "contact";
        public const string Sound = "sound";
        public const string Wind = "wind";
        public const string Bullet = "bullet";
        public const string Powder = "powder";
        public const string Punch = "punch";
        public const string Bite = "bite";
        public const string Slicing = "slicing";
        public const string Dance = "dance";
        public const string Pulse = "pulse";

        public static bool Has(IList<string> tags, string tag)
        {
            if (tags == null || string.IsNullOrEmpty(tag)) return false;
            for (int i = 0; i < tags.Count; i++)
            {
                if (string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public const string BypassSubstitute = "bypasssub";
        public const string Reflectable = "reflectable";
        public const string BypassProtect = "bypassprotect";

        public static IList<string> ForMove(string abilityDefName)
        {
            if (string.IsNullOrEmpty(abilityDefName)) return null;
            AbilityDef ability = DefDatabase<AbilityDef>.GetNamedSilentFail(abilityDefName);
            if (ability == null || ability.comps == null) return null;
            for (int i = 0; i < ability.comps.Count; i++)
            {
                CompProperties_AbilityPokemonMove move = ability.comps[i] as CompProperties_AbilityPokemonMove;
                if (move != null) return move.moveTags;
            }
            return null;
        }

        public static bool MakesContact(IList<string> tags, string attackerAbility, Pawn attacker = null)
        {
            if (attackerAbility == "远隔" || !Has(tags, Contact)) return false;
            CompPokemon comp = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            return comp == null || comp.heldItemDefName != "PKC_PunchingGlove" || !Has(tags, Punch);
        }

        public static bool BypassesSubstitute(IList<string> tags, string attackerAbility)
        {
            return attackerAbility == "穿透" || Has(tags, Sound) || Has(tags, BypassSubstitute);
        }
    }
}
