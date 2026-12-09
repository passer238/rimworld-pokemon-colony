using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class ExpeditionRouteInfo
    {
        public string routeId;
        public string label;
        public string desc;
        public string[] preferredTypes;
        public int baseDurationTicks;

        public ExpeditionRouteInfo(string routeId, string label, string desc, string[] preferredTypes, int baseDurationTicks)
        {
            this.routeId = routeId;
            this.label = label;
            this.desc = desc;
            this.preferredTypes = preferredTypes;
            this.baseDurationTicks = baseDurationTicks;
        }
    }

    public class Building_ExpeditionBoard : Building, IThingHolder
    {
        public static readonly ExpeditionRouteInfo[] Routes = new ExpeditionRouteInfo[]
        {
            new ExpeditionRouteInfo(
                "mine_ruins",
                "深山矿脉勘探",
                "深入星外岛屿古代矿道（推荐：岩石 / 地面 / 钢系），满载钢铁、玻璃钢、黄金、翡翠与工业零部件而归。",
                new string[] { "岩石", "地面", "钢" },
                30000
            ),
            new ExpeditionRouteInfo(
                "tech_ruins",
                "古代科技遗迹",
                "探索神秘机械遗产库（推荐：超能力 / 电 / 钢系），搜集高级零部件、招式学习器、力量锻炼器与特性膏药。",
                new string[] { "超能力", "电", "钢" },
                45000
            ),
            new ExpeditionRouteInfo(
                "berry_grove",
                "秘境树果果园",
                "漫步灵气丰沛的野生树果秘境（推荐：草 / 虫 / 水系），采摘木子果、苹野果、清点秘果、性格薄荷与营地树果咖喱。",
                new string[] { "草", "虫", "水" },
                24000
            ),
            new ExpeditionRouteInfo(
                "sunken_ship",
                "海底沉船寻宝",
                "潜入远古沉船宝库（推荐：水 / 冰 / 龙系），打捞白银、巨大金珠、星星碎片、心之鳞片与各色属性进化石。",
                new string[] { "水", "冰", "龙" },
                42000
            ),
            new ExpeditionRouteInfo(
                "champion_valley",
                "冠军试炼绝谷",
                "挑战传说遗留的凶险试炼谷（推荐：龙 / 格斗 / 恶 / 超能力系），赢取神奇糖果、银色王冠、对战携带物，乃至金色王冠与大师球！",
                new string[] { "龙", "格斗", "恶", "超能力" },
                60000
            )
        };

        public ThingOwner<Pawn> expeditionPawns;
        public int activeRouteIndex = -1;
        public int startTick = 0;
        public int finishTick = 0;
        public float jackpotChance = 0.15f;
        private List<bool> fromPcFlags = new List<bool>();

        public Building_ExpeditionBoard()
        {
            this.expeditionPawns = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public bool IsExpeditionActive
        {
            get { return this.activeRouteIndex >= 0 && this.expeditionPawns != null && this.expeditionPawns.Count > 0; }
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, this.GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return this.expeditionPawns;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look<ThingOwner<Pawn>>(ref this.expeditionPawns, "pkcExpPawns", new object[] { this });
            Scribe_Values.Look<int>(ref this.activeRouteIndex, "pkcExpRouteIdx", -1, false);
            Scribe_Values.Look<int>(ref this.startTick, "pkcExpStartTick", 0, false);
            Scribe_Values.Look<int>(ref this.finishTick, "pkcExpFinishTick", 0, false);
            Scribe_Values.Look<float>(ref this.jackpotChance, "pkcExpJackpot", 0.15f, false);
            Scribe_Collections.Look<bool>(ref this.fromPcFlags, "pkcExpFromPcFlags", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (this.expeditionPawns == null) this.expeditionPawns = new ThingOwner<Pawn>(this, false, LookMode.Deep);
                if (this.fromPcFlags == null) this.fromPcFlags = new List<bool>();
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (!this.IsHashIntervalTick(250) || !this.Spawned || this.Map == null)
            {
                return;
            }
            if (this.IsExpeditionActive && Find.TickManager.TicksGame >= this.finishTick)
            {
                this.CompleteExpedition();
            }
        }

        public void ComputePreviewMetrics(int routeIdx, List<Pawn> squad, out int finalDurationTicks, out float outJackpotChance, out int matchedTypes)
        {
            ExpeditionRouteInfo route = Routes[Mathf.Clamp(routeIdx, 0, Routes.Length - 1)];
            matchedTypes = 0;
            int totalLv = 0;
            int bonusPower = 0;

            for (int i = 0; i < squad.Count; i++)
            {
                CompPokemon cp = squad[i].TryGetComp<CompPokemon>();
                if (cp == null) continue;
                totalLv += cp.EffectiveLevel;
                if (cp.isAlpha) bonusPower += 10;
                if (cp.isShiny) bonusPower += 5;
                for (int ti = 0; ti < route.preferredTypes.Length; ti++)
                {
                    if (cp.HasType(route.preferredTypes[ti]))
                    {
                        matchedTypes++;
                        break;
                    }
                }
            }

            float avgLv = squad.Count > 0 ? (totalLv / (float)squad.Count) : 10f;
            float speedReduce = Mathf.Clamp(matchedTypes * 0.08f + avgLv * 0.0025f + squad.Count * 0.02f, 0f, 0.45f);
            finalDurationTicks = Math.Max(6000, Mathf.RoundToInt(route.baseDurationTicks * (1f - speedReduce)));
            outJackpotChance = Mathf.Clamp(0.10f + matchedTypes * 0.08f + bonusPower * 0.01f + avgLv * 0.003f, 0.10f, 0.65f);
        }

        public bool LaunchExpedition(int routeIdx, List<Pawn> chosenPawns, List<Building_PokemonPC> sourcePcs)
        {
            if (this.IsExpeditionActive || chosenPawns == null || chosenPawns.Count == 0 || this.Map == null)
            {
                return false;
            }

            int dur;
            float jp;
            int matched;
            this.ComputePreviewMetrics(routeIdx, chosenPawns, out dur, out jp, out matched);

            this.fromPcFlags.Clear();
            for (int i = 0; i < chosenPawns.Count; i++)
            {
                Pawn p = chosenPawns[i];
                Building_PokemonPC pc = sourcePcs != null && i < sourcePcs.Count ? sourcePcs[i] : null;
                bool cameFromPc = pc != null && pc.storedPawns != null && pc.storedPawns.Contains(p);
                if (cameFromPc)
                {
                    pc.storedPawns.Remove(p);
                }
                else if (p.Spawned)
                {
                    p.DeSpawn(DestroyMode.Vanish);
                }
                this.expeditionPawns.TryAdd(p, false);
                this.fromPcFlags.Add(cameFromPc);
            }

            this.activeRouteIndex = routeIdx;
            this.startTick = Find.TickManager.TicksGame;
            this.finishTick = this.startTick + dur;
            this.jackpotChance = jp;

            ExpeditionRouteInfo route = Routes[routeIdx];
            PKC_UI.Message(
                string.Format("远征队已出发前往【{0}】！（共 {1} 名伙伴，预计耗时 {2:F1} 小时，大成功概率 {3}%）",
                    route.label, this.expeditionPawns.Count, dur / 2500f, Mathf.RoundToInt(jp * 100f)),
                this,
                MessageTypeDefOf.PositiveEvent,
                false
            );
            return true;
        }

        private void CompleteExpedition()
        {
            if (this.Map == null) return;
            Map map = this.Map;
            int rIdx = Mathf.Clamp(this.activeRouteIndex, 0, Routes.Length - 1);
            ExpeditionRouteInfo route = Routes[rIdx];
            bool jackpot = Rand.Chance(this.jackpotChance);

            List<Thing> rewards = this.BuildRouteRewards(route.routeId, jackpot);
            if (rewards.Count > 0)
            {
                DropPodUtility.DropThingsNear(this.Position, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);
            }

            List<Pawn> members = new List<Pawn>();
            for (int i = 0; i < this.expeditionPawns.Count; i++) members.Add(this.expeditionPawns[i]);

            Building_PokemonPC availablePc = FindBestPcOnMap(map);
            int returnedToPc = 0;
            int returnedToMap = 0;

            for (int i = 0; i < members.Count; i++)
            {
                Pawn p = members[i];
                this.expeditionPawns.Remove(p);
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    cp.AddExperience(jackpot ? 95 : 55, false);
                    cp.AddFriendship(jackpot ? 20 : 12);
                }
                bool wantPc = i < this.fromPcFlags.Count && this.fromPcFlags[i];
                if (wantPc && availablePc != null && availablePc.storedPawns != null
                    && availablePc.storedPawns.Count < Building_PokemonPC.MaxCapacity)
                {
                    availablePc.storedPawns.TryAdd(p, false);
                    returnedToPc++;
                }
                else
                {
                    IntVec3 spot = CellFinder.RandomClosewalkCellNear(this.Position, map, 3, null);
                    GenSpawn.Spawn(p, spot, map, WipeMode.Vanish);
                    returnedToMap++;
                }
            }

            this.activeRouteIndex = -1;
            this.fromPcFlags.Clear();

            PokemonAudio.PlaySfx("CaptureSuccess", map, this.Position);
            PokemonVfxHelper.SpawnShinySparkleBurst(map, this.Position.ToVector3Shifted());

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display(jackpot ? "远征大成功凯旋！" : "远征队圆满归来！"),
                PKC_L10n.Display(string.Format("前往【{0}】的远征队已凯旋{1}！\n\n战利品（共 {2} 份）已空投送至派遣所旁；{3}名队员全员获赠实战经验与亲密度（{4} 只已自动存回电脑箱，{5} 只回到营地）。",
                    route.label,
                    jackpot ? "【触发大成功 · 稀有战利品加倍】" : "",
                    rewards.Count,
                    members.Count,
                    returnedToPc,
                    returnedToMap)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(this.Position, map, false),
                null, null, null, null
            );
        }

        private List<Thing> BuildRouteRewards(string routeId, bool jackpot)
        {
            List<Thing> list = new List<Thing>();
            int mult = jackpot ? 2 : 1;

            if (routeId == "mine_ruins")
            {
                AddRewardStack(list, "Steel", 35 * mult);
                AddRewardStack(list, "Plasteel", (jackpot ? 24 : 10));
                AddRewardStack(list, "Gold", 10 * mult);
                AddRewardStack(list, "Jade", 12 * mult);
                AddRewardStack(list, "ComponentIndustrial", 3 * mult);
                if (Rand.Chance(jackpot ? 0.85f : 0.45f)) AddRewardStack(list, PokemonExpandedItemCatalog.PickRandomFossilDefName(), 1);
                if (Rand.Chance(jackpot ? 0.50f : 0.25f))
                {
                    AddRewardStack(list, Rand.Chance(0.5f) ? "PKC_HardStone" : "PKC_MetalCoat", 1);
                }
            }
            else if (routeId == "tech_ruins")
            {
                AddRewardStack(list, "Plasteel", 14 * mult);
                AddRewardStack(list, "ComponentIndustrial", 4 * mult);
                AddRewardStack(list, "ComponentSpacer", jackpot ? 2 : 1);
                AddRewardStack(list, "PKC_MoveTM", 1);
                AddRewardStack(list, "PKC_ExpCandyM", 1 * mult);
                if (Rand.Chance(jackpot ? 0.8f : 0.35f)) AddRewardStack(list, "PKC_PowerTrainingBand", 1);
                if (Rand.Chance(jackpot ? 0.65f : 0.30f)) AddRewardStack(list, "PKC_AbilityCapsule", 1);
                if (Rand.Chance(jackpot ? 0.55f : 0.25f))
                {
                    AddRewardStack(list, Rand.Chance(0.5f) ? "PKC_Electirizer" : "PKC_Magmarizer", 1);
                }
                if (jackpot && Rand.Chance(0.55f)) AddRewardStack(list, "PKC_AbilityPatch", 1);
            }
            else if (routeId == "berry_grove")
            {
                AddRewardStack(list, "PKC_LumBerry", 4 * mult);
                AddRewardStack(list, "PKC_LeppaBerry", 4 * mult);
                AddRewardStack(list, "PKC_ResetEvBerry", 5 * mult);
                AddRewardStack(list, "PKC_SitrusBerry", 8 * mult);
                AddRewardStack(list, "PKC_PokeCurry", 2 * mult);
                AddRewardStack(list, "PKC_ExpCandyS", 2 * mult);
                string[] extraBerries = new string[] { "PKC_RawstBerry", "PKC_AspearBerry", "PKC_YacheBerry", "PKC_ShucaBerry", "PKC_RoseliBerry", "PKC_ChopleBerry", "PKC_LiechiBerry" };
                AddRewardStack(list, extraBerries[Rand.Range(0, extraBerries.Length)], 2 * mult);
                if (Rand.Chance(jackpot ? 0.85f : 0.45f)) AddRewardStack(list, "PKC_NatureMint", 1);
            }
            else if (routeId == "sunken_ship")
            {
                AddRewardStack(list, "Silver", 280 * mult);
                AddRewardStack(list, "PKC_Nugget", 1 * mult);
                AddRewardStack(list, "PKC_HeartScale", 2 * mult);
                AddRewardStack(list, "PKC_DiveBall", 3 * mult);
                if (Rand.Chance(jackpot ? 0.90f : 0.45f)) AddRewardStack(list, "PKC_StarPiece", 1);
                if (Rand.Chance(jackpot ? 0.70f : 0.35f))
                {
                    AddRewardStack(list, Rand.Chance(0.5f) ? "PKC_HelixFossil" : "PKC_DomeFossil", 1);
                }
                if (Rand.Chance(jackpot ? 0.55f : 0.25f))
                {
                    AddRewardStack(list, Rand.Chance(0.5f) ? "PKC_PrismScale" : "PKC_ShellBell", 1);
                }
                string[] stones = new string[]
                {
                    "PKC_WaterStone", "PKC_IceStone", "PKC_FireStone", "PKC_ThunderStone",
                    "PKC_MoonStone", "PKC_DawnStone", "PKC_DuskStone", "PKC_LinkingCord"
                };
                AddRewardStack(list, stones[Rand.Range(0, stones.Length)], mult);
            }
            else
            {
                AddRewardStack(list, "PKC_RareCandy", 2 * mult);
                AddRewardStack(list, "PKC_ExpCandyL", 1 * mult);
                AddRewardStack(list, "PKC_UltraBall", 4 * mult);
                AddRewardStack(list, Rand.Chance(0.5f) ? "PKC_LuxuryBall" : "PKC_BeastBall", 2 * mult);
                AddRewardStack(list, "PKC_BottleCap", 1);
                string[] evDrinks = new string[] { "PKC_HPUp", "PKC_Protein", "PKC_Iron", "PKC_Calcium", "PKC_Zinc", "PKC_Carbos" };
                AddRewardStack(list, evDrinks[Rand.Range(0, evDrinks.Length)], 2 * mult);
                string[] charms = new string[] { "PKC_LifeOrb", "PKC_ChoiceBand", "PKC_ChoiceSpecs", "PKC_ChoiceScarf", "PKC_FocusSash", "PKC_AssaultVest" };
                if (Rand.Chance(jackpot ? 0.85f : 0.40f))
                {
                    AddRewardStack(list, Rand.Chance(0.5f) ? charms[Rand.Range(0, charms.Length)] : PokemonExpandedItemCatalog.PickRandomTacticalLootDefName(), 1);
                }
                if (Rand.Chance(jackpot ? 0.65f : 0.30f)) AddRewardStack(list, PokemonExpandedItemCatalog.PickRandomEvoLootDefName(), 1);
                if (jackpot && Rand.Chance(0.45f)) AddRewardStack(list, "PKC_GoldBottleCap", 1);
                if (jackpot && Rand.Chance(0.25f)) AddRewardStack(list, "PKC_MasterBall", 1);
                if (jackpot && Rand.Chance(0.18f)) AddRewardStack(list, "PKC_SacredAsh", 1);
            }
            return list;
        }

        private static void AddRewardStack(List<Thing> list, string defName, int count)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamed(defName, false);
            if (td == null || count <= 0) return;
            Thing t = ThingMaker.MakeThing(td, null);
            t.stackCount = Math.Min(count, td.stackLimit);
            list.Add(t);
        }

        private static Building_PokemonPC FindBestPcOnMap(Map map)
        {
            if (map == null) return null;
            foreach (Building_PokemonPC pc in map.listerBuildings.AllBuildingsColonistOfClass<Building_PokemonPC>())
            {
                if (pc != null && !pc.Destroyed && pc.Spawned && pc.storedPawns != null && pc.storedPawns.Count < Building_PokemonPC.MaxCapacity)
                {
                    return pc;
                }
            }
            return null;
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (this.expeditionPawns != null && this.expeditionPawns.Count > 0 && this.MapHeld != null)
            {
                Map m = this.MapHeld;
                IntVec3 pos = this.PositionHeld;
                List<Pawn> dump = new List<Pawn>();
                for (int i = 0; i < this.expeditionPawns.Count; i++) dump.Add(this.expeditionPawns[i]);
                for (int i = 0; i < dump.Count; i++)
                {
                    this.expeditionPawns.Remove(dump[i]);
                    GenSpawn.Spawn(dump[i], pos, m, WipeMode.Vanish);
                }
            }
            base.Destroy(mode);
        }

        public override string GetInspectString()
        {
            string s = base.GetInspectString();
            string status;
            if (this.IsExpeditionActive)
            {
                ExpeditionRouteInfo route = Routes[Mathf.Clamp(this.activeRouteIndex, 0, Routes.Length - 1)];
                int total = Math.Max(1, this.finishTick - this.startTick);
                int elapsed = Find.TickManager.TicksGame - this.startTick;
                int pct = Mathf.Clamp(Mathf.RoundToInt((elapsed / (float)total) * 100f), 0, 100);
                float remHrs = Math.Max(0f, (this.finishTick - Find.TickManager.TicksGame) / 2500f);
                status = string.Format("远征进行中：【{0}】| 队员 {1} 只 | 进度 {2}%（剩余 {3:F1} 小时）",
                    route.label, this.expeditionPawns.Count, pct, remHrs);
            }
            else
            {
                status = "派遣所待命中（可随时从 1200 格电脑箱或地图调派 1~6 只宝可梦出发远征）";
            }
            return PKC_L10n.Display(string.IsNullOrEmpty(s) ? status : s + "\n" + status);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }
            if (this.Spawned && this.Faction == Faction.OfPlayer)
            {
                Command_Action cmd = new Command_Action();
                cmd.defaultLabel = PKC_L10n.Display(this.IsExpeditionActive ? "查看远征进度" : "派遣宝可梦远征");
                cmd.defaultDesc = PKC_L10n.Display("打开远征派遣总控台，从电脑箱或地图挑选 1~6 只宝可梦探索资源区与遗迹，自动带回大量物资与稀有进化秘宝！");
                cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ExpeditionIcon", false);
                cmd.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_PokemonExpedition(this));
                };
                yield return cmd;

                Command_Action questCmd = new Command_Action();
                questCmd.defaultLabel = PKC_L10n.Display("联盟委托板");
                questCmd.defaultDesc = PKC_L10n.Display("查看并接取来自宝可梦联盟护林员的营救、清剿与生态采样委托，赢取丰厚赏金与护林员好感度。");
                questCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/QuestIcon", false);
                questCmd.action = delegate
                {
                    if (this.Map != null)
                    {
                        Find.WindowStack.Add(new Dialog_PokemonQuests(this.Map));
                    }
                };
                yield return questCmd;

                Command_Action flyCmd = new Command_Action();
                flyCmd.defaultLabel = PKC_L10n.Display("飞空术·商队空投");
                flyCmd.defaultDesc = PKC_L10n.Display("派遣基地内 Lv.30+ 的飞行或龙系伙伴腾空驰援，向大地图在途己方商队即时空投干粮、药品或精灵球与树果补给（冷却 12h）。");
                flyCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ExpeditionIcon", false);
                flyCmd.action = delegate
                {
                    PokemonWorldLogisticsHelper.OpenFlyAirdropMenu(this.Map, null);
                };
                yield return flyCmd;

                Command_Action tpCmd = new Command_Action();
                tpCmd.defaultLabel = PKC_L10n.Display("瞬间移动·撤回商队");
                tpCmd.defaultDesc = PKC_L10n.Display("借助基地或商队中 Lv.30+ 超能力系伙伴施展空间秘传技，将野外商队连人带物瞬间安全撤回主基地（冷却 24h）！");
                tpCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/RecallIcon", false);
                tpCmd.action = delegate
                {
                    PokemonWorldLogisticsHelper.OpenTeleportRecallMenu(this.Map, null);
                };
                yield return tpCmd;

                Command_Action handoverCmd = new Command_Action();
                handoverCmd.defaultLabel = PKC_L10n.Display("移交反派战俘");
                handoverCmd.defaultDesc = PKC_L10n.Display("将殖民地关押的偷猎同盟、火岩队、水舰队、银河队等反派战俘正式移交宝可梦联盟押解，换取大量白银、高级球与联盟好感度！");
                handoverCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/QuestIcon", false);
                handoverCmd.action = delegate
                {
                    PokemonLeagueDiplomacyHelper.OpenHandoverPrisonerMenu(this.Map, this);
                };
                yield return handoverCmd;

                Command_Action reinfCmd = new Command_Action();
                reinfCmd.defaultLabel = PKC_L10n.Display("联盟空降增援");
                reinfCmd.defaultDesc = PKC_L10n.Display("与联盟友好度 ≥40（或地区通关 ≥2场）时，可呼叫 3 名联盟护林员携带高阶搭档空降基地协防御敌（冷却 3 天）。");
                reinfCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/SquadIcon", false);
                reinfCmd.action = delegate
                {
                    PokemonLeagueDiplomacyHelper.TryCallLeagueReinforcements(this.Map, this);
                };
                yield return reinfCmd;
            }
        }
    }

    public class Dialog_PokemonExpedition : Window
    {
        private class SquadCandidate
        {
            public Pawn pawn;
            public Building_PokemonPC sourcePc;
            public bool selected;
        }

        private readonly Building_ExpeditionBoard board;
        private int selectedRoute = 0;
        private Vector2 scroll = Vector2.zero;
        private List<SquadCandidate> candidates = new List<SquadCandidate>();

        public Dialog_PokemonExpedition(Building_ExpeditionBoard board)
        {
            this.board = board;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
            this.RefreshCandidates();
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(860f, 620f); }
        }

        private void RefreshCandidates()
        {
            this.candidates.Clear();
            if (this.board == null || this.board.Map == null) return;
            Map map = this.board.Map;

            // 1. 先列出 1200 格电脑箱里闲置的宝可梦（优先盘活电脑箱！）
            foreach (Building_PokemonPC pc in map.listerBuildings.AllBuildingsColonistOfClass<Building_PokemonPC>())
            {
                if (pc == null || pc.storedPawns == null) continue;
                for (int i = 0; i < pc.storedPawns.Count; i++)
                {
                    Pawn sp = pc.storedPawns[i];
                    if (sp != null && !sp.Dead)
                    {
                        SquadCandidate sc = new SquadCandidate();
                        sc.pawn = sp;
                        sc.sourcePc = pc;
                        this.candidates.Add(sc);
                    }
                }
            }

            // 2. 再列出地图上非昏迷倒地的己方宝可梦
            IReadOnlyList<Pawn> onMap = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < onMap.Count; i++)
            {
                Pawn mp = onMap[i];
                if (mp != null && !mp.Dead && !mp.Downed && mp.TryGetComp<CompPokemon>() != null)
                {
                    SquadCandidate sc = new SquadCandidate();
                    sc.pawn = mp;
                    sc.sourcePc = null;
                    this.candidates.Add(sc);
                }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "宝可梦远征派遣所（联动 1200 格电脑箱 & 地图闲置伙伴）");
            Text.Font = GameFont.Small;

            float y = inRect.y + 42f;
            if (this.board.IsExpeditionActive)
            {
                ExpeditionRouteInfo activeRoute = Building_ExpeditionBoard.Routes[Mathf.Clamp(this.board.activeRouteIndex, 0, Building_ExpeditionBoard.Routes.Length - 1)];
                int total = Math.Max(1, this.board.finishTick - this.board.startTick);
                int elapsed = Find.TickManager.TicksGame - this.board.startTick;
                float pct = Mathf.Clamp01(elapsed / (float)total);
                float remHrs = Math.Max(0f, (this.board.finishTick - Find.TickManager.TicksGame) / 2500f);

                Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 96f), new Color(0.12f, 0.16f, 0.22f, 0.92f));
                PKC_UI.Label(new Rect(inRect.x + 12f, y + 8f, inRect.width - 24f, 26f),
                    string.Format("当前远征路线：【{0}】 | 大成功概率：{1}% | 预计剩余：{2:F1} 小时",
                        activeRoute.label, Mathf.RoundToInt(this.board.jackpotChance * 100f), remHrs));
                Widgets.FillableBar(new Rect(inRect.x + 12f, y + 38f, inRect.width - 24f, 22f), pct);
                PKC_UI.Label(new Rect(inRect.x + 12f, y + 66f, inRect.width - 24f, 24f),
                    activeRoute.desc);

                y += 108f;
                PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 26f), string.Format("正在执行任务的远征小队（共 {0} 只）：", this.board.expeditionPawns.Count));
                y += 30f;
                for (int i = 0; i < this.board.expeditionPawns.Count; i++)
                {
                    Pawn p = this.board.expeditionPawns[i];
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    Rect r = new Rect(inRect.x, y + i * 36f, inRect.width, 32f);
                    Widgets.DrawBoxSolid(r, new Color(1f, 1f, 1f, 0.05f));
                    PokemonUIHelpers.PawnNameLink(new Rect(r.x + 10f, r.y + 5f, r.width - 20f, 24f), p,
                        string.Format("{0}{1}{2} Lv.{3}（{4}）",
                            (cp != null && cp.isAlpha) ? "◆霸主 " : "",
                            (cp != null && cp.isShiny) ? "★" : "",
                            p.LabelShortCap,
                            cp != null ? cp.EffectiveLevel : 1,
                            cp != null ? cp.Props.primaryType : ""),
                        GameFont.Small, null, null);
                }
                return;
            }

            // 1. 选择路线按钮区
            float tabW = (inRect.width - 16f) / 5f;
            for (int i = 0; i < Building_ExpeditionBoard.Routes.Length; i++)
            {
                int rIdx = i;
                ExpeditionRouteInfo rInfo = Building_ExpeditionBoard.Routes[i];
                string btnLbl = (this.selectedRoute == rIdx ? "▶ " : "") + rInfo.label;
                if (PKC_UI.ButtonText(new Rect(inRect.x + i * (tabW + 4f), y, tabW, 30f), btnLbl, true, true, true, null))
                {
                    this.selectedRoute = rIdx;
                }
            }
            y += 36f;

            ExpeditionRouteInfo curRoute = Building_ExpeditionBoard.Routes[this.selectedRoute];
            List<Pawn> chosenList = new List<Pawn>();
            List<Building_PokemonPC> chosenPcs = new List<Building_PokemonPC>();
            for (int i = 0; i < this.candidates.Count; i++)
            {
                if (this.candidates[i].selected)
                {
                    chosenList.Add(this.candidates[i].pawn);
                    chosenPcs.Add(this.candidates[i].sourcePc);
                }
            }
            int previewDur;
            float previewJp;
            int matchedCount;
            this.board.ComputePreviewMetrics(this.selectedRoute, chosenList, out previewDur, out previewJp, out matchedCount);

            Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 58f), new Color(0.14f, 0.16f, 0.14f, 0.9f));
            PKC_UI.Label(new Rect(inRect.x + 10f, y + 6f, inRect.width - 170f, 24f), curRoute.desc);
            PKC_UI.Label(new Rect(inRect.x + 10f, y + 31f, inRect.width - 170f, 24f),
                string.Format("推荐属性：{0} | 已选：{1}/6 只（属性契合 {2} 只）| 预计耗时：{3:F1} 小时 | 大成功：{4}%",
                    string.Join("/", curRoute.preferredTypes), chosenList.Count, matchedCount, previewDur / 2500f, Mathf.RoundToInt(previewJp * 100f)));

            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 150f, y + 10f, 140f, 38f), "出发远征!", true, true, chosenList.Count > 0, null))
            {
                if (this.board.LaunchExpedition(this.selectedRoute, chosenList, chosenPcs))
                {
                    this.Close(true);
                    return;
                }
            }
            y += 66f;

            PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 24f),
                "可选远征队员（优先显示【电脑箱内】闲置宝可梦；归来时自动放回电脑箱）：");
            y += 28f;

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 46f);
            float rowH = 38f;
            Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, this.candidates.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

            for (int i = 0; i < this.candidates.Count; i++)
            {
                SquadCandidate c = this.candidates[i];
                CompPokemon cp = c.pawn.TryGetComp<CompPokemon>();
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                string srcTag = c.sourcePc != null ? "[电脑箱]" : "[地图上]";
                bool typeMatch = false;
                if (cp != null)
                {
                    for (int ti = 0; ti < curRoute.preferredTypes.Length; ti++)
                    {
                        if (cp.HasType(curRoute.preferredTypes[ti])) { typeMatch = true; break; }
                    }
                }
                string info = string.Format("{0} {1}{2}{3} Lv.{4} | {5}{6} | {7}",
                    srcTag,
                    (cp != null && cp.isAlpha) ? "◆霸主 " : "",
                    (cp != null && cp.isShiny) ? "★" : "",
                    c.pawn.LabelShortCap,
                    cp != null ? cp.EffectiveLevel : 1,
                    cp != null ? cp.Props.primaryType : "",
                    (cp != null && !string.IsNullOrEmpty(cp.Props.secondaryType)) ? "/" + cp.Props.secondaryType : "",
                    typeMatch ? "[★属性契合!]" : (cp != null ? PokemonRimTraitHelper.FormatTraitsLine(cp.rimTraits) : ""));

                if (typeMatch)
                {
                    Color typeColor = new Color(0.65f, 1.0f, 0.72f);
                    PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 6f, r.width - 130f, 24f), c.pawn, info,
                        GameFont.Small, null, typeColor);
                }
                else
                {
                    PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 6f, r.width - 130f, 24f), c.pawn, info,
                        GameFont.Small, null, null);
                }

                bool chk = c.selected;
                GameFont oldCheckboxFont = Text.Font;
                Text.Font = GameFont.Tiny;
                Widgets.CheckboxLabeled(new Rect(r.xMax - 110f, r.y + 4f, 102f, 26f), PKC_L10n.Display(chk ? "已入选" : "勾选出征"), ref chk, false, null, null, false, false);
                Text.Font = oldCheckboxFont;
                if (chk != c.selected)
                {
                    if (!chk || chosenList.Count < 6)
                    {
                        c.selected = chk;
                    }
                    else
                    {
                        PKC_UI.Message("每次远征最多派遣 6 只宝可梦。", MessageTypeDefOf.RejectInput, false);
                    }
                }
            }
            Widgets.EndScrollView();
        }
    }
}
