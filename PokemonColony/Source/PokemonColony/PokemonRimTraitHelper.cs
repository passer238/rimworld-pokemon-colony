using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PokemonColony
{
    public class RimTraitMeta
    {
        public string name;
        public int conflictGroup;
        public bool isNegative;
        public bool isPositive;
        public string desc;

        public RimTraitMeta(string name, int conflictGroup, bool isPositive, bool isNegative, string desc)
        {
            this.name = name;
            this.conflictGroup = conflictGroup;
            this.isPositive = isPositive;
            this.isNegative = isNegative;
            this.desc = desc;
        }
    }

    public static class PokemonRimTraitHelper
    {
        private static readonly RimTraitMeta[] Catalog = new RimTraitMeta[]
        {
            new RimTraitMeta("工作狂", 1, true, false, "参考环世界经典特质：所有营地工作速度 +60%，但饱食度消耗略增 20%。"),
            new RimTraitMeta("勤劳", 1, true, false, "干活认真扎实，营地工作与制作协助速度 +35%。"),
            new RimTraitMeta("懒惰", 1, false, true, "容易分心偷懒，营地工作速度 -25%。"),

            new RimTraitMeta("健步如飞", 2, true, false, "天生奔跑迅捷，移动速度 +0.75，极适合担任营地搬运与追击手。"),
            new RimTraitMeta("行动迟缓", 2, false, true, "动作慢半拍，移动速度 -0.45。"),

            new RimTraitMeta("坚韧", 3, true, false, "钢筋铁骨般的抗打击意志！全类型受击伤害额外减免 25%。"),
            new RimTraitMeta("怕痛", 3, false, true, "对疼痛格外敏感，承受伤害额外 +15%。"),

            new RimTraitMeta("苦行僧", 4, true, false, "清心寡欲不挑食，饱食度消耗大幅降低 35%。"),
            new RimTraitMeta("贪吃", 4, false, false, "胃口很大（饱食消耗 +30%）。"),

            new RimTraitMeta("谨慎射手", 5, true, false, "稳扎稳打精密瞄准：元素招式命中 +15%，暴击概率提升至 1.8 倍！"),
            new RimTraitMeta("扳机狂", 5, false, false, "出手极其果断狂暴：主动招式冷却缩减 25%，但命中率略降 8%。"),

            new RimTraitMeta("夜猫子", 0, true, false, "昼伏夜出精神饱满！夜晚（19~06时）不犯困照常工作且工作速度 +45%。"),
            new RimTraitMeta("浅眠者", 0, true, false, "只需极短睡眠即可精力充沛，休息需求极易保持满值。"),
            new RimTraitMeta("神经质", 0, false, false, "对细节追求苛刻：营地工作速度 +30%，但亲密度成长稍慢。"),
            new RimTraitMeta("聪慧过人", 0, true, false, "悟性极高！实战与打工经验获取 +45%，研究台科研贡献额外 +40%！"),
            new RimTraitMeta("敏捷", 0, true, false, "身法灵动难测，近战闪避率大幅提升 +15%。"),
            new RimTraitMeta("格斗家", 0, true, false, "热衷正面交锋！物理属性招式与近战撕咬伤害额外 +20%。"),
            new RimTraitMeta("超级免疫", 0, true, false, "完全免疫环世界毒尘（Toxic Fallout），且异常状态消退与轻微自愈更快！"),
            new RimTraitMeta("乐天派", 0, true, false, "性格开朗乐观，训练家与宝可梦之间的亲密度增长速度 +50%！")
        };

        public static RimTraitMeta FindMeta(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (string.Equals(Catalog[i].name, name, StringComparison.Ordinal))
                {
                    return Catalog[i];
                }
            }
            return null;
        }

        public static bool IsNegativeTrait(string name)
        {
            RimTraitMeta m = FindMeta(name);
            return m != null && m.isNegative;
        }

        public static string GetTraitDesc(string name)
        {
            RimTraitMeta m = FindMeta(name);
            return m != null ? m.desc : "环世界特色生态词条。";
        }

        public static string FormatTraitsLine(List<string> traits)
        {
            if (traits == null || traits.Count == 0)
            {
                return "暂无特质";
            }
            return string.Join(" · ", traits.ToArray());
        }

        private static bool HasConflictWithList(List<string> chosen, RimTraitMeta cand)
        {
            if (cand == null) return true;
            for (int i = 0; i < chosen.Count; i++)
            {
                if (string.Equals(chosen[i], cand.name, StringComparison.Ordinal))
                {
                    return true;
                }
                if (cand.conflictGroup > 0)
                {
                    RimTraitMeta other = FindMeta(chosen[i]);
                    if (other != null && other.conflictGroup == cand.conflictGroup)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static List<string> RollInitialTraits(bool isAlpha, bool isShinyOrLegendary)
        {
            List<string> result = new List<string>();
            int targetCount = isAlpha ? Rand.RangeInclusive(2, 3) : (Rand.Chance(0.25f) ? 3 : Rand.RangeInclusive(1, 2));
            List<RimTraitMeta> pool = new List<RimTraitMeta>();
            for (int i = 0; i < Catalog.Length; i++)
            {
                RimTraitMeta m = Catalog[i];
                if ((isAlpha || isShinyOrLegendary) && m.isNegative)
                {
                    continue;
                }
                pool.Add(m);
            }

            // 霸主/闪光/传说保底先抽 1 条纯粹强力正面词条
            if (isAlpha || isShinyOrLegendary)
            {
                List<RimTraitMeta> posPool = new List<RimTraitMeta>();
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i].isPositive) posPool.Add(pool[i]);
                }
                if (posPool.Count > 0)
                {
                    RimTraitMeta first = posPool[Rand.Range(0, posPool.Count)];
                    result.Add(first.name);
                }
            }

            int guard = 0;
            while (result.Count < targetCount && guard < 40 && pool.Count > 0)
            {
                guard++;
                RimTraitMeta pick = pool[Rand.Range(0, pool.Count)];
                if (!HasConflictWithList(result, pick))
                {
                    result.Add(pick.name);
                }
            }
            return result;
        }

        public static List<string> MergeTraitsFromParents(List<string> pA, List<string> pB, bool parentIsAlpha)
        {
            List<string> candidates = new List<string>();
            if (pA != null)
            {
                for (int i = 0; i < pA.Count; i++)
                {
                    if (!string.IsNullOrEmpty(pA[i]) && !candidates.Contains(pA[i])) candidates.Add(pA[i]);
                }
            }
            if (pB != null)
            {
                for (int i = 0; i < pB.Count; i++)
                {
                    if (!string.IsNullOrEmpty(pB[i]) && !candidates.Contains(pB[i])) candidates.Add(pB[i]);
                }
            }

            List<string> child = new List<string>();
            int wantInherit = Math.Min(2, candidates.Count);
            int guard = 0;
            while (child.Count < wantInherit && guard < 30 && candidates.Count > 0)
            {
                guard++;
                string raw = candidates[Rand.Range(0, candidates.Count)];
                RimTraitMeta meta = FindMeta(raw);
                if (meta != null && !HasConflictWithList(child, meta))
                {
                    child.Add(meta.name);
                }
            }

            int totalDesired = parentIsAlpha ? 3 : Rand.RangeInclusive(1, 2);
            if (child.Count < totalDesired)
            {
                List<string> extra = RollInitialTraits(parentIsAlpha, false);
                for (int i = 0; i < extra.Count && child.Count < totalDesired; i++)
                {
                    RimTraitMeta meta = FindMeta(extra[i]);
                    if (meta != null && !HasConflictWithList(child, meta))
                    {
                        child.Add(meta.name);
                    }
                }
            }
            return child;
        }

        private static void SyncSingleHediff(Pawn pawn, HediffDef hd, bool active)
        {
            if (hd == null || pawn.health == null || pawn.health.hediffSet == null) return;
            Hediff cur = pawn.health.hediffSet.GetFirstHediffOfDef(hd);
            if (active && cur == null)
            {
                pawn.health.AddHediff(HediffMaker.MakeHediff(hd, pawn, null), null, null, null);
            }
            else if (!active && cur != null)
            {
                pawn.health.RemoveHediff(cur);
            }
        }

        public static void SyncTraitHediffs(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || pawn.Dead || comp == null) return;
            SyncSingleHediff(pawn, PokemonDefOf.PKC_AlphaDominance, comp.isAlpha);
            SyncSingleHediff(pawn, PokemonDefOf.PKC_Trait_Jogger, comp.HasRimTrait("健步如飞"));
            SyncSingleHediff(pawn, PokemonDefOf.PKC_Trait_Slowpoke, comp.HasRimTrait("行动迟缓"));
            SyncSingleHediff(pawn, PokemonDefOf.PKC_Trait_Nimble, comp.HasRimTrait("敏捷"));
            SyncNatureHediffs(pawn, comp);
        }

        public static void SyncNatureHediffs(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || comp == null)
            {
                return;
            }
            float atk, def, spa, spd, spe;
            PokemonNatureHelper.GetFiveStatModifiers(comp.natureName, out atk, out def, out spa, out spd, out spe);
            SyncSingleHediff(pawn, PokemonDefOf.PKC_NatureSpeedUp, spe > 1.01f);
            SyncSingleHediff(pawn, PokemonDefOf.PKC_NatureSpeedDown, spe < 0.99f);
        }

        public static float GetWorkSpeedMultiplier(CompPokemon comp, Map map, bool isResearch)
        {
            if (comp == null) return 1.0f;
            float mult = 1.0f;
            if (comp.HasRimTrait("工作狂")) mult *= 1.60f;
            else if (comp.HasRimTrait("勤劳")) mult *= 1.35f;
            else if (comp.HasRimTrait("懒惰")) mult *= 0.75f;

            if (comp.HasRimTrait("神经质")) mult *= 1.30f;
            if (isResearch && comp.HasRimTrait("聪慧过人")) mult *= 1.40f;
            if (comp.HasRimTrait("夜猫子") && map != null)
            {
                int hr = GenLocalDate.HourInteger(map);
                if (hr >= 19 || hr < 6) mult *= 1.45f;
            }
            if (comp.isAlpha) mult *= 1.25f;
            return mult;
        }
    }
}
