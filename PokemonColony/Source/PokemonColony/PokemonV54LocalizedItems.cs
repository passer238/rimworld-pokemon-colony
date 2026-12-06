using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace PokemonColony
{
    // 1. 宝可梦笛：全图唤醒睡眠中的己方宝可梦与殖民者
    public class CompProperties_UseEffectPokeFlute : CompProperties_UseEffect
    {
        public CompProperties_UseEffectPokeFlute()
        {
            this.compClass = typeof(CompUseEffect_PokeFlute);
        }
    }

    public class CompUseEffect_PokeFlute : CompUseEffect
    {
        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : Find.CurrentMap;
            if (map == null) return;
            int woke = 0;
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) continue;
                bool touched = false;
                List<Hediff> snap = new List<Hediff>(p.health.hediffSet.hediffs);
                for (int hi = 0; hi < snap.Count; hi++)
                {
                    Hediff h = snap[hi];
                    if ((PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                        || (PokemonDefOf.PKC_RestSleep != null && h.def == PokemonDefOf.PKC_RestSleep))
                    {
                        p.health.RemoveHediff(h);
                        touched = true;
                    }
                }
                if (p.needs != null && p.needs.rest != null && p.needs.rest.CurLevel < 0.85f)
                {
                    p.needs.rest.CurLevel = Mathf.Min(1f, p.needs.rest.CurLevel + 0.35f);
                    touched = true;
                }
                if (touched)
                {
                    woke++;
                    if (p.Spawned)
                    {
                        MoteMaker.ThrowText(p.Position.ToVector3Shifted(), map, "笛声清唤醒神!", new Color(0.75f, 0.96f, 1.0f), 2.0f);
                    }
                }
            }
            Messages.Message(string.Format("吹响【宝可梦笛】！清澈笛声唤醒并提振了营地内 {0} 名伙伴与殖民者的精神。", woke),
                usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    // 2. 离洞绳：本土化紧急脱困传送，将使用者及附近己方宝可梦安全拉回基地核心区
    public class CompProperties_UseEffectEscapeRope : CompProperties_UseEffect
    {
        public CompProperties_UseEffectEscapeRope()
        {
            this.compClass = typeof(CompUseEffect_EscapeRope);
        }
    }

    public class CompUseEffect_EscapeRope : CompUseEffect
    {
        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            if (usedBy == null || usedBy.Map == null || !usedBy.Spawned) return;
            Map map = usedBy.Map;
            IntVec3 dest = DropCellFinder.TradeDropSpot(map);
            if (!dest.IsValid || !dest.Standable(map)) dest = map.Center;
            IntVec3 origin = usedBy.Position;
            int moved = 0;
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            List<Pawn> group = new List<Pawn>();
            group.Add(usedBy);
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p == usedBy || p.Dead || !p.Spawned) continue;
                if (p.Position.DistanceToSquared(origin) <= 36 && p.TryGetComp<CompPokemon>() != null)
                {
                    group.Add(p);
                }
            }
            for (int i = 0; i < group.Count; i++)
            {
                Pawn p = group[i];
                IntVec3 safeCell;
                if (CellFinder.TryFindRandomCellNear(dest, map, 4, delegate(IntVec3 c) { return c.Standable(map) && !c.Fogged(map); }, out safeCell))
                {
                    FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), map, 1.4f);
                    p.Position = safeCell;
                    if (p.pather != null) p.pather.StopDead();
                    FleckMaker.ThrowLightningGlow(safeCell.ToVector3Shifted(), map, 1.6f);
                    moved++;
                }
            }
            Messages.Message(string.Format("【离洞绳】启动紧急牵引！已将 {0} 名成员安全撤回基地集结点。", moved),
                new TargetInfo(dest, map, false), MessageTypeDefOf.PositiveEvent, false);
        }
    }

    // 3. 探宝器 / 寻宝仪：扫描地下发掘隐藏道具
    public class CompProperties_UseEffectDowsingMachine : CompProperties_UseEffect
    {
        public CompProperties_UseEffectDowsingMachine()
        {
            this.compClass = typeof(CompUseEffect_DowsingMachine);
        }
    }

    public class CompUseEffect_DowsingMachine : CompUseEffect
    {
        private static readonly string[] TreasurePool = new string[]
        {
            "Silver", "Gold", "Jade", "PKC_Nugget", "PKC_StarPiece", "PKC_HeartScale",
            "PKC_FireStone", "PKC_WaterStone", "PKC_ThunderStone", "PKC_MoonStone",
            "PKC_UltraBall", "PKC_RareCandy", "PKC_BottleCap", "PKC_HelixFossil", "PKC_CoverFossil"
        };

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : Find.CurrentMap;
            if (map == null) return;
            IntVec3 pos = (usedBy != null && usedBy.Spawned) ? usedBy.Position : DropCellFinder.TradeDropSpot(map);
            string chosen = TreasurePool[Rand.Range(0, TreasurePool.Length)];
            ThingDef td = DefDatabase<ThingDef>.GetNamed(chosen, false);
            if (td == null) td = ThingDefOf.Silver;
            int cnt = chosen == "Silver" ? Rand.RangeInclusive(45, 110) : (chosen == "Gold" || chosen == "Jade" ? Rand.RangeInclusive(8, 20) : 1);
            Thing t = ThingMaker.MakeThing(td, null);
            t.stackCount = Mathf.Min(cnt, td.stackLimit);
            GenPlace.TryPlaceThing(t, pos, map, ThingPlaceMode.Near);
            FleckMaker.ThrowLightningGlow(pos.ToVector3Shifted(), map, 1.8f);
            Messages.Message(string.Format("【探宝器】发出清脆提示音！从地下发掘出了 {0} ×{1}！", td.label, t.stackCount),
                new TargetInfo(pos, map, false), MessageTypeDefOf.PositiveEvent, false);
        }
    }

    // 4. 三档钓竿：在营地垂钓野生水系宝可梦并附赠补给
    public class CompProperties_UseEffectFishingRod : CompProperties_UseEffect
    {
        public int rodTier = 1; // 1=破旧, 2=好, 3=厉害
        public CompProperties_UseEffectFishingRod()
        {
            this.compClass = typeof(CompUseEffect_FishingRod);
        }
    }

    public class CompUseEffect_FishingRod : CompUseEffect
    {
        public CompProperties_UseEffectFishingRod Props { get { return (CompProperties_UseEffectFishingRod)this.props; } }

        private static readonly string[] Tier1 = new string[] { "PKC_Magikarp", "PKC_Poliwag", "PKC_Goldeen", "PKC_Tentacool", "PKC_Krabby" };
        private static readonly string[] Tier2 = new string[] { "PKC_Staryu", "PKC_Shellder", "PKC_Horsea", "PKC_Frillish", "PKC_Chinchou", "PKC_Carvanha" };
        private static readonly string[] Tier3 = new string[] { "PKC_Dratini", "PKC_Feebas", "PKC_Gyarados", "PKC_Lapras", "PKC_Tirtouga", "PKC_Dondozo", "PKC_Arctovish" };

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : Find.CurrentMap;
            if (map == null) return;
            IntVec3 pos = (usedBy != null && usedBy.Spawned) ? usedBy.Position : DropCellFinder.TradeDropSpot(map);
            string[] pool = Props.rodTier >= 3 ? Tier3 : (Props.rodTier == 2 ? Tier2 : Tier1);
            string chosen = pool[Rand.Range(0, pool.Length)];
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(chosen, false);
            if (pk == null) pk = DefDatabase<PawnKindDef>.GetNamed("PKC_Magikarp", false);
            if (pk != null)
            {
                IntVec3 spawnCell;
                if (!CellFinder.TryFindRandomCellNear(pos, map, 5, delegate(IntVec3 c) { return c.Standable(map) && !c.Fogged(map); }, out spawnCell))
                {
                    spawnCell = pos;
                }
                PawnGenerationRequest req = new PawnGenerationRequest(pk, null, PawnGenerationContext.NonPlayer, -1, false, false, false, false, false, 0f, false, true, false, true, false, false, false, false, false, 0f, 0f, null, 1f, null, null, null, null, null, null, null, null, null, null, null, null, false, false, false, false, null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null, false, false, false, -1, 0, false);
                Pawn wild = PawnGenerator.GeneratePawn(req);
                if (wild != null)
                {
                    GenSpawn.Spawn(wild, spawnCell, map, WipeMode.Vanish);
                    FleckMaker.ThrowMetaPuff(spawnCell.ToVector3Shifted(), map);
                    Messages.Message(string.Format("上钩了！垂钓引来了一只野生【{0}】，快准备好精灵球收服它！", pk.label),
                        new TargetInfo(wild), MessageTypeDefOf.PositiveEvent, false);
                }
            }
        }
    }

    // 5. 椭圆护符 / 捕捉护符 / 徽章盒 / 对战记录仪：营地祝福激励激活
    public class CompProperties_UseEffectCampCharm : CompProperties_UseEffect
    {
        public string charmKind = "oval";
        public CompProperties_UseEffectCampCharm()
        {
            this.compClass = typeof(CompUseEffect_CampCharm);
        }
    }

    public class CompUseEffect_CampCharm : CompUseEffect
    {
        public CompProperties_UseEffectCampCharm Props { get { return (CompProperties_UseEffectCampCharm)this.props; } }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : Find.CurrentMap;
            if (map == null) return;
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            int affected = 0;
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    if (Props.charmKind == "oval")
                    {
                        cp.AddFriendship(18);
                        affected++;
                    }
                    else if (Props.charmKind == "battle_record")
                    {
                        cp.AddExperience(260, true);
                        affected++;
                    }
                    else
                    {
                        cp.AddFriendship(10);
                        cp.AddExperience(120, true);
                        affected++;
                    }
                }
            }
            string msg = Props.charmKind == "oval"
                ? string.Format("【椭圆护符】散发生命暖光！全营地 {0} 只宝可梦亲密度大幅提升，繁育活力充沛！", affected)
                : (Props.charmKind == "catching"
                    ? string.Format("【捕捉护符】完成校准！全营地 {0} 只伙伴获得协同鼓舞，野外收服与实战配合更加默契！", affected)
                    : string.Format("【对战记录仪/徽章盒】复盘完成！全营地 {0} 只宝可梦获得了宝贵战术经验与士气提升！", affected));
            Messages.Message(msg, usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    // 6. 努力值羽毛 (+2 EV) 与单项清 EV 树果 (-10 EV + 20 亲密) 与 PP 提升/回复剂
    public class CompProperties_TargetEffectV54Care : CompProperties
    {
        public string careMode = "feather"; // feather | clear_ev | pp_restore | pp_boost | bitter_heal | bitter_revive | bitter_cure
        public int statIndex = 0; // 0=HP,1=Atk,2=Def,3=SpA,4=SpD,5=Spe
        public int amount = 2;

        public CompProperties_TargetEffectV54Care()
        {
            this.compClass = typeof(CompTargetEffect_V54Care);
        }
    }

    public class CompTargetEffect_V54Care : CompTargetEffect
    {
        public CompProperties_TargetEffectV54Care Props { get { return (CompProperties_TargetEffectV54Care)this.props; } }

        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead) return;
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp == null) return;

            if (Props.careMode == "feather")
            {
                int idx = Mathf.Clamp(Props.statIndex, 0, 5);
                int curTotal = cp.evHp + cp.evAtk + cp.evDef + cp.evSpA + cp.evSpD + cp.evSpe;
                int add = Mathf.Min(Props.amount, Mathf.Max(0, 510 - curTotal));
                if (idx == 0) cp.evHp = Mathf.Min(252, cp.evHp + add);
                else if (idx == 1) cp.evAtk = Mathf.Min(252, cp.evAtk + add);
                else if (idx == 2) cp.evDef = Mathf.Min(252, cp.evDef + add);
                else if (idx == 3) cp.evSpA = Mathf.Min(252, cp.evSpA + add);
                else if (idx == 4) cp.evSpD = Mathf.Min(252, cp.evSpD + add);
                else cp.evSpe = Mathf.Min(252, cp.evSpe + add);
                cp.AddFriendship(4);
                Messages.Message(string.Format("为 {0} 使用了努力值羽毛，精准微调了基础努力值！", p.LabelShortCap), new TargetInfo(p), MessageTypeDefOf.PositiveEvent, false);
            }
            else if (Props.careMode == "clear_ev")
            {
                int idx = Mathf.Clamp(Props.statIndex, 0, 5);
                if (idx == 0) cp.evHp = Mathf.Max(0, cp.evHp - Props.amount);
                else if (idx == 1) cp.evAtk = Mathf.Max(0, cp.evAtk - Props.amount);
                else if (idx == 2) cp.evDef = Mathf.Max(0, cp.evDef - Props.amount);
                else if (idx == 3) cp.evSpA = Mathf.Max(0, cp.evSpA - Props.amount);
                else if (idx == 4) cp.evSpD = Mathf.Max(0, cp.evSpD - Props.amount);
                else cp.evSpe = Mathf.Max(0, cp.evSpe - Props.amount);
                cp.AddFriendship(20);
                Messages.Message(string.Format("{0} 吃下了清点树果：对应单项努力值已降低，亲密度大幅上升 +20！", p.LabelShortCap), new TargetInfo(p), MessageTypeDefOf.PositiveEvent, false);
            }
            else if (Props.careMode == "pp_restore" || Props.careMode == "pp_boost")
            {
                if (p.abilities != null && p.abilities.abilities != null)
                {
                    for (int i = 0; i < p.abilities.abilities.Count; i++)
                    {
                        Ability ab = p.abilities.abilities[i];
                        if (ab != null && ab.CooldownTicksRemaining > 0)
                        {
                            ab.StartCooldown(0);
                        }
                    }
                }
                if (Props.careMode == "pp_boost")
                {
                    cp.movePowerTier = Mathf.Min(5, cp.movePowerTier + (Props.amount >= 3 ? 2 : 1));
                    cp.AddExperience(Props.amount >= 3 ? 350 : 140, true);
                }
                Messages.Message(string.Format("{0} 服用了招式灵力补剂，招式冷却立即刷新{1}！",
                    p.LabelShortCap, Props.careMode == "pp_boost" ? "且招式熟练度获得强化" : ""), new TargetInfo(p), MessageTypeDefOf.PositiveEvent, false);
            }
            else if (Props.careMode == "bitter_heal" || Props.careMode == "bitter_revive" || Props.careMode == "bitter_cure")
            {
                if (p.health != null && p.health.hediffSet != null)
                {
                    List<Hediff> snap = new List<Hediff>(p.health.hediffSet.hediffs);
                    for (int hi = 0; hi < snap.Count; hi++)
                    {
                        Hediff h = snap[hi];
                        Hediff_Injury inj = h as Hediff_Injury;
                        if (inj != null && (Props.careMode == "bitter_heal" || Props.careMode == "bitter_revive"))
                        {
                            if (inj.TendableNow(false)) inj.Tended(1f, 1f, 0);
                            if (!inj.IsPermanent()) inj.Heal(Props.amount > 0 ? Props.amount : 999f);
                        }
                        else if (Props.careMode == "bitter_cure" || Props.careMode == "bitter_revive")
                        {
                            if ((PokemonDefOf.PKC_Fainted != null && h.def == PokemonDefOf.PKC_Fainted)
                                || (PokemonDefOf.PKC_Paralysis != null && h.def == PokemonDefOf.PKC_Paralysis)
                                || (PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                                || (PokemonDefOf.PKC_ElementBurn != null && h.def == PokemonDefOf.PKC_ElementBurn)
                                || (PokemonDefOf.PKC_FrostChill != null && h.def == PokemonDefOf.PKC_FrostChill)
                                || (PokemonDefOf.PKC_BadlyPoisoned != null && h.def == PokemonDefOf.PKC_BadlyPoisoned)
                                || h.def == HediffDefOf.ToxicBuildup)
                            {
                                p.health.RemoveHediff(h);
                            }
                        }
                    }
                }
                cp.AddFriendship(-6); // 中药良药苦口，高性价比但略降亲密度
                Messages.Message(string.Format("{0} 服用了良药苦口的古法草药，伤势/异常迅速恢复（因味道极苦亲密度略降）。", p.LabelShortCap),
                    new TargetInfo(p), MessageTypeDefOf.PositiveEvent, false);
            }
        }
    }

    // 7. 宝可梦玩偶：温和安抚狂暴/敌对野生宝可梦使其退散
    public class CompProperties_TargetEffectPokeDoll : CompProperties
    {
        public CompProperties_TargetEffectPokeDoll()
        {
            this.compClass = typeof(CompTargetEffect_PokeDoll);
        }
    }

    public class CompTargetEffect_PokeDoll : CompTargetEffect
    {
        public override void DoEffectOn(Pawn user, Thing target)
        {
            Pawn p = target as Pawn;
            if (p == null || p.Dead) return;
            if (p.mindState != null && p.mindState.mentalStateHandler != null && p.InMentalState)
            {
                p.mindState.mentalStateHandler.Reset();
            }
            if (p.Map != null && p.Spawned)
            {
                FleckMaker.ThrowMetaPuff(p.Position.ToVector3Shifted(), p.Map);
                MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "被玩偶吸引·平静下来!", new Color(1.0f, 0.85f, 0.92f), 2.2f);
            }
            Messages.Message(string.Format("丢出【宝可梦玩偶】成功吸引了 {0} 的注意力，化解了冲突！", p.LabelShortCap),
                new TargetInfo(p), MessageTypeDefOf.PositiveEvent, false);
        }
    }
}
