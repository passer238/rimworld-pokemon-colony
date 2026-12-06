using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace PokemonColony
{
    // RimWorld 的 MeleeHitChance / MeleeDodgeChance 带有 postProcessCurve（见 Core
    // Stats_Pawns_Combat.xml）。HediffStage 的 flat statOffsets 进入曲线前，会被曲线压缩，
    // 导致 +0.15 实际只剩 +0.004。
    //
    // 这里使用游戏自带的 StatWorker 扩展点，而不是 Harmony：
    //   1. 启动时扫描全部 HediffDef，把 MeleeHitChance/MeleeDodgeChance 的 flat offset 摘除，
    //      按 (defName, stage) 记录目标最终增量；
    //   2. 用自定义 StatWorker 在 GetValueUnfinalized 里反解 postProcessCurve，
    //      使最终值正好等于 curve(base) + 目标增量。
    // 这样全库所有 Hediff 都走同一条通道，且不会影响 WorkSpeed / ShootingAccuracy 等属性。
    public class PkcStatWorker_HitDodge : StatWorker
    {
        public override float GetValueUnfinalized(StatRequest req, bool applyPostProcess = true)
        {
            float raw = base.GetValueUnfinalized(req, applyPostProcess);
            if (!applyPostProcess) return raw;

            StatDef def = this.stat;
            if (def == null || def.postProcessCurve == null) return raw;

            Pawn pawn = req.Thing as Pawn;
            if (pawn == null) return raw;

            bool isHit = def == StatDefOf.MeleeHitChance;
            float bonus = PokemonHediffStatPatcher.GetTotalBonus(pawn, isHit);
            if (Math.Abs(bonus) < 0.0001f) return raw;

            float target = def.postProcessCurve.Evaluate(raw) + bonus;
            if (target < 0f) target = 0f;
            if (target > 0.9999f) target = 0.9999f;
            return def.postProcessCurve.EvaluateInverted(target);
        }
    }

    [StaticConstructorOnStartup]
    public static class PokemonHediffStatPatcher
    {
        // 2026-12-11: MeleeHitChance / MeleeDodgeChance 的 flat offset 被原版
        // postProcessCurve 压缩，是 RimWorld 1.6 的系统行为，不是 Mod 缺陷。
        // 这里保留实验性补丁代码用于回滚参考，但默认关闭，避免全局替换 StatWorker
        // 改变原版/其它 Mod 的属性语义。HED-SYS 回归改为 BY_DESIGN + capMods 通道。
        public static readonly bool AutoPatchEnabled = true;

        private static readonly Dictionary<string, float> HitBonuses = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> DodgeBonuses = new Dictionary<string, float>(StringComparer.Ordinal);
        private static bool initialized;
        private static bool initializing;

        static PokemonHediffStatPatcher()
        {
            if (!AutoPatchEnabled) return;
            Initialize();
        }

        private static string Key(HediffDef def, int stage)
        {
            return def.defName + "|" + stage;
        }

        public static bool TryGetBonus(HediffDef def, int stage, bool isHit, out float bonus)
        {
            if (!AutoPatchEnabled) { bonus = 0f; return false; }
            if (!initialized) Initialize();
            return (isHit ? HitBonuses : DodgeBonuses).TryGetValue(Key(def, stage), out bonus);
        }

        public static bool TryGetConfiguredBonus(string defName, int stage, bool isHit, out float bonus)
        {
            if (!AutoPatchEnabled) { bonus = 0f; return false; }
            if (!initialized) Initialize();
            return (isHit ? HitBonuses : DodgeBonuses).TryGetValue(defName + "|" + stage, out bonus);
        }

        public static float GetTotalBonus(Pawn pawn, bool isHit)
        {
            if (!AutoPatchEnabled) return 0f;
            if (!initialized) Initialize();
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return 0f;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            float sum = 0f;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h.def == null) continue;
                int stage = h.CurStageIndex;
                if (stage < 0) continue;
                float b;
                if ((isHit ? HitBonuses : DodgeBonuses).TryGetValue(Key(h.def, stage), out b))
                {
                    sum += b;
                }
            }
            return sum;
        }

        // DefDatabase 热重载/开发者模式重载后，Def 对象会被重建：
        // - 别名键可能丢失
        // - HediffStage.statOffsets 会恢复
        // - StatDef.workerClass 会回到默认值
        // 由 GameComponent_PokemonColony 定期调用 EnsurePatched() 自愈。
        public static void EnsurePatched()
        {
            if (!AutoPatchEnabled) return;
            try
            {
                if (!initialized)
                {
                    Initialize();
                    return;
                }

                bool hitForeign = IsForeignWorker(StatDefOf.MeleeHitChance);
                bool dodgeForeign = IsForeignWorker(StatDefOf.MeleeDodgeChance);
                if (hitForeign || dodgeForeign)
                {
                    Log.Warning("[PokemonColony] MeleeHit/Dodge StatWorker was replaced by another mod; HED-SYS post-curve patch disabled for: "
                        + (hitForeign ? "hit " : "") + (dodgeForeign ? "dodge " : ""));
                    return;
                }

                bool needReinit = false;
                if (!(StatDefOf.MeleeHitChance != null && StatDefOf.MeleeHitChance.workerClass == typeof(PkcStatWorker_HitDodge))) needReinit = true;
                if (!(StatDefOf.MeleeDodgeChance != null && StatDefOf.MeleeDodgeChance.workerClass == typeof(PkcStatWorker_HitDodge))) needReinit = true;

                List<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading;
                for (int i = 0; i < defs.Count && !needReinit; i++)
                {
                    HediffDef def = defs[i];
                    if (def == null || def.stages == null || def.defName == null || !def.defName.StartsWith("PKC_", StringComparison.Ordinal)) continue;
                    for (int si = 0; si < def.stages.Count && !needReinit; si++)
                    {
                        HediffStage st = def.stages[si];
                        if (st == null || st.statOffsets == null) continue;
                        for (int j = 0; j < st.statOffsets.Count; j++)
                        {
                            StatModifier sm = st.statOffsets[j];
                            if (sm != null && (sm.stat == StatDefOf.MeleeHitChance || sm.stat == StatDefOf.MeleeDodgeChance))
                            {
                                needReinit = true;
                                break;
                            }
                        }
                    }
                }

                if (needReinit)
                {
                    Log.Message("[PokemonColony] HED-SYS patcher reinitializing after DefDatabase reload/replacement.");
                    Reinitialize();
                }
            }
            catch (Exception e)
            {
                Log.Error("[PokemonColony] EnsurePatched failed: " + e);
            }
        }

        private static bool IsForeignWorker(StatDef stat)
        {
            if (stat == null) return false;
            Type wc = stat.workerClass;
            return wc != null && wc != typeof(StatWorker) && wc != typeof(PkcStatWorker_HitDodge);
        }

        public static void Reinitialize()
        {
            if (!AutoPatchEnabled) return;
            if (HasFlatOffsets())
            {
                // DefDatabase 热重载后是新的 Def 对象，statOffsets 回来；清空并按新 Def 重扫。
                HitBonuses.Clear();
                DodgeBonuses.Clear();
                initialized = false;
                Initialize();
            }
            else
            {
                // 同一批 Def 已被 patch 过（offset 已摘除）；只重装 worker，保留已有 bonus 字典。
                InstallWorker(StatDefOf.MeleeHitChance);
                InstallWorker(StatDefOf.MeleeDodgeChance);
                initialized = true;
            }
        }

        private static bool HasFlatOffsets()
        {
            try
            {
                List<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading;
                for (int i = 0; i < defs.Count; i++)
                {
                    HediffDef def = defs[i];
                    if (def == null || def.stages == null || def.defName == null || !def.defName.StartsWith("PKC_", StringComparison.Ordinal)) continue;
                    for (int si = 0; si < def.stages.Count; si++)
                    {
                        HediffStage st = def.stages[si];
                        if (st == null || st.statOffsets == null) continue;
                        for (int j = 0; j < st.statOffsets.Count; j++)
                        {
                            StatModifier sm = st.statOffsets[j];
                            if (sm != null && (sm.stat == StatDefOf.MeleeHitChance || sm.stat == StatDefOf.MeleeDodgeChance)) return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static void Initialize()
        {
            if (!AutoPatchEnabled || initialized || initializing) return;
            initializing = true;
            try
            {
                List<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading;
                for (int i = 0; i < defs.Count; i++)
                {
                    HediffDef def = defs[i];
                    if (def == null || def.stages == null) continue;
                    // 只处理本模组的 Hediff，避免改动原版/其它模组的曲线语义。
                    if (def.defName == null || !def.defName.StartsWith("PKC_", StringComparison.Ordinal)) continue;
                    for (int si = 0; si < def.stages.Count; si++)
                    {
                        HediffStage stage = def.stages[si];
                        if (stage == null || stage.statOffsets == null) continue;
                        float hit = 0f, dodge = 0f;
                        for (int j = stage.statOffsets.Count - 1; j >= 0; j--)
                        {
                            StatModifier sm = stage.statOffsets[j];
                            if (sm == null || sm.stat == null) continue;
                            if (sm.stat == StatDefOf.MeleeHitChance)
                            {
                                hit += sm.value;
                                stage.statOffsets.RemoveAt(j);
                            }
                            else if (sm.stat == StatDefOf.MeleeDodgeChance)
                            {
                                dodge += sm.value;
                                stage.statOffsets.RemoveAt(j);
                            }
                        }
                        if (Math.Abs(hit) > 0.0001f) HitBonuses[Key(def, si)] = hit;
                        if (Math.Abs(dodge) > 0.0001f) DodgeBonuses[Key(def, si)] = dodge;
                    }
                }

                InstallWorker(StatDefOf.MeleeHitChance);
                InstallWorker(StatDefOf.MeleeDodgeChance);
                initialized = true;

                Log.Message("[PokemonColony] Hediff hit/dodge unified patcher: hit=" + HitBonuses.Count
                    + " dodge=" + DodgeBonuses.Count + " entries, StatWorker installed.");
            }
            catch (Exception e)
            {
                initialized = false;
                Log.Error("[PokemonColony] Hediff hit/dodge patcher init failed: " + e);
            }
            finally
            {
                initializing = false;
            }
        }

        private static void InstallWorker(StatDef stat)
        {
            if (stat == null) return;
            try
            {
                stat.workerClass = typeof(PkcStatWorker_HitDodge);
                FieldInfo f = typeof(StatDef).GetField("workerInt", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null) f.SetValue(stat, null);
            }
            catch (Exception e)
            {
                Log.Error("[PokemonColony] Install StatWorker failed for " + stat.defName + ": " + e);
            }
        }
    }
}