using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    internal enum PokemonStatusGroup
    {
        Other,
        Major,
        Volatile,
        StatDrop
    }

    internal static class PokemonStatusHelper
    {
        public static PokemonStatusGroup Classify(string defName)
        {
            switch (defName)
            {
                case "PKC_Paralysis":
                case "PKC_SporeSleep":
                case "PKC_RestSleep":
                case "PKC_ElementBurn":
                case "PKC_FrostChill":
                case "PKC_BadlyPoisoned":
                // RimPoke 的普通中毒沿用原版 ToxicBuildup，包括旧存档中的状态。
                case "ToxicBuildup":
                    return PokemonStatusGroup.Major;
                case "PKC_Taunted":
                case "PKC_PerishCurse":
                case "PKC_RootSnare":
                case "PKC_BlindDaze":
                case "PKC_LeechSeeded":
                case "PKC_ElectricCharge":
                    return PokemonStatusGroup.Volatile;
                case "PKC_Intimidated":
                case "PKC_SpAtkDown":
                case "PKC_DefDown":
                case "PKC_SpDefDown":
                case "PKC_EntryHazardDebuff":
                    return PokemonStatusGroup.StatDrop;
                default:
                    return PokemonStatusGroup.Other;
            }
        }

        public static bool HasMajorStatus(Pawn pawn, HediffDef except = null)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null) return false;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffDef def = hediffs[i].def;
                if (def != except && Classify(def.defName) == PokemonStatusGroup.Major) return true;
            }
            return false;
        }

        public static bool CureMajorStatuses(Pawn pawn, bool onlyOne = false)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null) return false;
            List<Hediff> snapshot = new List<Hediff>(pawn.health.hediffSet.hediffs);
            bool cured = false;
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (Classify(snapshot[i].def.defName) != PokemonStatusGroup.Major) continue;
                pawn.health.RemoveHediff(snapshot[i]);
                if (onlyOne) return true;
                cured = true;
            }
            return cured;
        }

        public static bool IsGrounded(Pawn pawn, CompPokemon comp, string ability)
        {
            if (comp != null)
            {
                string first, second;
                comp.GetDefenseTypes(pawn, out first, out second);
                if (first == "飞行" || second == "飞行" || comp.IsAirBalloonActive()
                    || comp.activeSpecialForm == "giratina_origin") return false;
            }
            return !PokemonTraitRuntime.IsFloatingTrait(ability)
                && !PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_LevitateBuff);
        }

        public static string GetApplicationBlock(Pawn pawn, HediffDef status, Pawn attacker, string targetAbility, string attackerAbility)
        {
            string name = status.defName;
            PokemonStatusGroup group = Classify(name);
            if (group != PokemonStatusGroup.Major && name != "PKC_LeechSeeded") return "";

            bool sleeps = name == "PKC_SporeSleep" || name == "PKC_RestSleep";
            bool selfRest = name == "PKC_RestSleep";
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            string first = "", second = "";
            if (comp != null) comp.GetDefenseTypes(pawn, out first, out second);
            if (!selfRest)
            {
                bool poison = name == "PKC_BadlyPoisoned" || name == "ToxicBuildup";
                if ((poison && attackerAbility != "腐蚀" && (first == "毒" || second == "毒" || first == "钢" || second == "钢"))
                    || (name == "PKC_Paralysis" && (first == "电" || second == "电"))
                    || (name == "PKC_ElementBurn" && (first == "火" || second == "火"))
                    || (name == "PKC_FrostChill" && (first == "冰" || second == "冰"))
                    || (name == "PKC_LeechSeeded" && (first == "草" || second == "草")))
                    return "属性免疫异常";
                if (group == PokemonStatusGroup.Major && HasMajorStatus(pawn, status))
                    return "已有主要异常";
                if (group == PokemonStatusGroup.Major && attacker != pawn
                    && PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_SafeguardAura))
                    return "神秘结界·免疫异常";
            }

            if ((group == PokemonStatusGroup.Major && IsGrounded(pawn, comp, targetAbility))
                && (PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_Terrain_Misty)
                    || (sleeps && PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_Terrain_Electric))))
                return "场地·免疫异常";

            if (selfRest && (targetAbility == "不眠" || targetAbility == "干劲" || targetAbility == "绝对睡眠" || targetAbility == "甜幕"))
                return targetAbility + "·清醒";
            return "";
        }
    }
}
