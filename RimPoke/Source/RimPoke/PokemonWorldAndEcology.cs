using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace RimPoke
{
    // ==================== 1. 25 种性格日常活态行为引擎 ====================

    public static class PokemonNatureLifeHelper
    {
        private static readonly Dictionary<int, int> nextNatureActTick = new Dictionary<int, int>();

        public static void ResetRuntimeState()
        {
            nextNatureActTick.Clear();
        }

        private static readonly HashSet<string> AffectionateNatures = new HashSet<string>
        {
            "爽朗", "淘气", "乐天", "天真", "勤奋"
        };

        private static readonly HashSet<string> FoodieLazyNatures = new HashSet<string>
        {
            "温和", "悠闲", "温顺", "坦率", "认真"
        };

        private static readonly HashSet<string> CombativeNatures = new HashSet<string>
        {
            "固执", "勇敢", "顽皮", "浮躁", "大胆", "自大"
        };

        private static readonly HashSet<string> ScholarNatures = new HashSet<string>
        {
            "内敛", "冷静", "慎重", "慢吞吞", "马虎"
        };

        public static void TryRunIdleNatureBehavior(Pawn pawn, CompPokemon comp, int now)
        {
            if (pawn == null || comp == null || pawn.Map == null || pawn.Dead || pawn.Downed) return;
            if (!RimPokeMod.Settings.enableNatureAndSeasonLife) return;
            if (pawn.Faction != Faction.OfPlayer || pawn.Drafted || pawn.InMentalState) return;
            if (pawn.mindState != null && pawn.mindState.enemyTarget != null) return;
            if (pawn.CurJobDef != null && (pawn.CurJobDef == PokemonDefOf.PKC_CampWork || pawn.CurJobDef == PokemonDefOf.PKC_CastElementalMove))
            {
                return;
            }

            int nextT;
            if (!nextNatureActTick.TryGetValue(pawn.thingIDNumber, out nextT))
            {
                nextNatureActTick[pawn.thingIDNumber] = now + Rand.Range(2500, 5500);
                return;
            }
            if (now < nextT) return;
            nextNatureActTick[pawn.thingIDNumber] = now + Rand.Range(4500, 7500);

            Map map = pawn.Map;
            string nat = string.IsNullOrEmpty(comp.natureName) ? "认真" : comp.natureName;

            // 1. 热情撒娇型：蹭主人 / 找殖民者嬉戏加心情与娱乐
            if (AffectionateNatures.Contains(nat))
            {
                Pawn targetCol = FindNearbyColonist(pawn, map, 14f);
                if (targetCol != null)
                {
                    if (targetCol.Position.DistanceToSquared(pawn.Position) > 16f && pawn.jobs != null && pawn.CanReach(targetCol, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                    {
                        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, targetCol), JobTag.Misc, false);
                    }
                    if (targetCol.needs != null)
                    {
                        if (targetCol.needs.joy != null) targetCol.needs.joy.GainJoy(0.08f, JoyKindDefOf.Social);
                        if (PokemonDefOf.PKC_Thought_PettedPokemon != null && targetCol.needs.mood != null
                            && targetCol.needs.mood.thoughts != null && targetCol.needs.mood.thoughts.memories != null)
                        {
                            targetCol.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PettedPokemon, null, null);
                        }
                    }
                    comp.AddFriendship(3);
                    comp.TriggerJoyAnim(0.55f);
                    PokemonVfxHelper.SpawnHealHeartVisual(map, pawn.DrawPos);
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·开心撒娇!", nat), new Color(1.0f, 0.78f, 0.88f), 1.9f);
                }
                return;
            }

            // 2. 寻味馋嘴 / 悠闲小憩型：逛灶台讨零嘴 / 打盹回状态
            if (FoodieLazyNatures.Contains(nat))
            {
                Building hearth = FindNearestHearth(pawn, map, 18f);
                if (hearth != null && hearth.Position.DistanceToSquared(pawn.Position) > 12f && pawn.jobs != null && pawn.CanReach(hearth, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, hearth.InteractionCell.IsValid ? hearth.InteractionCell : hearth.Position), JobTag.Misc, false);
                }
                if (pawn.needs != null)
                {
                    if (pawn.needs.food != null) pawn.needs.food.CurLevel = Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + 0.06f);
                    if (pawn.needs.rest != null) pawn.needs.rest.CurLevel = Mathf.Min(pawn.needs.rest.MaxLevel, pawn.needs.rest.CurLevel + 0.08f);
                }
                Pawn col = FindNearbyColonist(pawn, map, 8f);
                if (col != null && col.needs != null && col.needs.joy != null)
                {
                    col.needs.joy.GainJoy(0.05f, JoyKindDefOf.Social);
                }
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map,
                    hearth != null ? string.Format("{0}·灶台觅香~", nat) : string.Format("{0}·慵懒小憩~", nat),
                    new Color(1.0f, 0.88f, 0.56f), 1.8f);
                return;
            }

            // 3. 好胜练武型：自主空挥演武，自身 + 近邻伙伴获经验
            if (CombativeNatures.Contains(nat))
            {
                comp.AddExperience(14, true);
                comp.TriggerLungeAnim(pawn.Rotation.FacingCell.ToVector3());
                FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, 1.3f, new Color(1.0f, 0.65f, 0.42f));
                List<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < allies.Count; i++)
                {
                    Pawn ally = allies[i];
                    if (ally == null || ally == pawn || ally.Dead || ally.Downed) continue;
                    if (ally.Position.DistanceToSquared(pawn.Position) > 36f) continue;
                    CompPokemon acp = ally.TryGetComp<CompPokemon>();
                    if (acp != null)
                    {
                        acp.AddExperience(8, true);
                        break;
                    }
                }
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·挥爪特训!", nat), new Color(1.0f, 0.58f, 0.35f), 1.9f);
                return;
            }

            // 4. 沉思求知型：灵感迸发小幅推进当前科技研究
            if (ScholarNatures.Contains(nat))
            {
                if (Find.ResearchManager != null && Find.ResearchManager.GetProject(null) != null)
                {
                    Find.ResearchManager.ResearchPerformed(12f, pawn);
                    comp.TriggerJoyAnim(0.45f);
                    FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), map, 0.9f);
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·灵感科研+12", nat), new Color(0.62f, 0.88f, 1.0f), 1.9f);
                }
                else
                {
                    comp.AddExperience(10, true);
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·静思悟道~", nat), new Color(0.75f, 0.88f, 1.0f), 1.8f);
                }
                return;
            }

            // 5. 害羞恋主型（胆小 / 急躁 / 怕寂寞 / 害羞）：安睡养神，若主人在旁则亲密大幅增长
            if (pawn.needs != null && pawn.needs.rest != null)
            {
                pawn.needs.rest.CurLevel = Mathf.Min(pawn.needs.rest.MaxLevel, pawn.needs.rest.CurLevel + 0.15f);
            }
            Pawn master = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
            if (master != null && !master.Dead && master.Spawned && master.Map == map && master.Position.DistanceToSquared(pawn.Position) <= 81f)
            {
                comp.AddFriendship(5);
                comp.TriggerJoyAnim(0.55f);
                PokemonVfxHelper.SpawnHealHeartVisual(map, pawn.DrawPos);
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·依偎主人 羁绊+5!", nat), new Color(0.85f, 0.82f, 1.0f), 1.9f);
            }
            else
            {
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, string.Format("{0}·树荫小憩~", nat), new Color(0.80f, 0.92f, 0.84f), 1.7f);
            }
        }

        private static Pawn FindNearbyColonist(Pawn pawn, Map map, float maxDist)
        {
            Pawn master = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
            float maxSq = maxDist * maxDist;
            if (master != null && !master.Dead && !master.Downed && master.Spawned && master.Map == map
                && master.Position.DistanceToSquared(pawn.Position) <= maxSq)
            {
                return master;
            }
            IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
            Pawn best = null;
            float bestSq = maxSq;
            for (int i = 0; i < cols.Count; i++)
            {
                Pawn c = cols[i];
                if (c == null || c.Dead || c.Downed) continue;
                float dSq = c.Position.DistanceToSquared(pawn.Position);
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = c;
                }
            }
            return best;
        }

        private static Building FindNearestHearth(Pawn pawn, Map map, float maxDist)
        {
            ThingDef hearthDef = DefDatabase<ThingDef>.GetNamed("PKC_CampHearth", false);
            if (hearthDef == null || map.listerThings == null) return null;
            List<Thing> list = map.listerThings.ThingsOfDef(hearthDef);
            Building best = null;
            float bestSq = maxDist * maxDist;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i] as Building;
                if (b == null || b.Destroyed || !b.Spawned || b.Faction != Faction.OfPlayer) continue;
                float dSq = b.Position.DistanceToSquared(pawn.Position);
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = b;
                }
            }
            return best;
        }
    }

    // ==================== 2. 野生温和采集、族群护幼自卫与四季生态迁徙 ====================

    public static class PokemonWildEcologyHelper
    {
        public static bool TryGetGentleGatherSpec(CompPokemon comp, out ThingDef rewardDef, out int amount, out string actionLabel)
        {
            rewardDef = null;
            amount = 0;
            actionLabel = "";
            if (comp == null || comp.Props == null) return false;

            string sk = (comp.Props.speciesKey ?? "").ToLowerInvariant();
            if (sk == "mareep" || sk == "flaaffy" || sk == "ampharos")
            {
                rewardDef = DefDatabase<ThingDef>.GetNamed("WoolMuffalo", false);
                amount = 18;
                actionLabel = "温和剪毛（获取羊毛×18）";
            }
            else if (sk == "miltank")
            {
                rewardDef = DefDatabase<ThingDef>.GetNamed("PKC_MoomooMilk", false);
                amount = 4;
                actionLabel = "温和挤奶（获取哞哞鲜奶×4）";
            }
            else if (sk == "roselia" || sk == "roserade" || sk == "ivysaur" || sk == "venusaur")
            {
                rewardDef = PokemonDefOf.PKC_CalmingPollen;
                amount = 2;
                actionLabel = "温和采粉（获取安神花粉×2）";
            }
            else if (sk == "chansey" || sk == "blissey")
            {
                rewardDef = DefDatabase<ThingDef>.GetNamed("PKC_LuckyEggFood", false);
                amount = 2;
                actionLabel = "温和拾蛋（获取吉利营养蛋×2）";
            }
            else if (sk == "combee" || sk == "vespiquen")
            {
                rewardDef = PokemonDefOf.PKC_BerryJuice;
                amount = 3;
                actionLabel = "温和采蜜（获取树果汁×3）";
            }
            else if (comp.HasType("虫"))
            {
                rewardDef = PokemonDefOf.PKC_PokemonSilk;
                amount = 10;
                actionLabel = "温和采丝（获取宝可梦柔丝×10）";
            }
            return rewardDef != null && amount > 0;
        }

        public static Pawn FindNearbyPlayerColonist(Pawn target, Map map, float radius)
        {
            if (target == null || map == null) return null;
            IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
            Pawn best = null;
            float bestSq = radius * radius;
            for (int i = 0; i < cols.Count; i++)
            {
                Pawn c = cols[i];
                if (c == null || c.Dead || c.Downed) continue;
                float dSq = c.Position.DistanceToSquared(target.Position);
                if (dSq <= bestSq)
                {
                    bestSq = dSq;
                    best = c;
                }
            }
            return best;
        }

        public static void ExecuteGentleGather(Pawn wildPawn, CompPokemon comp)
        {
            if (wildPawn == null || comp == null || wildPawn.Map == null || wildPawn.Dead || wildPawn.Downed) return;
            Map map = wildPawn.Map;

            ThingDef rewardDef;
            int amount;
            string actionLabel;
            if (!TryGetGentleGatherSpec(comp, out rewardDef, out amount, out actionLabel)) return;

            Pawn collector = FindNearbyPlayerColonist(wildPawn, map, 10.0f);
            if (collector == null)
            {
                PKC_UI.Message("需要至少一名己方殖民者来到 10 格内方可进行温和采集。", wildPawn, MessageTypeDefOf.RejectInput, false);
                return;
            }

            Thing loot = ThingMaker.MakeThing(rewardDef, null);
            loot.stackCount = Math.Min(amount, rewardDef.stackLimit);
            GenPlace.TryPlaceThing(loot, wildPawn.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
            comp.nextGentleGatherTick = Find.TickManager.TicksGame + 45000;

            if (collector.skills != null)
            {
                collector.skills.Learn(SkillDefOf.Animals, 140f, false);
            }
            FleckMaker.ThrowDustPuffThick(wildPawn.Position.ToVector3Shifted(), map, 1.4f, new Color(0.75f, 0.96f, 0.72f));
            PKC_UI.ThrowText(wildPawn.Position.ToVector3Shifted(), map, string.Format("温和采集·{0}×{1}", loot.LabelNoCount, loot.stackCount), new Color(0.65f, 0.98f, 0.72f), 2.2f);
            PKC_UI.Message(string.Format("{0} 温柔地从野生【{1}】身上采集了 {2} 份【{3}】，双方友好告别！",
                collector.LabelShortCap, wildPawn.LabelShortCap, loot.stackCount, loot.LabelNoCount), loot, MessageTypeDefOf.PositiveEvent, false);
        }

        public static void TriggerWildMotherDefense(Pawn victim, CompPokemon victimComp, DamageInfo dinfo)
        {
            if (!RimPokeMod.Settings.enableWildMotherDefense) return;
            if (victim == null || victimComp == null || victim.Map == null) return;
            if (victim.Faction != null || victimComp.Props.evolutionStage > 1 || victimComp.Props.isLegendary) return;

            Pawn attacker = dinfo.Instigator as Pawn;
            if (attacker == null || attacker.Dead || attacker.Downed || !attacker.Spawned || attacker.Map != victim.Map) return;
            if (attacker.Faction == null) return;

            Map map = victim.Map;
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            int alerted = 0;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn other = allPawns[i];
                if (other == null || other == victim || other.Dead || other.Downed || other.Faction != null) continue;
                if (other.Position.DistanceToSquared(victim.Position) > 324f) continue; // 18 格
                CompPokemon ocp = other.TryGetComp<CompPokemon>();
                if (ocp == null || ocp.Props.evolutionStage < 2) continue;

                bool sameKin = ocp.Props.speciesKey == victimComp.Props.speciesKey || ocp.HasType(victimComp.Props.primaryType);
                if (!sameKin) continue;

                if (other.mindState != null)
                {
                    other.mindState.enemyTarget = attacker;
                }
                if (other.jobs != null)
                {
                    Job atkJob = JobMaker.MakeJob(JobDefOf.AttackMelee, attacker);
                    atkJob.expiryInterval = 600;
                    atkJob.checkOverrideOnExpire = true;
                    other.jobs.TryTakeOrderedJob(atkJob, JobTag.Misc, false);
                }
                PKC_UI.ThrowText(other.Position.ToVector3Shifted(), map, "族群护幼·守护幼崽!", new Color(1.0f, 0.45f, 0.35f), 2.3f);
                alerted++;
                if (alerted >= 2) break;
            }
            if (alerted > 0)
            {
                PKC_UI.Message(string.Format("野生族群护幼！惊动了附近 {0} 只高阶野生宝可梦前来护卫幼崽并迎击 {1}！",
                    alerted, attacker.LabelShortCap), victim, MessageTypeDefOf.ThreatSmall, false);
            }
        }

        public static void RunSeasonalMigration(Map map)
        {
            if (map == null || !map.IsPlayerHome || map.mapPawns == null) return;
            if (!RimPokeMod.Settings.enableNatureAndSeasonLife) return;

            int wildCount = 0;
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (p != null && !p.Dead && p.Faction == null && p.TryGetComp<CompPokemon>() != null)
                {
                    wildCount++;
                }
            }
            if (wildCount >= 18) return;

            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Animal, false, null)) return;

            Season season = GenLocalDate.Season(map);
            string seasonLabel;
            string[] pool;
            if (season == Season.Spring)
            {
                seasonLabel = "春暖花开";
                pool = new string[] { "PKC_Butterfree", "PKC_Florges", "PKC_Kirlia", "PKC_Mareep", "PKC_Eevee" };
            }
            else if (season == Season.Summer || season == Season.PermanentSummer)
            {
                seasonLabel = "盛夏骄阳";
                pool = new string[] { "PKC_Growlithe", "PKC_Psyduck", "PKC_Dratini", "PKC_Miltank", "PKC_Pikachu" };
            }
            else if (season == Season.Fall)
            {
                seasonLabel = "深秋幽林";
                pool = new string[] { "PKC_Gastly", "PKC_Murkrow", "PKC_Roselia", "PKC_Gible", "PKC_Eevee" };
            }
            else
            {
                seasonLabel = "寒冬飞雪";
                pool = new string[] { "PKC_Snorunt", "PKC_Lapras", "PKC_Glaceon", "PKC_Beldum", "PKC_Larvitar" };
            }

            int spawnNum = Rand.RangeInclusive(2, 3);
            List<string> labels = new List<string>();
            Pawn firstSpawned = null;
            for (int i = 0; i < spawnNum; i++)
            {
                string defName = pool[Rand.Range(0, pool.Length)];
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed(defName, false);
                if (kind == null) continue;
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
                    if (firstSpawned == null) firstSpawned = p;
                    labels.Add(p.LabelShortCap);
                }
            }

            if (labels.Count > 0 && firstSpawned != null)
            {
                PKC_UI.Message(string.Format("季节生态迁徙（{0}）：一群【{1}】乘着季风漫步进入营地边缘栖息。",
                    seasonLabel, string.Join("、", labels.ToArray())), new LookTargets(firstSpawned), MessageTypeDefOf.PositiveEvent, false);
            }
        }
    }

    // ==================== 3. 大地图「飞空术空投补给」&「瞬间移动撤离」 ====================

    public static class PokemonWorldLogisticsHelper
    {
        public static List<Caravan> GetPlayerCaravans()
        {
            List<Caravan> res = new List<Caravan>();
            World world = Find.World;
            WorldObjectsHolder worldObjects = world != null ? world.worldObjects : null;
            if (worldObjects == null) return res;
            List<Caravan> list = worldObjects.Caravans;
            for (int i = 0; i < list.Count; i++)
            {
                Caravan c = list[i];
                if (c != null && !c.Destroyed && c.IsPlayerControlled && c.PawnsListForReading != null && c.PawnsListForReading.Count > 0)
                {
                    res.Add(c);
                }
            }
            return res;
        }

        public static Pawn FindFlyCarrier(Map map)
        {
            if (map == null) return null;
            List<Pawn> list = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p == null || p.Dead || p.Downed) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp != null && cp.EffectiveLevel >= 30 && (cp.HasType("飞行") || cp.HasType("龙")))
                {
                    return p;
                }
            }
            return null;
        }

        public static Pawn FindTeleportPsychic(Map map, Caravan car)
        {
            if (map != null)
            {
                List<Pawn> list = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < list.Count; i++)
                {
                    Pawn p = list[i];
                    if (p == null || p.Dead || p.Downed) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null && cp.EffectiveLevel >= 30 && cp.HasType("超能力")) return p;
                }
            }
            if (car != null && car.PawnsListForReading != null)
            {
                List<Pawn> mems = car.PawnsListForReading;
                for (int i = 0; i < mems.Count; i++)
                {
                    Pawn p = mems[i];
                    if (p == null || p.Dead || p.Downed) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null && cp.EffectiveLevel >= 30 && cp.HasType("超能力")) return p;
                }
            }
            return null;
        }

        public static void OpenFlyAirdropMenu(Map map, Pawn preferredCourier = null)
        {
            if (map == null) return;
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            int now = Find.TickManager.TicksGame;
            if (gc != null && now < gc.nextFlyAirdropTick)
            {
                float hrs = (gc.nextFlyAirdropTick - now) / 2500f;
                PKC_UI.Message(string.Format("飞空术长途体能冷却中（还需 {0:F1} 小时）。", hrs), MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn carrier = preferredCourier ?? FindFlyCarrier(map);
            if (carrier == null)
            {
                PKC_UI.Message("需要主基地内拥有至少 1 只 Lv.30 以上的【飞行系】或【龙系】宝可梦才能执行飞空术空投补给！", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<Caravan> cars = GetPlayerCaravans();
            if (cars.Count == 0)
            {
                PKC_UI.Message("大地图当前没有在途的己方远征商队，无需进行空投补给。", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < cars.Count; i++)
            {
                Caravan targetCar = cars[i];
                opts.Add(new FloatMenuOption(string.Format("【{0}】← 飞空空投「粮药急救包」（由 {1} 护送）", targetCar.Label, carrier.LabelShortCap), delegate
                {
                    ExecuteFlySupplyBundle(map, targetCar, carrier, true);
                }));
                opts.Add(new FloatMenuOption(string.Format("【{0}】← 飞空空投「精灵球与树果补给」（由 {1} 护送）", targetCar.Label, carrier.LabelShortCap), delegate
                {
                    ExecuteFlySupplyBundle(map, targetCar, carrier, false);
                }));
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        private static void ExecuteFlySupplyBundle(Map map, Caravan car, Pawn carrier, bool foodMedBundle)
        {
            if (map == null || car == null || car.Destroyed) return;
            List<Thing> transferred = new List<Thing>();

            if (foodMedBundle)
            {
                TakeFromMapForCaravan(map, new string[] { "PKC_DriedRation", "PKC_BerryVitalityDrink", "PKC_SitrusBerry", "PKC_OranBerry", "MealSurvivalPack", "Pemmican" }, 12, car, transferred);
                TakeFromMapForCaravan(map, new string[] { "PKC_Potion", "PKC_SuperPotion", "PKC_AntidoteSerum", "MedicineIndustrial", "MedicineHerbal" }, 4, car, transferred);
            }
            else
            {
                TakeFromMapForCaravan(map, new string[] { "PKC_UltraBall", "PKC_GreatBall", "PKC_PokeBall" }, 8, car, transferred);
                TakeFromMapForCaravan(map, new string[] { "PKC_SitrusBerry", "PKC_OranBerry" }, 6, car, transferred);
            }

            if (transferred.Count == 0)
            {
                PKC_UI.Message("基地仓库内当前没有足够的可空投物资（干粮/树果/药品或精灵球）。", MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (GameComponent_RimPoke.Instance != null)
            {
                GameComponent_RimPoke.Instance.nextFlyAirdropTick = Find.TickManager.TicksGame + 30000;
            }
            if (carrier != null && carrier.Spawned && carrier.Map == map)
            {
                FleckMaker.ThrowDustPuffThick(carrier.Position.ToVector3Shifted(), map, 2.0f, new Color(0.62f, 0.92f, 1.0f));
                PKC_UI.ThrowText(carrier.Position.ToVector3Shifted(), map, "飞空术·驰援空投!", new Color(0.55f, 0.95f, 1.0f), 2.5f);
            }
            PKC_UI.Message(string.Format("飞空术快速后勤！【{0}】腾空而起，向大地图商队【{1}】精准空投了 {2} 批补给物资！",
                carrier != null ? carrier.LabelShortCap : "飞行伙伴", car.Label, transferred.Count),
                new GlobalTargetInfo(car), MessageTypeDefOf.PositiveEvent, false);
        }

        private static void TakeFromMapForCaravan(Map map, string[] candidateDefNames, int maxTotal, Caravan car, List<Thing> outList)
        {
            if (map == null || car == null || maxTotal <= 0) return;
            int remaining = maxTotal;
            for (int di = 0; di < candidateDefNames.Length && remaining > 0; di++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamed(candidateDefNames[di], false);
                if (td == null || map.listerThings == null) continue;
                List<Thing> piles = new List<Thing>(map.listerThings.ThingsOfDef(td));
                for (int pi = 0; pi < piles.Count && remaining > 0; pi++)
                {
                    Thing t = piles[pi];
                    if (t == null || t.Destroyed || !t.Spawned || t.IsForbidden(Faction.OfPlayer) || t.stackCount <= 0) continue;
                    int take = Math.Min(remaining, t.stackCount);
                    Thing split = t.SplitOff(take);
                    CaravanInventoryUtility.GiveThing(car, split);
                    outList.Add(split);
                    remaining -= take;
                }
            }
        }

        public static void OpenTeleportRecallMenu(Map map, Pawn preferredPsychic = null)
        {
            if (map == null) return;
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            int now = Find.TickManager.TicksGame;
            if (gc != null && now < gc.nextTeleportRecallTick)
            {
                float hrs = (gc.nextTeleportRecallTick - now) / 2500f;
                PKC_UI.Message(string.Format("瞬间移动空间共振恢复中（还需 {0:F1} 小时）。", hrs), MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<Caravan> cars = GetPlayerCaravans();
            if (cars.Count == 0)
            {
                PKC_UI.Message("大地图当前没有在途的己方商队。", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < cars.Count; i++)
            {
                Caravan targetCar = cars[i];
                Pawn psi = preferredPsychic ?? FindTeleportPsychic(map, targetCar);
                if (psi != null)
                {
                    opts.Add(new FloatMenuOption(string.Format("【{0}】→ 瞬间移动紧急撤回基地（由 {1} 引导）", targetCar.Label, psi.LabelShortCap), delegate
                    {
                        ExecuteTeleportRecall(map, targetCar, psi);
                    }));
                }
                else
                {
                    opts.Add(new FloatMenuOption(string.Format("【{0}】需要营地或该商队含 Lv.30+ 超能力系伙伴", targetCar.Label), null));
                }
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        private static void ExecuteTeleportRecall(Map homeMap, Caravan car, Pawn psi)
        {
            if (homeMap == null || car == null || car.Destroyed) return;
            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(homeMap);
            List<Pawn> members = new List<Pawn>(car.PawnsListForReading);
            string carName = car.Label;

            for (int i = 0; i < members.Count; i++)
            {
                Pawn m = members[i];
                if (m == null) continue;
                car.RemovePawn(m);
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(dropSpot, homeMap, 5, null);
                GenSpawn.Spawn(m, loc, homeMap, WipeMode.Vanish);
                FleckMaker.ThrowLightningGlow(loc.ToVector3Shifted(), homeMap, 1.5f);
            }
            if (!car.Destroyed)
            {
                car.Destroy();
            }

            if (GameComponent_RimPoke.Instance != null)
            {
                GameComponent_RimPoke.Instance.nextTeleportRecallTick = Find.TickManager.TicksGame + 60000;
            }

            SoundDef tpSnd = DefDatabase<SoundDef>.GetNamed("PsychicSootheGlobal", false);
            if (tpSnd != null) tpSnd.PlayOneShotOnCamera(homeMap);
            PKC_UI.ThrowText(dropSpot.ToVector3Shifted(), homeMap, "瞬间移动·全员撤回!", new Color(0.85f, 0.55f, 1.0f), 2.8f);
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("瞬间移动紧急撤回成功！"),
                PKC_L10n.Display(string.Format("在超能力伙伴【{0}】的精神坐标牵引下，野外远征商队【{1}】连同全部随身物资共 {2} 名成员已瞬间安全返回主基地！",
                    psi != null ? psi.LabelShortCap : "超能力伙伴", carName, members.Count)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, homeMap, false),
                null, null, null, null
            );
        }
    }

    // ==================== 4. 联盟外交：战俘移交 & 护林员空降增援 ====================

    public static class PokemonLeagueDiplomacyHelper
    {
        public static void OpenHandoverPrisonerMenu(Map map, Thing sourceBuilding)
        {
            if (map == null || map.mapPawns == null) return;
            List<Pawn> prisoners = map.mapPawns.PrisonersOfColonySpawned;
            if (prisoners == null || prisoners.Count == 0)
            {
                PKC_UI.Message("当前殖民地监狱内没有可供移交的俘虏。", sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < prisoners.Count; i++)
            {
                Pawn pris = prisoners[i];
                if (pris == null || pris.Dead) continue;
                bool isVillainFaction = pris.Faction != null && pris.Faction.def != null && (
                    pris.Faction.def == PokemonDefOf.PKC_Faction_Rocket
                    || pris.Faction.def == PokemonDefOf.PKC_Faction_Magma
                    || pris.Faction.def == PokemonDefOf.PKC_Faction_Aqua
                    || pris.Faction.def == PokemonDefOf.PKC_Faction_Galactic);

                string facTitle = pris.Faction != null ? pris.Faction.Name : "在野掠夺者";
                string rewardHint = isVillainFaction ? "悬赏：好感+18 / 白银×400 / 高级球×2 / 糖果×1" : "悬赏：好感+12 / 白银×250 / 超级球×2";
                opts.Add(new FloatMenuOption(string.Format("移交【{0}】（{1}）→ {2}", pris.LabelShortCap, facTitle, rewardHint), delegate
                {
                    ExecuteHandoverPrisoner(map, pris, isVillainFaction, sourceBuilding);
                }));
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        private static void ExecuteHandoverPrisoner(Map map, Pawn pris, bool isVillainFaction, Thing sourceBuilding)
        {
            if (map == null || pris == null || pris.Destroyed) return;
            string pLabel = pris.LabelShortCap;
            if (pris.Spawned)
            {
                FleckMaker.ThrowDustPuffThick(pris.Position.ToVector3Shifted(), map, 2.0f, new Color(0.55f, 0.85f, 1.0f));
                pris.DeSpawn(DestroyMode.Vanish);
            }

            List<Thing> rewards = new List<Thing>();
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
            silver.stackCount = isVillainFaction ? 400 : 250;
            rewards.Add(silver);

            ThingDef ballDef = isVillainFaction ? PokemonDefOf.PKC_UltraBall : PokemonDefOf.PKC_GreatBall;
            if (ballDef != null)
            {
                Thing balls = ThingMaker.MakeThing(ballDef, null);
                balls.stackCount = 2;
                rewards.Add(balls);
            }
            if (isVillainFaction && PokemonDefOf.PKC_RareCandy != null)
            {
                Thing rc = ThingMaker.MakeThing(PokemonDefOf.PKC_RareCandy, null);
                rc.stackCount = 1;
                rewards.Add(rc);
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropSpot, map, rewards, 110, false, false, true, false, false, Faction.OfPlayer);

            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            Faction leagueFac = gc != null ? gc.GetLeagueFaction() : null;
            int gw = isVillainFaction ? 18 : 12;
            string gwText = "";
            if (leagueFac != null)
            {
                leagueFac.TryAffectGoodwillWith(Faction.OfPlayer, gw, true, true, null, null);
                gwText = string.Format("\n【{0}】友好度 +{1}！", leagueFac.Name, gw);
            }
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("战俘移交悬赏送达！"),
                PKC_L10n.Display(string.Format("宝可梦联盟护林员接收并押解了俘虏【{0}】！{1}\n\n联盟悬赏白银与精灵球补给已空投至营地信标区域。", pLabel, gwText)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
        }

        public static void TryCallLeagueReinforcements(Map map, Thing sourceBuilding)
        {
            if (map == null) return;
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            if (gc == null) return;

            int now = Find.TickManager.TicksGame;
            if (now < gc.nextLeagueReinforceTick)
            {
                float days = (gc.nextLeagueReinforceTick - now) / 60000f;
                PKC_UI.Message(string.Format("联盟护林员增援调度冷却中（还需 {0:F1} 天）。", days), sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }

            Faction leagueFac = gc.GetLeagueFaction();
            if (leagueFac == null)
            {
                PKC_UI.Message("当前世界未生成「宝可梦联盟护林员」派系，无法呼叫联盟支援。", sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (leagueFac.HostileTo(Faction.OfPlayer))
            {
                PKC_UI.Message("你与宝可梦联盟目前处于敌对关系，对方拒绝空降增援！", sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (leagueFac.PlayerGoodwill < 40 && gc.clearedLeagueStages.Count < 2)
            {
                PKC_UI.Message("需要「宝可梦联盟护林员」好感度 ≥ 40，或在地区联赛通关 ≥ 2 场后方可呼叫紧急空降增援。", sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (leagueFac.PlayerGoodwill >= 60)
            {
                leagueFac.TryAffectGoodwillWith(Faction.OfPlayer, -15, true, true, null, null);
            }
            else if (!ConsumeMapSilver(map, 150))
            {
                PKC_UI.Message("需要盟友高好感（≥60）或从基地仓库支付 150 白银运输费方可呼叫空降增援。", sourceBuilding, MessageTypeDefOf.RejectInput, false);
                return;
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            List<Pawn> spawned = new List<Pawn>();
            PawnKindDef guardKind = DefDatabase<PawnKindDef>.GetNamed("Town_Guard", false);
            string[] pokeKinds = new string[] { "PKC_Arcanine", "PKC_Lucario", "PKC_Gardevoir", "PKC_Dragonite" };

            for (int i = 0; i < 3 && guardKind != null; i++)
            {
                PawnGenerationRequest greq = new PawnGenerationRequest(
                    guardKind, leagueFac, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, true, 1f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn ranger = PawnGenerator.GeneratePawn(greq);
                if (ranger != null) spawned.Add(ranger);
            }

            for (int i = 0; i < 3; i++)
            {
                PawnKindDef pkDef = DefDatabase<PawnKindDef>.GetNamed(pokeKinds[Rand.Range(0, pokeKinds.Length)], false);
                if (pkDef == null) continue;
                PawnGenerationRequest preq = new PawnGenerationRequest(
                    pkDef, leagueFac, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn partner = PawnGenerator.GeneratePawn(preq);
                if (partner != null)
                {
                    CompPokemon cp = partner.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.level = Rand.RangeInclusive(48, 55);
                        cp.SyncLevelGrowthHediff(partner);
                        cp.SyncLearnedAbilities(partner, false);
                    }
                    spawned.Add(partner);
                }
            }

            if (spawned.Count == 0) return;

            List<Thing> dropList = new List<Thing>();
            for (int i = 0; i < spawned.Count; i++) dropList.Add(spawned[i]);
            DropPodUtility.DropThingsNear(dropSpot, map, dropList, 110, false, false, true, false, false, leagueFac);
            LordMaker.MakeNewLord(leagueFac, new LordJob_AssistColony(leagueFac, dropSpot), map, spawned);

            gc.nextLeagueReinforceTick = now + 180000;
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("联盟护林员空降增援抵达！"),
                PKC_L10n.Display(string.Format("宝可梦联盟响应了你的紧急求援！{0} 名精锐护林员与王牌搭档宝可梦已乘空投舱降落营地，立即协助清剿来犯之敌！", spawned.Count)),
                LetterDefOf.PositiveEvent,
                new TargetInfo(dropSpot, map, false),
                null, null, null, null
            );
        }

        private static bool ConsumeMapSilver(Map map, int amount)
        {
            if (map == null || amount <= 0 || map.listerThings == null) return false;
            List<Thing> piles = new List<Thing>(map.listerThings.ThingsOfDef(ThingDefOf.Silver));
            int total = 0;
            for (int i = 0; i < piles.Count; i++)
            {
                if (piles[i] != null && !piles[i].Destroyed && !piles[i].IsForbidden(Faction.OfPlayer)) total += piles[i].stackCount;
            }
            if (total < amount) return false;
            int rem = amount;
            for (int i = 0; i < piles.Count && rem > 0; i++)
            {
                Thing t = piles[i];
                if (t == null || t.Destroyed || t.IsForbidden(Faction.OfPlayer) || t.stackCount <= 0) continue;
                int take = Math.Min(rem, t.stackCount);
                t.SplitOff(take).Destroy(DestroyMode.Vanish);
                rem -= take;
            }
            return true;
        }
    }
}
