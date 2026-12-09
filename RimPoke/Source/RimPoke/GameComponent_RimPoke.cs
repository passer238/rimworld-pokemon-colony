using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimPoke
{
    public class GameComponent_RimPoke : GameComponent
    {
        public static readonly int[] PokedexMilestones = new int[] { 10, 30, 60, 100, 200, 350, 500, 750, 1025 };

        public List<string> clearedLeagueStages = new List<string>();
        public bool shinyCharmActive = false;

        public PokemonEcologyState ecology = new PokemonEcologyState();
        public List<string> seenSpecies = new List<string>();
        public List<string> caughtSpecies = new List<string>();
        public List<string> shinyCaughtSpecies = new List<string>();
        public List<int> claimedMilestones = new List<int>();

        public string activeStageId = string.Empty;
        public string activeStageTitle = string.Empty;
        public bool activeStageIsLeague = false;
        public int activeMapId = -1;
        public List<int> activeChallengerIds = new List<int>();
        // 旧版 6 人主力队字段：只用于旧存档迁移，实际编队数据见 squads。
        public List<int> squadPawnIds = new List<int>();
        // 多编队模型：可创建多个编队，同一只宝可梦可加入多个编队。
        public List<PokemonSquad> squads = new List<PokemonSquad>();

        public bool hasAvailableCommission = false;
        public int commissionKind = 0;
        public string commissionTitle = "";
        public string commissionDesc = "";
        public string commissionTargetDefName = "";
        public int commissionTargetCount = 0;
        public bool commissionAccepted = false;
        public int commissionTargetMapId = -1;
        public List<int> commissionEnemyIds = new List<int>();
        public int commissionRescuePawnId = -1;
        public int repelUntilTick = 0;
        public int sandwichSparklingUntilTick = 0;
        public int sandwichCatchingUntilTick = 0;
        public int sandwichExpUntilTick = 0;
        public int sandwichItemDropUntilTick = 0;

        public int battleTowerFloor = 1;
        public int battleTowerBestCleared = 0;
        public bool activeStageIsTower = false;
        public int nextSeasonMigrationTick = 0;
        public int nextFlyAirdropTick = 0;
        public int nextTeleportRecallTick = 0;
        public int nextLeagueReinforceTick = 0;

        // v5.5.0 无损合体副体存储表（使用 WorldPawns + Reference 保存，避免嵌套 ThingOwner）
        public List<int> fusedHostIds = new List<int>();
        public List<Pawn> fusedPartners = new List<Pawn>();

        public bool IsSparklingSandwichActive
        {
            get { return Find.TickManager != null && Find.TickManager.TicksGame < this.sandwichSparklingUntilTick; }
        }

        public bool IsCatchingSandwichActive
        {
            get { return Find.TickManager != null && Find.TickManager.TicksGame < this.sandwichCatchingUntilTick; }
        }

        public bool IsExpSandwichActive
        {
            get { return Find.TickManager != null && Find.TickManager.TicksGame < this.sandwichExpUntilTick; }
        }

        public bool IsItemDropSandwichActive
        {
            get { return Find.TickManager != null && Find.TickManager.TicksGame < this.sandwichItemDropUntilTick; }
        }

        public GameComponent_RimPoke()
        {
            ResetRuntimeState();
        }

        public GameComponent_RimPoke(Game game)
        {
            ResetRuntimeState();
        }

        private static void ResetRuntimeState()
        {
            RimPokeMechanics.ResetRuntimeState();
            PokemonNatureLifeHelper.ResetRuntimeState();
            PokemonSquadSynergyHelper.ResetRuntimeState();
        }

        public static GameComponent_RimPoke Instance
        {
            get
            {
                return Current.Game != null ? Current.Game.GetComponent<GameComponent_RimPoke>() : null;
            }
        }

        public bool IsStageCleared(string stageId)
        {
            return !string.IsNullOrEmpty(stageId) && this.clearedLeagueStages != null && this.clearedLeagueStages.Contains(stageId);
        }

        public void RegisterSeen(string defName)
        {
            if (string.IsNullOrEmpty(defName)) return;
            if (this.seenSpecies == null) this.seenSpecies = new List<string>();
            if (!this.seenSpecies.Contains(defName))
            {
                this.seenSpecies.Add(defName);
            }
        }

        public void RegisterCaught(string defName, bool isShiny)
        {
            if (string.IsNullOrEmpty(defName)) return;
            this.RegisterSeen(defName);
            if (this.caughtSpecies == null) this.caughtSpecies = new List<string>();
            if (!this.caughtSpecies.Contains(defName))
            {
                this.caughtSpecies.Add(defName);
            }
            if (isShiny)
            {
                if (this.shinyCaughtSpecies == null) this.shinyCaughtSpecies = new List<string>();
                if (!this.shinyCaughtSpecies.Contains(defName))
                {
                    this.shinyCaughtSpecies.Add(defName);
                }
            }
        }

        public bool IsSeen(string defName)
        {
            return this.seenSpecies != null && this.seenSpecies.Contains(defName);
        }

        public bool IsCaught(string defName)
        {
            return this.caughtSpecies != null && this.caughtSpecies.Contains(defName);
        }

        public bool IsShinyCaught(string defName)
        {
            return this.shinyCaughtSpecies != null && this.shinyCaughtSpecies.Contains(defName);
        }

        public bool IsMilestoneClaimed(int threshold)
        {
            return this.claimedMilestones != null && this.claimedMilestones.Contains(threshold);
        }

        public bool TryClaimMilestone(int threshold)
        {
            if (this.caughtSpecies == null || this.caughtSpecies.Count < threshold) return false;
            if (this.IsMilestoneClaimed(threshold)) return false;
            Map map = Find.CurrentMap ?? Find.AnyPlayerHomeMap;
            if (map == null) return false;

            if (this.claimedMilestones == null) this.claimedMilestones = new List<int>();
            this.claimedMilestones.Add(threshold);

            List<Thing> rewards = new List<Thing>();
            if (PokemonDefOf.PKC_RareCandy != null)
            {
                Thing rc = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                rc.stackCount = threshold >= 200 ? 5 : 2;
                rewards.Add(rc);
            }
            if (PokemonDefOf.PKC_UltraBall != null)
            {
                Thing ub = ThingMaker.MakeThing(PokemonDefOf.PKC_UltraBall, null);
                ub.stackCount = threshold >= 100 ? 6 : 3;
                rewards.Add(ub);
            }
            if (PokemonDefOf.PKC_Nugget != null)
            {
                Thing ng = ThingMaker.MakeThing(PokemonDefOf.PKC_Nugget, null);
                ng.stackCount = threshold >= 350 ? 3 : 1;
                rewards.Add(ng);
            }
            if (threshold >= 200 && PokemonDefOf.PKC_MasterBall != null)
            {
                Thing mb = ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null);
                mb.stackCount = threshold >= 500 ? 2 : 1;
                rewards.Add(mb);
            }
            if (threshold >= 350 && PokemonDefOf.PKC_ShinyCharm != null && !this.shinyCharmActive)
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_ShinyCharm, null));
            }
            Thing mv = DefDatabase<ThingDef>.GetNamed("PKC_MoveTM", false) != null
                ? ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("PKC_MoveTM", false), null)
                : null;
            if (mv != null) rewards.Add(mv);

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropSpot, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display(string.Format("图鉴里程碑达成：{0} 种！", threshold)),
                PKC_L10n.Display(string.Format("大木博士庆贺你的图鉴已登录 {0} 种宝可梦（当前共收服 {1} 种）！联盟已向营地空投了图鉴成就大礼包！",
                    threshold, this.caughtSpecies.Count)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
            return true;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref this.ecology, "pkcEcologyStateV1");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.ecology == null) this.ecology = new PokemonEcologyState();
            Scribe_Collections.Look<string>(ref this.clearedLeagueStages, "pkcClearedStages", LookMode.Value);
            Scribe_Values.Look<bool>(ref this.shinyCharmActive, "pkcShinyCharmActive", false, false);
            Scribe_Collections.Look<string>(ref this.seenSpecies, "pkcSeenSpecies", LookMode.Value);
            Scribe_Collections.Look<string>(ref this.caughtSpecies, "pkcCaughtSpecies", LookMode.Value);
            Scribe_Collections.Look<string>(ref this.shinyCaughtSpecies, "pkcShinyCaughtSpecies", LookMode.Value);
            Scribe_Collections.Look<int>(ref this.claimedMilestones, "pkcClaimedMilestones", LookMode.Value);

            Scribe_Values.Look<string>(ref this.activeStageId, "pkcActiveStageId", string.Empty, false);
            Scribe_Values.Look<string>(ref this.activeStageTitle, "pkcActiveStageTitle", string.Empty, false);
            Scribe_Values.Look<bool>(ref this.activeStageIsLeague, "pkcActiveStageIsLeague", false, false);
            Scribe_Values.Look<int>(ref this.activeMapId, "pkcActiveMapId", -1, false);
            Scribe_Collections.Look<int>(ref this.activeChallengerIds, "pkcActiveLeagueIds", LookMode.Value);
            Scribe_Collections.Look<int>(ref this.squadPawnIds, "pkcSquadIds", LookMode.Value);
            Scribe_Collections.Look<PokemonSquad>(ref this.squads, "pkcSquads", LookMode.Deep);

            Scribe_Values.Look<bool>(ref this.hasAvailableCommission, "pkcComHas", false, false);
            Scribe_Values.Look<int>(ref this.commissionKind, "pkcComKind", 0, false);
            Scribe_Values.Look<string>(ref this.commissionTitle, "pkcComTitle", "", false);
            Scribe_Values.Look<string>(ref this.commissionDesc, "pkcComDesc", "", false);
            Scribe_Values.Look<string>(ref this.commissionTargetDefName, "pkcComTargetDef", "", false);
            Scribe_Values.Look<int>(ref this.commissionTargetCount, "pkcComTargetCnt", 0, false);
            Scribe_Values.Look<bool>(ref this.commissionAccepted, "pkcComAccepted", false, false);
            Scribe_Values.Look<int>(ref this.commissionTargetMapId, "pkcComMapId", -1, false);
            Scribe_Collections.Look<int>(ref this.commissionEnemyIds, "pkcComEnemies", LookMode.Value);
            Scribe_Values.Look<int>(ref this.commissionRescuePawnId, "pkcComRescueId", -1, false);
            Scribe_Values.Look<int>(ref this.repelUntilTick, "pkcRepelUntilTick", 0, false);
            Scribe_Values.Look<int>(ref this.sandwichSparklingUntilTick, "pkcSandSparkTick", 0, false);
            Scribe_Values.Look<int>(ref this.sandwichCatchingUntilTick, "pkcSandCatchTick", 0, false);
            Scribe_Values.Look<int>(ref this.sandwichExpUntilTick, "pkcSandExpTick", 0, false);
            Scribe_Values.Look<int>(ref this.sandwichItemDropUntilTick, "pkcSandDropTick", 0, false);

            Scribe_Values.Look<int>(ref this.battleTowerFloor, "pkcTowerFloor", 1, false);
            Scribe_Values.Look<int>(ref this.battleTowerBestCleared, "pkcTowerBest", 0, false);
            Scribe_Values.Look<bool>(ref this.activeStageIsTower, "pkcActiveIsTower", false, false);
            Scribe_Values.Look<int>(ref this.nextSeasonMigrationTick, "pkcNextSeasonMigTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextFlyAirdropTick, "pkcNextFlyDropTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextTeleportRecallTick, "pkcNextTpRecallTick", 0, false);
            Scribe_Values.Look<int>(ref this.nextLeagueReinforceTick, "pkcLeagueReinfTick", 0, false);
            Scribe_Collections.Look<int>(ref this.fusedHostIds, "pkcFusedHostIds", LookMode.Value);
            Scribe_Collections.Look<Pawn>(ref this.fusedPartners, "pkcFusedPartners", LookMode.Reference);

            if (this.clearedLeagueStages == null) this.clearedLeagueStages = new List<string>();
            if (this.seenSpecies == null) this.seenSpecies = new List<string>();
            if (this.caughtSpecies == null) this.caughtSpecies = new List<string>();
            if (this.shinyCaughtSpecies == null) this.shinyCaughtSpecies = new List<string>();
            if (this.claimedMilestones == null) this.claimedMilestones = new List<int>();
            if (this.activeChallengerIds == null) this.activeChallengerIds = new List<int>();
            if (this.squadPawnIds == null) this.squadPawnIds = new List<int>();
            if (this.squads == null) this.squads = new List<PokemonSquad>();
            if (this.commissionEnemyIds == null) this.commissionEnemyIds = new List<int>();
            if (this.fusedHostIds == null) this.fusedHostIds = new List<int>();
            if (this.fusedPartners == null) this.fusedPartners = new List<Pawn>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                while (this.fusedPartners.Count < this.fusedHostIds.Count) this.fusedPartners.Add(null);
                while (this.fusedHostIds.Count < this.fusedPartners.Count) this.fusedHostIds.Add(-1);
                // 旧存档的图鉴/收服列表是字符串，需和 defName 别名一起归一化。
                PokemonBackCompat.NormalizeLegacyDefNames(this.seenSpecies);
                PokemonBackCompat.NormalizeLegacyDefNames(this.caughtSpecies);
                PokemonBackCompat.NormalizeLegacyDefNames(this.shinyCaughtSpecies);
                // 旧存档只有 pkcSquadIds（6 人主力队），迁移为第 1 编队。
                if (this.squads.Count == 0 && this.squadPawnIds.Count > 0)
                {
                    PokemonSquad migrated = new PokemonSquad("第 1 编队");
                    for (int i = 0; i < this.squadPawnIds.Count; i++)
                    {
                        migrated.Add(this.squadPawnIds[i]);
                    }
                    this.squads.Add(migrated);
                }
                this.squadPawnIds.Clear();
                this.EnsureSquads();
            }
        }

        private void EnsureSquads()
        {
            if (this.squads == null) this.squads = new List<PokemonSquad>();
            for (int i = this.squads.Count - 1; i >= 0; i--)
            {
                if (this.squads[i] == null) this.squads.RemoveAt(i);
                else this.squads[i].EnsureMembers();
            }
            if (this.squads.Count == 0) this.squads.Add(new PokemonSquad(this.NextSquadName()));
        }

        public string NextSquadName()
        {
            int n = 1;
            while (true)
            {
                string candidate = string.Format("第 {0} 编队", n);
                bool used = false;
                if (this.squads != null)
                {
                    for (int i = 0; i < this.squads.Count; i++)
                    {
                        if (this.squads[i] != null && this.squads[i].name == candidate)
                        {
                            used = true;
                            break;
                        }
                    }
                }
                if (!used) return candidate;
                n++;
            }
        }

        public PokemonSquad GetOrCreateDefaultSquad()
        {
            this.EnsureSquads();
            return this.squads[0];
        }

        public PokemonSquad CreateSquad(string name)
        {
            this.EnsureSquads();
            PokemonSquad squad = new PokemonSquad(string.IsNullOrEmpty(name) ? this.NextSquadName() : name);
            this.squads.Add(squad);
            PokemonSquadSynergyHelper.ResetRuntimeState();
            return squad;
        }

        public bool DeleteSquad(PokemonSquad squad)
        {
            this.EnsureSquads();
            if (squad == null || this.squads.Count <= 1) return false;
            this.squads.Remove(squad);
            this.EnsureSquads();
            PokemonSquadSynergyHelper.ResetRuntimeState();
            return true;
        }

        public PokemonSquad GetSquadOf(int pawnId)
        {
            if (this.squads == null) return null;
            for (int i = 0; i < this.squads.Count; i++)
            {
                if (this.squads[i] != null && this.squads[i].Contains(pawnId)) return this.squads[i];
            }
            return null;
        }

        public bool HasFusedPartner(int hostPawnId)
        {
            if (this.fusedHostIds == null || this.fusedPartners == null) return false;
            int idx = this.fusedHostIds.IndexOf(hostPawnId);
            return idx >= 0 && idx < this.fusedPartners.Count && this.fusedPartners[idx] != null;
        }

        public Pawn PeekFusedPartner(int hostPawnId)
        {
            if (this.fusedHostIds == null || this.fusedPartners == null) return null;
            int idx = this.fusedHostIds.IndexOf(hostPawnId);
            if (idx >= 0 && idx < this.fusedPartners.Count) return this.fusedPartners[idx];
            return null;
        }

        public void RegisterFusedPartner(int hostPawnId, Pawn partner)
        {
            if (partner == null) return;
            if (this.fusedHostIds == null) this.fusedHostIds = new List<int>();
            if (this.fusedPartners == null) this.fusedPartners = new List<Pawn>();
            int idx = this.fusedHostIds.IndexOf(hostPawnId);
            if (idx >= 0 && idx < this.fusedPartners.Count)
            {
                this.fusedPartners[idx] = partner;
            }
            else
            {
                this.fusedHostIds.Add(hostPawnId);
                this.fusedPartners.Add(partner);
            }
        }

        public Pawn PopFusedPartner(int hostPawnId)
        {
            if (this.fusedHostIds == null || this.fusedPartners == null) return null;
            int idx = this.fusedHostIds.IndexOf(hostPawnId);
            if (idx < 0 || idx >= this.fusedPartners.Count) return null;
            Pawn pt = this.fusedPartners[idx];
            this.fusedHostIds.RemoveAt(idx);
            this.fusedPartners.RemoveAt(idx);
            return pt;
        }

        public override void GameComponentUpdate()
        {
            base.GameComponentUpdate();
            PokemonAnimAtlasCache.FlushPendingOnMainThread(2);
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            int ticks = Find.TickManager.TicksGame;

            if (ticks % 300 == 0)
            {
                // DefDatabase 热重载/开发者模式重载后的自愈：旧 defName 别名可能丢失。
                // HED-SYS 的 flat hit/dodge 补丁默认关闭（原版 postProcessCurve 行为，BY_DESIGN）。
                PokemonBackCompat.EnsureAliases();
                PokemonHediffStatPatcher.EnsurePatched();
            }

            if (ticks % 250 == 0)
            {
                this.TickPokemonFieldStatuses();
                this.TickCaravanPokemonBonuses();
            }
            if (ticks % 500 == 0 && ticks < this.repelUntilTick)
            {
                this.TickRepelWildPokemon();
            }
            if (ticks % 500 == 0)
            {
                PokemonSurveyService.Tick();
                PokemonWorldHabitatService.Tick();
                SpecialEncounterRegistry.Tick();
            }
            if (ticks % 2500 == 0)
            {
                foreach (Map activeMap in Find.Maps) PokemonEcologyDirector.TickVisitors(activeMap);
            }
            if (ticks % 180 == 0)
            {
                this.UpdateCommissionProgress();
            }
            if (ticks % 2500 == 0 && RimPokeMod.Settings.enableNatureAndSeasonLife)
            {
                if (this.nextSeasonMigrationTick <= 0)
                {
                    this.nextSeasonMigrationTick = ticks + 60000;
                }
                else if (ticks >= this.nextSeasonMigrationTick)
                {
                    this.nextSeasonMigrationTick = ticks + Rand.RangeInclusive(150000, 210000);
                    Map home = Find.AnyPlayerHomeMap;
                    if (home != null) PokemonWildEcologyHelper.RunSeasonalMigration(home);
                }
            }

            if (string.IsNullOrEmpty(this.activeStageId) || this.activeChallengerIds.Count == 0)
            {
                return;
            }
            if (ticks % 180 != 0)
            {
                return;
            }

            Map map = null;
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].uniqueID == this.activeMapId)
                {
                    map = maps[i];
                    break;
                }
            }
            if (map == null)
            {
                return;
            }

            bool anyRemaining = false;
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                // 被精灵球收服的挑战者会转为玩家阵营，应视同已被击退，避免地区道馆/对战塔永久卡住。
                if (p != null && !p.Dead && !p.Downed && p.Faction != Faction.OfPlayer
                    && this.activeChallengerIds.Contains(p.thingIDNumber))
                {
                    anyRemaining = true;
                    break;
                }
            }

            if (!anyRemaining)
            {
                if (this.activeStageIsTower)
                {
                    this.CompleteBattleTowerFloor(map);
                }
                else
                {
                    this.CompleteLeagueChallenge(map);
                }
            }
        }

        private void TickRepelWildPokemon()
        {
            List<Map> maps = Find.Maps;
            for (int mi = 0; mi < maps.Count; mi++)
            {
                Map map = maps[mi];
                if (map == null || !map.IsPlayerHome || map.mapPawns == null) continue;
                IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
                for (int pi = 0; pi < allPawns.Count; pi++)
                {
                    Pawn p = allPawns[pi];
                    if (p == null || !p.Spawned || p.Dead || p.Downed || p.Faction != null) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp == null || cp.isAlpha || cp.EffectiveLevel > 25) continue;

                    bool nearHome = map.areaManager != null && map.areaManager.Home != null && map.areaManager.Home[p.Position];
                    if (!nearHome && colonists != null)
                    {
                        for (int ci = 0; ci < colonists.Count; ci++)
                        {
                            Pawn col = colonists[ci];
                            if (col != null && !col.Dead && col.Position.DistanceToSquared(p.Position) <= 784f)
                            {
                                nearHome = true;
                                break;
                            }
                        }
                    }
                    if (!nearHome) continue;

                    if (p.InMentalState && p.mindState != null && p.mindState.mentalStateHandler != null)
                    {
                        p.mindState.mentalStateHandler.Reset();
                    }
                    if (p.jobs != null && (p.CurJob == null || p.CurJob.def != JobDefOf.Goto))
                    {
                        IntVec3 edgeSpot = IntVec3.Invalid;
                        for (int tries = 0; tries < 5; tries++)
                        {
                            IntVec3 cand = CellFinder.RandomEdgeCell(map);
                            if (cand.InBounds(map) && cand.Standable(map) && p.CanReach(cand, PathEndMode.OnCell, Danger.Some, false, false, TraverseMode.ByPawn))
                            {
                                edgeSpot = cand;
                                break;
                            }
                        }
                        if (edgeSpot.IsValid)
                        {
                            p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, edgeSpot), JobTag.Misc, false);
                        }
                    }
                }
            }
        }

        private void TickPokemonFieldStatuses()
        {
            if (PokemonDefOf.PKC_LeechSeeded == null && PokemonDefOf.PKC_PerishCurse == null)
            {
                return;
            }
            List<Map> maps = Find.Maps;
            for (int mi = 0; mi < maps.Count; mi++)
            {
                Map m = maps[mi];
                if (m == null || m.mapPawns == null) continue;
                List<Pawn> allPawns = new List<Pawn>(m.mapPawns.AllPawnsSpawned);
                for (int pi = 0; pi < allPawns.Count; pi++)
                {
                    Pawn p = allPawns[pi];
                    if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) continue;
                    if (PokemonDefOf.PKC_LeechSeeded != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LeechSeeded) != null)
                    {
                        DamageInfo leechDmg = new DamageInfo(DamageDefOf.Blunt, 3.2f, 0f, -1f, null, null, null, DamageInfo.SourceCategory.ThingOrUnknown, p, false, false, QualityCategory.Normal, false, false);
                        p.TakeDamage(leechDmg);
                        // 吸取生命反哺附近敌对阵营（玩家宝可梦）
                        IReadOnlyList<Pawn> playerPawns = m.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                        Pawn receiver = null;
                        float bestDistSq = 18f * 18f;
                        for (int ai = 0; ai < playerPawns.Count; ai++)
                        {
                            Pawn ally = playerPawns[ai];
                            if (ally == null || ally.Dead || !GenHostility.HostileTo(ally, p)) continue;
                            float dSq = (ally.Position - p.Position).LengthHorizontalSquared;
                            if (dSq < bestDistSq && ally.health != null && ally.health.summaryHealth != null && ally.health.summaryHealth.SummaryHealthPercent < 0.99f)
                            {
                                bestDistSq = dSq;
                                receiver = ally;
                            }
                        }
                        if (receiver != null)
                        {
                            Projectile_PokemonMove.HealPawnWoundsStatic(receiver, 3.5f);
                        }
                    }
                    if (!p.Dead && PokemonDefOf.PKC_PerishCurse != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PerishCurse) != null)
                    {
                        DamageInfo curseDmg = new DamageInfo(DamageDefOf.Psychic, 3.8f, 0.2f, -1f, null, null, null, DamageInfo.SourceCategory.ThingOrUnknown, p, false, false, QualityCategory.Normal, false, false);
                        p.TakeDamage(curseDmg);
                    }
                    if (!p.Dead && PokemonDefOf.PKC_BadlyPoisoned != null)
                    {
                        Hediff bp = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned);
                        if (bp != null)
                        {
                            bp.Severity = Mathf.Min(1.0f, bp.Severity + 0.12f);
                            float psnDmg = 2.5f + bp.Severity * 7.5f;
                            DamageInfo psnInfo = new DamageInfo(DamageDefOf.Blunt, psnDmg, 0.2f, -1f, null, null, null, DamageInfo.SourceCategory.ThingOrUnknown, p, false, false, QualityCategory.Normal, false, false);
                            p.TakeDamage(psnInfo);
                        }
                    }
                }
            }
        }

        private void TickCaravanPokemonBonuses()
        {
            World world = Find.World;
            if (world == null || world.tileTemperatures == null)
            {
                return;
            }
            WorldObjectsHolder worldObjects = world.worldObjects;
            if (worldObjects == null) return;
            List<Caravan> caravans = worldObjects.Caravans;
            for (int ci = 0; ci < caravans.Count; ci++)
            {
                Caravan car = caravans[ci];
                if (car == null || !car.IsPlayerControlled) continue;
                List<Pawn> members = car.PawnsListForReading;
                if (members == null || members.Count == 0) continue;

                bool hasTailwindHelper = false;
                bool hasFire = false;
                bool hasIce = false;
                bool hasSupplyHelper = false;

                for (int pi = 0; pi < members.Count; pi++)
                {
                    Pawn p = members[pi];
                    if (p == null || p.Dead || p.Downed) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp == null) continue;
                    string spkCar = cp.Props != null ? (cp.Props.speciesKey ?? "") : "";
                    if (cp.HasType("飞行") || p.GetStatValue(StatDefOf.MoveSpeed, true, -1) >= 5.2f || p.RaceProps.packAnimal
                        || spkCar == "koraidon" || spkCar == "miraidon")
                    {
                        hasTailwindHelper = true;
                    }
                    if (spkCar == "koraidon")
                    {
                        cp.activeSpecialForm = "koraidon_ride";
                        hasFire = true;
                    }
                    else if (spkCar == "miraidon")
                    {
                        cp.activeSpecialForm = "miraidon_ride";
                        hasIce = true;
                    }
                    if (cp.HasType("火")) hasFire = true;
                    if (cp.HasType("冰")) hasIce = true;
                    if (cp.HasType("草") || cp.HasType("水")) hasSupplyHelper = true;
                }

                if (!hasTailwindHelper && !hasFire && !hasIce && !hasSupplyHelper) continue;
                float outTemp = world.tileTemperatures.GetOutdoorTemp(car.Tile);
                bool needTempComfort = (outTemp < 5f && hasFire) || (outTemp > 32f && hasIce);

                for (int pi = 0; pi < members.Count; pi++)
                {
                    Pawn p = members[pi];
                    if (p == null || p.Dead) continue;

                    if (hasTailwindHelper && PokemonDefOf.PKC_CaravanTailwind != null && p.health != null && p.health.hediffSet != null)
                    {
                        Hediff oldTw = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_CaravanTailwind);
                        if (oldTw != null) p.health.RemoveHediff(oldTw);
                        p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_CaravanTailwind, p, null), null, null, null);
                    }
                    if (needTempComfort && p.health != null && p.health.hediffSet != null)
                    {
                        if (PokemonDefOf.PKC_CaravanComfort != null)
                        {
                            Hediff oldTc = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_CaravanComfort);
                            if (oldTc != null) p.health.RemoveHediff(oldTc);
                            p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_CaravanComfort, p, null), null, null, null);
                        }
                        Hediff hypo = p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Hypothermia);
                        if (hypo != null) hypo.Severity = Mathf.Max(0.01f, hypo.Severity - 0.08f);
                        Hediff heat = p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Heatstroke);
                        if (heat != null) heat.Severity = Mathf.Max(0.01f, heat.Severity - 0.08f);
                    }
                    if (hasSupplyHelper && p.needs != null && p.needs.food != null && p.needs.food.CurLevelPercentage < 0.70f)
                    {
                        p.needs.food.CurLevel = Mathf.Min(p.needs.food.MaxLevel, p.needs.food.CurLevel + 0.012f);
                    }
                }
            }
        }

        public bool IsInSquad(int pawnId)
        {
            return this.GetSquadOf(pawnId) != null;
        }

        public bool IsInSquad(int pawnId, PokemonSquad squad)
        {
            return squad != null && squad.Contains(pawnId);
        }

        // 编入指定编队；同一只宝可梦可以同时加入多个编队。
        public void AddToSquad(int pawnId, PokemonSquad squad)
        {
            this.EnsureSquads();
            if (squad == null) squad = this.squads[0];
            squad.Add(pawnId);
            PokemonSquadSynergyHelper.ResetRuntimeState();
        }

        // 兼容旧调用：默认编入第 1 编队。
        public void AddToSquad(int pawnId)
        {
            this.AddToSquad(pawnId, this.GetOrCreateDefaultSquad());
        }

        public void RemoveFromSquad(int pawnId, PokemonSquad squad)
        {
            if (squad == null) return;
            squad.Remove(pawnId);
            PokemonSquadSynergyHelper.ResetRuntimeState();
        }

        public void RemoveFromSquad(int pawnId)
        {
            if (this.squads == null) return;
            for (int i = 0; i < this.squads.Count; i++)
            {
                if (this.squads[i] != null) this.squads[i].Remove(pawnId);
            }
            PokemonSquadSynergyHelper.ResetRuntimeState();
        }

        public void ReplacePawnInSquads(int oldPawnId, int newPawnId)
        {
            if (this.squads == null) return;
            for (int i = 0; i < this.squads.Count; i++)
            {
                if (this.squads[i] != null) this.squads[i].ReplacePawnId(oldPawnId, newPawnId);
            }
            PokemonSquadSynergyHelper.ResetRuntimeState();
        }

        public Faction GetLeagueFaction()
        {
            if (Find.FactionManager == null || PokemonDefOf.PKC_Faction_League == null) return null;
            return Find.FactionManager.FirstFactionOfDef(PokemonDefOf.PKC_Faction_League);
        }

        public Faction GetRocketFaction()
        {
            if (Find.FactionManager == null || PokemonDefOf.PKC_Faction_Rocket == null) return null;
            return Find.FactionManager.FirstFactionOfDef(PokemonDefOf.PKC_Faction_Rocket);
        }

        public void GenerateRandomCommission(Map map)
        {
            if (this.commissionAccepted)
            {
                PKC_UI.Message("当前已有正在进行中的联盟委托，无法覆盖刷新。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            this.hasAvailableCommission = true;
            this.commissionAccepted = false;
            this.commissionEnemyIds.Clear();
            this.commissionRescuePawnId = -1;
            this.commissionTargetMapId = map != null ? map.uniqueID : -1;

            int roll = Rand.Range(0, 3);
            this.commissionKind = roll;
            if (roll == 0)
            {
                List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(2, 3, false);
                PawnKindDef picked = pool.Count > 0 ? pool[Rand.Range(0, pool.Count)] : DefDatabase<PawnKindDef>.GetNamed("PKC_Arcanine", false);
                this.commissionTargetDefName = picked != null ? picked.defName : "PKC_Pikachu";
                this.commissionTargetCount = 1;
                string spLabel = picked != null ? picked.label : "稀有宝可梦";
                this.commissionTitle = string.Format("营救受困的★闪光/稀有【{0}】", spLabel);
                this.commissionDesc = string.Format("护林员侦测到火箭偷猎团在你的领地边缘押解了一只稀有的【{0}】。接取委托后盗猎守卫将进入地图，击败所有守卫并护卫目标存活即可将它收编！", spLabel);
            }
            else if (roll == 1)
            {
                this.commissionTargetDefName = "";
                this.commissionTargetCount = 5;
                this.commissionTitle = "悬赏清剿：火箭偷猎先遣分队";
                this.commissionDesc = "一伙装备精良的火箭偷猎同盟成员与凶恶宝可梦在近海登陆集结。接取委托并全歼敌军后，宝可梦联盟将立刻空投王冠与大师球/太晶珠赏金！";
            }
            else
            {
                string[] itemDefs = new string[] { "PKC_OranBerry", "PKC_SitrusBerry", "Steel", "MedicineHerbal", "Gold" };
                int[] counts = new int[] { 20, 12, 50, 14, 10 };
                int idx = Rand.Range(0, itemDefs.Length);
                this.commissionTargetDefName = itemDefs[idx];
                this.commissionTargetCount = counts[idx];
                ThingDef td = DefDatabase<ThingDef>.GetNamed(this.commissionTargetDefName, false);
                string iLbl = td != null ? td.label : this.commissionTargetDefName;
                this.commissionTitle = string.Format("联盟生态采样订单：{0} ×{1}", iLbl, this.commissionTargetCount);
                this.commissionDesc = string.Format("大木博士研究室与联盟护林站急需一批【{0} ×{1}】用于地区生态培育研究。在营地集齐后打开本面板一键交付即可立得高额回礼！",
                    iLbl, this.commissionTargetCount);
            }
        }

        public bool TryAcceptCommission(Map map)
        {
            if (!this.hasAvailableCommission || this.commissionAccepted || map == null) return false;
            if (this.commissionKind == 2)
            {
                this.commissionAccepted = true;
                this.commissionTargetMapId = map.uniqueID;
                PKC_UI.Message("已接取生态采样订单！筹齐物资后点击交付即可领奖。", MessageTypeDefOf.PositiveEvent, false);
                return true;
            }

            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Hostile, false, null))
            {
                PKC_UI.Message("找不到安全的地图边缘入口以开展委托行动。", MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Faction hostileFac = this.GetRocketFaction() ?? Faction.OfAncientsHostile ?? Faction.OfPirates;
            if (hostileFac == null) return false;

            this.commissionEnemyIds.Clear();
            this.commissionRescuePawnId = -1;
            List<Pawn> raiders = new List<Pawn>();
            int grunts = this.commissionKind == 0 ? 2 : 3;
            string[] pokes = new string[] { "PKC_Golbat", "PKC_Houndoom", "PKC_Arbok", "PKC_Weavile", "PKC_Garbodor" };

            for (int i = 0; i < grunts; i++)
            {
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
                PawnGenerationRequest hReq = new PawnGenerationRequest(
                    i == 0 ? PawnKindDefOf.AncientSoldier_Leader : PawnKindDefOf.AncientSoldier,
                    hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, true, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn guard = PawnGenerator.GeneratePawn(hReq);
                if (guard != null)
                {
                    guard.Name = new NameSingle(i == 0 ? "火箭队盗猎队长" : "火箭队盗猎手下", false);
                    GenSpawn.Spawn(guard, loc, map, WipeMode.Vanish);
                    raiders.Add(guard);
                    this.commissionEnemyIds.Add(guard.thingIDNumber);
                }
            }

            int pNum = this.commissionKind == 0 ? 2 : 3;
            for (int i = 0; i < pNum; i++)
            {
                PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(pokes[Rand.Range(0, pokes.Length)], false);
                if (pk == null) continue;
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
                PawnGenerationRequest pReq = new PawnGenerationRequest(
                    pk, hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn rp = PawnGenerator.GeneratePawn(pReq);
                if (rp != null)
                {
                    GenSpawn.Spawn(rp, loc, map, WipeMode.Vanish);
                    CompPokemon rcp = rp.TryGetComp<CompPokemon>();
                    if (rcp != null)
                    {
                        rcp.level = 26;
                        rcp.SyncLevelGrowthHediff(rp);
                        rcp.SyncLearnedAbilities(rp, false);
                    }
                    raiders.Add(rp);
                    this.commissionEnemyIds.Add(rp.thingIDNumber);
                }
            }

            if (raiders.Count == 0) return false;
            LordMaker.MakeNewLord(hostileFac, new LordJob_AssaultColony(hostileFac, false, true, false, true, true, false, false), map, raiders);

            Pawn rescueTarget = null;
            if (this.commissionKind == 0)
            {
                PawnKindDef rk = DefDatabase<PawnKindDef>.GetNamed(this.commissionTargetDefName, false) ?? DefDatabase<PawnKindDef>.GetNamed("PKC_Arcanine", false);
                if (rk != null)
                {
                    IntVec3 rLoc = CellFinder.RandomClosewalkCellNear(entryCell, map, 6, null);
                    PawnGenerationRequest rkReq = new PawnGenerationRequest(
                        rk, Faction.OfAncients, PawnGenerationContext.NonPlayer, map.Tile,
                        false, false, false, false, false, 0f, false, true, false, true, false,
                        false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                        null, null, null, null, null, null, null, null, false, false, false, false,
                        null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                        false, false, false, -1, 0, false
                    );
                    rescueTarget = PawnGenerator.GeneratePawn(rkReq);
                    if (rescueTarget != null)
                    {
                        GenSpawn.Spawn(rescueTarget, rLoc, map, WipeMode.Vanish);
                        CompPokemon rCp = rescueTarget.TryGetComp<CompPokemon>();
                        if (rCp != null)
                        {
                            rCp.isShiny = true;
                            rCp.level = Math.Max(22, rCp.EffectiveLevel);
                            rCp.SyncLevelGrowthHediff(rescueTarget);
                            rCp.SyncLearnedAbilities(rescueTarget, false);
                            if (PokemonDefOf.PKC_ShinyAura != null && rescueTarget.health != null && rescueTarget.health.hediffSet != null
                                && rescueTarget.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ShinyAura) == null)
                            {
                                rescueTarget.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ShinyAura, rescueTarget, null), null, null, null);
                            }
                            if (rescueTarget.Drawer != null && rescueTarget.Drawer.renderer != null)
                            {
                                rescueTarget.Drawer.renderer.SetAllGraphicsDirty();
                            }
                        }
                        this.commissionRescuePawnId = rescueTarget.thingIDNumber;
                    }
                }
            }

            this.commissionAccepted = true;
            this.commissionTargetMapId = map.uniqueID;
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("联盟委托已展开！"),
                PKC_L10n.Display(string.Format("委托目标【{0}】已经抵达领地边缘（共 {1} 名盗猎敌人）！立即出击击溃盗猎团即可结算奖励！",
                    this.commissionTitle, raiders.Count)),
                LetterDefOf.ThreatBig,
                rescueTarget != null ? new TargetInfo(rescueTarget) : new TargetInfo(raiders[0]),
                null, null, null, null
            );
            return true;
        }

        public bool TryDeliverSupplyCommission(Map map)
        {
            if (!this.hasAvailableCommission || !this.commissionAccepted || this.commissionKind != 2 || map == null) return false;
            ThingDef td = DefDatabase<ThingDef>.GetNamed(this.commissionTargetDefName, false);
            if (td == null) return false;

            List<Thing> candidates = new List<Thing>(map.listerThings.ThingsOfDef(td));
            int available = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != null && !candidates[i].Destroyed && !candidates[i].IsForbidden(Faction.OfPlayer))
                {
                    available += candidates[i].stackCount;
                }
            }
            if (available < this.commissionTargetCount) return false;

            int need = this.commissionTargetCount;
            for (int i = 0; i < candidates.Count && need > 0; i++)
            {
                Thing t = candidates[i];
                if (t == null || t.Destroyed || t.IsForbidden(Faction.OfPlayer)) continue;
                int take = Math.Min(need, t.stackCount);
                t.SplitOff(take).Destroy(DestroyMode.Vanish);
                need -= take;
            }
            this.CompleteCommissionSuccess(map);
            return true;
        }

        public int CountRemainingCommissionEnemies(Map map)
        {
            if (map == null || this.commissionEnemyIds == null || this.commissionEnemyIds.Count == 0) return 0;
            int cnt = 0;
            IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < all.Count; i++)
            {
                Pawn p = all[i];
                if (p != null && !p.Dead && !p.Downed && this.commissionEnemyIds.Contains(p.thingIDNumber)) cnt++;
            }
            return cnt;
        }

        public void CancelCommission()
        {
            this.hasAvailableCommission = false;
            this.commissionAccepted = false;
            this.commissionEnemyIds.Clear();
            this.commissionRescuePawnId = -1;
            PKC_UI.Message("已放弃当前联盟委托，可随时在委托板重新接取。", MessageTypeDefOf.NeutralEvent, false);
        }

        private void UpdateCommissionProgress()
        {
            if (!this.hasAvailableCommission || !this.commissionAccepted || this.commissionKind == 2) return;
            Map map = null;
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].uniqueID == this.commissionTargetMapId)
                {
                    map = maps[i];
                    break;
                }
            }
            if (map == null) return;

            int rem = this.CountRemainingCommissionEnemies(map);
            if (rem == 0)
            {
                this.CompleteCommissionSuccess(map);
            }
        }

        private void CompleteCommissionSuccess(Map map)
        {
            int cKind = this.commissionKind;
            string cTitle = this.commissionTitle;
            int rescueId = this.commissionRescuePawnId;

            this.hasAvailableCommission = false;
            this.commissionAccepted = false;
            this.commissionEnemyIds.Clear();
            this.commissionRescuePawnId = -1;

            Pawn rescued = null;
            if (cKind == 0 && rescueId >= 0)
            {
                IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < all.Count; i++)
                {
                    Pawn p = all[i];
                    if (p != null && !p.Dead && p.thingIDNumber == rescueId)
                    {
                        rescued = p;
                        break;
                    }
                }
                if (rescued != null)
                {
                    if (rescued.mindState != null && rescued.mindState.mentalStateHandler != null)
                    {
                        rescued.mindState.mentalStateHandler.Reset();
                    }
                    rescued.SetFaction(Faction.OfPlayer, null);
                    CompPokemon rcp = rescued.TryGetComp<CompPokemon>();
                    if (rcp != null)
                    {
                        rcp.AddFriendship(120);
                        CompPokemon.FullRestorePawn(rescued);
                    }
                    this.RegisterCaught(rescued.def.defName, true);
                }
            }

            List<Thing> rewards = new List<Thing>();
            if (ThingDefOf.Silver != null)
            {
                Thing s = ThingMaker.MakeThing(ThingDefOf.Silver, null);
                s.stackCount = cKind == 1 ? 350 : 280;
                rewards.Add(s);
            }
            if (PokemonDefOf.PKC_RareCandy != null)
            {
                Thing c = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                c.stackCount = cKind == 2 ? 3 : 2;
                rewards.Add(c);
            }
            if (PokemonDefOf.PKC_BottleCap != null) rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_BottleCap, null));
            if (PokemonDefOf.PKC_TeraOrb != null && (cKind == 1 || Rand.Chance(0.65f)))
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_TeraOrb, null));
            }
            if (cKind == 1 && PokemonDefOf.PKC_MasterBall != null && Rand.Chance(0.45f))
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null));
            }
            else if (PokemonDefOf.PKC_MoveTM != null)
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MoveTM, null));
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            if (rewards.Count > 0)
            {
                DropPodUtility.DropThingsNear(dropSpot, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);
            }

            Faction leagueFac = this.GetLeagueFaction();
            int goodwillDelta = cKind == 1 ? 25 : (cKind == 0 ? 22 : 18);
            string gwNote = "";
            if (leagueFac != null)
            {
                leagueFac.TryAffectGoodwillWith(Faction.OfPlayer, goodwillDelta, true, true, null, null);
                gwNote = string.Format("\n【{0}】友好度 +{1}！", leagueFac.Name, goodwillDelta);
            }
            string rescueNote = rescued != null
                ? string.Format("\n获救的 ★闪光【{0}】满怀感激地主动加入了你的营地！", rescued.LabelShortCap)
                : "";

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("联盟委托圆满完成！"),
                PKC_L10n.Display(string.Format("恭喜完成宝可梦联盟委托【{0}】！{1}{2}\n\n联盟空投赏金已精准投送至贸易信标/基地安全点。", cTitle, rescueNote, gwNote)),
                LetterDefOf.PositiveEvent,
                rescued != null ? new TargetInfo(rescued) : new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
        }

        public bool StartLeagueChallenge(Map map, IntVec3 gymPos, PokemonLeagueRegionDef region, LeagueStageEntry stage)
        {
            if (map == null || stage == null || stage.party == null || stage.party.Count == 0)
            {
                return false;
            }
            if (!string.IsNullOrEmpty(this.activeStageId))
            {
                PKC_UI.Message("当前已有正在进行的地区道馆/联盟挑战，请先击退对手。", MessageTypeDefOf.RejectInput, false);
                return false;
            }

            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Hostile, false, null))
            {
                PKC_UI.Message("找不到安全的地图入口来生成远征挑战队伍。", MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Faction hostileFac = Faction.OfAncientsHostile;
            List<Pawn> spawned = new List<Pawn>();
            this.activeChallengerIds.Clear();

            for (int i = 0; i < stage.party.Count; i++)
            {
                LeaguePartyMember mem = stage.party[i];
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed(mem.speciesDefName, false);
                if (kind == null)
                {
                    continue;
                }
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
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.level = Math.Max(cp.Props.baseLevel, mem.level);
                        cp.SyncLevelGrowthHediff(p);
                        cp.SyncLearnedAbilities(p, false);
                    }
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
                return false;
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

            this.activeStageId = stage.stageId;
            this.activeStageTitle = string.Format("{0} · {1} {2}", region.label, stage.stageTypeLabel, stage.trainerName);
            this.activeStageIsLeague = stage.isLeague;
            this.activeMapId = map.uniqueID;

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("地区道馆战开启！"),
                PKC_L10n.Display(string.Format("来自 {0} 的【{1} {2}】已率领 {3} 只宝可梦正式向你的孤岛道馆发起对战！\n\n击倒全部对战宝可梦即可赢取徽章与豪华战利品。",
                    region.label, stage.stageTypeLabel, stage.trainerName, spawned.Count)),
                LetterDefOf.ThreatSmall,
                new TargetInfo(entryCell, map, false),
                null, null, null, null
            );
            return true;
        }

        private void CompleteLeagueChallenge(Map map)
        {
            string title = this.activeStageTitle;
            string sid = this.activeStageId;
            bool isLeague = this.activeStageIsLeague;
            bool firstClear = !this.clearedLeagueStages.Contains(sid);
            if (firstClear)
            {
                this.clearedLeagueStages.Add(sid);
            }

            this.activeStageId = string.Empty;
            this.activeStageTitle = string.Empty;
            this.activeStageIsLeague = false;
            this.activeMapId = -1;
            this.activeChallengerIds.Clear();

            List<Thing> rewards = new List<Thing>();
            if (PokemonDefOf.PKC_GymBadge != null)
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_GymBadge, null));
            }
            if (PokemonDefOf.PKC_RareCandy != null)
            {
                Thing candy = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                candy.stackCount = isLeague ? 3 : 2;
                rewards.Add(candy);
            }
            if (PokemonDefOf.PKC_UltraBall != null)
            {
                Thing balls = ThingMaker.MakeThing(PokemonDefOf.PKC_UltraBall, null);
                balls.stackCount = isLeague ? 5 : 3;
                rewards.Add(balls);
            }
            ThingDef[] stones = new ThingDef[]
            {
                PokemonDefOf.PKC_FireStone, PokemonDefOf.PKC_WaterStone, PokemonDefOf.PKC_ThunderStone,
                PokemonDefOf.PKC_LeafStone, PokemonDefOf.PKC_MoonStone, PokemonDefOf.PKC_SunStone,
                PokemonDefOf.PKC_IceStone, PokemonDefOf.PKC_ShinyStone, PokemonDefOf.PKC_DuskStone,
                PokemonDefOf.PKC_DawnStone, PokemonDefOf.PKC_LinkingCord
            };
            ThingDef st = stones[Rand.Range(0, stones.Length)];
            if (st != null)
            {
                rewards.Add(ThingMaker.MakeThing(st, null));
            }
            if ((isLeague && firstClear) || Rand.Chance(0.30f))
            {
                if (PokemonDefOf.PKC_MasterBall != null)
                {
                    rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null));
                }
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropSpot, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("地区道馆挑战获胜！"),
                PKC_L10n.Display(string.Format("恭喜击败【{0}】！\n\n当前九大地区总通关进度：{1} / 129 场。\n联盟空投补给（道馆徽章、神奇糖果、高级球与珍稀进化石{2}）已送达营地！",
                    title, this.clearedLeagueStages.Count, isLeague && firstClear ? "及首通大师球" : "")),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
        }

        public bool StartBattleTowerFloor(Map map, IntVec3 gymPos)
        {
            if (map == null) return false;
            if (!string.IsNullOrEmpty(this.activeStageId))
            {
                PKC_UI.Message("当前已有正在进行的道馆或对战塔挑战，请先击退对手。", MessageTypeDefOf.RejectInput, false);
                return false;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Hostile, false, null))
            {
                PKC_UI.Message("找不到安全的地图入口以开启无限对战塔挑战。", MessageTypeDefOf.RejectInput, false);
                return false;
            }

            int floor = Math.Max(1, this.battleTowerFloor);
            bool isBossFloor = floor % 5 == 0;
            int enemyCount = Mathf.Clamp(3 + (floor / 3), 3, 6);
            int targetLv = Mathf.Clamp(22 + floor * 5, 25, 100);

            List<PawnKindDef> stage3Pool = PokemonCatalogHelper.GetKindsByStage(3, 3, false);
            string[] bossPool = new string[] { "PKC_Dragonite", "PKC_Tyranitar", "PKC_Metagross", "PKC_Garchomp", "PKC_Rayquaza", "PKC_Mewtwo" };

            Faction hostileFac = Faction.OfAncientsHostile;
            List<Pawn> spawned = new List<Pawn>();
            this.activeChallengerIds.Clear();

            for (int i = 0; i < enemyCount; i++)
            {
                bool isBossUnit = isBossFloor && i == 0;
                PawnKindDef pkDef = null;
                if (isBossUnit)
                {
                    pkDef = DefDatabase<PawnKindDef>.GetNamed(bossPool[Rand.Range(0, bossPool.Length)], false);
                }
                if (pkDef == null && stage3Pool.Count > 0)
                {
                    pkDef = stage3Pool[Rand.Range(0, stage3Pool.Count)];
                }
                if (pkDef == null) continue;

                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    pkDef, hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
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
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.level = isBossUnit ? Math.Min(100, targetLv + 6) : targetLv;
                        if (isBossUnit) cp.isAlpha = true;
                        cp.SyncLevelGrowthHediff(p);
                        cp.SyncLearnedAbilities(p, false);
                    }
                    spawned.Add(p);
                    this.activeChallengerIds.Add(p.thingIDNumber);
                }
            }
            if (spawned.Count == 0) return false;

            if (hostileFac != null)
            {
                LordMaker.MakeNewLord(
                    hostileFac,
                    new LordJob_AssaultColony(hostileFac, false, false, false, false, false, false, false),
                    map,
                    spawned
                );
            }

            this.activeStageId = string.Format("tower_floor_{0}", floor);
            this.activeStageTitle = string.Format("无限对战塔 第 {0} 层{1}", floor, isBossFloor ? " [◆霸主头目战]" : "");
            this.activeStageIsLeague = false;
            this.activeStageIsTower = true;
            this.activeMapId = map.uniqueID;

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display(this.activeStageTitle),
                PKC_L10n.Display(string.Format("第 {0} 层挑战战团（平均 Lv.{1}，共 {2} 只强敌{3}）已抵达基地边缘，全力迎战并登顶更高层吧！",
                    floor, targetLv, spawned.Count, isBossFloor ? "，含 1 只★霸主头目" : "")),
                LetterDefOf.ThreatSmall,
                new TargetInfo(entryCell, map, false),
                null, null, null, null
            );
            return true;
        }

        private void CompleteBattleTowerFloor(Map map)
        {
            int clearedFloor = Math.Max(1, this.battleTowerFloor);
            bool isBossFloor = clearedFloor % 5 == 0;
            this.battleTowerBestCleared = Math.Max(this.battleTowerBestCleared, clearedFloor);
            this.battleTowerFloor = clearedFloor + 1;

            this.activeStageId = string.Empty;
            this.activeStageTitle = string.Empty;
            this.activeStageIsLeague = false;
            this.activeStageIsTower = false;
            this.activeMapId = -1;
            this.activeChallengerIds.Clear();

            List<Thing> rewards = new List<Thing>();
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
            silver.stackCount = 200 + clearedFloor * 60;
            rewards.Add(silver);

            if (PokemonDefOf.PKC_RareCandy != null)
            {
                Thing candy = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                candy.stackCount = isBossFloor ? 4 : 2;
                rewards.Add(candy);
            }
            if (PokemonDefOf.PKC_BottleCap != null)
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_BottleCap, null));
            }
            if (PokemonDefOf.PKC_MoveTM != null && (isBossFloor || Rand.Chance(0.55f)))
            {
                rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MoveTM, null));
            }
            if (isBossFloor)
            {
                if (PokemonDefOf.PKC_GoldBottleCap != null) rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_GoldBottleCap, null));
                if (PokemonDefOf.PKC_MasterBall != null) rewards.Add(ThingMaker.MakeThing(PokemonDefOf.PKC_MasterBall, null));
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropSpot, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);

            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display(string.Format("无限对战塔 第 {0} 层攻克！", clearedFloor)),
                PKC_L10n.Display(string.Format("干得漂亮！你的战队突破了【无限对战塔 第 {0} 层】（历史最高突破：{1} 层），现已解锁挑战第 {2} 层！\n\n对战塔丰厚赏金{3}已空投送达基地信标处。",
                    clearedFloor, this.battleTowerBestCleared, this.battleTowerFloor,
                    isBossFloor ? "（含 Boss 逢五保底：金色王冠 + 大师球！）" : "")),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
        }
    }
}
