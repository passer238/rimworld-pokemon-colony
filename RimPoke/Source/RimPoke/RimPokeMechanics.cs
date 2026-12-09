using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace RimPoke
{
    public static class RimPokeMechanics
    {
        // ==================== 8 大跨属性营地双人组合 ====================
        // 使用轻量静态时间戳缓存（仅运行时缓存，不污染存档 Scribe）
        private static readonly Dictionary<int, int> nextCalmTick = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> nextOreScanTick = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> nextQualityPolishTick = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> nextSparTick = new Dictionary<int, int>();
        private static readonly HashSet<int> spottedOreThingIds = new HashSet<int>();
        private static readonly HashSet<int> polishedQualityItemIds = new HashSet<int>();
        private static readonly HashSet<int> initializedMapPolishIds = new HashSet<int>();
        private static readonly HashSet<int> pickpocketedTargetIds = new HashSet<int>();

        public static void ResetRuntimeState()
        {
            nextCalmTick.Clear();
            nextOreScanTick.Clear();
            nextQualityPolishTick.Clear();
            nextSparTick.Clear();
            spottedOreThingIds.Clear();
            polishedQualityItemIds.Clear();
            initializedMapPolishIds.Clear();
            pickpocketedTargetIds.Clear();
        }

        public static List<string> GetActiveSynergies(Pawn pawn, CompPokemon comp)
        {
            List<string> result = new List<string>();
            if (pawn == null || comp == null || pawn.Map == null || pawn.Dead || pawn.Downed || pawn.Faction != Faction.OfPlayer)
            {
                return result;
            }
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics)
            {
                return result;
            }

            Map map = pawn.Map;
            Room myRoom = pawn.GetRoom(RegionType.Set_Passable);
            bool indoors = myRoom != null && !myRoom.PsychologicallyOutdoors;

            List<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            List<CompPokemon> nearby = new List<CompPokemon>();
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn other = allies[i];
                if (other == null || other == pawn || other.Dead || other.Downed) continue;
                CompPokemon ocp = other.TryGetComp<CompPokemon>();
                if (ocp == null) continue;
                bool closeDist = other.Position.DistanceToSquared(pawn.Position) <= 72.25f; // 8.5 格
                bool sameRoom = indoors && other.GetRoom(RegionType.Set_Passable) == myRoom;
                if (closeDist || sameRoom)
                {
                    nearby.Add(ocp);
                }
            }
            if (nearby.Count == 0)
            {
                return result;
            }

            TryAddPairSynergy(comp, nearby, "水", "草", "生态丰收", result);
            TryAddPairSynergy(comp, nearby, "火", "钢", "精工锻造", result);
            TryAddPairSynergy(comp, nearby, "电", "超能力", "量子科研", result);
            TryAddPairSynergy(comp, nearby, "妖精", "超能力", "精灵中心圣域", result);
            TryAddPairSynergy(comp, nearby, "幽灵", "恶", "暗夜铁狱", result);
            TryAddPairSynergy(comp, nearby, "地面", "岩石", "深井矿业", result);
            TryAddPairSynergy(comp, nearby, "冰", "水", "极地恒温冷链", result);
            TryAddPairSynergy(comp, nearby, "飞行", "龙", "制空防线", result);
            return result;
        }

        private static void TryAddPairSynergy(CompPokemon self, List<CompPokemon> partners, string typeA, string typeB, string label, List<string> targetList)
        {
            bool selfHasA = self.HasType(typeA);
            bool selfHasB = self.HasType(typeB);
            if (!selfHasA && !selfHasB) return;

            for (int i = 0; i < partners.Count; i++)
            {
                CompPokemon p = partners[i];
                if ((selfHasA && p.HasType(typeB)) || (selfHasB && p.HasType(typeA)))
                {
                    if (!targetList.Contains(label)) targetList.Add(label);
                    return;
                }
            }
        }

        public static bool HasSynergy(Pawn pawn, CompPokemon comp, string synergyName)
        {
            if (string.IsNullOrEmpty(synergyName)) return false;
            List<string> list = GetActiveSynergies(pawn, comp);
            return list.Contains(synergyName);
        }

        public static string FormatActiveSynergiesBadge(Pawn pawn, CompPokemon comp)
        {
            List<string> list = GetActiveSynergies(pawn, comp);
            if (list.Count == 0) return "";
            return string.Join(" · ", list.ToArray());
        }

        public static float GetCampWorkSynergyMultiplier(Pawn pawn, CompPokemon comp, int taskKind)
        {
            if (pawn == null || comp == null || pawn.Map == null) return 1.0f;
            float mult = PokemonWorkHelper.GetNightOrWeatherWorkMultiplier(comp, pawn.Map);
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics) return mult;

            List<string> syn = GetActiveSynergies(pawn, comp);
            if ((taskKind == JobGiver_PokemonCampWork.TaskHarvest || taskKind == JobGiver_PokemonCampWork.TaskSow
                || taskKind == JobGiver_PokemonCampWork.TaskForage) && syn.Contains("生态丰收"))
            {
                mult *= 1.35f;
            }
            if ((taskKind == JobGiver_PokemonCampWork.TaskWorkTable || taskKind == JobGiver_PokemonCampWork.TaskBuild)
                && syn.Contains("精工锻造"))
            {
                mult *= 1.35f;
            }
            if (taskKind == JobGiver_PokemonCampWork.TaskResearch && syn.Contains("量子科研"))
            {
                mult *= 1.45f;
            }
            if ((taskKind == JobGiver_PokemonCampWork.TaskMine || taskKind == JobGiver_PokemonCampWork.TaskRepair)
                && syn.Contains("深井矿业"))
            {
                mult *= 1.35f;
            }
            if (syn.Contains("暗夜铁狱"))
            {
                int hr = GenLocalDate.HourInteger(pawn.Map);
                if (hr < 6 || hr >= 19) mult *= 1.15f;
            }
            return mult;
        }

        // ==================== 全 18 属性本土化生存生态核心心跳 ====================

        public static void TickAttributeColonyEcology(Pawn pawn, CompPokemon comp, int now)
        {
            if (pawn == null || comp == null || pawn.Map == null || pawn.Dead || pawn.Downed) return;
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics) return;

            Map map = pawn.Map;
            List<string> activeSynergies = GetActiveSynergies(pawn, comp);
            if (activeSynergies.Count > 0 && PokemonDefOf.PKC_WorkshopSynergyBuff != null
                && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_WorkshopSynergyBuff) == null)
            {
                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_WorkshopSynergyBuff, pawn, null), null, null, null);
            }

            // 1. 火系：寒潮/极冬活体暖炉（维持约 21°C）+ 酷暑耐受清除过热
            if (comp.HasType("火"))
            {
                Room room = pawn.GetRoom(RegionType.Set_Passable);
                if (room != null && !room.PsychologicallyOutdoors && room.Temperature < 21f)
                {
                    GameConditionDef coldSnapDef = DefDatabase<GameConditionDef>.GetNamed("ColdSnap", false);
                    bool inColdSnap = coldSnapDef != null && map.gameConditionManager != null && map.gameConditionManager.ConditionIsActive(coldSnapDef);
                    GenTemperature.PushHeat(pawn.Position, map, inColdSnap ? 34f : 18f);
                }
                RemoveHediffIfPresent(pawn, HediffDefOf.Heatstroke);
            }

            // 2. 冰系：无电活体冷库（封闭室维持 -6°C，极地恒温冷链维持 -8°C）+ 极寒免疫
            if (comp.HasType("冰"))
            {
                Room iceRoom = pawn.GetRoom(RegionType.Set_Passable);
                bool coldChain = activeSynergies.Contains("极地恒温冷链");
                float targetCold = coldChain ? -8f : -6f;
                if (iceRoom != null && !iceRoom.PsychologicallyOutdoors && iceRoom.Temperature > targetCold)
                {
                    GenTemperature.PushHeat(pawn.Position, map, coldChain ? -52f : -28f);
                }
                RemoveHediffIfPresent(pawn, HediffDefOf.Hypothermia);
            }

            // 3. 水系：雨天效率与自愈 + 旱地微气候湿润作物
            if (comp.HasType("水"))
            {
                if (map.weatherManager != null && map.weatherManager.RainRate > 0.1f)
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 6f);
                }
                BoostNearbyCropsAndHumidity(pawn, map, 4.5f, 0.025f, false);
            }

            // 4. 草系：生长滋润 + 丰壤沃土化（逐步升级 Soil/Gravel -> SoilRich）
            if (comp.HasType("草"))
            {
                bool hasCompost = HasNearbyBuilding(pawn.Position, map, PokemonDefOf.PKC_CompostBin, 8.5f);
                bool harvestPair = activeSynergies.Contains("生态丰收");
                float enrichChance = hasCompost || harvestPair ? 0.28f : 0.12f;
                BoostNearbyCropsAndHumidity(pawn, map, 4.0f, 0.022f, Rand.Chance(enrichChance));
            }

            // 5. 电系：太阳耀斑（SolarFlare）期间守在恢复机/医疗舱旁持续生物静电急救
            if (comp.HasType("电"))
            {
                GameConditionDef solarFlare = DefDatabase<GameConditionDef>.GetNamed("SolarFlare", false);
                bool flareActive = solarFlare != null && map.gameConditionManager != null && map.gameConditionManager.ConditionIsActive(solarFlare);
                if (flareActive && IsNearMedicalOrPowerHub(pawn.Position, map, 6.0f))
                {
                    int pulseHealed = 0;
                    foreach (IntVec3 ec in GenRadial.RadialCellsAround(pawn.Position, 6.0f, true))
                    {
                        if (!ec.InBounds(map)) continue;
                        List<Thing> etl = ec.GetThingList(map);
                        for (int i = 0; i < etl.Count; i++)
                        {
                            Pawn ally = etl[i] as Pawn;
                            if (ally == null || ally.Dead || ally.Faction != Faction.OfPlayer) continue;
                            Projectile_PokemonMove.HealPawnWoundsStatic(ally, 10f);
                            CureBattleStrainWithReward(ally, pawn);
                            CompPokemon acp = ally.TryGetComp<CompPokemon>();
                            if (acp != null) acp.RemoveNegativeStatusHediff(ally);
                            pulseHealed++;
                        }
                    }
                    if (pulseHealed > 0)
                    {
                        FleckMaker.ThrowLightningGlow(pawn.Position.ToVector3Shifted(), map, 1.5f);
                        PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), map, "生物静电·耀斑急救!", new Color(0.55f, 0.90f, 1.0f), 2.1f);
                    }
                }
            }

            // 6. 毒系：中和周边中毒者体内毒性积累
            if (comp.HasType("毒"))
            {
                foreach (IntVec3 pc in GenRadial.RadialCellsAround(pawn.Position, 5.0f, true))
                {
                    if (!pc.InBounds(map)) continue;
                    List<Thing> ptl = pc.GetThingList(map);
                    for (int i = 0; i < ptl.Count; i++)
                    {
                        Pawn ally = ptl[i] as Pawn;
                        if (ally == null || ally.Dead || ally.Faction != Faction.OfPlayer || ally.health == null || ally.health.hediffSet == null) continue;
                        Hediff tox = ally.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                        if (tox != null && tox.Severity > 0.01f)
                        {
                            tox.Severity = Math.Max(0f, tox.Severity - 0.08f);
                            if (tox.Severity <= 0.005f) ally.health.RemoveHediff(tox);
                        }
                    }
                }
            }

            // 7. 超能力系：手术病床护航 + 抗精神崩溃/抵消心灵低语
            if (comp.HasType("超能力") || comp.HasType("妖精"))
            {
                bool isSanctuary = activeSynergies.Contains("精灵中心圣域");
                float medRad = isSanctuary ? 8.0f : 5.5f;
                float sootheRad = isSanctuary ? 12.0f : 9.0f;
                bool hasPsychic = comp.HasType("超能力");
                bool isMedicalType = hasPsychic || comp.HasType("妖精");

                if (isMedicalType)
                {
                    foreach (IntVec3 mc in GenRadial.RadialCellsAround(pawn.Position, medRad, true))
                    {
                        if (!mc.InBounds(map)) continue;
                        List<Thing> mtl = mc.GetThingList(map);
                        for (int i = 0; i < mtl.Count; i++)
                        {
                            Pawn patient = mtl[i] as Pawn;
                            if (patient == null || patient.Dead || patient.Faction != Faction.OfPlayer || !patient.InBed()) continue;
                            BoostPatientRecoveryAndImmunity(patient, isSanctuary ? 0.048f : 0.025f);
                        }
                    }
                }

                bool droneActive = map.gameConditionManager != null && map.gameConditionManager.ConditionIsActive(GameConditionDefOf.PsychicDrone);
                IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn col = cols[i];
                    if (col == null || col.Dead) continue;
                    if (col.Position.DistanceToSquared(pawn.Position) > sootheRad * sootheRad) continue;

                    if (PokemonDefOf.PKC_Thought_PsychicSoothe != null
                        && col.needs != null && col.needs.mood != null
                        && col.needs.mood.thoughts != null && col.needs.mood.thoughts.memories != null
                        && (col.needs.mood.CurLevelPercentage < 0.35f || droneActive))
                    {
                        col.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PsychicSoothe, null, null);
                    }

                    if (col.InMentalState && col.mindState != null && col.mindState.mentalStateHandler != null
                        && comp.friendship >= 120)
                    {
                        int nCalm;
                        if (!nextCalmTick.TryGetValue(col.thingIDNumber, out nCalm) || now >= nCalm)
                        {
                            nextCalmTick[col.thingIDNumber] = now + 15000;
                            col.mindState.mentalStateHandler.Reset();
                            FleckMaker.ThrowLightningGlow(col.Position.ToVector3Shifted(), map, 1.4f);
                            PKC_UI.ThrowText(col.Position.ToVector3Shifted(), map, "心灵安抚·化解崩溃!", new Color(0.95f, 0.72f, 0.96f), 2.3f);
                            PKC_UI.Message(string.Format("心灵守护！【{0}】温柔安抚了情绪崩溃的 {1}，使其重拾理智！",
                                pawn.LabelShortCap, col.LabelShortCap), col, MessageTypeDefOf.PositiveEvent, false);
                        }
                    }
                }
            }

            // 8. 妖精系：萌系羁绊感化降低囚犯抵抗值
            if (comp.HasType("妖精"))
            {
                List<Pawn> prisoners = map.mapPawns.PrisonersOfColonySpawned;
                for (int i = 0; i < prisoners.Count; i++)
                {
                    Pawn pris = prisoners[i];
                    if (pris == null || pris.Dead || pris.Downed || pris.guest == null) continue;
                    if (pris.Position.DistanceToSquared(pawn.Position) > 64f) continue; // 8 格
                    if (pris.guest.resistance > 0.1f)
                    {
                        float drop = Rand.Range(0.35f, 0.65f);
                        pris.guest.resistance = Math.Max(0f, pris.guest.resistance - drop);
                        if (Rand.Chance(0.4f))
                        {
                            PKC_UI.ThrowText(pris.Position.ToVector3Shifted(), map, string.Format("萌系感化 抵抗-{0:F1}", drop), new Color(1.0f, 0.72f, 0.88f), 1.8f);
                        }
                    }
                }
            }

            // 9. 幽灵 / 恶系：监狱周边震慑压制（暗夜铁狱半径 12 格）并制止越狱
            if (comp.HasType("幽灵") || comp.HasType("恶"))
            {
                float prisonRad = activeSynergies.Contains("暗夜铁狱") ? 12.0f : 8.0f;
                List<Pawn> prisoners = map.mapPawns.PrisonersOfColonySpawned;
                for (int i = 0; i < prisoners.Count; i++)
                {
                    Pawn pris = prisoners[i];
                    if (pris == null || pris.Dead || pris.Position.DistanceToSquared(pawn.Position) > prisonRad * prisonRad) continue;
                    if (PokemonDefOf.PKC_PrisonDeterrence != null && pris.health != null && pris.health.hediffSet != null
                        && pris.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_PrisonDeterrence) == null)
                    {
                        pris.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_PrisonDeterrence, pris, null), null, null, null);
                    }
                    if (pris.InMentalState && pris.MentalStateDef != null && pris.MentalStateDef.defName == "PrisonBreak"
                        && pris.mindState != null && pris.mindState.mentalStateHandler != null)
                    {
                        pris.mindState.mentalStateHandler.Reset();
                        PKC_UI.ThrowText(pris.Position.ToVector3Shifted(), map, "暗夜威慑·制止越狱!", new Color(0.75f, 0.45f, 0.95f), 2.4f);
                        PKC_UI.Message(string.Format("暗夜狱警震慑！{0} 及时压制并平息了囚犯 {1} 的越狱图谋！",
                            pawn.LabelShortCap, pris.LabelShortCap), pris, MessageTypeDefOf.NeutralEvent, false);
                    }
                }
            }

            // 10. 钢 / 地面 / 波导系：矿脉波导探测 + 深岩震虫
            string sk = (comp.Props.speciesKey ?? "").ToLowerInvariant();
            bool isAuraSensor = sk == "lucario" || sk == "riolu" || sk == "metagross" || sk == "probopass" || sk == "magnezone";
            if (comp.HasType("钢") || comp.HasType("地面") || isAuraSensor)
            {
                int nOre;
                if (!nextOreScanTick.TryGetValue(pawn.thingIDNumber, out nOre))
                {
                    nextOreScanTick[pawn.thingIDNumber] = now + Rand.Range(6000, 12000);
                }
                else if (now >= nOre)
                {
                    nextOreScanTick[pawn.thingIDNumber] = now + (activeSynergies.Contains("深井矿业") ? 12000 : 18000);
                    TryScanHiddenMineralVein(pawn, map);
                }
            }

            if (comp.HasType("地面") && PokemonDefOf.PKC_Intimidated != null)
            {
                foreach (IntVec3 gc in GenRadial.RadialCellsAround(pawn.Position, 10.0f, true))
                {
                    if (!gc.InBounds(map)) continue;
                    List<Thing> gtl = gc.GetThingList(map);
                    for (int i = 0; i < gtl.Count; i++)
                    {
                        Pawn bug = gtl[i] as Pawn;
                        if (bug != null && !bug.Dead && !bug.Downed && bug.RaceProps != null && bug.RaceProps.Insect
                            && GenHostility.HostileTo(pawn, bug)
                            && bug.health != null && bug.health.hediffSet != null
                            && bug.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) == null)
                        {
                            bug.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Intimidated, bug, null), null, null, null);
                        }
                    }
                }
            }

            // 10b. 虫系：信息素干扰周围 9 格内敌对虫族（减速迟缓与威压）
            if (comp.HasType("虫") && PokemonDefOf.PKC_Paralysis != null)
            {
                foreach (IntVec3 bc in GenRadial.RadialCellsAround(pawn.Position, 9.0f, true))
                {
                    if (!bc.InBounds(map)) continue;
                    List<Thing> btl = bc.GetThingList(map);
                    for (int i = 0; i < btl.Count; i++)
                    {
                        Pawn bug = btl[i] as Pawn;
                        if (bug != null && !bug.Dead && !bug.Downed && bug.RaceProps != null && bug.RaceProps.Insect
                            && bug.TryGetComp<CompPokemon>() == null
                            && GenHostility.HostileTo(pawn, bug)
                            && bug.health != null && bug.health.hediffSet != null
                            && bug.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) == null)
                        {
                            bug.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Paralysis, bug, null), null, null, null);
                        }
                    }
                }
            }

            // 11. 钢系 / 超能力系：工坊极品/大师品控助工抛光
            if (comp.HasType("钢") || comp.HasType("超能力"))
            {
                EnsureMapExistingQualityItemsRecorded(map);
                int nQual;
                if (!nextQualityPolishTick.TryGetValue(pawn.thingIDNumber, out nQual) || now >= nQual)
                {
                    if (TryPolishNewlyCraftedItem(pawn, map, activeSynergies.Contains("精工锻造")))
                    {
                        nextQualityPolishTick[pawn.thingIDNumber] = now + 9000;
                    }
                    else
                    {
                        nextQualityPolishTick[pawn.thingIDNumber] = now + 1500;
                    }
                }
            }

            // 12. 格斗系：近距离切磋陪练增殖民者 Melee 经验
            if (comp.HasType("格斗"))
            {
                int nSpar;
                if (!nextSparTick.TryGetValue(pawn.thingIDNumber, out nSpar) || now >= nSpar)
                {
                    nextSparTick[pawn.thingIDNumber] = now + 3000;
                    IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                    for (int i = 0; i < cols.Count; i++)
                    {
                        Pawn col = cols[i];
                        if (col == null || col.Dead || col.Downed || col.skills == null) continue;
                        if (col.Position.DistanceToSquared(pawn.Position) <= 36f)
                        {
                            col.skills.Learn(SkillDefOf.Melee, 65f, false);
                            PKC_UI.ThrowText(col.Position.ToVector3Shifted(), map, "格斗陪练·近战+!", new Color(1.0f, 0.68f, 0.45f), 1.6f);
                            break;
                        }
                    }
                }
            }

            // 13. 龙系：领地边缘「真龙镇宅」惊退狩猎己方的野生掠食者
            if (comp.HasType("龙") && PokemonDefOf.PKC_Intimidated != null)
            {
                IReadOnlyList<Pawn> allP = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < allP.Count; i++)
                {
                    Pawn wild = allP[i];
                    if (wild == null || wild.Dead || wild.Downed || wild.Faction != null) continue;
                    if (wild.CurJobDef != JobDefOf.PredatorHunt) continue;
                    if (wild.Position.DistanceToSquared(pawn.Position) <= 484f) // 22 格
                    {
                        if (wild.jobs != null) wild.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                        if (wild.health != null && wild.health.hediffSet != null
                            && wild.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) == null)
                        {
                            wild.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Intimidated, wild, null), null, null, null);
                        }
                        PKC_UI.ThrowText(wild.Position.ToVector3Shifted(), map, "真龙镇宅·退散!", new Color(1.0f, 0.82f, 0.35f), 2.0f);
                    }
                }
            }

            // 14. 一般系：全能低耗管家 + 陪伴殖民者恢复娱乐值
            if (comp.HasType("一般"))
            {
                if (pawn.needs != null && pawn.needs.food != null)
                {
                    pawn.needs.food.CurLevel = Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + 0.015f);
                }
                IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn col = cols[i];
                    if (col == null || col.Dead || col.Downed || col.Drafted) continue;
                    if (col.needs != null && col.needs.joy != null && col.Position.DistanceToSquared(pawn.Position) <= 64f)
                    {
                        col.needs.joy.GainJoy(0.055f, JoyKindDefOf.Social);
                    }
                }
            }
        }

        // ==================== 定期副产品产出（毒血清 / 安神花粉 / 宝可梦柔丝） ====================

        public static void TickSpecialtyItemProduction(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || comp == null || pawn.Map == null || pawn.Dead || pawn.Downed) return;
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics) return;

            Map map = pawn.Map;
            if (comp.HasType("虫") && PokemonDefOf.PKC_PokemonSilk != null)
            {
                int amt = comp.Props.evolutionStage >= 2 || HasSynergy(pawn, comp, "生态丰收") ? 12 : 8;
                Thing silk = ThingMaker.MakeThing(PokemonDefOf.PKC_PokemonSilk, null);
                silk.stackCount = amt;
                GenPlace.TryPlaceThing(silk, pawn.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message(string.Format("{0} 吐丝凝聚出 {1} 份高品质【{2}】！", pawn.LabelShortCap, amt, silk.LabelCap),
                    silk, MessageTypeDefOf.PositiveEvent, false);
            }
            if (comp.HasType("毒") && PokemonDefOf.PKC_AntidoteSerum != null && Rand.Chance(0.65f))
            {
                Thing serum = ThingMaker.MakeThing(PokemonDefOf.PKC_AntidoteSerum, null);
                serum.stackCount = 1;
                GenPlace.TryPlaceThing(serum, pawn.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message(string.Format("{0} 通过生物腺体提纯出 1 支非杀生【{1}】！", pawn.LabelShortCap, serum.LabelCap),
                    serum, MessageTypeDefOf.PositiveEvent, false);
            }
            if ((comp.HasType("草") || comp.HasType("妖精")) && PokemonDefOf.PKC_CalmingPollen != null && Rand.Chance(0.55f))
            {
                Thing pollen = ThingMaker.MakeThing(PokemonDefOf.PKC_CalmingPollen, null);
                pollen.stackCount = 1;
                GenPlace.TryPlaceThing(pollen, pawn.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message(string.Format("{0} 抖落收集了 1 份芬芳【{1}】！", pawn.LabelShortCap, pollen.LabelCap),
                    pollen, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        // ==================== 恶系「巧手搜刮」击杀触发 ====================

        public static void TryDarkTypePickpocketLoot(Pawn attacker, Pawn victim, Map map)
        {
            if (attacker == null || victim == null || map == null) return;
            if (!RimPokeMod.Settings.enableAttributeColonyMechanics) return;
            if (attacker.Faction != Faction.OfPlayer || victim.Faction == null || !victim.Faction.HostileTo(Faction.OfPlayer)) return;

            CompPokemon cp = attacker.TryGetComp<CompPokemon>();
            if (cp == null || !cp.HasType("恶")) return;
            if (!victim.Dead && !victim.Downed) return;
            if (pickpocketedTargetIds.Contains(victim.thingIDNumber)) return;

            pickpocketedTargetIds.Add(victim.thingIDNumber);
            if (victim.RaceProps == null || !victim.RaceProps.Humanlike) return;

            int silverAmt = Rand.RangeInclusive(18, 45);
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
            silver.stackCount = silverAmt;
            GenPlace.TryPlaceThing(silver, victim.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));

            if (Rand.Chance(0.45f))
            {
                ThingDef extraDef = Rand.Chance(0.4f) ? PokemonDefOf.PKC_UltraBall : PokemonDefOf.PKC_GreatBall;
                if (extraDef != null)
                {
                    Thing extra = ThingMaker.MakeThing(extraDef, null);
                    extra.stackCount = 1;
                    GenPlace.TryPlaceThing(extra, victim.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
            }
            PKC_UI.ThrowText(victim.Position.ToVector3Shifted(), map, string.Format("恶系巧手·摸宝白银+{0}", silverAmt), new Color(0.78f, 0.62f, 0.98f), 2.1f);
        }

        // ==================== 轻度战斗劳损与康复回报 ====================

        public static void TryInflictBattleStrain(Pawn pawn, CompPokemon comp, bool fromHighPowerMove)
        {
            if (pawn == null || comp == null || pawn.Dead || pawn.Faction != Faction.OfPlayer) return;
            if (!RimPokeMod.Settings.enableBattleStrain) return;
            if (pawn.health == null || pawn.health.hediffSet == null) return;

            if (HasAnyBattleStrain(pawn)) return;

            float hpPct = pawn.health.summaryHealth != null ? pawn.health.summaryHealth.SummaryHealthPercent : 1.0f;
            float chance = fromHighPowerMove ? 0.035f : (hpPct < 0.45f ? 0.08f : 0f);
            if (chance <= 0f || !Rand.Chance(chance)) return;

            HediffDef pick = PokemonDefOf.PKC_Strain_Overload;
            if ((comp.HasType("飞行") || comp.HasType("格斗")) && PokemonDefOf.PKC_Strain_Wing != null)
            {
                pick = PokemonDefOf.PKC_Strain_Wing;
            }
            else if ((comp.HasType("岩石") || comp.HasType("钢") || comp.HasType("虫")) && PokemonDefOf.PKC_Strain_Shell != null)
            {
                pick = PokemonDefOf.PKC_Strain_Shell;
            }
            if (pick != null)
            {
                pawn.health.AddHediff(HediffMaker.MakeHediff(pick, pawn, null), null, null, null);
                if (pawn.Spawned && pawn.Map != null)
                {
                    PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, pick.label, new Color(0.98f, 0.72f, 0.35f), 2.0f);
                }
            }
        }

        public static bool HasAnyBattleStrain(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return false;
            return (PokemonDefOf.PKC_Strain_Wing != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Strain_Wing) != null)
                || (PokemonDefOf.PKC_Strain_Overload != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Strain_Overload) != null)
                || (PokemonDefOf.PKC_Strain_Shell != null && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Strain_Shell) != null);
        }

        public static bool CureBattleStrainWithReward(Pawn pawn, Pawn healerOrNull)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.health.hediffSet == null) return false;
            bool cured = false;
            cured |= RemoveHediffIfPresent(pawn, PokemonDefOf.PKC_Strain_Wing);
            cured |= RemoveHediffIfPresent(pawn, PokemonDefOf.PKC_Strain_Overload);
            cured |= RemoveHediffIfPresent(pawn, PokemonDefOf.PKC_Strain_Shell);
            if (!cured) return false;

            CompPokemon cp = pawn.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.AddFriendship(8);
            }

            Pawn trainerToReward = (healerOrNull != null && healerOrNull.RaceProps != null && healerOrNull.RaceProps.Humanlike && healerOrNull.skills != null)
                ? healerOrNull : null;
            if (trainerToReward == null && pawn.playerSettings != null && pawn.playerSettings.Master != null
                && !pawn.playerSettings.Master.Dead && pawn.playerSettings.Master.skills != null)
            {
                trainerToReward = pawn.playerSettings.Master;
            }
            if (trainerToReward == null && pawn.Map != null)
            {
                IReadOnlyList<Pawn> cols = pawn.Map.mapPawns.FreeColonistsSpawned;
                float bestSq = 144f; // 12 格
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn c = cols[i];
                    if (c == null || c.Dead || c.skills == null) continue;
                    float dSq = c.Position.DistanceToSquared(pawn.Position);
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        trainerToReward = c;
                    }
                }
            }
            if (trainerToReward != null && trainerToReward.skills != null)
            {
                trainerToReward.skills.Learn(SkillDefOf.Medicine, 180f, false);
            }
            if (pawn.Spawned && pawn.Map != null)
            {
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, "劳损康复·羁绊+8!", new Color(0.62f, 0.96f, 0.72f), 2.1f);
            }
            return true;
        }

        // ==================== 工具方法 ====================

        public static bool TryEnrichSoilCell(Map map, IntVec3 c)
        {
            if (map == null || !c.InBounds(map) || TerrainDefOf.SoilRich == null) return false;
            TerrainDef ter = c.GetTerrain(map);
            if (ter == null) return false;
            if (ter == TerrainDefOf.Soil || ter.defName == "Gravel")
            {
                map.terrainGrid.SetTerrain(c, TerrainDefOf.SoilRich);
                PKC_UI.ThrowText(c.ToVector3Shifted(), map, "丰壤沃土化!", new Color(0.55f, 0.95f, 0.45f), 1.8f);
                return true;
            }
            return false;
        }

        private static bool RemoveHediffIfPresent(Pawn pawn, HediffDef def)
        {
            if (pawn == null || def == null || pawn.health == null || pawn.health.hediffSet == null) return false;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (h != null)
            {
                pawn.health.RemoveHediff(h);
                return true;
            }
            return false;
        }

        private static void BoostNearbyCropsAndHumidity(Pawn pawn, Map map, float rad, float growAmt, bool tryEnrichOne)
        {
            int boosted = 0;
            bool enriched = false;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, rad, true))
            {
                if (!cell.InBounds(map)) continue;
                Plant plant = cell.GetPlant(map);
                if (plant != null && plant.def.plant != null && plant.def.plant.Sowable && !plant.Blighted && plant.Growth < 0.99f)
                {
                    plant.Growth = Mathf.Min(1f, plant.Growth + growAmt);
                    boosted++;
                }
                if (tryEnrichOne && !enriched && plant != null && plant.def.plant != null && plant.def.plant.Sowable)
                {
                    enriched = TryEnrichSoilCell(map, cell);
                }
                if (boosted >= 3 && (!tryEnrichOne || enriched)) break;
            }
            if (boosted > 0)
            {
                FleckMaker.ThrowMetaPuff(pawn.Position.ToVector3Shifted(), map);
            }
        }

        private static bool HasNearbyBuilding(IntVec3 center, Map map, ThingDef bDef, float rad)
        {
            if (bDef == null || map == null) return false;
            List<Thing> list = map.listerThings.ThingsOfDef(bDef);
            float rSq = rad * rad;
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t != null && !t.Destroyed && t.Spawned && t.Position.DistanceToSquared(center) <= rSq) return true;
            }
            return false;
        }

        private static bool IsNearMedicalOrPowerHub(IntVec3 pos, Map map, float rad)
        {
            float rSq = rad * rad;
            List<Building> allB = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < allB.Count; i++)
            {
                Building b = allB[i];
                if (b == null || b.Destroyed || !b.Spawned) continue;
                if (b.Position.DistanceToSquared(pos) > rSq) continue;
                if (b.def == PokemonDefOf.PKC_HealingMachine || b.def == PokemonDefOf.PKC_CampMedBed
                    || b.def == PokemonDefOf.PKC_AdvancedMedBed || b.def.defName == "PKC_PokeGenerator")
                {
                    return true;
                }
                Building_Bed bed = b as Building_Bed;
                if (bed != null && bed.Medical) return true;
            }
            return false;
        }

        public static void BoostPatientImmunityOnly(Pawn patient, float immunityBoost)
        {
            if (patient == null || patient.Dead || patient.health == null || patient.health.hediffSet == null || patient.health.immunity == null) return;
            List<Hediff> hl = new List<Hediff>(patient.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                HediffWithComps hwc = hl[i] as HediffWithComps;
                if (hwc != null && hwc.TryGetComp<HediffComp_Immunizable>() != null)
                {
                    ImmunityRecord rec = patient.health.immunity.GetImmunityRecord(hwc.def);
                    if (rec == null)
                    {
                        patient.health.immunity.TryAddImmunityRecord(hwc.def, hwc.def);
                        rec = patient.health.immunity.GetImmunityRecord(hwc.def);
                    }
                    if (rec != null && rec.immunity < 1.0f)
                    {
                        rec.immunity = Mathf.Min(1.0f, rec.immunity + immunityBoost);
                    }
                }
            }
        }

        public static void BoostPatientRecoveryAndImmunity(Pawn patient, float immunityBoost)
        {
            if (patient == null || patient.Dead || patient.health == null || patient.health.hediffSet == null) return;
            BoostPatientImmunityOnly(patient, immunityBoost);
            List<Hediff> hl = new List<Hediff>(patient.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                if (HediffDefOf.Anesthetic != null && hl[i].def == HediffDefOf.Anesthetic)
                {
                    hl[i].Severity = Math.Max(0f, hl[i].Severity - 0.08f);
                }
            }
            Projectile_PokemonMove.HealPawnWoundsStatic(patient, 3f);
        }

        private static void TryScanHiddenMineralVein(Pawn pawn, Map map)
        {
            Mineable bestMine = null;
            float bestSq = 324f; // 18 格
            foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 18.0f, true))
            {
                if (!c.InBounds(map)) continue;
                Building b = c.GetFirstBuilding(map);
                Mineable m = b as Mineable;
                if (m == null || m.Destroyed || m.def.building == null || m.def.building.mineableThing == null) continue;
                if (spottedOreThingIds.Contains(m.thingIDNumber)) continue;

                string oreName = m.def.building.mineableThing.defName;
                bool valuable = oreName == "Steel" || oreName == "Gold" || oreName == "Jade"
                    || oreName == "Plasteel" || oreName == "Uranium" || oreName == "Silver"
                    || oreName == "ComponentIndustrial";
                if (!valuable) continue;

                float dSq = c.DistanceToSquared(pawn.Position);
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    bestMine = m;
                }
            }
            if (bestMine != null)
            {
                spottedOreThingIds.Add(bestMine.thingIDNumber);
                FleckMaker.ThrowLightningGlow(bestMine.Position.ToVector3Shifted(), map, 2.0f);
                PKC_UI.ThrowText(bestMine.Position.ToVector3Shifted(), map, "波导探矿·" + bestMine.LabelCap, new Color(0.45f, 0.92f, 1.0f), 2.5f);
                PKC_UI.Message(string.Format("磁力波导探矿！【{0}】感应到山岩中埋藏着宝贵的【{1}】矿脉！",
                    pawn.LabelShortCap, bestMine.LabelCap), new LookTargets(bestMine), MessageTypeDefOf.PositiveEvent, false);
            }
        }

        private static void EnsureMapExistingQualityItemsRecorded(Map map)
        {
            if (map == null || initializedMapPolishIds.Contains(map.uniqueID)) return;
            initializedMapPolishIds.Add(map.uniqueID);
            List<Thing> items = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].TryGetComp<CompQuality>() != null)
                {
                    polishedQualityItemIds.Add(items[i].thingIDNumber);
                }
            }
        }

        private static bool TryPolishNewlyCraftedItem(Pawn worker, Map map, bool isMasterForge)
        {
            bool nearTable = false;
            foreach (Building_WorkTable wt in map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>())
            {
                if (wt != null && !wt.Destroyed && wt.Spawned && wt.Position.DistanceToSquared(worker.Position) <= 30.25f)
                {
                    nearTable = true;
                    break;
                }
            }
            if (!nearTable) return false;

            float upgradeChance = isMasterForge ? 0.45f : 0.25f;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(worker.Position, 4.5f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Thing it = tl[i];
                    if (it == null || it.Destroyed || it.def.category != ThingCategory.Item) continue;
                    if (polishedQualityItemIds.Contains(it.thingIDNumber)) continue;
                    CompQuality cq = it.TryGetComp<CompQuality>();
                    if (cq == null) continue;

                    polishedQualityItemIds.Add(it.thingIDNumber);
                    if (!Rand.Chance(upgradeChance)) return true;

                    QualityCategory oldQ = cq.Quality;
                    QualityCategory newQ = oldQ;
                    if (oldQ < QualityCategory.Masterwork)
                    {
                        newQ = (QualityCategory)((int)oldQ + 1);
                    }
                    else if (isMasterForge && oldQ == QualityCategory.Masterwork && Rand.Chance(0.18f))
                    {
                        newQ = QualityCategory.Legendary;
                    }
                    if (newQ != oldQ)
                    {
                        cq.SetQuality(newQ, ArtGenerationContext.Colony);
                        FleckMaker.ThrowLightningGlow(it.Position.ToVector3Shifted(), map, 1.5f);
                        PKC_UI.ThrowText(it.Position.ToVector3Shifted(), map, "★ 精工品控·" + newQ.GetLabel(), new Color(1.0f, 0.88f, 0.40f), 2.4f);
                        PKC_UI.Message(string.Format("工坊精工助工！【{0}】对【{1}】进行了精密抛光，品质跃升至【{2}】！",
                            worker.LabelShortCap, it.LabelCap, newQ.GetLabel()), it, MessageTypeDefOf.PositiveEvent, false);
                    }
                    return true;
                }
            }
            return false;
        }
    }

    // ==================== 1. 消耗品效果组件（树果活力饮 / 抗毒血清素 / 安神花粉） ====================

    public class CompProperties_UseEffectColonyCare : CompProperties_UseEffect
    {
        public string careKind = "drink";

        public CompProperties_UseEffectColonyCare()
        {
            this.compClass = typeof(CompUseEffect_ColonyCare);
        }
    }

    public class CompUseEffect_ColonyCare : CompUseEffect
    {
        public CompProperties_UseEffectColonyCare Props
        {
            get { return (CompProperties_UseEffectColonyCare)this.props; }
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            if (usedBy == null || usedBy.Dead) return;
            Map map = usedBy.Map;
            string kind = this.Props.careKind ?? "drink";

            if (kind == "drink")
            {
                if (usedBy.needs != null && usedBy.needs.joy != null)
                {
                    usedBy.needs.joy.GainJoy(0.55f, JoyKindDefOf.Gluttonous);
                }
                if (PokemonDefOf.PKC_Thought_BerryDrinkJoy != null
                    && usedBy.needs != null && usedBy.needs.mood != null
                    && usedBy.needs.mood.thoughts != null && usedBy.needs.mood.thoughts.memories != null)
                {
                    usedBy.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_BerryDrinkJoy, null, null);
                }
                Projectile_PokemonMove.HealPawnWoundsStatic(usedBy, 12f);
                if (map != null)
                {
                    PKC_UI.ThrowText(usedBy.Position.ToVector3Shifted(), map, "畅饮树果活力饮!", new Color(1.0f, 0.78f, 0.42f), 2.1f);
                }
            }
            else if (kind == "serum")
            {
                if (usedBy.health != null && usedBy.health.hediffSet != null)
                {
                    Hediff tox = usedBy.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                    if (tox != null) usedBy.health.RemoveHediff(tox);
                    RimPokeMechanics.BoostPatientImmunityOnly(usedBy, 0.35f);
                }
                RimPokeMechanics.CureBattleStrainWithReward(usedBy, usedBy);
                if (map != null)
                {
                    FleckMaker.ThrowLightningGlow(usedBy.Position.ToVector3Shifted(), map, 1.4f);
                    PKC_UI.ThrowText(usedBy.Position.ToVector3Shifted(), map, "抗毒血清·免疫+35%!", new Color(0.45f, 0.95f, 0.72f), 2.3f);
                }
            }
            else if (kind == "pollen")
            {
                if (usedBy.needs != null)
                {
                    if (usedBy.needs.joy != null) usedBy.needs.joy.GainJoy(0.42f, JoyKindDefOf.Social);
                    if (usedBy.needs.rest != null) usedBy.needs.rest.CurLevel = Mathf.Min(usedBy.needs.rest.MaxLevel, usedBy.needs.rest.CurLevel + 0.30f);
                    if (PokemonDefOf.PKC_Thought_CalmingPollen != null && usedBy.needs.mood != null
                        && usedBy.needs.mood.thoughts != null && usedBy.needs.mood.thoughts.memories != null)
                    {
                        usedBy.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_CalmingPollen, null, null);
                    }
                }
                if (map != null)
                {
                    foreach (IntVec3 c in GenRadial.RadialCellsAround(usedBy.Position, 6.0f, true))
                    {
                        if (!c.InBounds(map)) continue;
                        List<Thing> tl = c.GetThingList(map);
                        for (int i = 0; i < tl.Count; i++)
                        {
                            Pawn ally = tl[i] as Pawn;
                            if (ally != null && !ally.Dead && ally.Faction == Faction.OfPlayer)
                            {
                                RimPokeMechanics.CureBattleStrainWithReward(ally, usedBy);
                            }
                        }
                    }
                    PKC_UI.ThrowText(usedBy.Position.ToVector3Shifted(), map, "安神花粉·沁人心脾!", new Color(0.92f, 0.75f, 1.0f), 2.2f);
                }
            }
        }
    }

    // ==================== 2. 基地气象调谐台（天灾天气反制） ====================

    public class CompProperties_WeatherConsole : CompProperties
    {
        public CompProperties_WeatherConsole()
        {
            this.compClass = typeof(CompWeatherConsole);
        }
    }

    public class CompWeatherConsole : ThingComp
    {
        private int readyTick = 0;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.readyTick, "pkcWeatherReady", 0, false);
        }

        private bool HasMapPokemonForWeather(Map map, string reqType, string reqMoveSub)
        {
            if (map == null) return false;
            List<Pawn> list = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p == null || p.Dead || p.Downed) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null) continue;
                if (cp.HasType(reqType)) return true;
                if (!string.IsNullOrEmpty(reqMoveSub) && p.abilities != null && p.abilities.abilities != null)
                {
                    for (int ai = 0; ai < p.abilities.abilities.Count; ai++)
                    {
                        Ability ab = p.abilities.abilities[ai];
                        if (ab != null && ab.def != null && MoveMatchesWeatherRequirement(ab.def, reqMoveSub))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        // Requirement text comes from Chinese XML. Match by defName first, so
        // English labels cannot disable the weather synergy.
        private static bool MoveMatchesWeatherRequirement(AbilityDef def, string zhName)
        {
            if (def == null || string.IsNullOrEmpty(zhName))
            {
                return false;
            }
            string id = def.defName;
            if (id == "PKC_Ab_RainDance" && zhName.IndexOf("求雨", StringComparison.Ordinal) >= 0) return true;
            if (id == "PKC_Ab_SunnyDay" && zhName.IndexOf("晴天", StringComparison.Ordinal) >= 0) return true;
            if (id == "PKC_Ab_Blizzard" && zhName.IndexOf("暴风雪", StringComparison.Ordinal) >= 0) return true;
            if (id == "PKC_Ab_Sandstorm" && zhName.IndexOf("沙暴", StringComparison.Ordinal) >= 0) return true;
            return !string.IsNullOrEmpty(def.label) && def.label.IndexOf(zhName, StringComparison.Ordinal) >= 0;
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

            Map map = this.parent.Map;
            CompPowerTrader pow = this.parent.TryGetComp<CompPowerTrader>();
            bool powered = pow == null || pow.PowerOn;
            int now = Find.TickManager.TicksGame;

            yield return BuildWeatherCmd(map, powered, now,
                "祈雨降温（求雨）",
                "联合己方水系（或掌握求雨的）伙伴调谐降雨，立即切换为大雨天气、扑灭零星火灾并强制驱散致命「热浪」天灾！",
                "水", "求雨", "Rain", "HeatWave", "Clear", new Color(0.45f, 0.85f, 1.0f));

            yield return BuildWeatherCmd(map, powered, now,
                "放晴散霾（大晴天）",
                "联合己方火系（或掌握大晴天的）伙伴驱散云翳，立刻切换为晴朗天气并强制结束「寒潮」与浓雾暴雨！",
                "火", "晴天", "Clear", "ColdSnap", "Fog", new Color(1.0f, 0.72f, 0.35f));

            yield return BuildWeatherCmd(map, powered, now,
                "呼雪冰封（暴风雪）",
                "联合己方冰系（或掌握暴风雪的）伙伴降下瑞雪冷却酷暑，立即切换为飘雪天气并驱散「热浪」！",
                "冰", "暴风雪", "SnowGentle", "HeatWave", "Clear", new Color(0.72f, 0.95f, 1.0f));

            yield return BuildWeatherCmd(map, powered, now,
                "沙暴护壁（沙暴）",
                "联合己方岩石或地面系伙伴卷起矿尘屏障，赋予全图己方岩/地/钢系伙伴特防激励并切换为干雷天象！",
                "岩石", "沙暴", "DryThunderstorm", "Fog", "Clear", new Color(0.88f, 0.76f, 0.52f));
        }

        private Command_Action BuildWeatherCmd(
            Map map, bool powered, int now,
            string title, string desc,
            string reqType, string reqMove, string weatherDefName,
            string endCond1, string altType, Color textColor)
        {
            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display(title);
            cmd.defaultDesc = PKC_L10n.Display(desc);
            cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/WishIcon", false);

            bool hasPartner = this.HasMapPokemonForWeather(map, reqType, reqMove)
                || (reqType == "岩石" && this.HasMapPokemonForWeather(map, "地面", reqMove));

            if (!powered)
            {
                PKC_UI.Disable(cmd, "基地气象调谐台需要接通电力才能启动。");
            }
            else if (!hasPartner)
            {
                PKC_UI.Disable(cmd, string.Format("营地当前没有可协同共鸣的 {0} 系（或掌握「{1}」）宝可梦。", reqType, reqMove));
            }
            else if (now < this.readyTick)
            {
                float hrs = (this.readyTick - now) / 2500f;
                PKC_UI.Disable(cmd, string.Format("气象谐振器冷却中（还需 {0:F1} 小时）。", hrs));
            }

            cmd.action = delegate
            {
                WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(weatherDefName, false)
                    ?? DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (wd != null && map.weatherManager != null)
                {
                    map.weatherManager.TransitionTo(wd);
                }

                if (!string.IsNullOrEmpty(endCond1) && map.gameConditionManager != null)
                {
                    GameConditionDef gd = DefDatabase<GameConditionDef>.GetNamed(endCond1, false);
                    if (gd != null)
                    {
                        GameCondition active = map.gameConditionManager.GetActiveCondition(gd);
                        if (active != null) active.End();
                    }
                }

                if (weatherDefName == "Rain")
                {
                    List<Thing> fires = new List<Thing>(map.listerThings.ThingsOfDef(ThingDefOf.Fire));
                    for (int fi = 0; fi < fires.Count && fi < 25; fi++)
                    {
                        if (fires[fi] != null && !fires[fi].Destroyed) fires[fi].Destroy(DestroyMode.Vanish);
                    }
                }
                else if (reqType == "岩石" && PokemonDefOf.PKC_SpDefUp != null)
                {
                    List<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    for (int ai = 0; ai < allies.Count; ai++)
                    {
                        Pawn ap = allies[ai];
                        CompPokemon acp = ap != null ? ap.TryGetComp<CompPokemon>() : null;
                        if (acp != null && (acp.HasType("岩石") || acp.HasType("地面") || acp.HasType("钢"))
                            && ap.health != null && ap.health.hediffSet != null
                            && ap.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpDefUp) == null)
                        {
                            ap.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpDefUp, ap, null), null, null, null);
                        }
                    }
                }

                this.readyTick = Find.TickManager.TicksGame + 15000;
                FleckMaker.ThrowLightningGlow(this.parent.Position.ToVector3Shifted(), map, 3.0f);
                PKC_UI.ThrowText(this.parent.Position.ToVector3Shifted(), map, title + " 启动!", textColor, 2.5f);
                PKC_UI.Message(string.Format("基地气象干预成功！宝可梦与气象调谐台共鸣触发【{0}】，成功扭转营地天象！", title),
                    this.parent, MessageTypeDefOf.PositiveEvent, false);
            };
            return cmd;
        }
    }

    // ==================== 3. 宝可梦生态堆肥池 ====================

    public class CompProperties_CompostBin : CompProperties
    {
        public CompProperties_CompostBin()
        {
            this.compClass = typeof(CompCompostBin);
        }
    }

    public class CompCompostBin : ThingComp
    {
        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(1500)) return;
            if (!this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer) return;

            Map map = this.parent.Map;
            bool hasHelper = false;
            List<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead || p.Downed) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp != null && (cp.HasType("草") || cp.HasType("虫")) && p.Position.DistanceToSquared(this.parent.Position) <= 100f)
                {
                    hasHelper = true;
                    break;
                }
            }
            if (!hasHelper) return;

            int boosted = 0;
            bool enriched = false;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(this.parent.Position, 8.0f, true))
            {
                if (!c.InBounds(map)) continue;
                Plant plant = c.GetPlant(map);
                if (plant != null && plant.def.plant != null && plant.def.plant.Sowable && !plant.Blighted && plant.Growth < 0.99f)
                {
                    plant.Growth = Mathf.Min(1f, plant.Growth + 0.04f);
                    boosted++;
                }
                if (!enriched && Rand.Chance(0.22f) && plant != null && plant.def.plant != null && plant.def.plant.Sowable)
                {
                    enriched = RimPokeMechanics.TryEnrichSoilCell(map, c);
                }
                if (boosted >= 8 && enriched) break;
            }
            if (boosted > 0)
            {
                FleckMaker.ThrowMetaPuff(this.parent.Position.ToVector3Shifted(), map);
            }
        }
    }
}
