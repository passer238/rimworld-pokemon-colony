using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public class PawnRenderNodeWorker_PokemonBody : PawnRenderNodeWorker_AnimalBody
    {
        internal static bool IsFloatingSpecies(CompPokemon cp)
        {
            if (cp == null || cp.Props == null) return false;
            string t1 = cp.Props.primaryType ?? "";
            string t2 = cp.Props.secondaryType ?? "";
            string ab = cp.abilityName ?? "";
            return t1 == "飞行" || t2 == "飞行" || t1 == "幽灵" || t2 == "幽灵"
                || PokemonTraitRuntime.IsFloatingTrait(ab)
                || cp.activeSpecialForm == "giratina_origin"
                || cp.activeSpecialForm == "rotom_fan";
        }

        internal static bool IsPokemonSleeping(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                if ((PokemonDefOf.PKC_SporeSleep != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep) != null)
                    || (PokemonDefOf.PKC_RestSleep != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null))
                {
                    return true;
                }
            }
            return pawn.jobs != null && pawn.jobs.curDriver != null && pawn.jobs.curDriver.asleep;
        }

        internal static bool IsPokemonFrozen(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return false;
            return PokemonDefOf.PKC_FrostChill != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) != null;
        }

        internal static Rot4 DirectionFromVector(float dx, float dz, Rot4 fallback)
        {
            if (dx * dx + dz * dz < 0.001f) return fallback;
            if (Mathf.Abs(dx) >= Mathf.Abs(dz))
            {
                return dx >= 0f ? Rot4.East : Rot4.West;
            }
            return dz >= 0f ? Rot4.North : Rot4.South;
        }

        private static Rot4 ComputeVisualFacing(Pawn pawn, CompPokemon cp, Rot4 baseFacing)
        {
            if (pawn == null || cp == null || !PokemonColonyMod.Settings.enableIdleLookAround)
            {
                return baseFacing;
            }
            float now = PokemonAnimAtlasCache.AnimNowSeconds();
            if (now < cp.animLungeUntilTime + 0.35f && cp.animLungeDir.sqrMagnitude > 0.01f)
            {
                return DirectionFromVector(cp.animLungeDir.x, cp.animLungeDir.z, baseFacing);
            }
            if (now < cp.animShootUntilTime && cp.animShootDir.sqrMagnitude > 0.01f)
            {
                return DirectionFromVector(cp.animShootDir.x, cp.animShootDir.z, baseFacing);
            }
            if (IsPokemonSleeping(pawn) || IsPokemonFrozen(pawn))
            {
                return baseFacing;
            }
            if (pawn.pather != null && pawn.pather.MovingNow)
            {
                return baseFacing;
            }

            Rot4 lookRot = cp.animLookAtRot;
            if (lookRot.IsValid)
            {
                return lookRot;
            }

            // 待机无人交互时，每隔 5.2~7.2 秒自然短暂转头 90 度左右张望
            float cycleLen = 5.4f + (pawn.thingIDNumber % 7) * 0.3f;
            float phase = (pawn.thingIDNumber % 97) * 0.37f;
            float tMod = (now + phase) % cycleLen;
            if (tMod < 1.25f)
            {
                int stepDir = ((int)((now + phase) / cycleLen) + pawn.thingIDNumber) % 2 == 0 ? 1 : 3;
                return new Rot4((baseFacing.AsInt + stepDir) & 3);
            }
            return baseFacing;
        }

        public override void AppendDrawRequests(PawnRenderNode node, PawnDrawParms parms, List<PawnGraphicDrawRequest> requests)
        {
            if ((parms.flags & PawnRenderFlags.Portrait) == PawnRenderFlags.None
                && !parms.dead
                && parms.pawn != null
                && !parms.pawn.Downed
                && parms.pawn.Spawned
                && parms.rotDrawMode == RotDrawMode.Fresh)
            {
                CompPokemon cp = parms.pawn.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    parms.facing = ComputeVisualFacing(parms.pawn, cp, parms.facing);
                }
            }
            base.AppendDrawRequests(node, parms, requests);
        }

        public override void PreDraw(PawnRenderNode node, Material mat, PawnDrawParms parms)
        {
            base.PreDraw(node, mat, parms);
            PokemonAnimAtlasCache.FlushPendingOnMainThread(2);
        }

        public override Material GetFinalizedMaterial(PawnRenderNode node, PawnDrawParms parms)
        {
            Pawn pawn = parms.pawn;
            if (pawn != null
                && (parms.flags & PawnRenderFlags.Portrait) == PawnRenderFlags.None
                && !parms.dead
                && parms.rotDrawMode == RotDrawMode.Fresh
                && !parms.statueColor.HasValue)
            {
                CompPokemon cp = pawn.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    if (!pawn.Downed && pawn.Spawned)
                    {
                        parms.facing = ComputeVisualFacing(pawn, cp, parms.facing);
                    }
                    if (PokemonColonyMod.Settings.enableAnimatedSprites)
                    {
                        float now = PokemonAnimAtlasCache.AnimNowSeconds();
                        float phase = (pawn.thingIDNumber % 53) * 0.41f;
                        bool sleeping = IsPokemonSleeping(pawn);
                        bool frozen = IsPokemonFrozen(pawn);
                        bool moving = !sleeping && !frozen && pawn.pather != null && pawn.pather.MovingNow;
                        bool floating = IsFloatingSpecies(cp);

                        PokemonAnimState animState = PokemonAnimState.Idle;
                        int frameIdx = 0;

                        if (sleeping)
                        {
                            animState = PokemonAnimState.Sleep;
                            frameIdx = frozen ? 0 : Mathf.FloorToInt((now + phase) * 1.4f);
                        }
                        else if (now < cp.animHurtUntilTime + 0.12f)
                        {
                            animState = PokemonAnimState.Hurt;
                            float progH = 1f - Mathf.Clamp01((cp.animHurtUntilTime + 0.12f - now) / 0.34f);
                            frameIdx = Mathf.Clamp(Mathf.FloorToInt(progH * 2f), 0, 1);
                        }
                        else if (now < cp.animShootUntilTime)
                        {
                            animState = PokemonAnimState.Shoot;
                            float progS = 1f - Mathf.Clamp01((cp.animShootUntilTime - now) / 0.48f);
                            frameIdx = Mathf.Clamp(Mathf.FloorToInt(progS * 4f), 0, 3);
                        }
                        else if (now < cp.animLungeUntilTime + 0.25f)
                        {
                            animState = PokemonAnimState.Attack;
                            float prog = 1f - Mathf.Clamp01((cp.animLungeUntilTime + 0.25f - now) / 0.49f);
                            frameIdx = Mathf.Clamp(Mathf.FloorToInt(prog * 4f), 0, 3);
                        }
                        else if (now < cp.animChargeUntilTime)
                        {
                            animState = PokemonAnimState.Charge;
                            float progC = 1f - Mathf.Clamp01((cp.animChargeUntilTime - now) / Math.Max(0.18f, cp.animChargeDuration));
                            frameIdx = Mathf.Clamp(Mathf.FloorToInt(progC * 4f), 0, 3);
                        }
                        else if (now < cp.animJoyUntilTime)
                        {
                            animState = PokemonAnimState.Hop;
                            float progJ = 1f - Mathf.Clamp01((cp.animJoyUntilTime - now) / Math.Max(0.25f, cp.animJoyDuration));
                            frameIdx = Mathf.FloorToInt(progJ * 4f);
                        }
                        else if (moving)
                        {
                            animState = PokemonAnimState.Walk;
                            frameIdx = frozen ? 0 : Mathf.FloorToInt((now + phase) * 7.5f);
                        }
                        else if (floating)
                        {
                            animState = PokemonAnimState.Walk;
                            frameIdx = frozen ? 0 : Mathf.FloorToInt((now + phase) * 4.2f);
                        }
                        else
                        {
                            animState = PokemonAnimState.Idle;
                            frameIdx = frozen ? 0 : Mathf.FloorToInt((now + phase) * 2.2f);
                        }

                        Material sharedMat;
                        Texture2D frameTex;
                        if (PokemonAnimAtlasCache.TryGetAnimFrame(pawn, cp, animState, parms.facing, frameIdx, out sharedMat, out frameTex))
                        {
                            Color col = node.ColorFor(pawn);
                            if (parms.tint != Color.white)
                            {
                                col = new Color(col.r * parms.tint.r, col.g * parms.tint.g, col.b * parms.tint.b, col.a * parms.tint.a);
                            }
                            if (Mathf.Approximately(col.r, 1f)
                                && Mathf.Approximately(col.g, 1f)
                                && Mathf.Approximately(col.b, 1f)
                                && Mathf.Approximately(col.a, 1f))
                            {
                                return sharedMat;
                            }
                            try
                            {
                                if (cp.animRuntimeTintMats == null)
                                {
                                    cp.animRuntimeTintMats = new Material[32];
                                }
                                int tintSlot = ((int)animState & 7) * 4 + (frameIdx & 3);
                                if (cp.animRuntimeTintMats[tintSlot] == null)
                                {
                                    cp.animRuntimeTintMats[tintSlot] = new Material(ShaderDatabase.Cutout);
                                }
                                Material frameMat = cp.animRuntimeTintMats[tintSlot];
                                frameMat.mainTexture = frameTex;
                                frameMat.color = col;
                                return frameMat;
                            }
                            catch
                            {
                                return sharedMat;
                            }
                        }
                    }
                }
            }
            return base.GetFinalizedMaterial(node, parms);
        }

        public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
        {
            Vector3 off = base.OffsetFor(node, parms, out pivot);
            Pawn pawn = parms.pawn;
            if (pawn == null || pawn.Dead || pawn.Downed) return off;
            CompPokemon cp = pawn.TryGetComp<CompPokemon>();
            if (cp == null) return off;

            float now = PokemonAnimAtlasCache.AnimNowSeconds();
            float phase = (pawn.thingIDNumber % 53) * 0.41f;
            bool sleeping = IsPokemonSleeping(pawn);
            bool frozen = IsPokemonFrozen(pawn);
            bool moving = !sleeping && !frozen && pawn.pather != null && pawn.pather.MovingNow;

            bool hasAnim = PokemonColonyMod.Settings.enableAnimatedSprites && cp.animHasSheetCached;

            // 1. 冰冻寒颤 / 飞行幽灵悬浮 / 地面步态（已接入序列帧时柔化弹跳避免与扇翅/迈步叠加生硬）
            if (frozen)
            {
                off.x += Mathf.Sin(now * 48f + phase) * 0.028f;
            }
            else if (!sleeping)
            {
                bool levitateBuff = PokemonDefOf.PKC_LevitateBuff != null
                    && pawn.health != null
                    && pawn.health.hediffSet != null
                    && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LevitateBuff) != null;
                if (levitateBuff)
                {
                    off.z += 0.14f + 0.045f * Mathf.Sin(now * 5.0f + phase);
                }
                else if (IsFloatingSpecies(cp))
                {
                    float amp = hasAnim ? 0.042f : 0.055f;
                    float hover = (hasAnim ? 0.06f : 0.08f) + amp * Mathf.Sin(now * 4.2f + phase);
                    off.z += hover;
                }
                else if (moving)
                {
                    float bounceAmp = hasAnim ? 0.032f : 0.095f;
                    float bounce = Mathf.Abs(Mathf.Sin(now * 12.5f + phase)) * bounceAmp;
                    off.z += bounce;
                }
            }

            // 2. 施放招式前冲扑击 / 远程发射微震动画
            if (now < cp.animLungeUntilTime)
            {
                float rem = Mathf.Clamp01((cp.animLungeUntilTime - now) / 0.24f);
                float curve = Mathf.Sin(rem * Mathf.PI);
                off += cp.animLungeDir * (0.28f * curve);
            }
            else if (now < cp.animShootUntilTime)
            {
                float remS = Mathf.Clamp01((cp.animShootUntilTime - now) / 0.48f);
                float recoil = Mathf.Sin(remS * Mathf.PI);
                off -= cp.animShootDir * (0.09f * recoil);
            }

            // 3. 蓄力觉醒弹出位移（后半程向上挺身）
            if (now < cp.animChargeUntilTime)
            {
                float prog = 1f - Mathf.Clamp01((cp.animChargeUntilTime - now) / Math.Max(0.18f, cp.animChargeDuration));
                if (prog > 0.45f)
                {
                    float jumpT = (prog - 0.45f) / 0.55f;
                    off.z += Mathf.Sin(jumpT * Mathf.PI) * 0.16f;
                }
                else
                {
                    off.z -= (prog / 0.45f) * 0.05f;
                }
            }

            // 4. 欢呼双连跳（收服 / 释放 / 升级 / 治愈 / 进化完成）
            if (now < cp.animJoyUntilTime)
            {
                float progJ = 1f - Mathf.Clamp01((cp.animJoyUntilTime - now) / Math.Max(0.25f, cp.animJoyDuration));
                off.z += Mathf.Abs(Mathf.Sin(progJ * Mathf.PI * 2f)) * 0.21f;
            }

            // 5. 受击微击退与高频抖动
            if (now < cp.animKnockbackUntilTime)
            {
                float remKb = Mathf.Clamp01((cp.animKnockbackUntilTime - now) / 0.24f);
                off += cp.animKnockbackDir * (0.18f * Mathf.Sin(remKb * Mathf.PI));
            }
            if (now < cp.animHurtUntilTime)
            {
                float remH = Mathf.Clamp01((cp.animHurtUntilTime - now) / 0.22f);
                float shake = Mathf.Sin(now * 62f) * 0.09f * remH;
                off.x += shake;
            }

            return off;
        }

        public override Quaternion RotationFor(PawnRenderNode node, PawnDrawParms parms)
        {
            Quaternion rot = base.RotationFor(node, parms);
            Pawn pawn = parms.pawn;
            if (pawn == null || pawn.Dead || pawn.Downed) return rot;
            CompPokemon cp = pawn.TryGetComp<CompPokemon>();
            if (cp == null) return rot;

            float now = PokemonAnimAtlasCache.AnimNowSeconds();
            float phase = (pawn.thingIDNumber % 53) * 0.41f;
            float tiltDeg = 0f;
            bool sleeping = IsPokemonSleeping(pawn);
            bool frozen = IsPokemonFrozen(pawn);

            if (sleeping)
            {
                tiltDeg += 7.5f + Mathf.Sin(now * 1.6f + phase) * 2.2f;
            }
            else if (!frozen && pawn.pather != null && pawn.pather.MovingNow)
            {
                // 行走时左右俏皮轻微摇摆（序列帧启用时减小摇摆倾角）
                bool hasAnim = PokemonColonyMod.Settings.enableAnimatedSprites && cp.animHasSheetCached;
                float maxTilt = hasAnim
                    ? (IsFloatingSpecies(cp) ? 2.2f : 2.6f)
                    : (IsFloatingSpecies(cp) ? 4.0f : 5.8f);
                tiltDeg += Mathf.Sin(now * 12.5f + phase) * maxTilt;
            }
            if (now < cp.animJoyUntilTime)
            {
                float progJ = 1f - Mathf.Clamp01((cp.animJoyUntilTime - now) / Math.Max(0.25f, cp.animJoyDuration));
                tiltDeg += Mathf.Sin(progJ * Mathf.PI * 4f) * 9.5f;
            }
            if (now < cp.animLungeUntilTime)
            {
                float rem = Mathf.Clamp01((cp.animLungeUntilTime - now) / 0.24f);
                float dirSign = cp.animLungeDir.x >= 0f ? 1f : -1f;
                tiltDeg += dirSign * 14f * Mathf.Sin(rem * Mathf.PI);
            }

            if (Mathf.Abs(tiltDeg) > 0.05f)
            {
                rot = rot * Quaternion.AngleAxis(tiltDeg, Vector3.up);
            }
            return rot;
        }

        public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
        {
            Vector3 s = base.ScaleFor(node, parms);
            if (parms.pawn != null && !parms.pawn.Dead)
            {
                CompPokemon cp = parms.pawn.TryGetComp<CompPokemon>();
                float mult = 1.0f;
                if (cp != null && cp.isAlpha)
                {
                    mult *= 1.35f;
                }
                if (cp != null && !string.IsNullOrEmpty(cp.activeSpecialForm))
                {
                    mult *= PokemonFusionAndFormsHelper.GetRenderScaleMultiplier(cp.activeSpecialForm);
                }
                if (parms.pawn.health != null && parms.pawn.health.hediffSet != null)
                {
                    if (PokemonDefOf.PKC_Dynamaxed != null && parms.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                    {
                        bool isGMax = cp != null && PokemonGimmickHelper.CanGigantamax(cp.Props.speciesKey);
                        mult *= (isGMax ? 1.95f : 1.85f);
                    }
                    else
                    {
                        if (PokemonDefOf.PKC_PrimalAwakening != null && parms.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                        {
                            mult *= 1.35f;
                        }
                        if (PokemonDefOf.PKC_UltraBurst != null && parms.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                        {
                            mult *= 1.30f;
                        }
                        if (PokemonDefOf.PKC_MegaAwakening != null && parms.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                        {
                            mult *= 1.15f;
                        }
                    }
                }
                float finalMult = Mathf.Min(mult, 2.05f);
                s *= finalMult;

                // 蓄力压低与膨胀 + 睡眠缓呼吸 + 常态生命呼吸
                if (!parms.pawn.Downed)
                {
                    float now = PokemonAnimAtlasCache.AnimNowSeconds();
                    float phase = (parms.pawn.thingIDNumber % 53) * 0.41f;
                    bool frozen = IsPokemonFrozen(parms.pawn);
                    bool sleeping = IsPokemonSleeping(parms.pawn);
                    if (!frozen)
                    {
                        float rate = sleeping ? 1.7f : 3.4f;
                        float amp = sleeping ? 0.048f : 0.032f;
                        float breath = 1.0f + amp * Mathf.Sin(now * rate + phase);
                        s.z *= breath;
                        s.x *= (2.0f - breath);
                    }
                    if (cp != null && now < cp.animChargeUntilTime)
                    {
                        float prog = 1f - Mathf.Clamp01((cp.animChargeUntilTime - now) / Math.Max(0.18f, cp.animChargeDuration));
                        if (prog <= 0.45f)
                        {
                            float sq = prog / 0.45f;
                            s.z *= (1.0f - 0.14f * sq);
                            s.x *= (1.0f + 0.14f * sq);
                        }
                        else
                        {
                            float ex = Mathf.Sin(((prog - 0.45f) / 0.55f) * Mathf.PI);
                            s.z *= (1.0f + 0.18f * ex);
                            s.x *= (1.0f + 0.08f * ex);
                        }
                    }
                    if (cp != null && now < cp.animEvoUntilTime)
                    {
                        float eu = 1f - Mathf.Clamp01((cp.animEvoUntilTime - now) / Math.Max(0.5f, cp.animEvoDuration));
                        if (eu < 0.78f)
                        {
                            // 进化收缩爆发节奏缩放
                            float evoPulse = 1.0f + 0.22f * Mathf.Sin(eu * 24f);
                            s *= evoPulse;
                        }
                        else
                        {
                            float pop = Mathf.Sin(((eu - 0.78f) / 0.22f) * Mathf.PI);
                            s *= (1.0f + 0.28f * pop);
                        }
                    }
                }
            }
            return s;
        }
    }

    public class PawnRenderNode_PokemonBody : PawnRenderNode_AnimalPart_Body
    {
        private static readonly object TexExistsCacheLock = new object();
        private static readonly Dictionary<string, bool> FormTexExistsCache =
            new System.Collections.Generic.Dictionary<string, bool>(StringComparer.Ordinal);
        private static readonly Dictionary<string, bool> FormShinyTexExistsCache =
            new System.Collections.Generic.Dictionary<string, bool>(StringComparer.Ordinal);
        private static readonly Dictionary<string, bool> DessicatedTexExistsCache =
            new System.Collections.Generic.Dictionary<string, bool>(StringComparer.Ordinal);

        private static readonly Color[] ShinyPalettes = new Color[]
        {
            new Color(1.00f, 0.88f, 0.45f, 1.0f), // 耀金异色
            new Color(0.68f, 0.96f, 1.00f, 1.0f), // 冰晶青异色
            new Color(1.00f, 0.68f, 0.78f, 1.0f), // 樱桃粉异色
            new Color(0.70f, 1.00f, 0.74f, 1.0f), // 翡翠绿异色
            new Color(0.84f, 0.68f, 1.00f, 1.0f), // 幻梦紫异色
            new Color(1.00f, 0.76f, 0.56f, 1.0f)  // 琥珀橙异色
        };

        public PawnRenderNode_PokemonBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public static string ResolveActiveFormTexKey(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || comp == null || comp.Props == null) return "";
            string spk = comp.Props.speciesKey ?? "";

            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                HediffSet hs = pawn.health.hediffSet;
                if (PokemonDefOf.PKC_Dynamaxed != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    if (spk == "eternatus") return "eternatus_eternamax";
                    if (PokemonGimmickHelper.CanGigantamax(spk)) return "gmax_" + spk;
                }
                if (PokemonDefOf.PKC_UltraBurst != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                {
                    return "ultra_necrozma";
                }
                if (PokemonDefOf.PKC_PrimalAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                {
                    if (spk == "groudon") return "primal_groudon";
                    if (spk == "kyogre") return "primal_kyogre";
                }
                if (PokemonDefOf.PKC_BattleBond != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null)
                {
                    if (spk == "greninja") return "ash_greninja";
                }
                if (PokemonDefOf.PKC_MegaAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(spk, comp.activeMegaFormId);
                    if (mf != null && !string.IsNullOrEmpty(mf.formId))
                    {
                        return "mega_" + mf.formId;
                    }
                }
            }

            if (!string.IsNullOrEmpty(comp.activeSpecialForm) && comp.activeSpecialForm != "normal")
            {
                if (comp.activeSpecialForm.StartsWith("season_", StringComparison.Ordinal))
                {
                    return comp.activeSpecialForm + "_" + spk;
                }
                return comp.activeSpecialForm;
            }
            return "";
        }

        public static bool HasDedicatedFormTexture(string formTexKey)
        {
            if (string.IsNullOrEmpty(formTexKey)) return false;
            bool exists;
            lock (TexExistsCacheLock)
            {
                if (FormTexExistsCache.TryGetValue(formTexKey, out exists))
                {
                    return exists;
                }
            }
            string texPath = "Things/Pawn/PokemonForms/" + formTexKey + "/" + formTexKey;
            exists = ContentFinder<Texture2D>.Get(texPath + "_south", false) != null;
            lock (TexExistsCacheLock)
            {
                FormTexExistsCache[formTexKey] = exists;
            }
            return exists;
        }

        public static bool HasShinyFormTexture(string formTexKey)
        {
            if (string.IsNullOrEmpty(formTexKey)) return false;
            bool exists;
            lock (TexExistsCacheLock)
            {
                if (FormShinyTexExistsCache.TryGetValue(formTexKey, out exists))
                {
                    return exists;
                }
            }
            exists = ContentFinder<Texture2D>.Get(
                "Things/Pawn/PokemonFormsShiny/" + formTexKey + "/" + formTexKey + "_Shiny_south", false) != null;
            lock (TexExistsCacheLock)
            {
                FormShinyTexExistsCache[formTexKey] = exists;
            }
            return exists;
        }

        private static bool HasDessicatedTexture(string folder, out string texPath)
        {
            texPath = null;
            if (string.IsNullOrEmpty(folder)) return false;
            texPath = "Things/Pawn/PokemonDessicated/" + folder + "/" + folder + "_Dessicated";
            bool exists;
            lock (TexExistsCacheLock)
            {
                if (DessicatedTexExistsCache.TryGetValue(texPath, out exists))
                {
                    return exists;
                }
            }
            exists = ContentFinder<Texture2D>.Get(texPath, false) != null;
            lock (TexExistsCacheLock)
            {
                DessicatedTexExistsCache[texPath] = exists;
            }
            return exists;
        }

        // 根据设置选择采样过滤模式：默认 Bilinear 让 B1 xBRZ 柔和无狗牙，开启选项则使用硬边 Point。
        private static void MakeCrisp(Graphic graphic)
        {
            if (graphic == null) return;
            bool usePoint = PokemonColonyMod.Settings.usePixelPointFilter;
            FilterMode fMode = usePoint ? FilterMode.Point : FilterMode.Bilinear;
            int aniso = usePoint ? 0 : 2;
            try
            {
                Material[] mats = { graphic.MatSingle, graphic.MatWest, graphic.MatSouth, graphic.MatEast, graphic.MatNorth };
                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    if (mat != null && mat.mainTexture != null)
                    {
                        mat.mainTexture.filterMode = fMode;
                        mat.mainTexture.anisoLevel = aniso;
                    }
                }
            }
            catch
            {
                // Some Graphic subclasses only expose MatSingle; ignore the rest.
            }
        }

        protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
        {
            Graphic g = this.GraphicFor(pawn);
            if (g != null)
            {
                yield return g;
                yield return g;
            }
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            Graphic baseG = base.GraphicFor(pawn);
            if (pawn == null) return baseG;
            if (pawn.Dead)
            {
                if (pawn.Corpse != null && pawn.Corpse.GetRotStage() == RotStage.Dessicated)
                {
                    string desFolder = PokemonSpriteVariants.SpeciesFolder(pawn);
                    string desPath;
                    if (HasDessicatedTexture(desFolder, out desPath))
                    {
                        Vector2 dDrawSize = baseG != null ? baseG.drawSize : Vector2.one;
                        Shader dShader = (baseG != null && baseG.Shader != null) ? baseG.Shader : ShaderDatabase.Cutout;
                        Graphic desG = GraphicDatabase.Get<Graphic_Single>(desPath, dShader, dDrawSize, Color.white);
                        if (desG != null)
                        {
                            MakeCrisp(desG);
                            return desG;
                        }
                    }
                }
                return baseG;
            }
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            string key = ResolveActiveFormTexKey(pawn, comp);
            if (!string.IsNullOrEmpty(key) && HasDedicatedFormTexture(key))
            {
                Vector2 drawSize = baseG != null ? baseG.drawSize : Vector2.one;
                Shader shader = (baseG != null && baseG.Shader != null) ? baseG.Shader : ShaderDatabase.Cutout;
                if (comp != null && comp.isShiny && HasShinyFormTexture(key))
                {
                    Graphic scustom = GraphicDatabase.Get<Graphic_Multi>(
                        "Things/Pawn/PokemonFormsShiny/" + key + "/" + key + "_Shiny", shader, drawSize, Color.white);
                    if (scustom != null)
                    {
                        MakeCrisp(scustom);
                        return scustom;
                    }
                }
                Graphic custom = GraphicDatabase.Get<Graphic_Multi>(
                    "Things/Pawn/PokemonForms/" + key + "/" + key, shader, drawSize, Color.white);
                if (custom != null)
                {
                    MakeCrisp(custom);
                    return custom;
                }
            }

            string variantPath;
            if (comp != null && PokemonSpriteVariants.TryGetVariantPath(pawn, comp, out variantPath))
            {
                Vector2 vDrawSize = baseG != null ? baseG.drawSize : Vector2.one;
                Shader vShader = (baseG != null && baseG.Shader != null) ? baseG.Shader : ShaderDatabase.Cutout;
                Graphic variant = GraphicDatabase.Get<Graphic_Multi>(variantPath, vShader, vDrawSize, Color.white);
                if (variant != null)
                {
                    MakeCrisp(variant);
                    return variant;
                }
            }
            MakeCrisp(baseG);
            return baseG;
        }

        private static Color GetTeraTintColor(string teraType)
        {
            if (teraType == "火") return new Color(1.00f, 0.45f, 0.25f, 1.0f);
            if (teraType == "水") return new Color(0.35f, 0.72f, 1.00f, 1.0f);
            if (teraType == "电") return new Color(1.00f, 0.92f, 0.28f, 1.0f);
            if (teraType == "草") return new Color(0.42f, 0.96f, 0.48f, 1.0f);
            if (teraType == "冰") return new Color(0.58f, 0.96f, 1.00f, 1.0f);
            if (teraType == "格斗") return new Color(0.95f, 0.42f, 0.35f, 1.0f);
            if (teraType == "毒") return new Color(0.78f, 0.42f, 0.95f, 1.0f);
            if (teraType == "地面") return new Color(0.90f, 0.72f, 0.40f, 1.0f);
            if (teraType == "飞行") return new Color(0.68f, 0.86f, 1.00f, 1.0f);
            if (teraType == "超能力") return new Color(1.00f, 0.48f, 0.78f, 1.0f);
            if (teraType == "虫") return new Color(0.72f, 0.92f, 0.35f, 1.0f);
            if (teraType == "岩石") return new Color(0.84f, 0.76f, 0.50f, 1.0f);
            if (teraType == "幽灵") return new Color(0.58f, 0.45f, 0.95f, 1.0f);
            if (teraType == "龙") return new Color(0.48f, 0.55f, 1.00f, 1.0f);
            if (teraType == "恶") return new Color(0.52f, 0.46f, 0.60f, 1.0f);
            if (teraType == "钢") return new Color(0.78f, 0.85f, 0.92f, 1.0f);
            if (teraType == "妖精") return new Color(1.00f, 0.65f, 0.90f, 1.0f);
            return new Color(0.92f, 0.95f, 1.00f, 1.0f);
        }

        public override Color ColorFor(Pawn pawn)
        {
            Color baseColor = base.ColorFor(pawn);
            if (pawn == null)
            {
                return baseColor;
            }
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            float nowAnim = PokemonAnimAtlasCache.AnimNowSeconds();
            if (comp != null && nowAnim < comp.animEvoUntilTime)
            {
                float eu = 1f - Mathf.Clamp01((comp.animEvoUntilTime - nowAnim) / Math.Max(0.5f, comp.animEvoDuration));
                float whiteMix = eu < 0.78f ? (0.72f + 0.28f * Mathf.Abs(Mathf.Sin(eu * 18f))) : Mathf.Clamp01(1f - (eu - 0.78f) / 0.22f);
                return Color.Lerp(baseColor, new Color(1.0f, 1.0f, 1.0f, baseColor.a), whiteMix);
            }
            if (comp != null && nowAnim < comp.animHurtUntilTime)
            {
                return new Color(1.0f, 0.72f, 0.72f, baseColor.a);
            }
            string activeFormTexKey = ResolveActiveFormTexKey(pawn, comp);
            bool hasDedicatedTex = !string.IsNullOrEmpty(activeFormTexKey) && HasDedicatedFormTexture(activeFormTexKey);

            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_Dynamaxed != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    // 有独立超极巨/无极巨贴图时仅叠轻柔暗红辉光，保留形态本体细节
                    float gFactor = hasDedicatedTex ? 0.78f : 0.56f;
                    return new Color(
                        Mathf.Clamp01(baseColor.r * 0.95f + 0.10f),
                        baseColor.g * gFactor,
                        Mathf.Clamp01(baseColor.b * 0.84f + 0.08f),
                        baseColor.a
                    );
                }
                if (PokemonDefOf.PKC_Terastallized != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized) != null)
                {
                    Color teraTint = GetTeraTintColor(comp != null ? comp.GetTeraType() : "一般");
                    return new Color(
                        Mathf.Clamp01(baseColor.r * 0.65f + teraTint.r * 0.55f),
                        Mathf.Clamp01(baseColor.g * 0.65f + teraTint.g * 0.55f),
                        Mathf.Clamp01(baseColor.b * 0.65f + teraTint.b * 0.55f),
                        baseColor.a
                    );
                }
                if (!hasDedicatedTex)
                {
                    if (PokemonDefOf.PKC_UltraBurst != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                    {
                        return new Color(1.00f, 0.95f, 0.65f, baseColor.a);
                    }
                    if (PokemonDefOf.PKC_PrimalAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                    {
                        bool isKyogre = comp != null && comp.Props != null && comp.Props.speciesKey == "kyogre";
                        Color pTint = isKyogre ? new Color(0.45f, 0.85f, 1.00f) : new Color(1.00f, 0.55f, 0.30f);
                        return new Color(
                            Mathf.Clamp01(baseColor.r * 0.68f + pTint.r * 0.40f),
                            Mathf.Clamp01(baseColor.g * 0.68f + pTint.g * 0.40f),
                            Mathf.Clamp01(baseColor.b * 0.68f + pTint.b * 0.40f),
                            baseColor.a
                        );
                    }
                    if (PokemonDefOf.PKC_BattleBond != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null)
                    {
                        return new Color(
                            baseColor.r * 0.72f,
                            Mathf.Clamp01(baseColor.g * 0.88f + 0.10f),
                            1.00f,
                            baseColor.a
                        );
                    }
                    if (PokemonDefOf.PKC_MegaAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                    {
                        MegaFormInfo mf = comp != null ? PokemonGimmickHelper.FindMegaForm(comp.Props.speciesKey, comp.activeMegaFormId) : null;
                        Color mc = mf != null ? mf.tintColor : new Color(0.95f, 0.78f, 1.00f);
                        return new Color(
                            baseColor.r * mc.r,
                            baseColor.g * mc.g,
                            baseColor.b * mc.b,
                            baseColor.a
                        );
                    }
                }
            }
            if (!hasDedicatedTex && comp != null && !string.IsNullOrEmpty(comp.activeSpecialForm))
            {
                Color formTint;
                if (PokemonFusionAndFormsHelper.TryGetRenderTint(comp.activeSpecialForm, out formTint))
                {
                    return new Color(
                        Mathf.Clamp01(baseColor.r * 0.72f + formTint.r * 0.34f),
                        Mathf.Clamp01(baseColor.g * 0.72f + formTint.g * 0.34f),
                        Mathf.Clamp01(baseColor.b * 0.72f + formTint.b * 0.34f),
                        baseColor.a
                    );
                }
            }
            if (comp != null && comp.isShiny && (PokemonSpriteVariants.HasShinyTexture(pawn) || (hasDedicatedTex && HasShinyFormTexture(activeFormTexKey))))
            {
                return baseColor;
            }
            if (comp != null && comp.isShiny)
            {
                int idx = Math.Abs(comp.Props.speciesId) % ShinyPalettes.Length;
                Color tint = ShinyPalettes[idx];
                return new Color(
                    baseColor.r * tint.r,
                    baseColor.g * tint.g,
                    baseColor.b * tint.b,
                    baseColor.a
                );
            }
            if (comp != null && comp.isAlpha)
            {
                return new Color(
                    baseColor.r * 1.00f,
                    baseColor.g * 0.90f,
                    baseColor.b * 0.85f,
                    baseColor.a
                );
            }
            return baseColor;
        }
    }
}
