using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public class CompTargetable_AllyPawn : CompTargetable_SinglePawn
    {
        protected override TargetingParameters GetTargetingParameters()
        {
            TargetingParameters tp = new TargetingParameters();
            tp.canTargetPawns = true;
            tp.canTargetAnimals = true;
            tp.canTargetHumans = true;
            tp.canTargetMechs = false;
            tp.canTargetBuildings = false;
            tp.canTargetItems = false;
            tp.neverTargetIncapacitated = false;
            tp.validator = delegate(TargetInfo targ)
            {
                Pawn p = targ.Thing as Pawn;
                if (p == null || p.Dead)
                {
                    return false;
                }
                return p.Faction == Faction.OfPlayer;
            };
            return tp;
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn p = target.Thing as Pawn;
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer)
            {
                if (showMessages)
                {
                    Messages.Message("只能对己方存活的伙伴或殖民者使用。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return base.ValidateTarget(target, showMessages);
        }
    }

    public class CompTargetable_TamePokemon : CompTargetable_SinglePawn
    {
        protected override TargetingParameters GetTargetingParameters()
        {
            TargetingParameters tp = new TargetingParameters();
            tp.canTargetPawns = true;
            tp.canTargetAnimals = true;
            tp.canTargetHumans = false;
            tp.canTargetMechs = false;
            tp.neverTargetIncapacitated = false;
            tp.validator = delegate(TargetInfo targ)
            {
                Pawn p = targ.Thing as Pawn;
                return p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.TryGetComp<CompPokemon>() != null;
            };
            return tp;
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn p = target.Thing as Pawn;
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer || p.TryGetComp<CompPokemon>() == null)
            {
                if (showMessages)
                {
                    Messages.Message("只能对己方存活的宝可梦伙伴使用。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return base.ValidateTarget(target, showMessages);
        }
    }

    public class CompTargetable_EvoStone : CompTargetable_SinglePawn
    {
        protected override TargetingParameters GetTargetingParameters()
        {
            TargetingParameters tp = new TargetingParameters();
            tp.canTargetPawns = true;
            tp.canTargetAnimals = true;
            tp.canTargetHumans = false;
            tp.canTargetMechs = false;
            tp.neverTargetIncapacitated = true;
            tp.validator = delegate(TargetInfo targ)
            {
                Pawn p = targ.Thing as Pawn;
                if (p == null || p.Dead || p.Downed || p.Faction != Faction.OfPlayer)
                {
                    return false;
                }
                CompPokemon comp = p.TryGetComp<CompPokemon>();
                if (comp == null) return false;
                PokemonStoneEvolution evo = comp.FindStoneEvolution(this.parent.def.defName);
                return evo != null && string.IsNullOrEmpty(comp.CheckStoneEvolutionUnmetReason(p, evo));
            };
            return tp;
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn p = target.Thing as Pawn;
            if (p == null || p.Dead || p.Downed || p.Faction != Faction.OfPlayer)
            {
                if (showMessages)
                {
                    Messages.Message("进化石只能对己方清醒的宝可梦使用。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            PokemonStoneEvolution evo = comp != null ? comp.FindStoneEvolution(this.parent.def.defName) : null;
            if (evo == null)
            {
                if (showMessages)
                {
                    Messages.Message(string.Format("{0} 无法与 {1} 产生共鸣。", p.LabelShortCap, this.parent.LabelCap), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            string unmet = comp.CheckStoneEvolutionUnmetReason(p, evo);
            if (!string.IsNullOrEmpty(unmet))
            {
                if (showMessages)
                {
                    Messages.Message(string.Format("{0} 暂无法使用 {1} 进化：{2}", p.LabelShortCap, this.parent.LabelCap, unmet), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return base.ValidateTarget(target, showMessages);
        }
    }

    public class CompProperties_TargetEffectHeal : CompProperties
    {
        public float healAmount = 15f;
        public float tendQuality = 0.75f;
        public bool cureStatuses = false;

        public CompProperties_TargetEffectHeal()
        {
            this.compClass = typeof(CompTargetEffect_PokemonMedicine);
        }
    }

    public class CompTargetEffect_PokemonMedicine : CompTargetEffect
    {
        public CompProperties_TargetEffectHeal Props
        {
            get { return (CompProperties_TargetEffectHeal)this.props; }
        }

        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            return p != null && !p.Dead && p.Faction == Faction.OfPlayer;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null)
            {
                return;
            }

            float remainingHeal = this.Props.healAmount;
            List<Hediff> allHediffs = new List<Hediff>(p.health.hediffSet.hediffs);
            int curedCount = 0;

            for (int i = 0; i < allHediffs.Count; i++)
            {
                Hediff h = allHediffs[i];
                Hediff_Injury injury = h as Hediff_Injury;
                if (injury != null)
                {
                    if (injury.TendableNow(false))
                    {
                        injury.Tended(this.Props.tendQuality, 1f, 0);
                    }
                    if (remainingHeal > 0f && !injury.IsPermanent())
                    {
                        float delta = Math.Min(remainingHeal, injury.Severity);
                        injury.Heal(delta);
                        remainingHeal -= delta;
                        curedCount++;
                    }
                    continue;
                }

                if (this.Props.cureStatuses)
                {
                    if ((PokemonDefOf.PKC_Paralysis != null && h.def == PokemonDefOf.PKC_Paralysis)
                        || (PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                        || (PokemonDefOf.PKC_ElementBurn != null && h.def == PokemonDefOf.PKC_ElementBurn)
                        || (PokemonDefOf.PKC_FrostChill != null && h.def == PokemonDefOf.PKC_FrostChill)
                        || (PokemonDefOf.PKC_Fainted != null && h.def == PokemonDefOf.PKC_Fainted)
                        || h.def == HediffDefOf.ToxicBuildup)
                    {
                        p.health.RemoveHediff(h);
                        curedCount++;
                    }
                }
            }

            if (PokemonDefOf.PKC_HerbRecovery != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
            {
                p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, p, null), null, null, null);
            }

            if (p.Spawned && p.Map != null)
            {
                FleckMaker.ThrowMetaPuff(p.Position.ToVector3Shifted(), p.Map);
            }

            Messages.Message(
                string.Format("已为 {0} 外敷 {1}（处理伤口 {2} 处并加速恢复）。",
                    p.LabelShortCap, this.parent.LabelCap, curedCount),
                p,
                MessageTypeDefOf.PositiveEvent,
                false
            );
        }
    }

    public class CompProperties_TargetEffectCandy : CompProperties
    {
        public int levelsGained = 5;

        public CompProperties_TargetEffectCandy()
        {
            this.compClass = typeof(CompTargetEffect_RareCandy);
        }
    }

    public class CompTargetEffect_RareCandy : CompTargetEffect
    {
        public CompProperties_TargetEffectCandy Props
        {
            get { return (CompProperties_TargetEffectCandy)this.props; }
        }

        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            return p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.TryGetComp<CompPokemon>() != null;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead)
            {
                return;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                return;
            }
            int neededXp = 0;
            int simLevel = comp.EffectiveLevel;
            for (int i = 0; i < this.Props.levelsGained; i++)
            {
                neededXp += (20 + (simLevel + i) * 12);
            }
            comp.AddExperience(neededXp, true);
            if (p.Spawned && p.Map != null)
            {
                FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 1.4f);
            }
        }
    }

    public class CompProperties_TargetEffectEvoStone : CompProperties
    {
        public CompProperties_TargetEffectEvoStone()
        {
            this.compClass = typeof(CompTargetEffect_EvolutionStone);
        }
    }

    public class CompTargetEffect_EvolutionStone : CompTargetEffect
    {
        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead || p.Downed || p.Faction != Faction.OfPlayer)
            {
                return false;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            return comp != null && comp.FindStoneEvolution(this.parent.def.defName) != null;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead || p.Downed)
            {
                return;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                return;
            }
            PokemonStoneEvolution evo = comp.FindStoneEvolution(this.parent.def.defName);
            if (evo == null)
            {
                return;
            }
            string unmet = comp.CheckStoneEvolutionUnmetReason(p, evo);
            if (!string.IsNullOrEmpty(unmet))
            {
                Messages.Message(string.Format("进化失败：{0}（{1}）", unmet, p.LabelShortCap), p, MessageTypeDefOf.RejectInput, false);
                return;
            }
            PokemonUtility.TryEvolvePawn(p, evo.targetDefName, evo.targetLabel);
        }
    }

    public class CompProperties_TargetEffectBuff : CompProperties
    {
        public float healAmount = 0f;
        public bool cureAllStatus = false;
        public string specificHediffToCure = "";
        public bool boostMoveTier = false;
        public bool resetMoveCooldown = false;
        public string grantHediffDefName = "";
        public int friendshipGain = 15;
        public int xpGain = 0;
        public bool isRevive = false;
        public bool fullRevive = false;
        public bool toggleEverstone = false;
        public bool triggerMega = false;
        public bool openNatureMintDialog = false;
        public bool openBottleCapDialog = false;
        public bool maxAllIvs = false;
        public bool openAbilityPatchDialog = false;
        public bool openEvResetDialog = false;
        public string evStatToBoost = "";
        public int evBoostAmount = 0;
        public bool openAbilityCapsule = false;
        public bool refreshAllMoveCooldowns = false;

        public CompProperties_TargetEffectBuff()
        {
            this.compClass = typeof(CompTargetEffect_PokemonBuff);
        }
    }

    public class CompTargetEffect_PokemonBuff : CompTargetEffect
    {
        public CompProperties_TargetEffectBuff Props
        {
            get { return (CompProperties_TargetEffectBuff)this.props; }
        }

        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer)
            {
                return false;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            bool needPokemonComp = this.Props.boostMoveTier || this.Props.resetMoveCooldown
                || this.Props.toggleEverstone || this.Props.triggerMega
                || this.Props.openNatureMintDialog || this.Props.openBottleCapDialog
                || this.Props.maxAllIvs || this.Props.openAbilityPatchDialog
                || this.Props.openEvResetDialog || !string.IsNullOrEmpty(this.Props.evStatToBoost)
                || this.Props.openAbilityCapsule || this.Props.refreshAllMoveCooldowns;
            if (needPokemonComp && comp == null)
            {
                return false;
            }
            if (this.Props.isRevive)
            {
                bool hasFaint = PokemonDefOf.PKC_Fainted != null && p.health != null && p.health.hediffSet != null
                    && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Fainted) != null;
                bool injured = p.health != null && p.health.hediffSet != null && p.health.hediffSet.HasNaturallyHealingInjury();
                if (!p.Downed && !hasFaint && !injured)
                {
                    return false;
                }
            }
            return true;
        }

        private void RefundUsedItem(Pawn user, Pawn target)
        {
            if (this.parent == null || this.parent.def == null) return;
            Map m = (target != null && target.Map != null) ? target.Map : (user != null ? user.Map : null);
            IntVec3 pos = (user != null && user.Spawned && user.Map == m) ? user.Position : (target != null ? target.Position : IntVec3.Invalid);
            if (m != null && pos.IsValid)
            {
                Thing refund = ThingMaker.MakeThing(this.parent.def, null);
                GenPlace.TryPlaceThing(refund, pos, m, ThingPlaceMode.Near, null, null, default(Rot4));
            }
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null)
            {
                return;
            }

            CompPokemon comp = p.TryGetComp<CompPokemon>();
            if (comp != null && !string.IsNullOrEmpty(this.Props.evStatToBoost))
            {
                string stKey = this.Props.evStatToBoost;
                int addAmt = this.Props.evBoostAmount > 0 ? this.Props.evBoostAmount : 10;
                int totalEv = comp.GetTotalEv();
                int curVal = 0;
                string statZh = "HP";
                if (stKey == "hp") { curVal = comp.evHp; statZh = "HP 生命"; }
                else if (stKey == "atk") { curVal = comp.evAtk; statZh = "物攻 Atk"; }
                else if (stKey == "def") { curVal = comp.evDef; statZh = "物防 Def"; }
                else if (stKey == "spa") { curVal = comp.evSpA; statZh = "特攻 SpA"; }
                else if (stKey == "spd") { curVal = comp.evSpD; statZh = "特防 SpD"; }
                else if (stKey == "spe") { curVal = comp.evSpe; statZh = "速度 Spe"; }

                int delta = Math.Min(addAmt, Math.Min(252 - curVal, 510 - totalEv));
                if (delta <= 0)
                {
                    this.RefundUsedItem(user, p);
                    Messages.Message(string.Format("{0} 的【{1}】或总努力值已达上限（252 / 510），营养剂已退还！", p.LabelShortCap, statZh),
                        p, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                if (stKey == "hp") comp.evHp += delta;
                else if (stKey == "atk") comp.evAtk += delta;
                else if (stKey == "def") comp.evDef += delta;
                else if (stKey == "spa") comp.evSpA += delta;
                else if (stKey == "spd") comp.evSpD += delta;
                else if (stKey == "spe") comp.evSpe += delta;

                comp.AddFriendship(this.Props.friendshipGain);
                if (p.Spawned && p.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 1.5f);
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, string.Format("{0} +{1}EV!", statZh, delta), new Color(0.55f, 0.95f, 1.0f), 2.3f);
                }
                Messages.Message(string.Format("已给 {0} 喂饮【{1}】，{2} 努力值 +{3}（总计 {4}/510）！",
                    p.LabelShortCap, this.parent.LabelCap, statZh, delta, comp.GetTotalEv()), p, MessageTypeDefOf.PositiveEvent, false);
                return;
            }

            if (comp != null && this.Props.openAbilityCapsule)
            {
                string a1 = comp.Props.ability1 ?? "";
                string a2 = comp.Props.ability2 ?? "";
                if (comp.abilitySlot == 2 || string.IsNullOrEmpty(a1) || string.IsNullOrEmpty(a2) || string.Equals(a1, a2, StringComparison.Ordinal))
                {
                    this.RefundUsedItem(user, p);
                    string why = comp.abilitySlot == 2 ? "当前为隐藏特性，请使用【特性膏药】" : "该物种仅有一种常规特性";
                    Messages.Message(string.Format("{0} 无法使用特性胶囊：{1}，胶囊已退还！", p.LabelShortCap, why),
                        p, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                int nextSlot = comp.abilitySlot == 1 ? 0 : 1;
                comp.AssignOfficialAbility(false, nextSlot);
                comp.AddFriendship(this.Props.friendshipGain);
                if (p.Spawned && p.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 1.8f);
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "特性切换·" + comp.abilityName + "!", new Color(0.65f, 0.88f, 1.0f), 2.4f);
                }
                Messages.Message(string.Format("特性胶囊生效！{0} 的特性已切换为【{1}】！", p.LabelShortCap, comp.abilityName),
                    p, MessageTypeDefOf.PositiveEvent, false);
                return;
            }

            if (comp != null && this.Props.boostMoveTier)
            {
                if (p.Map != null)
                {
                    IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_LearnPokemonTM(p, p.Map, refundAt));
                }
                return;
            }
            if (comp != null && this.Props.openNatureMintDialog)
            {
                if (p.Map != null)
                {
                    IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_PokemonNatureMint(p, p.Map, refundAt));
                }
                return;
            }
            if (comp != null && this.Props.openBottleCapDialog)
            {
                if (p.Map != null)
                {
                    IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_PokemonBottleCap(p, p.Map, refundAt));
                }
                return;
            }
            if (comp != null && this.Props.openAbilityPatchDialog)
            {
                if (p.Map != null)
                {
                    IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_PokemonAbilityPatch(p, p.Map, refundAt));
                }
                return;
            }
            if (comp != null && this.Props.openEvResetDialog)
            {
                if (p.Map != null)
                {
                    IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_PokemonEvReset(p, p.Map, refundAt));
                }
                return;
            }
            if (comp != null && this.Props.maxAllIvs)
            {
                comp.EnsureSixIvsInitialized(true);
                for (int si = 0; si < 6; si++)
                {
                    comp.SetIvByIndex(si, 31);
                }
                comp.RecalcIvAverage();
                comp.AddFriendship(this.Props.friendshipGain);
                if (p.Spawned && p.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 2.2f);
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "金色王冠·6V极限完成!", new Color(1.0f, 0.88f, 0.35f), 2.5f);
                }
                Messages.Message(
                    string.Format("金色王冠极限特训完成！{0} 全部 6 项个体值（IV）已提升至完美 6V (31)！", p.LabelShortCap),
                    p, MessageTypeDefOf.PositiveEvent, true);
                return;
            }
            if (comp != null)
            {
                if (this.Props.friendshipGain != 0)
                {
                    comp.AddFriendship(this.Props.friendshipGain);
                }
                if (this.Props.xpGain > 0)
                {
                    comp.AddExperience(this.Props.xpGain, true);
                }
                if (this.Props.refreshAllMoveCooldowns)
                {
                    if (p.abilities != null)
                    {
                        List<Ability> allAbs = p.abilities.AllAbilitiesForReading;
                        for (int ai = 0; ai < allAbs.Count; ai++)
                        {
                            if (allAbs[ai] != null) allAbs[ai].ResetCooldown();
                        }
                    }
                    if (p.needs != null && p.needs.rest != null)
                    {
                        p.needs.rest.CurLevel = p.needs.rest.MaxLevel;
                    }
                    if (p.Spawned && p.Map != null)
                    {
                        MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "PP全满·技能全刷新!", new Color(0.85f, 0.55f, 1.0f), 2.4f);
                    }
                }
                if (this.Props.resetMoveCooldown)
                {
                    if (p.Map != null)
                    {
                        IntVec3 refundAt = (user != null && user.Spawned && user.Map == p.Map) ? user.Position : p.Position;
                        Find.WindowStack.Add(new Dialog_MoveRelearner(p, p.Map, refundAt));
                    }
                    return;
                }
                if (this.Props.toggleEverstone)
                {
                    comp.everstoneActive = !comp.everstoneActive;
                }
                if (this.Props.triggerMega)
                {
                    if (PokemonTypeChart.CanMegaEvolve(comp.Props.speciesKey))
                    {
                        comp.ActivateMegaEvolution(p);
                    }
                    else if (PokemonDefOf.PKC_TrainedBoost != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TrainedBoost) == null)
                    {
                        p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TrainedBoost, p, null), null, null, null);
                    }
                }
            }

            float healPool = this.Props.isRevive
                ? (this.Props.fullRevive ? 999f : 42f)
                : this.Props.healAmount;
            int treatedCount = 0;

            List<Hediff> snapshot = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Hediff h = snapshot[i];
                Hediff_Injury injury = h as Hediff_Injury;
                if (injury != null)
                {
                    if (this.Props.isRevive && injury.TendableNow(false))
                    {
                        injury.Tended(this.Props.fullRevive ? 1.0f : 0.85f, 1.0f, 0);
                    }
                    if (healPool > 0f && !injury.IsPermanent())
                    {
                        float delta = Math.Min(healPool, injury.Severity);
                        injury.Heal(delta);
                        healPool -= delta;
                        treatedCount++;
                    }
                    continue;
                }

                bool removeStatus = false;
                if (this.Props.cureAllStatus || this.Props.isRevive)
                {
                    if (CompPokemon.IsCurableStatus(h.def))
                    {
                        removeStatus = true;
                    }
                }
                else if (!string.IsNullOrEmpty(this.Props.specificHediffToCure))
                {
                    if (string.Equals(h.def.defName, this.Props.specificHediffToCure, StringComparison.Ordinal)
                        || (string.Equals(this.Props.specificHediffToCure, "ToxicBuildup", StringComparison.Ordinal)
                            && PokemonDefOf.PKC_BadlyPoisoned != null && h.def == PokemonDefOf.PKC_BadlyPoisoned))
                    {
                        removeStatus = true;
                    }
                }

                if (removeStatus)
                {
                    p.health.RemoveHediff(h);
                    treatedCount++;
                }
            }

            if (this.Props.isRevive && PokemonDefOf.PKC_HerbRecovery != null
                && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
            {
                p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, p, null), null, null, null);
            }

            if (!string.IsNullOrEmpty(this.Props.grantHediffDefName))
            {
                HediffDef hd = DefDatabase<HediffDef>.GetNamed(this.Props.grantHediffDefName, false);
                if (hd != null && p.health.hediffSet.GetFirstHediffOfDef(hd) == null)
                {
                    p.health.AddHediff(HediffMaker.MakeHediff(hd, p, null), null, null, null);
                }
            }

            if (p.Spawned && p.Map != null)
            {
                FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 1.35f);
            }

            string extraNote = this.Props.toggleEverstone && comp != null
                ? (comp.everstoneActive ? "已激活【不变之石】，保持当前进化形态！" : "已卸下不变之石。")
                : (this.Props.refreshAllMoveCooldowns
                    ? "全部招式冷却已重置且精力补满！"
                    : (this.Props.boostMoveTier && comp != null
                        ? string.Format("元素招式威力强化至 +{0} 阶！", comp.movePowerTier)
                        : (this.Props.resetMoveCooldown ? "招式与专属技能冷却已重置！" : string.Format("生效条目 {0} 项。", treatedCount))));

            Messages.Message(
                string.Format("已对 {0} 使用 {1}！{2}", p.LabelShortCap, this.parent.LabelCap, extraNote),
                p,
                MessageTypeDefOf.PositiveEvent,
                false
            );
        }
    }

    public class CompUseEffect_ActivateShinyCharm : CompUseEffect
    {
        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            if (gc != null)
            {
                bool already = gc.shinyCharmActive;
                gc.shinyCharmActive = true;
                int baseDenom = Math.Max(16, PokemonColonyMod.Settings.shinyRateDenominator);
                int charmDenom = Math.Max(12, baseDenom / 4);
                if (!already)
                {
                    Find.LetterStack.ReceiveLetter(
                        "闪耀护符已激活！",
                        string.Format("闪耀护符释放出璀璨的金色微光！\n\n从此刻起，本局游戏中所有野生与诱香召唤宝可梦出现【★ 闪光个体】的概率由 1/{0} 永久大幅提升至约 1/{1}（按当前设置动态计算）。", baseDenom, charmDenom),
                        LetterDefOf.PositiveEvent,
                        usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid,
                        null, null, null, null
                    );
                }
                else
                {
                    Messages.Message(string.Format("闪耀护符效果已在本局处于激活状态（当前闪光率约 1/{0}）。", charmDenom), MessageTypeDefOf.NeutralEvent, false);
                }
            }
        }
    }

    public class CompUseEffect_ConsumeOne : CompUseEffect
    {
        public override float OrderPriority
        {
            get { return -1000f; }
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            if (this.parent != null && !this.parent.Destroyed && this.parent.stackCount > 0)
            {
                this.parent.SplitOff(1).Destroy(DestroyMode.Vanish);
            }
        }
    }

    public class CompProperties_TargetEffectEquipHeldItem : CompProperties
    {
        public CompProperties_TargetEffectEquipHeldItem()
        {
            this.compClass = typeof(CompTargetEffect_EquipHeldItem);
        }
    }

    public class CompTargetEffect_EquipHeldItem : CompTargetEffect
    {
        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            return p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.TryGetComp<CompPokemon>() != null;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead)
            {
                return;
            }
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            if (comp == null || this.parent == null || this.parent.def == null)
            {
                return;
            }
            string itemDef = this.parent.def.defName;
            if (PokemonHeldItemHelper.IsDualEvolutionEquipItem(itemDef))
            {
                PokemonStoneEvolution evo = comp.FindStoneEvolution(itemDef);
                if (evo != null && string.IsNullOrEmpty(comp.CheckStoneEvolutionUnmetReason(p, evo)))
                {
                    Map m = (user != null && user.Map != null) ? user.Map : p.Map;
                    IntVec3 refundPos = (user != null && user.Spawned && user.Map == m) ? user.Position : p.Position;
                    Find.WindowStack.Add(new Dialog_DualEvoOrEquipChoice(p, itemDef, this.parent.LabelCap, evo, m, refundPos));
                    return;
                }
            }
            string prevLabel = string.IsNullOrEmpty(comp.heldItemDefName) ? "" : PokemonHeldItemHelper.GetHeldItemLabel(comp.heldItemDefName);
            PokemonHeldItemHelper.EquipHeldItem(p, comp, itemDef, true);
            comp.AddFriendship(15);
            if (p.Spawned && p.Map != null)
            {
                FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), p.Map, 1.4f);
                MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "携带·" + this.parent.LabelCap, new Color(0.85f, 0.95f, 1.0f), 2.1f);
            }
            string swapNote = !string.IsNullOrEmpty(prevLabel)
                ? string.Format("（原携带的【{0}】已卸下返还至脚下）", prevLabel)
                : "";
            Messages.Message(
                string.Format("{0} 已将【{1}】放入单格携带道具槽！{2}", p.LabelShortCap, this.parent.LabelCap, swapNote),
                p, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    public class Dialog_DualEvoOrEquipChoice : Window
    {
        private readonly Pawn targetPawn;
        private readonly string itemDefName;
        private readonly string itemLabel;
        private readonly PokemonStoneEvolution evo;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private bool resolved = false;

        public Dialog_DualEvoOrEquipChoice(Pawn targetPawn, string itemDefName, string itemLabel, PokemonStoneEvolution evo, Map refundMap, IntVec3 refundPos)
        {
            this.targetPawn = targetPawn;
            this.itemDefName = itemDefName;
            this.itemLabel = itemLabel;
            this.evo = evo;
            this.refundMap = refundMap;
            this.refundPos = refundPos;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(460f, 230f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.resolved && this.refundMap != null && !string.IsNullOrEmpty(this.itemDefName))
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamed(this.itemDefName, false);
                if (td != null)
                {
                    Thing refund = ThingMaker.MakeThing(td, null);
                    GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                    Messages.Message(string.Format("已取消操作，【{0}】已退回原处。", this.itemLabel), MessageTypeDefOf.NeutralEvent, false);
                }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (this.targetPawn == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("双用秘宝抉择：{0}", this.itemLabel));
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(inRect.x, inRect.y + 40f, inRect.width, 64f),
                string.Format("检测到【{0}】既可让 {1} 立刻进化为【{2}】，也可作为对战装备放入携带道具槽，请选择用途：",
                    this.itemLabel, this.targetPawn.LabelShortCap, this.evo.targetLabel));

            float btnY = inRect.yMax - 46f;
            float halfW = (inRect.width - 14f) * 0.5f;
            if (Widgets.ButtonText(new Rect(inRect.x, btnY, halfW, 38f),
                string.Format("触发进化为【{0}】", this.evo.targetLabel), true, true, true, null))
            {
                this.resolved = true;
                PokemonUtility.TryEvolvePawn(this.targetPawn, this.evo.targetDefName, this.evo.targetLabel);
                this.Close(true);
                return;
            }
            if (Widgets.ButtonText(new Rect(inRect.x + halfW + 14f, btnY, halfW, 38f),
                "仅装备到携带道具槽", true, true, true, null))
            {
                this.resolved = true;
                CompPokemon cp = this.targetPawn.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    string prevLabel = string.IsNullOrEmpty(cp.heldItemDefName) ? "" : PokemonHeldItemHelper.GetHeldItemLabel(cp.heldItemDefName);
                    PokemonHeldItemHelper.EquipHeldItem(this.targetPawn, cp, this.itemDefName, true);
                    cp.AddFriendship(15);
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.4f);
                        MoteMaker.ThrowText(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, "携带·" + this.itemLabel, new Color(0.85f, 0.95f, 1.0f), 2.1f);
                    }
                    string swapNote = !string.IsNullOrEmpty(prevLabel)
                        ? string.Format("（原携带的【{0}】已卸下返还）", prevLabel)
                        : "";
                    Messages.Message(string.Format("{0} 已将【{1}】放入单格携带道具槽！{2}", this.targetPawn.LabelShortCap, this.itemLabel, swapNote),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                }
                this.Close(true);
            }
        }
    }

    public class CompProperties_TargetEffectTeraOrb : CompProperties
    {
        public CompProperties_TargetEffectTeraOrb()
        {
            this.compClass = typeof(CompTargetEffect_TeraOrb);
        }
    }

    public class CompTargetEffect_TeraOrb : CompTargetEffect
    {
        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            return p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.TryGetComp<CompPokemon>() != null;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead) return;
            CompPokemon comp = p.TryGetComp<CompPokemon>();
            if (comp == null) return;
            Map map = user != null && user.Map != null ? user.Map : p.Map;
            IntVec3 refundPos = user != null ? user.Position : p.Position;
            Find.WindowStack.Add(new Dialog_SelectTeraType(p, map, refundPos));
        }
    }

    public class Dialog_SelectTeraType : Window
    {
        private static readonly string[] AllTypes = new string[]
        {
            "一般", "火", "水", "电", "草", "冰", "格斗", "毒", "地面",
            "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        private readonly Pawn targetPawn;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private bool changed = false;

        public Dialog_SelectTeraType(Pawn targetPawn, Map refundMap, IntVec3 refundPos)
        {
            this.targetPawn = targetPawn;
            this.refundMap = refundMap;
            this.refundPos = refundPos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(560f, 420f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.changed && this.refundMap != null && PokemonDefOf.PKC_TeraOrb != null)
            {
                Thing orb = ThingMaker.MakeThing(PokemonDefOf.PKC_TeraOrb, null);
                GenPlace.TryPlaceThing(orb, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                Messages.Message("已取消太晶属性切换，太晶调和珠已退回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("重塑太晶属性：{0}（当前太晶：【{1}系】）", this.targetPawn.LabelShortCap, comp.GetTeraType()));
            Text.Font = GameFont.Small;

            float y = inRect.y + 42f;
            float btnW = (inRect.width - 24f) / 3f;
            float btnH = 42f;
            for (int i = 0; i < AllTypes.Length; i++)
            {
                string tName = AllTypes[i];
                int col = i % 3;
                int row = i / 3;
                Rect r = new Rect(inRect.x + col * (btnW + 12f), y + row * (btnH + 8f), btnW, btnH);
                bool isCur = string.Equals(comp.GetTeraType(), tName, StringComparison.Ordinal);
                GUI.color = isCur ? new Color(0.55f, 0.94f, 1.0f) : Color.white;
                if (Widgets.ButtonText(r, isCur ? tName + "（当前）" : "转换为：" + tName + "系", true, true, !isCur, null))
                {
                    comp.teraType = tName;
                    comp.AddFriendship(20);
                    this.changed = true;
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.8f);
                        MoteMaker.ThrowText(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map,
                            string.Format("太晶转换·{0}系!", tName), new Color(0.75f, 0.92f, 1.0f), 2.4f);
                    }
                    Messages.Message(string.Format("{0} 吸收了太晶调和珠，太晶属性永久重塑为【{1}系】！", this.targetPawn.LabelShortCap, tName),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                    this.Close(true);
                    return;
                }
                GUI.color = Color.white;
            }
        }
    }
}
