using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RimPoke
{
    public class CompProperties_RaidDen : CompProperties
    {
        public CompProperties_RaidDen()
        {
            this.compClass = typeof(CompRaidDen);
        }
    }

    public class CompRaidDen : ThingComp
    {
        public int expireTick = 0;
        public bool activated = false;
        public int bossPawnId = -1;
        public string bossSpeciesDefName = "PKC_Charizard";
        public string denTeraType = "火";
        public bool rewarded = false;

        private static readonly string[] RaidBossPool = new string[]
        {
            "PKC_Charizard", "PKC_Dragonite", "PKC_Tyranitar", "PKC_Metagross",
            "PKC_Garchomp", "PKC_Lucario", "PKC_Gengar", "PKC_Gardevoir",
            "PKC_Sylveon", "PKC_Volcarona", "PKC_Hydreigon", "PKC_Dragapult",
            "PKC_Ceruledge", "PKC_Tinkaton"
        };

        private static readonly string[] TeraTypes = new string[]
        {
            "一般", "火", "水", "电", "草", "冰", "格斗", "毒", "地面",
            "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad && this.expireTick <= 0)
            {
                this.expireTick = Find.TickManager.TicksGame + 180000;
            }
        }

        public void InitializeRandomBoss()
        {
            this.bossSpeciesDefName = RaidBossPool[Rand.Range(0, RaidBossPool.Length)];
            this.denTeraType = TeraTypes[Rand.Range(0, TeraTypes.Length)];
            this.expireTick = Find.TickManager.TicksGame + 180000;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.expireTick, "pkcDenExpireTick", 0, false);
            Scribe_Values.Look<bool>(ref this.activated, "pkcDenActivated", false, false);
            Scribe_Values.Look<int>(ref this.bossPawnId, "pkcDenBossId", -1, false);
            Scribe_Values.Look<string>(ref this.bossSpeciesDefName, "pkcDenBossSpecies", "PKC_Charizard", false);
            Scribe_Values.Look<string>(ref this.denTeraType, "pkcDenTeraType", "火", false);
            Scribe_Values.Look<bool>(ref this.rewarded, "pkcDenRewarded", false, false);
        }

        public override string CompInspectStringExtra()
        {
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(this.bossSpeciesDefName, false);
            string bossName = pk != null ? pk.LabelCap.ToString() : this.bossSpeciesDefName;
            if (this.activated)
            {
                return PKC_L10n.Display(string.Format("团战进行中！Boss：【{0}】（太晶：{1}）— 击败或收服即可领奖", bossName, this.denTeraType));
            }
            float daysLeft = Math.Max(0f, (this.expireTick - Find.TickManager.TicksGame) / 60000f);
            return PKC_L10n.Display(string.Format("未激活结晶巢穴｜目标：【{0}】（太晶：{1}）｜剩余存续：{2:0.0} 天", bossName, this.denTeraType, daysLeft));
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || this.activated)
            {
                yield break;
            }

            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display("发起太晶/极巨团战！");
            cmd.defaultDesc = PKC_L10n.Display("激活这处结晶巢穴！将会现身 1 只 Lv.42～52 的强力极巨化/太晶头目与 2 名护卫宝可梦，击败或当场收服头目后可收获太晶碎块与丰厚糖果宝藏！");
            cmd.icon = ContentFinder<Texture2D>.Get("Things/Building/RimPoke/RaidDen", false);
            cmd.action = delegate
            {
                this.ActivateRaid();
            };
            yield return cmd;
        }

        private void ActivateRaid()
        {
            if (this.activated || this.parent == null || !this.parent.Spawned || this.parent.Map == null)
            {
                return;
            }
            Map map = this.parent.Map;
            Faction hostileFac = null;
            if (Find.FactionManager != null)
            {
                if (PokemonDefOf.PKC_Faction_Rocket != null)
                {
                    hostileFac = Find.FactionManager.FirstFactionOfDef(PokemonDefOf.PKC_Faction_Rocket);
                }
                if (hostileFac == null)
                {
                    hostileFac = Faction.OfAncientsHostile ?? Faction.OfPirates;
                }
            }
            if (hostileFac == null)
            {
                PKC_UI.Message("当前世界未找到可用的敌对势力生成团战头目。", MessageTypeDefOf.RejectInput, false);
                return;
            }

            PawnKindDef bossKind = DefDatabase<PawnKindDef>.GetNamed(this.bossSpeciesDefName, false)
                ?? DefDatabase<PawnKindDef>.GetNamed("PKC_Charizard", false);
            if (bossKind == null) return;

            IntVec3 bossSpot = CellFinder.RandomClosewalkCellNear(this.parent.Position, map, 4, null);
            PawnGenerationRequest bossReq = new PawnGenerationRequest(
                bossKind, hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
                false, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn boss = PawnGenerator.GeneratePawn(bossReq);
            if (boss == null) return;

            GenSpawn.Spawn(boss, bossSpot, map, WipeMode.Vanish);
            CompPokemon bComp = boss.TryGetComp<CompPokemon>();
            if (bComp != null)
            {
                bComp.EnsureSixIvsInitialized(true);
                List<int> ivIdx = new List<int> { 0, 1, 2, 3, 4, 5 };
                for (int k = 0; k < 4; k++)
                {
                    int p = Rand.Range(0, ivIdx.Count);
                    bComp.SetIvByIndex(ivIdx[p], 31);
                    ivIdx.RemoveAt(p);
                }
                bComp.RecalcIvAverage();
                bComp.level = Rand.RangeInclusive(42, 52);
                bComp.isAlpha = true;
                bComp.teraType = this.denTeraType;
                bComp.SyncLevelGrowthHediff(boss);
                bComp.SyncLearnedAbilities(boss, false, -1);
                bComp.ActivateDynamax(boss);
                if (PokemonDefOf.PKC_Terastallized != null && boss.health != null && boss.health.hediffSet != null
                    && boss.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terastallized) == null)
                {
                    boss.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Terastallized, boss, null), null, null, null);
                }
            }

            List<Pawn> defenders = new List<Pawn>();
            defenders.Add(boss);
            string[] minionPool = new string[] { "PKC_Golbat", "PKC_Houndoom", "PKC_Bronzong", "PKC_Weavile", "PKC_Scrafty" };
            for (int m = 0; m < 2; m++)
            {
                PawnKindDef mk = DefDatabase<PawnKindDef>.GetNamed(minionPool[Rand.Range(0, minionPool.Length)], false) ?? bossKind;
                IntVec3 mSpot = CellFinder.RandomClosewalkCellNear(this.parent.Position, map, 5, null);
                PawnGenerationRequest mReq = new PawnGenerationRequest(
                    mk, hostileFac, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn minion = PawnGenerator.GeneratePawn(mReq);
                if (minion != null)
                {
                    CompPokemon mc = minion.TryGetComp<CompPokemon>();
                    if (mc != null)
                    {
                        mc.level = Rand.RangeInclusive(28, 36);
                        mc.SyncLevelGrowthHediff(minion);
                    }
                    GenSpawn.Spawn(minion, mSpot, map, WipeMode.Vanish);
                    defenders.Add(minion);
                }
            }

            LordMaker.MakeNewLord(
                hostileFac,
                new LordJob_DefendPoint(this.parent.Position, 6f, 16f, false, false),
                map,
                defenders
            );

            this.activated = true;
            this.bossPawnId = boss.thingIDNumber;
            FleckMaker.ThrowLightningGlow(this.parent.Position.ToVector3Shifted(), map, 3.6f);
            PKC_UI.ThrowText(this.parent.Position.ToVector3Shifted(), map, "团战开启！极巨头目降临!", new Color(0.95f, 0.45f, 0.95f), 3.0f);
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display(string.Format("太晶极巨团战开启：{0}", boss.LabelShortCap)),
                PKC_L10n.Display(string.Format("结晶巢穴爆发出强烈的极巨能量！Lv.{0} 太晶【{1}】霸主「{2}」正率领护卫驻守巢穴，请集结主力小队迎战（若趁其重伤时投球收服亦视作胜利）！",
                    bComp != null ? bComp.EffectiveLevel : 45, this.denTeraType, boss.LabelShortCap)),
                LetterDefOf.ThreatSmall,
                new TargetInfo(boss),
                null, null, null, null
            );
        }

        public override void CompTick()
        {
            base.CompTick();
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (now % 60 != 0)
            {
                return;
            }
            if (!this.activated)
            {
                if (this.expireTick > 0 && now >= this.expireTick && !this.parent.Destroyed)
                {
                    this.parent.Destroy(DestroyMode.Vanish);
                }
                return;
            }
            if (this.rewarded)
            {
                return;
            }

            Map map = this.parent.Map;
            Pawn boss = null;
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (p != null && p.thingIDNumber == this.bossPawnId)
                {
                    boss = p;
                    break;
                }
            }

            bool cleared = boss == null || boss.Destroyed || boss.Dead || boss.Downed || boss.Faction == Faction.OfPlayer;
            if (!cleared)
            {
                return;
            }

            this.rewarded = true;
            IntVec3 pos = this.parent.Position;
            this.DropLoot(map, pos, "PKC_TeraOrb", 1);
            this.DropLoot(map, pos, "PKC_ExpCandyL", 3);
            this.DropLoot(map, pos, "PKC_ExpCandyXL", 1);
            this.DropLoot(map, pos, "PKC_RareCandy", 2);
            this.DropLoot(map, pos, "PKC_StarPiece", 2);

            FleckMaker.ThrowLightningGlow(pos.ToVector3Shifted(), map, 3.2f);
            PKC_UI.ThrowText(pos.ToVector3Shifted(), map, "团战大捷·宝藏涌现!", new Color(1.0f, 0.88f, 0.38f), 3.0f);
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("太晶极巨团战胜利！"),
                PKC_L10n.Display("你成功击溃或收服了结晶巢穴的强敌，地脉迸发出太晶碎块、大量经验糖果 L/XL、神奇糖果与星星碎片！"),
                LetterDefOf.PositiveEvent,
                new TargetInfo(pos, map, false),
                null, null, null, null
            );

            if (!this.parent.Destroyed)
            {
                this.parent.Destroy(DestroyMode.Vanish);
            }
        }

        private void DropLoot(Map map, IntVec3 pos, string defName, int count)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamed(defName, false);
            if (td == null) return;
            Thing item = ThingMaker.MakeThing(td, null);
            item.stackCount = count;
            GenPlace.TryPlaceThing(item, pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
        }
    }

    public class IncidentWorker_RaidDenSpawn : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            if (map == null || PokemonDefOf.PKC_RaidDen == null) return false;
            List<Thing> existing = map.listerThings.ThingsOfDef(PokemonDefOf.PKC_RaidDen);
            return existing == null || existing.Count == 0;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null || PokemonDefOf.PKC_RaidDen == null) return false;

            IntVec3 cell;
            bool found = CellFinderLoose.TryGetRandomCellWith(
                delegate(IntVec3 c)
                {
                    if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map) || c.Roofed(map)) return false;
                    if (c.GetFirstBuilding(map) != null) return false;
                    IntVec3 sizeOffset = c + new IntVec3(1, 0, 1);
                    if (!sizeOffset.InBounds(map) || !sizeOffset.Standable(map) || sizeOffset.GetFirstBuilding(map) != null) return false;
                    return true;
                },
                map, 200, out cell
            );
            if (!found) return false;

            Thing den = GenSpawn.Spawn(PokemonDefOf.PKC_RaidDen, cell, map, WipeMode.Vanish);
            CompRaidDen comp = den != null ? den.TryGetComp<CompRaidDen>() : null;
            if (comp != null)
            {
                comp.InitializeRandomBoss();
            }
            FleckMaker.ThrowLightningGlow(cell.ToVector3Shifted(), map, 3.0f);
            base.SendStandardLetter(
                PKC_L10n.Display("发现太晶极巨能量巢穴"),
                PKC_L10n.Display(string.Format("领地旷野中突然裂开一处闪烁粉紫光芒的太晶极巨巢穴（预设强敌太晶属性：{0}）！你随时可以集结 6 人小队前往点击并挑战强敌获取高额奖励，巢穴将在 3 天后自然消散。",
                    comp != null ? comp.denTeraType : "随机")),
                LetterDefOf.PositiveEvent,
                parms,
                den
            );
            return true;
        }
    }

    public class IncidentWorker_UltraWormhole : IncidentWorker
    {
        private static readonly string[] UltraBeasts = new string[]
        {
            "PKC_Nihilego", "PKC_Buzzwole", "PKC_Pheromosa", "PKC_Xurkitree",
            "PKC_Celesteela", "PKC_Kartana", "PKC_Guzzlord", "PKC_Poipole",
            "PKC_Naganadel", "PKC_Stakataka", "PKC_Blacephalon"
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 entry;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return false;
            }

            int count = Rand.RangeInclusive(1, 2);
            Pawn first = null;
            for (int i = 0; i < count; i++)
            {
                string sp = UltraBeasts[Rand.Range(0, UltraBeasts.Length)];
                PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(sp, false);
                if (pk == null) continue;
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 4, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    pk, null, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn ub = PawnGenerator.GeneratePawn(req);
                if (ub != null)
                {
                    CompPokemon cp = ub.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.level = Rand.RangeInclusive(38, 50);
                        cp.SyncLevelGrowthHediff(ub);
                    }
                    GenSpawn.Spawn(ub, loc, map, WipeMode.Vanish);
                    if (first == null) first = ub;
                }
            }
            if (first == null) return false;

            ThingDef bb = DefDatabase<ThingDef>.GetNamed("PKC_BeastBall", false);
            if (bb != null)
            {
                Thing giftBalls = ThingMaker.MakeThing(bb, null);
                giftBalls.stackCount = 2;
                GenPlace.TryPlaceThing(giftBalls, first.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
            }

            FleckMaker.ThrowLightningGlow(first.Position.ToVector3Shifted(), map, 3.2f);
            base.SendStandardLetter(
                PKC_L10n.Display("究极之洞异界裂隙开启！"),
                PKC_L10n.Display(string.Format("空间在扭曲波纹中撕开一道时空裂隙，来自异次元的【究极异兽】现身于地图边缘（裂隙旁遗落了 2 颗异界特攻「究极球」可供捕获）！")),
                LetterDefOf.PositiveEvent,
                parms,
                first
            );
            return true;
        }
    }

    public class IncidentWorker_LegendaryWeatherEvent : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 entry;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return false;
            }

            string[] cands = new string[] { "PKC_Groudon", "PKC_Kyogre", "PKC_Rayquaza" };
            string chosenDef = cands[Rand.Range(0, cands.Length)];
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(chosenDef, false);
            if (pk == null) return false;

            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null && spawned[i].def == pk.race)
                {
                    return false;
                }
            }

            IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 5, null);
            PawnGenerationRequest req = new PawnGenerationRequest(
                pk, null, PawnGenerationContext.NonPlayer, map.Tile,
                false, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn legend = PawnGenerator.GeneratePawn(req);
            if (legend == null) return false;
            GenSpawn.Spawn(legend, loc, map, WipeMode.Vanish);

            string weatherDesc = "";
            if (chosenDef == "PKC_Groudon")
            {
                WeatherDef clearW = DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (clearW != null && map.weatherManager != null) map.weatherManager.TransitionTo(clearW);
                weatherDesc = "炽热烈阳瞬间蒸干了云层，大地进入高热晴空，所有火系与古代活性力量沸腾！";
            }
            else if (chosenDef == "PKC_Kyogre")
            {
                WeatherDef stormW = DefDatabase<WeatherDef>.GetNamed("RainyThunderstorm", false);
                if (stormW != null && map.weatherManager != null) map.weatherManager.TransitionTo(stormW);
                weatherDesc = "狂暴豪雨雷霆倾泻全岛，海潮与夸克/电水系能量汹涌澎湃！";
            }
            else
            {
                WeatherDef clearW = DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (clearW != null && map.weatherManager != null) map.weatherManager.TransitionTo(clearW);
                IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                if (PokemonDefOf.PKC_TailwindAura != null && allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn ap = allies[i];
                        if (ap != null && !ap.Dead && ap.health != null && ap.health.hediffSet != null
                            && ap.TryGetComp<CompPokemon>() != null
                            && ap.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TailwindAura) == null)
                        {
                            ap.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TailwindAura, ap, null), null, null, null);
                        }
                    }
                }
                weatherDesc = "裂空座的德尔塔气流平息了天象乱流，全岛己方宝可梦获得顺风极速响应！";
            }

            FleckMaker.ThrowLightningGlow(loc.ToVector3Shifted(), map, 3.8f);
            base.SendStandardLetter(
                PKC_L10n.Display(string.Format("超古代神兽过境：{0}", pk.LabelCap)),
                PKC_L10n.Display(string.Format("天地能量产生剧烈异变，传说宝可梦【{0}】随天象一同降临地图！\n\n{1}", pk.LabelCap, weatherDesc)),
                LetterDefOf.PositiveEvent,
                parms,
                legend
            );
            return true;
        }
    }

    public class IncidentWorker_PokerusOutbreak : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            if (map == null || PokemonDefOf.PKC_Pokerus == null) return false;
            return this.FindCandidate(map) != null;
        }

        private Pawn FindCandidate(Map map)
        {
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            if (allies == null) return null;
            List<Pawn> list = new List<Pawn>();
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p != null && !p.Dead && p.health != null && p.health.hediffSet != null
                    && p.TryGetComp<CompPokemon>() != null
                    && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Pokerus) == null)
                {
                    list.Add(p);
                }
            }
            if (list.Count == 0) return null;
            return list[Rand.Range(0, list.Count)];
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null || PokemonDefOf.PKC_Pokerus == null) return false;
            Pawn lucky = this.FindCandidate(map);
            if (lucky == null) return false;

            lucky.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Pokerus, lucky, null), null, null, null);
            FleckMaker.ThrowLightningGlow(lucky.Position.ToVector3Shifted(), map, 2.4f);
            PKC_UI.ThrowText(lucky.Position.ToVector3Shifted(), map, "★ 宝可梦病毒觉醒!", new Color(0.95f, 0.45f, 0.92f), 2.8f);
            base.SendStandardLetter(
                PKC_L10n.Display("极其罕见的惊喜：宝可梦病毒（Pokérus）！"),
                PKC_L10n.Display(string.Format("你的伙伴【{0}】身上觉醒了万中无一的良性「宝可梦病毒」！携带此状态的宝可梦战斗所获努力值（EV）直接翻倍，且在营地近距离相处时还会逐渐传染给其他宝可梦伙伴。",
                    lucky.LabelShortCap)),
                LetterDefOf.PositiveEvent,
                parms,
                lucky
            );
            return true;
        }
    }

    public class IncidentWorker_InjuredPokemonRefuge : IncidentWorker
    {
        private static readonly string[] RefugePool = new string[]
        {
            "PKC_Eevee", "PKC_Dratini", "PKC_Larvitar", "PKC_Riolu",
            "PKC_Beldum", "PKC_Ralts", "PKC_Zorua", "PKC_Gible",
            "PKC_Deino", "PKC_Dreepy", "PKC_Charcadet", "PKC_Feebas"
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null) return false;
            IntVec3 entry;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return false;
            }

            string sp = RefugePool[Rand.Range(0, RefugePool.Length)];
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(sp, false);
            if (pk == null) return false;

            IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 4, null);
            PawnGenerationRequest req = new PawnGenerationRequest(
                pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, map.Tile,
                true, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn refuge = PawnGenerator.GeneratePawn(req);
            if (refuge == null) return false;

            GenSpawn.Spawn(refuge, loc, map, WipeMode.Vanish);
            if (refuge.training != null && TrainableDefOf.Tameness != null && refuge.training.CanBeTrained(TrainableDefOf.Tameness))
            {
                refuge.training.SetWantedRecursive(TrainableDefOf.Tameness, true);
                refuge.training.Train(TrainableDefOf.Tameness, null, true);
            }
            CompPokemon cp = refuge.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.level = Rand.RangeInclusive(10, 18);
                cp.friendship = 110;
                cp.SyncLevelGrowthHediff(refuge);
                cp.SyncLearnedAbilities(refuge, false, -1);
            }

            for (int h = 0; h < 2; h++)
            {
                DamageInfo di = new DamageInfo(DamageDefOf.Scratch, 3f, 0f, -1f, null, null, null,
                    DamageInfo.SourceCategory.ThingOrUnknown, refuge, false, false, QualityCategory.Normal, false, false);
                refuge.TakeDamage(di);
            }

            string pursuerText = "";
            if (Rand.Chance(0.50f) && Find.FactionManager != null)
            {
                Faction pursuerFac = (PokemonDefOf.PKC_Faction_Rocket != null
                    ? Find.FactionManager.FirstFactionOfDef(PokemonDefOf.PKC_Faction_Rocket) : null)
                    ?? Faction.OfAncientsHostile ?? Faction.OfPirates;
                IntVec3 chaseEntry;
                if (pursuerFac != null && RCellFinder.TryFindRandomPawnEntryCell(out chaseEntry, map, CellFinder.EdgeRoadChance_Hostile, false, null))
                {
                    List<Pawn> chasers = new List<Pawn>();
                    for (int g = 0; g < 2; g++)
                    {
                        PawnGenerationRequest hReq = new PawnGenerationRequest(
                            PawnKindDefOf.AncientSoldier ?? PawnKindDefOf.Pirate,
                            pursuerFac, PawnGenerationContext.NonPlayer, map.Tile,
                            false, false, false, false, true, 0f, false, true, false, true, false,
                            false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                            null, null, null, null, null, null, null, null, false, false, false, false,
                            null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                            false, false, false, -1, 0, false
                        );
                        Pawn grunt = PawnGenerator.GeneratePawn(hReq);
                        if (grunt != null)
                        {
                            grunt.Name = new NameSingle("偷猎追兵", false);
                            GenSpawn.Spawn(grunt, CellFinder.RandomClosewalkCellNear(chaseEntry, map, 4, null), map, WipeMode.Vanish);
                            chasers.Add(grunt);
                        }
                    }
                    PawnKindDef golbatKind = DefDatabase<PawnKindDef>.GetNamed("PKC_Golbat", false);
                    if (golbatKind != null)
                    {
                        PawnGenerationRequest pReq = new PawnGenerationRequest(
                            golbatKind, pursuerFac, PawnGenerationContext.NonPlayer, map.Tile,
                            false, false, false, false, false, 0f, false, true, false, true, false,
                            false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                            null, null, null, null, null, null, null, null, false, false, false, false,
                            null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                            false, false, false, -1, 0, false
                        );
                        Pawn bat = PawnGenerator.GeneratePawn(pReq);
                        if (bat != null)
                        {
                            GenSpawn.Spawn(bat, CellFinder.RandomClosewalkCellNear(chaseEntry, map, 4, null), map, WipeMode.Vanish);
                            chasers.Add(bat);
                        }
                    }
                    if (chasers.Count > 0)
                    {
                        LordMaker.MakeNewLord(pursuerFac,
                            new LordJob_AssaultColony(pursuerFac, false, true, false, true, true, false, false), map, chasers);
                        pursuerText = "\n\n注意！后方紧跟着 1 小股偷猎追兵也潜入了领地边缘，请保护好新加入的小家伙！";
                    }
                }
            }

            base.SendStandardLetter(
                PKC_L10n.Display(string.Format("受伤求援：{0} 加入营地", refuge.LabelShortCap)),
                PKC_L10n.Display(string.Format("一只身上带着擦伤却眼神坚定的【{0}】逃进你的边缘营地寻求庇护，并主动亲近训练家成为了新伙伴！快为它处理伤口吧。{1}",
                    refuge.LabelShortCap, pursuerText)),
                LetterDefOf.PositiveEvent,
                parms,
                refuge
            );
            return true;
        }
    }
}
