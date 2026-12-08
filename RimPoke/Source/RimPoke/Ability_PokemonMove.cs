using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class Ability_PokemonMove : Ability
    {
        public Ability_PokemonMove()
        {
        }

        public Ability_PokemonMove(Pawn pawn)
            : base(pawn)
        {
        }

        public Ability_PokemonMove(Pawn pawn, Precept sourcePrecept)
            : base(pawn, sourcePrecept)
        {
        }

        public Ability_PokemonMove(Pawn pawn, AbilityDef def)
            : base(pawn, def)
        {
        }

        public Ability_PokemonMove(Pawn pawn, Precept sourcePrecept, AbilityDef def)
            : base(pawn, sourcePrecept, def)
        {
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (this.CanCooldown && this.OnCooldown)
            {
                reason = string.Format("招式冷却中（还需 {0}）", this.CooldownTicksRemaining.ToStringTicksToPeriod(true, false, true, true, false));
                return true;
            }
            if (this.pawn == null || this.pawn.Dead)
            {
                reason = "宝可梦无法行动";
                return true;
            }
            if (this.pawn.Downed)
            {
                reason = "陷入濒死或倒地状态";
                return true;
            }
            if (PokemonDefOf.PKC_Taunted != null && this.pawn.health != null && this.pawn.health.hediffSet != null
                && this.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Taunted) != null)
            {
                CompAbilityEffect_PokemonMove eff = this.CompOfType<CompAbilityEffect_PokemonMove>();
                if (eff != null && string.Equals(eff.Props.moveCategory, "Status", StringComparison.Ordinal))
                {
                    reason = "处于【挑衅】封锁状态，无法使用变化类招式";
                    return true;
                }
            }
            CompPokemon heldCheck = this.pawn.TryGetComp<CompPokemon>();
            if (heldCheck != null && string.Equals(heldCheck.heldItemDefName, "PKC_AssaultVest", StringComparison.Ordinal))
            {
                CompAbilityEffect_PokemonMove effAv = this.CompOfType<CompAbilityEffect_PokemonMove>();
                if (effAv != null && string.Equals(effAv.Props.moveCategory, "Status", StringComparison.Ordinal))
                {
                    reason = "佩戴【突击背心】期间无法使用变化类招式";
                    return true;
                }
            }
            reason = null;
            return false;
        }

        public override bool Activate(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (this.pawn != null && !this.pawn.Dead && PokemonDefOf.PKC_Paralysis != null
                && this.pawn.health != null && this.pawn.health.hediffSet != null
                && this.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null
                && Rand.Chance(0.20f))
            {
                if (this.pawn.Spawned && this.pawn.Map != null)
                {
                    MoteMaker.ThrowText(this.pawn.Position.ToVector3Shifted(), this.pawn.Map, "因麻痹动弹不得!", new Color(1.0f, 0.90f, 0.35f), 2.1f);
                }
                this.StartCooldown(180);
                return false;
            }
            if (this.pawn != null && !this.pawn.Dead && Find.TickManager != null)
            {
                CompPokemon preCp = this.pawn.TryGetComp<CompPokemon>();
                if (preCp != null)
                {
                    int preNow = Find.TickManager.TicksGame;
                    if (preCp.GetRawEffectiveAbilityName(this.pawn) == "复制")
                    {
                        PokemonTraitRuntime.TryTriggerTrace(this.pawn, preCp, preNow);
                    }
                    if (preCp.GetEffectiveAbilityName(this.pawn) == "下载")
                    {
                        PokemonTraitRuntime.TryTriggerDownload(this.pawn, preCp, target.Pawn, preNow);
                    }
                }
            }
            bool ok = base.Activate(target, dest);
            if (!ok || this.pawn == null || this.pawn.Dead)
            {
                return ok;
            }
            CompPokemon cp = this.pawn.TryGetComp<CompPokemon>();
            if (cp == null)
            {
                return ok;
            }

            if (string.Equals(cp.heldItemDefName, "PKC_LeppaBerry", StringComparison.Ordinal)
                && !PokemonTraitRuntime.HasEnemyUnnerve(this.pawn, this.pawn.Map)
                && this.OnCooldown && this.CooldownTicksRemaining >= 600)
            {
                cp.heldItemDefName = "";
                cp.TriggerUnburdenIfApplicable(this.pawn);
                if (this.pawn.abilities != null)
                {
                    List<Ability> allAbs = this.pawn.abilities.AllAbilitiesForReading;
                    for (int i = 0; i < allAbs.Count; i++)
                    {
                        if (allAbs[i] != null)
                        {
                            allAbs[i].ResetCooldown();
                        }
                    }
                }
                if (this.pawn.Spawned && this.pawn.Map != null)
                {
                    MoteMaker.ThrowText(this.pawn.Position.ToVector3Shifted(), this.pawn.Map, "吃下苹野果·技能全刷新!", new Color(1.0f, 0.45f, 0.45f), 2.3f);
                }
            }
            else if (string.Equals(cp.heldItemDefName, "PKC_ChoiceScarf", StringComparison.Ordinal)
                && this.OnCooldown && this.CooldownTicksRemaining > 60)
            {
                int reduced = Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * 0.72f));
                this.StartCooldown(reduced);
            }
            CompAbilityEffect_PokemonMove effMain = this.CompOfType<CompAbilityEffect_PokemonMove>();
            string curActAb = cp.GetEffectiveAbilityName(this.pawn);
            bool isQuickMove = this.def != null && this.def.verbProperties != null && this.def.verbProperties.warmupTime <= 0.15f;
            bool isHealMove = effMain != null && string.Equals(effMain.Props.moveKind, "heal", StringComparison.Ordinal);
            string rawActMoveType = (effMain != null && !string.IsNullOrEmpty(effMain.Props.moveType)) ? effMain.Props.moveType : "一般";
            string actDefName = this.def != null ? (this.def.defName ?? "") : "";
            string actMoveLabel = this.def != null ? (this.def.label ?? "") : "";
            float actDummySkin;
            string actMoveType = PokemonTraitRuntime.ResolveEffectiveMoveType(this.pawn, cp, actDefName, actMoveLabel, rawActMoveType, out actDummySkin);
            bool isStatusOnly = effMain != null && string.Equals(effMain.Props.moveCategory, "Status", StringComparison.Ordinal);
            float traitCdMult = PokemonTraitRuntime.GetCooldownMultiplier(this.pawn, cp, isQuickMove, isHealMove, actMoveType, isStatusOnly);
            if (Math.Abs(traitCdMult - 1.0f) > 0.001f && this.OnCooldown && this.CooldownTicksRemaining > 60)
            {
                int traitCd = Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * traitCdMult));
                this.StartCooldown(traitCd);
            }
            string curAbDefNameCd = this.def != null ? (this.def.defName ?? "") : "";
            Map cdMap = this.pawn.Map;
            if (this.OnCooldown && this.CooldownTicksRemaining > 60 && cdMap != null)
            {
                bool weatherSuppressed = PokemonTraitRuntime.IsWeatherSuppressed(cdMap, this.pawn, null);
                WeatherDef curW = cdMap.weatherManager != null ? cdMap.weatherManager.curWeather : null;
                bool isSunnyDay = !weatherSuppressed && curW != null && curW.rainRate < 0.05f
                    && GenLocalDate.HourInteger(cdMap) >= 7 && GenLocalDate.HourInteger(cdMap) <= 18;
                bool isRainyWeather = !weatherSuppressed && curW != null && curW.rainRate > 0.05f;
                if ((curAbDefNameCd == "PKC_Ab_SolarBeam" || curAbDefNameCd == "PKC_Ab_SolarBlade") && isSunnyDay)
                {
                    this.StartCooldown(Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * 0.65f)));
                    MoteMaker.ThrowText(this.pawn.Position.ToVector3Shifted(), cdMap, "烈日聚能·瞬发冷却!", new Color(1.0f, 0.85f, 0.35f), 2.0f);
                }
                else if (curAbDefNameCd == "PKC_Ab_ElectroShot" && isRainyWeather)
                {
                    this.StartCooldown(Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * 0.65f)));
                    MoteMaker.ThrowText(this.pawn.Position.ToVector3Shifted(), cdMap, "雨夜导雷·冷却骤减!", new Color(0.55f, 0.90f, 1.0f), 2.0f);
                }
                else if (this.def != null && this.def.verbProperties != null && this.def.verbProperties.warmupTime >= 0.75f
                    && string.Equals(cp.heldItemDefName, "PKC_PowerHerb", StringComparison.Ordinal))
                {
                    this.StartCooldown(Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * 0.70f)));
                    MoteMaker.ThrowText(this.pawn.Position.ToVector3Shifted(), cdMap, "强力香草·蓄力骤减!", new Color(0.65f, 1.0f, 0.55f), 2.0f);
                }
            }
            if (cp.HasRimTrait("扳机狂") && this.OnCooldown && this.CooldownTicksRemaining > 60)
            {
                int reduced2 = Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * 0.75f));
                this.StartCooldown(reduced2);
            }
            float aiCdMult = RimPokeMod.Settings.aiCooldownMultiplier;
            if (this.pawn.Faction != Faction.OfPlayer && !Mathf.Approximately(aiCdMult, 1.0f) && this.OnCooldown)
            {
                int scaledCd = Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * aiCdMult));
                this.StartCooldown(scaledCd);
            }
            float squadCdMult = PokemonSquadSynergyHelper.GetSquadCooldownMult(this.pawn);
            if (squadCdMult < 0.99f && this.OnCooldown && this.CooldownTicksRemaining > 60)
            {
                int synCd = Math.Max(60, Mathf.RoundToInt(this.CooldownTicksRemaining * squadCdMult));
                this.StartCooldown(synCd);
            }

            if (string.Equals(cp.heldItemDefName, "PKC_LifeOrb", StringComparison.Ordinal) && curActAb != "魔法防守")
            {
                if (effMain != null && !string.Equals(effMain.Props.moveCategory, "Status", StringComparison.Ordinal)
                    && this.pawn.health != null && this.pawn.health.summaryHealth != null
                    && this.pawn.health.summaryHealth.SummaryHealthPercent > 0.30f)
                {
                    DamageInfo orbCost = new DamageInfo(
                        DamageDefOf.Blunt, 2.5f, 0f, -1f, this.pawn, null, null,
                        DamageInfo.SourceCategory.ThingOrUnknown, this.pawn, false, false, QualityCategory.Normal, false, false
                    );
                    this.pawn.TakeDamage(orbCost);
                }
            }
            if (this.def != null && PokemonTraitRuntime.IsDanceMove(this.def.defName))
            {
                PokemonTraitRuntime.TriggerDancerEchoes(this.pawn, this.def, target);
            }
            return ok;
        }

        public override IEnumerable<Gizmo> GetGizmosExtra()
        {
            // RimWorld 1.6 的 Pawn_AbilityTracker 已经会对 IsColonyAnimal 调用 GetGizmos()，
            // 这里不能再调用 base.GetGizmos()，否则同一个招式会出现两个图标。
            if (this.pawn != null && this.def != null)
            {
                CompPokemon comp = this.pawn.TryGetComp<CompPokemon>();
                if (comp != null && comp.IsMoveHiddenOnBar(this.def.defName))
                {
                    yield break;
                }
            }
            foreach (Gizmo g in base.GetGizmosExtra())
            {
                yield return g;
            }
        }
    }

    public class CompProperties_AbilityPokemonMove : CompProperties_AbilityEffect
    {
        public string moveKind = "single";
        public string moveType = "一般";
        public string moveCategory = "Special";
        public float powerOverride = 0f;
        public int accuracy = 0;
        public string alwaysHitInWeather = "";
        public float aoeRadius = 0f;
        public string applyHediffDefName = "";
        public float statusChance = 0f;
        public float healAmount = 0f;
        public float drainRatio = 0f;
        public float recoilRatio = 0f;
        public int hitCountMin = 1;
        public int hitCountMax = 1;
        public string selfBoostHediff = "";
        public string foeDebuffHediff = "";
        public string weatherTargetDefName = "";
        public string specialBehavior = "";

        public CompProperties_AbilityPokemonMove()
        {
            this.compClass = typeof(CompAbilityEffect_PokemonMove);
        }
    }

    public class CompAbilityEffect_PokemonMove : CompAbilityEffect
    {
        public new CompProperties_AbilityPokemonMove Props
        {
            get { return (CompProperties_AbilityPokemonMove)this.props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                if (this.parent == null || this.parent.pawn == null || this.parent.def == null)
                {
                    return false;
                }
                CompPokemon comp = this.parent.pawn.TryGetComp<CompPokemon>();
                return comp != null && comp.IsMoveHiddenOnBar(this.parent.def.defName);
            }
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            base.DrawEffectPreview(target);
            if (this.Props.aoeRadius > 0.1f && target.IsValid)
            {
                GenDraw.DrawRadiusRing(target.Cell, this.Props.aoeRadius);
            }
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = this.parent.pawn;
            if (caster == null || caster.Dead || !caster.Spawned || caster.Map == null)
            {
                return;
            }
            Map map = caster.Map;
            CompPokemon casterComp = caster.TryGetComp<CompPokemon>();
            string casterEffAb = casterComp != null ? casterComp.GetEffectiveAbilityName(caster) : "";
            if (casterComp != null && casterEffAb == "加速")
            {
                ApplyStatusByDefName(caster, "PKC_SpeedUp");
            }
            string kind = this.Props.moveKind ?? "single";
            string rawMoveType = string.IsNullOrEmpty(this.Props.moveType) ? "一般" : this.Props.moveType;
            string mCat = string.IsNullOrEmpty(this.Props.moveCategory) ? "Special" : this.Props.moveCategory;
            string spec = this.Props.specialBehavior ?? "";
            string curAbDefName = (this.parent != null && this.parent.def != null) ? (this.parent.def.defName ?? "") : "";
            string curMoveLabelTop = (this.parent != null && this.parent.def != null) ? (this.parent.def.label ?? "") : "";
            float castSkinMult;
            string mType = casterComp != null
                ? PokemonTraitRuntime.ResolveEffectiveMoveType(caster, casterComp, curAbDefName, curMoveLabelTop, rawMoveType, out castSkinMult)
                : rawMoveType;
            // 提前更新节拍器连击与变幻自如/自由者属性，确保 AOE 首击即可获得 STAB 与正确连击层数
            if (casterComp != null)
            {
                if (!string.IsNullOrEmpty(curAbDefName))
                {
                    if (string.Equals(casterComp.lastUsedMoveDefName, curAbDefName, StringComparison.Ordinal))
                    {
                        casterComp.consecutiveMoveCount = Math.Min(5, casterComp.consecutiveMoveCount + 1);
                    }
                    else
                    {
                        casterComp.lastUsedMoveDefName = curAbDefName;
                        casterComp.consecutiveMoveCount = 0;
                    }
                }
                if ((casterEffAb == "变幻自如" || casterEffAb == "自由者") && !casterComp.IsTerastallized(caster))
                {
                    casterComp.proteanOverrideType = mType;
                    casterComp.proteanUntilTick = Find.TickManager != null ? Find.TickManager.TicksGame + 2500 : 2500;
                    MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map,
                        string.Format("{0}·化作{1}系!", casterEffAb, mType), new Color(0.65f, 0.92f, 1.0f), 2.0f);
                }
            }
            PokemonFusionAndFormsHelper.OnMoveUsed(caster, casterComp, curAbDefName, kind, spec);
            TypeMoveInfo info = PokemonTypeChart.GetTypeMoveInfo(mType);
            PokemonVfxHelper.TriggerCastVisuals(
                caster, casterComp, target, curAbDefName,
                curMoveLabelTop,
                mCat, kind, mType, info, this.Props.aoeRadius);

            if (curAbDefName == "PKC_Ab_Reflect" || curAbDefName == "PKC_Ab_LightScreen"
                || curAbDefName == "PKC_Ab_AuroraVeil" || curAbDefName == "PKC_Ab_RockTomb")
            {
                CompTempBarrier.SpawnBarrierNear(caster, target.IsValid ? target.Cell : caster.Position, map);
            }

            if (spec == "transform")
            {
                Pawn tPawn = target.Thing as Pawn;
                if ((tPawn == null || tPawn == caster || tPawn.Dead) && caster.Map != null)
                {
                    IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
                    float bestSq = 18f * 18f;
                    for (int i = 0; i < allPawns.Count; i++)
                    {
                        Pawn other = allPawns[i];
                        if (other != null && other != caster && !other.Dead && GenHostility.HostileTo(caster, other))
                        {
                            float dSq = (other.Position - caster.Position).LengthHorizontalSquared;
                            if (dSq < bestSq)
                            {
                                bestSq = dSq;
                                tPawn = other;
                            }
                        }
                    }
                }
                if (tPawn != null && !tPawn.Dead && casterComp != null)
                {
                    CompPokemon tComp = tPawn.TryGetComp<CompPokemon>();
                    if (tComp != null)
                    {
                        casterComp.transformedAtkScore = Math.Max(tComp.GetEffectiveAttackPowerScore(true), tComp.GetEffectiveAttackPowerScore(false));
                        casterComp.transformedDefScore = Math.Max(tComp.GetEffectiveDefensePowerScore(true), tComp.GetEffectiveDefensePowerScore(false));
                        casterComp.transformedType = tComp.Props.primaryType ?? "";
                    }
                    else
                    {
                        casterComp.transformedAtkScore = 88f;
                        casterComp.transformedDefScore = 84f;
                        casterComp.transformedType = "一般";
                    }
                    ApplyStatusByDefName(caster, "PKC_TransformedForm");
                    Vector3 vp = caster.Position.ToVector3Shifted();
                    FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                    MoteMaker.ThrowText(vp, map, string.Format("变身·拟态同步【{0}】!", tPawn.LabelShortCap), new Color(0.95f, 0.65f, 1.0f), 2.5f);
                }
                else
                {
                    MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, "变身失败·未锁定目标", info.textColor, 2.0f);
                }
                return;
            }

            if (spec == "splash")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowMetaPuff(vp, map);
                MoteMaker.ThrowText(vp, map, "跃起·但是什么也没有发生!", new Color(0.85f, 0.90f, 1.0f), 2.3f);
                return;
            }

            if (spec == "teleport")
            {
                IntVec3 destCell = target.IsValid && target.Cell.InBounds(map) ? target.Cell : IntVec3.Invalid;
                if (!destCell.IsValid || !destCell.Standable(map) || destCell.Fogged(map))
                {
                    CellFinder.TryFindRandomCellNear(caster.Position, map, 10,
                        delegate(IntVec3 c) { return c.Standable(map) && !c.Fogged(map) && GenSight.LineOfSight(caster.Position, c, map, true, null, 0, 0); },
                        out destCell, -1);
                }
                if (destCell.IsValid && destCell.InBounds(map) && destCell.Standable(map))
                {
                    FleckMaker.ThrowLightningGlow(caster.Position.ToVector3Shifted(), map, 1.8f);
                    caster.Position = destCell;
                    caster.Notify_Teleported(true, false);
                    FleckMaker.ThrowLightningGlow(destCell.ToVector3Shifted(), map, 2.0f);
                    MoteMaker.ThrowText(destCell.ToVector3Shifted(), map, "瞬间移动!", info.textColor, 2.2f);
                }
                return;
            }

            if (spec == "protect" || spec == "spiky_protect")
            {
                int nowTick = Find.TickManager.TicksGame;
                Vector3 vp = caster.Position.ToVector3Shifted();
                if (casterComp != null && casterComp.lastProtectTick >= 0 && (nowTick - casterComp.lastProtectTick) < 1500 && Rand.Chance(0.50f))
                {
                    MoteMaker.ThrowText(vp, map, "连续守住·失败了!", new Color(0.85f, 0.72f, 0.65f), 2.1f);
                    return;
                }
                if (casterComp != null)
                {
                    casterComp.lastProtectTick = nowTick;
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                PokemonVfxHelper.SpawnShieldFlash(map, vp, new Color(0.55f, 0.94f, 1.00f), 1.4f);
                MoteMaker.ThrowText(vp, map, this.parent.def.label + "!", new Color(0.60f, 0.95f, 1.0f), 2.3f);
                ApplyStatusByDefName(caster, spec == "spiky_protect" ? "PKC_SpikyGuard" : "PKC_ProtectShield");
                PokemonAudio.PlaySfx("StatUp", map, caster.Position);
                return;
            }

            if (spec == "substitute")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                if (PokemonDefOf.PKC_SubstituteDecoy != null && caster.health != null && caster.health.hediffSet != null && casterComp != null)
                {
                    if (caster.health.summaryHealth == null || caster.health.summaryHealth.SummaryHealthPercent <= 0.32f)
                    {
                        MoteMaker.ThrowText(vp, map, "体力不足·替身失败!", new Color(0.85f, 0.65f, 0.55f), 2.1f);
                        return;
                    }
                    float subDmg = Mathf.Clamp(5f + casterComp.Props.baseHp * 0.04f, 4f, 10f);
                    DamageInfo subCost = new DamageInfo(DamageDefOf.Blunt, subDmg, 0f, -1f, caster, null, null, DamageInfo.SourceCategory.ThingOrUnknown, caster, false, false, QualityCategory.Normal, false, false);
                    caster.TakeDamage(subCost);
                    if (!caster.Dead)
                    {
                        casterComp.substituteShieldHp = Mathf.Clamp(30f + casterComp.EffectiveLevel * 0.9f + casterComp.Props.baseHp * 0.25f, 30f, 130f);
                        ApplyStatusByDefName(caster, PokemonDefOf.PKC_SubstituteDecoy.defName);
                        FleckMaker.ThrowMetaPuff(vp, map);
                        MoteMaker.ThrowText(vp, map, string.Format("替身护盾({0:F0})!", casterComp.substituteShieldHp), new Color(0.95f, 0.90f, 0.55f), 2.3f);
                    }
                }
                return;
            }

            if (spec == "rest")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                HealPawnWounds(caster, 999f);
                CureNegativeStatuses(caster);
                if (PokemonDefOf.PKC_RestSleep != null)
                {
                    ApplyStatusByDefName(caster, PokemonDefOf.PKC_RestSleep.defName);
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                MoteMaker.ThrowText(vp, map, "睡觉·完全回复陷入沉睡!", new Color(0.65f, 1.0f, 0.78f), 2.4f);
                return;
            }

            if (spec == "destinybond")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                if (PokemonDefOf.PKC_DestinyBond != null)
                {
                    ApplyStatusByDefName(caster, PokemonDefOf.PKC_DestinyBond.defName);
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                MoteMaker.ThrowText(vp, map, "缔结同命羁绊!", new Color(0.78f, 0.45f, 0.98f), 2.4f);
                return;
            }

            if (spec == "batonpass")
            {
                Pawn receiver = null;
                float bestSq = 6.5f * 6.5f;
                IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, caster.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn ally = allies[i];
                        if (ally == null || ally == caster || ally.Dead || ally.Downed || ally.TryGetComp<CompPokemon>() == null) continue;
                        float dSq = (ally.Position - caster.Position).LengthHorizontalSquared;
                        if (dSq < bestSq)
                        {
                            bestSq = dSq;
                            receiver = ally;
                        }
                    }
                }
                if (receiver == null || caster.health == null || caster.health.hediffSet == null)
                {
                    MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, "接棒失败·附近无己方宝可梦", info.textColor, 2.1f);
                    return;
                }
                HediffDef[] passableBuffs = new HediffDef[]
                {
                    PokemonDefOf.PKC_SwordsDanceBuff, PokemonDefOf.PKC_DragonDanceBuff,
                    PokemonDefOf.PKC_IronDefenseBuff, PokemonDefOf.PKC_CalmMindBuff,
                    PokemonDefOf.PKC_SpAtkUp, PokemonDefOf.PKC_SpDefUp,
                    PokemonDefOf.PKC_SpeedUp, PokemonDefOf.PKC_SubstituteDecoy
                };
                int passedCount = 0;
                for (int bi = 0; bi < passableBuffs.Length; bi++)
                {
                    HediffDef bd = passableBuffs[bi];
                    if (bd == null) continue;
                    Hediff src = caster.health.hediffSet.GetFirstHediffOfDef(bd);
                    if (src != null)
                    {
                        ApplyStatusHediff(receiver, bd);
                        caster.health.RemoveHediff(src);
                        if (bd == PokemonDefOf.PKC_SubstituteDecoy && casterComp != null)
                        {
                            CompPokemon recComp = receiver.TryGetComp<CompPokemon>();
                            if (recComp != null)
                            {
                                recComp.substituteShieldHp = Math.Max(recComp.substituteShieldHp, casterComp.substituteShieldHp);
                            }
                            casterComp.substituteShieldHp = 0f;
                        }
                        passedCount++;
                    }
                }
                FleckMaker.ThrowLightningGlow(caster.Position.ToVector3Shifted(), map, 1.8f);
                FleckMaker.ThrowLightningGlow(receiver.Position.ToVector3Shifted(), map, 2.0f);
                MoteMaker.ThrowText(receiver.Position.ToVector3Shifted(), map,
                    string.Format("接棒成功! 继承{0}项增幅", passedCount), new Color(0.65f, 0.96f, 1.0f), 2.4f);
                return;
            }

            if (spec == "cleanse_heal")
            {
                float rad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 6.0f;
                float amt = this.Props.healAmount > 0f ? this.Props.healAmount : 18f;
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                MoteMaker.ThrowText(vp, map, this.parent.def.label + "·净化治愈!", new Color(0.65f, 1.0f, 0.78f), 2.4f);
                foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, rad, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn ally = tl[i] as Pawn;
                        if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                        {
                            HealPawnWounds(ally, amt);
                            CureNegativeStatuses(ally);
                        }
                    }
                }
                return;
            }

            if (spec == "team_buff")
            {
                float rad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 6.0f;
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                MoteMaker.ThrowText(vp, map, this.parent.def.label + "·全队展开!", info.textColor, 2.4f);
                if (!string.IsNullOrEmpty(this.Props.applyHediffDefName))
                {
                    string buffHdName = this.Props.applyHediffDefName;
                    bool isTerrainBuff = string.Equals(buffHdName, "PKC_Terrain_Electric", StringComparison.Ordinal)
                        || string.Equals(buffHdName, "PKC_Terrain_Grassy", StringComparison.Ordinal)
                        || string.Equals(buffHdName, "PKC_Terrain_Misty", StringComparison.Ordinal)
                        || string.Equals(buffHdName, "PKC_Terrain_Psychic", StringComparison.Ordinal);
                    HediffDef[] allTerrains = isTerrainBuff
                        ? new HediffDef[] { PokemonDefOf.PKC_Terrain_Electric, PokemonDefOf.PKC_Terrain_Grassy, PokemonDefOf.PKC_Terrain_Misty, PokemonDefOf.PKC_Terrain_Psychic }
                        : null;
                    foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, rad, true))
                    {
                        if (!c.InBounds(map)) continue;
                        List<Thing> tl = c.GetThingList(map);
                        for (int i = 0; i < tl.Count; i++)
                        {
                            Pawn ally = tl[i] as Pawn;
                            if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                            {
                                if (isTerrainBuff && allTerrains != null && ally.health != null && ally.health.hediffSet != null)
                                {
                                    for (int ti = 0; ti < allTerrains.Length; ti++)
                                    {
                                        HediffDef td = allTerrains[ti];
                                        if (td == null || string.Equals(td.defName, buffHdName, StringComparison.Ordinal)) continue;
                                        Hediff oldT = ally.health.hediffSet.GetFirstHediffOfDef(td);
                                        if (oldT != null) ally.health.RemoveHediff(oldT);
                                    }
                                }
                                ApplyStatusByDefName(ally, buffHdName);
                            }
                        }
                    }
                }
                return;
            }

            if (spec == "bellydrum")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                if (caster.health == null || caster.health.summaryHealth == null || caster.health.summaryHealth.SummaryHealthPercent <= 0.40f)
                {
                    MoteMaker.ThrowText(vp, map, "体力不足·腹鼓失败!", new Color(0.85f, 0.58f, 0.55f), 2.2f);
                    return;
                }
                DamageInfo drumCost = new DamageInfo(DamageDefOf.Blunt, 10f, 0f, -1f, caster, null, null, DamageInfo.SourceCategory.ThingOrUnknown, caster, false, false, QualityCategory.Normal, false, false);
                caster.TakeDamage(drumCost);
                if (!caster.Dead)
                {
                    ApplyStatusByDefName(caster, "PKC_SwordsDanceBuff");
                    ApplyStatusByDefName(caster, "PKC_DragonDanceBuff");
                    FleckMaker.ThrowLightningGlow(vp, map, 2.4f);
                    MoteMaker.ThrowText(vp, map, "腹鼓·物攻极限解放!", new Color(1.0f, 0.55f, 0.45f), 2.5f);
                }
                return;
            }

            if (spec == "shellsmash")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                ApplyStatusByDefName(caster, "PKC_SwordsDanceBuff");
                ApplyStatusByDefName(caster, "PKC_SpAtkUp");
                ApplyStatusByDefName(caster, "PKC_SpeedUp");
                ApplyStatusByDefName(caster, "PKC_DefDown");
                FleckMaker.ThrowLightningGlow(vp, map, 2.3f);
                MoteMaker.ThrowText(vp, map, "破壳·攻速大爆发!", new Color(1.0f, 0.72f, 0.40f), 2.5f);
                return;
            }

            if (spec == "revival_blessing")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                Pawn bestAlly = null;
                float lowestScore = 999f;
                IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, caster.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al == caster || al.Dead) continue;
                        if (al.Position.DistanceToSquared(caster.Position) > 100f) continue;
                        float hpPct = (al.health != null && al.health.summaryHealth != null) ? al.health.summaryHealth.SummaryHealthPercent : 1.0f;
                        bool isFainted = al.Downed || PokemonTraitRuntime.HasStatus(al, PokemonDefOf.PKC_Fainted);
                        if (isFainted) hpPct -= 1.0f;
                        if (hpPct < lowestScore)
                        {
                            lowestScore = hpPct;
                            bestAlly = al;
                        }
                    }
                }
                if (bestAlly != null && (lowestScore < 0.96f))
                {
                    if (bestAlly.health != null && bestAlly.health.hediffSet != null && PokemonDefOf.PKC_Fainted != null)
                    {
                        Hediff fh = bestAlly.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Fainted);
                        if (fh != null) bestAlly.health.RemoveHediff(fh);
                    }
                    CureNegativeStatuses(bestAlly);
                    HealPawnWounds(bestAlly, 55f);
                    ApplyStatusByDefName(bestAlly, "PKC_RegenAura");
                    Vector3 ap = bestAlly.Position.ToVector3Shifted();
                    FleckMaker.ThrowLightningGlow(ap, map, 2.4f);
                    MoteMaker.ThrowText(ap, map, "复生祈祷·圣光复苏!", new Color(1.0f, 0.92f, 0.55f), 2.6f);
                }
                else
                {
                    CureNegativeStatuses(caster);
                    HealPawnWounds(caster, 25f);
                    ApplyStatusByDefName(caster, "PKC_RegenAura");
                    FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                    MoteMaker.ThrowText(vp, map, "祈祷赐福·生机萦绕!", new Color(1.0f, 0.92f, 0.55f), 2.3f);
                }
                PokemonAudio.PlaySfx("Heal", map, caster.Position);
                return;
            }

            if (spec == "ally_boost")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                Pawn pickedAlly = null;
                float bestScore = this.Props.healAmount > 0.1f ? 999f : -1f;
                IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, caster.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al == caster || al.Dead || al.Downed) continue;
                        if (al.Position.DistanceToSquared(caster.Position) > 64f) continue;
                        if (this.Props.healAmount > 0.1f)
                        {
                            float hpPct = (al.health != null && al.health.summaryHealth != null) ? al.health.summaryHealth.SummaryHealthPercent : 1.0f;
                            if (hpPct < bestScore)
                            {
                                bestScore = hpPct;
                                pickedAlly = al;
                            }
                        }
                        else
                        {
                            float score = al.TryGetComp<CompPokemon>() != null ? 10f : 5f;
                            score -= al.Position.DistanceToSquared(caster.Position) * 0.05f;
                            if (score > bestScore)
                            {
                                bestScore = score;
                                pickedAlly = al;
                            }
                        }
                    }
                }
                Pawn boostTarget = pickedAlly ?? caster;
                if (this.Props.healAmount > 0.1f)
                {
                    HealPawnWounds(boostTarget, this.Props.healAmount);
                }
                string hName = !string.IsNullOrEmpty(this.Props.applyHediffDefName) ? this.Props.applyHediffDefName : "PKC_SwordsDanceBuff";
                ApplyStatusByDefName(boostTarget, hName);
                Vector3 tp = boostTarget.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(tp, map, 1.8f);
                MoteMaker.ThrowText(tp, map, string.Format("{0}·支援鼓舞!", this.parent.def.label), new Color(0.75f, 0.95f, 0.65f), 2.3f);
                PokemonAudio.PlaySfx("StatUp", map, boostTarget.Position);
                return;
            }

            if (spec == "camp_cheer")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                int cheeredCount = 0;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, 7.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn ally = tl[i] as Pawn;
                        if (ally == null || ally.Dead || (ally != caster && !PokemonTraitRuntime.IsSameValidFaction(ally, caster))) continue;
                        HealPawnWounds(ally, 8f);
                        ApplyStatusByDefName(ally, "PKC_RegenAura");
                        ApplyStatusByDefName(ally, "PKC_SpeedUp");
                        if (curAbDefName == "PKC_Ab_HoldHands")
                        {
                            ApplyStatusByDefName(ally, "PKC_IronDefenseBuff");
                        }
                        cheeredCount++;
                    }
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                MoteMaker.ThrowText(vp, map, string.Format("{0}·全队齐心({1})!", this.parent.def.label, cheeredCount), new Color(1.0f, 0.85f, 0.55f), 2.4f);
                PokemonAudio.PlaySfx("StatUp", map, caster.Position);
                return;
            }

            if (spec == "knockback_clear")
            {
                IntVec3 focusCell = (target.Thing != null && target.Thing.Spawned) ? target.Thing.Position : target.Cell;
                if (!focusCell.InBounds(map)) focusCell = caster.Position;
                int affected = 0;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(focusCell, 3.2f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn foe = tl[i] as Pawn;
                        if (foe == null || foe == caster || foe.Dead || !GenHostility.HostileTo(caster, foe)) continue;
                        ClearPositiveBuffsOnly(foe);
                        if (!string.IsNullOrEmpty(this.Props.applyHediffDefName))
                        {
                            Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, this.Props.applyHediffDefName, caster);
                        }
                        PokemonTraitRuntime.TryApplyFlinch(foe, 95, false);
                        if (!PokemonTraitRuntime.IsKnockbackImmune(foe))
                        {
                            IntVec3 diff = foe.Position - caster.Position;
                            int dx = Math.Sign(diff.x);
                            int dz = Math.Sign(diff.z);
                            if (dx == 0 && dz == 0) dx = 1;
                            IntVec3 bestCell = foe.Position;
                            for (int step = 1; step <= 3; step++)
                            {
                                IntVec3 cand = foe.Position + new IntVec3(dx * step, 0, dz * step);
                                if (cand.InBounds(map) && cand.Walkable(map) && cand.Standable(map))
                                {
                                    bestCell = cand;
                                }
                                else
                                {
                                    break;
                                }
                            }
                            if (bestCell != foe.Position)
                            {
                                foe.Position = bestCell;
                                if (foe.pather != null) foe.pather.StopDead();
                                foe.Notify_Teleported(false, true);
                            }
                        }
                        affected++;
                    }
                }
                Vector3 fp = focusCell.ToVector3Shifted();
                FleckMaker.ThrowDustPuffThick(fp, map, 1.8f, info.textColor);
                MoteMaker.ThrowText(fp, map, string.Format("{0}·击退破阵({1})!", this.parent.def.label, affected), info.textColor, 2.4f);
                return;
            }

            if (spec == "taunt_draw")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                ApplyStatusByDefName(caster, "PKC_IronDefenseBuff");
                ApplyStatusByDefName(caster, "PKC_EndureStance");
                int drawn = 0;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, 8.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn foe = tl[i] as Pawn;
                        if (foe == null || foe == caster || foe.Dead || !GenHostility.HostileTo(caster, foe)) continue;
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, "PKC_Taunted", caster);
                        if (foe.mindState != null)
                        {
                            foe.mindState.enemyTarget = caster;
                        }
                        drawn++;
                    }
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.1f);
                MoteMaker.ThrowText(vp, map, string.Format("{0}·嘲讽吸引({1})!", this.parent.def.label, drawn), new Color(1.0f, 0.72f, 0.35f), 2.4f);
                return;
            }

            if (spec == "pain_split")
            {
                Pawn foe = target.Thing as Pawn;
                if (foe == null || foe == caster || foe.Dead)
                {
                    IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
                    float bestSq = 12f * 12f;
                    for (int i = 0; i < allPawns.Count; i++)
                    {
                        Pawn p = allPawns[i];
                        if (p == null || p == caster || p.Dead || !GenHostility.HostileTo(caster, p)) continue;
                        float dSq = p.Position.DistanceToSquared(caster.Position);
                        if (dSq < bestSq)
                        {
                            bestSq = dSq;
                            foe = p;
                        }
                    }
                }
                if (foe != null && !foe.Dead)
                {
                    foe.TakeDamage(new DamageInfo(DamageDefOf.Psychic, 14f, 0.2f, -1f, caster, null, null, DamageInfo.SourceCategory.ThingOrUnknown, foe, false, false, QualityCategory.Normal, false, false));
                }
                float myPct = (caster.health != null && caster.health.summaryHealth != null) ? caster.health.summaryHealth.SummaryHealthPercent : 1.0f;
                if (myPct < 0.90f)
                {
                    HealPawnWounds(caster, 20f);
                }
                else
                {
                    IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, caster.Faction);
                    if (allies != null)
                    {
                        for (int i = 0; i < allies.Count; i++)
                        {
                            Pawn al = allies[i];
                            if (al != null && !al.Dead && al.Position.DistanceToSquared(caster.Position) <= 49f)
                            {
                                HealPawnWounds(al, 18f);
                                break;
                            }
                        }
                    }
                }
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, map, 1.8f);
                MoteMaker.ThrowText(vp, map, "分担痛楚·均分生命!", new Color(0.92f, 0.60f, 0.92f), 2.3f);
                return;
            }

            if (spec == "random_elemental")
            {
                string[] allTypes = new string[] { "一般", "火", "水", "草", "电", "冰", "格斗", "毒", "地面", "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精" };
                string rndType = allTypes[Rand.Range(0, allTypes.Length)];
                if (curAbDefName == "PKC_Ab_NaturePower")
                {
                    TerrainDef terr = caster.Position.GetTerrain(map);
                    string tn = terr != null ? (terr.defName ?? "") : "";
                    if (tn.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0) rndType = "水";
                    else if (tn.IndexOf("Ice", StringComparison.OrdinalIgnoreCase) >= 0 || tn.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) >= 0) rndType = "冰";
                    else if (tn.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 || tn.IndexOf("Gravel", StringComparison.OrdinalIgnoreCase) >= 0) rndType = "岩石";
                    else if (tn.IndexOf("Soil", StringComparison.OrdinalIgnoreCase) >= 0 || tn.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0) rndType = "草";
                    else rndType = "地面";
                }
                Thing foeTarget = target.Thing;
                if (foeTarget == null || foeTarget == caster || foeTarget.Destroyed || !(foeTarget is Pawn) || !GenHostility.HostileTo(caster, (Pawn)foeTarget))
                {
                    foeTarget = null;
                    IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
                    float bestSq = 16f * 16f;
                    for (int i = 0; i < allPawns.Count; i++)
                    {
                        Pawn p = allPawns[i];
                        if (p == null || p == caster || p.Dead || !GenHostility.HostileTo(caster, p)) continue;
                        float dSq = p.Position.DistanceToSquared(caster.Position);
                        if (dSq < bestSq)
                        {
                            bestSq = dSq;
                            foeTarget = p;
                        }
                    }
                }
                if (foeTarget != null && foeTarget.Spawned)
                {
                    TypeMoveInfo rndInfo = PokemonTypeChart.GetTypeMoveInfo(rndType);
                    ThingDef projDef = !string.IsNullOrEmpty(rndInfo.projectileDefName) ? DefDatabase<ThingDef>.GetNamed(rndInfo.projectileDefName, false) : null;
                    if (projDef == null) projDef = PokemonDefOf.PKC_ElementalMoveProjectile;
                    if (projDef != null)
                    {
                        Projectile proj = (Projectile)GenSpawn.Spawn(projDef, caster.Position, map, WipeMode.Vanish);
                        Projectile_PokemonMove pm = proj as Projectile_PokemonMove;
                        if (pm != null)
                        {
                            pm.overrideMoveType = rndType;
                            pm.overrideMoveCategory = "Special";
                            pm.overrideBasePower = 18f;
                            pm.overrideMoveName = string.Format("{0}({1})", this.parent.def.label, rndType);
                            pm.overrideAbilityDefName = curAbDefName;
                            pm.overrideMetronomeCount = casterComp != null ? casterComp.consecutiveMoveCount : -1;
                        }
                        proj.Launch(caster, caster.DrawPos, foeTarget, foeTarget, ProjectileHitFlags.IntendedTarget, false, null, null);
                    }
                    MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, string.Format("{0}→{1}系冲击!", this.parent.def.label, rndType), PokemonTypeChart.GetTypeMoveInfo(rndType).textColor, 2.3f);
                }
                else
                {
                    string[] randBuffs = new string[] { "PKC_SwordsDanceBuff", "PKC_SpAtkUp", "PKC_IronDefenseBuff", "PKC_SpeedUp", "PKC_CritFocus" };
                    ApplyStatusByDefName(caster, randBuffs[Rand.Range(0, randBuffs.Length)]);
                    MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, string.Format("{0}·激发潜能!", this.parent.def.label), new Color(0.85f, 0.90f, 1.0f), 2.2f);
                }
                return;
            }

            if (spec == "multi_buff")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                if (curAbDefName == "PKC_Ab_QuiverDance" || curAbDefName == "PKC_Ab_Geomancy")
                {
                    ApplyStatusByDefName(caster, "PKC_SpAtkUp");
                    ApplyStatusByDefName(caster, "PKC_SpDefUp");
                    ApplyStatusByDefName(caster, "PKC_SpeedUp");
                }
                else if (curAbDefName == "PKC_Ab_Stockpile")
                {
                    ApplyStatusByDefName(caster, "PKC_IronDefenseBuff");
                    ApplyStatusByDefName(caster, "PKC_SpDefUp");
                }
                else if (curAbDefName == "PKC_Ab_AllySwitch")
                {
                    ApplyStatusByDefName(caster, "PKC_EvasionUp");
                    ApplyStatusByDefName(caster, "PKC_SpeedUp");
                }
                else
                {
                    string[] pool = new string[] { "PKC_SwordsDanceBuff", "PKC_SpAtkUp", "PKC_IronDefenseBuff", "PKC_SpDefUp", "PKC_SpeedUp", "PKC_EvasionUp", "PKC_CritFocus" };
                    int i1 = Rand.Range(0, pool.Length);
                    int i2 = (i1 + Rand.Range(1, pool.Length)) % pool.Length;
                    ApplyStatusByDefName(caster, pool[i1]);
                    ApplyStatusByDefName(caster, pool[i2]);
                }
                FleckMaker.ThrowLightningGlow(vp, map, 2.2f);
                MoteMaker.ThrowText(vp, map, string.Format("{0}·多重增幅!", this.parent.def.label), info.textColor, 2.4f);
                PokemonAudio.PlaySfx("StatUp", map, caster.Position);
                return;
            }

            if (kind == "weather" && !string.IsNullOrEmpty(this.Props.weatherTargetDefName))
            {
                WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(this.Props.weatherTargetDefName, false);
                if (wd != null && map.weatherManager != null)
                {
                    map.weatherManager.TransitionTo(wd);
                    Vector3 vp = caster.Position.ToVector3Shifted();
                    FleckMaker.ThrowLightningGlow(vp, map, 2.5f);
                    MoteMaker.ThrowText(vp, map, string.Format("{0}·天象变换!", this.parent.def.label), info.textColor, 2.6f);
                    Messages.Message(
                        string.Format("{0} 施展【{1}】，地图天气转变为了 {2}！", caster.LabelShortCap, this.parent.def.label, wd.label),
                        caster, MessageTypeDefOf.NeutralEvent, false);
                }
                return;
            }

            if (kind == "single")
            {
                Thing targetThing = target.Thing;
                if (targetThing == null || targetThing.Destroyed || !targetThing.Spawned)
                {
                    return;
                }
                ThingDef projDef = null;
                if (!string.IsNullOrEmpty(info.projectileDefName))
                {
                    projDef = DefDatabase<ThingDef>.GetNamed(info.projectileDefName, false);
                }
                if (projDef == null)
                {
                    projDef = PokemonDefOf.PKC_ElementalMoveProjectile;
                }
                if (projDef == null)
                {
                    return;
                }
                Projectile proj = (Projectile)GenSpawn.Spawn(projDef, caster.Position, map, WipeMode.Vanish);
                Projectile_PokemonMove pm = proj as Projectile_PokemonMove;
                if (pm != null)
                {
                    // 存 rawMoveType，确保弹幕命中时 ResolveEffectiveMoveType 正确保留皮肤 1.20x 倍率且不重复叠加
                    pm.overrideMoveType = rawMoveType;
                    pm.overrideBasePower = this.Props.powerOverride;
                    pm.overrideMoveName = this.parent.def.label;
                    pm.overrideMoveCategory = mCat;
                    pm.overrideAccuracy = this.Props.accuracy;
                    pm.overrideAlwaysHitWeather = this.Props.alwaysHitInWeather ?? "";
                    pm.overrideDrainRatio = this.Props.drainRatio;
                    pm.overrideRecoilRatio = this.Props.recoilRatio;
                    pm.overrideHitCountMin = Math.Max(1, this.Props.hitCountMin);
                    pm.overrideHitCountMax = Math.Max(1, this.Props.hitCountMax);
                    pm.overrideStatusDefName = this.Props.applyHediffDefName ?? "";
                    pm.overrideStatusChance = this.Props.statusChance;
                    pm.overrideSelfBoostHediff = this.Props.selfBoostHediff ?? "";
                    pm.overrideFoeDebuffHediff = this.Props.foeDebuffHediff ?? "";
                    pm.overrideIsOhko = spec == "ohko";
                    pm.overrideSpecialBehavior = spec;
                    pm.overrideAbilityDefName = curAbDefName;
                    pm.overrideMetronomeCount = casterComp != null ? casterComp.consecutiveMoveCount : -1;
                }
                proj.Launch(caster, caster.DrawPos, targetThing, targetThing, ProjectileHitFlags.IntendedTarget, false, null, null);
                return;
            }

            if (kind == "aoe")
            {
                bool isSacrificeHeal = string.Equals(curAbDefName, "PKC_Ab_HealingWish", StringComparison.Ordinal)
                    || string.Equals(curAbDefName, "PKC_Ab_LunarDance", StringComparison.Ordinal);
                bool isSacrificeMemento = string.Equals(curAbDefName, "PKC_Ab_Memento", StringComparison.Ordinal);
                bool isStatusHazard = spec == "hazard" && string.Equals(mCat, "Status", StringComparison.Ordinal);

                // 治愈之愿 / 新月舞：献祭自身进入濒死保护，大幅治愈并净化周围友军（绝不轰炸敌人）
                if (isSacrificeHeal)
                {
                    float hRad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 4.5f;
                    Vector3 vp = caster.Position.ToVector3Shifted();
                    int healedAllies = 0;
                    foreach (IntVec3 hc in GenRadial.RadialCellsAround(caster.Position, hRad, true))
                    {
                        if (!hc.InBounds(map)) continue;
                        List<Thing> htl = new List<Thing>(hc.GetThingList(map));
                        for (int hi = 0; hi < htl.Count; hi++)
                        {
                            Pawn ally = htl[hi] as Pawn;
                            if (ally == null || ally == caster || ally.Dead) continue;
                            if (!PokemonTraitRuntime.IsSameValidFaction(ally, caster)) continue;
                            if (ally.health != null && ally.health.hediffSet != null && PokemonDefOf.PKC_Fainted != null)
                            {
                                Hediff fh = ally.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Fainted);
                                if (fh != null) ally.health.RemoveHediff(fh);
                            }
                            HealPawnWounds(ally, 90f);
                            CureNegativeStatuses(ally);
                            ApplyStatusByDefName(ally, "PKC_RegenAura");
                            if (ally.Spawned && ally.Map == map)
                            {
                                FleckMaker.ThrowLightningGlow(ally.Position.ToVector3Shifted(), map, 1.8f);
                            }
                            healedAllies++;
                        }
                    }
                    FleckMaker.ThrowLightningGlow(vp, map, 2.8f);
                    MoteMaker.ThrowText(vp, map, string.Format("{0}·舍身祈愿({1}友军)!", curMoveLabelTop, healedAllies), new Color(0.95f, 0.78f, 1.0f), 2.6f);
                    PokemonAudio.PlaySfx("HealJingle", map, caster.Position);
                    if (PokemonDefOf.PKC_Fainted != null && caster.health != null && caster.health.hediffSet != null)
                    {
                        ApplyStatusByDefName(caster, PokemonDefOf.PKC_Fainted.defName);
                        Messages.Message(string.Format("{0} 施展【{1}】治愈并净化了 {2} 名友军，自身力竭进入濒死保护状态！",
                            caster.LabelShortCap, curMoveLabelTop, healedAllies), caster, MessageTypeDefOf.NeutralEvent, false);
                    }
                    return;
                }

                // 临别礼物：献祭自身大幅削弱周围敌军双攻（不造成直接爆炸伤害）
                if (isSacrificeMemento)
                {
                    IntVec3 mCenter = target.IsValid && target.Cell.InBounds(map) ? target.Cell : caster.Position;
                    float mRad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 4.2f;
                    Vector3 mvp = mCenter.ToVector3Shifted();
                    int debuffedFoes = 0;
                    foreach (IntVec3 mc in GenRadial.RadialCellsAround(mCenter, mRad, true))
                    {
                        if (!mc.InBounds(map)) continue;
                        List<Thing> mtl = new List<Thing>(mc.GetThingList(map));
                        for (int mi = 0; mi < mtl.Count; mi++)
                        {
                            Pawn foe = mtl[mi] as Pawn;
                            if (foe == null || foe == caster || foe.Dead || !GenHostility.HostileTo(caster, foe)) continue;
                            ApplyStatusByDefName(foe, "PKC_Intimidated", caster);
                            ApplyStatusByDefName(foe, "PKC_SpAtkDown", caster);
                            debuffedFoes++;
                        }
                    }
                    PokemonTypeChart.SpawnElementalImpactEffects(map, mCenter, info);
                    MoteMaker.ThrowText(mvp, map, string.Format("{0}·临别削弱({1})!", curMoveLabelTop, debuffedFoes), info.textColor, 2.5f);
                    if (PokemonDefOf.PKC_Fainted != null && caster.health != null && caster.health.hediffSet != null)
                    {
                        ApplyStatusByDefName(caster, PokemonDefOf.PKC_Fainted.defName);
                        Messages.Message(string.Format("{0} 施展【{1}】大幅削弱了 {2} 名敌方单位的双攻，自身力竭进入濒死保护状态！",
                            caster.LabelShortCap, curMoveLabelTop, debuffedFoes), caster, MessageTypeDefOf.NeutralEvent, false);
                    }
                    return;
                }

                IntVec3 center = spec == "selfdestruct" ? caster.Position : target.Cell;
                if (!center.InBounds(map))
                {
                    return;
                }
                if (spec == "selfdestruct")
                {
                    foreach (IntVec3 dc in GenRadial.RadialCellsAround(caster.Position, 10.0f, true))
                    {
                        if (!dc.InBounds(map)) continue;
                        List<Thing> dtl = dc.GetThingList(map);
                        for (int di = 0; di < dtl.Count; di++)
                        {
                            Pawn dampPawn = dtl[di] as Pawn;
                            if (dampPawn == null || dampPawn.Dead || dampPawn.Downed) continue;
                            CompPokemon dampComp = dampPawn.TryGetComp<CompPokemon>();
                            if (dampComp != null && dampComp.GetEffectiveAbilityName(dampPawn) == "湿气")
                            {
                                MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, "湿气·自爆失效!", new Color(0.45f, 0.85f, 1.0f), 2.4f);
                                Messages.Message(string.Format("场上的【{0}】因特性「湿气」潮湿空气抑制了 {1} 的自爆招式！",
                                    dampPawn.LabelShortCap, caster.LabelShortCap), dampPawn, MessageTypeDefOf.NeutralEvent, false);
                                return;
                            }
                        }
                    }
                }
                if (spec == "hazard" && PokemonDefOf.PKC_FieldHazard != null)
                {
                    string hKind = "stealthrock";
                    string abDefName = this.parent.def != null ? (this.parent.def.defName ?? "") : "";
                    if (abDefName.IndexOf("ToxicSpikes", StringComparison.OrdinalIgnoreCase) >= 0) hKind = "toxicspikes";
                    else if (abDefName.IndexOf("Spikes", StringComparison.OrdinalIgnoreCase) >= 0) hKind = "spikes";
                    else if (abDefName.IndexOf("StickyWeb", StringComparison.OrdinalIgnoreCase) >= 0) hKind = "stickyweb";

                    int placedHazards = 0;
                    foreach (IntVec3 hc in GenRadial.RadialCellsAround(center, 2.5f, true))
                    {
                        if (!hc.InBounds(map) || !hc.Standable(map) || hc.Fogged(map)) continue;
                        if (hc.GetFirstThing(map, PokemonDefOf.PKC_FieldHazard) != null) continue;
                        Building_FieldHazard hz = GenSpawn.Spawn(PokemonDefOf.PKC_FieldHazard, hc, map, WipeMode.Vanish) as Building_FieldHazard;
                        if (hz != null)
                        {
                            hz.hazardKind = hKind;
                            hz.friendlyToPlayer = (caster.Faction == Faction.OfPlayer);
                            hz.remainingTriggers = 3;
                            PokemonVfxFrames.SpawnHazardTriggerVfx(map, hc.ToVector3Shifted(), hKind);
                            placedHazards++;
                            if (placedHazards >= 2) break;
                        }
                    }
                    // 纯变化类撒钉技（隐形岩/撒菱/毒菱/黏黏网）只布置场地陷阱，不直接轰炸伤害
                    if (isStatusHazard)
                    {
                        Vector3 hvp = center.ToVector3Shifted();
                        PokemonTypeChart.SpawnElementalImpactEffects(map, center, info);
                        MoteMaker.ThrowText(hvp, map,
                            placedHazards > 0 ? string.Format("{0}·布设陷阱×{1}!", curMoveLabelTop, placedHazards) : (curMoveLabelTop + "·周围已布满!"),
                            info.textColor, 2.4f);
                        return;
                    }
                }
                float rad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 3.5f;
                Vector3 centerV = center.ToVector3Shifted();
                PokemonTypeChart.SpawnElementalImpactEffects(map, center, info);
                FleckMaker.ThrowLightningGlow(centerV, map, 2.8f);
                MoteMaker.ThrowText(centerV, map, this.parent.def.label + "!", info.textColor, 2.8f);

                bool safeFriend = RimPokeMod.Settings.friendlyFireSafe;
                bool isAoePhysical = string.Equals(mCat, "Physical", StringComparison.Ordinal);
                int hitCount = 0;
                float totalDrained = 0f;
                float normalDrainPool = 0f;
                float oozeDrainPool = 0f;
                Pawn lastOozeTarget = null;
                List<Pawn> justDefeatedList = new List<Pawn>();
                foreach (IntVec3 c in GenRadial.RadialCellsAround(center, rad, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn victim = tl[i] as Pawn;
                        if (victim == null || victim == caster || victim.Dead)
                        {
                            continue;
                        }
                        if (safeFriend)
                        {
                            if (!GenHostility.HostileTo(caster, victim)) continue;
                            if (PokemonTraitRuntime.IsSameValidFaction(caster, victim)) continue;
                        }
                        else if (PokemonTraitRuntime.IsSameValidFaction(caster, victim) && !GenHostility.HostileTo(caster, victim))
                        {
                            // 若玩家关闭了防误伤保护，高威 AOE 可伤及附近单位；非玩家仍避免误伤同阵营
                            if (caster.Faction != Faction.OfPlayer) continue;
                        }
                        bool isStatusAoe = string.Equals(mCat, "Status", StringComparison.Ordinal);
                        bool alwaysHitAoe = Projectile_PokemonMove.IsMoveAlwaysHit(caster, victim, map, this.Props.accuracy, this.Props.alwaysHitInWeather);
                        if (!alwaysHitAoe && !Projectile_PokemonMove.RollMoveHit(caster, victim, map, this.Props.accuracy, this.Props.alwaysHitInWeather, isStatusAoe))
                        {
                            MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "未命中!", new Color(0.8f, 0.8f, 0.85f), 1.8f);
                            continue;
                        }
                        CompPokemon vCompPre = victim.TryGetComp<CompPokemon>();
                        string casterAtkAb = casterComp != null ? casterComp.GetEffectiveAbilityName(caster) : "";
                        string vPreAb = vCompPre != null ? vCompPre.GetEffectiveAbilityName(victim) : "";
                        bool aoeWeatherSuppressed = PokemonTraitRuntime.IsWeatherSuppressed(map, caster, victim);
                        if (!alwaysHitAoe && vCompPre != null)
                        {
                            bool ignoreDefAoeDodge = PokemonTraitRuntime.IsMoldBreaker(casterAtkAb);
                            if (!ignoreDefAoeDodge && !aoeWeatherSuppressed && map != null && map.weatherManager != null && map.weatherManager.curWeather != null)
                            {
                                WeatherDef cwAoe = map.weatherManager.curWeather;
                                bool snowDodgeAoe = (vPreAb == "雪隐") && (cwAoe.snowRate > 0.05f || (victim.Position.InBounds(map) && victim.Position.GetTemperature(map) <= 2f));
                                bool sandDodgeAoe = (vPreAb == "沙隐") && (cwAoe.windSpeedFactor >= 1.20f
                                    || cwAoe.defName.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0
                                    || cwAoe.defName.IndexOf("DryThunderstorm", StringComparison.OrdinalIgnoreCase) >= 0);
                                if ((snowDodgeAoe || sandDodgeAoe) && Rand.Chance(0.20f))
                                {
                                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, snowDodgeAoe ? "雪隐·闪避!" : "沙隐·闪避!", new Color(0.82f, 0.94f, 1.0f), 2.0f);
                                    continue;
                                }
                            }
                            float envDodgeAoe = PokemonElementalComboHelper.GetTerrainAndLightDodgeBonus(victim, map)
                                + PokemonSquadSynergyHelper.GetSquadDodgeBonus(victim);
                            if (envDodgeAoe > 0.01f && Rand.Chance(Mathf.Min(0.45f, envDodgeAoe)))
                            {
                                MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "地形身法·闪避!", new Color(0.75f, 0.88f, 1.0f), 1.9f);
                                continue;
                            }
                        }
                        bool immuneByAbility = false;
                        // 传入 rawMoveType，确保 ComputeMoveDamage 内部通过 ResolveEffectiveMoveType 保留皮肤 1.20x 倍率且不重复叠加
                        float dmg = Projectile_PokemonMove.ComputeMoveDamage(
                            caster, victim, rawMoveType, mCat, this.Props.powerOverride, info,
                            out immuneByAbility, true, curAbDefName, curMoveLabelTop, this.Props.recoilRatio
                        );
                        if (immuneByAbility && vCompPre != null)
                        {
                            string immLabel = (vCompPre.IsAirBalloonActive() && mType == "地面")
                                ? "气球免地!"
                                : ((string.Equals(vCompPre.activeSpecialForm, "giratina_origin", StringComparison.Ordinal) && mType == "地面" && !PokemonTraitRuntime.IsFloatingTrait(vPreAb))
                                    ? "起源浮游免疫!"
                                    : (vPreAb + "免疫!"));
                            MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, immLabel, info.textColor, 2.0f);
                            continue;
                        }
                        string aoeComboTag;
                        bool aoeDreamHeal;
                        PokemonElementalComboHelper.EvaluateComboMultiplier(
                            caster, victim, mType, curAbDefName, out aoeComboTag, out aoeDreamHeal);
                        if (!immuneByAbility && dmg > 0f)
                        {
                            CompPokemon vComp = vCompPre;
                            float vEff = 1.0f;
                            if (mType == "星晶")
                            {
                                vEff = (vComp != null && vComp.IsTerastallized(victim)) ? 2.0f : 1.15f;
                            }
                            else if (vComp != null)
                            {
                                string vt1, vt2;
                                vComp.GetDefenseTypes(victim, out vt1, out vt2);
                                vEff = Projectile_PokemonMove.ComputeRawTypeEffectiveness(mType, vt1, vt2, casterAtkAb);
                            }
                            if (vComp != null && vEff >= 1.9f
                                && !PokemonTraitRuntime.HasEnemyUnnerve(victim, map)
                                && string.Equals(PokemonHeldItemHelper.GetResistBerryElement(vComp.heldItemDefName), mType, StringComparison.Ordinal))
                            {
                                dmg *= 0.50f;
                                vComp.heldItemDefName = "";
                                vComp.TriggerUnburdenIfApplicable(victim);
                                MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "抗性果发动·伤害减半!", new Color(0.75f, 0.96f, 0.55f), 2.1f);
                            }
                            int nHits = Projectile_PokemonMove.RollHitCount(this.Props.hitCountMin, this.Props.hitCountMax);
                            if (casterComp != null)
                            {
                                nHits = PokemonTraitRuntime.AdjustHitCountByTrait(casterAtkAb, this.Props.hitCountMax, nHits);
                            }
                            bool wasDowned = victim.Downed;
                            float victimDealt = 0f;
                            for (int hi = 0; hi < nHits; hi++)
                            {
                                if (victim.Dead) break;
                                DamageInfo dinfo = new DamageInfo(
                                    info.damageDef != null ? info.damageDef : DamageDefOf.Blunt,
                                    dmg, 0.45f, -1f, caster, null, null,
                                    DamageInfo.SourceCategory.ThingOrUnknown, victim,
                                    true, true, QualityCategory.Normal, true, false
                                );
                                PokemonTraitRuntime.ApplyPokemonMoveDamage(victim, dinfo, isAoePhysical, casterAtkAb);
                                totalDrained += dmg;
                                victimDealt += dmg;
                            }
                            // 亲子爱：AOE 非自爆单段攻击招式对存活目标追加一次 35% 威力二段击（不计入 totalDrained/victimDealt，不重复触发吸血、反伤与贝壳铃）
                            if (!victim.Dead && dmg > 0f && nHits == 1 && spec != "selfdestruct" && casterComp != null && casterAtkAb == "亲子爱")
                            {
                                float aoeSecondDmg = dmg * 0.35f;
                                if (aoeSecondDmg > 0.1f)
                                {
                                    DamageInfo dinfo2 = new DamageInfo(
                                        info.damageDef != null ? info.damageDef : DamageDefOf.Blunt,
                                        aoeSecondDmg, 0.45f, -1f, caster, null, null,
                                        DamageInfo.SourceCategory.ThingOrUnknown, victim,
                                        true, true, QualityCategory.Normal, true, false
                                    );
                                    PokemonTraitRuntime.ApplyPokemonMoveDamage(victim, dinfo2, isAoePhysical, casterAtkAb);
                                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "亲子爱·二段追击!", new Color(1.0f, 0.80f, 0.45f), 1.9f);
                                }
                            }
                            if (victimDealt > 0f)
                            {
                                if (vComp != null && vPreAb == "污泥浆")
                                {
                                    oozeDrainPool += victimDealt;
                                    lastOozeTarget = victim;
                                }
                                else
                                {
                                    normalDrainPool += victimDealt;
                                }
                                PokemonElementalComboHelper.TriggerComboSideEffects(
                                    caster, victim, victim.Position, map, mType, curAbDefName, victimDealt, aoeComboTag, aoeDreamHeal);
                                if (casterComp != null)
                                {
                                    bool isAoeMelee = isAoePhysical && caster.Position.DistanceToSquared(victim.Position) <= 6.5f;
                                    PokemonTraitRuntime.OnDealDamagePost(caster, casterComp, victim, victimDealt, isAoeMelee, wasDowned);
                                }
                                if (vComp != null)
                                {
                                    PokemonTraitRuntime.OnHitByElementalMove(caster, victim, vComp, mType, isAoePhysical, victimDealt);
                                }
                                if (!wasDowned && (victim.Dead || victim.Downed) && GenHostility.HostileTo(caster, victim))
                                {
                                    justDefeatedList.Add(victim);
                                }
                                if (!victim.Dead && vComp != null && victim.Faction == Faction.OfPlayer)
                                {
                                    RimPokeMechanics.TryInflictBattleStrain(victim, vComp, false);
                                }
                            }
                            if ((mType == "电" && victim.RaceProps != null && victim.RaceProps.IsMechanoid)
                                || (mType == "火" && victim.RaceProps != null && victim.RaceProps.Insect && vComp == null))
                            {
                                Projectile_PokemonMove.ApplyElementalEnvironmentEffect(caster, victim, victim.Position, map, mType, dmg);
                            }
                            if (!victim.Dead && vComp != null && vEff >= 1.9f
                                && string.Equals(vComp.heldItemDefName, "PKC_WeaknessPolicy", StringComparison.Ordinal)
                                && Find.TickManager.TicksGame >= vComp.heldItemCooldownUntilTick)
                            {
                                vComp.heldItemCooldownUntilTick = Find.TickManager.TicksGame + 5000;
                                ApplyStatusByDefName(victim, "PKC_SwordsDanceBuff");
                                ApplyStatusByDefName(victim, "PKC_SpAtkUp");
                                MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "弱点保险爆发!", new Color(1.0f, 0.45f, 0.35f), 2.3f);
                            }
                            if (!victim.Dead)
                            {
                                float secMultAoe = PokemonTraitRuntime.GetSecondaryEffectChanceMult(casterAtkAb, vPreAb);
                                if (!string.IsNullOrEmpty(this.Props.applyHediffDefName))
                                {
                                    float ch = (this.Props.statusChance > 0f ? this.Props.statusChance : 0.25f) * secMultAoe;
                                    if (ch > 0f && Rand.Chance(Mathf.Clamp01(ch)))
                                    {
                                        ApplyStatusByDefName(victim, this.Props.applyHediffDefName, caster);
                                    }
                                }
                                else if (info.statusHediff != null && secMultAoe > 0f && Rand.Chance(Mathf.Clamp01(info.statusChance * secMultAoe)))
                                {
                                    ApplyStatusHediff(victim, info.statusHediff, caster);
                                }
                                if (!string.IsNullOrEmpty(this.Props.foeDebuffHediff) && secMultAoe > 0f)
                                {
                                    float ch2 = (this.Props.statusChance > 0f ? this.Props.statusChance : 0.25f) * secMultAoe;
                                    if (ch2 > 0f && Rand.Chance(Mathf.Clamp01(ch2)))
                                    {
                                        ApplyStatusByDefName(victim, this.Props.foeDebuffHediff, caster);
                                    }
                                }
                            }
                            hitCount++;
                        }
                    }
                }
                Projectile_PokemonMove.ApplyElementalEnvironmentEffect(caster, null, center, map, mType, this.Props.powerOverride > 0f ? this.Props.powerOverride : info.basePower);
                PokemonElementalComboHelper.TryDamageEnemyCoverAt(caster, center, map, mType, this.Props.powerOverride > 0f ? this.Props.powerOverride : info.basePower);
                if (this.Props.drainRatio > 0f && !caster.Dead)
                {
                    if (normalDrainPool > 0f)
                    {
                        HealPawnWounds(caster, Mathf.Clamp(normalDrainPool * this.Props.drainRatio, 3f, 40f));
                    }
                    if (oozeDrainPool > 0f)
                    {
                        float oozeBacklash = Mathf.Clamp(oozeDrainPool * this.Props.drainRatio, 2f, 38f) * 0.65f;
                        DamageInfo oozeDmg = new DamageInfo(
                            DamageDefOf.Burn, oozeBacklash, 0f, -1f, lastOozeTarget, null, null,
                            DamageInfo.SourceCategory.ThingOrUnknown, caster, false, false, QualityCategory.Normal, false, false
                        );
                        caster.TakeDamage(oozeDmg);
                        if (caster.Spawned && caster.Map != null)
                        {
                            MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), caster.Map, "污泥浆·反噬吸血!", new Color(0.75f, 0.35f, 0.85f), 2.1f);
                        }
                    }
                }
                if (hitCount > 0 && !caster.Dead && !string.IsNullOrEmpty(this.Props.selfBoostHediff))
                {
                    ApplyStatusByDefName(caster, this.Props.selfBoostHediff);
                }
                if (hitCount > 0 && !caster.Dead && PokemonDefOf.PKC_Dynamaxed != null && caster.health != null && caster.health.hediffSet != null
                    && caster.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    PokemonGimmickHelper.ApplyMaxMoveSideEffect(caster, center, map, mType);
                }
                CompPokemon cComp = caster.TryGetComp<CompPokemon>();
                if (spec == "selfdestruct" && PokemonDefOf.PKC_Fainted != null && caster.health != null && caster.health.hediffSet != null)
                {
                    Vector3 blastPos = center.ToVector3Shifted();
                    PokemonVfxHelper.SpawnShockwaveRing(map, blastPos, info.textColor, 4.2f, 26);
                    PokemonVfxFrames.Spawn(map, center, "Hybrid150/Burst", 0, blastPos, blastPos, info.textColor, 2.4f, 24, false, "", 0f);
                    PokemonVfxFrames.Spawn(map, center, "PixelFx133/Smoke", 0, blastPos, blastPos, new Color(0.95f, 0.90f, 0.85f, 0.85f), 2.2f, 28, false, "", 0f);
                    ApplyStatusByDefName(caster, PokemonDefOf.PKC_Fainted.defName);
                    Messages.Message(string.Format("{0} 施展【{1}】引爆全场并进入濒死保护状态！", caster.LabelShortCap, this.parent.def.label),
                        caster, MessageTypeDefOf.NeutralEvent, false);
                }
                else if (this.Props.recoilRatio > 0f && totalDrained > 0f && !caster.Dead
                    && (cComp == null || !PokemonTraitRuntime.IsRecoilImmune(cComp.GetEffectiveAbilityName(caster))))
                {
                    DamageInfo rinfo = new DamageInfo(
                        DamageDefOf.Blunt, Mathf.Clamp(totalDrained * this.Props.recoilRatio * 0.3f, 2f, 12f), 0f, -1f,
                        caster, null, null, DamageInfo.SourceCategory.ThingOrUnknown, caster, false, false, QualityCategory.Normal, false, false
                    );
                    caster.TakeDamage(rinfo);
                }
                if (cComp != null && totalDrained > 0f && !caster.Dead
                    && string.Equals(cComp.heldItemDefName, "PKC_ShellBell", StringComparison.Ordinal))
                {
                    HealPawnWounds(caster, Mathf.Clamp(totalDrained * 0.22f, 2f, 18f));
                }
                if (cComp != null && hitCount > 0)
                {
                    if (!caster.Dead && justDefeatedList.Count > 0)
                    {
                        string killAoeAb = cComp.GetEffectiveAbilityName(caster);
                        for (int ki = 0; ki < justDefeatedList.Count; ki++)
                        {
                            if (killAoeAb == "自信过度")
                            {
                                ApplyStatusByDefName(caster, "PKC_SwordsDanceBuff");
                            }
                            else if (killAoeAb == "异兽提升")
                            {
                                string boostDefAoe = cComp.Props != null && cComp.Props.baseSpA > cComp.Props.baseAtk
                                    ? "PKC_SpAtkUp" : "PKC_SwordsDanceBuff";
                                ApplyStatusByDefName(caster, boostDefAoe);
                            }
                            cComp.TryAutoAwakenBattleBondOnKill(caster);
                        }
                    }
                    if (caster.Faction == Faction.OfPlayer)
                    {
                        cComp.AddExperience(10, true);
                        for (int ki = 0; ki < justDefeatedList.Count; ki++)
                        {
                            Pawn deadV = justDefeatedList[ki];
                            cComp.GrantEvFromDefeated(deadV);
                            RimPokeMechanics.TryDarkTypePickpocketLoot(caster, deadV, map);
                        }
                        if (this.Props.powerOverride >= 22f && !caster.Dead)
                        {
                            RimPokeMechanics.TryInflictBattleStrain(caster, cComp, true);
                        }
                    }
                }
                return;
            }

            if (kind == "status")
            {
                IntVec3 center = target.Cell;
                if (!center.InBounds(map)) return;
                if (spec == "clear_effects")
                {
                    float cRad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 5.0f;
                    bool isHazeAll = string.Equals(curAbDefName, "PKC_Ab_Haze", StringComparison.Ordinal);
                    bool isEnemyAndHazardOnly = string.Equals(curAbDefName, "PKC_Ab_Defog", StringComparison.Ordinal)
                        || string.Equals(curAbDefName, "PKC_Ab_TidyUp", StringComparison.Ordinal);
                    IntVec3 fxPos = isHazeAll ? caster.Position : center;
                    PokemonTypeChart.SpawnElementalImpactEffects(map, fxPos, info);
                    string bannerText = isHazeAll
                        ? (this.parent.def.label + "·范围净场!")
                        : (isEnemyAndHazardOnly ? (this.parent.def.label + "·驱障破盾!") : (this.parent.def.label + "·范围清场!"));
                    MoteMaker.ThrowText(fxPos.ToVector3Shifted(), map, bannerText, info.textColor, 2.3f);

                    HashSet<int> visitedPawns = new HashSet<int>();
                    IntVec3[] scanCenters = (isEnemyAndHazardOnly && center != caster.Position)
                        ? new IntVec3[] { center, caster.Position }
                        : new IntVec3[] { caster.Position };
                    for (int sc = 0; sc < scanCenters.Length; sc++)
                    {
                        foreach (IntVec3 c in GenRadial.RadialCellsAround(scanCenters[sc], cRad, true))
                        {
                            if (!c.InBounds(map)) continue;
                            List<Thing> tl = new List<Thing>(c.GetThingList(map));
                            for (int i = 0; i < tl.Count; i++)
                            {
                                Pawn p = tl[i] as Pawn;
                                if (p != null && !p.Dead && visitedPawns.Add(p.thingIDNumber))
                                {
                                    if (isEnemyAndHazardOnly)
                                    {
                                        if (GenHostility.HostileTo(caster, p))
                                        {
                                            ClearPositiveBuffsOnly(p);
                                        }
                                        else if (p.health != null && p.health.hediffSet != null && PokemonDefOf.PKC_EntryHazardDebuff != null)
                                        {
                                            Hediff eh = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_EntryHazardDebuff);
                                            if (eh != null) p.health.RemoveHediff(eh);
                                        }
                                    }
                                    else
                                    {
                                        ClearBuffsAndHazards(p);
                                    }
                                }
                                Building_FieldHazard hz = tl[i] as Building_FieldHazard;
                                if (hz != null && !hz.Destroyed)
                                {
                                    bool isCasterPlayer = caster.Faction == Faction.OfPlayer;
                                    if (!isEnemyAndHazardOnly || hz.friendlyToPlayer != isCasterPlayer)
                                    {
                                        hz.Destroy(DestroyMode.Vanish);
                                    }
                                }
                            }
                        }
                    }
                    return;
                }
                float rad = this.Props.aoeRadius > 0.1f ? this.Props.aoeRadius : 1.0f;
                bool safeFriendStatus = RimPokeMod.Settings.friendlyFireSafe;
                PokemonTypeChart.SpawnElementalImpactEffects(map, center, info);
                MoteMaker.ThrowText(center.ToVector3Shifted(), map, this.parent.def.label + "!", info.textColor, 2.2f);
                foreach (IntVec3 c in GenRadial.RadialCellsAround(center, rad, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn victim = tl[i] as Pawn;
                        if (victim == null || victim == caster || victim.Dead) continue;
                        if (safeFriendStatus && !GenHostility.HostileTo(caster, victim)) continue;
                        if (PokemonTraitRuntime.IsSameValidFaction(caster, victim) && (safeFriendStatus || caster.Faction != Faction.OfPlayer)) continue;
                        if (!Projectile_PokemonMove.RollMoveHit(caster, victim, map, this.Props.accuracy, this.Props.alwaysHitInWeather, true))
                        {
                            MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "未命中!", new Color(0.8f, 0.8f, 0.85f), 1.8f);
                            continue;
                        }
                        ApplyStatusByDefName(victim, this.Props.applyHediffDefName, caster);
                        if (!string.IsNullOrEmpty(this.Props.foeDebuffHediff))
                        {
                            ApplyStatusByDefName(victim, this.Props.foeDebuffHediff, caster);
                        }
                    }
                }
                return;
            }

            if (kind == "buff")
            {
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, map, 1.8f);
                MoteMaker.ThrowText(vp, map, this.parent.def.label + "!", info.textColor, 2.2f);
                if (!string.IsNullOrEmpty(this.Props.applyHediffDefName))
                {
                    HediffDef hd = DefDatabase<HediffDef>.GetNamed(this.Props.applyHediffDefName, false);
                    if (hd != null && caster.health != null && caster.health.hediffSet != null)
                    {
                        Hediff oldH = caster.health.hediffSet.GetFirstHediffOfDef(hd);
                        if (oldH != null) caster.health.RemoveHediff(oldH);
                        caster.health.AddHediff(HediffMaker.MakeHediff(hd, caster, null), null, null, null);
                    }
                }
                PokemonAudio.PlaySfx("StatUp", map, caster.Position);
                return;
            }

            if (kind == "heal")
            {
                float rad = this.Props.aoeRadius;
                float amount = this.Props.healAmount > 0f ? this.Props.healAmount : 32f;
                if (!PokemonTraitRuntime.IsWeatherSuppressed(map, caster, null)
                    && map.weatherManager != null && map.weatherManager.curWeather != null
                    && map.weatherManager.curWeather.rainRate < 0.05f && GenLocalDate.HourInteger(map) >= 7 && GenLocalDate.HourInteger(map) <= 17)
                {
                    amount *= 1.25f;
                }
                Vector3 vp = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                FleckMaker.ThrowDustPuffThick(vp, map, 1.8f, new Color(0.75f, 1.0f, 0.80f));
                MoteMaker.ThrowText(vp, map, this.parent.def.label + "!", new Color(0.65f, 1.0f, 0.72f), 2.2f);

                if (rad > 0.1f)
                {
                    foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, rad, true))
                    {
                        if (!c.InBounds(map)) continue;
                        List<Thing> tl = c.GetThingList(map);
                        for (int i = 0; i < tl.Count; i++)
                        {
                            Pawn ally = tl[i] as Pawn;
                            if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                            {
                                HealPawnWounds(ally, amount);
                            }
                        }
                    }
                }
                else
                {
                    Pawn allyHeal = target.Thing as Pawn;
                    if (allyHeal != null && !allyHeal.Dead && (allyHeal == caster || PokemonTraitRuntime.IsSameValidFaction(allyHeal, caster)))
                    {
                        HealPawnWounds(allyHeal, amount);
                        if (allyHeal != caster)
                        {
                            FleckMaker.ThrowLightningGlow(allyHeal.Position.ToVector3Shifted(), map, 1.5f);
                            PokemonVfxHelper.SpawnHealHeartVisual(map, allyHeal.DrawPos);
                        }
                    }
                    else
                    {
                        HealPawnWounds(caster, amount);
                    }
                }
                PokemonAudio.PlaySfx("HealJingle", map, caster.Position);
                return;
            }

            if (kind == "wish")
            {
                Vector3 vpos = caster.Position.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vpos, map, 3.0f);
                MoteMaker.ThrowText(vpos, map, "千年星愿!", new Color(1.0f, 0.92f, 0.45f), 2.8f);

                List<Thing> gifts = new List<Thing>();
                if (PokemonDefOf.PKC_RareCandy != null)
                {
                    Thing rc = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                    rc.stackCount = 3;
                    gifts.Add(rc);
                }
                if (PokemonDefOf.PKC_UltraBall != null)
                {
                    Thing ub = ThingMaker.MakeThing(PokemonDefOf.PKC_UltraBall, null);
                    ub.stackCount = 2;
                    gifts.Add(ub);
                }
                if (PokemonDefOf.PKC_Nugget != null && PokemonDefOf.PKC_StarPiece != null)
                {
                    gifts.Add(ThingMaker.MakeThing(Rand.Chance(0.5f) ? PokemonDefOf.PKC_Nugget : PokemonDefOf.PKC_StarPiece, null));
                }
                ThingDef[] stones = new ThingDef[]
                {
                    PokemonDefOf.PKC_FireStone, PokemonDefOf.PKC_WaterStone, PokemonDefOf.PKC_ThunderStone,
                    PokemonDefOf.PKC_LeafStone, PokemonDefOf.PKC_MoonStone, PokemonDefOf.PKC_SunStone,
                    PokemonDefOf.PKC_IceStone, PokemonDefOf.PKC_ShinyStone, PokemonDefOf.PKC_DuskStone,
                    PokemonDefOf.PKC_DawnStone, PokemonDefOf.PKC_LinkingCord
                };
                ThingDef st = stones[Rand.Range(0, stones.Length)];
                if (st != null) gifts.Add(ThingMaker.MakeThing(st, null));
                if (Rand.Chance(0.25f) && PokemonDefOf.PKC_MasterBall != null)
                {
                    gifts.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null));
                }
                DropPodUtility.DropThingsNear(caster.Position, map, gifts, 110, false, false, true, false, false, Faction.OfPlayer);

                foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, 8f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn ally = tl[i] as Pawn;
                        if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                        {
                            HealPawnWounds(ally, 24f);
                        }
                    }
                }
                Find.LetterStack.ReceiveLetter(
                    "基拉祈的千年星愿实现！",
                    string.Format("{0} 向流星许下千年星愿，礼物空投箱已降落在附近，并温和治愈了周围伙伴的伤势！", caster.LabelShortCap),
                    LetterDefOf.PositiveEvent,
                    new TargetInfo(caster),
                    null, null, null, null
                );
            }
        }

        private static void CureNegativeStatuses(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) return;
            List<Hediff> hl = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                Hediff h = hl[i];
                if ((PokemonDefOf.PKC_Paralysis != null && h.def == PokemonDefOf.PKC_Paralysis)
                    || (PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                    || (PokemonDefOf.PKC_ElementBurn != null && h.def == PokemonDefOf.PKC_ElementBurn)
                    || (PokemonDefOf.PKC_FrostChill != null && h.def == PokemonDefOf.PKC_FrostChill)
                    || (PokemonDefOf.PKC_LeechSeeded != null && h.def == PokemonDefOf.PKC_LeechSeeded)
                    || (PokemonDefOf.PKC_PerishCurse != null && h.def == PokemonDefOf.PKC_PerishCurse)
                    || (PokemonDefOf.PKC_EntryHazardDebuff != null && h.def == PokemonDefOf.PKC_EntryHazardDebuff)
                    || (PokemonDefOf.PKC_BadlyPoisoned != null && h.def == PokemonDefOf.PKC_BadlyPoisoned)
                    || (PokemonDefOf.PKC_RootSnare != null && h.def == PokemonDefOf.PKC_RootSnare)
                    || (PokemonDefOf.PKC_BlindDaze != null && h.def == PokemonDefOf.PKC_BlindDaze)
                    || h.def == HediffDefOf.ToxicBuildup)
                {
                    p.health.RemoveHediff(h);
                }
            }
        }

        public static void ClearPositiveBuffsOnly(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) return;
            List<Hediff> hl = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                Hediff h = hl[i];
                if ((PokemonDefOf.PKC_SwordsDanceBuff != null && h.def == PokemonDefOf.PKC_SwordsDanceBuff)
                    || (PokemonDefOf.PKC_DragonDanceBuff != null && h.def == PokemonDefOf.PKC_DragonDanceBuff)
                    || (PokemonDefOf.PKC_IronDefenseBuff != null && h.def == PokemonDefOf.PKC_IronDefenseBuff)
                    || (PokemonDefOf.PKC_CalmMindBuff != null && h.def == PokemonDefOf.PKC_CalmMindBuff)
                    || (PokemonDefOf.PKC_SpAtkUp != null && h.def == PokemonDefOf.PKC_SpAtkUp)
                    || (PokemonDefOf.PKC_SpDefUp != null && h.def == PokemonDefOf.PKC_SpDefUp)
                    || (PokemonDefOf.PKC_SpeedUp != null && h.def == PokemonDefOf.PKC_SpeedUp)
                    || (PokemonDefOf.PKC_ReflectWall != null && h.def == PokemonDefOf.PKC_ReflectWall)
                    || (PokemonDefOf.PKC_LightScreenWall != null && h.def == PokemonDefOf.PKC_LightScreenWall)
                    || (PokemonDefOf.PKC_AuroraVeilWall != null && h.def == PokemonDefOf.PKC_AuroraVeilWall)
                    || (PokemonDefOf.PKC_TailwindAura != null && h.def == PokemonDefOf.PKC_TailwindAura)
                    || (PokemonDefOf.PKC_RegenAura != null && h.def == PokemonDefOf.PKC_RegenAura)
                    || (PokemonDefOf.PKC_LevitateBuff != null && h.def == PokemonDefOf.PKC_LevitateBuff)
                    || (PokemonDefOf.PKC_EndureStance != null && h.def == PokemonDefOf.PKC_EndureStance)
                    || (PokemonDefOf.PKC_EvasionUp != null && h.def == PokemonDefOf.PKC_EvasionUp)
                    || (PokemonDefOf.PKC_CritFocus != null && h.def == PokemonDefOf.PKC_CritFocus)
                    || (PokemonDefOf.PKC_SafeguardAura != null && h.def == PokemonDefOf.PKC_SafeguardAura))
                {
                    p.health.RemoveHediff(h);
                }
            }
        }

        public static void ClearBuffsAndHazards(Pawn p)
        {
            ClearPositiveBuffsOnly(p);
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null || PokemonDefOf.PKC_EntryHazardDebuff == null) return;
            Hediff eh = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_EntryHazardDebuff);
            if (eh != null)
            {
                p.health.RemoveHediff(eh);
            }
        }

        private static void HealPawnWounds(Pawn ally, float amount)
        {
            if (ally == null || ally.Dead || ally.health == null || ally.health.hediffSet == null) return;
            float pool = amount;
            List<Hediff> hl = new List<Hediff>(ally.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count && pool > 0f; i++)
            {
                Hediff_Injury inj = hl[i] as Hediff_Injury;
                if (inj != null && !inj.IsPermanent())
                {
                    float delta = Math.Min(pool, inj.Severity);
                    inj.Heal(delta);
                    pool -= delta;
                }
            }
        }

        private static void ApplyStatusByDefName(Pawn p, string defName)
        {
            ApplyStatusByDefName(p, defName, null);
        }

        private static void ApplyStatusByDefName(Pawn p, string defName, Pawn attacker)
        {
            if (p == null || p.Dead || string.IsNullOrEmpty(defName)) return;
            HediffDef hd = DefDatabase<HediffDef>.GetNamed(defName, false);
            if (hd != null) ApplyStatusHediff(p, hd, attacker);
        }

        private static void ApplyStatusHediff(Pawn p, HediffDef hd)
        {
            ApplyStatusHediff(p, hd, null);
        }

        private static void ApplyStatusHediff(Pawn p, HediffDef hd, Pawn attacker)
        {
            if (p == null || p.Dead || hd == null) return;
            Projectile_PokemonMove.ApplyStatusByDefNameStatic(p, hd.defName, attacker);
        }
    }

    public class PokemonLearnsetEntry
    {
        public int reqLevel;
        public string abilityDefName;

        public PokemonLearnsetEntry(int reqLevel, string abilityDefName)
        {
            this.reqLevel = reqLevel;
            this.abilityDefName = abilityDefName;
        }
    }

    public static class PokemonAbilityLearnset
    {
        private static readonly string[] TmPoolDefNames = new string[]
        {
            "PKC_Ab_Flamethrower", "PKC_Ab_HydroPump", "PKC_Ab_Thunderbolt", "PKC_Ab_LeafStorm",
            "PKC_Ab_IceBeam", "PKC_Ab_AuraSphere", "PKC_Ab_SludgeBomb", "PKC_Ab_EarthPower",
            "PKC_Ab_AirSlash", "PKC_Ab_Psychic", "PKC_Ab_BugBuzz", "PKC_Ab_StoneEdge",
            "PKC_Ab_ShadowBall", "PKC_Ab_DragonPulse", "PKC_Ab_DarkPulse", "PKC_Ab_FlashCannon",
            "PKC_Ab_Moonblast", "PKC_Ab_HyperBeam",
            "PKC_Ab_ThunderWave", "PKC_Ab_WillOWisp", "PKC_Ab_SleepPowder", "PKC_Ab_Toxic",
            "PKC_Ab_SwordsDance", "PKC_Ab_DragonDance", "PKC_Ab_IronDefense", "PKC_Ab_CalmMind",
            "PKC_Ab_Recover", "PKC_Ab_Synthesis",
            "PKC_Ab_FireBlast", "PKC_Ab_Surf", "PKC_Ab_Thunder", "PKC_Ab_SolarBeam",
            "PKC_Ab_Blizzard", "PKC_Ab_Earthquake", "PKC_Ab_Hurricane", "PKC_Ab_DracoMeteor"
        };

        public static List<AbilityDef> GetAllTmLearnableAbilityDefs()
        {
            List<AbilityDef> list = new List<AbilityDef>();
            for (int i = 0; i < TmPoolDefNames.Length; i++)
            {
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(TmPoolDefNames[i], false);
                if (ad != null) list.Add(ad);
            }
            return list;
        }

        public static List<AbilityDef> GetEligibleTmAbilityDefs(CompProperties_Pokemon props)
        {
            if (props != null && !string.IsNullOrEmpty(props.speciesKey))
            {
                List<AbilityDef> official = PokemonLearnsetCatalog.GetEligibleTmAbilityDefs(props.speciesKey);
                if (official.Count > 0)
                {
                    return official;
                }
                PokemonLearnsetDef ls = PokemonLearnsetCatalog.GetFor(props.speciesKey);
                if (ls != null)
                {
                    return official;
                }
            }
            return GetAllTmLearnableAbilityDefs();
        }

        private static string GetTier1Def(string typeZh)
        {
            if (typeZh == "火") return "PKC_Ab_Ember";
            if (typeZh == "水") return "PKC_Ab_WaterGun";
            if (typeZh == "电") return "PKC_Ab_ThunderShock";
            if (typeZh == "草") return "PKC_Ab_RazorLeaf";
            if (typeZh == "冰") return "PKC_Ab_PowderSnow";
            if (typeZh == "格斗") return "PKC_Ab_RockSmash";
            if (typeZh == "毒") return "PKC_Ab_Acid";
            if (typeZh == "地面") return "PKC_Ab_MudSlap";
            if (typeZh == "飞行") return "PKC_Ab_Gust";
            if (typeZh == "超能力") return "PKC_Ab_Confusion";
            if (typeZh == "虫") return "PKC_Ab_StruggleBug";
            if (typeZh == "岩石") return "PKC_Ab_RockThrow";
            if (typeZh == "幽灵") return "PKC_Ab_Astonish";
            if (typeZh == "龙") return "PKC_Ab_DragonBreath";
            if (typeZh == "恶") return "PKC_Ab_Snarl";
            if (typeZh == "钢") return "PKC_Ab_MetalClaw";
            if (typeZh == "妖精") return "PKC_Ab_FairyWind";
            return "PKC_Ab_QuickAttack";
        }

        private static string GetTier3Def(string typeZh)
        {
            if (typeZh == "火") return "PKC_Ab_Flamethrower";
            if (typeZh == "水") return "PKC_Ab_HydroPump";
            if (typeZh == "电") return "PKC_Ab_Thunderbolt";
            if (typeZh == "草") return "PKC_Ab_LeafStorm";
            if (typeZh == "冰") return "PKC_Ab_IceBeam";
            if (typeZh == "格斗") return "PKC_Ab_AuraSphere";
            if (typeZh == "毒") return "PKC_Ab_SludgeBomb";
            if (typeZh == "地面") return "PKC_Ab_EarthPower";
            if (typeZh == "飞行") return "PKC_Ab_AirSlash";
            if (typeZh == "超能力") return "PKC_Ab_Psychic";
            if (typeZh == "虫") return "PKC_Ab_BugBuzz";
            if (typeZh == "岩石") return "PKC_Ab_StoneEdge";
            if (typeZh == "幽灵") return "PKC_Ab_ShadowBall";
            if (typeZh == "龙") return "PKC_Ab_DragonPulse";
            if (typeZh == "恶") return "PKC_Ab_DarkPulse";
            if (typeZh == "钢") return "PKC_Ab_FlashCannon";
            if (typeZh == "妖精") return "PKC_Ab_Moonblast";
            return "PKC_Ab_HyperBeam";
        }

        private static string GetTacticalDef(string typeZh)
        {
            if (typeZh == "电") return "PKC_Ab_ThunderWave";
            if (typeZh == "火" || typeZh == "幽灵") return "PKC_Ab_WillOWisp";
            if (typeZh == "草" || typeZh == "虫") return "PKC_Ab_SleepPowder";
            if (typeZh == "毒" || typeZh == "恶") return "PKC_Ab_Toxic";
            if (typeZh == "格斗" || typeZh == "钢" || typeZh == "一般") return "PKC_Ab_SwordsDance";
            if (typeZh == "龙" || typeZh == "飞行") return "PKC_Ab_DragonDance";
            if (typeZh == "岩石" || typeZh == "地面" || typeZh == "水") return "PKC_Ab_IronDefense";
            return "PKC_Ab_CalmMind";
        }

        private static string GetSupportDef(string typeZh, string workSpecialty)
        {
            if (!string.IsNullOrEmpty(workSpecialty) && workSpecialty.Contains("医疗"))
            {
                return "PKC_Ab_Recover";
            }
            if (typeZh == "草" || typeZh == "妖精" || typeZh == "虫")
            {
                return "PKC_Ab_Synthesis";
            }
            if (typeZh == "超能力" || typeZh == "水" || typeZh == "一般")
            {
                return "PKC_Ab_Recover";
            }
            if (typeZh == "火" || typeZh == "电" || typeZh == "冰" || typeZh == "幽灵")
            {
                return "PKC_Ab_CalmMind";
            }
            if (typeZh == "岩石" || typeZh == "钢")
            {
                return "PKC_Ab_IronDefense";
            }
            return "PKC_Ab_SwordsDance";
        }

        private static string GetUltimateDef(string typeZh)
        {
            if (typeZh == "火") return "PKC_Ab_FireBlast";
            if (typeZh == "水") return "PKC_Ab_Surf";
            if (typeZh == "电") return "PKC_Ab_Thunder";
            if (typeZh == "草") return "PKC_Ab_SolarBeam";
            if (typeZh == "冰") return "PKC_Ab_Blizzard";
            if (typeZh == "地面" || typeZh == "岩石") return "PKC_Ab_Earthquake";
            if (typeZh == "飞行" || typeZh == "虫" || typeZh == "妖精") return "PKC_Ab_Hurricane";
            return "PKC_Ab_DracoMeteor";
        }

        public static List<PokemonLearnsetEntry> GetLearnsetFor(CompProperties_Pokemon props)
        {
            List<PokemonLearnsetEntry> result = new List<PokemonLearnsetEntry>();
            if (props == null) return result;
            string t1 = string.IsNullOrEmpty(props.primaryType) ? "一般" : props.primaryType;
            string t2 = props.secondaryType;

            result.Add(new PokemonLearnsetEntry(1, GetTier1Def(t1)));
            if (!string.IsNullOrEmpty(t2) && t2 != t1)
            {
                result.Add(new PokemonLearnsetEntry(8, GetTier1Def(t2)));
            }
            result.Add(new PokemonLearnsetEntry(12, GetTacticalDef(t1)));

            string sup = GetSupportDef(t1, props.workSpecialty);
            if (sup != GetTacticalDef(t1))
            {
                result.Add(new PokemonLearnsetEntry(20, sup));
            }
            else
            {
                result.Add(new PokemonLearnsetEntry(20, "PKC_Ab_Recover"));
            }

            result.Add(new PokemonLearnsetEntry(26, GetTier3Def(t1)));
            if (!string.IsNullOrEmpty(t2) && t2 != t1)
            {
                result.Add(new PokemonLearnsetEntry(32, GetTier3Def(t2)));
            }
            result.Add(new PokemonLearnsetEntry(42, GetUltimateDef(t1)));

            if (string.Equals(props.speciesKey, "mewtwo", StringComparison.Ordinal))
            {
                result.Add(new PokemonLearnsetEntry(1, "PKC_Ab_Psystrike"));
            }
            else if (string.Equals(props.speciesKey, "jirachi", StringComparison.Ordinal))
            {
                result.Add(new PokemonLearnsetEntry(1, "PKC_Ab_DoomWish"));
            }

            result.Sort(delegate(PokemonLearnsetEntry a, PokemonLearnsetEntry b)
            {
                return a.reqLevel.CompareTo(b.reqLevel);
            });
            return result;
        }
    }
}
