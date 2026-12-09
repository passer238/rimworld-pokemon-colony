using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public enum ExpeditionMissionType { Resources, ScoutHabitat, TrackSpecies, CaptureSpecies }

    public class PokemonFieldExpedition : IExposable
    {
        public ExpeditionMissionType type;
        public string species;
        public string biome;
        public PokemonHabitatTag tag;
        public ThingDef ball;
        public int seed;
        public float successChance;
        public List<ThingDefCountClass> cost;

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.type, "pkcFieldType");
            Scribe_Values.Look(ref this.species, "pkcFieldSpecies");
            Scribe_Values.Look(ref this.biome, "pkcFieldBiome");
            Scribe_Values.Look(ref this.tag, "pkcFieldTag");
            Scribe_Defs.Look(ref this.ball, "pkcFieldBall");
            Scribe_Values.Look(ref this.seed, "pkcFieldSeed");
            Scribe_Values.Look(ref this.successChance, "pkcFieldChance");
            Scribe_Collections.Look(ref this.cost, "pkcFieldCost", LookMode.Deep);
        }

        public PokemonHabitatDef Target { get { return PokemonHabitatCatalog.Find(this.species); } }
        public string Label
        {
            get
            {
                PokemonHabitatDef target = this.Target;
                return PokemonEcologyDirector.Text("Exp" + this.type) + " · " +
                    (target != null ? target.species.LabelCap.ToString() : Dialog_PokemonEcologyStation.RegionName(this.biome, this.tag));
            }
        }
    }

    public static class PokemonPassiveCaptureService
    {
        public static Building_ExpeditionBoard Board(Map map)
        {
            return map == null ? null : map.listerBuildings.AllBuildingsColonistOfClass<Building_ExpeditionBoard>()
                .OrderBy(board => board.IsExpeditionActive).FirstOrDefault();
        }

        public static List<ThingDef> Balls(bool rare)
        {
            string[] names = rare ? new[] { "PKC_GreatBall", "PKC_UltraBall" }
                : new[] { "PKC_PokeBall", "PKC_GreatBall", "PKC_UltraBall", "PKC_NestBall", "PKC_LureBall" };
            return names.Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name)).Where(def => def != null).ToList();
        }

        public static List<ThingDefCountClass> Cost(ExpeditionMissionType type, PokemonHabitatDef target, ThingDef ball)
        {
            if (type == ExpeditionMissionType.ScoutHabitat)
                return PokemonSurveyService.Price(PokemonSurveyService.Rules.scoutCost);
            if (type == ExpeditionMissionType.TrackSpecies)
                return PokemonSurveyService.Price(PokemonSurveyService.Rules.trackCost);

            int berries = target.IsRareRegular ? 15 : 10;
            var price = PokemonSurveyService.Price(new[]
            {
                new ThingDefCountClass(DefDatabase<ThingDef>.GetNamed("PKC_OranBerry"), berries)
            });
            price.Add(new ThingDefCountClass(ball, 3));
            return price;
        }

        public static string Check(Building_ExpeditionBoard board, ExpeditionMissionType type, PokemonHabitatDef target,
            string biome, PokemonHabitatTag tag, ThingDef ball)
        {
            if (!PokemonEcologyDirector.Enabled) return PokemonEcologyDirector.Text("Disabled");
            if (type == ExpeditionMissionType.CaptureSpecies && !RimPokeMod.Settings.enablePassiveCapture)
                return PokemonEcologyDirector.Text("Disabled");
            if (board == null || !board.Spawned || board.Faction != Faction.OfPlayer)
                return PokemonEcologyDirector.Text("NeedBoard");
            if (board.IsExpeditionActive) return PokemonEcologyDirector.Text("AlreadyRunning");
            Map map = board.Map;
            if (!PokemonEcologyDirector.Home(map)) return PokemonEcologyDirector.Text("NeedHome");
            ResearchProjectDef project = type == ExpeditionMissionType.CaptureSpecies
                ? PokemonEcologyDefOf.PKC_PokemonFieldCapture : PokemonEcologyDefOf.PKC_EcologyObservation;
            if (!project.IsFinished) return PokemonEcologyDirector.Text("Research", project.LabelCap);
            if (type == ExpeditionMissionType.ScoutHabitat)
            {
                if (!PokemonSurveyService.RegionPool(biome, tag).Any(d =>
                    (d.CanMigrate || PokemonEcologyDefOf.PKC_LegendarySignalResearch.IsFinished &&
                        SpecialEncounterRegistry.HasDirectTrial(d))
                    && PokemonSurveyService.Status(d) < PokemonSurveyStatus.Located))
                    return PokemonEcologyDirector.Text("NoClues");
            }
            else
            {
                if (target == null) return PokemonEcologyDirector.Text("SelectTarget");
                if (target.IsFossil) return PokemonEcologyDirector.Text("FossilOnly");
                if (!target.CanMigrate) return PokemonEcologyDirector.Text("OrdinaryOnly");
                if (PokemonSurveyService.Status(target) < PokemonSurveyStatus.Rumored)
                    return PokemonEcologyDirector.Text("NeedClue");
                PokemonSurveyRecord report = PokemonEcologyDirector.State.Record(target.species.defName);
                if (type == ExpeditionMissionType.TrackSpecies && report != null && report.permits >= 3)
                    return PokemonEcologyDirector.Text("PermitFull");
                if (type == ExpeditionMissionType.CaptureSpecies)
                {
                    if (report == null || report.permits <= 0) return PokemonEcologyDirector.Text("NeedPermit");
                    if (report.passiveReady > PokemonEcologyDirector.Now)
                        return PokemonEcologyDirector.Text("Cooldown", (report.passiveReady - PokemonEcologyDirector.Now).ToStringTicksToPeriod());
                    if (!Balls(target.IsRareRegular).Contains(ball)) return PokemonEcologyDirector.Text("PickBall");
                }
                if (Find.Maps.Any(m => m.listerBuildings.AllBuildingsColonistOfClass<Building_ExpeditionBoard>()
                    .Any(other => other.fieldExpedition != null && other.fieldExpedition.species == target.species.defName
                        && other.fieldExpedition.type == type)))
                    return PokemonEcologyDirector.Text("AlreadyRunning");
            }
            return PokemonSurveyService.MissingCost(map, Cost(type, target, ball));
        }

        public static string TeamCheck(ExpeditionMissionType type, PokemonHabitatDef target, List<Pawn> team)
        {
            if (team.Count < 1 || team.Count > 6) return PokemonEcologyDirector.Text("PickTeam");
            if (type == ExpeditionMissionType.CaptureSpecies)
            {
                if (!team.Any(p => p.TryGetComp<CompPokemon>().EffectiveLevel >= 15))
                    return PokemonEcologyDirector.Text("NeedLevel", 15);
                if (target.IsRareRegular && (team.Count < 2 || !team.Any(p => p.TryGetComp<CompPokemon>().EffectiveLevel >= 25)))
                    return PokemonEcologyDirector.Text("NeedRareTeam");
            }
            return null;
        }

        public static void Preview(Map map, PokemonFieldExpedition mission, List<Pawn> team, out int duration, out float chance)
        {
            PokemonHabitatDef target = mission.Target;
            var partners = team.Select(pawn => pawn.TryGetComp<CompPokemon>()).Where(comp => comp != null).ToList();
            float level = partners.Count == 0 ? 0f : (float)partners.Average(comp => comp.EffectiveLevel);
            int matches = partners.Count(comp =>
            {
                PokemonHabitatDef habitat = PokemonHabitatCatalog.Find(comp.parent.def.defName);
                return target != null && (comp.HasType(target.Pokemon.primaryType)
                    || habitat != null && habitat.habitatTags.Intersect(target.habitatTags).Any())
                    || target == null && habitat != null && (string.IsNullOrEmpty(mission.biome)
                        ? habitat.habitatTags.Contains(mission.tag) : habitat.WeightIn(mission.biome) > 0f);
            });
            int time = mission.type == ExpeditionMissionType.ScoutHabitat ? 36000
                : mission.type == ExpeditionMissionType.TrackSpecies ? 66000
                : target != null && target.IsRareRegular ? 120000 : 90000;
            if (target != null && target.WeightIn(map.Biome.defName) <= 0f) time += 15000;
            float reduction = Mathf.Clamp(level * 0.003f + matches * 0.06f + partners.Count * 0.025f, 0f, 0.45f);
            duration = Math.Max(10000, Mathf.RoundToInt(time * (1f - reduction) / PokemonEcologyDirector.Pace));
            if (mission.type != ExpeditionMissionType.CaptureSpecies || target == null || mission.ball == null)
            {
                chance = 1f;
                return;
            }

            var ball = mission.ball.GetCompProperties<CompProperties_TargetEffectCapture>();
            var record = PokemonEcologyDirector.State.Record(target.species.defName);
            float baseChance = Mathf.Clamp(target.Pokemon.catchRate * (ball == null ? 1f : ball.ballMultiplier), 0.1f, 0.70f);
            chance = Mathf.Clamp(baseChance + level * 0.003f + matches * 0.045f + partners.Count * 0.035f, 0.30f, 0.92f);
            if (record != null && record.passiveFailures >= 2) chance = 1f;
        }

        public static void Finish(Building_ExpeditionBoard board, PokemonFieldExpedition expedition)
        {
            PokemonHabitatDef target = expedition.Target;
            Map map = board.Map;
            if (expedition.type == ExpeditionMissionType.ScoutHabitat)
            {
                if (PokemonSurveyService.Scout(map, expedition.biome, expedition.tag, expedition.seed) == 0)
                    PokemonSurveyService.Refund(expedition.cost, map);
                return;
            }
            if (target == null || target.IsFossil)
            {
                PokemonSurveyService.Refund(expedition.cost, map);
                return;
            }
            if (expedition.type == ExpeditionMissionType.TrackSpecies)
            {
                PokemonSurveyService.AddPermit(target);
                Messages.Message(PokemonEcologyDirector.Text("TrackDone", target.species.LabelCap), board, MessageTypeDefOf.PositiveEvent);
                return;
            }

            if (!target.CanMigrate || expedition.ball == null)
            {
                PokemonSurveyService.AddPermit(target);
                PokemonSurveyService.Refund(expedition.cost, map);
                return;
            }

            var record = PokemonEcologyDirector.State.Record(expedition.species, true);
            var random = new System.Random(expedition.seed);
            if (random.NextDouble() < expedition.successChance)
            {
                Pawn pawn = PokemonEcologyDirector.NewWild(target, map, target.Pokemon.baseLevel + random.Next(0, 6));
                if (Deliver(pawn, map, expedition.ball, true))
                {
                    record.passiveFailures = 0;
                    return;
                }
                PokemonSurveyService.AddPermit(target);
                PokemonSurveyService.Refund(expedition.cost, map);
                Messages.Message(PokemonEcologyDirector.Text("SpawnFailed"), board, MessageTypeDefOf.NegativeEvent);
                return;
            }
            record.passiveFailures++;
            Messages.Message(PokemonEcologyDirector.Text("ExpMiss", target.species.LabelCap, record.passiveFailures), board, MessageTypeDefOf.NeutralEvent);
        }

        public static bool Deliver(Pawn pawn, Map map, ThingDef ballDef, bool autoDeposit)
        {
            if (pawn == null || pawn.Dead || pawn.Spawned || pawn.holdingOwner != null || PokemonDefOf.PKC_FilledPokeBall == null)
                return false;
            var comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                pawn.Destroy();
                return false;
            }
            if (pawn.IsWorldPawn()) Find.WorldPawns.RemovePawn(pawn);

            comp.PrepareFieldCapture(pawn);
            var props = ballDef.GetCompProperties<CompProperties_TargetEffectCapture>();
            var packed = (Thing_FilledPokeBall)ThingMaker.MakeThing(PokemonDefOf.PKC_FilledPokeBall);
            if (!packed.innerContainer.TryAdd(pawn, false))
            {
                packed.Destroy();
                pawn.Destroy();
                return false;
            }
            var pending = PokemonEcologyDirector.State.pending;
            if (!pending.TryAdd(packed, false))
            {
                packed.innerContainer.Remove(pawn);
                packed.Destroy();
                pawn.Destroy();
                return false;
            }
            CompTargetEffect_CapturePokemon.FinalizeCapture(null, pawn, comp, props == null ? 1f : props.ballMultiplier,
                props == null ? "" : props.ballRule, ballDef.defName);
            Building_PokemonPC pc = autoDeposit ? Building_ExpeditionBoard.FindBestPcOnMap(map) : null;
            if (pc != null && packed.innerContainer.TryTransferToContainer(pawn, pc.storedPawns, false))
            {
                pending.Remove(packed);
                packed.Destroy();
                CompTargetEffect_CapturePokemon.RegisterCapture(pawn, comp);
                Messages.Message(PokemonEcologyDirector.Text("ExpStored", pawn.def.LabelCap), pc, MessageTypeDefOf.PositiveEvent);
            }
            else
                Messages.Message(PokemonEcologyDirector.Text("PendingFor", pawn.def.LabelCap), MessageTypeDefOf.PositiveEvent);
            return true;
        }

        public static bool Claim(Map map, IntVec3 cell, Thing item)
        {
            var state = PokemonEcologyDirector.State;
            if (!PokemonEcologyDirector.Home(map) || !state.pending.Contains(item)) return false;
            Pawn captured = (item as Thing_FilledPokeBall) == null ? null : ((Thing_FilledPokeBall)item).ContainedPawn;
            if (captured != null && captured.Dead) captured = null;

            Building_PokemonPC pc = captured != null ? Building_ExpeditionBoard.FindBestPcOnMap(map) : null;
            var packed = item as Thing_FilledPokeBall;
            if (pc != null && packed.innerContainer.TryTransferToContainer(captured, pc.storedPawns, false))
            {
                state.pending.Remove(packed);
                packed.Destroy();
            }
            else
            {
                Thing dropped;
                if (!state.pending.TryDrop(item, cell, map, ThingPlaceMode.Near, out dropped))
                    return false;
            }
            if (captured != null)
                CompTargetEffect_CapturePokemon.RegisterCapture(captured, captured.TryGetComp<CompPokemon>());
            return true;
        }
    }

    public partial class Building_ExpeditionBoard
    {
        public PokemonFieldExpedition fieldExpedition;

        internal bool CheckTeam(List<Pawn> team, List<Building_PokemonPC> pcs)
        {
            if (team == null || team.Count < 1 || team.Count > 6 || team.Count != team.Distinct().Count()) return false;
            for (int i = 0; i < team.Count; i++)
            {
                Pawn pawn = team[i];
                var pc = pcs != null && i < pcs.Count ? pcs[i] : null;
                if (pawn == null || pawn.Dead || pawn.Downed || pawn.Faction != Faction.OfPlayer
                    || pawn.MentalState != null || pawn.TryGetComp<CompPokemon>() == null) return false;
                if (pc != null ? pc.Map != this.Map || !pc.storedPawns.Contains(pawn)
                    : !pawn.Spawned || pawn.Map != this.Map) return false;
            }
            return true;
        }

        internal bool TakeTeam(List<Pawn> team, List<Building_PokemonPC> pcs)
        {
            this.fromPcFlags.Clear();
            for (int i = 0; i < team.Count; i++)
            {
                Pawn pawn = team[i];
                var pc = pcs != null && i < pcs.Count ? pcs[i] : null;
                if (pc != null)
                {
                    if (!pc.storedPawns.TryTransferToContainer(pawn, this.expeditionPawns, false))
                    {
                        this.ReturnTeam(this.Map, this.Position, false, false);
                        return false;
                    }
                }
                else
                {
                    IntVec3 cell = pawn.Position;
                    pawn.DeSpawn();
                    if (!this.expeditionPawns.TryAdd(pawn, false))
                    {
                        GenSpawn.Spawn(pawn, cell, this.Map);
                        this.ReturnTeam(this.Map, this.Position, false, false);
                        return false;
                    }
                }
                this.fromPcFlags.Add(pc != null);
            }
            return true;
        }

        public bool LaunchField(PokemonFieldExpedition mission, List<Pawn> team, List<Building_PokemonPC> pcs, out string reason)
        {
            reason = PokemonPassiveCaptureService.Check(this, mission.type, mission.Target, mission.biome, mission.tag, mission.ball);
            if (reason != null) return false;
            if (!this.CheckTeam(team, pcs)) return PokemonEcologyDirector.Reject("PickTeam", out reason);
            reason = PokemonPassiveCaptureService.TeamCheck(mission.type, mission.Target, team);
            if (reason != null) return false;
            Map map = this.Map;
            mission.cost = PokemonPassiveCaptureService.Cost(mission.type, mission.Target, mission.ball);
            if (!PokemonSurveyService.Pay(map, mission.cost, out reason)) return false;
            int duration;
            PokemonPassiveCaptureService.Preview(map, mission, team, out duration, out mission.successChance);

            if (!this.TakeTeam(team, pcs))
            {
                PokemonSurveyService.Refund(mission.cost, map);
                return PokemonEcologyDirector.Reject("TeamChanged", out reason);
            }
            if (mission.type == ExpeditionMissionType.CaptureSpecies)
            {
                PokemonSurveyService.SpendPermit(mission.Target);
                PokemonEcologyDirector.State.Record(mission.species).passiveReady = PokemonEcologyDirector.Now + duration +
                    Math.Max(1, Mathf.RoundToInt(PokemonEcologyDirector.Day / PokemonEcologyDirector.Pace));
            }
            mission.seed = Rand.Int;
            this.fieldExpedition = mission;
            this.startTick = PokemonEcologyDirector.Now;
            this.finishTick = this.startTick + duration;
            return true;
        }

        private void CompleteField()
        {
            var mission = this.fieldExpedition;
            if (!this.expeditionPawns.OfType<Pawn>().Any(pawn => !pawn.Dead && !pawn.Destroyed))
            {
                this.CancelField(this.MapHeld, this.PositionHeld);
                return;
            }
            this.fieldExpedition = null;
            this.ReturnTeam(this.Map, this.Position, true, false);
            PokemonPassiveCaptureService.Finish(this, mission);
        }

        private void CancelField(Map map, IntVec3 cell)
        {
            var mission = this.fieldExpedition;
            this.fieldExpedition = null;
            if (!PokemonEcologyDirector.Home(map))
            {
                map = Find.AnyPlayerHomeMap;
                cell = map == null ? IntVec3.Invalid : map.Center;
            }
            this.ReturnTeam(map, cell, false, false);
            if (mission == null) return;
            if (mission.type == ExpeditionMissionType.CaptureSpecies && mission.Target != null)
            {
                PokemonSurveyService.AddPermit(mission.Target);
                PokemonEcologyDirector.State.Record(mission.species).passiveReady = 0;
            }
            PokemonSurveyService.Refund(mission.cost, map);
            Messages.Message(PokemonEcologyDirector.Text("ExpRefund"), MessageTypeDefOf.NeutralEvent);
        }

        private int ReturnTeam(Map map, IntVec3 cell, bool reward, bool jackpot)
        {
            int returnedToPc = 0;
            for (int i = this.expeditionPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = this.expeditionPawns[i];
                bool wantPc = i < this.fromPcFlags.Count && this.fromPcFlags[i];
                if (pawn.Destroyed)
                {
                    this.expeditionPawns.Remove(pawn);
                    continue;
                }
                var comp = pawn.TryGetComp<CompPokemon>();
                if (reward && comp != null && !pawn.Dead)
                {
                    comp.AddExperience(jackpot ? 95 : 55, false);
                    comp.AddFriendship(jackpot ? 20 : 12);
                }
                var pc = wantPc && !pawn.Dead ? FindBestPcOnMap(map) : null;
                if (pc != null && this.expeditionPawns.TryTransferToContainer(pawn, pc.storedPawns, false))
                {
                    returnedToPc++;
                    continue;
                }
                IntVec3 spot;
                if (map != null && cell.InBounds(map) &&
                    CellFinder.TryFindRandomCellNear(cell, map, 7, c => c.Standable(map), out spot) && !pawn.Dead)
                {
                    this.expeditionPawns.Remove(pawn);
                    GenSpawn.Spawn(pawn, spot, map);
                    continue;
                }
                var state = PokemonEcologyDirector.State;
                if (!this.expeditionPawns.TryTransferToContainer(pawn, state.pending, false))
                {
                    this.expeditionPawns.Remove(pawn);
                    Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
                }
            }
            this.activeRouteIndex = -1;
            this.fromPcFlags.Clear();
            return returnedToPc;
        }
    }
}
