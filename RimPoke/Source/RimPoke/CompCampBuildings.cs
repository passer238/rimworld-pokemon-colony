using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RimPoke
{
    public class CompPokeGenerator : CompPowerPlant
    {
        private int nearbyElectricCount = 0;
        private float electricBonusWatts = 0f;

        protected override float DesiredPowerOutput
        {
            get
            {
                if (!this.parent.Spawned || (this.flickableComp != null && !this.flickableComp.SwitchIsOn))
                {
                    return 0f;
                }
                return 400f + this.electricBonusWatts;
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            this.RefreshElectricCount();
            this.UpdateDesiredPowerOutput();
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250))
            {
                return;
            }
            this.RefreshElectricCount();
            this.UpdateDesiredPowerOutput();
        }

        private void RefreshElectricCount()
        {
            if (!this.parent.Spawned || this.parent.Map == null)
            {
                this.nearbyElectricCount = 0;
                this.electricBonusWatts = 0f;
                return;
            }
            int count = 0;
            float bonusW = 0f;
            Map map = this.parent.Map;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(this.parent.Position, 6.5f, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn p = things[i] as Pawn;
                    if (p == null || p.Dead || p.Downed || p.Faction != Faction.OfPlayer)
                    {
                        continue;
                    }
                    CompPokemon comp = p.TryGetComp<CompPokemon>();
                    if (comp != null && comp.HasType("电"))
                    {
                        float perPawn = 300f + comp.EffectiveLevel * 8f + comp.Props.baseSpA * 2f;
                        string ab = PokemonTraitRuntime.NormalizeAbilityName(comp.GetEffectiveAbilityName(p));
                        if (ab == "蓄电" || ab == "避雷针" || ab == "电气引擎" || ab == "蓄电池")
                        {
                            perPawn += 200f;
                        }
                        bonusW += perPawn;
                        count++;
                        if (count >= 3)
                        {
                            this.nearbyElectricCount = 3;
                            this.electricBonusWatts = bonusW;
                            return;
                        }
                    }
                }
            }
            this.nearbyElectricCount = count;
            this.electricBonusWatts = bonusW;
        }

        public override string CompInspectStringExtra()
        {
            string baseStr = base.CompInspectStringExtra();
            string extra = string.Format("附近电系充能伙伴：{0}/3（动态供电 +{1:F0} W，按等级、特攻与电系特性缩放）",
                this.nearbyElectricCount, this.electricBonusWatts);
            return PKC_L10n.Display(string.IsNullOrEmpty(baseStr) ? extra : baseStr + "\n" + extra);
        }
    }

    public class CompProperties_WildLure : CompProperties
    {
        public int autoSpawnIntervalTicks = 30000;
        public int manualCooldownTicks = 15000;
        public int legendaryCooldownTicks = 60000;

        public CompProperties_WildLure()
        {
            this.compClass = typeof(CompWildLure);
        }
    }

    public class CompWildLure : ThingComp
    {
        private int nextAutoSpawnTick = 0;
        private int manualReadyTick = 0;
        private int legendaryReadyTick = 0;

        public CompProperties_WildLure Props
        {
            get { return (CompProperties_WildLure)this.props; }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                this.nextAutoSpawnTick = Find.TickManager.TicksGame + this.Props.autoSpawnIntervalTicks;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.nextAutoSpawnTick, "pkcLureNextAuto", 0, false);
            Scribe_Values.Look<int>(ref this.manualReadyTick, "pkcLureManualReady", 0, false);
            Scribe_Values.Look<int>(ref this.legendaryReadyTick, "pkcLureLegendaryReady", 0, false);
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250))
            {
                return;
            }
            if (!this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                return;
            }
            CompRefuelable refuel = this.parent.TryGetComp<CompRefuelable>();
            if (refuel == null || !refuel.HasFuel)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (now >= this.nextAutoSpawnTick)
            {
                this.nextAutoSpawnTick = now + this.Props.autoSpawnIntervalTicks;
                this.SpawnLuredPokemon(1, false);
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (!this.parent.Spawned || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }
            CompRefuelable refuel = this.parent.TryGetComp<CompRefuelable>();
            int now = Find.TickManager.TicksGame;

            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display("散发树果诱香");
            cmd.defaultDesc = PKC_L10n.Display("消耗 5 份树果燃料，立即从全图鉴常规池中吸引 1~2 只野生宝可梦到来。");
            cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/LureIcon", false);
            if (refuel == null || refuel.Fuel < 5f)
            {
                PKC_UI.Disable(cmd, "树果燃料不足（需要 5 份）。");
            }
            else if (now < this.manualReadyTick)
            {
                float hours = (this.manualReadyTick - now) / 2500f;
                PKC_UI.Disable(cmd, string.Format("诱香冷却中（还需 {0:F1} 小时）。", hours));
            }
            cmd.action = delegate
            {
                if (refuel != null && refuel.Fuel >= 5f)
                {
                    refuel.ConsumeFuel(5f);
                    this.manualReadyTick = Find.TickManager.TicksGame + this.Props.manualCooldownTicks;
                    this.SpawnLuredPokemon(Rand.RangeInclusive(1, 2), false);
                }
            };
            yield return cmd;

            Command_Action legCmd = new Command_Action();
            legCmd.defaultLabel = PKC_L10n.Display("时空传说脉冲");
            legCmd.defaultDesc = PKC_L10n.Display("消耗 20 份树果燃料，发出超强诱波吸引 1 只稀有的传说/幻兽/异兽降临领地边缘（建议备好高级球或大师球）。");
            legCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/LureIcon", false);
            if (refuel == null || refuel.Fuel < 20f)
            {
                PKC_UI.Disable(legCmd, "树果燃料不足（需要 20 份）。");
            }
            else if (now < this.legendaryReadyTick)
            {
                float hours = (this.legendaryReadyTick - now) / 2500f;
                PKC_UI.Disable(legCmd, string.Format("时空脉冲充能中（还需 {0:F1} 小时）。", hours));
            }
            legCmd.action = delegate
            {
                if (refuel != null && refuel.Fuel >= 20f)
                {
                    refuel.ConsumeFuel(20f);
                    this.legendaryReadyTick = Find.TickManager.TicksGame + this.Props.legendaryCooldownTicks;
                    this.SpawnLuredPokemon(1, true);
                }
            };
            yield return legCmd;
        }

        private void SpawnLuredPokemon(int count, bool legendaryOnly)
        {
            Map map = this.parent.Map;
            if (map == null)
            {
                return;
            }
            List<PawnKindDef> pool = legendaryOnly
                ? PokemonCatalogHelper.GetLegendaryPokemonKinds()
                : PokemonCatalogHelper.GetRegularPokemonKinds();
            if (pool.Count == 0)
            {
                pool = PokemonCatalogHelper.GetAllPokemonKinds();
            }
            if (pool.Count == 0)
            {
                return;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return;
            }
            Pawn lastSpawned = null;
            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = pool[Rand.Range(0, pool.Count)];
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 4, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind, null, PawnGenerationContext.NonPlayer, map.Tile,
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
                    lastSpawned = p;
                }
            }
            if (lastSpawned != null)
            {
                FleckMaker.ThrowMetaPuff(this.parent.Position.ToVector3Shifted(), map);
                if (legendaryOnly)
                {
                    FleckMaker.ThrowLightningGlow(lastSpawned.Position.ToVector3Shifted(), map, 2.5f);
                    Find.LetterStack.ReceiveLetter(
                        PKC_L10n.Display("时空传说脉冲感应！"),
                        PKC_L10n.Display(string.Format("强烈的时空诱波吸引了稀有的 {0} 现身于孤岛边缘！把握机会使用高级球或大师球收服它。",
                            lastSpawned.LabelShortCap)),
                        LetterDefOf.PositiveEvent,
                        lastSpawned,
                        null, null, null, null
                    );
                }
                else
                {
                    PKC_UI.Message(
                        string.Format("吸引装置生效：野生的 {0} 等 {1} 只宝可梦被香气吸引来到了附近！", lastSpawned.LabelShortCap, count),
                        lastSpawned,
                        MessageTypeDefOf.PositiveEvent,
                        true
                    );
                }
            }
        }
    }

    public class CompProperties_TrainingFacility : CompProperties
    {
        public int cooldownTicks = 12000;
        public int xpReward = 45;
        public int evReward = 4;

        public CompProperties_TrainingFacility()
        {
            this.compClass = typeof(CompTrainingFacility);
        }
    }

    public class CompTrainingFacility : ThingComp
    {
        private int readyTick = 0;

        public CompProperties_TrainingFacility Props
        {
            get { return (CompProperties_TrainingFacility)this.props; }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.readyTick, "pkcTrainReady", 0, false);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (!this.parent.Spawned || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }
            int now = Find.TickManager.TicksGame;
            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display("开展营地特训（努力值）");
            cmd.defaultDesc = PKC_L10n.Display("为训练场周围 6.5 格内的所有己方宝可梦伙伴增加 +45 经验、+4 指定努力值，并赋予特训亢奋状态。");
            cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/TrainIcon", false);
            if (now < this.readyTick)
            {
                float hours = (this.readyTick - now) / 2500f;
                PKC_UI.Disable(cmd, string.Format("训练器材整理中（还需 {0:F1} 小时）。", hours));
            }
            cmd.action = delegate
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                string[] labels = new string[] { "HP 努力值", "物攻 Atk", "物防 Def", "特攻 SpA", "特防 SpD", "速度 Spe" };
                for (int i = 0; i < 6; i++)
                {
                    int idx = i;
                    opts.Add(new FloatMenuOption(labels[i] + " +" + this.Props.evReward, delegate
                    {
                        this.RunTrainingSession(idx);
                    }, MenuOptionPriority.Default, null, null, 0f, null, null));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
            };
            yield return cmd;
        }

        private void RunTrainingSession(int evIndex)
        {
            Map map = this.parent.Map;
            if (map == null)
            {
                return;
            }
            int trained = 0;
            int[] evGain = new int[6];
            if (evIndex >= 0 && evIndex < 6)
            {
                evGain[evIndex] = this.Props.evReward;
            }
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(this.parent.Position, 6.5f, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn p = things[i] as Pawn;
                    if (p == null || p.Dead || p.Downed || p.Faction != Faction.OfPlayer)
                    {
                        continue;
                    }
                    CompPokemon comp = p.TryGetComp<CompPokemon>();
                    if (comp != null)
                    {
                        comp.AddExperience(this.Props.xpReward, true);
                        comp.AddEffortValues(evGain[0], evGain[1], evGain[2], evGain[3], evGain[4], evGain[5]);
                        if (PokemonDefOf.PKC_TrainedBoost != null && p.health != null && p.health.hediffSet != null)
                        {
                            if (p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TrainedBoost) == null)
                            {
                                p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TrainedBoost, p, null), null, null, null);
                            }
                        }
                        FleckMaker.ThrowMetaPuff(p.Position.ToVector3Shifted(), map);
                        trained++;
                    }
                }
            }
            if (trained > 0)
            {
                this.readyTick = Find.TickManager.TicksGame + this.Props.cooldownTicks;
                PKC_UI.Message(
                    string.Format("特训结束：共有 {0} 只宝可梦伙伴获得了 +{1} 经验、+{2} 指定努力值与战斗状态提升！", trained, this.Props.xpReward, this.Props.evReward),
                    this.parent,
                    MessageTypeDefOf.PositiveEvent,
                    false
                );
            }
            else
            {
                PKC_UI.Message("训练场周围 6.5 格内没有己方清醒的宝可梦伙伴。", this.parent, MessageTypeDefOf.RejectInput, false);
            }
        }
    }

    public class CompProperties_IslandGym : CompProperties
    {
        public CompProperties_IslandGym()
        {
            this.compClass = typeof(CompIslandGym);
        }
    }

    public class CompIslandGym : ThingComp
    {
        private int badgesWon = 0;
        private int activeTier = 0;
        private int cooldownTick = 0;
        private int nextGloryTick = 0;
        private List<int> activeChallengerIds = new List<int>();

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.badgesWon, "pkcBadgesWon", 0, false);
            Scribe_Values.Look<int>(ref this.activeTier, "pkcActiveTier", 0, false);
            Scribe_Values.Look<int>(ref this.cooldownTick, "pkcGymCooldown", 0, false);
            Scribe_Values.Look<int>(ref this.nextGloryTick, "pkcNextGlory", 0, false);
            Scribe_Collections.Look<int>(ref this.activeChallengerIds, "pkcChallengers", LookMode.Value);
            if (this.activeChallengerIds == null)
            {
                this.activeChallengerIds = new List<int>();
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250))
            {
                return;
            }
            if (!this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                return;
            }

            Map map = this.parent.Map;
            int now = Find.TickManager.TicksGame;

            if (now >= this.nextGloryTick && PokemonDefOf.PKC_GymGlory != null)
            {
                this.nextGloryTick = now + 2500;
                foreach (IntVec3 cell in GenRadial.RadialCellsAround(this.parent.Position, 10f, true))
                {
                    if (!cell.InBounds(map))
                    {
                        continue;
                    }
                    List<Thing> things = cell.GetThingList(map);
                    for (int i = 0; i < things.Count; i++)
                    {
                        Pawn p = things[i] as Pawn;
                        if (p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.RaceProps.Humanlike)
                        {
                            if (p.health != null && p.health.hediffSet != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_GymGlory) == null)
                            {
                                p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_GymGlory, p, null), null, null, null);
                            }
                        }
                    }
                }
            }

            if (this.activeTier > 0 && this.activeChallengerIds.Count > 0)
            {
                bool anyRemaining = false;
                IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < allPawns.Count; i++)
                {
                    Pawn p = allPawns[i];
                    // 被精灵球收服的挑战者会转为玩家阵营，应视同已被击退，避免试炼永久卡住。
                    if (p != null && !p.Dead && !p.Downed && p.Faction != Faction.OfPlayer
                        && this.activeChallengerIds.Contains(p.thingIDNumber))
                    {
                        anyRemaining = true;
                        break;
                    }
                }
                if (!anyRemaining)
                {
                    this.GrantVictoryReward(map);
                }
            }
        }

        private void GrantVictoryReward(Map map)
        {
            int tier = this.activeTier;
            this.activeTier = 0;
            this.activeChallengerIds.Clear();
            this.badgesWon++;
            this.cooldownTick = Find.TickManager.TicksGame + 20000;

            List<Thing> rewards = new List<Thing>();
            if (PokemonDefOf.PKC_GymBadge != null)
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_GymBadge, null));
            }
            if (PokemonDefOf.PKC_RareCandy != null)
            {
                Thing candy = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                candy.stackCount = tier;
                rewards.Add(candy);
            }
            if (PokemonDefOf.PKC_UltraBall != null)
            {
                Thing balls = ThingMaker.MakeThing(PokemonDefOf.PKC_UltraBall, null);
                balls.stackCount = 1 + tier;
                rewards.Add(balls);
            }
            if (tier >= 2)
            {
                ThingDef[] stones = new ThingDef[]
                {
                    PokemonDefOf.PKC_FireStone, PokemonDefOf.PKC_WaterStone, PokemonDefOf.PKC_ThunderStone,
                    PokemonDefOf.PKC_LeafStone, PokemonDefOf.PKC_MoonStone, PokemonDefOf.PKC_SunStone,
                    PokemonDefOf.PKC_IceStone, PokemonDefOf.PKC_ShinyStone, PokemonDefOf.PKC_DuskStone,
                    PokemonDefOf.PKC_DawnStone, PokemonDefOf.PKC_LinkingCord
                };
                ThingDef chosen = stones[Rand.Range(0, stones.Length)];
                if (chosen != null)
                {
                    rewards.Add(ThingMaker.MakeThing(chosen, null));
                }
            }
            if (tier >= 3 && PokemonDefOf.PKC_MasterBall != null && Rand.Chance(0.45f))
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null));
            }

            if (rewards.Count > 0)
            {
                DropPodUtility.DropThingsNear(this.parent.Position, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);
            }

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("道馆试炼获胜！"),
                PKC_L10n.Display(string.Format("你的边缘营地成功击退了第 {0} 阶道馆试炼战队！\n\n营地累计已获胜 {1} 场，联盟已通过空投向道馆附近送出道馆徽章、神奇糖果、随机进化道具与高级精灵球奖励。",
                    tier, this.badgesWon)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(this.parent.Position, map, false),
                null, null, null, null
            );
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (!this.parent.Spawned || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            string[] labels = new string[] { "初阶道馆试炼", "中阶道馆试炼", "高阶道馆试炼" };
            string[] descs = new string[]
            {
                "从全图鉴抽取 3 只一阶道馆劲敌挑战营地，胜利可获得徽章、神奇糖果与高级球。",
                "从全图鉴抽取 4 只二阶进化形道馆战队，胜利额外获赠随机属性进化石或连接绳。",
                "从全图鉴抽取 4 只三阶最终进化形 + 1 只随机传说神兽，胜利有 45% 几率赢取大师球！"
            };

            int now = Find.TickManager.TicksGame;
            for (int t = 1; t <= 3; t++)
            {
                int tier = t;
                Command_Action cmd = new Command_Action();
                cmd.defaultLabel = PKC_L10n.Display(labels[tier - 1]);
                cmd.defaultDesc = PKC_L10n.Display(descs[tier - 1]);
                cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GymIcon", false);
                if (this.activeTier > 0)
                {
                    PKC_UI.Disable(cmd, "当前道馆试炼尚未结束。");
                }
                else if (now < this.cooldownTick)
                {
                    float hours = (this.cooldownTick - now) / 2500f;
                    PKC_UI.Disable(cmd, string.Format("道馆休整中（还需 {0:F1} 小时）。", hours));
                }
                cmd.action = delegate
                {
                    this.StartGymTrial(tier);
                };
                yield return cmd;
            }

            Command_Action leagueCmd = new Command_Action();
            leagueCmd.defaultLabel = PKC_L10n.Display("九大地区道馆与联盟");
            leagueCmd.defaultDesc = PKC_L10n.Display("打开九大地区 129 关道馆与冠军联盟征战界面，派遣挑战或查看全图鉴通关进度。");
            leagueCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GymIcon", false);
            leagueCmd.action = delegate
            {
                Find.WindowStack.Add(new Dialog_PokemonLeague(this.parent.Map, this.parent.Position));
            };
            yield return leagueCmd;

            Command_Action questCmd = new Command_Action();
            questCmd.defaultLabel = PKC_L10n.Display("联盟委托板");
            questCmd.defaultDesc = PKC_L10n.Display("查看并接取来自宝可梦联盟护林员的营救、清剿与生态采样委托，赢取奖励并提升联盟派系好感度。");
            questCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/QuestIcon", false);
            questCmd.action = delegate
            {
                if (this.parent.Map != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonQuests(this.parent.Map));
                }
            };
            yield return questCmd;

            GameComponent_RimPoke towerGc = GameComponent_RimPoke.Instance;
            int curFloor = towerGc != null ? Math.Max(1, towerGc.battleTowerFloor) : 1;
            int bestFloor = towerGc != null ? towerGc.battleTowerBestCleared : 0;
            Command_Action towerCmd = new Command_Action();
            towerCmd.defaultLabel = PKC_L10n.Display(string.Format("无限对战塔（第 {0} 层）", curFloor));
            towerCmd.defaultDesc = PKC_L10n.Display(string.Format("挑战层数无限攀升的孤岛进阶对战塔（当前：第 {0} 层｜历史最高突破：{1} 层）。每逢 5 的倍数层必遇★霸主准神/传说头目，获胜必奖金色王冠与大师球！", curFloor, bestFloor));
            towerCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GymIcon", false);
            if (towerGc != null && !string.IsNullOrEmpty(towerGc.activeStageId))
            {
                PKC_UI.Disable(towerCmd, "当前已有正在进行的地区道馆或对战塔挑战。");
            }
            towerCmd.action = delegate
            {
                if (GameComponent_RimPoke.Instance != null && this.parent.Map != null)
                {
                    GameComponent_RimPoke.Instance.StartBattleTowerFloor(this.parent.Map, this.parent.Position);
                }
            };
            yield return towerCmd;

            Command_Action reinfCmd = new Command_Action();
            reinfCmd.defaultLabel = PKC_L10n.Display("呼叫联盟空降增援");
            reinfCmd.defaultDesc = PKC_L10n.Display("当孤岛遭遇危机且联盟友好度 ≥40（或通关 ≥2 场地区道馆）时，召唤 3 名联盟护林员与高阶王牌宝可梦空降基地协防！");
            reinfCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/SquadIcon", false);
            reinfCmd.action = delegate
            {
                if (this.parent.Map != null)
                {
                    PokemonLeagueDiplomacyHelper.TryCallLeagueReinforcements(this.parent.Map, this.parent);
                }
            };
            yield return reinfCmd;
        }

        private void StartGymTrial(int tier)
        {
            Map map = this.parent.Map;
            if (map == null)
            {
                return;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Hostile, false, null))
            {
                PKC_UI.Message("找不到安全的地图边缘入口以开启试炼。", this.parent, MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<PawnKindDef> chosenKinds = new List<PawnKindDef>();
            if (tier == 1)
            {
                List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(1, 1, false);
                for (int i = 0; i < 3 && pool.Count > 0; i++)
                {
                    chosenKinds.Add(pool[Rand.Range(0, pool.Count)]);
                }
            }
            else if (tier == 2)
            {
                List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(2, 2, false);
                for (int i = 0; i < 4 && pool.Count > 0; i++)
                {
                    chosenKinds.Add(pool[Rand.Range(0, pool.Count)]);
                }
            }
            else
            {
                List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(3, 3, false);
                for (int i = 0; i < 4 && pool.Count > 0; i++)
                {
                    chosenKinds.Add(pool[Rand.Range(0, pool.Count)]);
                }
                List<PawnKindDef> legPool = PokemonCatalogHelper.GetLegendaryPokemonKinds();
                if (legPool.Count > 0)
                {
                    chosenKinds.Add(legPool[Rand.Range(0, legPool.Count)]);
                }
            }

            Faction hostileFac = Faction.OfAncientsHostile;
            List<Pawn> spawned = new List<Pawn>();
            this.activeChallengerIds.Clear();

            for (int i = 0; i < chosenKinds.Count; i++)
            {
                PawnKindDef kind = chosenKinds[i];
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind, hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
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
                    if (hostileFac == null && p.mindState != null && p.mindState.mentalStateHandler != null)
                    {
                        p.mindState.mentalStateHandler.TryStartMentalState(
                            MentalStateDefOf.ManhunterPermanent, null, false, false, false, null, false, false, false
                        );
                    }
                    spawned.Add(p);
                    this.activeChallengerIds.Add(p.thingIDNumber);
                }
            }

            if (spawned.Count == 0)
            {
                return;
            }

            if (hostileFac != null)
            {
                LordMaker.MakeNewLord(
                    hostileFac,
                    new LordJob_AssaultColony(hostileFac, false, false, false, false, false, false, false),
                    map,
                    spawned
                );
            }

            this.activeTier = tier;
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("道馆试炼开启！"),
                PKC_L10n.Display(string.Format("第 {0} 阶道馆试炼挑战队伍（共 {1} 只宝可梦）已从地图边缘进发！\n\n击败或倒地全部试炼对手即可获得丰厚奖励。",
                    tier, spawned.Count)),
                LetterDefOf.ThreatSmall,
                new TargetInfo(entryCell, map, false),
                null, null, null, null
            );
        }

        public override string CompInspectStringExtra()
        {
            string status = this.activeTier > 0
                ? string.Format("试炼进行中（第 {0} 阶）", this.activeTier)
                : "准备就绪";
            return PKC_L10n.Display(string.Format("累计赢得徽章：{0} 枚 | 道馆状态：{1}", this.badgesWon, status));
        }
    }

    public class CompProperties_IrrigationWheel : CompProperties
    {
        public float radius = 5.5f;
        public float growthBoost = 0.028f;
        public int maxPlantsPerPulse = 4;

        public CompProperties_IrrigationWheel()
        {
            this.compClass = typeof(CompIrrigationWheel);
        }
    }

    public class CompIrrigationWheel : ThingComp
    {
        public CompProperties_IrrigationWheel Props
        {
            get { return (CompProperties_IrrigationWheel)this.props; }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250))
            {
                return;
            }
            if (!this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                return;
            }
            CompPowerTrader power = this.parent.TryGetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
            {
                return;
            }
            CompRefuelable refuel = this.parent.TryGetComp<CompRefuelable>();
            if (refuel != null && !refuel.HasFuel)
            {
                return;
            }

            Map map = this.parent.Map;
            int boosted = 0;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(this.parent.Position, this.Props.radius, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                Plant plant = cell.GetPlant(map);
                if (plant != null && plant.def.plant != null && plant.def.plant.Sowable && !plant.Blighted && plant.Growth < 0.99f)
                {
                    plant.Growth = Mathf.Min(1f, plant.Growth + this.Props.growthBoost);
                    boosted++;
                    if (boosted >= this.Props.maxPlantsPerPulse)
                    {
                        break;
                    }
                }
            }
            if (boosted > 0)
            {
                FleckMaker.ThrowMetaPuff(this.parent.Position.ToVector3Shifted(), map);
            }
        }
    }

    public static class PokemonCatalogHelper
    {
        private static List<PawnKindDef> cachedAll;
        private static List<PawnKindDef> cachedRegular;
        private static List<PawnKindDef> cachedLegendary;

        private static void EnsureCache()
        {
            if (cachedAll != null)
            {
                return;
            }
            cachedAll = new List<PawnKindDef>();
            cachedRegular = new List<PawnKindDef>();
            cachedLegendary = new List<PawnKindDef>();
            List<PawnKindDef> all = DefDatabase<PawnKindDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                PawnKindDef k = all[i];
                if (k == null || k.race == null)
                {
                    continue;
                }
                CompProperties_Pokemon cp = k.race.GetCompProperties<CompProperties_Pokemon>();
                if (cp == null)
                {
                    continue;
                }
                cachedAll.Add(k);
                if (cp.isLegendary || cp.isRareSpecial)
                {
                    cachedLegendary.Add(k);
                }
                else
                {
                    cachedRegular.Add(k);
                }
            }
        }

        public static List<PawnKindDef> GetAllPokemonKinds()
        {
            EnsureCache();
            return cachedAll;
        }

        public static List<PawnKindDef> GetRegularPokemonKinds()
        {
            EnsureCache();
            return cachedRegular.Count > 0 ? cachedRegular : cachedAll;
        }

        public static List<PawnKindDef> GetLegendaryPokemonKinds()
        {
            EnsureCache();
            return cachedLegendary.Count > 0 ? cachedLegendary : cachedAll;
        }

        public static List<PawnKindDef> GetKindsByStage(int minStage, int maxStage, bool allowLegendary)
        {
            EnsureCache();
            List<PawnKindDef> result = new List<PawnKindDef>();
            for (int i = 0; i < cachedAll.Count; i++)
            {
                PawnKindDef k = cachedAll[i];
                CompProperties_Pokemon cp = k.race.GetCompProperties<CompProperties_Pokemon>();
                if (cp == null)
                {
                    continue;
                }
                if (!allowLegendary && (cp.isLegendary || cp.isRareSpecial))
                {
                    continue;
                }
                if (cp.evolutionStage >= minStage && cp.evolutionStage <= maxStage)
                {
                    result.Add(k);
                }
            }
            return result.Count > 0 ? result : GetRegularPokemonKinds();
        }
    }

    public class CompProperties_WatchPostGuard : CompProperties
    {
        public CompProperties_WatchPostGuard()
        {
            this.compClass = typeof(CompWatchPostGuard);
        }
    }

    public class CompWatchPostGuard : ThingComp
    {
        public int guardedPokemonId = -1;
        private int nextInterceptTick = 0;
        private int nextDropWarnTick = 0;
        private readonly HashSet<int> warnedDropPodIds = new HashSet<int>();

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.guardedPokemonId, "pkcGuardPawnId", -1, false);
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(15)) return;
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics) return;
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer) return;

            Pawn guard = this.FindAssignedPawn();
            if (guard == null || guard.Dead || guard.Downed || !guard.Spawned) return;
            if (guard.Position.DistanceToSquared(this.parent.Position) > 36f) return;

            CompPokemon cp = guard.TryGetComp<CompPokemon>();
            if (cp == null) return;
            if (!cp.HasType("飞行") && !cp.HasType("超能力") && !cp.HasType("龙")) return;

            Map map = this.parent.Map;
            int now = Find.TickManager.TicksGame;
            bool airMastery = RimPokeMechanics.HasSynergy(guard, cp, "制空防线");

            // 1. 凌空拦截敌方迫击炮弹 / 高抛重炮弹
            if (now >= this.nextInterceptTick && map.listerThings != null)
            {
                List<Thing> projs = new List<Thing>(map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile));
                float maxSq = airMastery ? 784f : 484f; // 28 格 / 22 格
                for (int i = 0; i < projs.Count; i++)
                {
                    Projectile proj = projs[i] as Projectile;
                    if (proj == null || proj.Destroyed || !proj.Spawned) continue;
                    if (proj.Position.DistanceToSquared(this.parent.Position) > maxSq) continue;
                    bool hostileProj = proj.Launcher == null || proj.Launcher.Faction == null || proj.Launcher.Faction.HostileTo(Faction.OfPlayer);
                    if (!hostileProj) continue;
                    bool isMortarOrExplosive = proj is Projectile_Explosive || (proj.def.projectile != null && proj.def.projectile.flyOverhead);
                    if (!isMortarOrExplosive) continue;

                    IntVec3 hitCell = proj.Position;
                    proj.Destroy(DestroyMode.Vanish);
                    FleckMaker.ThrowLightningGlow(hitCell.ToVector3Shifted(), map, 2.2f);
                    FleckMaker.ThrowDustPuffThick(hitCell.ToVector3Shifted(), map, 1.8f, new Color(0.55f, 0.92f, 1.0f));
                    PKC_UI.ThrowText(hitCell.ToVector3Shifted(), map,
                        cp.HasType("超能力") ? "念力拦截·摧毁炮弹!" : "暴风拦截·击落炮弹!",
                        new Color(0.55f, 0.95f, 1.0f), 2.4f);
                    this.nextInterceptTick = now + (airMastery ? 180 : 360);
                    break;
                }
            }

            // 2. 空投袭击落点提前预警
            if (now >= this.nextDropWarnTick && ThingDefOf.DropPodIncoming != null && map.listerThings != null)
            {
                this.nextDropWarnTick = now + 45;
                List<Thing> pods = map.listerThings.ThingsOfDef(ThingDefOf.DropPodIncoming);
                float warnSq = airMastery ? 999999f : 1600f; // 40 格 或 全图制空
                for (int i = 0; i < pods.Count; i++)
                {
                    DropPodIncoming pod = pods[i] as DropPodIncoming;
                    if (pod == null || pod.Destroyed || !pod.Spawned) continue;
                    if (this.warnedDropPodIds.Contains(pod.thingIDNumber)) continue;
                    if (pod.Position.DistanceToSquared(this.parent.Position) > warnSq) continue;

                    bool hasHostile = false;
                    if (pod.Contents != null)
                    {
                        ThingOwner inner = pod.Contents.GetDirectlyHeldThings();
                        if (inner != null)
                        {
                            for (int ii = 0; ii < inner.Count; ii++)
                            {
                                Pawn pInside = inner[ii] as Pawn;
                                if (pInside != null && pInside.Faction != null && pInside.Faction.HostileTo(Faction.OfPlayer))
                                {
                                    hasHostile = true;
                                    break;
                                }
                            }
                        }
                    }
                    if (!hasHostile) continue;

                    this.warnedDropPodIds.Add(pod.thingIDNumber);
                    FleckMaker.ThrowLightningGlow(pod.Position.ToVector3Shifted(), map, 2.8f);
                    PKC_UI.ThrowText(pod.Position.ToVector3Shifted(), map, "⚠ 敌军空投落点预警!", new Color(1.0f, 0.35f, 0.30f), 2.8f);
                    PKC_UI.Message(string.Format("空域防线雷达预警！驻守瞭望桩的【{0}】提前锁定了敌方空投仓精准落点！", guard.LabelShortCap),
                        new LookTargets(pod.Position, map), MessageTypeDefOf.ThreatBig, false);
                }
            }
        }

        public Pawn FindAssignedPawn()
        {
            if (this.guardedPokemonId < 0 || this.parent == null || this.parent.Map == null)
            {
                return null;
            }
            List<Pawn> list = this.parent.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p != null && !p.Dead && p.thingIDNumber == this.guardedPokemonId)
                {
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null && cp.assignedWatchPostId == this.parent.thingIDNumber)
                    {
                        return p;
                    }
                }
            }
            return null;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            this.ReleaseGuardOnMap(map);
            base.PostDeSpawn(map, mode);
        }

        private void ReleaseGuardOnMap(Map map)
        {
            if (this.guardedPokemonId < 0 || map == null)
            {
                this.guardedPokemonId = -1;
                return;
            }
            List<Pawn> list = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p != null && p.thingIDNumber == this.guardedPokemonId)
                {
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null && this.parent != null && cp.assignedWatchPostId == this.parent.thingIDNumber)
                    {
                        cp.assignedWatchPostId = -1;
                        if (cp.combatStance == 2) cp.combatStance = 0;
                    }
                }
            }
            this.guardedPokemonId = -1;
        }

        public override string CompInspectStringExtra()
        {
            Pawn p = this.FindAssignedPawn();
            if (p == null)
            {
                return PKC_L10n.Display("哨位警戒状态：空闲（指派飞行/龙/超能力系还可解锁迫击炮弹凌空拦截与空投预警）");
            }
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            bool canAirDef = cp != null && (cp.HasType("飞行") || cp.HasType("超能力") || cp.HasType("龙"));
            bool airMastery = cp != null && RimPokeMechanics.HasSynergy(p, cp, "制空防线");
            string airTag = canAirDef
                ? (airMastery ? "｜★制空防线·全图空投预警 & 3秒拦截" : "｜已激活：迫击炮拦截与空投落点预警")
                : "";
            return PKC_L10n.Display(string.Format("哨位警戒伙伴：{0}（驻防中：精准/闪避/索敌提升{1}）", p.LabelShortCap, airTag));
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned || this.parent.Faction != Faction.OfPlayer || this.parent.Map == null)
            {
                yield break;
            }

            Command_Action assignCmd = new Command_Action();
            assignCmd.defaultLabel = PKC_L10n.Display("指派宝可梦驻守");
            assignCmd.defaultDesc = PKC_L10n.Display("指派一只己方宝可梦长期驻守在这座警戒瞭望桩上担任元素防卫炮台（射程+20%、精准与威力提升）。");
            assignCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GuardPostIcon", false);
            assignCmd.action = delegate
            {
                Map m = this.parent.Map;
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                List<Pawn> spawned = m.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < spawned.Count; i++)
                {
                    Pawn p = spawned[i];
                    if (p == null || p.Dead) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp == null) continue;
                    Pawn targetP = p;
                    CompPokemon targetCp = cp;
                    opts.Add(new FloatMenuOption(string.Format("{0} (Lv.{1}｜{2})", targetP.LabelShortCap, targetCp.EffectiveLevel, targetCp.Props.primaryType), delegate
                    {
                        this.ReleaseGuardOnMap(m);
                        this.guardedPokemonId = targetP.thingIDNumber;
                        targetCp.assignedWatchPostId = this.parent.thingIDNumber;
                        targetCp.combatStance = 2;
                        targetCp.holdPosition = this.parent.Position;
                        PKC_UI.Message(string.Format("{0} 已接管瞭望桩哨位，担任营地固定防卫炮台！", targetP.LabelShortCap),
                            targetP, MessageTypeDefOf.PositiveEvent, false);
                    }));
                }
                if (opts.Count == 0)
                {
                    opts.Add(new FloatMenuOption("当前地图没有可指派的己方宝可梦", null));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
            };
            yield return assignCmd;

            if (this.FindAssignedPawn() != null)
            {
                Command_Action unassignCmd = new Command_Action();
                unassignCmd.defaultLabel = PKC_L10n.Display("解除哨位驻守");
                unassignCmd.defaultDesc = PKC_L10n.Display("解除当前宝可梦的哨位驻守任务，令其恢复主动迎敌与营地自由活动。");
                unassignCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/GuardPostIcon", false);
                unassignCmd.action = delegate
                {
                    this.ReleaseGuardOnMap(this.parent.Map);
                    PKC_UI.Message("已解除该瞭望桩的宝可梦驻守绑定。", this.parent, MessageTypeDefOf.NeutralEvent, false);
                };
                yield return unassignCmd;
            }
        }
    }
}
