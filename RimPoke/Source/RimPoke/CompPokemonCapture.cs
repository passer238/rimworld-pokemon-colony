using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class CompTargetable_WildPokemon : CompTargetable_SinglePawn
    {
        protected override TargetingParameters GetTargetingParameters()
        {
            TargetingParameters tp = new TargetingParameters();
            tp.canTargetPawns = true;
            tp.canTargetAnimals = true;
            tp.canTargetHumans = false;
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
                if (p.Faction == Faction.OfPlayer)
                {
                    return false;
                }
                return p.TryGetComp<CompPokemon>() != null;
            };
            return tp;
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn p = target.Thing as Pawn;
            if (p == null || p.Dead)
            {
                if (showMessages)
                {
                    PKC_UI.Message("目标必须是活着的宝可梦。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (p.TryGetComp<CompPokemon>() == null)
            {
                if (showMessages)
                {
                    PKC_UI.Message("精灵球只能用于捕捉宝可梦。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (p.Faction == Faction.OfPlayer)
            {
                if (showMessages)
                {
                    PKC_UI.Message("该宝可梦已经是你的营地伙伴了。", MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return base.ValidateTarget(target, showMessages);
        }
    }

    public class CompProperties_TargetEffectCapture : CompProperties
    {
        public float ballMultiplier = 1.0f;
        public bool guaranteedCapture = false;
        public string ballRule = "";

        public CompProperties_TargetEffectCapture()
        {
            this.compClass = typeof(CompTargetEffect_CapturePokemon);
        }
    }

    public class CompTargetEffect_CapturePokemon : CompTargetEffect
    {
        public CompProperties_TargetEffectCapture Props
        {
            get { return (CompProperties_TargetEffectCapture)this.props; }
        }

        public override bool CanApplyOn(Thing target)
        {
            Pawn p = target as Pawn;
            return p != null && !p.Dead && p.Faction != Faction.OfPlayer && p.TryGetComp<CompPokemon>() != null;
        }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn targetPawn = target as Pawn;
            if (targetPawn == null || targetPawn.Dead || !targetPawn.Spawned)
            {
                return;
            }
            ThingDef ballDef = this.parent != null ? this.parent.def : null;
            ExecuteCaptureAttempt(user, targetPawn, this.Props.ballMultiplier, this.Props.guaranteedCapture, this.Props.ballRule ?? string.Empty, ballDef);
        }

        public static float ComputeBallRuleBonus(Pawn targetPawn, string ballRule)
        {
            if (targetPawn == null) return 1f;
            CompPokemon comp = targetPawn.TryGetComp<CompPokemon>();
            if (comp == null) return 1f;
            Map map = targetPawn.Map;
            float hpPct = 1f;
            if (targetPawn.health != null && targetPawn.health.summaryHealth != null)
            {
                hpPct = Mathf.Clamp(targetPawn.health.summaryHealth.SummaryHealthPercent, 0.1f, 1f);
            }
            float statusBonus = 1f;
            bool isTargetSleeping = false;
            if (targetPawn.health != null && targetPawn.health.hediffSet != null)
            {
                isTargetSleeping = (PokemonDefOf.PKC_SporeSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep) != null)
                    || (PokemonDefOf.PKC_RestSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null);
                if (isTargetSleeping
                    || (PokemonDefOf.PKC_FrostChill != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) != null))
                {
                    statusBonus = 2.0f;
                }
                else if ((PokemonDefOf.PKC_Paralysis != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null)
                    || (PokemonDefOf.PKC_ElementBurn != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) != null)
                    || (PokemonDefOf.PKC_BadlyPoisoned != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) != null)
                    || targetPawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) != null)
                {
                    statusBonus = 1.5f;
                }
            }
            return ComputeBallRuleBonus(targetPawn, ballRule, hpPct, statusBonus, isTargetSleeping);
        }

        public static float ComputeBallRuleBonus(Pawn targetPawn, string ballRule, float hpPct, float statusBonus, bool isTargetSleeping)
        {
            CompPokemon comp = targetPawn != null ? targetPawn.TryGetComp<CompPokemon>() : null;
            Map map = targetPawn != null ? targetPawn.Map : null;
            GameComponent_RimPoke gcCheck = GameComponent_RimPoke.Instance;
            float ruleBonus = 1.0f;
            string rule = ballRule ?? string.Empty;
            if (string.Equals(rule, "nest", StringComparison.Ordinal))
            {
                ruleBonus = comp.EffectiveLevel <= 15 ? 2.2f : 0.85f;
            }
            else if (string.Equals(rule, "net", StringComparison.Ordinal))
            {
                ruleBonus = (comp.HasType("水") || comp.HasType("虫")) ? 2.2f : 1.0f;
            }
            else if (string.Equals(rule, "dusk", StringComparison.Ordinal))
            {
                int hour = GenLocalDate.HourInteger(map);
                bool dark = hour >= 19 || hour < 6 || targetPawn.Position.Roofed(map);
                ruleBonus = dark ? 2.2f : 0.9f;
            }
            else if (string.Equals(rule, "quick", StringComparison.Ordinal))
            {
                ruleBonus = (hpPct >= 0.90f && !targetPawn.Downed) ? 2.4f : 0.85f;
            }
            else if (string.Equals(rule, "repeat", StringComparison.Ordinal))
            {
                ruleBonus = (gcCheck != null && gcCheck.IsCaught(targetPawn.def.defName)) ? 2.5f : 1.0f;
            }
            else if (string.Equals(rule, "timer", StringComparison.Ordinal))
            {
                float timerFactor = 1.0f + (1f - hpPct) * 1.4f + (targetPawn.Downed ? 0.5f : 0f) + (statusBonus > 1.05f ? 0.4f : 0f);
                ruleBonus = Mathf.Clamp(timerFactor, 1.0f, 2.8f);
            }
            else if (string.Equals(rule, "level", StringComparison.Ordinal))
            {
                int maxAllyLv = 1;
                if (map != null)
                {
                    IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    for (int ai = 0; ai < allies.Count; ai++)
                    {
                        CompPokemon ac = allies[ai] != null && !allies[ai].Dead ? allies[ai].TryGetComp<CompPokemon>() : null;
                        if (ac != null && ac.EffectiveLevel > maxAllyLv)
                        {
                            maxAllyLv = ac.EffectiveLevel;
                        }
                    }
                }
                int targetLv = Math.Max(1, comp.EffectiveLevel);
                if (maxAllyLv >= targetLv * 2) ruleBonus = 2.5f;
                else if (maxAllyLv > targetLv) ruleBonus = 1.75f;
            }
            else if (string.Equals(rule, "luxury", StringComparison.Ordinal))
            {
                ruleBonus = 1.15f;
            }
            else if (string.Equals(rule, "heavy", StringComparison.Ordinal))
            {
                if (comp.isAlpha || comp.Props.isLegendary || comp.Props.baseHp >= 95 || comp.Props.evolutionStage >= 3)
                {
                    ruleBonus = 2.5f;
                }
                else if (comp.Props.baseHp >= 75)
                {
                    ruleBonus = 1.75f;
                }
            }
            else if (string.Equals(rule, "dive", StringComparison.Ordinal))
            {
                TerrainDef ter = (map != null && targetPawn.Position.InBounds(map)) ? targetPawn.Position.GetTerrain(map) : null;
                bool isWet = (ter != null && ter.IsWater)
                    || (map != null && map.weatherManager != null && map.weatherManager.curWeather != null && map.weatherManager.curWeather.rainRate > 0.05f);
                if (comp.HasType("水") || isWet)
                {
                    ruleBonus = 2.4f;
                }
            }
            else if (string.Equals(rule, "fast", StringComparison.Ordinal))
            {
                if (comp.Props.baseSpe >= 95) ruleBonus = 2.5f;
                else if (comp.Props.baseSpe >= 75) ruleBonus = 1.5f;
            }
            else if (string.Equals(rule, "moon", StringComparison.Ordinal))
            {
                int mHour = map != null ? GenLocalDate.HourInteger(map) : 12;
                bool isNight = mHour >= 19 || mHour < 6;
                if (isNight || comp.FindStoneEvolution("PKC_MoonStone") != null)
                {
                    ruleBonus = 2.5f;
                }
            }
            else if (string.Equals(rule, "love", StringComparison.Ordinal))
            {
                if (map != null && targetPawn.gender != Gender.None)
                {
                    IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    for (int li = 0; li < allies.Count; li++)
                    {
                        Pawn al = allies[li];
                        if (al != null && !al.Dead && al.def == targetPawn.def && al.gender != Gender.None && al.gender != targetPawn.gender)
                        {
                            ruleBonus = 2.8f;
                            break;
                        }
                    }
                }
            }
            else if (string.Equals(rule, "dream", StringComparison.Ordinal))
            {
                if (isTargetSleeping)
                {
                    ruleBonus = 3.0f;
                }
            }
            else if (string.Equals(rule, "beast", StringComparison.Ordinal))
            {
                if (comp.Props.isRareSpecial)
                {
                    ruleBonus = 3.2f;
                }
            }

            return ruleBonus;
        }

        public static float ComputeCaptureChance(Pawn user, Pawn targetPawn, float ballMultiplier, bool guaranteedCapture, string ballRule)
        {
            if (targetPawn == null || targetPawn.Dead || !targetPawn.Spawned) return 0f;
            CompPokemon comp = targetPawn.TryGetComp<CompPokemon>();
            if (comp == null) return 0f;
            float hpPct = 1f;
            if (targetPawn.health != null && targetPawn.health.summaryHealth != null)
            {
                hpPct = Mathf.Clamp(targetPawn.health.summaryHealth.SummaryHealthPercent, 0.1f, 1f);
            }
            float hpBonus = 1f + (1f - hpPct) * 0.9f;
            float downedBonus = targetPawn.Downed ? 1.45f : 1f;
            float statusBonus = 1f;
            bool isTargetSleeping = false;
            if (targetPawn.health != null && targetPawn.health.hediffSet != null)
            {
                isTargetSleeping = (PokemonDefOf.PKC_SporeSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep) != null)
                    || (PokemonDefOf.PKC_RestSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null);
                if (isTargetSleeping
                    || (PokemonDefOf.PKC_FrostChill != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) != null))
                {
                    statusBonus = 2.0f;
                }
                else if ((PokemonDefOf.PKC_Paralysis != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null)
                    || (PokemonDefOf.PKC_ElementBurn != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) != null)
                    || (PokemonDefOf.PKC_BadlyPoisoned != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) != null)
                    || targetPawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) != null)
                {
                    statusBonus = 1.5f;
                }
            }
            float ruleBonus = ComputeBallRuleBonus(targetPawn, ballRule, hpPct, statusBonus, isTargetSleeping);
            float setCatchMult = RimPokeMod.Settings.catchRateMultiplier;
            if (user != null && PokemonTrainerGearHelper.HasWornApparel(user, "PKC_TrainerCap"))
            {
                setCatchMult *= 1.15f;
            }
            GameComponent_RimPoke gcCheck = GameComponent_RimPoke.Instance;
            if (gcCheck != null && gcCheck.IsCatchingSandwichActive)
            {
                setCatchMult *= 1.35f;
            }
            return guaranteedCapture
                ? 1.0f
                : Mathf.Clamp(comp.Props.catchRate * ballMultiplier * ruleBonus * hpBonus * downedBonus * statusBonus * setCatchMult, 0.08f, 0.98f);
        }

        internal static void RegisterCapture(Pawn pawn, CompPokemon comp)
        {
            var game = GameComponent_RimPoke.Instance;
            if (game != null) game.RegisterCaught(pawn.def.defName, comp.isShiny);
            var site = pawn.Map == null ? null : pawn.Map.Parent as PokemonHabitatSite;
            if (site != null) site.Complete(pawn);
        }

        internal static void FinalizeCapture(Pawn user, Pawn targetPawn, CompPokemon comp, float ballMultiplier,
            string rule, string ballDefName)
        {
            if (targetPawn.mindState != null && targetPawn.mindState.mentalStateHandler != null)
            {
                targetPawn.mindState.mentalStateHandler.Reset();
            }
            targetPawn.SetFaction(Faction.OfPlayer, user);
            comp.caughtBallDefName = ballDefName;

            if (string.Equals(rule, "luxury", StringComparison.Ordinal))
            {
                comp.caughtInLuxuryBall = true;
                comp.AddFriendship(90);
            }
            else if (string.Equals(rule, "friend", StringComparison.Ordinal))
            {
                comp.friendship = Math.Max(comp.friendship, 160);
                comp.AddFriendship(0);
            }
            else if (string.Equals(rule, "heal", StringComparison.Ordinal) || string.Equals(rule, "premier", StringComparison.Ordinal))
            {
                comp.AddFriendship(65);
            }
            else
            {
                comp.AddFriendship(40);
            }

            if (string.Equals(rule, "heal", StringComparison.Ordinal) && targetPawn.health != null && targetPawn.health.hediffSet != null)
            {
                List<Hediff> injuries = new List<Hediff>(targetPawn.health.hediffSet.hediffs);
                for (int i = 0; i < injuries.Count; i++)
                {
                    Hediff_Injury inj = injuries[i] as Hediff_Injury;
                    if (inj != null && !inj.IsPermanent())
                    {
                        inj.Heal(999f);
                    }
                }
                if (PokemonDefOf.PKC_HerbRecovery != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
                {
                    targetPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, targetPawn, null), null, null, null);
                }
            }
            if (targetPawn.training != null
                && targetPawn.RaceProps.trainability != null
                && targetPawn.RaceProps.trainability != TrainabilityDefOf.None)
            {
                if (targetPawn.training.CanBeTrained(TrainableDefOf.Tameness))
                {
                    targetPawn.training.SetWantedRecursive(TrainableDefOf.Tameness, true);
                    targetPawn.training.Train(TrainableDefOf.Tameness, user, true);
                }
                if (ballMultiplier >= 1.5f && targetPawn.training.CanBeTrained(TrainableDefOf.Obedience))
                {
                    targetPawn.training.SetWantedRecursive(TrainableDefOf.Obedience, true);
                    targetPawn.training.Train(TrainableDefOf.Obedience, user, true);
                }
            }
        }

        public static void ExecuteCaptureAttempt(Pawn user, Pawn targetPawn, float ballMultiplier, bool guaranteedCapture, string ballRule)
        {
            ExecuteCaptureAttempt(user, targetPawn, ballMultiplier, guaranteedCapture, ballRule, null);
        }

        public static void ExecuteCaptureAttempt(Pawn user, Pawn targetPawn, float ballMultiplier, bool guaranteedCapture, string ballRule, ThingDef ballDef)
        {
            if (targetPawn == null || targetPawn.Dead || !targetPawn.Spawned)
            {
                return;
            }
            CompPokemon comp = targetPawn.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                return;
            }

            Map map = targetPawn.Map;
            Vector3 vpos = targetPawn.Position.ToVector3Shifted();
            Vector3 throwFrom = (user != null && user.Spawned && user.Map == map) ? user.DrawPos : vpos + new Vector3(-0.8f, 0f, 0.8f);

            float hpPct = 1f;
            if (targetPawn.health != null && targetPawn.health.summaryHealth != null)
            {
                hpPct = Mathf.Clamp(targetPawn.health.summaryHealth.SummaryHealthPercent, 0.1f, 1f);
            }
            float hpBonus = 1f + (1f - hpPct) * 0.9f;
            float downedBonus = targetPawn.Downed ? 1.45f : 1f;

            // 原作异常状态捕获加成：睡眠/冰冻 ×2.0，麻痹/灼伤/中毒 ×1.5
            float statusBonus = 1.0f;
            string statusTag = "";
            bool isTargetSleeping = false;
            if (targetPawn.health != null && targetPawn.health.hediffSet != null)
            {
                isTargetSleeping = (PokemonDefOf.PKC_SporeSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep) != null)
                    || (PokemonDefOf.PKC_RestSleep != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null);
                if (isTargetSleeping
                    || (PokemonDefOf.PKC_FrostChill != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) != null))
                {
                    statusBonus = 2.0f;
                    statusTag = "[异常×2.0]";
                }
                else if ((PokemonDefOf.PKC_Paralysis != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null)
                    || (PokemonDefOf.PKC_ElementBurn != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) != null)
                    || (PokemonDefOf.PKC_BadlyPoisoned != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) != null)
                    || targetPawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) != null)
                {
                    statusBonus = 1.5f;
                    statusTag = "[异常×1.5]";
                }
            }

            string rule = ballRule ?? string.Empty;
            GameComponent_RimPoke gcCheck = GameComponent_RimPoke.Instance;
            float ruleBonus = ComputeBallRuleBonus(targetPawn, rule, hpPct, statusBonus, isTargetSleeping);

            float setCatchMult = RimPokeMod.Settings.catchRateMultiplier;
            if (user != null && PokemonTrainerGearHelper.HasWornApparel(user, "PKC_TrainerCap"))
            {
                setCatchMult *= 1.15f;
            }
            if (gcCheck != null && gcCheck.IsCatchingSandwichActive)
            {
                setCatchMult *= 1.35f;
            }
            float chance = guaranteedCapture
                ? 1.0f
                : Mathf.Clamp(comp.Props.catchRate * ballMultiplier * ruleBonus * hpBonus * downedBonus * statusBonus * setCatchMult, 0.08f, 0.98f);

            string ballDefName = ballDef != null ? ballDef.defName : "PKC_PokeBall";
            if (Rand.Chance(chance))
            {
                FinalizeCapture(user, targetPawn, comp, ballMultiplier, rule, ballDefName);
                RegisterCapture(targetPawn, comp);
                if (user != null && user.skills != null)
                {
                    user.skills.Learn(SkillDefOf.Animals, 120f, false, false);
                }

                PokemonVfxHelper.SpawnCaptureSequence(map, throwFrom, vpos, true, ballDefName);
                comp.TriggerJoyAnim(0.65f);
                PokemonAudio.PlayCry(targetPawn);
                if (comp.isShiny)
                {
                    PokemonVfxHelper.SpawnShinySparkleBurst(map, vpos);
                }
                FleckMaker.ThrowLightningGlow(vpos, map, 1.8f);
                PKC_UI.Message(
                    string.Format("收服成功！野生的 {0} 加入了营地！（成功率 {1}% {2}）",
                        targetPawn.LabelShortCap, Mathf.RoundToInt(chance * 100f), statusTag),
                    targetPawn,
                    MessageTypeDefOf.PositiveEvent,
                    true
                );
            }
            else
            {
                PokemonVfxHelper.SpawnCaptureSequence(map, throwFrom, vpos, false, ballDefName);
                FleckMaker.ThrowDustPuff(targetPawn.Position, map, 1.3f);
                PKC_UI.Message(
                    string.Format("{0} 从精灵球中挣脱了！（本次捕获率 {1}% {2}）",
                        targetPawn.LabelShortCap, Mathf.RoundToInt(chance * 100f), statusTag),
                    targetPawn,
                    MessageTypeDefOf.NeutralEvent,
                    false
                );
                if (!targetPawn.Downed && !targetPawn.InMentalState && targetPawn.Faction == null && Rand.Chance(0.25f))
                {
                    targetPawn.mindState.mentalStateHandler.TryStartMentalState(
                        MentalStateDefOf.Manhunter, null, false, false, false, null, false, false, false
                    );
                }
            }
        }
    }
}
