using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PokemonColony
{
    public class JobGiver_PokemonCampWork : ThinkNode_JobGiver
    {
        public const int TaskExtinguish = 1;
        public const int TaskRescue = 2;
        public const int TaskHeal = 3;
        public const int TaskClearBlight = 4;
        public const int TaskHarvest = 5;
        public const int TaskSow = 6;
        public const int TaskClean = 7;
        public const int TaskRepairAndBuild = 8;
        public const int TaskRepair = 8;
        public const int TaskHaul = 9;
        public const int TaskWorkTable = 10;
        public const int TaskRefuel = 11;
        public const int TaskResearch = 12;
        public const int TaskMine = 13;
        public const int TaskCut = 14;
        public const int TaskForage = 15;
        public const int TaskBuild = 16;

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null)
            {
                return null;
            }
            if (pawn.Faction != Faction.OfPlayer || pawn.InMentalState || PokemonDefOf.PKC_CampWork == null)
            {
                return null;
            }
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null || !comp.autoWorkEnabled || comp.combatStance == 2)
            {
                return null;
            }
            if (pawn.needs != null && pawn.needs.food != null && pawn.needs.food.CurLevelPercentage < 0.25f)
            {
                return null;
            }
            if (!PokemonWorkHelper.IsNocturnalWorker(comp, pawn.Map)
                && pawn.needs != null && pawn.needs.rest != null && pawn.needs.rest.CurLevelPercentage < 0.18f)
            {
                return null;
            }

            int now = Find.TickManager.TicksGame;
            if (now < comp.nextWorkSearchTick)
            {
                return null;
            }
            comp.nextWorkSearchTick = now + 180;

            Map map = pawn.Map;

            // 1. 灭火（最高应急优先级）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "firefight"))
            {
                Job fireJob = this.TryFindExtinguishJob(pawn, map);
                if (fireJob != null) return fireJob;
            }

            // 2. 战地救援（独立工种：把倒地流血的殖民者或濒死伙伴背回病床）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "rescue"))
            {
                Job rescueJob = this.TryFindRescueJob(pawn, map);
                if (rescueJob != null) return rescueJob;
            }

            // 3. 医疗（常规包扎与轻度战斗劳损护理）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "medical"))
            {
                Job healJob = this.TryFindHealJob(pawn, map);
                if (healJob != null) return healJob;
            }

            // 4. 农耕（铲除枯萎病 -> 成熟收割 -> 自动播种）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "farming"))
            {
                Job farmJob = this.TryFindFarmingJob(pawn, map);
                if (farmJob != null) return farmJob;
            }

            // 5. 野外采摘（独立工种：自动采摘野生成熟浆果、草药与野树果）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "forage"))
            {
                Job forageJob = this.TryFindForageJob(pawn, map);
                if (forageJob != null) return forageJob;
            }

            // 6. 添燃料（火系 / 搬运 / 助工）
            if (comp.HasType("火") || PokemonWorkHelper.IsWorkEnabled(comp, "hauling") || PokemonWorkHelper.IsWorkEnabled(comp, "crafting"))
            {
                Job refuelJob = this.TryFindRefuelJob(pawn, map);
                if (refuelJob != null) return refuelJob;
            }

            // 7. 搬运入库（尊重原版存储过滤器与活动区）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "hauling"))
            {
                Job haulJob = this.TryFindHaulJob(pawn, map);
                if (haulJob != null) return haulJob;
            }

            // 8. 基地清洁（仅限居住区 + 活动区）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "cleaning"))
            {
                Job cleanJob = this.TryFindCleanJob(pawn, map);
                if (cleanJob != null) return cleanJob;
            }

            // 9. 自动修缮（独立工种：修复受损城墙、炮塔、栅栏、家具与故障电器）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "repair"))
            {
                Job repJob = this.TryFindRepairJob(pawn, map);
                if (repJob != null) return repJob;
            }

            // 10. 建筑施工协助（推进蓝图框架）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "construction"))
            {
                Job buildJob = this.TryFindBuildFrameJob(pawn, map);
                if (buildJob != null) return buildJob;
            }

            // 8. 采矿与伐木（原版标记指令 + 活动区）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "mining"))
            {
                Job mineJob = this.TryFindMineJob(pawn, map);
                if (mineJob != null) return mineJob;
            }
            if (PokemonWorkHelper.IsWorkEnabled(comp, "logging"))
            {
                Job cutJob = this.TryFindCutJob(pawn, map);
                if (cutJob != null) return cutJob;
            }

            // 9. 原版工作台助工（推进未完成物 / 协助批量无品质工单）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "crafting"))
            {
                Job craftJob = this.TryFindWorkTableJob(pawn, map);
                if (craftJob != null) return craftJob;
            }

            // 10. 科研辅助（推进进行中的科技研究）
            if (PokemonWorkHelper.IsWorkEnabled(comp, "research"))
            {
                Job resJob = this.TryFindResearchJob(pawn, map);
                if (resJob != null) return resJob;
            }

            return null;
        }

        private static bool CanReserveTarget(Pawn pawn, LocalTargetInfo target)
        {
            return pawn != null && target.IsValid && pawn.CanReserve(target, 1, -1, null, false);
        }

        private Job TryFindExtinguishJob(Pawn pawn, Map map)
        {
            List<Thing> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
            Thing bestFire = null;
            float bestSq = 32f * 32f;
            for (int i = 0; i < fires.Count; i++)
            {
                Thing f = fires[i];
                if (f == null || f.Destroyed || !f.Spawned) continue;
                if (!PokemonWorkHelper.IsInHomeAndAllowed(pawn, map, f.Position)) continue;
                if (!CanReserveTarget(pawn, f)) continue;
                float dSq = (f.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(f, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestFire = f;
                }
            }
            if (bestFire != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestFire);
                j.count = TaskExtinguish;
                return j;
            }
            return null;
        }

        private Job TryFindRescueJob(Pawn pawn, Map map)
        {
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            Pawn bestVictim = null;
            Building_Bed bestBed = null;
            float bestSq = 36f * 36f;
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn ally = allies[i];
                if (ally == null || ally == pawn || ally.Dead || !ally.Downed || ally.InBed()) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, ally.Position)) continue;
                if (!CanReserveTarget(pawn, ally)) continue;
                if (!pawn.CanReach(ally, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn)) continue;
                float dSq = (ally.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq >= bestSq) continue;

                Building_Bed foundBed = FindAvailableBedFor(pawn, ally, map);
                if (foundBed != null)
                {
                    bestSq = dSq;
                    bestVictim = ally;
                    bestBed = foundBed;
                }
            }
            if (bestVictim != null && bestBed != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestVictim, bestBed);
                j.count = TaskRescue;
                return j;
            }
            return null;
        }

        private static Building_Bed FindAvailableBedFor(Pawn carrier, Pawn patient, Map map)
        {
            if (carrier == null || patient == null || map == null) return null;
            bool needHuman = patient.RaceProps != null && patient.RaceProps.Humanlike;
            Building_Bed best = null;
            int bestScore = -1;
            foreach (Building_Bed bed in map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>())
            {
                if (bed == null || bed.Destroyed || !bed.Spawned) continue;
                if (bed.ForHumanBabies) continue;
                bool bedIsHuman = bed.def != null && bed.def.building != null && bed.def.building.bed_humanlike;
                if (needHuman)
                {
                    if (!bedIsHuman || bed.ForOwnerType != BedOwnerType.Colonist) continue;
                }
                else
                {
                    if (bedIsHuman) continue;
                }
                if (!bed.AnyUnoccupiedSleepingSlot) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(carrier, bed.Position)) continue;
                if (!carrier.CanReach(bed, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn)) continue;
                int score = (bed.Medical ? 10 : 0) + (bed.IsOwner(patient) ? 20 : 0);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = bed;
                }
            }
            return best;
        }

        private Job TryFindHealJob(Pawn pawn, Map map)
        {
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            Pawn patient = null;
            float bestSq = 32f * 32f;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn ally = allPawns[i];
                if (ally == null || ally == pawn || ally.Dead || ally.Faction != Faction.OfPlayer) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, ally.Position)) continue;
                if (!HasTendableWound(ally) && !PokemonColonyMechanics.HasAnyBattleStrain(ally)) continue;
                if (!CanReserveTarget(pawn, ally)) continue;
                float dSq = (ally.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(ally, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    patient = ally;
                }
            }
            if (patient != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, patient);
                j.count = TaskHeal;
                return j;
            }
            return null;
        }

        private Job TryFindFarmingJob(Pawn pawn, Map map)
        {
            List<Zone> zones = map.zoneManager.AllZones;
            Plant bestBlight = null;
            float blightSq = 34f * 34f;
            Plant bestHarvest = null;
            float harvestSq = 32f * 32f;
            IntVec3 bestSowCell = IntVec3.Invalid;
            ThingDef bestSowDef = null;
            float sowSq = 30f * 30f;

            for (int zi = 0; zi < zones.Count; zi++)
            {
                Zone_Growing zg = zones[zi] as Zone_Growing;
                if (zg == null || zg.cells == null || zg.cells.Count == 0) continue;
                ThingDef wanted = zg.allowSow ? zg.GetPlantDefToGrow() : null;
                bool canSeason = wanted != null && PlantUtility.GrowthSeasonNow(zg.cells[0], map, wanted);

                List<IntVec3> cells = zg.cells;
                for (int ci = 0; ci < cells.Count; ci++)
                {
                    IntVec3 c = cells[ci];
                    if (!c.InBounds(map) || !PokemonWorkHelper.IsCellAllowedForPokemon(pawn, c)) continue;
                    float dSq = (c - pawn.Position).LengthHorizontalSquared;

                    Plant plant = c.GetPlant(map);
                    if (plant != null && !plant.Destroyed)
                    {
                        if (plant.Blighted && dSq < blightSq
                            && CanReserveTarget(pawn, plant)
                            && pawn.CanReach(plant, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                        {
                            blightSq = dSq;
                            bestBlight = plant;
                        }
                        else if (bestBlight == null && plant.HarvestableNow
                            && plant.def.plant != null && plant.def.plant.Sowable && !plant.def.plant.IsTree
                            && dSq < harvestSq
                            && CanReserveTarget(pawn, plant)
                            && pawn.CanReach(plant, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                        {
                            harvestSq = dSq;
                            bestHarvest = plant;
                        }
                    }
                    else if (bestBlight == null && bestHarvest == null && wanted != null && canSeason && dSq < sowSq)
                    {
                        if (PlantUtility.CanNowPlantAt(wanted, c, map, false)
                            && CanReserveTarget(pawn, c)
                            && pawn.CanReach(c, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                        {
                            sowSq = dSq;
                            bestSowCell = c;
                            bestSowDef = wanted;
                        }
                    }
                }
            }

            if (bestBlight != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestBlight);
                j.count = TaskClearBlight;
                return j;
            }
            if (bestHarvest != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestHarvest);
                j.count = TaskHarvest;
                return j;
            }
            if (bestSowCell.IsValid && bestSowDef != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestSowCell);
                j.count = TaskSow;
                j.plantDefToSow = bestSowDef;
                return j;
            }
            return null;
        }

        private Job TryFindCleanJob(Pawn pawn, Map map)
        {
            List<Thing> filthList = map.listerFilthInHomeArea.FilthInHomeArea;
            Thing best = null;
            float bestSq = 28f * 28f;
            for (int i = 0; i < filthList.Count; i++)
            {
                Thing f = filthList[i];
                if (f == null || f.Destroyed || !f.Spawned) continue;
                if (!PokemonWorkHelper.IsInHomeAndAllowed(pawn, map, f.Position)) continue;
                if (!CanReserveTarget(pawn, f)) continue;
                float dSq = (f.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(f, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    best = f;
                }
            }
            if (best != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, best);
                j.count = TaskClean;
                return j;
            }
            return null;
        }

        private Job TryFindForageJob(Pawn pawn, Map map)
        {
            List<Thing> harvestables = map.listerThings.ThingsInGroup(ThingRequestGroup.HarvestablePlant);
            Plant bestPlant = null;
            float bestSq = 42f * 42f;
            int checkedCount = 0;

            for (int i = 0; i < harvestables.Count; i++)
            {
                if (checkedCount >= 120) break;
                Plant plant = harvestables[i] as Plant;
                if (plant == null || plant.Destroyed || !plant.Spawned || plant.Blighted || !plant.HarvestableNow) continue;
                if (plant.def.plant == null || plant.def.plant.IsTree) continue;
                ThingDef harv = plant.def.plant.harvestedThingDef;
                if (harv == null) continue;

                bool isWildForage = harv.defName == "RawBerries"
                    || harv.defName == "MedicineHerbal"
                    || (plant.def.defName != null && plant.def.defName.StartsWith("PKC_", StringComparison.Ordinal))
                    || (harv.defName != null && harv.defName.StartsWith("PKC_", StringComparison.Ordinal));
                if (!isWildForage) continue;

                if (map.zoneManager != null && map.zoneManager.ZoneAt(plant.Position) is Zone_Growing) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, plant.Position)) continue;
                if (!CanReserveTarget(pawn, plant)) continue;
                checkedCount++;

                float dSq = (plant.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(plant, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestPlant = plant;
                }
            }

            if (bestPlant != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestPlant);
                j.count = TaskForage;
                return j;
            }
            return null;
        }

        private Job TryFindRepairJob(Pawn pawn, Map map)
        {
            List<Thing> repairList = map.listerBuildingsRepairable.RepairableBuildings(Faction.OfPlayer);
            Thing bestTarget = null;
            float bestSq = 32f * 32f;

            for (int i = 0; i < repairList.Count; i++)
            {
                Thing b = repairList[i];
                if (b == null || b.Destroyed || !b.Spawned || b.HitPoints >= b.MaxHitPoints) continue;
                if (!PokemonWorkHelper.IsInHomeAndAllowed(pawn, map, b.Position)) continue;
                if (!CanReserveTarget(pawn, b)) continue;
                float dSq = (b.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(b, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestTarget = b;
                }
            }

            if (bestTarget == null)
            {
                List<Building> allB = map.listerBuildings.allBuildingsColonist;
                for (int i = 0; i < allB.Count; i++)
                {
                    Building b = allB[i];
                    if (b == null || b.Destroyed || !b.Spawned) continue;
                    CompBreakdownable cb = b.TryGetComp<CompBreakdownable>();
                    if (cb == null || !cb.BrokenDown) continue;
                    if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, b.Position)) continue;
                    if (!CanReserveTarget(pawn, b)) continue;
                    float dSq = (b.Position - pawn.Position).LengthHorizontalSquared;
                    if (dSq < bestSq && pawn.CanReach(b, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                    {
                        bestSq = dSq;
                        bestTarget = b;
                    }
                }
            }

            if (bestTarget != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestTarget);
                j.count = TaskRepair;
                return j;
            }
            return null;
        }

        private Job TryFindBuildFrameJob(Pawn pawn, Map map)
        {
            Thing bestTarget = null;
            float bestSq = 30f * 30f;
            List<Thing> frames = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame);
            for (int i = 0; i < frames.Count; i++)
            {
                Frame fr = frames[i] as Frame;
                if (fr == null || fr.Destroyed || !fr.Spawned || fr.Faction != Faction.OfPlayer) continue;
                if (!HasFrameAllMaterials(fr)) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, fr.Position)) continue;
                if (!CanReserveTarget(pawn, fr)) continue;
                ThingDef builtDef = fr.def.entityDefToBuild as ThingDef;
                bool hasQuality = builtDef != null && (builtDef.HasComp(typeof(CompQuality)) || builtDef.HasComp(typeof(CompArt)));
                if (hasQuality && fr.WorkToBuild - fr.workDone <= 45f) continue;

                float dSq = (fr.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(fr, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestTarget = fr;
                }
            }

            if (bestTarget != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestTarget);
                j.count = TaskBuild;
                return j;
            }
            return null;
        }

        public static bool HasFrameAllMaterials(Frame fr)
        {
            if (fr == null || fr.Destroyed) return false;
            List<ThingDefCountClass> costs = fr.TotalMaterialCost();
            if (costs == null) return true;
            for (int i = 0; i < costs.Count; i++)
            {
                ThingDefCountClass tc = costs[i];
                if (tc != null && tc.thingDef != null && fr.ThingCountNeeded(tc.thingDef) > 0)
                {
                    return false;
                }
            }
            return true;
        }

        private Job TryFindHaulJob(Pawn pawn, Map map)
        {
            ICollection<Thing> haulables = map.listerHaulables.ThingsPotentiallyNeedingHauling();
            Thing bestItem = null;
            IntVec3 bestDest = IntVec3.Invalid;
            float bestSq = 30f * 30f;
            int checkedCount = 0;

            foreach (Thing t in haulables)
            {
                if (checkedCount > 80) break;
                if (t == null || t.Destroyed || !t.Spawned || t is Corpse) continue;
                if (t.IsForbidden(Faction.OfPlayer)) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, t.Position)) continue;
                checkedCount++;

                float dSq = (t.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq >= bestSq) continue;
                if (!CanReserveTarget(pawn, t)) continue;
                if (!pawn.CanReach(t, PathEndMode.ClosestTouch, Danger.Some, false, false, TraverseMode.ByPawn)) continue;

                StoragePriority curPrio = StoreUtility.CurrentStoragePriorityOf(t, false);
                IntVec3 destCell;
                if (StoreUtility.TryFindBestBetterStoreCellFor(t, pawn, map, curPrio, Faction.OfPlayer, out destCell, true))
                {
                    if (PokemonWorkHelper.IsCellAllowedForPokemon(pawn, destCell)
                        && pawn.CanReach(destCell, PathEndMode.ClosestTouch, Danger.Some, false, false, TraverseMode.ByPawn))
                    {
                        bestSq = dSq;
                        bestItem = t;
                        bestDest = destCell;
                    }
                }
            }

            if (bestItem != null && bestDest.IsValid)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestItem, bestDest);
                j.count = TaskHaul;
                return j;
            }
            return null;
        }

        private Job TryFindRefuelJob(Pawn pawn, Map map)
        {
            List<Thing> refuelables = map.listerThings.ThingsInGroup(ThingRequestGroup.Refuelable);
            Thing bestBuilding = null;
            Thing bestFuel = null;
            float bestSq = 28f * 28f;
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            bool isFire = PokemonColonyMod.Settings.allowFireFreeRefuel && comp != null && comp.HasType("火");

            for (int i = 0; i < refuelables.Count; i++)
            {
                Thing b = refuelables[i];
                if (b == null || b.Destroyed || !b.Spawned || b.Faction != Faction.OfPlayer) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, b.Position)) continue;
                CompRefuelable cr = b.TryGetComp<CompRefuelable>();
                if (cr == null || cr.FuelPercentOfMax >= 0.60f) continue;

                float dSq = (b.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq >= bestSq) continue;
                if (!pawn.CanReach(b, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn)) continue;

                if (isFire && (b.def.defName == "PKC_CampBrazier" || b.def.defName == "PKC_CampHearth" || b.def.defName == "TorchLamp" || b.def.defName == "Campfire")
                    && CanReserveTarget(pawn, b))
                {
                    bestSq = dSq;
                    bestBuilding = b;
                    bestFuel = null;
                    continue;
                }

                Thing fuel = FindNearbyFuelFor(pawn, map, b.Position, cr);
                if (fuel != null)
                {
                    bestSq = dSq;
                    bestBuilding = b;
                    bestFuel = fuel;
                }
            }

            if (bestBuilding != null)
            {
                Job j = bestFuel != null
                    ? JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestFuel, bestBuilding)
                    : JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestBuilding);
                j.count = TaskRefuel;
                return j;
            }
            return null;
        }

        private static Thing FindNearbyFuelFor(Pawn pawn, Map map, IntVec3 origin, CompRefuelable cr)
        {
            if (cr == null || cr.Props == null || cr.Props.fuelFilter == null) return null;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, 14f, true))
            {
                if (!c.InBounds(map) || !PokemonWorkHelper.IsCellAllowedForPokemon(pawn, c)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Thing it = tl[i];
                    if (it != null && !it.Destroyed && it.Spawned && !it.IsForbidden(Faction.OfPlayer)
                        && it.def.category == ThingCategory.Item && cr.Props.fuelFilter.Allows(it)
                        && CanReserveTarget(pawn, it)
                        && pawn.CanReach(it, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                    {
                        return it;
                    }
                }
            }
            return null;
        }

        private Job TryFindWorkTableJob(Pawn pawn, Map map)
        {
            Building_WorkTable bestTable = null;
            Bill_Production bestBill = null;
            float bestSq = 28f * 28f;

            foreach (Building_WorkTable wt in map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>())
            {
                if (wt == null || wt.Destroyed || !wt.Spawned || !wt.CurrentlyUsableForBills()) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, wt.Position)) continue;
                if (!CanReserveTarget(pawn, wt)) continue;
                float dSq = (wt.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq >= bestSq) continue;
                if (!pawn.CanReach(wt, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn)) continue;

                // 轨道 A：推进未完成品工时（留 100 给殖民者收尾决定品质）
                UnfinishedThing uft = FindUnfinishedOnTable(wt, map);
                if (uft != null && uft.workLeft > 120f)
                {
                    bestSq = dSq;
                    bestTable = wt;
                    bestBill = null;
                    continue;
                }

                // 轨道 B：协助推进无品质属性的批量工单
                if (wt.BillStack != null && wt.BillStack.Bills != null)
                {
                    List<Bill> bills = wt.BillStack.Bills;
                    for (int bi = 0; bi < bills.Count; bi++)
                    {
                        Bill_Production bp = bills[bi] as Bill_Production;
                        if (bp == null || !bp.ShouldDoNow() || bp.recipe == null) continue;
                        if (bp.recipe.products == null || bp.recipe.products.Count == 0) continue;
                        ThingDef mainProd = bp.recipe.products[0].thingDef;
                        if (mainProd == null || mainProd.MadeFromStuff || mainProd.HasComp(typeof(CompQuality)) || mainProd.HasComp(typeof(CompArt))) continue;
                        if (CanGatherIngredientsForRecipe(wt, bp, map))
                        {
                            bestSq = dSq;
                            bestTable = wt;
                            bestBill = bp;
                            break;
                        }
                    }
                }
            }

            if (bestTable != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestTable);
                j.count = TaskWorkTable;
                j.bill = bestBill;
                return j;
            }
            return null;
        }

        public static UnfinishedThing FindUnfinishedOnTable(Building_WorkTable wt, Map map)
        {
            if (wt == null || map == null) return null;
            List<IntVec3> checkCells = new List<IntVec3>();
            checkCells.Add(wt.Position);
            if (wt.InteractionCell.IsValid && wt.InteractionCell.InBounds(map)) checkCells.Add(wt.InteractionCell);
            for (int ci = 0; ci < checkCells.Count; ci++)
            {
                List<Thing> tl = checkCells[ci].GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    UnfinishedThing uft = tl[i] as UnfinishedThing;
                    if (uft != null && !uft.Destroyed) return uft;
                }
            }
            return null;
        }

        public static bool CanGatherIngredientsForRecipe(Building_WorkTable wt, Bill_Production bp, Map map)
        {
            if (wt == null || bp == null || bp.recipe == null || map == null) return false;
            if (bp.recipe.ingredients == null || bp.recipe.ingredients.Count == 0) return true;
            Dictionary<Thing, int> reservedTake = new Dictionary<Thing, int>();

            for (int ii = 0; ii < bp.recipe.ingredients.Count; ii++)
            {
                IngredientCount ic = bp.recipe.ingredients[ii];
                int needed = -1;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(wt.Position, 16f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int ti = 0; ti < tl.Count; ti++)
                    {
                        Thing item = tl[ti];
                        if (item == null || item.Destroyed || item.def.category != ThingCategory.Item) continue;
                        if (item.IsForbidden(Faction.OfPlayer)) continue;
                        if (!ic.filter.Allows(item) || !bp.ingredientFilter.Allows(item)) continue;
                        if (needed < 0) needed = ic.CountRequiredOfFor(item.def, bp.recipe, bp);
                        int alreadyTaken = 0;
                        reservedTake.TryGetValue(item, out alreadyTaken);
                        int avail = item.stackCount - alreadyTaken;
                        if (avail <= 0) continue;
                        int take = Math.Min(avail, needed);
                        reservedTake[item] = alreadyTaken + take;
                        needed -= take;
                        if (needed <= 0) break;
                    }
                    if (needed == 0) break;
                }
                if (needed != 0) return false;
            }
            return true;
        }

        private Job TryFindResearchJob(Pawn pawn, Map map)
        {
            if (!PokemonColonyMod.Settings.allowPsychicResearch)
            {
                return null;
            }
            if (Find.ResearchManager == null || Find.ResearchManager.GetProject(null) == null)
            {
                return null;
            }
            Building_ResearchBench bestBench = null;
            float bestSq = 28f * 28f;
            foreach (Building_ResearchBench rb in map.listerBuildings.AllBuildingsColonistOfClass<Building_ResearchBench>())
            {
                if (rb == null || rb.Destroyed || !rb.Spawned) continue;
                CompPowerTrader pt = rb.TryGetComp<CompPowerTrader>();
                if (pt != null && !pt.PowerOn) continue;
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, rb.Position)) continue;
                if (!CanReserveTarget(pawn, rb)) continue;
                float dSq = (rb.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(rb, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestBench = rb;
                }
            }
            if (bestBench != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestBench);
                j.count = TaskResearch;
                return j;
            }
            return null;
        }

        private Job TryFindMineJob(Pawn pawn, Map map)
        {
            Thing bestRock = null;
            float bestSq = 32f * 32f;
            foreach (Designation des in map.designationManager.SpawnedDesignationsOfDef(DesignationDefOf.Mine))
            {
                if (!PokemonWorkHelper.IsCellAllowedForPokemon(pawn, des.target.Cell)) continue;
                Thing rock = des.target.Cell.GetFirstMineable(map);
                if (rock == null || rock.Destroyed) continue;
                if (!CanReserveTarget(pawn, rock)) continue;
                float dSq = (rock.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(rock, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestRock = rock;
                }
            }
            if (bestRock != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestRock);
                j.count = TaskMine;
                return j;
            }
            return null;
        }

        private Job TryFindCutJob(Pawn pawn, Map map)
        {
            Plant bestCut = null;
            float bestSq = 32f * 32f;
            foreach (Designation des in map.designationManager.SpawnedDesignationsOfDef(DesignationDefOf.CutPlant))
            {
                Plant pl = des.target.Thing as Plant;
                if (pl == null || pl.Destroyed || !PokemonWorkHelper.IsCellAllowedForPokemon(pawn, pl.Position)) continue;
                if (!CanReserveTarget(pawn, pl)) continue;
                float dSq = (pl.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < bestSq && pawn.CanReach(pl, PathEndMode.Touch, Danger.Some, false, false, TraverseMode.ByPawn))
                {
                    bestSq = dSq;
                    bestCut = pl;
                }
            }
            if (bestCut != null)
            {
                Job j = JobMaker.MakeJob(PokemonDefOf.PKC_CampWork, bestCut);
                j.count = TaskCut;
                return j;
            }
            return null;
        }

        private static bool HasTendableWound(Pawn ally)
        {
            if (ally == null || ally.health == null || ally.health.hediffSet == null)
            {
                return false;
            }
            List<Hediff> list = ally.health.hediffSet.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                Hediff_Injury inj = list[i] as Hediff_Injury;
                if (inj != null && inj.TendableNow(false))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public class JobDriver_PokemonCampTask : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            int kind = this.job.count;
            if (kind == JobGiver_PokemonCampWork.TaskSow
                || kind == JobGiver_PokemonCampWork.TaskClearBlight
                || kind == JobGiver_PokemonCampWork.TaskRepair
                || kind == JobGiver_PokemonCampWork.TaskBuild
                || kind == JobGiver_PokemonCampWork.TaskForage)
            {
                return this.pawn.Reserve(this.TargetA, this.job, 1, -1, null, errorOnFailed, false);
            }
            if (this.TargetA.HasThing)
            {
                return this.pawn.Reserve(this.TargetA, this.job, 1, -1, null, errorOnFailed, false);
            }
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            int kind = this.job.count;
            CompPokemon comp = this.pawn.TryGetComp<CompPokemon>();
            float traitSpeed = PokemonRimTraitHelper.GetWorkSpeedMultiplier(comp, this.pawn.Map, kind == JobGiver_PokemonCampWork.TaskResearch);

            // 特殊双段任务 1：搬运入库 (TaskHaul)
            if (kind == JobGiver_PokemonCampWork.TaskHaul)
            {
                int haulLv = PokemonWorkHelper.GetAptitudeLevel(comp, "hauling");
                int maxCarry = haulLv >= 4 ? 75 : (haulLv == 3 ? 50 : (haulLv == 2 ? 30 : 15));
                if (comp != null && comp.HasType("格斗")) maxCarry += 25;

                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
                Toil pickUp = new Toil();
                pickUp.initAction = delegate
                {
                    Thing item = this.TargetA.Thing;
                    if (item == null || item.Destroyed || !item.Spawned)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    int count = Math.Min(item.stackCount, maxCarry);
                    int carried = this.pawn.carryTracker.TryStartCarry(item, count, true);
                    if (carried <= 0)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                    }
                };
                pickUp.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return pickUp;

                yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.ClosestTouch);
                Toil dropOff = new Toil();
                dropOff.initAction = delegate
                {
                    Thing dropped;
                    if (this.pawn.carryTracker.CarriedThing != null)
                    {
                        this.pawn.carryTracker.TryDropCarriedThing(this.TargetB.Cell, ThingPlaceMode.Near, out dropped, null);
                        if (comp != null)
                        {
                            comp.AddExperience(8, true);
                            comp.AddFriendship(1);
                        }
                    }
                };
                dropOff.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return dropOff;
                yield break;
            }

            // 特殊双段任务 2：战地救援伤员至病床 (TaskRescue)
            if (kind == JobGiver_PokemonCampWork.TaskRescue)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
                Toil grabPatient = new Toil();
                grabPatient.initAction = delegate
                {
                    Pawn patient = this.TargetA.Thing as Pawn;
                    if (patient == null || patient.Dead || !patient.Spawned)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    if (!this.pawn.carryTracker.TryStartCarry(patient))
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                    }
                };
                grabPatient.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return grabPatient;

                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
                Toil placeOnBed = new Toil();
                placeOnBed.initAction = delegate
                {
                    Building_Bed bed = this.TargetB.Thing as Building_Bed;
                    IntVec3 bedPos = (bed != null && !bed.Destroyed) ? bed.GetSleepingSlotPos(0) : this.pawn.Position;
                    Thing dropped;
                    this.pawn.carryTracker.TryDropCarriedThing(bedPos, ThingPlaceMode.Direct, out dropped, null);
                    Pawn patient = dropped as Pawn;
                    if (patient != null && !patient.Dead && patient.health != null && patient.health.hediffSet != null)
                    {
                        int medLv = PokemonWorkHelper.GetAptitudeLevel(comp, "medical");
                        float tendQ = Mathf.Clamp(0.55f + 0.09f * medLv, 0.55f, 0.92f);
                        List<Hediff> hl = new List<Hediff>(patient.health.hediffSet.hediffs);
                        for (int i = 0; i < hl.Count; i++)
                        {
                            Hediff_Injury inj = hl[i] as Hediff_Injury;
                            if (inj != null && inj.TendableNow(false))
                            {
                                inj.Tended(tendQ, 1f, 0);
                                break;
                            }
                        }
                        if (comp != null)
                        {
                            comp.AddExperience(16, true);
                            comp.AddFriendship(4);
                        }
                        Messages.Message(string.Format("{0} 已将受伤的 {1} 平安救回病床并紧急包扎！", this.pawn.LabelShortCap, patient.LabelShortCap),
                            patient, MessageTypeDefOf.PositiveEvent, false);
                    }
                };
                placeOnBed.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return placeOnBed;
                yield break;
            }

            // 特殊双段任务 3：拿燃料添燃料 (TaskRefuel 含 TargetB 建筑时)
            if (kind == JobGiver_PokemonCampWork.TaskRefuel && this.TargetB.IsValid && this.TargetB.HasThing)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
                Toil grabFuel = new Toil();
                grabFuel.initAction = delegate
                {
                    Thing fuel = this.TargetA.Thing;
                    if (fuel == null || fuel.Destroyed || !fuel.Spawned)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    if (this.pawn.carryTracker.TryStartCarry(fuel, Math.Min(fuel.stackCount, 12), true) <= 0)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                    }
                };
                grabFuel.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return grabFuel;

                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
                Toil putFuel = new Toil();
                putFuel.initAction = delegate
                {
                    Building targetBld = this.TargetB.Thing as Building;
                    Thing carried = this.pawn.carryTracker.CarriedThing;
                    CompRefuelable cr = targetBld != null ? targetBld.TryGetComp<CompRefuelable>() : null;
                    if (cr != null && carried != null && !carried.Destroyed)
                    {
                        cr.Refuel(new List<Thing> { carried });
                        if (comp != null)
                        {
                            comp.AddExperience(8, true);
                            comp.AddFriendship(1);
                        }
                    }
                    else if (carried != null)
                    {
                        Thing d;
                        this.pawn.carryTracker.TryDropCarriedThing(this.pawn.Position, ThingPlaceMode.Near, out d, null);
                    }
                };
                putFuel.defaultCompleteMode = ToilCompleteMode.Instant;
                yield return putFuel;
                yield break;
            }

            // 通用原地作业分支
            if (this.TargetA.HasThing)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            }
            else
            {
                yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            }

            int aptLv = GetTaskAptitudeLevel(comp, kind);
            float aptFactor = Math.Max(0.85f, PokemonWorkHelper.GetWorkSpeedFactorFromLevel(aptLv));
            float setWorkMult = PokemonColonyMod.Settings.workSpeedMultiplier;
            float habMult = (PokemonDefOf.PKC_HabitatComfort != null && this.pawn.health != null && this.pawn.health.hediffSet != null
                && this.pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HabitatComfort) != null) ? 1.20f : 1.0f;
            float synMult = PokemonColonyMechanics.GetCampWorkSynergyMultiplier(this.pawn, comp, kind);
            float totalSpeed = Math.Max(0.45f, aptFactor * traitSpeed * setWorkMult * habMult * synMult);
            int baseDur = (kind == JobGiver_PokemonCampWork.TaskWorkTable || kind == JobGiver_PokemonCampWork.TaskResearch) ? 140
                : (kind == JobGiver_PokemonCampWork.TaskMine ? 105 : 70);
            int finalDur = Mathf.Clamp(Mathf.RoundToInt(baseDur / totalSpeed), 28, 220);

            Toil work = new Toil();
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = finalDur;
            work.WithProgressBarToilDelay(TargetIndex.A, false, -0.5f);
            work.tickAction = delegate
            {
                if (this.TargetA.HasThing)
                {
                    Thing t = this.TargetA.Thing;
                    if (t == null || t.Destroyed || !t.Spawned)
                    {
                        this.EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    this.pawn.rotationTracker.FaceTarget(t);
                }
                else
                {
                    this.pawn.rotationTracker.FaceCell(this.TargetA.Cell);
                }
            };
            work.AddFinishAction(delegate
            {
                Map map = this.pawn.Map;
                if (map == null) return;
                Thing target = this.TargetA.Thing;
                bool done = false;

                if (kind == JobGiver_PokemonCampWork.TaskExtinguish && target is Fire)
                {
                    IntVec3 firePos = target.Position;
                    target.Destroy(DestroyMode.Vanish);
                    MoteMaker.ThrowText(firePos.ToVector3Shifted(), map, "扑灭火情", new Color(0.4f, 0.85f, 1f), 1.6f);
                    done = true;
                }
                else if (kind == JobGiver_PokemonCampWork.TaskHeal && target is Pawn)
                {
                    Pawn ally = (Pawn)target;
                    if (!ally.Dead && ally.health != null && ally.health.hediffSet != null)
                    {
                        float tendQ = Mathf.Clamp(0.55f + 0.09f * aptLv, 0.55f, 0.92f);
                        List<Hediff> list = new List<Hediff>(ally.health.hediffSet.hediffs);
                        for (int i = 0; i < list.Count; i++)
                        {
                            Hediff_Injury inj = list[i] as Hediff_Injury;
                            if (inj != null && inj.TendableNow(false))
                            {
                                inj.Tended(tendQ, 1f, 0);
                                done = true;
                            }
                        }
                        if (PokemonColonyMechanics.CureBattleStrainWithReward(ally, this.pawn))
                        {
                            done = true;
                        }
                        if (comp != null && (comp.HasType("超能力") || comp.HasType("妖精") || PokemonWorkHelper.GetAptitudeLevel(comp, "medical") >= 3))
                        {
                            PokemonColonyMechanics.BoostPatientRecoveryAndImmunity(ally, 0.08f);
                        }
                        if (done && PokemonDefOf.PKC_HerbRecovery != null && ally.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
                        {
                            ally.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, ally, null), null, null, null);
                        }
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskClearBlight && target is Plant)
                {
                    Plant blighted = (Plant)target;
                    if (!blighted.Destroyed)
                    {
                        MoteMaker.ThrowText(blighted.Position.ToVector3Shifted(), map, "铲除枯萎病!", new Color(0.75f, 0.95f, 0.45f), 1.7f);
                        blighted.Destroy(DestroyMode.Vanish);
                        done = true;
                    }
                }
                else if ((kind == JobGiver_PokemonCampWork.TaskHarvest || kind == JobGiver_PokemonCampWork.TaskForage) && target is Plant)
                {
                    Plant plant = (Plant)target;
                    if (plant.HarvestableNow)
                    {
                        int yield = plant.YieldNow();
                        bool isEcoHarvest = PokemonColonyMechanics.HasSynergy(this.pawn, comp, "生态丰收");
                        if (yield > 0 && (isEcoHarvest || (comp != null && comp.HasType("草"))))
                        {
                            int bonus = Math.Max(1, Mathf.RoundToInt(yield * (isEcoHarvest ? 0.35f : 0.20f)));
                            yield += bonus;
                        }
                        ThingDef prodDef = plant.def.plant.harvestedThingDef;
                        IntVec3 pPos = plant.Position;
                        if (prodDef != null && yield > 0)
                        {
                            Thing prod = ThingMaker.MakeThing(prodDef, null);
                            prod.stackCount = yield;
                            GenPlace.TryPlaceThing(prod, pPos, map, ThingPlaceMode.Near, null, null, default(Rot4));
                            if (kind == JobGiver_PokemonCampWork.TaskForage)
                            {
                                MoteMaker.ThrowText(pPos.ToVector3Shifted(), map, string.Format("采摘 +{0}", yield), new Color(0.58f, 0.96f, 0.58f), 1.7f);
                            }
                        }
                        plant.PlantCollected(this.pawn, PlantDestructionMode.Cut);
                        if (kind == JobGiver_PokemonCampWork.TaskHarvest && PokemonColonyMod.Settings.enableAttributeColonyMechanics
                            && comp != null && comp.HasType("草") && Rand.Chance(isEcoHarvest ? 0.50f : 0.25f))
                        {
                            PokemonColonyMechanics.TryEnrichSoilCell(map, pPos);
                        }
                        done = true;
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskSow && this.job.plantDefToSow != null)
                {
                    IntVec3 c = this.TargetA.Cell;
                    if (c.InBounds(map) && c.GetPlant(map) == null && PlantUtility.CanNowPlantAt(this.job.plantDefToSow, c, map, false))
                    {
                        Plant spawnedPlant = (Plant)GenSpawn.Spawn(this.job.plantDefToSow, c, map, WipeMode.Vanish);
                        spawnedPlant.Growth = 0.05f;
                        if (spawnedPlant.sown == false)
                        {
                            spawnedPlant.sown = true;
                        }
                        if (PokemonColonyMod.Settings.enableAttributeColonyMechanics && comp != null && comp.HasType("草") && Rand.Chance(0.22f))
                        {
                            PokemonColonyMechanics.TryEnrichSoilCell(map, c);
                        }
                        done = true;
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskClean && target != null && !target.Destroyed)
                {
                    target.Destroy(DestroyMode.Vanish);
                    done = true;
                }
                else if ((kind == JobGiver_PokemonCampWork.TaskRepair || kind == JobGiver_PokemonCampWork.TaskBuild)
                    && target != null && !target.Destroyed)
                {
                    Frame fr = target as Frame;
                    if (fr != null && JobGiver_PokemonCampWork.HasFrameAllMaterials(fr))
                    {
                        ThingDef builtDef = fr.def.entityDefToBuild as ThingDef;
                        bool hasQuality = builtDef != null && (builtDef.HasComp(typeof(CompQuality)) || builtDef.HasComp(typeof(CompArt)));
                        float workGain = 140f * totalSpeed;
                        if (hasQuality)
                        {
                            float cap = Math.Max(0f, fr.WorkToBuild - 35f);
                            fr.workDone = Mathf.Min(cap, fr.workDone + workGain);
                            done = true;
                        }
                        else
                        {
                            fr.workDone += workGain;
                            if (fr.workDone >= fr.WorkToBuild)
                            {
                                fr.CompleteConstruction(this.pawn);
                            }
                            done = true;
                        }
                    }
                    else
                    {
                        CompBreakdownable cb = target.TryGetComp<CompBreakdownable>();
                        if (cb != null && cb.BrokenDown)
                        {
                            cb.Notify_Repaired();
                            MoteMaker.ThrowText(target.Position.ToVector3Shifted(), map, "抢修完成!", new Color(0.65f, 0.95f, 1.0f), 1.8f);
                            done = true;
                        }
                        else if (target.HitPoints < target.MaxHitPoints)
                        {
                            bool isRockReinforce = comp != null && comp.HasType("岩石");
                            int repHp = Mathf.Clamp(Mathf.RoundToInt(42f * totalSpeed * (isRockReinforce ? 1.45f : 1.0f)), 20, 180);
                            target.HitPoints = Math.Min(target.MaxHitPoints, target.HitPoints + repHp);
                            if (isRockReinforce)
                            {
                                if (target.HitPoints >= target.MaxHitPoints * 0.85f) target.HitPoints = target.MaxHitPoints;
                                Fire fireAt = target.Position.GetFirstThing<Fire>(map);
                                if (fireAt != null && !fireAt.Destroyed) fireAt.Destroy(DestroyMode.Vanish);
                                MoteMaker.ThrowText(target.Position.ToVector3Shifted(), map, "岩石加固·稳如磐石!", new Color(0.88f, 0.78f, 0.56f), 1.7f);
                            }
                            done = true;
                        }
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskWorkTable && target is Building_WorkTable)
                {
                    Building_WorkTable wt = (Building_WorkTable)target;
                    UnfinishedThing uft = JobGiver_PokemonCampWork.FindUnfinishedOnTable(wt, map);
                    if (uft != null && uft.workLeft > 100f)
                    {
                        uft.workLeft = Math.Max(90f, uft.workLeft - 240f * totalSpeed);
                        MoteMaker.ThrowText(wt.Position.ToVector3Shifted(), map, "协助赶工!", new Color(0.95f, 0.85f, 0.50f), 1.6f);
                        done = true;
                    }
                    else
                    {
                        Bill_Production bp = this.job.bill as Bill_Production;
                        if (bp != null && bp.ShouldDoNow() && JobGiver_PokemonCampWork.CanGatherIngredientsForRecipe(wt, bp, map))
                        {
                            done = ExecuteWorkTableBillAssist(this.pawn, wt, bp, map);
                        }
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskRefuel && target != null && !target.Destroyed)
                {
                    CompRefuelable cr = target.TryGetComp<CompRefuelable>();
                    if (cr != null && cr.FuelPercentOfMax < 0.95f)
                    {
                        cr.Refuel(Math.Min(12f, cr.GetFuelCountToFullyRefuel()));
                        MoteMaker.ThrowText(target.Position.ToVector3Shifted(), map, "火系免柴充能!", new Color(1.0f, 0.60f, 0.35f), 1.8f);
                        done = true;
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskResearch && target is Building_ResearchBench)
                {
                    if (Find.ResearchManager != null && Find.ResearchManager.GetProject(null) != null)
                    {
                        float benchFactor = target.GetStatValue(StatDefOf.ResearchSpeedFactor, true, -1);
                        float pts = 18f * totalSpeed * Math.Max(0.75f, benchFactor);
                        Find.ResearchManager.ResearchPerformed(pts, this.pawn);
                        bool isQRes = PokemonColonyMechanics.HasSynergy(this.pawn, comp, "量子科研");
                        MoteMaker.ThrowText(target.Position.ToVector3Shifted(), map,
                            string.Format(isQRes ? "量子科研 +{0:F0}" : "科研 +{0:F0}", pts),
                            isQRes ? new Color(0.55f, 0.95f, 1.0f) : new Color(0.65f, 0.88f, 1.0f), 1.6f);
                        done = true;
                    }
                }
                else if (kind == JobGiver_PokemonCampWork.TaskMine && target is Mineable)
                {
                    float mineDmg = 240f * totalSpeed;
                    IntVec3 dropAt = target.Position;
                    target.TakeDamage(new DamageInfo(DamageDefOf.Mining, mineDmg, 0f, -1f, this.pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, null, true, true, QualityCategory.Normal, true, false));
                    GameComponent_PokemonColony gcMine = GameComponent_PokemonColony.Instance;
                    float mineDropRate = (gcMine != null && gcMine.IsItemDropSandwichActive) ? 0.24f : 0.12f;
                    if (PokemonColonyMechanics.HasSynergy(this.pawn, comp, "深井矿业")) mineDropRate *= 1.85f;
                    if (map != null && dropAt.InBounds(map) && Rand.Chance(mineDropRate))
                    {
                        string mineBonusDef = Rand.Chance(0.68f)
                            ? PokemonExpandedItemCatalog.PickRandomFossilDefName()
                            : "PKC_HardStone";
                        ThingDef bDef = DefDatabase<ThingDef>.GetNamed(mineBonusDef, false);
                        if (bDef != null)
                        {
                            Thing bonusThing = ThingMaker.MakeThing(bDef, null);
                            GenPlace.TryPlaceThing(bonusThing, dropAt, map, ThingPlaceMode.Near, null, null, default(Rot4));
                            MoteMaker.ThrowText(dropAt.ToVector3Shifted(), map, "采掘发现·" + bonusThing.LabelCap + "!", new Color(1.0f, 0.85f, 0.42f), 2.4f);
                            Messages.Message(string.Format("{0} 采矿时从岩层深处发掘出了【{1}】！", this.pawn.LabelShortCap, bonusThing.LabelCap),
                                bonusThing, MessageTypeDefOf.PositiveEvent, false);
                        }
                    }
                    done = true;
                }
                else if (kind == JobGiver_PokemonCampWork.TaskCut && target is Plant)
                {
                    Plant pl = (Plant)target;
                    pl.PlantCollected(this.pawn, PlantDestructionMode.Chop);
                    done = true;
                }

                if (done && comp != null)
                {
                    comp.AddExperience(10, true);
                    comp.AddFriendship(2);
                }
            });
            yield return work;
        }

        private static int GetTaskAptitudeLevel(CompPokemon comp, int kind)
        {
            if (comp == null) return 1;
            if (kind == JobGiver_PokemonCampWork.TaskExtinguish) return PokemonWorkHelper.GetAptitudeLevel(comp, "firefight");
            if (kind == JobGiver_PokemonCampWork.TaskRescue) return PokemonWorkHelper.GetAptitudeLevel(comp, "rescue");
            if (kind == JobGiver_PokemonCampWork.TaskHeal) return PokemonWorkHelper.GetAptitudeLevel(comp, "medical");
            if (kind == JobGiver_PokemonCampWork.TaskClearBlight || kind == JobGiver_PokemonCampWork.TaskHarvest || kind == JobGiver_PokemonCampWork.TaskSow) return PokemonWorkHelper.GetAptitudeLevel(comp, "farming");
            if (kind == JobGiver_PokemonCampWork.TaskForage) return PokemonWorkHelper.GetAptitudeLevel(comp, "forage");
            if (kind == JobGiver_PokemonCampWork.TaskClean) return PokemonWorkHelper.GetAptitudeLevel(comp, "cleaning");
            if (kind == JobGiver_PokemonCampWork.TaskRepair) return PokemonWorkHelper.GetAptitudeLevel(comp, "repair");
            if (kind == JobGiver_PokemonCampWork.TaskBuild) return PokemonWorkHelper.GetAptitudeLevel(comp, "construction");
            if (kind == JobGiver_PokemonCampWork.TaskWorkTable) return PokemonWorkHelper.GetAptitudeLevel(comp, "crafting");
            if (kind == JobGiver_PokemonCampWork.TaskResearch) return PokemonWorkHelper.GetAptitudeLevel(comp, "research");
            if (kind == JobGiver_PokemonCampWork.TaskMine) return PokemonWorkHelper.GetAptitudeLevel(comp, "mining");
            if (kind == JobGiver_PokemonCampWork.TaskCut) return PokemonWorkHelper.GetAptitudeLevel(comp, "logging");
            return 2;
        }

        private static bool ExecuteWorkTableBillAssist(Pawn worker, Building_WorkTable wt, Bill_Production bp, Map map)
        {
            if (wt == null || bp == null || bp.recipe == null || map == null) return false;
            List<Thing> consumedSources = new List<Thing>();

            if (bp.recipe.ingredients != null)
            {
                for (int ii = 0; ii < bp.recipe.ingredients.Count; ii++)
                {
                    IngredientCount ic = bp.recipe.ingredients[ii];
                    int needed = -1;
                    foreach (IntVec3 c in GenRadial.RadialCellsAround(wt.Position, 16f, true))
                    {
                        if (!c.InBounds(map)) continue;
                        List<Thing> tl = new List<Thing>(c.GetThingList(map));
                        for (int ti = 0; ti < tl.Count; ti++)
                        {
                            Thing item = tl[ti];
                            if (item == null || item.Destroyed || item.def.category != ThingCategory.Item) continue;
                            if (item.IsForbidden(Faction.OfPlayer)) continue;
                            if (!ic.filter.Allows(item) || !bp.ingredientFilter.Allows(item)) continue;
                            if (needed < 0) needed = ic.CountRequiredOfFor(item.def, bp.recipe, bp);
                            int take = Math.Min(item.stackCount, needed);
                            if (take <= 0) continue;
                            Thing split = item.SplitOff(take);
                            consumedSources.Add(split);
                            needed -= take;
                            if (needed <= 0) break;
                        }
                        if (needed == 0) break;
                    }
                    if (needed > 0)
                    {
                        for (int ri = 0; ri < consumedSources.Count; ri++)
                        {
                            GenPlace.TryPlaceThing(consumedSources[ri], wt.InteractionCell.IsValid ? wt.InteractionCell : wt.Position, map, ThingPlaceMode.Near, null, null, default(Rot4));
                        }
                        return false;
                    }
                }
            }

            for (int ci = 0; ci < consumedSources.Count; ci++)
            {
                if (!consumedSources[ci].Destroyed)
                {
                    consumedSources[ci].Destroy(DestroyMode.Vanish);
                }
            }

            List<Thing> products = new List<Thing>();
            IntVec3 dropPos = wt.InteractionCell.IsValid && wt.InteractionCell.InBounds(map) ? wt.InteractionCell : wt.Position;
            if (bp.recipe.products != null)
            {
                for (int pi = 0; pi < bp.recipe.products.Count; pi++)
                {
                    ThingDefCountClass prodDef = bp.recipe.products[pi];
                    if (prodDef == null || prodDef.thingDef == null) continue;
                    Thing made = ThingMaker.MakeThing(prodDef.thingDef, null);
                    made.stackCount = prodDef.count;
                    products.Add(made);
                    GenPlace.TryPlaceThing(made, dropPos, map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
            }
            bp.Notify_IterationCompleted(worker, new List<Thing>());
            if (products.Count > 0)
            {
                MoteMaker.ThrowText(dropPos.ToVector3Shifted(), map, string.Format("助工产出【{0}】", products[0].LabelCap), new Color(0.70f, 1.0f, 0.72f), 1.9f);
            }
            return true;
        }
    }
}
