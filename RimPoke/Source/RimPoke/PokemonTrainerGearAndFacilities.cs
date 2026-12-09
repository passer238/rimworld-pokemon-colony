using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace RimPoke
{
    public static class PokemonTrainerGearHelper
    {
        public static bool HasWornApparel(Pawn p, string defName)
        {
            if (p == null || p.Dead || p.apparel == null || string.IsNullOrEmpty(defName))
            {
                return false;
            }
            List<Apparel> worn = p.apparel.WornApparel;
            if (worn == null) return false;
            for (int i = 0; i < worn.Count; i++)
            {
                if (worn[i] != null && worn[i].def != null && string.Equals(worn[i].def.defName, defName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasNearbySynergyTrainer(Pawn pokemon)
        {
            if (pokemon == null || !pokemon.Spawned || pokemon.Map == null || pokemon.Faction != Faction.OfPlayer)
            {
                return false;
            }
            if (PokemonDefOf.PKC_SynergyBracelet == null) return false;
            IReadOnlyList<Pawn> colonists = pokemon.Map.mapPawns.FreeColonistsSpawned;
            if (colonists == null) return false;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn col = colonists[i];
                if (col == null || col.Dead || col.Downed) continue;
                if (col.Position.DistanceToSquared(pokemon.Position) <= 100f && HasWornApparel(col, "PKC_SynergyBracelet"))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasNearbyResearcherCoat(Map map, IntVec3 pos)
        {
            if (map == null || !pos.IsValid || map.mapPawns == null)
            {
                return false;
            }
            IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            if (colonists == null) return false;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn col = colonists[i];
                if (col == null || col.Dead || col.Downed) continue;
                if (col.Position.DistanceToSquared(pos) <= 144f && HasWornApparel(col, "PKC_ResearcherCoat"))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public class CompProperties_TrainerGear : CompProperties
    {
        public string gearKind = "";

        public CompProperties_TrainerGear()
        {
            this.compClass = typeof(CompTrainerGear);
        }
    }

    public class CompTrainerGear : ThingComp
    {
        public CompProperties_TrainerGear Props
        {
            get { return (CompProperties_TrainerGear)this.props; }
        }

        private int nextWhistleHealTick = 0;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.nextWhistleHealTick, "pkcWhistleHealTick", 0, false);
        }

        public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
        {
            Apparel ap = this.parent as Apparel;
            Pawn wearer = ap != null ? ap.Wearer : null;
            if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned || wearer.Map == null || wearer.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            string gk = this.Props.gearKind ?? "";
            if (gk == "launcher")
            {
                Command_Action fireBallCmd = new Command_Action();
                fireBallCmd.defaultLabel = PKC_L10n.Display("远程发射精灵球");
                fireBallCmd.defaultDesc = PKC_L10n.Display("从背包或营地库存选取一颗精灵球，直接远距离瞄准 24 格内任意野生宝可梦进行高速捕捉（不占用武器栏）！");
                fireBallCmd.icon = ContentFinder<Texture2D>.Get("Things/Item/RimPoke/PokeBallLauncher", false);
                fireBallCmd.action = delegate
                {
                    this.OpenRemoteBallMenu(wearer);
                };
                yield return fireBallCmd;
            }
            else if (gk == "whistle")
            {
                Command_Action rallyCmd = new Command_Action();
                rallyCmd.defaultLabel = PKC_L10n.Display("波导集结");
                rallyCmd.defaultDesc = PKC_L10n.Display("吹响训练家指挥哨，将全地图非倒地的己方宝可梦全部切换为「跟随主人」护卫状态并奔向佩戴者身边！");
                rallyCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/SquadIcon", false);
                rallyCmd.action = delegate
                {
                    Map map = wearer.Map;
                    int rallied = 0;
                    IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn p = allies[i];
                        if (p == null || p.Dead || p.Downed || !p.Spawned) continue;
                        CompPokemon cp = p.TryGetComp<CompPokemon>();
                        if (cp == null) continue;
                        cp.combatStance = 1;
                        cp.assignedWatchPostId = -1;
                        if (p.playerSettings != null && p.training != null && p.training.HasLearned(TrainableDefOf.Obedience))
                            p.playerSettings.Master = wearer;
                        if (p.jobs != null && p.Position.DistanceToSquared(wearer.Position) > 25f)
                        {
                            IntVec3 spot = CellFinder.RandomClosewalkCellNear(wearer.Position, map, 3, null);
                            if (spot.IsValid && spot.InBounds(map) && spot.Standable(map))
                            {
                                p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, spot), JobTag.Misc, false);
                            }
                        }
                        rallied++;
                    }
                    SoundDef sd = DefDatabase<SoundDef>.GetNamed("TinyBell", false);
                    if (sd != null) sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(wearer.Position, map, false), MaintenanceType.None));
                    PKC_UI.ThrowText(wearer.Position.ToVector3Shifted(), map, string.Format("波导集结·{0}名伙伴!", rallied), new Color(0.55f, 0.88f, 1.0f), 2.5f);
                };
                yield return rallyCmd;

                int now = Find.TickManager.TicksGame;
                bool healReady = now >= this.nextWhistleHealTick;
                Command_Action healCmd = new Command_Action();
                healCmd.defaultLabel = PKC_L10n.Display(healReady ? "波导振奋治愈" : string.Format("振奋冷却({0:0.0}h)", (this.nextWhistleHealTick - now) / 2500f));
                healCmd.defaultDesc = PKC_L10n.Display("全地图所有己方存活宝可梦瞬间恢复 25 点伤势、补满精力并获得特训攻击鼓舞（冷却 6 小时）！");
                healCmd.icon = ContentFinder<Texture2D>.Get("Things/Item/RimPoke/AuraCommandWhistle", false);
                healCmd.Disabled = !healReady;
                healCmd.action = delegate
                {
                    this.nextWhistleHealTick = Find.TickManager.TicksGame + 15000;
                    Map map = wearer.Map;
                    int boosted = 0;
                    IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn p = allies[i];
                        if (p == null || p.Dead || !p.Spawned) continue;
                        CompPokemon cp = p.TryGetComp<CompPokemon>();
                        if (cp == null) continue;
                        Projectile_PokemonMove.HealPawnWoundsStatic(p, 25f);
                        if (p.needs != null && p.needs.rest != null) p.needs.rest.CurLevel = p.needs.rest.MaxLevel;
                        if (PokemonDefOf.PKC_TrainedBoost != null && p.health != null && p.health.hediffSet != null
                            && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TrainedBoost) == null)
                        {
                            p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TrainedBoost, p, null), null, null, null);
                        }
                        FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), map, 1.2f);
                        boosted++;
                    }
                    PKC_UI.ThrowText(wearer.Position.ToVector3Shifted(), map, string.Format("波导振奋·治愈 {0} 名!", boosted), new Color(1.0f, 0.88f, 0.42f), 2.6f);
                };
                yield return healCmd;
            }
        }

        private void OpenRemoteBallMenu(Pawn wearer)
        {
            Map map = wearer.Map;
            if (map == null) return;
            List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            List<FloatMenuOption> opts = new List<FloatMenuOption>();

            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef td = allDefs[i];
                CompProperties_TargetEffectCapture capProps = td.GetCompProperties<CompProperties_TargetEffectCapture>();
                if (capProps == null) continue;

                int total = CountAvailableBalls(wearer, map, td);
                if (total <= 0) continue;

                ThingDef chosenDef = td;
                CompProperties_TargetEffectCapture chosenProps = capProps;
                string optLabel = chosenProps.guaranteedCapture
                    ? string.Format("发射 {0}（库存 {1}，必中大师级）", chosenDef.LabelCap, total)
                    : string.Format("发射 {0}（库存 {1}，倍率 ×{2:0.0}）", chosenDef.LabelCap, total, chosenProps.ballMultiplier);

                opts.Add(new FloatMenuOption(optLabel, delegate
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
                        Pawn pt = targ.Thing as Pawn;
                        if (pt == null || pt.Dead || pt.Faction == Faction.OfPlayer || pt.TryGetComp<CompPokemon>() == null)
                            return false;
                        return pt.Position.DistanceToSquared(wearer.Position) <= 24f * 24f;
                    };
                    Find.Targeter.BeginTargeting(tp, delegate(LocalTargetInfo chosen)
                    {
                        Pawn targetPawn = chosen.Thing as Pawn;
                        if (targetPawn == null || targetPawn.Dead || !targetPawn.Spawned || wearer.Dead || !wearer.Spawned)
                        {
                            return;
                        }
                        if (!ConsumeOneBall(wearer, wearer.Map, chosenDef))
                        {
                            PKC_UI.Message(string.Format("找不到可用的【{0}】！", chosenDef.LabelCap), MessageTypeDefOf.RejectInput, false);
                            return;
                        }
                        FleckMaker.ThrowLightningGlow(wearer.Position.ToVector3Shifted(), wearer.Map, 1.3f);
                        FleckMaker.ThrowMetaPuff(wearer.Position.ToVector3Shifted(), wearer.Map);
                        PKC_UI.ThrowText(wearer.Position.ToVector3Shifted(), wearer.Map, "发射·" + chosenDef.LabelCap + "!", new Color(1.0f, 0.82f, 0.42f), 2.1f);
                        CompTargetEffect_CapturePokemon.ExecuteCaptureAttempt(
                            wearer, targetPawn, chosenProps.ballMultiplier, chosenProps.guaranteedCapture, chosenProps.ballRule ?? string.Empty, chosenDef
                        );
                    }, null, null, null, false);
                }));
            }

            if (opts.Count == 0)
            {
                PKC_UI.Message("当前背包及营地内均没有可用的精灵球。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        private static int CountAvailableBalls(Pawn wearer, Map map, ThingDef td)
        {
            int cnt = 0;
            if (wearer != null && wearer.inventory != null && wearer.inventory.innerContainer != null)
            {
                ThingOwner cont = wearer.inventory.innerContainer;
                for (int i = 0; i < cont.Count; i++)
                {
                    if (cont[i] != null && cont[i].def == td) cnt += cont[i].stackCount;
                }
            }
            if (map != null && map.listerThings != null)
            {
                List<Thing> list = map.listerThings.ThingsOfDef(td);
                for (int i = 0; i < list.Count; i++)
                {
                    Thing t = list[i];
                    if (t != null && !t.Destroyed && t.Spawned && !t.IsForbidden(Faction.OfPlayer))
                    {
                        cnt += t.stackCount;
                    }
                }
            }
            return cnt;
        }

        private static bool ConsumeOneBall(Pawn wearer, Map map, ThingDef td)
        {
            if (wearer != null && wearer.inventory != null && wearer.inventory.innerContainer != null)
            {
                ThingOwner cont = wearer.inventory.innerContainer;
                for (int i = 0; i < cont.Count; i++)
                {
                    if (cont[i] != null && cont[i].def == td && cont[i].stackCount > 0)
                    {
                        cont[i].SplitOff(1).Destroy(DestroyMode.Vanish);
                        return true;
                    }
                }
            }
            if (map != null && map.listerThings != null)
            {
                List<Thing> list = map.listerThings.ThingsOfDef(td);
                for (int i = 0; i < list.Count; i++)
                {
                    Thing t = list[i];
                    if (t != null && !t.Destroyed && t.Spawned && !t.IsForbidden(Faction.OfPlayer) && t.stackCount > 0)
                    {
                        t.SplitOff(1).Destroy(DestroyMode.Vanish);
                        return true;
                    }
                }
            }
            return false;
        }
    }

    public class CompProperties_FossilReviver : CompProperties
    {
        public CompProperties_FossilReviver()
        {
            this.compClass = typeof(CompFossilReviver);
        }
    }

    public class CompFossilReviver : ThingComp
    {
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display("复原营地古化石（高配 4V/5V）");
            cmd.defaultDesc = PKC_L10n.Display("扫描并消耗 1 块全地图可用古生物化石，利用精密基因分析舱唤醒 Lv.18、保底 4 项 31 个体且闪光率翻倍的精锐远古宝可梦（12格内有穿「大木研究所白大褂」的学者时晋升为 5V！）。");
            cmd.icon = ContentFinder<Texture2D>.Get("Things/Building/RimPoke/FossilReviver", false);
            cmd.action = delegate
            {
                this.OpenFossilReviveMenu();
            };
            yield return cmd;
        }

        private void OpenFossilReviveMenu()
        {
            Map map = this.parent.Map;
            if (map == null) return;

            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < PokemonExpandedItemCatalog.AllFossilDefNames.Length; i++)
            {
                string fDefName = PokemonExpandedItemCatalog.AllFossilDefNames[i];
                ThingDef td = DefDatabase<ThingDef>.GetNamed(fDefName, false);
                if (td == null) continue;

                List<Thing> piles = map.listerThings.ThingsOfDef(td);
                int total = 0;
                Thing firstAvail = null;
                for (int p = 0; p < piles.Count; p++)
                {
                    Thing t = piles[p];
                    if (t != null && !t.Destroyed && t.Spawned && !t.IsForbidden(Faction.OfPlayer) && t.stackCount > 0)
                    {
                        total += t.stackCount;
                        if (firstAvail == null) firstAvail = t;
                    }
                }
                if (total <= 0 || firstAvail == null) continue;

                CompProperties_UseEffectReviveFossil rProps = td.GetCompProperties<CompProperties_UseEffectReviveFossil>();
                ThingDef pickedTd = td;
                Thing pickedPile = firstAvail;
                opts.Add(new FloatMenuOption(string.Format("复原【{0}】（库存 {1}）", pickedTd.LabelCap, total), delegate
                {
                    if (pickedPile.Destroyed || pickedPile.stackCount <= 0)
                    {
                        PKC_UI.Message("目标化石已消耗或不可用。", MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    List<string> spList = rProps != null ? rProps.fossilSpeciesDefs : null;
                    string kindName = (spList != null && spList.Count > 0) ? spList[Rand.Range(0, spList.Count)] : "PKC_Omanyte";
                    PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(kindName, false);
                    if (pk == null) pk = DefDatabase<PawnKindDef>.GetNamed("PKC_Omanyte", false);
                    if (pk == null) return;

                    pickedPile.SplitOff(1).Destroy(DestroyMode.Vanish);

                    PawnGenerationRequest req = new PawnGenerationRequest(
                        pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1,
                        true, false, false, false, false, 0f, false, true, false, true, false,
                        false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                        null, null, null, null, null, null, null, null, false, false, false, false,
                        null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                        false, false, false, -1, 0, false
                    );
                    Pawn spawned = PawnGenerator.GeneratePawn(req);
                    if (spawned == null) return;

                    IntVec3 spot = CellFinder.RandomClosewalkCellNear(this.parent.Position, map, 3, null);
                    GenSpawn.Spawn(spawned, spot, map, WipeMode.Vanish);

                    if (spawned.training != null && TrainableDefOf.Tameness != null && spawned.training.CanBeTrained(TrainableDefOf.Tameness))
                    {
                        spawned.training.SetWantedRecursive(TrainableDefOf.Tameness, true);
                        spawned.training.Train(TrainableDefOf.Tameness, null, true);
                    }

                    bool hasScholar = PokemonTrainerGearHelper.HasNearbyResearcherCoat(map, this.parent.Position);
                    int vCount = hasScholar ? 5 : 4;
                    CompPokemon cp = spawned.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.EnsureSixIvsInitialized(true);
                        cp.level = Math.Max(cp.Props.baseLevel, 18);
                        cp.friendship = hasScholar ? 150 : 130;

                        int shinyDenom = Math.Max(8, RimPokeMod.Settings.shinyRateDenominator / 2);
                        GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
                        if (gc != null && gc.shinyCharmActive) shinyDenom = Math.Max(6, shinyDenom / 4);
                        if (gc != null && gc.IsSparklingSandwichActive) shinyDenom = Math.Max(5, Mathf.RoundToInt(shinyDenom / 2.5f));
                        if (!cp.isShiny && Rand.Chance(1.0f / shinyDenom))
                        {
                            cp.isShiny = true;
                            if (spawned.Drawer != null && spawned.Drawer.renderer != null)
                            {
                                spawned.Drawer.renderer.SetAllGraphicsDirty();
                            }
                        }

                        List<int> idxList = new List<int> { 0, 1, 2, 3, 4, 5 };
                        for (int k = 0; k < vCount; k++)
                        {
                            int pick = Rand.Range(0, idxList.Count);
                            cp.SetIvByIndex(idxList[pick], 31);
                            idxList.RemoveAt(pick);
                        }
                        cp.RecalcIvAverage();
                        cp.SyncLevelGrowthHediff(spawned);
                        cp.SyncLearnedAbilities(spawned, false, -1);

                        if (gc != null)
                        {
                            gc.RegisterCaught(pk.defName, cp.isShiny);
                        }
                    }

                    Vector3 vp = spawned.Position.ToVector3Shifted();
                    FleckMaker.ThrowLightningGlow(vp, map, 3.0f);
                    PKC_UI.ThrowText(vp, map, string.Format("高配复活·{0}V {1}!", vCount, spawned.LabelShortCap), new Color(0.55f, 0.95f, 1.0f), 2.8f);
                    Find.LetterStack.ReceiveLetter(
                        PKC_L10n.Display("精密化石复活完成：" + spawned.LabelShortCap),
                        PKC_L10n.Display(string.Format("古生物化石复活机成功重塑出精锐【{0}】（Lv.18 · 随机 {1} 项满 31 个体值 · 闪光判定已双倍强化{2}）！",
                            spawned.LabelShortCap, vCount, hasScholar ? " · 大木研究所白大褂加成晋升至 5V!" : "")),
                        LetterDefOf.PositiveEvent,
                        new TargetInfo(spawned),
                        null, null, null, null
                    );
                }));
            }

            if (opts.Count == 0)
            {
                PKC_UI.Message("当前地图没有可用于复活的古生物化石（可通过采矿、岩石/地面系牧场、远征或商队获取）。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }
    }

    public class CompProperties_UseEffectSandwich : CompProperties_UseEffect
    {
        public string sandwichKind = "";

        public CompProperties_UseEffectSandwich()
        {
            this.compClass = typeof(CompUseEffect_Sandwich);
        }
    }

    public class CompUseEffect_Sandwich : CompUseEffect
    {
        public CompProperties_UseEffectSandwich Props
        {
            get { return (CompProperties_UseEffectSandwich)this.props; }
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            int now = Find.TickManager.TicksGame;
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : (this.parent != null ? this.parent.MapHeld : Find.CurrentMap);

            if (usedBy != null && usedBy.needs != null)
            {
                if (usedBy.needs.food != null) usedBy.needs.food.CurLevel = usedBy.needs.food.MaxLevel;
                if (usedBy.needs.joy != null) usedBy.needs.joy.CurLevel = Mathf.Min(usedBy.needs.joy.MaxLevel, usedBy.needs.joy.CurLevel + 0.30f);
                if (PokemonDefOf.PKC_Thought_AteSandwich != null && usedBy.needs.mood != null
                    && usedBy.needs.mood.thoughts != null && usedBy.needs.mood.thoughts.memories != null)
                {
                    usedBy.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_AteSandwich, null, null);
                }
            }

            string sk = this.Props.sandwichKind ?? "";
            string title = "帕底亚三明治光环激活！";
            string msg = "";

            if (sk == "sparkling" && gc != null)
            {
                gc.sandwichSparklingUntilTick = (gc.sandwichSparklingUntilTick > now ? gc.sandwichSparklingUntilTick : now) + 30000;
                title = "★ 帕底亚闪光遭遇力激活（12h）";
                msg = "秘传闪光三明治金光四溢！接下来 12 小时内，所有生成的野生与复活宝可梦【★ 闪光出现概率】飙升至 2.5 倍！";
            }
            else if (sk == "catching" && gc != null)
            {
                gc.sandwichCatchingUntilTick = (gc.sandwichCatchingUntilTick > now ? gc.sandwichCatchingUntilTick : now) + 30000;
                title = "● 帕底亚捕获力 Lv.3 激活（12h）";
                msg = "捕获三明治香气充盈野餐篮！接下来 12 小时内全基地所有精灵球投掷捕获倍率额外 ×1.35！";
            }
            else if (sk == "exp" && gc != null)
            {
                gc.sandwichExpUntilTick = (gc.sandwichExpUntilTick > now ? gc.sandwichExpUntilTick : now) + 30000;
                title = "▲ 帕底亚经验力 Lv.3 激活（12h）";
                msg = "高能经验三明治令全队士气大振！接下来 12 小时内全队宝可梦战斗与营地劳作获取的经验值额外 ×1.50！";
            }
            else if (sk == "itemdrop" && gc != null)
            {
                gc.sandwichItemDropUntilTick = (gc.sandwichItemDropUntilTick > now ? gc.sandwichItemDropUntilTick : now) + 30000;
                title = "◆ 帕底亚掉宝力 Lv.3 激活（12h）";
                msg = "探索掉宝三明治唤醒寻宝嗅觉！接下来 12 小时内采矿发现化石、牧场刨宝及捡拾触发概率大幅提升！";
            }
            else if (sk == "encounter" && map != null)
            {
                this.SpawnEncounterWave(map);
                return;
            }

            if (usedBy != null && usedBy.Spawned && map != null)
            {
                FleckMaker.ThrowLightningGlow(usedBy.Position.ToVector3Shifted(), map, 2.2f);
                PKC_UI.ThrowText(usedBy.Position.ToVector3Shifted(), map, title, new Color(1.0f, 0.88f, 0.42f), 2.8f);
            }
            if (!string.IsNullOrEmpty(msg))
            {
                PKC_UI.Message(msg, usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid, MessageTypeDefOf.PositiveEvent, true);
            }
        }

        private void SpawnEncounterWave(Map map)
        {
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                PKC_UI.Message("找不到安全的地图边缘来吸引野生宝可梦。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            List<PawnKindDef> allKinds = PokemonCatalogHelper.GetAllPokemonKinds();
            List<PawnKindDef> pool = new List<PawnKindDef>();
            for (int i = 0; i < allKinds.Count; i++)
            {
                PawnKindDef k = allKinds[i];
                CompProperties_Pokemon cp = k != null && k.race != null ? k.race.GetCompProperties<CompProperties_Pokemon>() : null;
                if (cp != null && !cp.isLegendary)
                {
                    PokemonHabitatDef habitat = PokemonHabitatCatalog.Find(k.race.defName);
                    if (habitat == null || !habitat.IsFossil) pool.Add(k);
                }
            }
            if (pool.Count == 0) return;

            int count = Rand.RangeInclusive(3, 5);
            Pawn first = null;
            int shinyNum = 0;
            for (int i = 0; i < count; i++)
            {
                PawnKindDef chosen = pool[Rand.Range(0, pool.Count)];
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    chosen, null, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn p = PawnGenerator.GeneratePawn(req);
                if (p != null)
                {
                    GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
                    CompPokemon pc = p.TryGetComp<CompPokemon>();
                    if (pc != null && !pc.isShiny && Rand.Chance(0.15f))
                    {
                        pc.isShiny = true;
                        if (p.Drawer != null && p.Drawer.renderer != null)
                        {
                            p.Drawer.renderer.SetAllGraphicsDirty();
                        }
                        shinyNum++;
                    }
                    if (first == null) first = p;
                }
            }
            if (first != null)
            {
                Find.LetterStack.ReceiveLetter(
                    PKC_L10n.Display("帕底亚诱香·野生宝可梦来访！"),
                    PKC_L10n.Display(string.Format("诱香三明治散发出了令野生宝可梦无法抗拒的醇香！{0} 只多样野生宝可梦顺着风向加入了地图{1}，快装备发射器或携带精灵球出发收服吧！",
                        count, shinyNum > 0 ? string.Format("（其中闪烁着 {0} 只★闪光个体！）", shinyNum) : "")),
                    LetterDefOf.PositiveEvent,
                    new TargetInfo(first),
                    null, null, null, null
                );
            }
        }
    }
}
