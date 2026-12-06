using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public static class PokemonWorkHelper
    {
        public static readonly string[] WorkKeys = new string[]
        {
            "firefight",
            "rescue",
            "medical",
            "farming",
            "forage",
            "hauling",
            "cleaning",
            "repair",
            "construction",
            "mining",
            "logging",
            "crafting",
            "research"
        };

        public static readonly string[] WorkLabels = new string[]
        {
            "消防",
            "救援",
            "医疗",
            "农耕",
            "采摘",
            "搬运",
            "清洁",
            "修缮",
            "建造",
            "采矿",
            "伐木",
            "助工",
            "科研"
        };

        public static string GetWorkLabel(string workKey)
        {
            for (int i = 0; i < WorkKeys.Length; i++)
            {
                if (string.Equals(WorkKeys[i], workKey, StringComparison.Ordinal))
                {
                    return WorkLabels[i];
                }
            }
            return workKey;
        }

        public static int GetAptitudeLevel(CompPokemon comp, string workKey)
        {
            if (comp == null || string.IsNullOrEmpty(workKey))
            {
                return 0;
            }
            CompProperties_Pokemon p = comp.Props;
            string spec = p.workSpecialty ?? "";
            int st = p.evolutionStage;
            bool highStage = st >= 2;
            bool finalStage = st >= 3 || p.isLegendary || p.isRareSpecial;

            if (workKey == "firefight")
            {
                if (p.primaryType == "水") return finalStage ? 4 : 3;
                if (p.secondaryType == "水" || spec.Contains("灭火")) return highStage ? 3 : 2;
                if (comp.HasType("冰")) return 2;
                return 0;
            }
            if (workKey == "rescue")
            {
                if (spec.Contains("医疗") || comp.HasType("飞行") || comp.HasType("超能力")) return finalStage ? 4 : 3;
                if (comp.HasType("妖精") || comp.HasType("格斗") || p.baseSpe >= 85) return highStage ? 3 : 2;
                if (p.baseSpe >= 45 || highStage || comp.HasType("一般") || comp.HasType("水") || comp.HasType("草"))
                {
                    return highStage ? 2 : 1;
                }
                return 0;
            }
            if (workKey == "medical")
            {
                if (spec.Contains("医疗")) return finalStage ? 4 : 3;
                if (p.primaryType == "妖精" || p.primaryType == "草") return highStage ? 3 : 2;
                if (comp.HasType("超能力") && p.baseSpD >= 80) return highStage ? 2 : 1;
                return 0;
            }
            if (workKey == "farming")
            {
                if (p.primaryType == "草") return finalStage ? 4 : 3;
                if (p.secondaryType == "草" || spec.Contains("耕作")) return highStage ? 3 : 2;
                if (comp.HasType("虫") || comp.HasType("地面") || spec.Contains("结果")) return highStage ? 2 : 1;
                return 0;
            }
            if (workKey == "forage")
            {
                if (p.primaryType == "草" || spec.Contains("结果") || spec.Contains("采集")) return finalStage ? 4 : 3;
                if (comp.HasType("草") || comp.HasType("一般") || comp.HasType("虫")) return highStage ? 3 : 2;
                if (comp.HasType("飞行") || comp.HasType("妖精")) return 2;
                return 0;
            }
            if (workKey == "hauling")
            {
                int lv = 1;
                if (comp.HasType("格斗") || comp.HasType("地面") || comp.HasType("岩石") || comp.HasType("钢") || comp.HasType("龙") || p.baseAtk >= 90)
                {
                    lv = finalStage ? 4 : (highStage ? 3 : 2);
                }
                else if (highStage || p.baseAtk >= 70 || comp.HasType("一般") || comp.HasType("火") || comp.HasType("水") || comp.HasType("飞行"))
                {
                    lv = finalStage ? 3 : 2;
                }
                if (spec.Contains("搬运")) lv = Math.Max(lv, 3);
                return Mathf.Clamp(lv, 1, 4);
            }
            if (workKey == "cleaning")
            {
                if (comp.HasType("水") || comp.HasType("超能力") || comp.HasType("妖精")) return highStage ? 3 : 2;
                if (comp.HasType("一般") || comp.HasType("虫") || comp.HasType("飞行")) return highStage ? 2 : 1;
                return 0;
            }
            if (workKey == "repair")
            {
                if (comp.HasType("钢") || comp.HasType("岩石") || comp.HasType("格斗")) return finalStage ? 4 : 3;
                if (comp.HasType("地面") || comp.HasType("电") || comp.HasType("超能力") || comp.HasType("一般"))
                {
                    return highStage ? 3 : 2;
                }
                if (highStage || p.baseAtk >= 75) return 2;
                return 0;
            }
            if (workKey == "construction")
            {
                if ((comp.HasType("格斗") || comp.HasType("钢") || comp.HasType("岩石")) && p.baseAtk >= 85) return finalStage ? 4 : 3;
                if (comp.HasType("格斗") || comp.HasType("钢") || comp.HasType("岩石") || comp.HasType("地面")) return 2;
                if (comp.HasType("超能力") || comp.HasType("电")) return highStage ? 2 : 1;
                return 0;
            }
            if (workKey == "mining")
            {
                if (p.primaryType == "岩石" || p.primaryType == "地面" || p.primaryType == "钢") return finalStage ? 4 : 3;
                if (p.secondaryType == "岩石" || p.secondaryType == "地面" || p.secondaryType == "钢" || spec.Contains("采矿")) return highStage ? 3 : 2;
                if (comp.HasType("格斗") && p.baseAtk >= 85) return 2;
                return 0;
            }
            if (workKey == "logging")
            {
                if ((comp.HasType("虫") || comp.HasType("钢") || comp.HasType("龙")) && p.baseAtk >= 95) return finalStage ? 4 : 3;
                if (comp.HasType("虫") || comp.HasType("飞行") || spec.Contains("工艺")) return highStage ? 3 : 2;
                if ((comp.HasType("格斗") || comp.HasType("草")) && p.baseAtk >= 75) return 2;
                return 0;
            }
            if (workKey == "crafting")
            {
                if (spec.Contains("工艺") || spec.Contains("烹饪")) return finalStage ? 4 : 3;
                if (comp.HasType("火") || comp.HasType("电") || comp.HasType("钢") || comp.HasType("超能力") || comp.HasType("妖精"))
                {
                    return finalStage ? 3 : 2;
                }
                if (comp.HasType("水") || comp.HasType("一般") || comp.HasType("虫")) return highStage ? 2 : 1;
                return 0;
            }
            if (workKey == "research")
            {
                if (p.primaryType == "超能力") return finalStage ? 4 : 3;
                if (comp.HasType("超能力") || spec.Contains("研究")) return 3;
                if ((comp.HasType("电") || comp.HasType("钢") || comp.HasType("幽灵")) && p.baseSpA >= 85) return highStage ? 3 : 2;
                if (comp.HasType("妖精") && p.baseSpA >= 85) return 2;
                return 0;
            }
            return 0;
        }

        public static float GetWorkSpeedFactorFromLevel(int lv)
        {
            if (lv >= 4) return 2.10f;
            if (lv == 3) return 1.58f;
            if (lv == 2) return 1.18f;
            if (lv == 1) return 0.85f;
            return 0f;
        }

        public static float GetNightOrWeatherWorkMultiplier(CompPokemon comp, Map map)
        {
            if (comp == null || map == null) return 1.0f;
            float mult = 1.0f;
            int hr = GenLocalDate.HourInteger(map);
            bool isNight = hr < 6 || hr >= 19;
            if (isNight && (comp.HasType("幽灵") || comp.HasType("恶")))
            {
                mult *= 1.35f;
            }
            if (map.weatherManager != null && map.weatherManager.RainRate > 0.1f && comp.HasType("水"))
            {
                mult *= 1.30f;
            }
            return mult;
        }

        public static bool IsWorkEnabled(CompPokemon comp, string workKey)
        {
            if (comp == null || !comp.autoWorkEnabled) return false;
            if (GetAptitudeLevel(comp, workKey) <= 0) return false;
            return !comp.IsWorkKeyDisabled(workKey);
        }

        public static bool IsCellAllowedForPokemon(Pawn pawn, IntVec3 cell)
        {
            if (pawn == null || pawn.Map == null || !cell.InBounds(pawn.Map))
            {
                return false;
            }
            if (pawn.playerSettings == null)
            {
                return true;
            }
            Area allowed = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            if (allowed != null && !allowed[cell])
            {
                return false;
            }
            return true;
        }

        public static bool IsInHomeAndAllowed(Pawn pawn, Map map, IntVec3 cell)
        {
            if (map == null || !IsCellAllowedForPokemon(pawn, cell))
            {
                return false;
            }
            if (map.areaManager == null || map.areaManager.Home == null)
            {
                return true;
            }
            return map.areaManager.Home[cell];
        }

        public static bool IsNocturnalWorker(CompPokemon comp, Map map)
        {
            if (comp == null || map == null) return false;
            int hr = GenLocalDate.HourInteger(map);
            if (hr >= 6 && hr < 19) return false;
            return comp.HasType("幽灵") || comp.HasType("恶") || comp.HasRimTrait("夜猫子") || comp.HasRimTrait("浅眠者");
        }

        public static string BuildWorkSummaryForInspect(CompPokemon comp)
        {
            if (comp == null) return "";
            List<string> parts = new List<string>();
            for (int i = 0; i < WorkKeys.Length; i++)
            {
                string key = WorkKeys[i];
                int lv = GetAptitudeLevel(comp, key);
                if (lv > 0 && !comp.IsWorkKeyDisabled(key))
                {
                    parts.Add(string.Format("{0}Lv{1}", WorkLabels[i], lv));
                }
            }
            if (parts.Count == 0) return "已暂停全部工种";
            return string.Join(" ", parts.ToArray());
        }
    }
}
