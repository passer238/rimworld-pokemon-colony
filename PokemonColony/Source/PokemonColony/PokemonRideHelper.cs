using System;
using RimWorld;
using Verse;

namespace PokemonColony
{
    // PokeWorld 骑乘/飞行物种表的运行时开关。
    // 这里实现为可切换的姿态 Hediff：速度/闪避增益，保留后续接入真正骑手/空战逻辑的接口。
    public static class PokemonRideHelper
    {
        public static bool HasRiding(Pawn pawn)
        {
            return HasHediff(pawn, PokemonDefOf.PKC_RidingMount);
        }

        public static bool HasFlying(Pawn pawn)
        {
            return HasHediff(pawn, PokemonDefOf.PKC_Airborne);
        }

        private static bool HasHediff(Pawn pawn, HediffDef def)
        {
            return pawn != null && def != null && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(def) != null;
        }

        public static void ToggleRiding(Pawn pawn)
        {
            Toggle(pawn, PokemonDefOf.PKC_RidingMount, PokemonDefOf.PKC_Airborne);
        }

        public static void ToggleFlying(Pawn pawn)
        {
            Toggle(pawn, PokemonDefOf.PKC_Airborne, PokemonDefOf.PKC_RidingMount);
        }

        private static void Toggle(Pawn pawn, HediffDef add, HediffDef removeOther)
        {
            if (pawn == null || add == null) return;
            if (pawn.health == null || pawn.health.hediffSet == null) return;
            Hediff old = pawn.health.hediffSet.GetFirstHediffOfDef(add);
            if (old != null)
            {
                pawn.health.RemoveHediff(old);
            }
            else
            {
                if (removeOther != null)
                {
                    Hediff other = pawn.health.hediffSet.GetFirstHediffOfDef(removeOther);
                    if (other != null) pawn.health.RemoveHediff(other);
                }
                pawn.health.AddHediff(HediffMaker.MakeHediff(add, pawn, null), null, null, null);
            }
        }
    }
}