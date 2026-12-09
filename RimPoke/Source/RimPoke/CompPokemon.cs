using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace RimPoke
{
    public class PokemonStoneEvolution
    {
        public string stoneDefName;
        public string targetDefName;
        public string targetLabel;
        public string requiredGender = "";
        public string requiredTimeOfDay = "";

        public PokemonStoneEvolution()
        {
        }
    }

    public class PokemonLevelEvolution
    {
        public string targetDefName;
        public int requiredLevel = 16;
        public string targetLabel;
        public int requiredFriendship = 0;
        public string requiredTimeOfDay = "";
        public string requiredGender = "";
        public string requiredMoveDefName = "";
        public string requiredMoveType = "";
        public bool requireRain = false;
        public int physicalStatCmp = -99;
        public string requiredAllyDefName = "";
        public string requiredAllyType = "";
        public string conditionSummary = "";

        public PokemonLevelEvolution()
        {
        }
    }

    public class CompProperties_Pokemon : CompProperties
    {
        public string speciesKey;
        public int speciesId = 0;
        public int evolutionStage = 1;
        public string primaryType;
        public string secondaryType;
        public string workSpecialty;
        public int baseLevel = 5;
        public int baseHp = 65;
        public int baseAtk = 65;
        public int baseDef = 65;
        public int baseSpA = 65;
        public int baseSpD = 65;
        public int baseSpe = 65;
        public string ability1 = "";
        public string ability2 = "";
        public string hiddenAbility = "";
        public int evYieldHp = 0;
        public int evYieldAtk = 0;
        public int evYieldDef = 0;
        public int evYieldSpA = 0;
        public int evYieldSpD = 0;
        public int evYieldSpe = 0;
        public float catchRate = 0.55f;
        public bool isLegendary = false;
        public bool isRareSpecial = false;
        public string evolvesToDefName;
        public int evolveLevel = 0;
        public string evolveLabel;
        public List<PokemonLevelEvolution> levelEvolutions = new List<PokemonLevelEvolution>();
        public List<PokemonStoneEvolution> stoneEvolutions = new List<PokemonStoneEvolution>();

        public CompProperties_Pokemon()
        {
            this.compClass = typeof(CompPokemon);
        }
    }

    public class CompPokemon : ThingComp
    {
        private static int reactiveDamageDepth;
        private static readonly string[] PokemonNatures = new string[]
        {
            "勤奋", "怕寂寞", "固执", "顽皮", "勇敢",
            "大胆", "坦率", "淘气", "乐天", "悠闲",
            "内敛", "慢吞吞", "害羞", "马虎", "冷静",
            "温和", "温顺", "慎重", "浮躁", "自大",
            "胆小", "急躁", "爽朗", "天真", "认真"
        };

        public int level = 0;
        public int xp = 0;
        public bool isShiny = false;
        public string natureName = "";
        public int friendship = 70;
        public int movePowerTier = 0;
        public bool autoWorkEnabled = true;

        public int ivPotential = -1;
        public int ivHp = -1;
        public int ivAtk = -1;
        public int ivDef = -1;
        public int ivSpA = -1;
        public int ivSpD = -1;
        public int ivSpe = -1;
        public int evHp = 0;
        public int evAtk = 0;
        public int evDef = 0;
        public int evSpA = 0;
        public int evSpD = 0;
        public int evSpe = 0;
        public int abilitySlot = -1;
        public string abilityName = "";
        public bool everstoneActive = false;
        public string heldItemDefName = "";
        public int heldItemCooldownUntilTick = 0;
        public bool caughtInLuxuryBall = false;
        public int ecologyDepartureTick;
        public string caughtBallDefName = "";
        public string lastUsedMoveDefName = "";
        public int consecutiveMoveCount = 0;
        public int combatStance = 0;
        public IntVec3 holdPosition = IntVec3.Invalid;
        public float transformedAtkScore = 0f;
        public float transformedDefScore = 0f;
        public string transformedType = "";
        public bool isAlpha = false;
        public bool alphaLootDropped = false;
        public List<string> rimTraits = new List<string>();
        public List<string> disabledWorkKeys = new List<string>();
        public string teraType = "";
        public int nextTeraTick = 0;
        public float substituteShieldHp = 0f;
        public int lastProtectTick = -10000;
        public List<string> autoCastDisabledAbilities = new List<string>();
        public int assignedWatchPostId = -1;
        public int nextHabitatEvalTick = 0;
        public string activeMegaFormId = "";
        public int nextDynamaxTick = 0;
        public float dynamaxShieldHp = 0f;
        public int nextZMoveTick = 0;
        public int nextPrimalTick = 0;
        private Pawn lastAttackerPawn = null;

        public List<string> learnedTmAbilities = new List<string>();
        public List<string> inheritedEggMoves = new List<string>();
        public List<string> hiddenBarAbilities = new List<string>();
        public int disguiseBrokenUntilTick = 0;
        public string proteanOverrideType = "";
        public int proteanUntilTick = 0;
        public int unburdenUntilTick = 0;
        public int nextTerrainMakerTick = 0;
        public string activeSpecialForm = "";
        public string fusedFormId = "";
        public int fusedPartnerId = -1;
        public int cramorantCharge = 0;
        public int iceFaceBrokenUntilTick = 0;
        public bool palafinHeroReady = false;
        public int aiTacticPreset = 0;
        public bool tankGuardMode = false;
        public string preferredHeldItemDefName = "";
        public bool autoHealEnabled = true;

        public int nextMoveTick = 0;
        public int nextWorkSearchTick = 0;
        public int nextSpecialTick = 0;
        public int nextMegaTick = 0;
        public int nextSlowStartResetTick = 0;
        private int nextAuraTick = 0;
        private int nextShinyFleckTick = 0;
        private int nextPickupTick = 0;
        private int nextIntimidateTick = 0;
        private int nextWeatherAbilityTick = 0;
        private int nextResourceProduceTick = 0;
        private int nextMoodTick = 0;
        private int nextTamenessRefreshTick = 0;
        private int nextAlphaFleckTick = 0;
        public int nextGentleGatherTick = 0;
        private bool notifiedReadyToEvolve = false;

        // v5.8.0 纯运行时动画状态（不序列化，零存档负担）
        public float animLungeUntilTime = 0f;
        public Vector3 animLungeDir = Vector3.zero;
        public float animShootUntilTime = 0f;
        public Vector3 animShootDir = Vector3.zero;
        public float animHurtUntilTime = 0f;
        public float animChargeUntilTime = 0f;
        public float animChargeDuration = 0.55f;
        public float animJoyUntilTime = 0f;
        public float animJoyDuration = 0.65f;
        public float animKnockbackUntilTime = 0f;
        public Vector3 animKnockbackDir = Vector3.zero;
        public float animEvoUntilTime = 0f;
        public float animEvoDuration = 2.25f;
        private string lastRenderedFormTexKey = "";
        public int animLookTargetCheckTick = -9999;
        public Rot4 animLookAtRot = Rot4.Invalid;
        public bool animHasSheetCached = false;
        public Material animRuntimeTintMat = null;
        public Material[] animRuntimeTintMats = null;
        // A 类特性运行时状态（非持久化，脱战自动归零）
        public int lastDownloadTargetId = -1;
        public int nextDownloadTick = 0;
        public string tracedAbilityName = "";
        public int tracedAbilityUntilTick = 0;
        public int nextTraceFallbackTick = 0;
        public int nextSpicySprayTick = 0;
        public int nextSteadfastTick = 0;
        public int nextDancerEchoTick = 0;
        public int nextWeakArmorTick = 0;

        public void TriggerLungeAnim(Vector3 dir)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            this.animLungeDir = flat.normalized;
            this.animLungeUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + 0.24f;
        }

        public void TriggerShootAnim(Vector3 dir, float duration = 0.48f)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            this.animShootDir = flat.normalized;
            this.animShootUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + Mathf.Max(0.20f, duration);
        }

        public void TriggerHurtAnim()
        {
            this.animHurtUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + 0.22f;
        }

        public void TriggerChargeAnim(float duration = 0.55f)
        {
            float d = Mathf.Max(0.18f, duration);
            this.animChargeDuration = d;
            this.animChargeUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + d;
        }

        public void TriggerJoyAnim(float duration = 0.65f)
        {
            float d = Mathf.Max(0.25f, duration);
            this.animJoyDuration = d;
            this.animJoyUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + d;
        }

        public void TriggerKnockbackAnim(Vector3 dir, float duration = 0.24f)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.back;
            this.animKnockbackDir = flat.normalized;
            this.animKnockbackUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + Mathf.Max(0.12f, duration);
        }

        public void TriggerEvoAnim(float duration = 2.25f)
        {
            float d = Mathf.Max(0.5f, duration);
            this.animEvoDuration = d;
            this.animEvoUntilTime = PokemonAnimAtlasCache.AnimNowSeconds() + d;
        }

        private void UpdateIdleLookAndAnimCacheOnMainThread(Pawn pawn)
        {
            if (pawn == null || pawn.Dead)
            {
                this.animLookAtRot = Rot4.Invalid;
                this.animHasSheetCached = false;
                return;
            }
            this.animHasSheetCached = PokemonAnimAtlasCache.HasSheetFor(pawn, this);

            if (!RimPokeMod.Settings.enableIdleLookAround
                || pawn.Downed
                || !pawn.Spawned
                || pawn.Map == null
                || pawn.Map.mapPawns == null
                || PawnRenderNodeWorker_PokemonBody.IsPokemonSleeping(pawn)
                || PawnRenderNodeWorker_PokemonBody.IsPokemonFrozen(pawn)
                || (pawn.pather != null && pawn.pather.MovingNow))
            {
                this.animLookAtRot = Rot4.Invalid;
                return;
            }

            Rot4 foundRot = Rot4.Invalid;
            IReadOnlyList<Pawn> colonists = pawn.Map.mapPawns.FreeColonistsSpawned;
            if (colonists != null)
            {
                IntVec3 pPos = pawn.Position;
                int bestDistSq = 9; // ~3 格内亲密对视
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn col = colonists[i];
                    if (col == null || col.Dead || col.Downed || !col.Spawned) continue;
                    int dx = col.Position.x - pPos.x;
                    int dz = col.Position.z - pPos.z;
                    int dSq = dx * dx + dz * dz;
                    if (dSq > 0 && dSq <= bestDistSq)
                    {
                        bestDistSq = dSq;
                        foundRot = PawnRenderNodeWorker_PokemonBody.DirectionFromVector((float)dx, (float)dz, pawn.Rotation);
                    }
                }
            }
            this.animLookAtRot = foundRot;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            Pawn p = this.parent as Pawn;
            if (p != null && p.Spawned && !p.Dead)
            {
                PokemonVfxHelper.DrawPersistentPawnOverlays(p, this, p.DrawPos);
            }
        }

        public bool HasAnyActiveGimmick(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null) return false;
            HediffSet hs = pawn.health.hediffSet;
            return (PokemonDefOf.PKC_MegaAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                || (PokemonDefOf.PKC_Terastallized != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized) != null)
                || (PokemonDefOf.PKC_Dynamaxed != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                || (PokemonDefOf.PKC_PrimalAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                || (PokemonDefOf.PKC_UltraBurst != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                || (PokemonDefOf.PKC_BattleBond != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null);
        }

        public bool IsAirBalloonActive()
        {
            return string.Equals(this.heldItemDefName, "PKC_AirBalloon", StringComparison.Ordinal)
                && Find.TickManager.TicksGame >= this.heldItemCooldownUntilTick;
        }

        public bool CanStillEvolve()
        {
            return this.GetAllLevelEvolutions().Count > 0
                || (this.Props != null && this.Props.stoneEvolutions != null && this.Props.stoneEvolutions.Count > 0);
        }

        public string GetRawEffectiveAbilityName(Pawn pawn)
        {
            if (pawn != null && !pawn.Dead && pawn.health != null && pawn.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_PrimalAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                {
                    if (this.Props.speciesKey == "groudon") return "终结之地";
                    if (this.Props.speciesKey == "kyogre") return "始源之海";
                }
                if (PokemonDefOf.PKC_UltraBurst != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                {
                    return "脑核之力";
                }
                if (PokemonDefOf.PKC_MegaAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, this.activeMegaFormId);
                    if (mf != null && !string.IsNullOrEmpty(mf.megaAbility))
                    {
                        return PokemonTraitRuntime.NormalizeAbilityName(mf.megaAbility);
                    }
                }
            }
            string formOverrideAb = PokemonFusionAndFormsHelper.GetOverrideAbility(this.activeSpecialForm);
            if (!string.IsNullOrEmpty(formOverrideAb))
            {
                return PokemonTraitRuntime.NormalizeAbilityName(formOverrideAb);
            }
            return PokemonTraitRuntime.NormalizeAbilityName(this.abilityName);
        }

        public string GetEffectiveAbilityName(Pawn pawn)
        {
            string resolved = this.GetRawEffectiveAbilityName(pawn);
            if (resolved == "复制"
                && !string.IsNullOrEmpty(this.tracedAbilityName)
                && Find.TickManager != null
                && Find.TickManager.TicksGame < this.tracedAbilityUntilTick)
            {
                resolved = this.tracedAbilityName;
            }
            if (!string.IsNullOrEmpty(resolved)
                && !PokemonTraitRuntime.IsAbilityUnsuppressableByGas(resolved)
                && pawn != null && pawn.Spawned && pawn.Map != null
                && PokemonTraitRuntime.HasEnemyGasSuppression(pawn, pawn.Map))
            {
                return "";
            }
            return resolved;
        }

        public void GetActiveTypes(Pawn pawn, out string t1, out string t2)
        {
            t1 = this.Props != null ? (this.Props.primaryType ?? "一般") : "一般";
            t2 = this.Props != null ? (this.Props.secondaryType ?? "") : "";
            if (pawn != null && !pawn.Dead && pawn.health != null && pawn.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_PrimalAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null
                    && this.Props.speciesKey == "groudon")
                {
                    t1 = "地面";
                    t2 = "火";
                }
                else if (PokemonDefOf.PKC_UltraBurst != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                {
                    t1 = "超能力";
                    t2 = "龙";
                }
                else if (PokemonDefOf.PKC_MegaAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, this.activeMegaFormId);
                    if (mf != null)
                    {
                        t1 = mf.type1;
                        t2 = mf.type2 ?? "";
                    }
                }
                else if (!string.IsNullOrEmpty(this.activeSpecialForm))
                {
                    string sfT1, sfT2;
                    if (PokemonSpecialFormHelper.TryGetFormTypes(this.activeSpecialForm, out sfT1, out sfT2))
                    {
                        t1 = sfT1;
                        t2 = sfT2;
                    }
                }
                if (!this.IsTerastallized(pawn)
                    && !string.IsNullOrEmpty(this.proteanOverrideType)
                    && Find.TickManager.TicksGame < this.proteanUntilTick)
                {
                    t1 = this.proteanOverrideType;
                    t2 = "";
                }
            }
        }

        public void TriggerUnburdenIfApplicable(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return;
            if (this.GetEffectiveAbilityName(pawn) == "轻装")
            {
                this.unburdenUntilTick = Find.TickManager.TicksGame + 3000;
                if (pawn.Spawned && pawn.Map != null)
                {
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "轻装发动!", new Color(0.72f, 0.96f, 0.72f), 2.0f);
                }
            }
        }

        public string GetTeraType()
        {
            if (!string.IsNullOrEmpty(this.teraType))
            {
                return this.teraType;
            }
            if (this.Props != null && !string.IsNullOrEmpty(this.Props.primaryType))
            {
                return this.Props.primaryType;
            }
            return "一般";
        }

        public bool IsTerastallized(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && PokemonDefOf.PKC_Terastallized != null
                && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized) != null;
        }

        public void GetDefenseTypes(Pawn pawn, out string t1, out string t2)
        {
            if (this.IsTerastallized(pawn))
            {
                t1 = this.GetTeraType();
                t2 = "";
                return;
            }
            this.GetActiveTypes(pawn, out t1, out t2);
        }

        public void ActivateDynamax(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || PokemonDefOf.PKC_Dynamaxed == null
                || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn))
            {
                if (pawn.Spawned && pawn.Map != null)
                {
                    PKC_UI.Message("已启用互斥规则：该宝可梦已处于另一历代爆发状态，无法叠加激活。", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return;
            }
            this.nextDynamaxTick = Find.TickManager.TicksGame + 26000;
            this.dynamaxShieldHp = Mathf.Clamp(60f + this.EffectiveLevel * 1.4f + this.Props.baseHp * 0.45f, 60f, 220f);
            Hediff oldH = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed);
            if (oldH != null) pawn.health.RemoveHediff(oldH);
            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Dynamaxed, pawn, null), null, null, null);
            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            bool isGMax = PokemonGimmickHelper.CanGigantamax(this.Props.speciesKey);
            if (pawn.Spawned && pawn.Map != null)
            {
                Vector3 vp = pawn.Position.ToVector3Shifted();
                this.TriggerChargeAnim(0.60f);
                PokemonVfxHelper.SpawnAwakeningBurst(pawn.Map, vp, new Color(1.0f, 0.30f, 0.58f), 1.65f);
                PokemonVfxFrames.SpawnAwakeningFrameVfx(pawn.Map, vp, new Color(1.0f, 0.30f, 0.58f), "dynamax");
                FleckMaker.ThrowLightningGlow(vp, pawn.Map, 3.2f);
                FleckMaker.ThrowDustPuffThick(vp, pawn.Map, 2.5f, new Color(0.95f, 0.25f, 0.55f));
                PKC_UI.ThrowText(vp, pawn.Map, isGMax ? "超极巨化觉醒!" : "极巨化觉醒!", new Color(1.0f, 0.45f, 0.72f), 3.0f);
                PokemonAudio.PlaySfx("Dynamax", pawn.Map, pawn.Position);
                PokemonAudio.PlayCry(pawn);
                PKC_UI.Message(string.Format("暗红漩涡冲天而起！{0} 展开了【{1}】（极巨护盾 {2:F0}）！",
                    pawn.LabelShortCap, isGMax ? "超极巨化" : "极巨化", this.dynamaxShieldHp),
                    pawn, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        public void ActivateSpecialForm(Pawn pawn, bool silentAuto = false)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            string spk = this.Props.speciesKey ?? "";
            string kind = PokemonGimmickHelper.GetSpecialAwakenKind(spk);
            if (string.IsNullOrEmpty(kind)) return;

            if (RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn))
            {
                if (pawn.Spawned && pawn.Map != null && !silentAuto)
                {
                    PKC_UI.Message("已启用互斥规则：该宝可梦已处于另一历代爆发状态，无法叠加激活。", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return;
            }

            this.nextPrimalTick = Find.TickManager.TicksGame + 28000;
            HediffDef targetHediff = null;
            string toast = "";
            Color col = new Color(1.0f, 0.85f, 0.45f);
            string weatherToTrigger = "";

            if (kind == "primal_groudon")
            {
                targetHediff = PokemonDefOf.PKC_PrimalAwakening;
                toast = "原始回归·终结之地!";
                col = new Color(1.0f, 0.45f, 0.25f);
                weatherToTrigger = "Clear";
            }
            else if (kind == "primal_kyogre")
            {
                targetHediff = PokemonDefOf.PKC_PrimalAwakening;
                toast = "原始回归·始源之海!";
                col = new Color(0.35f, 0.80f, 1.0f);
                weatherToTrigger = "Rain";
            }
            else if (kind == "ultra_necrozma")
            {
                targetHediff = PokemonDefOf.PKC_UltraBurst;
                toast = "究极爆发·光辉大神!";
                col = new Color(1.0f, 0.94f, 0.55f);
            }
            else if (kind == "battle_bond")
            {
                targetHediff = PokemonDefOf.PKC_BattleBond;
                toast = "羁绊变身·小智版!";
                col = new Color(0.45f, 0.82f, 1.0f);
            }

            if (targetHediff != null)
            {
                Hediff oldH = pawn.health.hediffSet.GetFirstHediffOfDef(targetHediff);
                if (oldH != null) pawn.health.RemoveHediff(oldH);
                pawn.health.AddHediff(HediffMaker.MakeHediff(targetHediff, pawn, null), null, null, null);
            }
            if (!string.IsNullOrEmpty(weatherToTrigger) && pawn.Map != null && pawn.Map.weatherManager != null)
            {
                WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(weatherToTrigger, false);
                if (wd != null) pawn.Map.weatherManager.TransitionTo(wd);
            }
            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            if (pawn.Spawned && pawn.Map != null)
            {
                Vector3 vp = pawn.Position.ToVector3Shifted();
                this.TriggerChargeAnim(0.55f);
                PokemonVfxHelper.SpawnAwakeningBurst(pawn.Map, vp, col, 1.45f);
                PokemonVfxFrames.SpawnAwakeningFrameVfx(pawn.Map, vp, col, "mega");
                FleckMaker.ThrowLightningGlow(vp, pawn.Map, 3.0f);
                FleckMaker.ThrowDustPuffThick(vp, pawn.Map, 2.2f, col);
                PKC_UI.ThrowText(vp, pawn.Map, toast, col, 3.0f);
                PokemonAudio.PlaySfx("MegaAwaken", pawn.Map, pawn.Position);
                PokemonAudio.PlayCry(pawn);
                if (!silentAuto)
                {
                    PKC_UI.Message(string.Format("{0} 释放了传说共鸣：【{1}】！", pawn.LabelShortCap, toast),
                        pawn, MessageTypeDefOf.PositiveEvent, false);
                }
            }
        }

        public void TryAutoAwakenBattleBondOnKill(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Faction != Faction.OfPlayer || PokemonDefOf.PKC_BattleBond == null)
            {
                return;
            }
            if (!string.Equals(this.Props.speciesKey, "greninja", StringComparison.Ordinal)) return;
            if (pawn.health == null || pawn.health.hediffSet == null) return;
            if (pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null) return;
            if (Find.TickManager.TicksGame < this.nextPrimalTick) return;
            if (RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn)) return;

            this.ActivateSpecialForm(pawn, false);
        }

        public void ActivateTerastallize(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || PokemonDefOf.PKC_Terastallized == null
                || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn))
            {
                if (pawn.Spawned && pawn.Map != null)
                {
                    PKC_UI.Message("已启用互斥规则：该宝可梦已处于另一历代爆发状态，无法叠加激活。", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return;
            }
            if (string.IsNullOrEmpty(this.teraType))
            {
                this.teraType = this.GetTeraType();
            }
            this.nextTeraTick = Find.TickManager.TicksGame + 28000;
            Hediff oldH = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized);
            if (oldH != null)
            {
                pawn.health.RemoveHediff(oldH);
            }
            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Terastallized, pawn, null), null, null, null);
            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            if (pawn.Spawned && pawn.Map != null)
            {
                Vector3 vp = pawn.Position.ToVector3Shifted();
                this.TriggerChargeAnim(0.50f);
                PokemonVfxHelper.SpawnAwakeningBurst(pawn.Map, vp, new Color(0.65f, 0.92f, 1.0f), 1.35f);
                PokemonVfxFrames.SpawnAwakeningFrameVfx(pawn.Map, vp, new Color(0.65f, 0.92f, 1.0f), "tera");
                FleckMaker.ThrowLightningGlow(vp, pawn.Map, 2.8f);
                FleckMaker.ThrowDustPuffThick(vp, pawn.Map, 2.0f, new Color(0.65f, 0.92f, 1.0f));
                PKC_UI.ThrowText(vp, pawn.Map, string.Format("太晶化·【{0}】!", this.GetTeraType()), new Color(0.68f, 0.94f, 1.0f), 2.8f);
                PokemonAudio.PlaySfx("TeraBurst", pawn.Map, pawn.Position);
                PokemonAudio.PlayCry(pawn);
                PKC_UI.Message(string.Format("太晶能量共鸣！{0} 完成了【太晶化（{1}系）】！", pawn.LabelShortCap, this.GetTeraType()),
                    pawn, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        public bool IsAbilityAutoCastDisabled(string abDefName)
        {
            return !string.IsNullOrEmpty(abDefName) && this.autoCastDisabledAbilities != null
                && this.autoCastDisabledAbilities.Contains(abDefName);
        }

        public void SetAbilityAutoCastDisabled(string abDefName, bool disabled)
        {
            if (string.IsNullOrEmpty(abDefName)) return;
            if (this.autoCastDisabledAbilities == null) this.autoCastDisabledAbilities = new List<string>();
            if (disabled)
            {
                if (!this.autoCastDisabledAbilities.Contains(abDefName)) this.autoCastDisabledAbilities.Add(abDefName);
            }
            else
            {
                this.autoCastDisabledAbilities.Remove(abDefName);
            }
        }

        public void EvaluateHabitatRoomComfort(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null || PokemonDefOf.PKC_HabitatComfort == null
                || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (!RimPokeMod.Settings.enableHabitatRoomBonus)
            {
                return;
            }
            Room rm = RegionAndRoomQuery.GetRoom(pawn, RegionType.Set_Passable);
            if (rm == null || rm.PsychologicallyOutdoors)
            {
                return;
            }
            float imp = rm.GetStat(RoomStatDefOf.Impressiveness);
            bool matchedResonance = imp >= 28f;
            if (!matchedResonance)
            {
                List<Thing> things = rm.ContainedAndAdjacentThings;
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t == null || t.def == null) continue;
                    string dn = t.def.defName;
                    if ((this.HasType("火") && (dn == "PKC_CampBrazier" || dn == "PKC_CampHearth" || dn == "Campfire"))
                        || (this.HasType("冰") && (dn == "PKC_CampCooler" || dn == "Cooler"))
                        || (this.HasType("水") && (dn == "PKC_IrrigationWheel" || dn == "PKC_WaterPost"))
                        || (this.HasType("草") && dn == "PKC_Greenhouse")
                        || (this.HasType("电") && (dn == "PKC_PokeGenerator" || dn == "PKC_PokeBattery" || dn == "PKC_PikachuStatue" || dn == "PKC_RotomApplianceRack"))
                        || (this.HasType("岩石") && (dn == "PKC_FossilReviver" || dn == "PKC_StealthRocks"))
                        || (this.HasType("钢") && (dn == "PKC_BallAssemblyBench" || dn == "PKC_RotomApplianceRack"))
                        || ((this.HasType("超能力") || this.HasType("幽灵") || this.HasType("龙") || this.HasType("妖精")) && (dn == "PKC_MythicFormAltar" || dn == "PKC_LegendaryMonument"))
                        || dn == "PKC_WallHanging" || dn == "PKC_CampRecreation" || dn == "PKC_BadgeCabinet"
                        || dn == "PKC_PikachuStatue" || dn == "PKC_LegendaryMonument" || dn == "PKC_PokemonPlayground")
                    {
                        matchedResonance = true;
                        break;
                    }
                }
            }
            if (matchedResonance)
            {
                Hediff cur = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HabitatComfort);
                if (cur != null) pawn.health.RemoveHediff(cur);
                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HabitatComfort, pawn, null), null, null, null);
                this.AddFriendship(3);
            }
        }

        private void TryTriggerDestinyBond(Pawn victim)
        {
            if (victim == null || PokemonDefOf.PKC_DestinyBond == null || victim.health == null || victim.health.hediffSet == null)
            {
                return;
            }
            Hediff db = victim.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_DestinyBond);
            if (db == null)
            {
                return;
            }
            victim.health.RemoveHediff(db);
            Pawn attacker = this.lastAttackerPawn;
            if (attacker != null && !attacker.Dead && attacker.Spawned && attacker.Map != null && attacker != victim)
            {
                Map attackerMap = attacker.Map;
                IntVec3 attackerCell = attacker.Position;
                Vector3 vp = attackerCell.ToVector3Shifted();
                DamageInfo dinfo = new DamageInfo(DamageDefOf.Psychic, 45f, 0.8f, -1f, victim, null, null, DamageInfo.SourceCategory.ThingOrUnknown, attacker, true, true, QualityCategory.Normal, true, false);
                ApplyReactiveDamage(attacker, dinfo);
                if (attackerMap != null && Find.Maps != null && Find.Maps.Contains(attackerMap) && attackerCell.InBounds(attackerMap))
                {
                    FleckMaker.ThrowLightningGlow(vp, attackerMap, 2.2f);
                    PKC_UI.ThrowText(vp, attackerMap, "同命·拖入深渊!", new Color(0.75f, 0.40f, 0.95f), 2.5f);
                }
            }
        }

        public bool HasRimTrait(string traitName)
        {
            return !string.IsNullOrEmpty(traitName) && this.rimTraits != null && this.rimTraits.Contains(traitName);
        }

        public bool IsWorkKeyDisabled(string workKey)
        {
            return !string.IsNullOrEmpty(workKey) && this.disabledWorkKeys != null && this.disabledWorkKeys.Contains(workKey);
        }

        public void SetWorkKeyDisabled(string workKey, bool disabled)
        {
            if (string.IsNullOrEmpty(workKey)) return;
            if (this.disabledWorkKeys == null) this.disabledWorkKeys = new List<string>();
            if (disabled)
            {
                if (!this.disabledWorkKeys.Contains(workKey)) this.disabledWorkKeys.Add(workKey);
            }
            else
            {
                this.disabledWorkKeys.Remove(workKey);
            }
        }

        public void ApplyAlphaPromotion(Pawn pawn, bool boostAbilitiesNow)
        {
            this.isAlpha = true;
            this.EnsureSixIvsInitialized(true);
            this.level = Math.Min(82, Math.Max(this.EffectiveLevel + 10, 22));
            List<int> ivSlots = new List<int>();
            for (int i = 0; i < 6; i++) ivSlots.Add(i);
            for (int n = 0; n < 4 && ivSlots.Count > 0; n++)
            {
                int pick = ivSlots[Rand.Range(0, ivSlots.Count)];
                ivSlots.Remove(pick);
                this.SetIvByIndex(pick, 31);
            }
            this.RecalcIvAverage();
            this.rimTraits = PokemonRimTraitHelper.RollInitialTraits(true, this.isShiny || this.Props.isLegendary || this.Props.isRareSpecial);
            if (pawn != null && !pawn.Dead)
            {
                this.SyncLevelGrowthHediff(pawn);
                if (boostAbilitiesNow)
                {
                    this.SyncLearnedAbilities(pawn, false);
                }
                PokemonRimTraitHelper.SyncTraitHediffs(pawn, this);
                if (pawn.Drawer != null && pawn.Drawer.renderer != null)
                {
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                }
            }
        }

        public void TryDropAlphaLoot(Map map, IntVec3 pos)
        {
            if (!this.isAlpha || this.alphaLootDropped || map == null || !pos.InBounds(map))
            {
                return;
            }
            Pawn selfPawn = this.parent as Pawn;
            if (selfPawn != null && selfPawn.Faction == Faction.OfPlayer)
            {
                return;
            }
            this.alphaLootDropped = true;

            if (PokemonDefOf.PKC_BottleCap != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(PokemonDefOf.PKC_BottleCap, null), pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            if (PokemonDefOf.PKC_Nugget != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(PokemonDefOf.PKC_Nugget, null), pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            ThingDef compInd = DefDatabase<ThingDef>.GetNamed("ComponentIndustrial", false);
            if (compInd != null)
            {
                Thing ci = ThingMaker.MakeThing(compInd, null);
                ci.stackCount = 2;
                GenPlace.TryPlaceThing(ci, pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            if (Rand.Chance(0.35f) && PokemonDefOf.PKC_NatureMint != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(PokemonDefOf.PKC_NatureMint, null), pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            if (Rand.Chance(0.30f) && PokemonDefOf.PKC_StarPiece != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(PokemonDefOf.PKC_StarPiece, null), pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            if (Rand.Chance(0.15f) && PokemonDefOf.PKC_GoldBottleCap != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(PokemonDefOf.PKC_GoldBottleCap, null), pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }
            PKC_UI.Message(
                string.Format("◆击败了霸主宝可梦【{0}】！地面掉落了银色王冠、巨大金珠等稀有霸主战利品！",
                    selfPawn != null ? selfPawn.LabelShortCap : "霸主"),
                new TargetInfo(pos, map, false),
                MessageTypeDefOf.PositiveEvent,
                true
            );
        }

        public bool IsEverstoneEffective()
        {
            return this.everstoneActive || string.Equals(this.heldItemDefName, "PKC_Everstone", StringComparison.Ordinal);
        }

        public string GetCombatStanceLabel()
        {
            if (this.combatStance == 1) return "跟随主人";
            if (this.combatStance == 2) return "坚守阵地";
            return "主动迎敌";
        }

        public int MigrateLegacyAbilitiesAndTrait(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return 0;
            this.EnsureSixIvsInitialized(true);
            string a1 = this.Props.ability1 ?? "";
            string a2 = this.Props.ability2 ?? "";
            string ah = this.Props.hiddenAbility ?? "";
            if (!string.IsNullOrEmpty(a1))
            {
                bool matchOfficial = !string.IsNullOrEmpty(this.abilityName)
                    && (this.abilityName == a1
                        || (!string.IsNullOrEmpty(a2) && this.abilityName == a2)
                        || (!string.IsNullOrEmpty(ah) && this.abilityName == ah));
                if (!matchOfficial)
                {
                    int pref = (this.abilitySlot == 2 && !string.IsNullOrEmpty(ah)) ? 2
                        : (this.abilitySlot == 1 && !string.IsNullOrEmpty(a2) ? 1 : -1);
                    this.AssignOfficialAbility(this.abilitySlot < 0, pref);
                }
            }
            int beforeCount = pawn.abilities != null ? pawn.abilities.AllAbilitiesForReading.Count : 0;
            this.SyncLearnedAbilities(pawn, false, -1);
            int afterCount = pawn.abilities != null ? pawn.abilities.AllAbilitiesForReading.Count : 0;
            return Math.Max(0, afterCount - beforeCount);
        }

        public CompProperties_Pokemon Props
        {
            get { return (CompProperties_Pokemon)this.props; }
        }

        public int EffectiveLevel
        {
            get { return this.level > 0 ? this.level : Math.Max(1, this.Props.baseLevel); }
        }

        public int XpToNextLevel
        {
            get { return 20 + this.EffectiveLevel * 12; }
        }

        public void AddFriendship(int delta)
        {
            if (delta == 0)
            {
                return;
            }
            if (delta > 0)
            {
                if (this.caughtInLuxuryBall)
                {
                    delta = Math.Max(1, Mathf.CeilToInt(delta * 1.8f));
                }
                if (this.HasRimTrait("乐天派"))
                {
                    delta = Math.Max(1, Mathf.RoundToInt(delta * 1.50f));
                }
                else if (this.HasRimTrait("神经质"))
                {
                    delta = Math.Max(1, Mathf.RoundToInt(delta * 0.75f));
                }
            }
            this.friendship = Mathf.Clamp(this.friendship + delta, 0, 255);
            Pawn pawn = this.parent as Pawn;
            if (this.friendship >= 180 && pawn != null && !pawn.Dead && pawn.Faction == Faction.OfPlayer
                && PokemonDefOf.PKC_BondBlessing != null && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BondBlessing) == null)
            {
                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_BondBlessing, pawn, null), null, null, null);
                if (pawn.Spawned)
                {
                    PKC_UI.Message(
                        string.Format("挚友羁绊达成！{0} 获得了【羁绊祝福】强化状态！", pawn.LabelShortCap),
                        pawn,
                        MessageTypeDefOf.PositiveEvent,
                        false
                    );
                }
            }
        }

        public void SyncLevelGrowthHediff(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null || PokemonDefOf.PKC_LevelGrowth == null)
            {
                return;
            }
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LevelGrowth);
            float targetSev = Mathf.Clamp(this.EffectiveLevel / 100f, 0.01f, 1.0f);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(PokemonDefOf.PKC_LevelGrowth, pawn, null);
                h.Severity = targetSev;
                pawn.health.AddHediff(h, null, null, null);
            }
            else if (Math.Abs(h.Severity - targetSev) >= 0.01f)
            {
                h.Severity = targetSev;
            }
        }

        public static bool IsCurableStatus(HediffDef def)
        {
            if (def == null)
            {
                return false;
            }
            return PokemonStatusHelper.Classify(def.defName) != PokemonStatusGroup.Other
                || def == PokemonDefOf.PKC_Fainted || def == HediffDefOf.BloodLoss;
        }

        public static void FullRestorePawn(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null)
            {
                return;
            }
            List<Hediff> hs = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                Hediff_Injury inj = h as Hediff_Injury;
                if (inj != null)
                {
                    if (!inj.IsPermanent())
                    {
                        inj.Heal(9999f);
                    }
                    continue;
                }
                if (IsCurableStatus(h.def))
                {
                    p.health.RemoveHediff(h);
                }
            }
            RimPokeMechanics.CureBattleStrainWithReward(p, null);
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.nextMoveTick = 0;
                cp.nextSpecialTick = 0;
            }
            if (p.abilities != null)
            {
                List<Ability> abs = p.abilities.AllAbilitiesForReading;
                for (int i = 0; i < abs.Count; i++)
                {
                    if (abs[i] != null)
                    {
                        abs[i].ResetCooldown();
                    }
                }
            }
        }

        public bool IsMoveHiddenOnBar(string abilityDefName)
        {
            if (string.IsNullOrEmpty(abilityDefName) || this.hiddenBarAbilities == null)
            {
                return false;
            }
            return this.hiddenBarAbilities.Contains(abilityDefName);
        }

        public void SetMoveHiddenOnBar(string abilityDefName, bool hidden)
        {
            if (string.IsNullOrEmpty(abilityDefName))
            {
                return;
            }
            if (this.hiddenBarAbilities == null)
            {
                this.hiddenBarAbilities = new List<string>();
            }
            if (hidden)
            {
                if (!this.hiddenBarAbilities.Contains(abilityDefName))
                {
                    this.hiddenBarAbilities.Add(abilityDefName);
                }
            }
            else
            {
                this.hiddenBarAbilities.Remove(abilityDefName);
            }
        }

        public void EnsureSixIvsInitialized(bool isLoadFallback)
        {
            if (this.ivHp >= 0 && this.ivAtk >= 0 && this.ivDef >= 0 && this.ivSpA >= 0 && this.ivSpD >= 0 && this.ivSpe >= 0)
            {
                this.RecalcIvAverage();
                return;
            }
            if (isLoadFallback && this.ivPotential >= 0)
            {
                int baseV = Mathf.Clamp(this.ivPotential, 0, 31);
                this.ivHp = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
                this.ivAtk = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
                this.ivDef = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
                this.ivSpA = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
                this.ivSpD = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
                this.ivSpe = Mathf.Clamp(baseV + Rand.RangeInclusive(-3, 3), 0, 31);
            }
            else
            {
                this.ivHp = Rand.RangeInclusive(4, 31);
                this.ivAtk = Rand.RangeInclusive(4, 31);
                this.ivDef = Rand.RangeInclusive(4, 31);
                this.ivSpA = Rand.RangeInclusive(4, 31);
                this.ivSpD = Rand.RangeInclusive(4, 31);
                this.ivSpe = Rand.RangeInclusive(4, 31);
                if (this.Props.isLegendary || this.Props.isRareSpecial || this.isShiny)
                {
                    List<int> slots = new List<int>();
                    for (int i = 0; i < 6; i++) slots.Add(i);
                    for (int n = 0; n < 3; n++)
                    {
                        int pick = slots[Rand.Range(0, slots.Count)];
                        slots.Remove(pick);
                        this.SetIvByIndex(pick, 31);
                    }
                }
            }
            this.RecalcIvAverage();
        }

        public void SetIvByIndex(int idx, int val)
        {
            int c = Mathf.Clamp(val, 0, 31);
            if (idx == 0) this.ivHp = c;
            else if (idx == 1) this.ivAtk = c;
            else if (idx == 2) this.ivDef = c;
            else if (idx == 3) this.ivSpA = c;
            else if (idx == 4) this.ivSpD = c;
            else if (idx == 5) this.ivSpe = c;
        }

        public int GetIvByIndex(int idx)
        {
            if (idx == 0) return Math.Max(0, this.ivHp);
            if (idx == 1) return Math.Max(0, this.ivAtk);
            if (idx == 2) return Math.Max(0, this.ivDef);
            if (idx == 3) return Math.Max(0, this.ivSpA);
            if (idx == 4) return Math.Max(0, this.ivSpD);
            return Math.Max(0, this.ivSpe);
        }

        public void RecalcIvAverage()
        {
            int sum = Math.Max(0, this.ivHp) + Math.Max(0, this.ivAtk) + Math.Max(0, this.ivDef)
                + Math.Max(0, this.ivSpA) + Math.Max(0, this.ivSpD) + Math.Max(0, this.ivSpe);
            this.ivPotential = Mathf.Clamp(Mathf.RoundToInt(sum / 6f), 0, 31);
        }

        public int GetPerfectIvCount()
        {
            int c = 0;
            if (this.ivHp >= 31) c++;
            if (this.ivAtk >= 31) c++;
            if (this.ivDef >= 31) c++;
            if (this.ivSpA >= 31) c++;
            if (this.ivSpD >= 31) c++;
            if (this.ivSpe >= 31) c++;
            return c;
        }

        public int GetTotalEv()
        {
            return this.evHp + this.evAtk + this.evDef + this.evSpA + this.evSpD + this.evSpe;
        }

        public string GetIvTag()
        {
            int vCount = this.GetPerfectIvCount();
            string grade = PokemonNatureHelper.GetPotentialGrade(this.ivPotential);
            if (vCount > 0)
            {
                return string.Format("{0}V·{1}({2})", vCount, grade, Math.Max(0, this.ivPotential));
            }
            return string.Format("{0}({1}/31)", grade, Math.Max(0, this.ivPotential));
        }

        public void AddEffortValues(int hp, int atk, int def, int spa, int spd, int spe)
        {
            int remTotal = 510 - this.GetTotalEv();
            if (remTotal <= 0)
            {
                return;
            }
            int[] gains = new int[] { hp, atk, def, spa, spd, spe };
            int[] cur = new int[] { this.evHp, this.evAtk, this.evDef, this.evSpA, this.evSpD, this.evSpe };
            for (int i = 0; i < 6 && remTotal > 0; i++)
            {
                if (gains[i] <= 0) continue;
                int roomStat = 252 - cur[i];
                if (roomStat <= 0) continue;
                int add = Math.Min(gains[i], Math.Min(roomStat, remTotal));
                cur[i] += add;
                remTotal -= add;
            }
            this.evHp = cur[0];
            this.evAtk = cur[1];
            this.evDef = cur[2];
            this.evSpA = cur[3];
            this.evSpD = cur[4];
            this.evSpe = cur[5];
        }

        public void GrantEvFromDefeated(Pawn victim)
        {
            if (victim == null) return;
            Pawn selfPawn = this.parent as Pawn;
            if (selfPawn == null || selfPawn.Faction != Faction.OfPlayer) return;

            int mult = string.Equals(this.heldItemDefName, "PKC_PowerTrainingBand", StringComparison.Ordinal) ? 3 : 1;
            if (PokemonDefOf.PKC_Pokerus != null && selfPawn.health != null && selfPawn.health.hediffSet != null
                && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Pokerus) != null)
            {
                mult *= 2;
            }
            CompPokemon vc = victim.TryGetComp<CompPokemon>();
            if (vc != null)
            {
                int yHp = vc.Props.evYieldHp;
                int yAtk = vc.Props.evYieldAtk;
                int yDef = vc.Props.evYieldDef;
                int ySpA = vc.Props.evYieldSpA;
                int ySpD = vc.Props.evYieldSpD;
                int ySpe = vc.Props.evYieldSpe;
                if (yHp + yAtk + yDef + ySpA + ySpD + ySpe > 0)
                {
                    this.AddEffortValues(yHp * mult, yAtk * mult, yDef * mult, ySpA * mult, ySpD * mult, ySpe * mult);
                    return;
                }
            }
            if (victim.RaceProps != null && victim.RaceProps.IsMechanoid)
            {
                this.AddEffortValues(0, 1 * mult, 1 * mult, 1 * mult, 0, 0);
            }
            else if (victim.RaceProps != null && victim.RaceProps.Humanlike)
            {
                this.AddEffortValues(1 * mult, 1 * mult, 0, 0, 0, 1 * mult);
            }
            else
            {
                this.AddEffortValues(1 * mult, 0, 0, 0, 0, 1 * mult);
            }
        }

        public void AssignOfficialAbility(bool allowHiddenRoll, int preferredSlot = -1)
        {
            string a1 = this.Props.ability1 ?? "";
            string a2 = this.Props.ability2 ?? "";
            string ah = this.Props.hiddenAbility ?? "";
            if (string.IsNullOrEmpty(a1))
            {
                this.abilitySlot = 0;
                this.abilityName = PokemonAbilityHelper.AssignAbility(
                    this.Props.speciesKey, this.Props.speciesId, this.Props.primaryType, this.Props.secondaryType, this.Props.isLegendary);
                return;
            }

            int slot = preferredSlot;
            if (slot < 0)
            {
                if (allowHiddenRoll && !string.IsNullOrEmpty(ah) && Rand.Chance(this.isShiny ? 0.35f : 0.15f))
                {
                    slot = 2;
                }
                else if (!string.IsNullOrEmpty(a2))
                {
                    slot = Rand.Chance(0.5f) ? 1 : 0;
                }
                else
                {
                    slot = 0;
                }
            }

            if (slot == 2 && !string.IsNullOrEmpty(ah))
            {
                this.abilitySlot = 2;
                this.abilityName = ah;
            }
            else if (slot == 1 && !string.IsNullOrEmpty(a2))
            {
                this.abilitySlot = 1;
                this.abilityName = a2;
            }
            else
            {
                this.abilitySlot = 0;
                this.abilityName = a1;
            }
        }

        public float ComputeBattleStat(int baseStat, int iv, int ev)
        {
            float effBase = Math.Max(15, baseStat);
            float effIv = Mathf.Clamp(iv, 0, 31);
            float effEv = Mathf.Clamp(ev, 0, 252) * 0.25f;
            float lvScale = 0.45f + this.EffectiveLevel * 0.0085f;
            return ((2f * effBase + effIv + effEv) * lvScale) + 12f;
        }

        public float GetEffectiveAttackPowerScore(bool isPhysical)
        {
            return this.GetEffectiveAttackPowerScore(isPhysical, false);
        }

        public float GetEffectiveAttackPowerScore(bool isPhysical, bool ignoreBuffs)
        {
            int rawBase = isPhysical ? this.Props.baseAtk : this.Props.baseSpA;
            int iv = isPhysical ? Math.Max(0, this.ivAtk) : Math.Max(0, this.ivSpA);
            int ev = isPhysical ? Math.Max(0, this.evAtk) : Math.Max(0, this.evSpA);
            float statScore = this.ComputeBattleStat(rawBase, iv, ev);

            Pawn selfPawnAtk = this.parent as Pawn;
            if (selfPawnAtk != null && selfPawnAtk.health != null && selfPawnAtk.health.hediffSet != null
                && PokemonDefOf.PKC_TransformedForm != null
                && selfPawnAtk.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TransformedForm) != null
                && this.transformedAtkScore > statScore)
            {
                statScore = this.transformedAtkScore;
            }
            string atkSpk = this.Props != null ? (this.Props.speciesKey ?? "") : "";
            if (isPhysical && string.Equals(this.heldItemDefName, "PKC_ChoiceBand", StringComparison.Ordinal))
            {
                statScore *= 1.35f;
            }
            else if (!isPhysical && string.Equals(this.heldItemDefName, "PKC_ChoiceSpecs", StringComparison.Ordinal))
            {
                statScore *= 1.35f;
            }
            else if (string.Equals(this.heldItemDefName, "PKC_LightBall", StringComparison.Ordinal) && atkSpk == "pikachu")
            {
                statScore *= 1.85f;
            }
            else if (isPhysical && string.Equals(this.heldItemDefName, "PKC_ThickClub", StringComparison.Ordinal) && (atkSpk == "cubone" || atkSpk == "marowak"))
            {
                statScore *= 1.80f;
            }
            else if (isPhysical && string.Equals(this.heldItemDefName, "PKC_RustedRelic", StringComparison.Ordinal) && atkSpk == "zacian")
            {
                statScore *= 1.45f;
            }
            if (isPhysical && this.HasRimTrait("格斗家"))
            {
                statScore *= 1.20f;
            }
            if (this.isAlpha)
            {
                statScore *= 1.18f;
            }

            float nAtk, nDef, nSpA, nSpD, nSpd;
            PokemonNatureHelper.GetFiveStatModifiers(this.natureName, out nAtk, out nDef, out nSpA, out nSpD, out nSpd);
            float natureMult = isPhysical ? nAtk : nSpA;

            Pawn p = this.parent as Pawn;
            string ab = this.GetEffectiveAbilityName(p);
            float abilityMult = 1.0f;
            if (isPhysical && (ab == "大力士" || ab == "瑜伽之力"))
            {
                abilityMult *= 1.55f;
            }
            if (p != null && p.Spawned && p.Map != null)
            {
                if (ab == "古代活性" && this.IsProtosynthesisActive(p))
                {
                    abilityMult *= 1.25f;
                }
                else if (ab == "夸克充能" && this.IsQuarkDriveActive(p))
                {
                    abilityMult *= 1.25f;
                }
            }

            float buffMult = 1.0f;
            if (p != null && p.health != null && p.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_MegaAwakening != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, this.activeMegaFormId);
                    if (mf != null) abilityMult *= (isPhysical ? mf.atkMult : mf.spAMult);
                }
                if (PokemonDefOf.PKC_PrimalAwakening != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                    abilityMult *= 1.28f;
                if (PokemonDefOf.PKC_UltraBurst != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                    abilityMult *= 1.32f;
                if (PokemonDefOf.PKC_BattleBond != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null)
                    abilityMult *= 1.30f;
                if (PokemonDefOf.PKC_GuardianSurge != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_GuardianSurge) != null)
                    abilityMult *= 1.25f;
                if (PokemonDefOf.PKC_FlowerGiftBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FlowerGiftBuff) != null)
                    abilityMult *= 1.18f;
                if (PokemonDefOf.PKC_TatsugiriCommand != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TatsugiriCommand) != null)
                    abilityMult *= 1.20f;

                if (isPhysical)
                {
                    if (!ignoreBuffs)
                    {
                        if (PokemonDefOf.PKC_SwordsDanceBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SwordsDanceBuff) != null)
                            buffMult *= 1.35f;
                        if (PokemonDefOf.PKC_DragonDanceBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_DragonDanceBuff) != null)
                            buffMult *= 1.30f;
                        if (PokemonDefOf.PKC_Intimidated != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) != null)
                            buffMult *= 0.80f;
                    }
                    bool hasStatus = false;
                    if (PokemonDefOf.PKC_ElementBurn != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) != null)
                    {
                        hasStatus = true;
                        if (ab != "毅力") buffMult *= 0.60f;
                    }
                    if (!hasStatus && ((PokemonDefOf.PKC_Paralysis != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null)
                        || (PokemonDefOf.PKC_BadlyPoisoned != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) != null)
                        || p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) != null))
                    {
                        hasStatus = true;
                    }
                    if (hasStatus && ab == "毅力") abilityMult *= 1.40f;
                }
                else
                {
                    if (!ignoreBuffs)
                    {
                        if (PokemonDefOf.PKC_CalmMindBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_CalmMindBuff) != null)
                            buffMult *= 1.30f;
                        if (PokemonDefOf.PKC_SpAtkUp != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkUp) != null)
                            buffMult *= 1.35f;
                        if (PokemonDefOf.PKC_SpAtkDown != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkDown) != null)
                            buffMult *= 0.80f;
                    }
                    if ((ab == "太阳之力" || ab == "日照" || ab == "终结之地") && p.Map != null
                        && !PokemonTraitRuntime.IsWeatherSuppressed(p.Map, p, null)
                        && p.Map.weatherManager != null && p.Map.weatherManager.curWeather != null
                        && p.Map.weatherManager.curWeather.rainRate < 0.05f && GenLocalDate.HourInteger(p.Map) >= 7 && GenLocalDate.HourInteger(p.Map) <= 18)
                    {
                        abilityMult *= 1.30f;
                    }
                }
            }
            float formAtkMult = PokemonSpecialFormHelper.GetFormAtkMultiplier(this.activeSpecialForm, isPhysical);
            return statScore * natureMult * abilityMult * buffMult * formAtkMult;
        }

        private bool IsProtosynthesisActive(Pawn p)
        {
            if (p == null || !p.Spawned || p.Map == null) return false;
            if (!PokemonTraitRuntime.IsWeatherSuppressed(p.Map, p, null)
                && p.Map.weatherManager != null && p.Map.weatherManager.curWeather != null
                && p.Map.weatherManager.curWeather.rainRate < 0.05f
                && p.Map.weatherManager.curWeather.snowRate < 0.05f
                && GenLocalDate.HourInteger(p.Map) >= 7 && GenLocalDate.HourInteger(p.Map) <= 18)
            {
                return true;
            }
            return p.Position.GetTemperature(p.Map) >= 26f;
        }

        private bool IsQuarkDriveActive(Pawn p)
        {
            if (p == null || !p.Spawned || p.Map == null) return false;
            if (p.health != null && p.health.hediffSet != null
                && PokemonDefOf.PKC_Terrain_Electric != null
                && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Electric) != null)
            {
                return true;
            }
            if (!PokemonTraitRuntime.IsWeatherSuppressed(p.Map, p, null)
                && p.Map.weatherManager != null && p.Map.weatherManager.curWeather != null)
            {
                string wn = p.Map.weatherManager.curWeather.defName ?? "";
                if (wn.IndexOf("Thunder", StringComparison.OrdinalIgnoreCase) >= 0
                    || p.Map.weatherManager.curWeather.rainRate > 0.25f)
                {
                    return true;
                }
            }
            return false;
        }

        public float GetEffectiveDefensePowerScore(bool isPhysical)
        {
            return this.GetEffectiveDefensePowerScore(isPhysical, false);
        }

        public float GetEffectiveDefensePowerScore(bool isPhysical, bool ignoreBuffs)
        {
            int rawBase = isPhysical ? this.Props.baseDef : this.Props.baseSpD;
            int iv = isPhysical ? Math.Max(0, this.ivDef) : Math.Max(0, this.ivSpD);
            int ev = isPhysical ? Math.Max(0, this.evDef) : Math.Max(0, this.evSpD);
            float statScore = this.ComputeBattleStat(rawBase, iv, ev);

            Pawn selfPawnDef = this.parent as Pawn;
            if (selfPawnDef != null && selfPawnDef.health != null && selfPawnDef.health.hediffSet != null
                && PokemonDefOf.PKC_TransformedForm != null
                && selfPawnDef.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TransformedForm) != null
                && this.transformedDefScore > statScore)
            {
                statScore = this.transformedDefScore;
            }
            string defSpk = this.Props != null ? (this.Props.speciesKey ?? "") : "";
            if (!isPhysical && string.Equals(this.heldItemDefName, "PKC_AssaultVest", StringComparison.Ordinal))
            {
                statScore *= 1.40f;
            }
            else if (string.Equals(this.heldItemDefName, "PKC_Eviolite", StringComparison.Ordinal) && this.CanStillEvolve())
            {
                statScore *= 1.45f;
            }
            else if (!isPhysical && string.Equals(this.heldItemDefName, "PKC_SoulDew", StringComparison.Ordinal) && (defSpk == "latias" || defSpk == "latios"))
            {
                statScore *= 1.25f;
            }
            else if (string.Equals(this.heldItemDefName, "PKC_RustedRelic", StringComparison.Ordinal) && defSpk == "zamazenta")
            {
                statScore *= 1.45f;
            }
            else if (string.Equals(this.heldItemDefName, "PKC_OriginOrb", StringComparison.Ordinal)
                && (defSpk == "dialga" || defSpk == "palkia" || defSpk == "giratina"))
            {
                statScore *= 1.15f;
            }

            float nAtk, nDef, nSpA, nSpD, nSpd;
            PokemonNatureHelper.GetFiveStatModifiers(this.natureName, out nAtk, out nDef, out nSpA, out nSpD, out nSpd);
            float natureMult = isPhysical ? nDef : nSpD;

            Pawn p = this.parent as Pawn;
            string ab = this.GetEffectiveAbilityName(p);
            float abilityMult = 1.0f;
            if (p != null && p.Spawned && p.Map != null)
            {
                if (ab == "古代活性" && this.IsProtosynthesisActive(p)) abilityMult *= 1.25f;
                else if (ab == "夸克充能" && this.IsQuarkDriveActive(p)) abilityMult *= 1.25f;
            }

            float buffMult = 1.0f;
            if (p != null && p.health != null && p.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_MegaAwakening != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, this.activeMegaFormId);
                    if (mf != null) abilityMult *= mf.defMult;
                }
                if (PokemonDefOf.PKC_PrimalAwakening != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                    abilityMult *= 1.20f;
                if (PokemonDefOf.PKC_UltraBurst != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                    abilityMult *= 1.18f;
                if (PokemonDefOf.PKC_BattleBond != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null)
                    abilityMult *= 1.12f;
                if (PokemonDefOf.PKC_FlowerGiftBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FlowerGiftBuff) != null)
                    abilityMult *= 1.15f;
                if (PokemonDefOf.PKC_TatsugiriCommand != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TatsugiriCommand) != null)
                    abilityMult *= 1.18f;

                if (!ignoreBuffs)
                {
                    if (isPhysical)
                    {
                        if (PokemonDefOf.PKC_IronDefenseBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_IronDefenseBuff) != null)
                            buffMult *= 1.35f;
                        if (PokemonDefOf.PKC_DefDown != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_DefDown) != null)
                            buffMult *= 0.78f;
                    }
                    else
                    {
                        if (PokemonDefOf.PKC_CalmMindBuff != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_CalmMindBuff) != null)
                            buffMult *= 1.30f;
                        if (PokemonDefOf.PKC_SpDefUp != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpDefUp) != null)
                            buffMult *= 1.35f;
                        if (PokemonDefOf.PKC_SpDefDown != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpDefDown) != null)
                            buffMult *= 0.78f;
                    }
                }
            }
            float formDefMult = PokemonSpecialFormHelper.GetFormDefMultiplier(this.activeSpecialForm);
            return statScore * natureMult * abilityMult * buffMult * formDefMult;
        }

        public float GetStatRatioForDamage(bool isPhysical, CompPokemon defender)
        {
            string atkAb = this.GetEffectiveAbilityName(this.parent as Pawn);
            string defAb = defender != null ? defender.GetEffectiveAbilityName(defender.parent as Pawn) : "";
            float atkScore = this.GetEffectiveAttackPowerScore(isPhysical, defAb == "纯朴");
            float defScore = defender != null ? defender.GetEffectiveDefensePowerScore(isPhysical, atkAb == "纯朴") : 72f;
            if (defScore < 20f) defScore = 20f;
            float rawRatio = Mathf.Clamp(atkScore / defScore, 0.25f, 4.0f);
            return Mathf.Clamp(Mathf.Pow(rawRatio, 0.68f), 0.58f, 1.95f);
        }

        private int ComputeWildDynamicLevel(Map map)
        {
            int minLv = Math.Max(2, this.Props.baseLevel);
            int stageBonus = this.Props.evolutionStage >= 3 ? 12 : (this.Props.evolutionStage == 2 ? 5 : 0);
            int wealthBonus = 0;
            if (map != null && map.wealthWatcher != null)
            {
                float w = map.wealthWatcher.WealthTotal;
                wealthBonus = Mathf.Clamp(Mathf.FloorToInt(w / 18000f) * 2, 0, 22);
            }
            int biomeBonus = 0;
            if (map != null && map.Biome != null)
            {
                string bn = map.Biome.defName ?? "";
                if (bn == "IceSheet" || bn == "Desert" || bn == "SeaIce" || bn == "ExtremeDesert") biomeBonus = 5;
                else if (bn == "TropicalRainforest" || bn == "BorealForest" || bn == "Tundra") biomeBonus = 3;
            }
            if (this.Props.isLegendary || this.Props.isRareSpecial)
            {
                return Mathf.Clamp(Math.Max(minLv, 40 + wealthBonus / 2 + Rand.RangeInclusive(-3, 8)), 35, 78);
            }
            int center = minLv + stageBonus / 2 + wealthBonus + biomeBonus;
            return Mathf.Clamp(center + Rand.RangeInclusive(-3, 5), 2, 75);
        }

        public void SyncLearnedAbilities(Pawn pawn, bool notifyNew, int onlyAboveLevel = -1)
        {
            if (pawn == null || pawn.Dead)
            {
                return;
            }
            if (pawn.abilities == null)
            {
                pawn.abilities = new Pawn_AbilityTracker(pawn);
            }
            if (this.learnedTmAbilities == null)
            {
                this.learnedTmAbilities = new List<string>();
            }
            if (this.inheritedEggMoves == null)
            {
                this.inheritedEggMoves = new List<string>();
            }
            if (this.hiddenBarAbilities == null)
            {
                this.hiddenBarAbilities = new List<string>();
            }

            List<string> toGrant = new List<string>();
            int curLv = this.EffectiveLevel;
            PokemonLearnsetDef officialLs = PokemonLearnsetCatalog.GetFor(this.Props.speciesKey);

            if (officialLs != null)
            {
                List<PokemonLevelMoveRecord> levelMoves = officialLs.levelUpMoves;
                for (int i = 0; levelMoves != null && i < levelMoves.Count; i++)
                {
                    PokemonLevelMoveRecord rec = levelMoves[i];
                    if (rec == null || string.IsNullOrEmpty(rec.abilityDefName))
                    {
                        continue;
                    }
                    bool matchLevel = onlyAboveLevel < 0
                        ? (curLv >= rec.reqLevel)
                        : (rec.reqLevel > onlyAboveLevel && rec.reqLevel <= curLv);
                    if (matchLevel && !toGrant.Contains(rec.abilityDefName))
                    {
                        toGrant.Add(rec.abilityDefName);
                    }
                }
            }
            else
            {
                List<PokemonLearnsetEntry> fallback = PokemonAbilityLearnset.GetLearnsetFor(this.Props);
                for (int i = 0; i < fallback.Count; i++)
                {
                    bool matchLevel = onlyAboveLevel < 0
                        ? (curLv >= fallback[i].reqLevel)
                        : (fallback[i].reqLevel > onlyAboveLevel && fallback[i].reqLevel <= curLv);
                    if (matchLevel && !toGrant.Contains(fallback[i].abilityDefName))
                    {
                        toGrant.Add(fallback[i].abilityDefName);
                    }
                }
            }

            // 野生个体初次生成上限：保留最近领悟的最多 6 招（且优先包含攻击招式），避免 AI 选招负担
            if (onlyAboveLevel < 0 && pawn.Faction != Faction.OfPlayer && pawn.abilities.AllAbilitiesForReading.Count == 0 && toGrant.Count > 6)
            {
                List<string> wildCapped = new List<string>();
                for (int i = toGrant.Count - 1; i >= 0 && wildCapped.Count < 4; i--)
                {
                    AbilityDef adCheck = DefDatabase<AbilityDef>.GetNamed(toGrant[i], false);
                    if (adCheck != null && adCheck.ai_IsOffensive && !wildCapped.Contains(toGrant[i]))
                    {
                        wildCapped.Add(toGrant[i]);
                    }
                }
                for (int i = toGrant.Count - 1; i >= 0 && wildCapped.Count < 6; i--)
                {
                    if (!wildCapped.Contains(toGrant[i]))
                    {
                        wildCapped.Add(toGrant[i]);
                    }
                }
                wildCapped.Reverse();
                toGrant = wildCapped;
            }

            // 初次出生/生成时，若存在前置进化形态，仅补全当前等级本形态合法前序升级表与TM/蛋招式；
            // 升级时不再额外把 learnedTmAbilities 当作“新领悟招式”弹提示。
            List<string> extraPersisted = new List<string>();
            for (int i = 0; i < this.learnedTmAbilities.Count; i++)
            {
                string tmDef = this.learnedTmAbilities[i];
                if (!string.IsNullOrEmpty(tmDef) && !extraPersisted.Contains(tmDef))
                {
                    extraPersisted.Add(tmDef);
                }
            }
            for (int i = 0; i < this.inheritedEggMoves.Count; i++)
            {
                string emDef = this.inheritedEggMoves[i];
                if (!string.IsNullOrEmpty(emDef) && !extraPersisted.Contains(emDef))
                {
                    extraPersisted.Add(emDef);
                }
            }

            List<string> newlyLearnedLabels = new List<string>();
            for (int i = 0; i < toGrant.Count; i++)
            {
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(toGrant[i], false);
                if (ad != null && pawn.abilities.GetAbility(ad, false) == null)
                {
                    pawn.abilities.GainAbility(ad);
                    newlyLearnedLabels.Add(ad.label);
                }
            }
            for (int i = 0; i < extraPersisted.Count; i++)
            {
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(extraPersisted[i], false);
                if (ad != null && pawn.abilities.GetAbility(ad, false) == null)
                {
                    pawn.abilities.GainAbility(ad);
                }
            }

            if (notifyNew && newlyLearnedLabels.Count > 0 && pawn.Spawned && pawn.Faction == Faction.OfPlayer)
            {
                if (pawn.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), pawn.Map, 1.5f);
                    PokemonAudio.PlaySfx("MoveLearned", pawn.Map, pawn.Position);
                }
                PKC_UI.Message(
                    string.Format("升级领悟！{0}（Lv.{1}）学会了新招式【{2}】！",
                        pawn.LabelShortCap, curLv, string.Join("、", newlyLearnedLabels.ToArray())),
                    pawn,
                    MessageTypeDefOf.PositiveEvent,
                    true
                );
            }
        }

        public string GetNextLearnsetPreview()
        {
            int curLv = this.EffectiveLevel;
            PokemonLearnsetDef officialLs = PokemonLearnsetCatalog.GetFor(this.Props.speciesKey);
            if (officialLs != null)
            {
                List<PokemonLevelMoveRecord> levelMoves = officialLs.levelUpMoves;
                for (int i = 0; levelMoves != null && i < levelMoves.Count; i++)
                {
                    PokemonLevelMoveRecord rec = levelMoves[i];
                    if (rec != null && rec.reqLevel > curLv)
                    {
                        AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(rec.abilityDefName, false);
                        string lbl = ad != null ? ad.label : rec.abilityDefName;
                        return string.Format("Lv.{0}【{1}】", rec.reqLevel, lbl);
                    }
                }
                return "已学完本形态全部官方升级招式";
            }

            List<PokemonLearnsetEntry> learnset = PokemonAbilityLearnset.GetLearnsetFor(this.Props);
            for (int i = 0; i < learnset.Count; i++)
            {
                if (learnset[i].reqLevel > curLv)
                {
                    AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(learnset[i].abilityDefName, false);
                    string lbl = ad != null ? ad.label : learnset[i].abilityDefName;
                    return string.Format("Lv.{0}【{1}】", learnset[i].reqLevel, lbl);
                }
            }
            return "已学完本形态全部升级招式";
        }

        public bool HasType(string typeZh)
        {
            if (string.IsNullOrEmpty(typeZh))
            {
                return false;
            }
            string t1, t2;
            this.GetActiveTypes(this.parent as Pawn, out t1, out t2);
            return string.Equals(t1, typeZh, StringComparison.Ordinal)
                || string.Equals(t2, typeZh, StringComparison.Ordinal);
        }

        public PokemonStoneEvolution FindStoneEvolution(string stoneDefName)
        {
            if (string.IsNullOrEmpty(stoneDefName) || this.Props.stoneEvolutions == null)
            {
                return null;
            }
            for (int i = 0; i < this.Props.stoneEvolutions.Count; i++)
            {
                PokemonStoneEvolution evo = this.Props.stoneEvolutions[i];
                if (evo != null && string.Equals(evo.stoneDefName, stoneDefName, StringComparison.Ordinal))
                {
                    return evo;
                }
            }
            return null;
        }

        public List<PokemonLevelEvolution> GetAllLevelEvolutions()
        {
            List<PokemonLevelEvolution> result = new List<PokemonLevelEvolution>();
            if (!string.IsNullOrEmpty(this.Props.evolvesToDefName) && this.Props.evolveLevel > 0)
            {
                PokemonLevelEvolution primary = new PokemonLevelEvolution();
                primary.targetDefName = this.Props.evolvesToDefName;
                primary.requiredLevel = this.Props.evolveLevel;
                primary.targetLabel = string.IsNullOrEmpty(this.Props.evolveLabel) ? this.Props.evolvesToDefName : this.Props.evolveLabel;
                result.Add(primary);
            }
            if (this.Props.levelEvolutions != null)
            {
                for (int i = 0; i < this.Props.levelEvolutions.Count; i++)
                {
                    PokemonLevelEvolution le = this.Props.levelEvolutions[i];
                    if (le == null || string.IsNullOrEmpty(le.targetDefName))
                    {
                        continue;
                    }
                    bool duplicate = false;
                    for (int j = 0; j < result.Count; j++)
                    {
                        if (string.Equals(result[j].targetDefName, le.targetDefName, StringComparison.Ordinal))
                        {
                            duplicate = true;
                            break;
                        }
                    }
                    if (!duplicate)
                    {
                        result.Add(le);
                    }
                }
            }
            return result;
        }

        internal void PrepareFieldCapture(Pawn pawn)
        {
            if (this.level <= 0) this.level = Math.Max(1, this.Props.baseLevel);
            this.EnsureSixIvsInitialized(false);
            if (string.IsNullOrEmpty(this.natureName)) this.natureName = PokemonNatures.RandomElement();
            if (string.IsNullOrEmpty(this.abilityName)) this.AssignOfficialAbility(true);
            if (this.rimTraits == null || this.rimTraits.Count == 0)
                this.rimTraits = PokemonRimTraitHelper.RollInitialTraits(false, this.Props.isLegendary || this.Props.isRareSpecial);
            this.SyncLevelGrowthHediff(pawn);
            this.SyncLearnedAbilities(pawn, false);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Pawn selfPawn = this.parent as Pawn;

            if (!respawningAfterLoad)
            {
                if (this.level <= 0)
                {
                    if (selfPawn != null && selfPawn.Faction != Faction.OfPlayer && selfPawn.Map != null)
                    {
                        this.level = this.ComputeWildDynamicLevel(selfPawn.Map);
                    }
                    else
                    {
                        this.level = Math.Max(1, this.Props.baseLevel);
                    }
                }
                if (!this.isShiny)
                {
                    GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
                    int shinyDenom = Math.Max(16, RimPokeMod.Settings.shinyRateDenominator);
                    float shinyProb = (gc != null && gc.shinyCharmActive)
                        ? (1f / Math.Max(12, shinyDenom / 4))
                        : (1f / (float)shinyDenom);
                    if (gc != null && gc.IsSparklingSandwichActive)
                    {
                        shinyProb = Mathf.Min(0.50f, shinyProb * 2.5f);
                    }
                    if (Rand.Chance(shinyProb))
                    {
                        this.isShiny = true;
                        if (selfPawn != null && selfPawn.Spawned && selfPawn.Map != null && selfPawn.Map.IsPlayerHome && selfPawn.Faction != Faction.OfPlayer)
                        {
                            PKC_UI.Message(
                                string.Format("★ 发现野生的闪光【{0} Lv.{1}】出现在营地附近！", selfPawn.LabelShortCap, this.EffectiveLevel),
                                selfPawn,
                                MessageTypeDefOf.PositiveEvent,
                                true
                            );
                        }
                    }
                }
                this.EnsureSixIvsInitialized(false);
                if (string.IsNullOrEmpty(this.natureName))
                {
                    this.natureName = PokemonNatures[Rand.Range(0, PokemonNatures.Length)];
                }
                if (string.IsNullOrEmpty(this.abilityName) || this.abilitySlot < 0)
                {
                    this.AssignOfficialAbility(true);
                }
                if (!this.isAlpha && selfPawn != null && selfPawn.Faction != Faction.OfPlayer
                    && selfPawn.Map != null && selfPawn.Map.IsPlayerHome && Rand.Chance(RimPokeMod.Settings.alphaSpawnChance))
                {
                    this.ApplyAlphaPromotion(selfPawn, false);
                }
                if (this.rimTraits == null || this.rimTraits.Count == 0)
                {
                    this.rimTraits = PokemonRimTraitHelper.RollInitialTraits(this.isAlpha, this.isShiny || this.Props.isLegendary || this.Props.isRareSpecial);
                }
                if (string.IsNullOrEmpty(this.teraType))
                {
                    this.teraType = string.IsNullOrEmpty(this.Props.primaryType) ? "一般" : this.Props.primaryType;
                }
            }
            else
            {
                this.EnsureSixIvsInitialized(true);
                if (string.IsNullOrEmpty(this.natureName)) this.natureName = PokemonNatures[Rand.Range(0, PokemonNatures.Length)];
                if (string.IsNullOrEmpty(this.abilityName))
                {
                    this.AssignOfficialAbility(false, 0);
                }
                else if (this.abilitySlot < 0)
                {
                    if (!string.IsNullOrEmpty(this.Props.hiddenAbility) && this.abilityName == this.Props.hiddenAbility) this.abilitySlot = 2;
                    else if (!string.IsNullOrEmpty(this.Props.ability2) && this.abilityName == this.Props.ability2) this.abilitySlot = 1;
                    else this.abilitySlot = 0;
                }
                if (this.rimTraits == null || this.rimTraits.Count == 0)
                {
                    this.rimTraits = PokemonRimTraitHelper.RollInitialTraits(this.isAlpha, this.isShiny || this.Props.isLegendary || this.Props.isRareSpecial);
                }
            }

            if (selfPawn != null && !selfPawn.Dead)
            {
                this.SyncLevelGrowthHediff(selfPawn);
                this.SyncLearnedAbilities(selfPawn, false);
                PokemonHeldItemHelper.SyncHeldItemPassiveHediffs(selfPawn, this);
                PokemonRimTraitHelper.SyncTraitHediffs(selfPawn, this);
                if (!respawningAfterLoad && selfPawn.Spawned && selfPawn.Map != null)
                {
                    PokemonAudio.PlayCry(selfPawn);
                    if (this.isShiny)
                    {
                        PokemonVfxHelper.SpawnShinySparkleBurst(selfPawn.Map, selfPawn.Position.ToVector3Shifted());
                    }
                }
                if (selfPawn.health != null && selfPawn.health.hediffSet != null)
                {
                    if (this.isShiny && PokemonDefOf.PKC_ShinyAura != null
                        && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ShinyAura) == null)
                    {
                        selfPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ShinyAura, selfPawn, null), null, null, null);
                    }
                    if (this.friendship >= 180 && selfPawn.Faction == Faction.OfPlayer && PokemonDefOf.PKC_BondBlessing != null
                        && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BondBlessing) == null)
                    {
                        selfPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_BondBlessing, selfPawn, null), null, null, null);
                    }
                }
                if (this.isShiny && selfPawn.Drawer != null && selfPawn.Drawer.renderer != null)
                {
                    selfPawn.Drawer.renderer.SetAllGraphicsDirty();
                }

                GameComponent_RimPoke gcReg = GameComponent_RimPoke.Instance;
                if (gcReg != null && selfPawn.Spawned && selfPawn.Map != null && selfPawn.Map.IsPlayerHome)
                {
                    if (selfPawn.Faction == Faction.OfPlayer)
                    {
                        gcReg.RegisterCaught(selfPawn.def.defName, this.isShiny);
                    }
                    else
                    {
                        gcReg.RegisterSeen(selfPawn.def.defName);
                    }
                }
                this.animHasSheetCached = PokemonAnimAtlasCache.HasSheetFor(selfPawn, this);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref this.ecologyDepartureTick, "pkcEcologyDepartureTick");
            Scribe_Values.Look<int>(ref this.level, "pkcLevel", 0, false);
            Scribe_Values.Look<int>(ref this.xp, "pkcXp", 0, false);
            Scribe_Values.Look<bool>(ref this.isShiny, "pkcIsShiny", false, false);
            Scribe_Values.Look<string>(ref this.natureName, "pkcNatureName", "", false);
            Scribe_Values.Look<int>(ref this.friendship, "pkcFriendship", 70, false);
            Scribe_Values.Look<int>(ref this.movePowerTier, "pkcMovePowerTier", 0, false);
            Scribe_Values.Look<bool>(ref this.autoWorkEnabled, "pkcAutoWorkEnabled", true, false);
            Scribe_Values.Look<int>(ref this.ivPotential, "pkcIvPotential", -1, false);
            Scribe_Values.Look<int>(ref this.ivHp, "pkcIvHp", -1, false);
            Scribe_Values.Look<int>(ref this.ivAtk, "pkcIvAtk", -1, false);
            Scribe_Values.Look<int>(ref this.ivDef, "pkcIvDef", -1, false);
            Scribe_Values.Look<int>(ref this.ivSpA, "pkcIvSpA", -1, false);
            Scribe_Values.Look<int>(ref this.ivSpD, "pkcIvSpD", -1, false);
            Scribe_Values.Look<int>(ref this.ivSpe, "pkcIvSpe", -1, false);
            Scribe_Values.Look<int>(ref this.evHp, "pkcEvHp", 0, false);
            Scribe_Values.Look<int>(ref this.evAtk, "pkcEvAtk", 0, false);
            Scribe_Values.Look<int>(ref this.evDef, "pkcEvDef", 0, false);
            Scribe_Values.Look<int>(ref this.evSpA, "pkcEvSpA", 0, false);
            Scribe_Values.Look<int>(ref this.evSpD, "pkcEvSpD", 0, false);
            Scribe_Values.Look<int>(ref this.evSpe, "pkcEvSpe", 0, false);
            Scribe_Values.Look<int>(ref this.abilitySlot, "pkcAbilitySlot", -1, false);
            Scribe_Values.Look<string>(ref this.abilityName, "pkcAbilityName", "", false);
            Scribe_Values.Look<bool>(ref this.everstoneActive, "pkcEverstoneActive", false, false);
            Scribe_Values.Look<string>(ref this.heldItemDefName, "pkcHeldItemDefName", "", false);
            Scribe_Values.Look<int>(ref this.heldItemCooldownUntilTick, "pkcHeldCdTick", 0, false);
            Scribe_Values.Look<bool>(ref this.caughtInLuxuryBall, "pkcLuxuryBall", false, false);
            Scribe_Values.Look<string>(ref this.caughtBallDefName, "pkcCaughtBall", "", false);
            Scribe_Values.Look<int>(ref this.combatStance, "pkcCombatStance", 0, false);
            Scribe_Values.Look<IntVec3>(ref this.holdPosition, "pkcHoldPosition", IntVec3.Invalid, false);
            Scribe_Values.Look<float>(ref this.transformedAtkScore, "pkcTransAtk", 0f, false);
            Scribe_Values.Look<float>(ref this.transformedDefScore, "pkcTransDef", 0f, false);
            Scribe_Values.Look<string>(ref this.transformedType, "pkcTransType", "", false);
            Scribe_Values.Look<bool>(ref this.isAlpha, "pkcIsAlpha", false, false);
            Scribe_Values.Look<bool>(ref this.alphaLootDropped, "pkcAlphaLootDropped", false, false);
            Scribe_Collections.Look<string>(ref this.rimTraits, "pkcRimTraits", LookMode.Value);
            if (this.rimTraits == null) this.rimTraits = new List<string>();
            Scribe_Collections.Look<string>(ref this.disabledWorkKeys, "pkcDisabledWorkKeys", LookMode.Value);
            if (this.disabledWorkKeys == null) this.disabledWorkKeys = new List<string>();
            Scribe_Values.Look<string>(ref this.teraType, "pkcTeraType", "", false);
            Scribe_Values.Look<int>(ref this.nextTeraTick, "pkcNextTeraTick", 0, false);
            Scribe_Values.Look<float>(ref this.substituteShieldHp, "pkcSubShieldHp", 0f, false);
            Scribe_Values.Look<int>(ref this.lastProtectTick, "pkcLastProtectTick", -10000, false);
            Scribe_Collections.Look<string>(ref this.autoCastDisabledAbilities, "pkcAiDisabledMoves", LookMode.Value);
            if (this.autoCastDisabledAbilities == null) this.autoCastDisabledAbilities = new List<string>();
            Scribe_Values.Look<int>(ref this.assignedWatchPostId, "pkcWatchPostId", -1, false);
            Scribe_Values.Look<string>(ref this.activeSpecialForm, "pkcSpecialForm", "", false);
            Scribe_Values.Look<string>(ref this.fusedFormId, "pkcFusedFormId", "", false);
            Scribe_Values.Look<int>(ref this.fusedPartnerId, "pkcFusedPartnerId", -1, false);
            Scribe_Values.Look<int>(ref this.cramorantCharge, "pkcCramorantCharge", 0, false);
            Scribe_Values.Look<int>(ref this.iceFaceBrokenUntilTick, "pkcIceFaceBrokenTick", 0, false);
            Scribe_Values.Look<bool>(ref this.palafinHeroReady, "pkcPalafinHeroReady", false, false);
            Scribe_Values.Look<int>(ref this.aiTacticPreset, "pkcAiTactic", 0, false);
            Scribe_Values.Look<bool>(ref this.tankGuardMode, "pkcTankGuard", false, false);
            Scribe_Values.Look<string>(ref this.preferredHeldItemDefName, "pkcPrefHeldItem", "", false);
            Scribe_Values.Look<bool>(ref this.autoHealEnabled, "pkcAutoHeal", true, false);
            Scribe_Values.Look<int>(ref this.nextHabitatEvalTick, "pkcNextHabitatTick", 0, false);
            Scribe_Values.Look<string>(ref this.activeMegaFormId, "pkcActiveMegaForm", "", false);
            Scribe_Values.Look<int>(ref this.nextDynamaxTick, "pkcNextDmaxTick", 0, false);
            Scribe_Values.Look<float>(ref this.dynamaxShieldHp, "pkcDmaxShieldHp", 0f, false);
            Scribe_Values.Look<int>(ref this.nextZMoveTick, "pkcNextZTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextPrimalTick, "pkcNextPrimalTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextResourceProduceTick, "pkcNextResProdTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextMoodTick, "pkcNextMoodTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextTamenessRefreshTick, "pkcNextTamenessRefresh", 0, false);
            Scribe_Collections.Look<string>(ref this.learnedTmAbilities, "pkcLearnedTmAbilities", LookMode.Value);
            if (this.learnedTmAbilities == null) this.learnedTmAbilities = new List<string>();
            Scribe_Collections.Look<string>(ref this.inheritedEggMoves, "pkcInheritedEggMoves", LookMode.Value);
            if (this.inheritedEggMoves == null) this.inheritedEggMoves = new List<string>();
            Scribe_Collections.Look<string>(ref this.hiddenBarAbilities, "pkcHiddenBarAbilities", LookMode.Value);
            if (this.hiddenBarAbilities == null) this.hiddenBarAbilities = new List<string>();
            Scribe_Values.Look<int>(ref this.nextMoveTick, "pkcNextMoveTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextWorkSearchTick, "pkcNextWorkSearchTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextSpecialTick, "pkcNextSpecialTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextMegaTick, "pkcNextMegaTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextAuraTick, "pkcNextAuraTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextShinyFleckTick, "pkcNextShinyFleckTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextPickupTick, "pkcNextPickupTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextIntimidateTick, "pkcNextIntimidateTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextGentleGatherTick, "pkcGentleGatherTick", 0, false);
            Scribe_Values.Look<bool>(ref this.notifiedReadyToEvolve, "pkcNotifiedReady", false, false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Pawn owner = this.parent as Pawn;
                if (!string.IsNullOrEmpty(this.activeSpecialForm) && this.activeSpecialForm != "normal"
                    && !IsKnownSpecialFormId(this.activeSpecialForm))
                {
                    Log.Error("[RimPoke] Unknown activeSpecialForm '" + this.activeSpecialForm + "' on " + (owner != null ? owner.LabelShortCap : "pawn") + "; clearing.");
                    this.activeSpecialForm = "";
                }
                if (!string.IsNullOrEmpty(this.fusedFormId) && !IsKnownSpecialFormId(this.fusedFormId))
                {
                    Log.Error("[RimPoke] Unknown fusedFormId '" + this.fusedFormId + "' on " + (owner != null ? owner.LabelShortCap : "pawn") + "; clearing.");
                    this.fusedFormId = "";
                }
                if (!string.IsNullOrEmpty(this.heldItemDefName))
                {
                    ThingDef heldDef = DefDatabase<ThingDef>.GetNamedSilentFail(this.heldItemDefName);
                    if (heldDef == null)
                    {
                        Log.Error("[RimPoke] Unknown heldItemDefName '" + this.heldItemDefName + "' on " + (owner != null ? owner.LabelShortCap : "pawn") + "; clearing.");
                        this.heldItemDefName = "";
                    }
                    else if (!string.Equals(heldDef.defName, this.heldItemDefName, StringComparison.Ordinal))
                    {
                        Log.Message("[RimPoke] Normalized legacy heldItemDefName '" + this.heldItemDefName + "' -> '" + heldDef.defName + "'.");
                        this.heldItemDefName = heldDef.defName;
                    }
                }
                if (!string.IsNullOrEmpty(this.preferredHeldItemDefName))
                {
                    ThingDef prefDef = DefDatabase<ThingDef>.GetNamedSilentFail(this.preferredHeldItemDefName);
                    if (prefDef == null)
                    {
                        Log.Error("[RimPoke] Unknown preferredHeldItemDefName '" + this.preferredHeldItemDefName + "' on " + (owner != null ? owner.LabelShortCap : "pawn") + "; clearing.");
                        this.preferredHeldItemDefName = "";
                    }
                    else if (!string.Equals(prefDef.defName, this.preferredHeldItemDefName, StringComparison.Ordinal))
                    {
                        Log.Message("[RimPoke] Normalized legacy preferredHeldItemDefName '" + this.preferredHeldItemDefName + "' -> '" + prefDef.defName + "'.");
                        this.preferredHeldItemDefName = prefDef.defName;
                    }
                }
                if (!string.IsNullOrEmpty(this.teraType) && !IsKnownTeraType(this.teraType))
                {
                    Log.Error("[RimPoke] Unknown teraType '" + this.teraType + "' on " + (owner != null ? owner.LabelShortCap : "pawn") + "; falling back to primary type.");
                    this.teraType = this.Props != null && !string.IsNullOrEmpty(this.Props.primaryType) ? this.Props.primaryType : "一般";
                }
            }
        }

        private static bool IsKnownTeraType(string type)
        {
            string[] all = PokemonFusionAndFormsHelper.AllEighteenTypes;
            for (int i = 0; i < all.Length; i++) if (string.Equals(all[i], type, StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool IsKnownSpecialFormId(string formId)
        {
            if (string.IsNullOrEmpty(formId) || formId == "normal") return true;
            if (PokemonFusionAndFormsHelper.FindExtendedSpec(formId) != null) return true;
            string t1, t2;
            if (PokemonSpecialFormHelper.TryGetFormTypes(formId, out t1, out t2)) return true;
            if (formId.StartsWith("gmax_", StringComparison.Ordinal) || formId.StartsWith("mega_", StringComparison.Ordinal)
                || formId.StartsWith("season_", StringComparison.Ordinal) || formId.StartsWith("dondozo_cmd_", StringComparison.Ordinal)
                || formId.StartsWith("fusion_partner_", StringComparison.Ordinal)) return true;
            return false;
        }

        public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = false;
            Pawn pawn = this.parent as Pawn;
            if (pawn == null || pawn.Dead)
            {
                return;
            }
            Pawn instPawnPre = dinfo.Instigator as Pawn;
            if (instPawnPre != null && instPawnPre != pawn)
            {
                this.lastAttackerPawn = instPawnPre;
            }

            // 己方宝可梦已进入濒死保护昏迷时，免疫后续流弹补刀致死
            if (pawn.Faction == Faction.OfPlayer && PokemonDefOf.PKC_Fainted != null
                && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Fainted) != null)
            {
                absorbed = true;
                PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.Protected, 0f);
                return;
            }

            PokemonMoveHitContext moveHit = PokemonTraitRuntime.InPokemonMoveDamage
                ? PokemonTraitRuntime.CurrentMoveHitContext : null;
            if (moveHit != null && (moveHit.Target != pawn || moveHit.Attacker != instPawnPre)) moveHit = null;
            bool bypassProtect = moveHit != null && (moveHit.IsZMove
                || PokemonTraitRuntime.BypassesMoveProtection(PokemonTraitRuntime.CurrentMoveAttackerAb, moveHit.MoveTags));

            // 守住只处理当前伤害，防护本身按持续时间结束。
            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                if (!bypassProtect && PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_SpikyGuard))
                {
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.Protected, 0f);
                    Pawn meleeAttacker = dinfo.Instigator as Pawn;
                    bool isContactAttack = moveHit != null
                        ? moveHit.ContactMade
                        : IsVanillaMeleeContact(pawn, dinfo, meleeAttacker);
                    if (isContactAttack && meleeAttacker != null && !meleeAttacker.Dead && meleeAttacker != pawn)
                    {
                        DamageInfo spikyDmg = new DamageInfo(DamageDefOf.Stab, 6f, 0.2f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, meleeAttacker, false, false, QualityCategory.Normal, false, false);
                        ApplyReactiveDamage(meleeAttacker, spikyDmg);
                        if (!meleeAttacker.Dead && PokemonDefOf.PKC_Intimidated != null && meleeAttacker.health != null && meleeAttacker.health.hediffSet != null && meleeAttacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) == null)
                        {
                            meleeAttacker.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Intimidated, meleeAttacker, null), null, null, null);
                        }
                    }
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "防护反制!", new Color(0.65f, 0.95f, 1.0f), 2.0f);
                    }
                    return;
                }
                if (!bypassProtect && PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_ProtectShield))
                {
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.Protected, 0f);
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "守住了攻击!", new Color(0.65f, 0.95f, 1.0f), 2.0f);
                    }
                    return;
                }
                if (PokemonDefOf.PKC_SubstituteDecoy != null && (moveHit == null
                    || !PokemonMoveTags.BypassesSubstitute(moveHit.MoveTags, PokemonTraitRuntime.CurrentMoveAttackerAb)))
                {
                    Hediff sub = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SubstituteDecoy);
                    if (sub != null)
                    {
                        absorbed = true;
                        if (this.substituteShieldHp <= 0f)
                        {
                            this.substituteShieldHp = 35f;
                        }
                        float substituteShieldBefore = this.substituteShieldHp;
                        float substituteHitDamage = Math.Max(1f, dinfo.Amount);
                        this.substituteShieldHp -= substituteHitDamage;
                        PokemonTraitRuntime.RecordMoveAbsorption(
                            pawn,
                            PokemonHitOutcome.SubstituteAbsorbed,
                            Math.Min(substituteShieldBefore, substituteHitDamage));
                        if (this.substituteShieldHp <= 0f)
                        {
                            this.substituteShieldHp = 0f;
                            pawn.health.RemoveHediff(sub);
                            if (pawn.Spawned && pawn.Map != null)
                            {
                                FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "替身护盾破碎!", new Color(0.95f, 0.72f, 0.45f), 2.1f);
                            }
                        }
                        else if (pawn.Spawned && pawn.Map != null)
                        {
                            FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                            PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map,
                                string.Format("替身抵挡! (余盾{0:F0})", this.substituteShieldHp), new Color(0.95f, 0.90f, 0.55f), 2.0f);
                        }
                        return;
                    }
                }
                string ppAb = this.GetEffectiveAbilityName(pawn);
                Pawn preInstPawnForAb = dinfo.Instigator as Pawn;
                string preAtkAbForDisguise = PokemonTraitRuntime.InPokemonMoveDamage
                    ? PokemonTraitRuntime.CurrentMoveAttackerAb
                    : (preInstPawnForAb != null && preInstPawnForAb.TryGetComp<CompPokemon>() != null
                        ? PokemonTraitRuntime.NormalizeAbilityName(preInstPawnForAb.TryGetComp<CompPokemon>().GetEffectiveAbilityName(preInstPawnForAb))
                        : "");
                if (ppAb == "魔法防守" && dinfo.Amount > 0f && (dinfo.Instigator == pawn || dinfo.Instigator is Fire))
                {
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.AbilityImmune, 0f);
                    return;
                }
                if (ppAb == "画皮" && !PokemonTraitRuntime.IsMoldBreaker(preAtkAbForDisguise)
                    && dinfo.Amount > 0.5f && dinfo.Instigator != pawn
                    && Find.TickManager.TicksGame >= this.disguiseBrokenUntilTick)
                {
                    this.disguiseBrokenUntilTick = Find.TickManager.TicksGame + 15000;
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.DisguiseAbsorbed, 0f);
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "画皮·替身抗伤!", new Color(0.95f, 0.85f, 0.45f), 2.3f);
                    }
                    return;
                }
                bool formAbsorbed;
                if (PokemonFusionAndFormsHelper.TryHandlePreDamageFormEffect(pawn, this, ref dinfo, out formAbsorbed) && formAbsorbed)
                {
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.ShieldAbsorbed, 0f);
                    return;
                }
                if (PokemonDefOf.PKC_Dynamaxed != null && this.dynamaxShieldHp > 0f
                    && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null
                    && dinfo.Amount > 0.5f)
                {
                    float absorbAmt = dinfo.Amount * 0.65f;
                    float shieldDamage = Math.Min(this.dynamaxShieldHp, absorbAmt);
                    PokemonTraitRuntime.RecordMoveShieldDamage(pawn, shieldDamage);
                    if (this.dynamaxShieldHp >= absorbAmt)
                    {
                        this.dynamaxShieldHp -= absorbAmt;
                        dinfo.SetAmount(Math.Max(0.5f, dinfo.Amount - absorbAmt));
                    }
                    else
                    {
                        dinfo.SetAmount(Math.Max(0.5f, dinfo.Amount - this.dynamaxShieldHp));
                        this.dynamaxShieldHp = 0f;
                        if (pawn.Spawned && pawn.Map != null)
                        {
                            PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "极巨护盾被击碎!", new Color(1.0f, 0.50f, 0.62f), 2.1f);
                        }
                    }
                }
            }

            if (moveHit != null && moveHit.Effectiveness > 1f
                && string.Equals(PokemonHeldItemHelper.GetResistBerryElement(this.heldItemDefName), moveHit.MoveType, StringComparison.Ordinal)
                && !PokemonTraitRuntime.HasEnemyUnnerve(pawn, pawn.Map))
            {
                dinfo.SetAmount(dinfo.Amount * 0.50f);
                this.heldItemDefName = "";
                this.TriggerUnburdenIfApplicable(pawn);
                if (pawn.Spawned && pawn.Map != null)
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "抗性果发动·伤害减半!", new Color(0.75f, 0.96f, 0.55f), 2.2f);
            }

            // 特性防御/减伤与免疫（宝可梦招式伤害已在 ComputeMoveDamage 统一结算，严禁双重叠乘与破格失效）
            string ab = this.GetEffectiveAbilityName(pawn);
            bool fromPokeMove = PokemonTraitRuntime.InPokemonMoveDamage;
            Pawn instigatorPawnPre = dinfo.Instigator as Pawn;
            string preAtkAb = fromPokeMove
                ? PokemonTraitRuntime.CurrentMoveAttackerAb
                : (instigatorPawnPre != null && instigatorPawnPre.TryGetComp<CompPokemon>() != null
                    ? PokemonTraitRuntime.NormalizeAbilityName(instigatorPawnPre.TryGetComp<CompPokemon>().GetEffectiveAbilityName(instigatorPawnPre))
                    : "");
            bool preIgnoreDef = PokemonTraitRuntime.IsMoldBreaker(preAtkAb);

            if (!fromPokeMove)
            {
                if (!preIgnoreDef)
                {
                    if (dinfo.Def == DamageDefOf.Flame && (ab == "引火" || ab == "耐热" || ab == "焦香之躯" || ab == "始源之海"))
                    {
                        if (ab == "始源之海")
                        {
                            absorbed = true;
                            return;
                        }
                        if (ab == "引火")
                        {
                            absorbed = true;
                            if (PokemonDefOf.PKC_FlashFireBoost != null && pawn.health != null && pawn.health.hediffSet != null
                                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FlashFireBoost) == null)
                            {
                                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_FlashFireBoost, pawn, null), null, null, null);
                            }
                            return;
                        }
                        if (ab == "焦香之躯")
                        {
                            absorbed = true;
                            Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, "PKC_IronDefenseBuff");
                            if (pawn.Spawned && pawn.Map != null)
                            {
                                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "焦香之躯·铁壁!", new Color(1.0f, 0.78f, 0.45f), 2.0f);
                            }
                            return;
                        }
                        if (ab == "耐热") dinfo.SetAmount(dinfo.Amount * 0.5f);
                    }
                    if (dinfo.Def == DamageDefOf.ElectricalBurn && (ab == "蓄电" || ab == "避雷针" || ab == "电气引擎"))
                    {
                        absorbed = true;
                        if (ab == "避雷针" && PokemonDefOf.PKC_SpAtkUp != null && pawn.health != null && pawn.health.hediffSet != null)
                        {
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpAtkUp, pawn, null), null, null, null);
                        }
                        else if (ab == "电气引擎" && PokemonDefOf.PKC_SpeedUp != null && pawn.health != null && pawn.health.hediffSet != null)
                        {
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpeedUp, pawn, null), null, null, null);
                        }
                        else if (ab == "蓄电")
                        {
                            Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 12f);
                        }
                        return;
                    }
                    if ((dinfo.Def == DamageDefOf.Flame || dinfo.Def == DamageDefOf.Frostbite) && ab == "厚脂肪")
                    {
                        dinfo.SetAmount(dinfo.Amount * 0.5f);
                    }
                    if (ab == "毛皮大衣" && (dinfo.Def == DamageDefOf.Blunt || dinfo.Def == DamageDefOf.Cut || dinfo.Def == DamageDefOf.Scratch || dinfo.Def == DamageDefOf.Bite || dinfo.Def == DamageDefOf.Stab))
                    {
                        dinfo.SetAmount(dinfo.Amount * 0.58f);
                    }
                    if (ab == "多重鳞片" && pawn.health != null && pawn.health.summaryHealth != null
                        && pawn.health.summaryHealth.SummaryHealthPercent >= 0.92f)
                    {
                        dinfo.SetAmount(dinfo.Amount * 0.5f);
                    }
                }
                // 幻影防守不受破格无视
                if (ab == "幻影防守" && pawn.health != null && pawn.health.summaryHealth != null
                    && pawn.health.summaryHealth.SummaryHealthPercent >= 0.92f)
                {
                    dinfo.SetAmount(dinfo.Amount * 0.5f);
                }
                if (pawn.health != null && pawn.health.hediffSet != null)
                {
                    if (PokemonDefOf.PKC_ReflectWall != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ReflectWall) != null)
                        dinfo.SetAmount(dinfo.Amount * 0.75f);
                    if (PokemonDefOf.PKC_AuroraVeilWall != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_AuroraVeilWall) != null)
                        dinfo.SetAmount(dinfo.Amount * 0.78f);
                }
                float atkN, defN, spAN, spDN, spdN;
                PokemonNatureHelper.GetFiveStatModifiers(this.natureName, out atkN, out defN, out spAN, out spDN, out spdN);
                float avgDefN = (defN + spDN) * 0.5f;
                if (!Mathf.Approximately(avgDefN, 1.0f))
                {
                    dinfo.SetAmount(dinfo.Amount / avgDefN);
                }
            }

            if (!preIgnoreDef && ab == "结实" && dinfo.Amount >= 22f)
            {
                dinfo.SetAmount(dinfo.Amount * 0.55f);
            }
            if (PokemonTraitRuntime.HasStatus(pawn, PokemonDefOf.PKC_EndureStance) && dinfo.Amount >= 8f)
            {
                dinfo.SetAmount(dinfo.Amount * 0.55f);
                if (pawn.health != null && pawn.health.summaryHealth != null
                    && pawn.health.summaryHealth.SummaryHealthPercent <= 0.30f && dinfo.Amount > 2.5f)
                {
                    dinfo.SetAmount(2.0f);
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "咬牙挺住·守住生机!", new Color(1.0f, 0.85f, 0.42f), 2.1f);
                    }
                }
            }
            if (this.HasRimTrait("坚韧"))
            {
                dinfo.SetAmount(dinfo.Amount * 0.75f);
            }
            else if (this.HasRimTrait("怕痛"))
            {
                dinfo.SetAmount(dinfo.Amount * 1.15f);
            }
            if (this.isAlpha)
            {
                dinfo.SetAmount(dinfo.Amount * 0.85f);
            }

            if (!this.tankGuardMode && dinfo.Amount > 2f && dinfo.Instigator != null && dinfo.Instigator != pawn
                && pawn.Faction == Faction.OfPlayer && pawn.Spawned && pawn.Map != null)
            {
                IReadOnlyList<Pawn> squadAllies = pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                if (squadAllies != null)
                {
                    Pawn bestTank = null;
                    float bestDistSq = 36.5f;
                    for (int ti = 0; ti < squadAllies.Count; ti++)
                    {
                        Pawn al = squadAllies[ti];
                        if (al == null || al == pawn || al.Dead || al.Downed) continue;
                        CompPokemon alc = al.TryGetComp<CompPokemon>();
                        if (alc == null || !alc.tankGuardMode) continue;
                        float dSq = al.Position.DistanceToSquared(pawn.Position);
                        if (dSq <= bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestTank = al;
                        }
                    }
                    if (bestTank != null)
                    {
                        Map tankMap = bestTank.Spawned ? bestTank.Map : null;
                        IntVec3 tankCell = bestTank.Position;
                        Vector3 tankPos = tankCell.ToVector3Shifted();
                        float shareDmg = Mathf.Max(1f, dinfo.Amount * 0.35f);
                        dinfo.SetAmount(dinfo.Amount * 0.65f);
                        DamageInfo guardDinfo = new DamageInfo(
                            dinfo.Def ?? DamageDefOf.Blunt, shareDmg, 0.1f, -1f, dinfo.Instigator,
                            null, null, DamageInfo.SourceCategory.ThingOrUnknown, bestTank,
                            false, false, QualityCategory.Normal, false, false
                        );
                        ApplyReactiveDamage(bestTank, guardDinfo);
                        if (tankMap != null && Find.Maps != null && Find.Maps.Contains(tankMap) && tankCell.InBounds(tankMap))
                        {
                            PKC_UI.ThrowText(tankPos, tankMap, "铁壁援护·分伤!", new Color(0.55f, 0.88f, 1.0f), 1.9f);
                        }
                    }
                }
            }

            // 气势披带（携带一次性防致命重击）
            if (string.Equals(this.heldItemDefName, "PKC_FocusSash", StringComparison.Ordinal)
                && pawn.health != null && pawn.health.summaryHealth != null
                && pawn.health.summaryHealth.SummaryHealthPercent >= 0.85f && dinfo.Amount >= 14f)
            {
                absorbed = true;
                PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.ShieldAbsorbed, 0f);
                this.heldItemDefName = "";
                this.TriggerUnburdenIfApplicable(pawn);
                if (pawn.Spawned && pawn.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), pawn.Map, 1.8f);
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "气势披带·咬牙撑住了!", new Color(1.0f, 0.72f, 0.45f), 2.4f);
                    PKC_UI.Message(string.Format("{0} 佩戴的【气势披带】碎裂，替它挡下了一次重击！", pawn.LabelShortCap), pawn, MessageTypeDefOf.NeutralEvent, false);
                }
                return;
            }

            // 己方宝可梦濒死保护：残血面临致死重击时强制转为安全倒地状态
            if (pawn.Faction == Faction.OfPlayer && PokemonDefOf.PKC_Fainted != null
                && pawn.health != null && pawn.health.summaryHealth != null)
            {
                float hpRatio = pawn.health.summaryHealth.SummaryHealthPercent;
                if (hpRatio <= 0.26f && dinfo.Amount >= 10f)
                {
                    absorbed = true;
                    PokemonTraitRuntime.RecordMoveAbsorption(pawn, PokemonHitOutcome.Protected, 0f);
                    this.TryTriggerDestinyBond(pawn);
                    pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Fainted, pawn, null), null, null, null);
                    Pawn master = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
                    if (master != null && !master.Dead && master.needs != null && master.needs.mood != null
                        && master.needs.mood.thoughts != null && master.needs.mood.thoughts.memories != null
                        && PokemonDefOf.PKC_Thought_PartnerFainted != null)
                    {
                        master.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PartnerFainted, null, null);
                    }
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "失去战斗能力!", new Color(1.0f, 0.55f, 0.55f), 2.5f);
                        PKC_UI.Message(
                            string.Format("{0} 体力耗尽陷入【濒死保护】昏迷！可使用回复机或活力碎片迅速救起。", pawn.LabelShortCap),
                            pawn,
                            MessageTypeDefOf.NegativeEvent,
                            true
                        );
                    }
                }
            }
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);
            Pawn selfPawn = this.parent as Pawn;
            if (totalDamageDealt > 0.1f)
            {
                this.TriggerHurtAnim();
                if (selfPawn != null && dinfo.Instigator != null)
                {
                    this.TriggerKnockbackAnim(selfPawn.DrawPos - dinfo.Instigator.DrawPos, 0.24f);
                }
                if (selfPawn != null)
                {
                    this.HandlePostDamageReactions(selfPawn, dinfo, totalDamageDealt);
                }
            }
            PokemonWildEcologyHelper.TriggerWildMotherDefense(selfPawn, this, dinfo);
        }

        private void HandlePostDamageReactions(Pawn pawn, DamageInfo dinfo, float dealt)
        {
            if (pawn == null || dealt <= 0.1f) return;
            Pawn instigatorPawn = dinfo.Instigator as Pawn;
            PokemonMoveHitContext moveHit = PokemonTraitRuntime.InPokemonMoveDamage ? PokemonTraitRuntime.CurrentMoveHitContext : null;
            bool isMeleeContact = moveHit != null && moveHit.Target == pawn && moveHit.Attacker == instigatorPawn
                ? moveHit.ContactMade
                : IsVanillaMeleeContact(pawn, dinfo, instigatorPawn);
            string ab = this.GetEffectiveAbilityName(pawn);
            PokemonTraitRuntime.OnPostDamageTaken(pawn, this, instigatorPawn, dealt, isMeleeContact, dinfo.Def);
            if (isMeleeContact && instigatorPawn != null && !instigatorPawn.Dead)
            {
                CompPokemon atkCp = instigatorPawn.TryGetComp<CompPokemon>();
                string meleeAtkAb = atkCp != null
                    ? PokemonTraitRuntime.NormalizeAbilityName(atkCp.GetEffectiveAbilityName(instigatorPawn))
                    : "";
                if ((ab == "粗糙皮肤" || ab == "铁刺") && meleeAtkAb != "远隔" && meleeAtkAb != "魔法防守")
                {
                    DamageInfo roughDmg = new DamageInfo(DamageDefOf.Scratch, 4.5f, 0.2f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, instigatorPawn, false, false, QualityCategory.Normal, false, false);
                    ApplyReactiveDamage(instigatorPawn, roughDmg);
                }
                if (string.Equals(this.heldItemDefName, "PKC_RockyHelmet", StringComparison.Ordinal) && dealt >= 2f && !instigatorPawn.Dead && meleeAtkAb != "远隔")
                {
                    DamageInfo helmDmg = new DamageInfo(DamageDefOf.Blunt, 11f, 0.2f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, instigatorPawn, false, false, QualityCategory.Normal, false, false);
                    ApplyReactiveDamage(instigatorPawn, helmDmg);
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "凸凸头盔·反伤!", new Color(0.95f, 0.72f, 0.42f), 2.1f);
                    }
                }
            }
            if (!pawn.Dead && this.IsAirBalloonActive() && dealt >= 2f)
            {
                this.heldItemCooldownUntilTick = Find.TickManager.TicksGame + 2500;
                this.TriggerUnburdenIfApplicable(pawn);
                if (pawn.Spawned && pawn.Map != null)
                {
                    FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "气球破裂(充气冷却)!", new Color(1.0f, 0.62f, 0.68f), 2.2f);
                }
            }
        }

        private static bool IsVanillaMeleeContact(Pawn pawn, DamageInfo dinfo, Pawn attacker)
        {
            return attacker != null && !attacker.Dead && attacker != pawn && attacker.Spawned && pawn.Spawned
                && attacker.Map == pawn.Map && attacker.Position.DistanceToSquared(pawn.Position) <= 4.5f
                && !(dinfo.Def != null && dinfo.Def.isRanged) && !(dinfo.Weapon != null && dinfo.Weapon.IsRangedWeapon);
        }

        public override void Notify_UsedVerb(Pawn pawn, Verb verb)
        {
            base.Notify_UsedVerb(pawn, verb);
            if (pawn == null || verb == null || pawn.Dead)
            {
                return;
            }
            if (verb.IsMeleeAttack)
            {
                float now = PokemonAnimAtlasCache.AnimNowSeconds();
                if (now >= this.animShootUntilTime && now >= this.animChargeUntilTime)
                {
                    Vector3 dir = verb.CurrentTarget.IsValid
                        ? (verb.CurrentTarget.CenterVector3 - pawn.DrawPos)
                        : pawn.Rotation.FacingCell.ToVector3();
                    this.TriggerLungeAnim(dir);
                }
            }
        }

        private static void ApplyReactiveDamage(Pawn target, DamageInfo dinfo)
        {
            if (target == null || target.Dead || reactiveDamageDepth > 0)
            {
                return;
            }
            reactiveDamageDepth++;
            bool prevInMove = PokemonTraitRuntime.InPokemonMoveDamage;
            bool prevIsPhys = PokemonTraitRuntime.CurrentMoveIsPhysical;
            string prevAtkAb = PokemonTraitRuntime.CurrentMoveAttackerAb;
            PokemonMoveHitContext prevHitContext = PokemonTraitRuntime.CurrentMoveHitContext;
            PokemonTraitRuntime.InPokemonMoveDamage = false;
            PokemonTraitRuntime.CurrentMoveIsPhysical = false;
            PokemonTraitRuntime.CurrentMoveAttackerAb = "";
            PokemonTraitRuntime.CurrentMoveHitContext = null;
            try
            {
                target.TakeDamage(dinfo);
            }
            finally
            {
                PokemonTraitRuntime.InPokemonMoveDamage = prevInMove;
                PokemonTraitRuntime.CurrentMoveIsPhysical = prevIsPhys;
                PokemonTraitRuntime.CurrentMoveAttackerAb = prevAtkAb;
                PokemonTraitRuntime.CurrentMoveHitContext = prevHitContext;
                reactiveDamageDepth--;
            }
        }

        public override void Notify_Downed()
        {
            base.Notify_Downed();
            Pawn p = this.parent as Pawn;
            if (p != null)
            {
                this.TryTriggerDestinyBond(p);
            }
            if (p != null && p.Spawned && p.Map != null && this.isAlpha && p.Faction != Faction.OfPlayer)
            {
                this.TryDropAlphaLoot(p.Map, p.Position);
            }
        }

        public override void Notify_Killed(Map prevMap, DamageInfo? dinfo = null)
        {
            Pawn deadP = this.parent as Pawn;
            if (deadP != null)
            {
                this.TryTriggerDestinyBond(deadP);
                if (this.fusedPartnerId > 0)
                {
                    PokemonFusionAndFormsHelper.TrySeparateFusion(deadP, prevMap, this.parent != null ? this.parent.PositionHeld : IntVec3.Invalid, false);
                }
            }
            base.Notify_Killed(prevMap, dinfo);
            if (this.isAlpha && prevMap != null)
            {
                this.TryDropAlphaLoot(prevMap, this.parent != null ? this.parent.PositionHeld : IntVec3.Invalid);
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (this.parent.IsHashIntervalTick(45))
            {
                Pawn animTickPawn = this.parent as Pawn;
                if (animTickPawn != null && animTickPawn.Spawned && !animTickPawn.Dead)
                {
                    this.UpdateIdleLookAndAnimCacheOnMainThread(animTickPawn);
                }
            }
            if (!this.parent.IsHashIntervalTick(250))
            {
                return;
            }
            Pawn pawn = this.parent as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Dead)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;

            // 1.7: HasLearned() now rejects Obedience when trainability is None.
            // Keep vanilla tameness/obedience fresh for captured PKC pawns so the
            // animal-training ticker cannot decay them back into the wild.
            if (pawn.Faction == Faction.OfPlayer && pawn.training != null && now >= this.nextTamenessRefreshTick)
            {
                this.nextTamenessRefreshTick = now + 4 * 60000;
                pawn.training.Train(TrainableDefOf.Tameness, null, true);
                if (pawn.training.HasLearned(TrainableDefOf.Obedience))
                {
                    pawn.training.Train(TrainableDefOf.Obedience, null, true);
                }
            }

            if (this.isShiny && pawn.Map != null && now >= this.nextShinyFleckTick)
            {
                this.nextShinyFleckTick = now + 500;
                FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), pawn.Map, 0.85f);
            }
            if (this.isAlpha && pawn.Map != null && now >= this.nextAlphaFleckTick)
            {
                this.nextAlphaFleckTick = now + 500;
                FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), pawn.Map, 1.35f, new Color(1.0f, 0.48f, 0.30f));
            }
            if (pawn.Map != null && pawn.health != null && pawn.health.hediffSet != null)
            {
                if (PokemonDefOf.PKC_Dynamaxed != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), pawn.Map, 1.85f, new Color(0.95f, 0.25f, 0.52f));
                }
                else if ((PokemonDefOf.PKC_PrimalAwakening != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                    || (PokemonDefOf.PKC_UltraBurst != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                    || (PokemonDefOf.PKC_BattleBond != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null))
                {
                    FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), pawn.Map, 1.4f);
                }
            }
            if (this.IsTerastallized(pawn) && pawn.Map != null && Rand.Chance(0.5f))
            {
                FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), pawn.Map, 1.1f);
            }

            if (pawn.Downed)
            {
                return;
            }
            if (pawn.Map == null)
            {
                return;
            }
            if (pawn.Faction != Faction.OfPlayer)
            {
                this.TickCombatTraitsAndForms(pawn, now, false);
                return;
            }

            {
                this.TickCombatTraitsAndForms(pawn, now, true);
                if (pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null)
                {
                    return;
                }
                PokemonRimTraitHelper.SyncTraitHediffs(pawn, this);

                if (now >= this.nextHabitatEvalTick)
                {
                    this.nextHabitatEvalTick = now + 1500;
                    this.EvaluateHabitatRoomComfort(pawn);
                }

                if (pawn.health != null && pawn.health.hediffSet != null
                    && (RimPokeMod.Settings.allowToxicFalloutImmunity
                        && (this.HasType("毒") || this.HasType("钢") || this.HasRimTrait("超级免疫"))
                        || string.Equals(this.heldItemDefName, "PKC_SafetyGoggles", StringComparison.Ordinal)))
                {
                    Hediff tox = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                    if (tox != null)
                    {
                        pawn.health.RemoveHediff(tox);
                    }
                    if (string.Equals(this.heldItemDefName, "PKC_SafetyGoggles", StringComparison.Ordinal)
                        && PokemonDefOf.PKC_SporeSleep != null)
                    {
                        Hediff sp = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep);
                        if (sp != null) pawn.health.RemoveHediff(sp);
                    }
                    if (this.HasRimTrait("超级免疫"))
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 2.5f);
                        if (Rand.Chance(0.25f)) this.RemoveNegativeStatusHediff(pawn);
                    }
                }

                if (pawn.needs != null)
                {
                    if (pawn.needs.food != null)
                    {
                        if (this.HasRimTrait("苦行僧"))
                        {
                            pawn.needs.food.CurLevel = Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + 0.008f);
                        }
                        else if (this.HasRimTrait("贪吃") || this.HasRimTrait("工作狂"))
                        {
                            pawn.needs.food.CurLevel = Mathf.Max(0.05f, pawn.needs.food.CurLevel - 0.005f);
                        }
                    }
                    if (pawn.needs.rest != null)
                    {
                        if (this.HasRimTrait("浅眠者"))
                        {
                            pawn.needs.rest.CurLevel = Mathf.Min(pawn.needs.rest.MaxLevel, pawn.needs.rest.CurLevel + 0.025f);
                        }
                        else if (PokemonWorkHelper.IsNocturnalWorker(this, pawn.Map))
                        {
                            pawn.needs.rest.CurLevel = Mathf.Min(pawn.needs.rest.MaxLevel, pawn.needs.rest.CurLevel + 0.020f);
                        }
                    }
                }

                int bonusXp = 0;
                if (pawn.health != null && pawn.health.hediffSet != null)
                {
                    bool hasLuckyEgg = string.Equals(this.heldItemDefName, "PKC_LuckyEggCharm", StringComparison.Ordinal)
                        || (PokemonDefOf.PKC_LuckyEggBuff != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LuckyEggBuff) != null);
                    if (hasLuckyEgg)
                    {
                        bonusXp = 4;
                    }
                }

                this.AddExperience(2 + bonusXp, false);

                if (now >= this.nextAuraTick)
                {
                    this.nextAuraTick = now + 750;
                    this.AddFriendship(2);
                    this.TriggerCampSpecialtyAura(pawn);
                }

                // 训练家搭档心情联动
                if (now >= this.nextMoodTick)
                {
                    this.nextMoodTick = now + 2500;
                    Pawn master = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
                    if (master != null && !master.Dead && master.Spawned && master.Map == pawn.Map
                        && master.needs != null && master.needs.mood != null
                        && master.needs.mood.thoughts != null && master.needs.mood.thoughts.memories != null)
                    {
                        if (this.isShiny && PokemonDefOf.PKC_Thought_ShinyPride != null)
                        {
                            master.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_ShinyPride, null, null);
                        }
                        if (this.friendship >= 150 && PokemonDefOf.PKC_Thought_PartnerBond != null)
                        {
                            master.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PartnerBond, null, null);
                        }
                        if (this.friendship >= 120 && PokemonDefOf.PKC_Thought_PettedPokemon != null
                            && master.Position.DistanceToSquared(pawn.Position) <= 25f)
                        {
                            master.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PettedPokemon, null, null);
                        }
                    }
                }

                // 宝可梦病毒（Pokérus）近距离良性传染
                if (PokemonDefOf.PKC_Pokerus != null && pawn.health != null && pawn.health.hediffSet != null
                    && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Pokerus) != null
                    && Rand.Chance(0.10f))
                {
                    foreach (IntVec3 pc in GenRadial.RadialCellsAround(pawn.Position, 4.0f, true))
                    {
                        if (!pc.InBounds(pawn.Map)) continue;
                        List<Thing> ptl = pc.GetThingList(pawn.Map);
                        bool spread = false;
                        for (int pi = 0; pi < ptl.Count; pi++)
                        {
                            Pawn allyP = ptl[pi] as Pawn;
                            if (allyP != null && allyP != pawn && !allyP.Dead && allyP.Faction == pawn.Faction
                                && allyP.health != null && allyP.health.hediffSet != null
                                && allyP.TryGetComp<CompPokemon>() != null
                                && allyP.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Pokerus) == null)
                            {
                                allyP.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Pokerus, allyP, null), null, null, null);
                                PKC_UI.ThrowText(allyP.Position.ToVector3Shifted(), pawn.Map, "★ 宝可梦病毒传播!", new Color(0.95f, 0.55f, 0.92f), 2.0f);
                                spread = true;
                                break;
                            }
                        }
                        if (spread) break;
                    }
                }

                // 肉盾援护姿态维持与近距仇恨引导
                if (this.tankGuardMode)
                {
                    if (PokemonDefOf.PKC_TankCoverAura != null && pawn.health != null && pawn.health.hediffSet != null
                        && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TankCoverAura) == null)
                    {
                        pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TankCoverAura, pawn, null), null, null, null);
                    }
                    if (!pawn.Downed)
                    {
                        foreach (IntVec3 tc in GenRadial.RadialCellsAround(pawn.Position, 6.0f, true))
                        {
                            if (!tc.InBounds(pawn.Map)) continue;
                            List<Thing> ttl = tc.GetThingList(pawn.Map);
                            for (int ti = 0; ti < ttl.Count; ti++)
                            {
                                Pawn hostile = ttl[ti] as Pawn;
                                if (hostile != null && !hostile.Dead && !hostile.Downed && GenHostility.HostileTo(pawn, hostile)
                                    && hostile.mindState != null && hostile.mindState.enemyTarget != pawn)
                                {
                                    hostile.mindState.enemyTarget = pawn;
                                }
                            }
                        }
                    }
                }

                // 搭档危急护主爆发 & 脱战自动补货/排队就医
                if (pawn.Faction == Faction.OfPlayer)
                {
                    Pawn guardMaster = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
                    if (guardMaster != null && guardMaster.Spawned && guardMaster.Map == pawn.Map && !pawn.Downed)
                    {
                        float mHp = (guardMaster.health != null && guardMaster.health.summaryHealth != null)
                            ? guardMaster.health.summaryHealth.SummaryHealthPercent : 1.0f;
                        if (guardMaster.Downed || mHp < 0.40f)
                        {
                            if (PokemonDefOf.PKC_GuardianSurge != null && pawn.health != null && pawn.health.hediffSet != null
                                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_GuardianSurge) == null)
                            {
                                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_GuardianSurge, pawn, null), null, null, null);
                                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "★ 护主爆发!", new Color(1.0f, 0.45f, 0.35f), 2.5f);
                                PKC_UI.Message(string.Format("危急护主！【{0}】感应到主人 {1} 身处险境，全面激发守护力量驰援！",
                                    pawn.LabelShortCap, guardMaster.LabelShortCap), pawn, MessageTypeDefOf.NeutralEvent, false);
                            }
                            if (pawn.jobs != null && pawn.Position.DistanceToSquared(guardMaster.Position) > 20f)
                            {
                                IntVec3 gSpot = CellFinder.RandomClosewalkCellNear(guardMaster.Position, pawn.Map, 2, null);
                                if (gSpot.IsValid && gSpot.InBounds(pawn.Map) && gSpot.Standable(pawn.Map))
                                {
                                    pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, gSpot), JobTag.Misc, false);
                                }
                            }
                        }
                    }

                    if (RimPokeMod.Settings.enableAutoRestockAndHeal)
                    {
                        bool enemyNear = false;
                        IReadOnlyList<Pawn> mapAllPawns = pawn.Map.mapPawns.AllPawnsSpawned;
                        if (mapAllPawns != null)
                        {
                            for (int ei = 0; ei < mapAllPawns.Count; ei++)
                            {
                                Pawn ep = mapAllPawns[ei];
                                if (ep != null && !ep.Dead && !ep.Downed && GenHostility.HostileTo(pawn, ep)
                                    && ep.Position.DistanceToSquared(pawn.Position) <= 324f)
                                {
                                    enemyNear = true;
                                    break;
                                }
                            }
                        }
                        if (!enemyNear)
                        {
                            if (string.IsNullOrEmpty(this.heldItemDefName) && !string.IsNullOrEmpty(this.preferredHeldItemDefName)
                                && PokemonHeldItemHelper.IsEquipableHeldItem(this.preferredHeldItemDefName))
                            {
                                ThingDef prefTd = DefDatabase<ThingDef>.GetNamed(this.preferredHeldItemDefName, false);
                                if (prefTd != null && pawn.Map.listerThings != null)
                                {
                                    List<Thing> piles = pawn.Map.listerThings.ThingsOfDef(prefTd);
                                    for (int pi = 0; pi < piles.Count; pi++)
                                    {
                                        Thing supply = piles[pi];
                                        if (supply != null && !supply.Destroyed && supply.Spawned
                                            && !supply.IsForbidden(Faction.OfPlayer) && supply.stackCount > 0)
                                        {
                                            supply.SplitOff(1).Destroy(DestroyMode.Vanish);
                                            PokemonHeldItemHelper.EquipHeldItem(pawn, this, this.preferredHeldItemDefName, false);
                                            PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "自动补货·" + prefTd.label, new Color(0.65f, 0.95f, 0.72f), 2.0f);
                                            break;
                                        }
                                    }
                                }
                            }

                            if (this.autoHealEnabled && pawn.health != null && pawn.health.summaryHealth != null
                                && (pawn.health.summaryHealth.SummaryHealthPercent < 0.98f
                                    || this.HasAnyNegativeStatusHediff(pawn)
                                    || RimPokeMechanics.HasAnyBattleStrain(pawn)))
                            {
                                bool nearMedFacility = false;
                                foreach (IntVec3 mc in GenRadial.RadialCellsAround(pawn.Position, 4.0f, true))
                                {
                                    if (!mc.InBounds(pawn.Map)) continue;
                                    Building mb = mc.GetFirstBuilding(pawn.Map);
                                    if (mb == null || mb.Faction != Faction.OfPlayer) continue;
                                    if (mb.def == PokemonDefOf.PKC_HealingMachine)
                                    {
                                        CompPowerTrader mPow = mb.TryGetComp<CompPowerTrader>();
                                        if (mPow == null || mPow.PowerOn)
                                        {
                                            nearMedFacility = true;
                                            break;
                                        }
                                    }
                                    else if ((mb.def == PokemonDefOf.PKC_CampMedBed || mb.def == PokemonDefOf.PKC_AdvancedMedBed)
                                        && mc.DistanceToSquared(pawn.Position) <= 6.25f)
                                    {
                                        nearMedFacility = true;
                                        break;
                                    }
                                }
                                if (nearMedFacility)
                                {
                                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 18f);
                                    this.RemoveNegativeStatusHediff(pawn);
                                    RimPokeMechanics.CureBattleStrainWithReward(pawn, null);
                                    FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                                }
                            }
                        }
                    }
                }

                // 特色宝可梦周期性营地牧场产出
                if (now >= this.nextResourceProduceTick)
                {
                    if (this.nextResourceProduceTick > 0)
                    {
                        this.RunSpecialtyResourceProduction(pawn);
                    }
                    this.nextResourceProduceTick = now + 45000;
                }

                // 25 种性格非工作时段活态日常交互
                PokemonNatureLifeHelper.TryRunIdleNatureBehavior(pawn, this, now);

                // 训练家搭档装备牵绊手环：近距离渐进培养亲密度
                if (PokemonTrainerGearHelper.HasNearbySynergyTrainer(pawn) && Rand.Chance(0.18f))
                {
                    this.friendship = Mathf.Clamp(this.friendship + 1, 0, 255);
                }

                string curAb = this.GetEffectiveAbilityName(pawn);

                // 捡拾特性：每 25000 ticks（约半天）随机拾取营地惊喜道具（仅玩家阵营）
                if (curAb == "捡拾" && now >= this.nextPickupTick)
                {
                    if (this.nextPickupTick > 0)
                    {
                        this.RunPickupGift(pawn);
                    }
                    this.nextPickupTick = now + 25000;
                }
            }
        }

        private void TickCombatTraitsAndForms(Pawn pawn, int now, bool isPlayerFaction)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null) return;
            Map map = pawn.Map;

            PokemonHeldItemHelper.SyncHeldItemPassiveHediffs(pawn, this);
            PokemonFusionAndFormsHelper.TickDynamicAndItemForms(pawn, this, now);
            string curFormTex = PawnRenderNode_PokemonBody.ResolveActiveFormTexKey(pawn, this);
            if (!string.Equals(curFormTex, this.lastRenderedFormTexKey, StringComparison.Ordinal))
            {
                this.lastRenderedFormTexKey = curFormTex;
                this.animHasSheetCached = PokemonAnimAtlasCache.HasSheetFor(pawn, this);
                if (pawn.Drawer != null && pawn.Drawer.renderer != null)
                {
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                }
            }

            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                bool hasLeftovers = string.Equals(this.heldItemDefName, "PKC_Leftovers", StringComparison.Ordinal)
                    || (PokemonDefOf.PKC_LeftoversBuff != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LeftoversBuff) != null);
                if (hasLeftovers)
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 5f);
                }
                if (PokemonDefOf.PKC_Terrain_Grassy != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Grassy) != null)
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 4.5f);
                }
                // 自动吃下携带一次性树果（受敌方紧张感 / 人马一体封锁）
                if (!string.IsNullOrEmpty(this.heldItemDefName) && !PokemonTraitRuntime.HasEnemyUnnerve(pawn, map))
                {
                    if (string.Equals(this.heldItemDefName, "PKC_SitrusBerry", StringComparison.Ordinal)
                        && pawn.health.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent <= 0.50f)
                    {
                        this.heldItemDefName = "";
                        this.TriggerUnburdenIfApplicable(pawn);
                        Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 38f);
                        RimPokeMechanics.CureBattleStrainWithReward(pawn, null);
                        FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), map);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "吃下文柚果·回血!", new Color(0.98f, 0.85f, 0.35f), 2.3f);
                    }
                    else if (string.Equals(this.heldItemDefName, "PKC_LumBerry", StringComparison.Ordinal)
                        && PokemonStatusHelper.CureMajorStatuses(pawn))
                    {
                        this.heldItemDefName = "";
                        this.TriggerUnburdenIfApplicable(pawn);
                        FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), map);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "吃下木子果·解除异常!", new Color(0.55f, 0.96f, 0.55f), 2.3f);
                    }
                    else if (string.Equals(this.heldItemDefName, "PKC_RawstBerry", StringComparison.Ordinal)
                        && PokemonDefOf.PKC_ElementBurn != null)
                    {
                        Hediff burnH = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn);
                        if (burnH != null)
                        {
                            this.heldItemDefName = "";
                            this.TriggerUnburdenIfApplicable(pawn);
                            pawn.health.RemoveHediff(burnH);
                            FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), map);
                            PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "吃下莓莓果·退烧灼伤!", new Color(0.55f, 0.96f, 0.65f), 2.3f);
                        }
                    }
                    else if (string.Equals(this.heldItemDefName, "PKC_AspearBerry", StringComparison.Ordinal)
                        && PokemonDefOf.PKC_FrostChill != null)
                    {
                        Hediff frostH = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill);
                        if (frostH != null)
                        {
                            this.heldItemDefName = "";
                            this.TriggerUnburdenIfApplicable(pawn);
                            pawn.health.RemoveHediff(frostH);
                            FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), map);
                            PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "吃下利木果·融冰解冻!", new Color(1.0f, 0.92f, 0.45f), 2.3f);
                        }
                    }
                    else if (string.Equals(this.heldItemDefName, "PKC_LiechiBerry", StringComparison.Ordinal)
                        && pawn.health.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent <= 0.35f)
                    {
                        this.heldItemDefName = "";
                        this.TriggerUnburdenIfApplicable(pawn);
                        if (PokemonDefOf.PKC_SwordsDanceBuff != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SwordsDanceBuff) == null)
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SwordsDanceBuff, pawn, null), null, null, null);
                        if (PokemonDefOf.PKC_SpAtkUp != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkUp) == null)
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpAtkUp, pawn, null), null, null, null);
                        if (PokemonDefOf.PKC_SpeedUp != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpeedUp) == null)
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpeedUp, pawn, null), null, null, null);
                        FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), map, 1.5f);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "吃下枝荔果·危机爆发!", new Color(1.0f, 0.58f, 0.35f), 2.4f);
                    }
                }

                if (string.Equals(this.heldItemDefName, "PKC_BlackSludge", StringComparison.Ordinal))
                {
                    if (this.HasType("毒"))
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 7f);
                    }
                    else if (pawn.health.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent > 0.35f
                        && this.GetEffectiveAbilityName(pawn) != "魔法防守")
                    {
                        DamageInfo sludgeDmg = new DamageInfo(DamageDefOf.Blunt, 2.5f, 0f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, pawn, false, false, QualityCategory.Normal, false, false);
                        pawn.TakeDamage(sludgeDmg);
                        if (pawn.Dead || pawn.Downed || !pawn.Spawned) return;
                    }
                }

                bool inBattleOrb = pawn.Drafted || (pawn.mindState != null && pawn.mindState.enemyTarget != null);
                if (inBattleOrb)
                {
                    if (string.Equals(this.heldItemDefName, "PKC_FlameOrb", StringComparison.Ordinal)
                        && PokemonDefOf.PKC_ElementBurn != null
                        && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) == null)
                    {
                        pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ElementBurn, pawn, null), null, null, null);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "火焰宝珠·点燃毅力!", new Color(1.0f, 0.52f, 0.28f), 2.1f);
                    }
                    else if (string.Equals(this.heldItemDefName, "PKC_ToxicOrb", StringComparison.Ordinal)
                        && pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) == null)
                    {
                        Hediff toxOrb = HediffMaker.MakeHediff(HediffDefOf.ToxicBuildup, pawn, null);
                        toxOrb.Severity = 0.18f;
                        pawn.health.AddHediff(toxOrb, null, null, null);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "剧毒宝珠·注入毒素!", new Color(0.75f, 0.45f, 0.95f), 2.1f);
                    }
                }
            }

            string curAb = this.GetEffectiveAbilityName(pawn);
            bool weatherSuppressed = PokemonTraitRuntime.IsWeatherSuppressed(map, pawn, null);

            // 威吓特性：周围敌对目标附加 PKC_Intimidated（跳过精神力/黄金之躯，并避免对唱反调/看门犬/镜甲每 500 tick 无限刷强化）
            if (curAb == "威吓" && PokemonDefOf.PKC_Intimidated != null && now >= this.nextIntimidateTick)
            {
                this.nextIntimidateTick = now + 500;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 8.0f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn enemy = tl[i] as Pawn;
                        if (enemy != null && !enemy.Dead && !enemy.Downed && GenHostility.HostileTo(pawn, enemy)
                            && enemy.health != null && enemy.health.hediffSet != null)
                        {
                            if (enemy.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) != null)
                            {
                                continue;
                            }
                            CompPokemon eComp = enemy.TryGetComp<CompPokemon>();
                            string eAb = eComp != null ? eComp.GetEffectiveAbilityName(enemy) : "";
                            if (eAb == "精神力" || eAb == "黄金之躯" || eAb == "唱反调" || eAb == "看门犬" || eAb == "镜甲") continue;
                            Projectile_PokemonMove.ApplyStatusByDefNameStatic(enemy, PokemonDefOf.PKC_Intimidated.defName, pawn);
                        }
                    }
                }
            }

            // 官方持续/天候特性运行逻辑（含绯红脉动开晴天；非玩家仅在接敌时触发以免野生频繁改天气）
            if ((curAb == "日照" || curAb == "绯红脉动" || curAb == "降雨" || curAb == "扬沙" || curAb == "降雪")
                && !weatherSuppressed && now >= this.nextWeatherAbilityTick)
            {
                bool allowWeatherChange = isPlayerFaction || (pawn.mindState != null && pawn.mindState.enemyTarget != null);
                if (allowWeatherChange)
                {
                    this.nextWeatherAbilityTick = now + 15000;
                    string targetW = (curAb == "日照" || curAb == "绯红脉动") ? "Clear" : (curAb == "降雨" ? "Rain" : (curAb == "扬沙" ? "Fog" : "SnowGentle"));
                    WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(targetW, false);
                    if (wd != null && map.weatherManager != null && map.weatherManager.curWeather != wd)
                    {
                        map.weatherManager.TransitionTo(wd);
                    }
                }
            }

            // 四大场地制造者特性：接敌或征召时自动展开专属场地
            if ((curAb == "电气制造者" || curAb == "青草制造者" || curAb == "薄雾制造者" || curAb == "精神制造者")
                && now >= this.nextTerrainMakerTick)
            {
                bool combatActive = pawn.Drafted || (pawn.mindState != null && pawn.mindState.enemyTarget != null);
                if (!combatActive)
                {
                    foreach (IntVec3 hc in GenRadial.RadialCellsAround(pawn.Position, 14f, true))
                    {
                        if (!hc.InBounds(map)) continue;
                        List<Thing> htl = hc.GetThingList(map);
                        for (int hi = 0; hi < htl.Count; hi++)
                        {
                            Pawn hp = htl[hi] as Pawn;
                            if (hp != null && !hp.Dead && !hp.Downed && GenHostility.HostileTo(pawn, hp))
                            {
                                combatActive = true;
                                break;
                            }
                        }
                        if (combatActive) break;
                    }
                }
                if (combatActive)
                {
                    this.nextTerrainMakerTick = now + 2500;
                    if (curAb == "电气制造者" && PokemonDefOf.PKC_Terrain_Electric != null)
                        this.ApplyTerrainAura(pawn, map, PokemonDefOf.PKC_Terrain_Electric, "电气场地展开!", new Color(1.0f, 0.92f, 0.35f));
                    else if (curAb == "青草制造者" && PokemonDefOf.PKC_Terrain_Grassy != null)
                        this.ApplyTerrainAura(pawn, map, PokemonDefOf.PKC_Terrain_Grassy, "青草场地展开!", new Color(0.45f, 0.95f, 0.45f));
                    else if (curAb == "薄雾制造者" && PokemonDefOf.PKC_Terrain_Misty != null)
                        this.ApplyTerrainAura(pawn, map, PokemonDefOf.PKC_Terrain_Misty, "薄雾场地展开!", new Color(0.98f, 0.68f, 0.92f));
                    else if (curAb == "精神制造者" && PokemonDefOf.PKC_Terrain_Psychic != null)
                        this.ApplyTerrainAura(pawn, map, PokemonDefOf.PKC_Terrain_Psychic, "精神场地展开!", new Color(0.85f, 0.55f, 1.0f));
                }
            }

            // 天气/场地速度特性（叶绿素 / 拨沙 / 拨雪 / 悠游自如 / 冲浪之尾）
            if (PokemonDefOf.PKC_SpeedUp != null
                && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpeedUp) == null)
            {
                bool speedTriggered = false;
                if (curAb == "冲浪之尾" && PokemonTraitRuntime.IsElectricSurgeActive(pawn))
                {
                    speedTriggered = true;
                }
                else if (!weatherSuppressed && map.weatherManager != null && map.weatherManager.curWeather != null)
                {
                    WeatherDef cw = map.weatherManager.curWeather;
                    if (curAb == "叶绿素" && cw.rainRate < 0.05f && cw.snowRate < 0.05f
                        && GenLocalDate.HourInteger(map) >= 7 && GenLocalDate.HourInteger(map) <= 18)
                        speedTriggered = true;
                    else if (curAb == "拨沙" && (cw.windSpeedFactor >= 1.20f
                        || cw.defName.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0
                        || cw.defName.IndexOf("DryThunderstorm", StringComparison.OrdinalIgnoreCase) >= 0))
                        speedTriggered = true;
                    else if (curAb == "拨雪" && (cw.snowRate > 0.05f || pawn.Position.GetTemperature(map) <= 2f))
                        speedTriggered = true;
                    else if (curAb == "悠游自如" && cw.rainRate > 0.05f)
                        speedTriggered = true;
                }

                if (speedTriggered)
                {
                    pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpeedUp, pawn, null), null, null, null);
                }
            }

            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                if (curAb == "毒疗")
                {
                    Hediff toxH = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                    Hediff badTox = PokemonDefOf.PKC_BadlyPoisoned != null ? pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) : null;
                    if (toxH != null || badTox != null)
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 9f);
                        if (toxH != null && toxH.Severity > 0.15f) toxH.Severity = 0.15f;
                        if (badTox != null) pawn.health.RemoveHediff(badTox);
                    }
                }
                else if (curAb == "再生力")
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 3.0f);
                }
                else if (!weatherSuppressed && curAb == "雨盘" && map.weatherManager != null && map.weatherManager.curWeather != null && map.weatherManager.curWeather.rainRate > 0.1f)
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 4.0f);
                }
                else if (!weatherSuppressed && curAb == "冰冻之躯" && map.weatherManager != null && map.weatherManager.curWeather != null && map.weatherManager.curWeather.snowRate > 0.1f)
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 4.0f);
                }
                // 自然回复 / 蜕皮统一在 TickPeriodicAura 中结算，不再重复执行
                PokemonTraitRuntime.TickPeriodicAura(pawn, this, now);
            }
        }

        private void ApplyTerrainAura(Pawn caster, Map map, HediffDef targetTerrain, string banner, Color color)
        {
            if (caster == null || map == null || targetTerrain == null) return;
            HediffDef[] allTerrains = new HediffDef[]
            {
                PokemonDefOf.PKC_Terrain_Electric,
                PokemonDefOf.PKC_Terrain_Grassy,
                PokemonDefOf.PKC_Terrain_Misty,
                PokemonDefOf.PKC_Terrain_Psychic
            };
            foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, 10f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn tp = tl[i] as Pawn;
                    if (tp == null || tp.Dead || tp.health == null || tp.health.hediffSet == null) continue;
                    if (tp.Faction != caster.Faction && tp.TryGetComp<CompPokemon>() == null) continue;
                    for (int k = 0; k < allTerrains.Length; k++)
                    {
                        HediffDef od = allTerrains[k];
                        if (od == null || od == targetTerrain) continue;
                        Hediff oldT = tp.health.hediffSet.GetFirstHediffOfDef(od);
                        if (oldT != null) tp.health.RemoveHediff(oldT);
                    }
                    if (tp.health.hediffSet.GetFirstHediffOfDef(targetTerrain) == null)
                    {
                        tp.health.AddHediff(HediffMaker.MakeHediff(targetTerrain, tp, null), null, null, null);
                    }
                }
            }
            if (caster.Spawned)
            {
                FleckMaker.ThrowLightningGlow(caster.Position.ToVector3Shifted(), map, 2.2f);
                PKC_UI.ThrowText(caster.Position.ToVector3Shifted(), map, banner, color, 2.4f);
            }
        }

        private bool HasAnyNegativeStatusHediff(Pawn p)
        {
            return PokemonStatusHelper.HasMajorStatus(p);
        }

        public bool RemoveNegativeStatusHediff(Pawn p)
        {
            return PokemonStatusHelper.CureMajorStatuses(p, onlyOne: true);
        }

        private void RunSpecialtyResourceProduction(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Dead || pawn.Downed) return;
            string sk = this.Props.speciesKey ?? "";
            if (sk == "combee" || sk == "vespiquen")
            {
                if (PokemonDefOf.PKC_BerryJuice != null)
                {
                    Thing juice = ThingMaker.MakeThing(PokemonDefOf.PKC_BerryJuice, null);
                    juice.stackCount = 2;
                    GenPlace.TryPlaceThing(juice, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                    PKC_UI.Message(string.Format("{0} 辛勤采酿了 2 份【{1}】！", pawn.LabelShortCap, juice.LabelCap),
                        juice, MessageTypeDefOf.PositiveEvent, false);
                }
            }
            else if (sk == "tropius")
            {
                if (PokemonDefOf.PKC_SitrusBerry != null)
                {
                    Thing sb = ThingMaker.MakeThing(PokemonDefOf.PKC_SitrusBerry, null);
                    sb.stackCount = 2;
                    GenPlace.TryPlaceThing(sb, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
                if (PokemonDefOf.PKC_OranBerry != null)
                {
                    Thing ob = ThingMaker.MakeThing(PokemonDefOf.PKC_OranBerry, null);
                    ob.stackCount = 3;
                    GenPlace.TryPlaceThing(ob, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
                PKC_UI.Message(string.Format("{0} 摇晃脖颈结出了新鲜文柚果与橙橙果！", pawn.LabelShortCap),
                    pawn, MessageTypeDefOf.PositiveEvent, false);
            }
            else if (sk == "torkoal" || sk == "magcargo" || sk == "coalossal")
            {
                ThingDef chemDef = DefDatabase<ThingDef>.GetNamed("Chemfuel", false);
                if (chemDef != null)
                {
                    Thing fuel = ThingMaker.MakeThing(chemDef, null);
                    fuel.stackCount = 10;
                    GenPlace.TryPlaceThing(fuel, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                    PKC_UI.Message(string.Format("{0} 通过体内熔岩炉芯干馏出了 10 份化合燃料！", pawn.LabelShortCap),
                        fuel, MessageTypeDefOf.PositiveEvent, false);
                }
            }

            float fossilChance = (GameComponent_RimPoke.Instance != null && GameComponent_RimPoke.Instance.IsItemDropSandwichActive)
                ? 0.32f : 0.18f;
            if ((this.HasType("岩石") || this.HasType("地面")) && Rand.Chance(fossilChance))
            {
                string fossilDef = PokemonExpandedItemCatalog.PickRandomFossilDefName();
                ThingDef fTd = DefDatabase<ThingDef>.GetNamed(fossilDef, false);
                if (fTd != null)
                {
                    Thing fossil = ThingMaker.MakeThing(fTd, null);
                    GenPlace.TryPlaceThing(fossil, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                    PKC_UI.Message(string.Format("地质嗅觉发威！{0} 在营地旁刨土寻获了 1 块远古化石【{1}】！", pawn.LabelShortCap, fossil.LabelCap),
                        fossil, MessageTypeDefOf.PositiveEvent, false);
                }
            }
            RimPokeMechanics.TickSpecialtyItemProduction(pawn, this);
        }

        private void RunPickupGift(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null) return;
            ThingDef[] pool = new ThingDef[]
            {
                PokemonDefOf.PKC_OranBerry,
                PokemonDefOf.PKC_SitrusBerry,
                PokemonDefOf.PKC_PokeBall,
                PokemonDefOf.PKC_GreatBall,
                PokemonDefOf.PKC_UltraBall,
                PokemonDefOf.PKC_RareCandy,
                PokemonDefOf.PKC_Nugget,
                PokemonDefOf.PKC_HeartScale
            };
            bool dropSand = GameComponent_RimPoke.Instance != null && GameComponent_RimPoke.Instance.IsItemDropSandwichActive;
            int rolls = dropSand ? 2 : 1;
            for (int r = 0; r < rolls; r++)
            {
                int roll = Rand.Range(0, 100);
                ThingDef pick = roll < 30 ? pool[0]
                    : (roll < 55 ? pool[1]
                    : (roll < 75 ? pool[2]
                    : (roll < 86 ? pool[3]
                    : (roll < 93 ? pool[4]
                    : (roll < 97 ? pool[5]
                    : (roll < 99 ? pool[6] : pool[7]))))));
                if (pick != null)
                {
                    Thing item = ThingMaker.MakeThing(pick, null);
                    GenPlace.TryPlaceThing(item, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                    PKC_UI.Message(
                        string.Format("【捡拾特性】{0} 蹦蹦跳跳地带回了 1 个【{1}】{2}！", pawn.LabelShortCap, item.LabelCap, dropSand && r > 0 ? "（掉落力三明治加成）" : ""),
                        item,
                        MessageTypeDefOf.PositiveEvent,
                        false
                    );
                }
            }
        }

        public void AddExperience(int amount, bool notifyLevelUp)
        {
            if (amount <= 0)
            {
                return;
            }
            amount = Math.Max(1, Mathf.RoundToInt(amount * RimPokeMod.Settings.expMultiplier));
            if (GameComponent_RimPoke.Instance != null && GameComponent_RimPoke.Instance.IsExpSandwichActive)
            {
                amount = Math.Max(1, Mathf.RoundToInt(amount * 1.50f));
            }
            if (this.HasRimTrait("聪慧过人"))
            {
                amount = Math.Max(1, Mathf.RoundToInt(amount * 1.45f));
            }
            if (this.level <= 0)
            {
                this.level = Math.Max(1, this.Props.baseLevel);
            }
            int prevLevel = this.level;
            this.xp += amount;
            bool leveled = false;
            while (this.xp >= this.XpToNextLevel && this.level < 100)
            {
                this.xp -= this.XpToNextLevel;
                this.level++;
                leveled = true;
            }
            Pawn pawn = this.parent as Pawn;
            if (pawn != null && pawn.Faction == Faction.OfPlayer && pawn.Spawned && pawn.Map != null
                && pawn.playerSettings != null && pawn.playerSettings.Master != null)
            {
                Pawn expMaster = pawn.playerSettings.Master;
                if (!expMaster.Dead && !expMaster.Downed && expMaster.Spawned && expMaster.Map == pawn.Map
                    && expMaster.skills != null && expMaster.Position.DistanceToSquared(pawn.Position) <= 324f)
                {
                    expMaster.skills.Learn(SkillDefOf.Animals, 16f, false);
                    if (pawn.Drafted || (pawn.mindState != null && pawn.mindState.enemyTarget != null))
                    {
                        expMaster.skills.Learn(SkillDefOf.Shooting, 8f, false);
                        expMaster.skills.Learn(SkillDefOf.Melee, 8f, false);
                    }
                }
            }
            if (leveled && pawn != null && !pawn.Dead)
            {
                this.SyncLevelGrowthHediff(pawn);
                this.SyncLearnedAbilities(pawn, true, prevLevel);
            }
            if (leveled && notifyLevelUp && pawn != null && pawn.Spawned)
            {
                if (pawn.Map != null)
                {
                    PokemonVfxHelper.SpawnLevelUpVisual(pawn.Map, pawn.DrawPos);
                }
                this.TriggerJoyAnim(0.55f);
                PKC_UI.Message(
                    string.Format("{0} 升到了 Lv.{1}！", pawn.LabelShortCap, this.level),
                    pawn,
                    MessageTypeDefOf.PositiveEvent,
                    false
                );
            }
            if (!this.notifiedReadyToEvolve && !this.IsEverstoneEffective() && pawn != null && pawn.Spawned && pawn.Faction == Faction.OfPlayer)
            {
                List<PokemonLevelEvolution> evos = this.GetAllLevelEvolutions();
                for (int i = 0; i < evos.Count; i++)
                {
                    if (this.level >= evos[i].requiredLevel)
                    {
                        this.notifiedReadyToEvolve = true;
                        PKC_UI.Message(
                            string.Format("{0} 已达到 Lv.{1}，可以点击进化按钮进化为 {2}！",
                                pawn.LabelShortCap, evos[i].requiredLevel, evos[i].targetLabel),
                            pawn,
                            MessageTypeDefOf.PositiveEvent,
                            true
                        );
                        break;
                    }
                }
            }
        }

        private void TriggerCampSpecialtyAura(Pawn pawn)
        {
            Map map = pawn.Map;
            if (map == null)
            {
                return;
            }

            RimPokeMechanics.TickAttributeColonyEcology(pawn, this, Find.TickManager.TicksGame);

            if (this.HasType("水"))
            {
                List<Thing> firesToFix = new List<Thing>();
                foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, 3.5f, true))
                {
                    if (!cell.InBounds(map))
                    {
                        continue;
                    }
                    List<Thing> things = cell.GetThingList(map);
                    for (int i = 0; i < things.Count; i++)
                    {
                        if (things[i] is Fire)
                        {
                            firesToFix.Add(things[i]);
                        }
                    }
                }
                for (int i = 0; i < firesToFix.Count && i < 2; i++)
                {
                    Fire fire = firesToFix[i] as Fire;
                    if (fire != null && !fire.Destroyed)
                    {
                        fire.fireSize -= 0.6f;
                        if (fire.fireSize <= 0.1f)
                        {
                            fire.Destroy(DestroyMode.Vanish);
                        }
                    }
                }
            }

            bool isHealer = !string.IsNullOrEmpty(this.Props.workSpecialty) && this.Props.workSpecialty.Contains("医疗");
            if ((isHealer || this.Props.isLegendary) && PokemonDefOf.PKC_HerbRecovery != null)
            {
                foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, 4.5f, true))
                {
                    if (!cell.InBounds(map))
                    {
                        continue;
                    }
                    List<Thing> things = cell.GetThingList(map);
                    for (int i = 0; i < things.Count; i++)
                    {
                        Pawn ally = things[i] as Pawn;
                        if (ally == null || ally.Dead || ally.Faction != Faction.OfPlayer)
                        {
                            continue;
                        }
                        if (isHealer && ally.health != null && ally.health.hediffSet != null && ally.health.hediffSet.HasNaturallyHealingInjury())
                        {
                            if (ally.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
                            {
                                Hediff h = HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, ally, null);
                                ally.health.AddHediff(h, null, null, null);
                            }
                        }
                        else if (this.Props.isLegendary && ally.RaceProps.Humanlike && PokemonDefOf.PKC_GymGlory != null
                            && ally.health != null && ally.health.hediffSet != null
                            && ally.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_GymGlory) == null)
                        {
                            ally.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_GymGlory, ally, null), null, null, null);
                        }
                    }
                }
            }
        }

        public string CheckStoneEvolutionUnmetReason(Pawn pawn, PokemonStoneEvolution evo)
        {
            if (pawn == null || evo == null) return "";
            if (this.IsEverstoneEffective())
            {
                return "已佩戴「不变之石」，进化已被抑制。";
            }
            if (!string.IsNullOrEmpty(evo.requiredGender))
            {
                Gender needG = evo.requiredGender == "male" ? Gender.Male : (evo.requiredGender == "female" ? Gender.Female : Gender.None);
                if (needG != Gender.None && pawn.gender != needG)
                {
                    return needG == Gender.Male ? "需要雄性个体才可触发此道具进化" : "需要雌性个体才可触发此道具进化";
                }
            }
            if (!string.IsNullOrEmpty(evo.requiredTimeOfDay) && pawn.Map != null)
            {
                int hour = GenLocalDate.HourInteger(pawn.Map);
                if (evo.requiredTimeOfDay == "day" && (hour < 6 || hour >= 19))
                    return "需要在白天时段(06~18时)使用该进化道具";
                if (evo.requiredTimeOfDay == "night" && (hour >= 6 && hour < 19))
                    return "需要在夜晚时段(19~05时)使用该进化道具";
            }
            return "";
        }

        private bool HasLearnedMoveType(Pawn pawn, string typeZh)
        {
            if (pawn == null || pawn.abilities == null || string.IsNullOrEmpty(typeZh)) return false;
            List<Ability> abs = pawn.abilities.AllAbilitiesForReading;
            for (int i = 0; i < abs.Count; i++)
            {
                Ability ab = abs[i];
                if (ab == null || ab.def == null || ab.def.comps == null) continue;
                for (int ci = 0; ci < ab.def.comps.Count; ci++)
                {
                    CompProperties_AbilityPokemonMove mp = ab.def.comps[ci] as CompProperties_AbilityPokemonMove;
                    if (mp != null && string.Equals(mp.moveType, typeZh, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public string CheckLevelEvolutionUnmetReason(Pawn pawn, PokemonLevelEvolution evo)
        {
            if (pawn == null || evo == null) return "";
            if (this.IsEverstoneEffective())
            {
                return "已佩戴「不变之石」，进化已被抑制。";
            }
            List<string> missing = new List<string>();
            if (evo.requiredFriendship > 0 && this.friendship < evo.requiredFriendship)
            {
                missing.Add(string.Format("亲密度≥{0}(当前{1})", evo.requiredFriendship, this.friendship));
            }
            if (!string.IsNullOrEmpty(evo.requiredTimeOfDay) && pawn.Map != null)
            {
                int hour = GenLocalDate.HourInteger(pawn.Map);
                if (evo.requiredTimeOfDay == "day" && (hour < 6 || hour >= 19)) missing.Add("需白天(06~18时)");
                else if (evo.requiredTimeOfDay == "night" && (hour >= 6 && hour < 19)) missing.Add("需夜晚(19~05时)");
                else if (evo.requiredTimeOfDay == "dusk" && (hour < 17 || hour > 20)) missing.Add("需黄昏(17~20时)");
            }
            if (!string.IsNullOrEmpty(evo.requiredGender))
            {
                Gender needG = evo.requiredGender == "male" ? Gender.Male : (evo.requiredGender == "female" ? Gender.Female : Gender.None);
                if (needG != Gender.None && pawn.gender != needG)
                {
                    missing.Add(needG == Gender.Male ? "需雄性个体" : "需雌性个体");
                }
            }
            if (!string.IsNullOrEmpty(evo.requiredMoveDefName))
            {
                AbilityDef needAd = DefDatabase<AbilityDef>.GetNamed(evo.requiredMoveDefName, false);
                if (needAd != null && (pawn.abilities == null || pawn.abilities.GetAbility(needAd, false) == null))
                {
                    missing.Add(string.Format("需学会招式【{0}】", needAd.label));
                }
            }
            if (!string.IsNullOrEmpty(evo.requiredMoveType) && !this.HasLearnedMoveType(pawn, evo.requiredMoveType))
            {
                missing.Add(string.Format("需掌握{0}系招式", evo.requiredMoveType));
            }
            if (evo.requireRain && pawn.Map != null)
            {
                bool raining = pawn.Map.weatherManager != null && pawn.Map.weatherManager.curWeather != null && pawn.Map.weatherManager.curWeather.rainRate > 0.1f;
                if (!raining) missing.Add("需地图处于下雨天气");
            }
            if (evo.physicalStatCmp != -99)
            {
                float phyAtk = this.GetEffectiveAttackPowerScore(true);
                float phyDef = this.GetEffectiveDefensePowerScore(true);
                if (evo.physicalStatCmp > 0 && phyAtk <= phyDef + 1f) missing.Add("需当前物攻高于物防");
                else if (evo.physicalStatCmp < 0 && phyDef <= phyAtk + 1f) missing.Add("需当前物防高于物攻");
                else if (evo.physicalStatCmp == 0 && Math.Abs(phyAtk - phyDef) > 8f) missing.Add("需物攻与物防接近均衡");
            }
            if (!string.IsNullOrEmpty(evo.requiredAllyDefName) && pawn.Map != null)
            {
                bool foundAlly = false;
                IReadOnlyList<Pawn> mapPawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < mapPawns.Count; i++)
                {
                    if (mapPawns[i] != null && !mapPawns[i].Dead && mapPawns[i] != pawn && mapPawns[i].def.defName == evo.requiredAllyDefName)
                    {
                        foundAlly = true;
                        break;
                    }
                }
                if (!foundAlly)
                {
                    ThingDef td = DefDatabase<ThingDef>.GetNamed(evo.requiredAllyDefName, false);
                    missing.Add(string.Format("需己方营地同伴中有【{0}】", td != null ? td.label : evo.requiredAllyDefName));
                }
            }
            if (!string.IsNullOrEmpty(evo.requiredAllyType) && pawn.Map != null)
            {
                bool foundType = false;
                IReadOnlyList<Pawn> mapPawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < mapPawns.Count; i++)
                {
                    Pawn ally = mapPawns[i];
                    if (ally != null && !ally.Dead && ally != pawn)
                    {
                        CompPokemon ac = ally.TryGetComp<CompPokemon>();
                        if (ac != null && ac.HasType(evo.requiredAllyType))
                        {
                            foundType = true;
                            break;
                        }
                    }
                }
                if (!foundType) missing.Add(string.Format("需营地同伴中有【{0}】属性宝可梦", evo.requiredAllyType));
            }
            return missing.Count > 0 ? string.Join("；", missing.ToArray()) : "";
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            Pawn pawn = this.parent as Pawn;
            if (pawn != null && pawn.Spawned && !pawn.Dead && !pawn.Downed && pawn.Faction == Faction.OfPlayer)
            {
                // 1. 等级进化按钮（完整尊重不变之石与官方多维度进化条件）
                List<PokemonLevelEvolution> evos = this.GetAllLevelEvolutions();
                for (int i = 0; i < evos.Count; i++)
                {
                    PokemonLevelEvolution evo = evos[i];
                    if (this.EffectiveLevel >= evo.requiredLevel)
                    {
                        string targetDef = evo.targetDefName;
                        string targetLbl = evo.targetLabel;
                        string condDesc = string.IsNullOrEmpty(evo.conditionSummary) ? string.Format("Lv.{0}", evo.requiredLevel) : evo.conditionSummary;
                        Command_Action cmd = new Command_Action();
                        cmd.defaultLabel = PKC_L10n.Display(string.Format("进化为 {0}", targetLbl));
                        cmd.defaultDesc = PKC_L10n.Display(string.Format("官方进化条件：{0}。点击立即进化为 {1}！", condDesc, targetLbl));
                        cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/EvolveIcon", false);
                        if (this.IsEverstoneEffective())
                        {
                            PKC_UI.Disable(cmd, "已佩戴「不变之石」，进化已被抑制。");
                        }
                        else
                        {
                            string condReason = this.CheckLevelEvolutionUnmetReason(pawn, evo);
                            if (!string.IsNullOrEmpty(condReason))
                            {
                                PKC_UI.Disable(cmd, condReason);
                            }
                        }
                        cmd.action = delegate
                        {
                            PokemonUtility.TryEvolvePawn(pawn, targetDef, targetLbl);
                        };
                        yield return cmd;
                    }
                }

                int now = Find.TickManager.TicksGame;

                bool strictBlocked = RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn);
                bool reqItem = RimPokeMod.Settings.requireItemForMegaAndZ;

                // 2. Mega 超级进化（47 物种完全体，支持 X / Y 分支）
                List<MegaFormInfo> megaForms = PokemonGimmickHelper.GetMegaForms(this.Props.speciesKey);
                if (megaForms != null && megaForms.Count > 0)
                {
                    Command_Action megaCmd = new Command_Action();
                    megaCmd.defaultLabel = PKC_L10n.Display(megaForms.Count > 1 ? "Mega进化 (X/Y)" : "Mega 超级进化");
                    megaCmd.defaultDesc = PKC_L10n.Display("突破界限释放超级进化辉光！使移速、命中、闪避、官方Mega特性与元素战力大幅暴涨（持续约半日）。");
                    megaCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/MegaIcon", false);
                    if (now < this.nextMegaTick)
                    {
                        float hrs = (this.nextMegaTick - now) / 2500f;
                        PKC_UI.Disable(megaCmd, string.Format("超级进化冷却中（{0:F1} 小时）。", hrs));
                    }
                    else if (strictBlocked)
                    {
                        PKC_UI.Disable(megaCmd, "已启用互斥规则：该宝可梦已处于另一历代爆发状态。");
                    }
                    else if (reqItem && !string.Equals(this.heldItemDefName, "PKC_MegaStone", StringComparison.Ordinal))
                    {
                        PKC_UI.Disable(megaCmd, "硬核规则：需要先让该宝可梦携带【超级进化石】。");
                    }
                    megaCmd.action = delegate
                    {
                        if (megaForms.Count > 1)
                        {
                            List<FloatMenuOption> mOpts = new List<FloatMenuOption>();
                            for (int mi = 0; mi < megaForms.Count; mi++)
                            {
                                MegaFormInfo form = megaForms[mi];
                                mOpts.Add(new FloatMenuOption(
                                    string.Format("{0}（特性：{1}）", form.label, form.megaAbility),
                                    delegate { this.ActivateMegaEvolution(pawn, form.formId); }));
                            }
                            Find.WindowStack.Add(PKC_UI.FloatMenu(mOpts));
                        }
                        else
                        {
                            this.ActivateMegaEvolution(pawn, megaForms[0].formId);
                        }
                    };
                    yield return megaCmd;
                }

                // 2.01 历代特殊觉醒（原始回归 / 究极爆发 / 羁绊变身）
                string spAwaken = PokemonGimmickHelper.GetSpecialAwakenKind(this.Props.speciesKey);
                if (!string.IsNullOrEmpty(spAwaken))
                {
                    Command_Action spCmd = new Command_Action();
                    spCmd.defaultLabel = PKC_L10n.Display(spAwaken == "battle_bond" ? "羁绊变身"
                        : (spAwaken == "ultra_necrozma" ? "究极爆发" : "原始回归"));
                    spCmd.defaultDesc = PKC_L10n.Display("释放专属传说/羁绊共鸣形态！大幅强化全面属性、觉醒专属能力并引发对应天地异象。");
                    spCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PrimalIcon", false);
                    if (now < this.nextPrimalTick)
                    {
                        float hrsP = (this.nextPrimalTick - now) / 2500f;
                        PKC_UI.Disable(spCmd, string.Format("觉醒冷却中（{0:F1} 小时）。", hrsP));
                    }
                    else if (strictBlocked)
                    {
                        PKC_UI.Disable(spCmd, "已启用互斥规则：该宝可梦已处于另一历代爆发状态。");
                    }
                    spCmd.action = delegate { this.ActivateSpecialForm(pawn, false); };
                    yield return spCmd;
                }

                // 2.02 全物种通用：极巨化 / 超极巨化
                bool isGMaxSpecies = PokemonGimmickHelper.CanGigantamax(this.Props.speciesKey);
                Command_Action dmaxCmd = new Command_Action();
                dmaxCmd.defaultLabel = PKC_L10n.Display(isGMaxSpecies ? "★超极巨化" : "极巨化");
                dmaxCmd.defaultDesc = PKC_L10n.Display(isGMaxSpecies
                    ? "释放超极巨化能量！体型巨幅膨胀、获得厚重极巨护盾、全攻击威力+38%并触发超极巨专属毁灭特效！"
                    : "释放极巨化能量！体型膨胀至1.85×、获得极巨护盾与全抗性提升，施放技能自动触发18属性极巨场域效果！");
                dmaxCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/DynamaxIcon", false);
                if (now < this.nextDynamaxTick)
                {
                    float hrsD = (this.nextDynamaxTick - now) / 2500f;
                    PKC_UI.Disable(dmaxCmd, string.Format("极巨能量恢复中（{0:F1} 小时）。", hrsD));
                }
                else if (strictBlocked)
                {
                    PKC_UI.Disable(dmaxCmd, "已启用互斥规则：该宝可梦已处于另一历代爆发状态。");
                }
                dmaxCmd.action = delegate { this.ActivateDynamax(pawn); };
                yield return dmaxCmd;

                // 2.03 全物种通用：Z 必杀招式（含 13 种专属 Z + 18 属性通用 Z）
                ZMoveSpecInfo zSpec = PokemonGimmickHelper.GetZMoveSpec(pawn, this);
                Command_Action zCmd = new Command_Action();
                zCmd.defaultLabel = PKC_L10n.Display("Z招式:" + zSpec.moveName);
                zCmd.defaultDesc = PKC_L10n.Display(string.Format("施放必中·破防 Z 必杀技【{0}】（{1}系，45%穿透守住！携带 Z手环威力+18%且冷却-25%）。",
                    zSpec.moveName, zSpec.moveType));
                zCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ZMoveIcon", false);
                if (now < this.nextZMoveTick)
                {
                    float hrsZ = (this.nextZMoveTick - now) / 2500f;
                    PKC_UI.Disable(zCmd, string.Format("Z力量积蓄中（{0:F1} 小时）。", hrsZ));
                }
                else if (reqItem && !string.Equals(this.heldItemDefName, "PKC_ZRing", StringComparison.Ordinal))
                {
                    PKC_UI.Disable(zCmd, "硬核规则：需要先让该宝可梦装备【Z 强力手环】。");
                }
                zCmd.action = delegate
                {
                    if (zSpec.specialTag == "extreme_evoboost")
                    {
                        PokemonGimmickHelper.ExecuteZMove(pawn, new LocalTargetInfo(pawn));
                        return;
                    }
                    TargetingParameters ztp = new TargetingParameters();
                    ztp.canTargetLocations = true;
                    ztp.canTargetPawns = true;
                    ztp.canTargetSelf = false;
                    ztp.validator = delegate(TargetInfo targ)
                    {
                        return pawn.Map != null && targ.Cell.InBounds(pawn.Map) && !targ.Cell.Fogged(pawn.Map)
                            && (targ.Cell - pawn.Position).LengthHorizontalSquared <= 22f * 22f;
                    };
                    Find.Targeter.BeginTargeting(ztp, delegate(LocalTargetInfo chosen)
                    {
                        if (!pawn.Dead && pawn.Spawned)
                        {
                            PokemonGimmickHelper.ExecuteZMove(pawn, chosen);
                        }
                    }, null, null, null, false);
                };
                yield return zCmd;

                // 2.04 无损合体解除按钮（仅合体状态显示）
                if (this.fusedPartnerId > 0)
                {
                    Command_Action unfuseCmd = new Command_Action();
                    unfuseCmd.defaultLabel = PKC_L10n.Display("解除合体");
                    unfuseCmd.defaultDesc = PKC_L10n.Display(string.Format("立即解除【{0}】的合体状态，将副体宝可梦完好无损地释放回身旁。",
                        PokemonSpecialFormHelper.GetFormLabel(this.fusedFormId)));
                    unfuseCmd.icon = ContentFinder<Texture2D>.Get("Things/Item/RimPoke/DNASplicers", false);
                    unfuseCmd.action = delegate
                    {
                        PokemonFusionAndFormsHelper.TrySeparateFusion(pawn, pawn.Map, pawn.Position, false);
                    };
                    yield return unfuseCmd;
                }

                // 2.1 全物种通用：太晶化爆发
                Command_Action teraCmd = new Command_Action();
                teraCmd.defaultLabel = PKC_L10n.Display(string.Format("太晶化：{0}系", this.GetTeraType()));
                teraCmd.defaultDesc = PKC_L10n.Display(string.Format("释放当前【{0}系】太晶爆发共鸣（全物种可用）！将防御属性暂时转为单太晶属性，同时施展同属性招式获得超级本系伤害加成（约半日）。", this.GetTeraType()));
                teraCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/TeraIcon", false);
                if (now < this.nextTeraTick)
                {
                    float hrsT = (this.nextTeraTick - now) / 2500f;
                    PKC_UI.Disable(teraCmd, string.Format("太晶能量积蓄中（{0:F1} 小时）。", hrsT));
                }
                else if (strictBlocked)
                {
                    PKC_UI.Disable(teraCmd, "已启用互斥规则：该宝可梦已处于另一历代爆发状态。");
                }
                teraCmd.action = delegate
                {
                    this.ActivateTerastallize(pawn);
                };
                yield return teraCmd;

                // 2.2 宝可梦编队管理器（支持多个编队）
                Command_Action squadCmd = new Command_Action();
                squadCmd.defaultLabel = PKC_L10n.Display("宝可梦编队");
                squadCmd.defaultDesc = PKC_L10n.Display("打开宝可梦编队调度窗口：可创建多个编队，支持全队框选、一键收球/放球及全队姿态切换。");
                squadCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/SquadIcon", false);
                squadCmd.action = delegate
                {
                    if (pawn.Map != null)
                    {
                        Find.WindowStack.Add(new Dialog_PokemonSquad(pawn.Map));
                    }
                };
                yield return squadCmd;

                // 3. 营地自动工作开关
                Command_Toggle workToggle = new Command_Toggle();
                workToggle.defaultLabel = PKC_L10n.Display(this.autoWorkEnabled ? "营地工作：开启" : "营地工作：暂停");
                workToggle.defaultDesc = PKC_L10n.Display("开启后宝可梦空闲时会自动帮忙灭火、救治伤员、收获成熟作物、开采指定矿脉或砍伐指定树木。");
                workToggle.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/WorkIcon", false);
                workToggle.isActive = delegate { return this.autoWorkEnabled; };
                workToggle.toggleAction = delegate { this.autoWorkEnabled = !this.autoWorkEnabled; };
                yield return workToggle;

                // 3.1 训练家战术姿态切换
                Command_Action stanceCmd = new Command_Action();
                stanceCmd.defaultLabel = PKC_L10n.Display("姿态：" + this.GetCombatStanceLabel());
                stanceCmd.defaultDesc = PKC_L10n.Display("点击循环切换战术姿态：【主动迎敌】自由索敌；【跟随主人】时刻贴身护卫训练家；【坚守阵地】守在选定阵位当作炮台远程支援！");
                stanceCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/StanceIcon", false);
                stanceCmd.action = delegate
                {
                    this.combatStance = (this.combatStance + 1) % 3;
                    if (this.combatStance == 2 && (!this.holdPosition.IsValid || !this.holdPosition.InBounds(pawn.Map)))
                    {
                        this.holdPosition = pawn.Position;
                    }
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "姿态·" + this.GetCombatStanceLabel(), new Color(0.75f, 0.90f, 1.0f), 2.1f);
                };
                yield return stanceCmd;

                // 3.1b 智能 AI 战术模板切换
                Command_Action tacticCmd = new Command_Action();
                tacticCmd.defaultLabel = PKC_L10n.Display("AI战术：" + PokemonAiTacticHelper.GetLabel(this.aiTacticPreset));
                tacticCmd.defaultDesc = PKC_L10n.Display(PokemonAiTacticHelper.GetDesc(this.aiTacticPreset) + "\n（点击依次切换：全力输出 → 强化起手 → 异常控场 → 团队辅助）");
                tacticCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/TeraIcon", false);
                tacticCmd.action = delegate
                {
                    this.aiTacticPreset = (this.aiTacticPreset + 1) % PokemonAiTacticHelper.TacticCount;
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "AI战术·" + PokemonAiTacticHelper.GetLabel(this.aiTacticPreset), new Color(0.88f, 0.78f, 1.0f), 2.1f);
                };
                yield return tacticCmd;

                // 3.1c 肉盾铁壁援护姿态开关
                Command_Toggle guardToggle = new Command_Toggle();
                guardToggle.defaultLabel = PKC_L10n.Display(this.tankGuardMode ? "铁壁援护：开启" : "铁壁援护：关闭");
                guardToggle.defaultDesc = PKC_L10n.Display("开启后进入前排援护姿态：自动牵制 6 格内敌方仇恨，并为 6 格内己方宝可梦分担 35% 来袭伤害！");
                guardToggle.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GuardPostIcon", false);
                guardToggle.isActive = delegate { return this.tankGuardMode; };
                guardToggle.toggleAction = delegate
                {
                    this.tankGuardMode = !this.tankGuardMode;
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, this.tankGuardMode ? "开启铁壁援护!" : "关闭铁壁援护", new Color(0.65f, 0.90f, 1.0f), 2.1f);
                };
                yield return guardToggle;

                // 3.2 指令定点移动与驻守
                Command_Action moveCmd = new Command_Action();
                moveCmd.defaultLabel = PKC_L10n.Display("指令移动");
                moveCmd.defaultDesc = PKC_L10n.Display("指挥这只宝可梦立即前往地图指定可通行坐标并切换为【坚守阵地】姿态卡位掩护！");
                moveCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/MoveOrderIcon", false);
                moveCmd.action = delegate
                {
                    TargetingParameters tp = new TargetingParameters();
                    tp.canTargetLocations = true;
                    tp.canTargetSelf = false;
                    tp.validator = delegate(TargetInfo targ)
                    {
                        return pawn.Map != null && targ.Cell.InBounds(pawn.Map) && targ.Cell.Standable(pawn.Map) && !targ.Cell.Fogged(pawn.Map);
                    };
                    Find.Targeter.BeginTargeting(tp, delegate(LocalTargetInfo chosen)
                    {
                        if (pawn.Map != null && chosen.Cell.InBounds(pawn.Map) && chosen.Cell.Standable(pawn.Map))
                        {
                            this.combatStance = 2;
                            this.holdPosition = chosen.Cell;
                            this.assignedWatchPostId = -1;
                            if (pawn.jobs != null)
                            {
                                Job goJob = JobMaker.MakeJob(JobDefOf.Goto, chosen.Cell);
                                pawn.jobs.TryTakeOrderedJob(goJob, JobTag.Misc, false);
                            }
                            PKC_UI.ThrowText(chosen.Cell.ToVector3Shifted(), pawn.Map, "前往指定阵位!", new Color(0.65f, 1.0f, 0.72f), 2.2f);
                        }
                    }, null, null, null, false);
                };
                yield return moveCmd;

                // 3.45 原版宝可梦风格属性面板
                Command_Action summaryCmd = new Command_Action();
                summaryCmd.defaultLabel = PKC_L10n.Display("属性面板");
                summaryCmd.defaultDesc = PKC_L10n.Display("以原版宝可梦风格查看名称、属性、六维、IV/EV、特性、性格与携带道具。");
                summaryCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PokedexIcon", false);
                summaryCmd.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_PokemonSummary(pawn));
                };
                yield return summaryCmd;

                // 3.5 招式列表与升级表管理
                int knownAbCount = pawn.abilities != null ? pawn.abilities.AllAbilitiesForReading.Count : 0;
                Command_Action moveMgrCmd = new Command_Action();
                moveMgrCmd.defaultLabel = PKC_L10n.Display(string.Format("招式管理 ({0})", knownAbCount));
                moveMgrCmd.defaultDesc = PKC_L10n.Display("查看全部已掌握的招式（无限保留绝不遗忘）、自由隐藏或恢复底部技能栏图标，并预览本物种官方逐级升级路线。");
                moveMgrCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/MoveIcon", false);
                moveMgrCmd.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_PokemonMoveManager(pawn));
                };
                yield return moveMgrCmd;

                // 3.6 全营地宝可梦分工表
                Command_Action workOverviewCmd = new Command_Action();
                workOverviewCmd.defaultLabel = PKC_L10n.Display("营地分工表");
                workOverviewCmd.defaultDesc = PKC_L10n.Display("打开全营地宝可梦工单总表（仿环世界 Work Tab），统一开关 13 项原生分工、查看双人共鸣、AI战术、肉盾援护、携带物与活动区管控！");
                workOverviewCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/WorkTableIcon", false);
                workOverviewCmd.action = delegate
                {
                    if (pawn.Map != null)
                    {
                        Find.WindowStack.Add(new Dialog_PokemonWorkOverview(pawn.Map));
                    }
                };
                yield return workOverviewCmd;

                // 3.7 大地图飞空术空投 & 瞬间移动撤回（Lv.30+ 且存在活跃商队）
                if (this.EffectiveLevel >= 30 && PokemonWorldLogisticsHelper.GetPlayerCaravans().Count > 0)
                {
                    if (this.HasType("飞行") || this.HasType("龙"))
                    {
                        Command_Action flyCarCmd = new Command_Action();
                        flyCarCmd.defaultLabel = PKC_L10n.Display("飞空术·商队补给");
                        flyCarCmd.defaultDesc = PKC_L10n.Display("借用这只伙伴的高速飞行能力，从基地向大地图远征商队即时空投粮药或精灵球补给（冷却 12h）。");
                        flyCarCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ExpeditionIcon", false);
                        flyCarCmd.action = delegate
                        {
                            if (pawn.Map != null) PokemonWorldLogisticsHelper.OpenFlyAirdropMenu(pawn.Map, pawn);
                        };
                        yield return flyCarCmd;
                    }
                    if (this.HasType("超能力"))
                    {
                        Command_Action tpCarCmd = new Command_Action();
                        tpCarCmd.defaultLabel = PKC_L10n.Display("瞬间移动·撤回商队");
                        tpCarCmd.defaultDesc = PKC_L10n.Display("借用这只超能力伙伴的空间坐标共振，将危机中的野外远征商队全员瞬间撤回基地（冷却 24h）！");
                        tpCarCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/RecallIcon", false);
                        tpCarCmd.action = delegate
                        {
                            if (pawn.Map != null) PokemonWorldLogisticsHelper.OpenTeleportRecallMenu(pawn.Map, pawn);
                        };
                        yield return tpCarCmd;
                    }
                }

                // 4. 收回精灵球
                Command_Action recallCmd = new Command_Action();
                recallCmd.defaultLabel = PKC_L10n.Display("收回精灵球");
                recallCmd.defaultDesc = PKC_L10n.Display("将这只宝可梦完整收录进便携精灵球物品中，方便远征随身携带或安全避险！");
                recallCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/RecallIcon", false);
                recallCmd.action = delegate
                {
                    if (pawn.Map != null)
                    {
                        Thing_FilledPokeBall.CreateFromPawn(pawn, pawn.Map, pawn.Position);
                    }
                };
                yield return recallCmd;

                if (PokemonRideCatalog.CanGroundRide(this.Props.speciesKey))
                {
                    Command_Toggle rideCmd = new Command_Toggle();
                    rideCmd.defaultLabel = PKC_L10n.Display(PokemonRideHelper.HasRiding(pawn) ? "取消骑乘姿态" : "骑乘姿态");
                    rideCmd.defaultDesc = PKC_L10n.Display("切换可骑乘姿态：移动速度 +1.20，近战闪避 +10%。");
                    rideCmd.icon = ContentFinder<Texture2D>.Get("UI/Gizmos/Types/Ground_icon", false);
                    rideCmd.isActive = delegate { return PokemonRideHelper.HasRiding(pawn); };
                    rideCmd.toggleAction = delegate { PokemonRideHelper.ToggleRiding(pawn); };
                    yield return rideCmd;
                }
                if (PokemonRideCatalog.CanFly(this.Props.speciesKey))
                {
                    Command_Toggle flyCmd = new Command_Toggle();
                    flyCmd.defaultLabel = PKC_L10n.Display(PokemonRideHelper.HasFlying(pawn) ? "取消飞行姿态" : "飞行姿态");
                    flyCmd.defaultDesc = PKC_L10n.Display("切换飞行/空战姿态：移动速度 +1.80，近战闪避 +15%。");
                    flyCmd.icon = ContentFinder<Texture2D>.Get("UI/Gizmos/Types/Flying_icon", false);
                    flyCmd.isActive = delegate { return PokemonRideHelper.HasFlying(pawn); };
                    flyCmd.toggleAction = delegate { PokemonRideHelper.ToggleFlying(pawn); };
                    yield return flyCmd;
                }

                // 5. 放生回归自然（替代屠宰）
                Command_Action releaseCmd = new Command_Action();
                releaseCmd.defaultLabel = PKC_L10n.Display("放生宝可梦");
                releaseCmd.defaultDesc = PKC_L10n.Display("温柔告别并将它放归岛屿大自然（退出己方队伍恢复野生状态）。");
                releaseCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ReleaseIcon", false);
                releaseCmd.action = delegate
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        PKC_L10n.Display(string.Format("确定要温柔放生【{0}】让它回归野外大自然吗？", pawn.LabelShortCap)),
                        delegate
                        {
                            if (!pawn.Dead && pawn.Spawned)
                            {
                                pawn.SetFaction(null, null);
                                if (pawn.playerSettings != null) pawn.playerSettings.Master = null;
                                FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), pawn.Map);
                                PKC_UI.Message(string.Format("{0} 告别了营地，自由回到了大自然中。", pawn.LabelShortCap), pawn, MessageTypeDefOf.NeutralEvent, false);
                            }
                        },
                        true,
                        null,
                        WindowLayer.Dialog
                    ));
                };
                yield return releaseCmd;
            }
            else if (pawn != null && pawn.Spawned && !pawn.Dead && !pawn.Downed && pawn.Faction == null && !pawn.InMentalState && pawn.Map != null)
            {
                ThingDef gDef;
                int gAmt;
                string gLabel;
                if (PokemonWildEcologyHelper.TryGetGentleGatherSpec(this, out gDef, out gAmt, out gLabel))
                {
                    int nowWild = Find.TickManager.TicksGame;
                    Command_Action gatherCmd = new Command_Action();
                    gatherCmd.defaultLabel = PKC_L10n.Display(gLabel);
                    gatherCmd.defaultDesc = PKC_L10n.Display("温和采集（绝不杀生或激怒）：需己方殖民者来到该野生宝可梦 10 格内，可友善获取毛绒、鲜奶、柔丝或营养蛋并增进训兽经验！");
                    gatherCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/WorkIcon", false);
                    if (nowWild < this.nextGentleGatherTick)
                    {
                        float hrs = (this.nextGentleGatherTick - nowWild) / 2500f;
                        PKC_UI.Disable(gatherCmd, string.Format("副产物再生中（还需 {0:F1} 小时）。", hrs));
                    }
                    else if (PokemonWildEcologyHelper.FindNearbyPlayerColonist(pawn, pawn.Map, 10.0f) == null)
                    {
                        PKC_UI.Disable(gatherCmd, "请让任意一名己方殖民者走近至 10 格以内再进行温和采集。");
                    }
                    gatherCmd.action = delegate
                    {
                        PokemonWildEcologyHelper.ExecuteGentleGather(pawn, this);
                    };
                    yield return gatherCmd;
                }
            }
        }

        public void ActivateMegaEvolution(Pawn pawn)
        {
            this.ActivateMegaEvolution(pawn, "");
        }

        public void ActivateMegaEvolution(Pawn pawn, string chosenFormId)
        {
            if (pawn == null || pawn.Dead || PokemonDefOf.PKC_MegaAwakening == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (RimPokeMod.Settings.strictOneGimmickPerPokemon && this.HasAnyActiveGimmick(pawn))
            {
                if (pawn.Spawned && pawn.Map != null)
                {
                    PKC_UI.Message("已启用互斥规则：该宝可梦已处于另一历代爆发状态，无法叠加激活。", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return;
            }
            MegaFormInfo mf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, chosenFormId);
            this.activeMegaFormId = mf != null ? mf.formId : "";
            this.nextMegaTick = Find.TickManager.TicksGame + 25000;
            Hediff oldH = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening);
            if (oldH != null)
            {
                pawn.health.RemoveHediff(oldH);
            }
            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_MegaAwakening, pawn, null), null, null, null);
            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            if (pawn.Spawned && pawn.Map != null)
            {
                if (mf != null && !string.IsNullOrEmpty(mf.weatherTrigger) && pawn.Map.weatherManager != null)
                {
                    WeatherDef wDef = DefDatabase<WeatherDef>.GetNamed(mf.weatherTrigger, false);
                    if (wDef != null)
                    {
                        pawn.Map.weatherManager.TransitionTo(wDef);
                    }
                }
                Vector3 vp = pawn.Position.ToVector3Shifted();
                Color tint = mf != null ? mf.tintColor : new Color(0.95f, 0.55f, 1.0f);
                string formLabel = (mf != null && !string.IsNullOrEmpty(mf.label)) ? mf.label : "Mega 超级进化";
                this.TriggerChargeAnim(0.55f);
                PokemonVfxHelper.SpawnAwakeningBurst(pawn.Map, vp, tint, 1.45f);
                PokemonVfxFrames.SpawnAwakeningFrameVfx(pawn.Map, vp, tint, "mega");
                FleckMaker.ThrowLightningGlow(vp, pawn.Map, 3.0f);
                FleckMaker.ThrowDustPuffThick(vp, pawn.Map, 2.2f, tint);
                PKC_UI.ThrowText(vp, pawn.Map, formLabel + "!", tint, 3.0f);
                PokemonAudio.PlaySfx("MegaAwaken", pawn.Map, pawn.Position);
                PokemonAudio.PlayCry(pawn);
                PKC_UI.Message(string.Format("进化之辉闪耀！{0} 爆发了【{1}】！", pawn.LabelShortCap, formLabel), pawn, MessageTypeDefOf.PositiveEvent, false);
                if (this.GetRawEffectiveAbilityName(pawn) == "复制")
                {
                    this.tracedAbilityName = "";
                    this.tracedAbilityUntilTick = 0;
                    PokemonTraitRuntime.TryTriggerTrace(pawn, this, Find.TickManager.TicksGame);
                }
            }
        }

        public override string CompInspectStringExtra()
        {
            StringBuilder sb = new StringBuilder();
            if (this.isAlpha)
            {
                sb.AppendLine("◆【霸主宝可梦（体型 1.35× · 强力战利品 / 霸主威压）】");
            }
            if (this.isShiny)
            {
                sb.AppendLine("★【闪光宝可梦】");
            }
            if (this.Props.isLegendary)
            {
                sb.AppendLine("【传说 / 幻之宝可梦】");
            }
            else if (this.Props.isRareSpecial)
            {
                sb.AppendLine("【究极异兽 / 悖谬宝可梦】");
            }

            Pawn selfPawn = this.parent as Pawn;
            string actT1;
            string actT2;
            this.GetActiveTypes(selfPawn, out actT1, out actT2);
            string typeStr = string.IsNullOrEmpty(actT2)
                ? actT1
                : string.Format("{0} / {1}", actT1, actT2);

            sb.AppendFormat("属性：{0} | 等级：Lv.{1}（经验 {2}/{3}）",
                typeStr, this.EffectiveLevel, this.xp, this.XpToNextLevel);
            sb.AppendLine();
            sb.AppendFormat("种族值：HP{0} 物攻{1} 物防{2} 特攻{3} 特防{4} 速度{5} | 努力值：{6}/510",
                this.Props.baseHp, this.Props.baseAtk, this.Props.baseDef,
                this.Props.baseSpA, this.Props.baseSpD, this.Props.baseSpe, this.GetTotalEv());
            sb.AppendLine();
            string effAb = this.GetEffectiveAbilityName(selfPawn);
            string rawAb = this.GetRawEffectiveAbilityName(selfPawn);
            bool gasSuppressed = !string.IsNullOrEmpty(rawAb)
                && string.IsNullOrEmpty(effAb)
                && selfPawn != null && selfPawn.Spawned && selfPawn.Map != null
                && PokemonTraitRuntime.HasEnemyGasSuppression(selfPawn, selfPawn.Map);
            string abShow = gasSuppressed
                ? (rawAb + "(被气体压制)")
                : (string.IsNullOrEmpty(effAb) ? "同步" : effAb);
            if (!gasSuppressed && rawAb == "复制" && effAb != "复制")
            {
                abShow = effAb + "(复制)";
            }
            string abSlotTag = (this.abilitySlot == 2 && rawAb == PokemonTraitRuntime.NormalizeAbilityName(this.abilityName)) ? "[隐藏]" : "";
            sb.AppendFormat("性格：{0} | 特性：{1}{2} | 个体：{3}",
                PokemonNatureHelper.GetNatureTag(this.natureName),
                abShow,
                abSlotTag,
                this.GetIvTag());
            sb.AppendLine();
            if (!string.IsNullOrEmpty(this.activeSpecialForm) && this.activeSpecialForm != "normal")
            {
                sb.AppendFormat("专属形态：{0}", PokemonSpecialFormHelper.GetFormLabel(this.activeSpecialForm));
                if (this.fusedPartnerId > 0)
                {
                    GameComponent_RimPoke gcF = GameComponent_RimPoke.Instance;
                    Pawn pt = gcF != null ? gcF.PeekFusedPartner(selfPawn != null ? selfPawn.thingIDNumber : -1) : null;
                    if (pt != null)
                    {
                        sb.AppendFormat("（已无损融合副体：{0}）", pt.LabelShortCap);
                    }
                }
                sb.AppendLine();
            }

            int abCount = (selfPawn != null && selfPawn.abilities != null) ? selfPawn.abilities.AllAbilitiesForReading.Count : 0;
            sb.AppendFormat("亲密度：{0}/255 | 已掌握原生技能：{1} 项（强化+{2}阶）{3}",
                this.friendship,
                abCount,
                this.movePowerTier,
                this.IsEverstoneEffective() ? " [不变之石]" : "");
            sb.AppendLine();
            string heldShow = PokemonHeldItemHelper.GetHeldItemLabel(this.heldItemDefName);
            if (!string.IsNullOrEmpty(this.heldItemDefName) && this.heldItemCooldownUntilTick > Find.TickManager.TicksGame)
            {
                heldShow += string.Format(" [充能 {0:0.0}h]", (this.heldItemCooldownUntilTick - Find.TickManager.TicksGame) / 2500f);
            }
            if (!string.IsNullOrEmpty(this.preferredHeldItemDefName))
            {
                heldShow += " [自动补货]";
            }
            sb.AppendFormat("携带道具：{0} | 姿态：{1} | AI战术：{2} | 太晶：{3}系",
                heldShow,
                this.GetCombatStanceLabel(),
                PokemonAiTacticHelper.GetLabel(this.aiTacticPreset),
                this.GetTeraType());
            if (this.assignedWatchPostId >= 0)
            {
                sb.Append(" [哨位警戒]");
            }
            string synLine = RimPokeMechanics.FormatActiveSynergiesBadge(selfPawn, this);
            if (!string.IsNullOrEmpty(synLine))
            {
                sb.AppendLine();
                sb.AppendFormat("营地双人共鸣：【{0}】", synLine);
            }
            if (selfPawn != null && selfPawn.health != null && selfPawn.health.hediffSet != null)
            {
                List<string> activeGimmicks = new List<string>();
                if (PokemonDefOf.PKC_MegaAwakening != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    MegaFormInfo curMf = PokemonGimmickHelper.FindMegaForm(this.Props.speciesKey, this.activeMegaFormId);
                    activeGimmicks.Add(curMf != null && !string.IsNullOrEmpty(curMf.label) ? curMf.label : "Mega进化");
                }
                if (PokemonDefOf.PKC_Dynamaxed != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    string dynTag = PokemonGimmickHelper.CanGigantamax(this.Props.speciesKey) ? "超极巨化" : "极巨化";
                    activeGimmicks.Add(string.Format("{0}(护盾 {1:0})", dynTag, this.dynamaxShieldHp));
                }
                if (PokemonDefOf.PKC_PrimalAwakening != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
                {
                    activeGimmicks.Add("原始回归");
                }
                if (PokemonDefOf.PKC_UltraBurst != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
                {
                    activeGimmicks.Add("究极爆发");
                }
                if (PokemonDefOf.PKC_BattleBond != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BattleBond) != null)
                {
                    activeGimmicks.Add("羁绊变身");
                }
                if (PokemonDefOf.PKC_Terastallized != null && selfPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized) != null)
                {
                    activeGimmicks.Add(string.Format("太晶({0})", this.GetTeraType()));
                }
                if (activeGimmicks.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendFormat("激活机制：{0}", string.Join(" / ", activeGimmicks.ToArray()));
                }
            }
            sb.AppendLine();
            sb.AppendFormat("环世界词条：{0}", PokemonRimTraitHelper.FormatTraitsLine(this.rimTraits));
            sb.AppendLine();
            sb.AppendFormat("当前启用工种：{0}", PokemonWorkHelper.BuildWorkSummaryForInspect(this));
            sb.AppendLine();
            sb.AppendFormat("下阶升级领悟：{0}", this.GetNextLearnsetPreview());
            if (!string.IsNullOrEmpty(this.Props.workSpecialty))
            {
                sb.AppendLine();
                sb.AppendFormat("营地专精：{0}（自动工作：{1}）",
                    this.Props.workSpecialty,
                    this.autoWorkEnabled ? "开启" : "暂停");
            }

            List<PokemonLevelEvolution> evos = this.GetAllLevelEvolutions();
            if (evos.Count > 0)
            {
                sb.AppendLine();
                List<string> descParts = new List<string>();
                for (int i = 0; i < evos.Count; i++)
                {
                    PokemonLevelEvolution evo = evos[i];
                    string unmet = this.EffectiveLevel >= evo.requiredLevel ? this.CheckLevelEvolutionUnmetReason(this.parent as Pawn, evo) : "";
                    string state = this.EffectiveLevel < evo.requiredLevel
                        ? (string.IsNullOrEmpty(evo.conditionSummary) ? string.Format("Lv.{0}", evo.requiredLevel) : evo.conditionSummary)
                        : (string.IsNullOrEmpty(unmet) ? "可进化" : unmet);
                    descParts.Add(string.Format("{0}({1})", evo.targetLabel, state));
                }
                sb.AppendFormat("进化路线：{0}", string.Join(" / ", descParts.ToArray()));
            }

            if (this.Props.stoneEvolutions != null && this.Props.stoneEvolutions.Count > 0)
            {
                sb.AppendLine();
                List<string> stoneParts = new List<string>();
                for (int i = 0; i < this.Props.stoneEvolutions.Count; i++)
                {
                    PokemonStoneEvolution se = this.Props.stoneEvolutions[i];
                    if (se != null)
                    {
                        stoneParts.Add(se.targetLabel);
                    }
                }
                sb.AppendFormat("道具进化：可使用对应进化道具进化为 {0}", string.Join(" / ", stoneParts.ToArray()));
            }
            return PKC_L10n.Display(sb.ToString());
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            base.PostDestroy(mode, previousMap);
            if (this.animRuntimeTintMat != null)
            {
                UnityEngine.Object.Destroy(this.animRuntimeTintMat);
                this.animRuntimeTintMat = null;
            }
            if (this.animRuntimeTintMats != null)
            {
                for (int i = 0; i < this.animRuntimeTintMats.Length; i++)
                {
                    if (this.animRuntimeTintMats[i] != null)
                    {
                        UnityEngine.Object.Destroy(this.animRuntimeTintMats[i]);
                        this.animRuntimeTintMats[i] = null;
                    }
                }
                this.animRuntimeTintMats = null;
            }
        }
    }

    public static class PokemonUtility
    {
        public static bool TryEvolvePawn(Pawn oldPawn, string targetKindDefName, string targetLabel)
        {
            if (oldPawn == null || oldPawn.Dead || !oldPawn.Spawned || oldPawn.Map == null)
            {
                return false;
            }
            PawnKindDef targetKind = DefDatabase<PawnKindDef>.GetNamed(targetKindDefName, false);
            if (targetKind == null)
            {
                Log.Error("[RimPoke] Missing target PawnKindDef for evolution: " + targetKindDefName);
                return false;
            }

            Map map = oldPawn.Map;
            IntVec3 pos = oldPawn.Position;
            Faction faction = oldPawn.Faction;
            CompPokemon oldComp = oldPawn.TryGetComp<CompPokemon>();
            int oldLevel = oldComp != null ? oldComp.EffectiveLevel : 1;
            bool oldShiny = oldComp != null && oldComp.isShiny;
            string oldNature = oldComp != null ? oldComp.natureName : "";
            int oldFriendship = oldComp != null ? oldComp.friendship : 70;
            int oldMoveTier = oldComp != null ? oldComp.movePowerTier : 0;
            bool oldAutoWork = oldComp == null || oldComp.autoWorkEnabled;
            int oldIv = oldComp != null ? oldComp.ivPotential : 15;
            int oldIvHp = oldComp != null ? oldComp.ivHp : 15;
            int oldIvAtk = oldComp != null ? oldComp.ivAtk : 15;
            int oldIvDef = oldComp != null ? oldComp.ivDef : 15;
            int oldIvSpA = oldComp != null ? oldComp.ivSpA : 15;
            int oldIvSpD = oldComp != null ? oldComp.ivSpD : 15;
            int oldIvSpe = oldComp != null ? oldComp.ivSpe : 15;
            int oldEvHp = oldComp != null ? oldComp.evHp : 0;
            int oldEvAtk = oldComp != null ? oldComp.evAtk : 0;
            int oldEvDef = oldComp != null ? oldComp.evDef : 0;
            int oldEvSpA = oldComp != null ? oldComp.evSpA : 0;
            int oldEvSpD = oldComp != null ? oldComp.evSpD : 0;
            int oldEvSpe = oldComp != null ? oldComp.evSpe : 0;
            int oldAbilitySlot = oldComp != null ? oldComp.abilitySlot : 0;
            string oldAbility = oldComp != null ? oldComp.abilityName : "";
            bool oldEverstone = oldComp != null && oldComp.everstoneActive;
            string oldHeldItem = oldComp != null ? (oldComp.heldItemDefName ?? "") : "";
            bool oldLuxuryBall = oldComp != null && oldComp.caughtInLuxuryBall;
            string oldCaughtBall = oldComp != null ? (oldComp.caughtBallDefName ?? "") : "";
            string oldSpritePath = PokemonVfxHelper.ResolvePawnSouthTexPath(oldPawn, oldComp);
            int oldStance = oldComp != null ? oldComp.combatStance : 0;
            IntVec3 oldHoldPos = oldComp != null ? oldComp.holdPosition : IntVec3.Invalid;
            bool oldAlpha = oldComp != null && oldComp.isAlpha;
            bool oldAlphaLoot = oldComp != null && oldComp.alphaLootDropped;
            string oldTeraType = oldComp != null ? (oldComp.teraType ?? "") : "";
            int oldWatchPostId = oldComp != null ? oldComp.assignedWatchPostId : -1;
            int oldAiTactic = oldComp != null ? oldComp.aiTacticPreset : 0;
            bool oldTankGuard = oldComp != null && oldComp.tankGuardMode;
            string oldPrefItem = oldComp != null ? (oldComp.preferredHeldItemDefName ?? "") : "";
            bool oldAutoHeal = oldComp == null || oldComp.autoHealEnabled;
            int oldDynamaxTick = oldComp != null ? oldComp.nextDynamaxTick : 0;
            int oldZTick = oldComp != null ? oldComp.nextZMoveTick : 0;
            int oldPrimalTick = oldComp != null ? oldComp.nextPrimalTick : 0;
            List<string> savedAiDisabled = new List<string>();
            if (oldComp != null && oldComp.autoCastDisabledAbilities != null) savedAiDisabled.AddRange(oldComp.autoCastDisabledAbilities);
            List<string> savedRimTraits = new List<string>();
            if (oldComp != null && oldComp.rimTraits != null) savedRimTraits.AddRange(oldComp.rimTraits);
            List<string> savedDisabledWork = new List<string>();
            if (oldComp != null && oldComp.disabledWorkKeys != null) savedDisabledWork.AddRange(oldComp.disabledWorkKeys);
            List<string> savedAbilities = new List<string>();
            if (oldComp != null && oldComp.learnedTmAbilities != null)
            {
                savedAbilities.AddRange(oldComp.learnedTmAbilities);
            }
            if (oldPawn.abilities != null)
            {
                List<Ability> oldAbs = oldPawn.abilities.AllAbilitiesForReading;
                for (int i = 0; i < oldAbs.Count; i++)
                {
                    if (oldAbs[i] != null && oldAbs[i].def != null && !savedAbilities.Contains(oldAbs[i].def.defName))
                    {
                        savedAbilities.Add(oldAbs[i].def.defName);
                    }
                }
            }
            List<string> savedEggMoves = new List<string>();
            if (oldComp != null && oldComp.inheritedEggMoves != null)
            {
                savedEggMoves.AddRange(oldComp.inheritedEggMoves);
            }
            List<string> savedHiddenBar = new List<string>();
            if (oldComp != null && oldComp.hiddenBarAbilities != null)
            {
                savedHiddenBar.AddRange(oldComp.hiddenBarAbilities);
            }
            string oldNameLabel = oldPawn.LabelShortCap;
            Name savedName = oldPawn.Name;
            Pawn master = oldPawn.playerSettings != null ? oldPawn.playerSettings.Master : null;

            List<TrainableDef> learnedTrainables = new List<TrainableDef>();
            if (oldPawn.training != null)
            {
                List<TrainableDef> allDefs = DefDatabase<TrainableDef>.AllDefsListForReading;
                for (int i = 0; i < allDefs.Count; i++)
                {
                    TrainableDef td = allDefs[i];
                    if (oldPawn.training.HasLearned(td))
                    {
                        learnedTrainables.Add(td);
                    }
                }
            }

            PawnGenerationRequest req = new PawnGenerationRequest(
                targetKind, faction, PawnGenerationContext.NonPlayer, -1,
                true, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, oldPawn.gender, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn newPawn = PawnGenerator.GeneratePawn(req);
            if (newPawn == null)
            {
                return false;
            }

            if (savedName != null && !savedName.Numerical)
            {
                newPawn.Name = savedName;
            }

            GenSpawn.Spawn(newPawn, pos, map, WipeMode.Vanish);

            if (newPawn.training != null && master != null && !master.Dead)
            {
                // 1.7 requires Obedience to be learned before Master can be set.
                newPawn.training.Train(TrainableDefOf.Tameness, master, true);
                newPawn.training.Train(TrainableDefOf.Obedience, master, true);
            }

            if (newPawn.training != null)
            {
                for (int i = 0; i < learnedTrainables.Count; i++)
                {
                    TrainableDef td = learnedTrainables[i];
                    if (newPawn.training.CanBeTrained(td))
                    {
                        newPawn.training.SetWantedRecursive(td, true);
                        newPawn.training.Train(td, master, true);
                    }
                }
            }

            CompPokemon newComp = newPawn.TryGetComp<CompPokemon>();
            if (newComp != null)
            {
                newComp.level = Math.Max(oldLevel, newComp.Props.baseLevel);
                newComp.isShiny = oldShiny;
                if (!string.IsNullOrEmpty(oldNature)) newComp.natureName = oldNature;
                newComp.friendship = oldFriendship;
                newComp.movePowerTier = oldMoveTier;
                newComp.autoWorkEnabled = oldAutoWork;
                if (oldIv >= 0) newComp.ivPotential = oldIv;
                newComp.ivHp = oldIvHp;
                newComp.ivAtk = oldIvAtk;
                newComp.ivDef = oldIvDef;
                newComp.ivSpA = oldIvSpA;
                newComp.ivSpD = oldIvSpD;
                newComp.ivSpe = oldIvSpe;
                newComp.EnsureSixIvsInitialized(true);
                newComp.evHp = oldEvHp;
                newComp.evAtk = oldEvAtk;
                newComp.evDef = oldEvDef;
                newComp.evSpA = oldEvSpA;
                newComp.evSpD = oldEvSpD;
                newComp.evSpe = oldEvSpe;
                if (!string.IsNullOrEmpty(newComp.Props.ability1))
                {
                    newComp.AssignOfficialAbility(false, oldAbilitySlot >= 0 ? oldAbilitySlot : 0);
                }
                else if (!string.IsNullOrEmpty(oldAbility))
                {
                    newComp.abilityName = oldAbility;
                    newComp.abilitySlot = oldAbilitySlot >= 0 ? oldAbilitySlot : 0;
                }
                newComp.everstoneActive = oldEverstone;
                newComp.heldItemDefName = oldHeldItem;
                newComp.caughtInLuxuryBall = oldLuxuryBall;
                newComp.caughtBallDefName = oldCaughtBall;
                newComp.combatStance = oldStance;
                newComp.holdPosition = oldHoldPos;
                newComp.isAlpha = oldAlpha;
                newComp.alphaLootDropped = oldAlphaLoot;
                newComp.teraType = !string.IsNullOrEmpty(oldTeraType) ? oldTeraType : (newComp.Props.primaryType ?? "一般");
                newComp.assignedWatchPostId = oldWatchPostId;
                newComp.aiTacticPreset = oldAiTactic;
                newComp.tankGuardMode = oldTankGuard;
                newComp.preferredHeldItemDefName = oldPrefItem;
                newComp.autoHealEnabled = oldAutoHeal;
                newComp.nextDynamaxTick = oldDynamaxTick;
                newComp.nextZMoveTick = oldZTick;
                newComp.nextPrimalTick = oldPrimalTick;
                newComp.autoCastDisabledAbilities = savedAiDisabled;
                newComp.rimTraits = savedRimTraits;
                newComp.disabledWorkKeys = savedDisabledWork;
                PokemonHeldItemHelper.SyncHeldItemPassiveHediffs(newPawn, newComp);
                PokemonRimTraitHelper.SyncTraitHediffs(newPawn, newComp);
                newComp.learnedTmAbilities = savedAbilities;
                newComp.inheritedEggMoves = savedEggMoves;
                newComp.hiddenBarAbilities = savedHiddenBar;
                newComp.SyncLevelGrowthHediff(newPawn);

                // 先清空新Pawn生成时可能附带的默认技能，精准还原进化前已学技能 + 新形态进化瞬间领悟技(L0) + 当前等级刚好解锁的技能
                if (newPawn.abilities != null)
                {
                    List<Ability> initAbs = new List<Ability>(newPawn.abilities.AllAbilitiesForReading);
                    for (int ai = 0; ai < initAbs.Count; ai++)
                    {
                        if (initAbs[ai] != null && initAbs[ai].def != null && !savedAbilities.Contains(initAbs[ai].def.defName))
                        {
                            newPawn.abilities.RemoveAbility(initAbs[ai].def);
                        }
                    }
                }

                // 恢复进化前全套招式及蛋招式（绝不遗忘）
                newComp.SyncLearnedAbilities(newPawn, false, newComp.EffectiveLevel - 1);

                // 授予新形态专属「进化瞬间领悟招式 (L0)」
                List<string> evoLearnedLabels = new List<string>();
                PokemonLearnsetDef newLs = PokemonLearnsetCatalog.GetFor(newComp.Props.speciesKey);
                if (newLs != null && newLs.evolutionMoves != null)
                {
                    for (int ei = 0; ei < newLs.evolutionMoves.Count; ei++)
                    {
                        string evoDef = newLs.evolutionMoves[ei];
                        AbilityDef ead = DefDatabase<AbilityDef>.GetNamed(evoDef, false);
                        if (ead != null)
                        {
                            if (!newComp.learnedTmAbilities.Contains(evoDef))
                            {
                                newComp.learnedTmAbilities.Add(evoDef);
                            }
                            if (newPawn.abilities != null && newPawn.abilities.GetAbility(ead, false) == null)
                            {
                                newPawn.abilities.GainAbility(ead);
                                evoLearnedLabels.Add(ead.label);
                            }
                        }
                    }
                }
                if (evoLearnedLabels.Count > 0 && faction == Faction.OfPlayer)
                {
                    PKC_UI.Message(
                        string.Format("进化领悟！{0} 领悟了进化专属招式【{1}】！",
                            string.IsNullOrEmpty(targetLabel) ? newPawn.KindLabel : targetLabel,
                            string.Join("、", evoLearnedLabels.ToArray())),
                        newPawn,
                        MessageTypeDefOf.PositiveEvent,
                        true
                    );
                }

                if (oldShiny && PokemonDefOf.PKC_ShinyAura != null && newPawn.health != null && newPawn.health.hediffSet != null
                    && newPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ShinyAura) == null)
                {
                    newPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ShinyAura, newPawn, null), null, null, null);
                }
                if (oldFriendship >= 180 && PokemonDefOf.PKC_BondBlessing != null && newPawn.health != null && newPawn.health.hediffSet != null
                    && newPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BondBlessing) == null)
                {
                    newPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_BondBlessing, newPawn, null), null, null, null);
                }
                if (oldShiny && newPawn.Drawer != null && newPawn.Drawer.renderer != null)
                {
                    newPawn.Drawer.renderer.SetAllGraphicsDirty();
                }
                GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
                if (gc != null && faction == Faction.OfPlayer)
                {
                    gc.RegisterCaught(newPawn.def.defName, oldShiny);
                    if (oldPawn != null)
                    {
                        gc.ReplacePawnInSquads(oldPawn.thingIDNumber, newPawn.thingIDNumber);
                    }
                }
                if (oldWatchPostId >= 0 && map != null)
                {
                    foreach (Building wp in map.listerBuildings.AllBuildingsColonistOfClass<Building>())
                    {
                        if (wp != null && wp.thingIDNumber == oldWatchPostId)
                        {
                            CompWatchPostGuard wg = wp.TryGetComp<CompWatchPostGuard>();
                            if (wg != null) wg.guardedPokemonId = newPawn.thingIDNumber;
                            break;
                        }
                    }
                }
            }

            Vector3 vpos = pos.ToVector3Shifted();
            string newSpritePath = PokemonVfxHelper.ResolvePawnSouthTexPath(newPawn, newComp);
            float evoScale = Mathf.Clamp((newPawn != null && newPawn.RaceProps != null) ? newPawn.RaceProps.baseBodySize : 1.0f, 1.0f, 2.8f);
            if (newComp != null)
            {
                newComp.TriggerEvoAnim(2.25f);
            }
            PokemonVfxHelper.SpawnEvolutionStageVisual(
                map,
                vpos,
                oldSpritePath,
                newSpritePath,
                new Color(0.85f, 0.94f, 1.0f),
                evoScale,
                newPawn
            );
            FleckMaker.ThrowLightningGlow(vpos, map, 2.2f);
            FleckMaker.ThrowMetaPuff(vpos, map);

            oldPawn.Destroy(DestroyMode.Vanish);

            string shownTarget = string.IsNullOrEmpty(targetLabel) ? newPawn.KindLabel : targetLabel;
            if (faction == Faction.OfPlayer && map != null && PokemonDefOf.PKC_Thought_WitnessEvolution != null && map.mapPawns != null)
            {
                IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                if (colonists != null)
                {
                    for (int ci = 0; ci < colonists.Count; ci++)
                    {
                        Pawn col = colonists[ci];
                        if (col != null && !col.Dead && col.needs != null && col.needs.mood != null
                            && col.needs.mood.thoughts != null && col.needs.mood.thoughts.memories != null)
                        {
                            col.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_WitnessEvolution, null, null);
                        }
                    }
                }
            }

            PKC_UI.Message(
                string.Format("进化成功！{0} 进化成了 {1}（Lv.{2}）！",
                    oldNameLabel, shownTarget, newComp != null ? newComp.EffectiveLevel : oldLevel),
                newPawn,
                MessageTypeDefOf.PositiveEvent,
                true
            );
            return true;
        }
    }
}

