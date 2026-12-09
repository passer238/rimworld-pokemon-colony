using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimPoke
{
    public enum PokemonWorldSiteStatus { Active, Entered, Completed, Failed, Expired }

    public static class PokemonWorldHabitatService
    {
        public static IEnumerable<PokemonHabitatSite> Sites
        {
            get { return Find.WorldObjects.AllWorldObjects.OfType<PokemonHabitatSite>(); }
        }

        public static List<ThingDefCountClass> Cost(PokemonHabitatDef target)
        {
            return target.CanMigrate ? PokemonSurveyService.Price(PokemonSurveyService.Rules.siteCost)
                : SpecialEncounterRegistry.TrialCost(target, true);
        }

        public static string Check(Map map, PokemonHabitatDef target)
        {
            var settings = RimPokeMod.Settings;
            if (!settings.enableEcologyDirector || !settings.enableWorldHabitatSites)
                return PokemonEcologyDirector.Text("Disabled");
            if (!PokemonEcologyDirector.Home(map) || !map.Tile.Valid) return PokemonEcologyDirector.Text("NeedHome");
            if (target == null) return PokemonEcologyDirector.Text("SelectTarget");
            if (target.IsFossil) return PokemonEcologyDirector.Text("FossilOnly");
            if (!target.CanMigrate && !SpecialEncounterRegistry.HasDirectTrial(target))
                return PokemonEcologyDirector.Text("EvolutionOnly");
            var research = target.CanMigrate ? PokemonEcologyDefOf.PKC_LongRangeTracking : PokemonEcologyDefOf.PKC_LegendarySignalResearch;
            if (!research.IsFinished) return PokemonEcologyDirector.Text("Research", research.LabelCap);
            if (!PokemonSurveyService.HasBuilding(map, PokemonEcologyDefOf.PKC_EcologyStation))
                return PokemonEcologyDirector.Text("Building", PokemonEcologyDefOf.PKC_EcologyStation.LabelCap);
            if (!PokemonSurveyService.HasPermit(target)) return PokemonEcologyDirector.Text("NeedPermit");

            var sites = Sites.ToList();
            int capacity = Mathf.Clamp(settings.maxActiveHabitatSites, 1, 6);
            if (sites.Count >= capacity) return PokemonEcologyDirector.Text("SiteLimit", capacity);
            if (sites.Any(s => s.homeMapId == map.uniqueID && s.species == target.species.defName))
                return PokemonEcologyDirector.Text("AlreadyEncounter");
            if (!target.CanMigrate)
            {
                string blocked = SpecialEncounterRegistry.Eligibility(target, true);
                if (blocked != null) return blocked;
            }
            return PokemonSurveyService.MissingCost(map, Cost(target));
        }

        public static bool TileFits(PlanetTile tile, PokemonHabitatTag tag)
        {
            string biome = tile.Tile.PrimaryBiome.defName;
            Hilliness hills = tile.Tile.hilliness;
            switch (tag)
            {
                case PokemonHabitatTag.Forest: return biome.EndsWith("Forest", StringComparison.Ordinal) || biome == "TropicalRainforest";
                case PokemonHabitatTag.Wetland: return biome.Contains("Swamp") || biome == "ColdBog";
                case PokemonHabitatTag.Tropical: return biome.StartsWith("Tropical", StringComparison.Ordinal);
                case PokemonHabitatTag.Snow: return biome == "BorealForest" || biome == "Tundra" || biome == "ColdBog" || biome == "IceSheet";
                case PokemonHabitatTag.Desert: return biome.Contains("Desert") || biome == "AridShrubland";
                case PokemonHabitatTag.Cave:
                case PokemonHabitatTag.Mountain: return hills >= Hilliness.LargeHills;
                case PokemonHabitatTag.Coast:
                    if (biome.Contains("Swamp")) return true;
                    var grid = Find.WorldGrid;
                    for (int i = 0; i < grid.GetTileNeighborCount(tile); i++)
                    {
                        if (grid.GetTileNeighbor(tile, i).Tile.PrimaryBiome.defName == "Ocean") return true;
                    }
                    return false;
                case PokemonHabitatTag.Ruins: return hills >= Hilliness.SmallHills || biome == "AridShrubland";
                case PokemonHabitatTag.Magnetic: return hills >= Hilliness.SmallHills || biome == "AridShrubland";
                default: return false;
            }
        }

        private static bool FindTile(Map map, PokemonHabitatDef target, out PlanetTile tile)
        {
            Predicate<PlanetTile> fits = candidate => !Find.WorldObjects.AnyWorldObjectAt(candidate)
                && target.habitatTags.Any(tag => TileFits(candidate, tag));
            int maxDist = target.CanMigrate ? 22 : 32;
            if (target.CanMigrate && TileFinder.TryFindPassableTileWithTraversalDistance(map.Tile, 2, maxDist,
                out tile, candidate => fits(candidate) && target.WeightIn(candidate.Tile.PrimaryBiome.defName) > 0, true, TileFinderMode.Near))
                return true;
            return TileFinder.TryFindPassableTileWithTraversalDistance(map.Tile, 1, maxDist,
                out tile, fits, true, TileFinderMode.Near);
        }

        private static SitePartDef PartFor(PokemonHabitatTag tag)
        {
            switch (tag)
            {
                case PokemonHabitatTag.Cave: return PokemonEcologyDefOf.PKC_HabitatCave;
                case PokemonHabitatTag.Wetland:
                case PokemonHabitatTag.Coast: return PokemonEcologyDefOf.PKC_HabitatWetland;
                case PokemonHabitatTag.Tropical: return PokemonEcologyDefOf.PKC_HabitatTropical;
                case PokemonHabitatTag.Snow:
                case PokemonHabitatTag.Mountain: return PokemonEcologyDefOf.PKC_HabitatSnow;
                case PokemonHabitatTag.Desert: return PokemonEcologyDefOf.PKC_HabitatDesert;
                case PokemonHabitatTag.Ruins:
                case PokemonHabitatTag.Magnetic: return PokemonEcologyDefOf.PKC_HabitatRuins;
                default: return PokemonEcologyDefOf.PKC_HabitatForest;
            }
        }

        public static bool Create(Map map, PokemonHabitatDef target, out string reason)
        {
            reason = Check(map, target);
            if (reason != null) return false;
            PlanetTile tile;
            if (!FindTile(map, target, out tile))
                return PokemonEcologyDirector.Reject(target.CanMigrate ? "NoTile" : "NoSpecialTile", out reason);
            List<ThingDefCountClass> price = Cost(target);
            SitePartDef main = PartFor(target.habitatTags.First(tag => TileFits(tile, tag)));
            var site = (PokemonHabitatSite)SiteMaker.MakeSite(main, tile, null, false, 0f, PokemonEcologyDefOf.PKC_WildHabitatSite);
            site.species = target.species.defName;
            site.homeMapId = map.uniqueID;
            site.spawnSeed = Rand.Int;
            site.expiry = PokemonEcologyDirector.Now + PokemonEcologyDirector.Day *
                (target.CanMigrate ? (target.IsRareRegular ? 5 : 4) : 7);
            site.preventGravshipLanding = true;
            site.cost = price;
            if (!PokemonSurveyService.Pay(map, price, out reason)) return false;
            Find.WorldObjects.Add(site);
            if (!target.CanMigrate) SpecialEncounterRegistry.RecordSite(target, site.ID);
            PokemonSurveyService.SpendPermit(target);
            if (target.IsRareRegular || !target.CanMigrate)
                Find.LetterStack.ReceiveLetter(site.Label, site.GetInspectString(), LetterDefOf.PositiveEvent, new LookTargets(site));
            else
                Messages.Message(PokemonEcologyDirector.Text("SiteCreated", site.Label), site, MessageTypeDefOf.PositiveEvent);
            return true;
        }

        public static void Tick()
        {
            foreach (var site in Sites.ToList())
                site.UpdateEncounter();
        }
    }

    public class PokemonHabitatSite : Site
    {
        public string species;
        public int homeMapId;
        public int spawnSeed;
        public int expiry;
        public bool populated;
        public PokemonWorldSiteStatus status;
        public List<int> targets = new List<int>();
        public List<ThingDefCountClass> cost;

        public PokemonHabitatDef Habitat { get { return PokemonHabitatCatalog.Find(this.species); } }
        public override AcceptanceReport CanBeSettled { get { return false; } }
        public override string Label
        {
            get
            {
                var habitat = this.Habitat;
                if (habitat == null || this.parts.Count == 0) return this.def.LabelCap;
                string name = habitat.CanMigrate || habitat.IsFossil
                    ? this.MainSitePartDef.LabelCap.ToString() : SpecialEncounterRegistry.TrialName(habitat);
                return PokemonEcologyDirector.Text("SiteLabel", name, habitat.species.LabelCap);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref this.species, "pkcSpecies");
            Scribe_Values.Look(ref this.homeMapId, "pkcOriginMap");
            Scribe_Values.Look(ref this.spawnSeed, "pkcSpawnSeed");
            Scribe_Values.Look(ref this.expiry, "pkcExpiry");
            Scribe_Values.Look(ref this.populated, "pkcPopulated");
            Scribe_Values.Look(ref this.status, "pkcStatus");
            Scribe_Collections.Look(ref this.targets, "pkcTargetPawnIds", LookMode.Value);
            Scribe_Collections.Look(ref this.cost, "pkcSupplies", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.targets == null)
                this.targets = new List<int>();
        }

        public string Risk
        {
            get
            {
                var habitat = this.Habitat;
                return PokemonEcologyDirector.Text(habitat == null ? "RiskLow" :
                    !habitat.CanMigrate ? "RiskHigh" : habitat.IsRareRegular ? "RiskMedium" : "RiskLow");
            }
        }

        public override string GetInspectString()
        {
            Map home = Find.Maps.Find(map => map.uniqueID == this.homeMapId);
            float distance = home == null ? 0f : Find.WorldGrid.ApproxDistanceInTiles(home.Tile, this.Tile);
            return PokemonEcologyDirector.Text("SiteInfo", this.Tile.Tile.PrimaryBiome.LabelCap, distance, this.Risk)
                + "\n" + PokemonEcologyDirector.Text("SiteStatus" + this.status)
                + (this.status == PokemonWorldSiteStatus.Active || this.status == PokemonWorldSiteStatus.Entered
                    ? "\n" + PokemonEcologyDirector.Text("TimeLeft", Math.Max(0, this.expiry - PokemonEcologyDirector.Now).ToStringTicksToPeriod()) : "");
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            if (this.HasMap)
            {
                yield return new Command_Action
                {
                    defaultLabel = PokemonEcologyDirector.Text("VisitMap"),
                    action = () => CameraJumper.TryJump(new GlobalTargetInfo(this.Map.Center, this.Map))
                };
                yield return new Command_Action
                {
                    defaultLabel = PokemonEcologyDirector.Text("ReformCaravan"),
                    action = () => Find.WindowStack.Add(new Dialog_FormCaravan(this.Map, true, null, true))
                };
            }
            yield return new Command_Action
            {
                defaultLabel = PokemonEcologyDirector.Text("SiteDetails"),
                icon = this.ExpandingIcon,
                action = () => Find.WindowStack.Add(new Dialog_PokemonHabitatSite(this))
            };
            yield return new Command_Action
            {
                defaultLabel = PokemonEcologyDirector.Text("OpenDex"),
                action = () => MainTabWindow_Pokedex.OpenEcology(this.species, Find.Maps.Find(map => map.uniqueID == this.homeMapId))
            };
        }

        public override void Notify_MyMapAboutToBeRemoved()
        {
            Map map = this.Map;
            if (map != null)
            {
                PokemonEcologyState state = PokemonEcologyDirector.State;
                var attached = map.mapPawns.AllPawns.Where(pawn => !pawn.Dead && pawn.Faction == Faction.OfPlayer).ToList();
                if (attached.Any(pawn => pawn.IsFreeColonist && !pawn.Downed) && attached.All(pawn => pawn.Spawned))
                {
                    Map origin = Find.Maps.Find(m => m.uniqueID == this.homeMapId && m.IsPlayerHome);
                    CaravanExitMapUtility.ExitMapAndCreateCaravan(attached, Faction.OfPlayer, this.Tile, this.Tile,
                        origin == null ? PlanetTile.Invalid : origin.Tile);
                }
                foreach (Pawn pawn in attached)
                {
                    if (pawn.MapHeld != map) continue;
                    if (pawn.Spawned) pawn.DeSpawn();
                    if (pawn.holdingOwner != null)
                        pawn.holdingOwner.TryTransferToContainer(pawn, state.pending, false);
                    else
                        state.pending.TryAdd(pawn, false);
                }
                foreach (var pc in map.listerBuildings.AllBuildingsColonistOfClass<Building_PokemonPC>().ToList())
                {
                    while (pc.storedPawns.Count > 0 &&
                        pc.storedPawns.TryTransferToContainer(pc.storedPawns[pc.storedPawns.Count - 1], state.pending, false))
                    { }
                }
                foreach (Thing ball in map.listerThings.ThingsOfDef(PokemonDefOf.PKC_FilledPokeBall).ToList())
                {
                    var packed = ball as Thing_FilledPokeBall;
                    if (packed == null || packed.ContainedPawn == null || packed.ContainedPawn.Faction != Faction.OfPlayer) continue;
                    ball.DeSpawn();
                    if (!state.pending.TryAdd(ball, false)) GenSpawn.Spawn(ball, map.Center, map);
                }
            }
            if (this.status == PokemonWorldSiteStatus.Entered)
                this.status = PokemonWorldSiteStatus.Failed;
            base.Notify_MyMapAboutToBeRemoved();
        }

        public void UpdateEncounter()
        {
            var habitat = this.Habitat;
            if (this.status == PokemonWorldSiteStatus.Active && !this.populated && habitat != null && habitat.IsFossil)
            {
                this.status = PokemonWorldSiteStatus.Failed;
                Map home = Find.Maps.Find(m => m.uniqueID == this.homeMapId && m.IsPlayerHome);
                PokemonSurveyService.Refund(this.cost, home ?? Find.AnyPlayerHomeMap);
                Messages.Message(PokemonEcologyDirector.Text("FossilRefund"), MessageTypeDefOf.NeutralEvent);
                if (!this.HasMap) this.Destroy();
                return;
            }
            int now = PokemonEcologyDirector.Now;
            if ((this.status == PokemonWorldSiteStatus.Active || this.status == PokemonWorldSiteStatus.Entered) && now >= this.expiry)
            {
                this.status = PokemonWorldSiteStatus.Expired;
                Messages.Message(PokemonEcologyDirector.Text("SiteExpired", this.Label), MessageTypeDefOf.NeutralEvent);
                if (!this.HasMap) this.Destroy();
                return;
            }
            if (!this.HasMap && this.status != PokemonWorldSiteStatus.Active)
            {
                this.Destroy();
                return;
            }
            if (!this.HasMap || this.status != PokemonWorldSiteStatus.Entered) return;

            if (!this.Map.mapPawns.AllPawnsSpawned.Any(pawn => !pawn.Dead && this.targets.Contains(pawn.thingIDNumber)))
            {
                this.status = PokemonWorldSiteStatus.Failed;
                Messages.Message(PokemonEcologyDirector.Text("SiteLost", this.Label), MessageTypeDefOf.NeutralEvent);
            }
        }

        public void Complete(Pawn pawn)
        {
            if (this.status != PokemonWorldSiteStatus.Entered || !this.targets.Contains(pawn.thingIDNumber)) return;
            this.status = PokemonWorldSiteStatus.Completed;
            Find.LetterStack.ReceiveLetter(PokemonEcologyDirector.Text("SiteReward"),
                PokemonEcologyDirector.Text("SiteCaptured", pawn.def.LabelCap), LetterDefOf.PositiveEvent, pawn);
            Map map = this.Map;
            if (map == null) return;
            var habitat = this.Habitat;
            bool ordinary = habitat.CanMigrate || habitat.IsFossil;
            ThingDef reward = DefDatabase<ThingDef>.GetNamed(ordinary && !habitat.IsRareRegular
                ? "PKC_GreatBall" : "PKC_UltraBall");
            Thing ball = ThingMaker.MakeThing(reward);
            ball.stackCount = ordinary ? 2 : 3;
            if (!GenPlace.TryPlaceThing(ball, pawn.Position, map, ThingPlaceMode.Near))
                PokemonEcologyDirector.State.pending.TryAdd(ball);
        }
    }

    public class GenStep_PokemonHabitat : GenStep
    {
        public override int SeedPart { get { return 184037131; } }

        public override void Generate(Map map, GenStepParams parms)
        {
            var site = map.Parent as PokemonHabitatSite;
            if (site == null || site.populated) return;
            var habitat = site.Habitat;
            if (habitat == null || habitat.IsFossil) return;
            site.populated = true;
            Rand.PushState(site.spawnSeed);
            try
            {
                IntVec3 entry = MapGenerator.PlayerStartSpot;
                if (!entry.IsValid || !entry.InBounds(map) || !entry.Standable(map))
                    entry = CellFinder.RandomClosewalkCellNear(map.Center, map, 24);
                IntVec3 anchor;
                if (!CellFinder.TryFindRandomCellNear(map.Center, map, 36, cell => cell.Standable(map)
                    && map.reachability.CanReach(entry, cell, PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors)), out anchor))
                    anchor = entry;

                int targets = habitat.CanMigrate && !habitat.IsRareRegular ? Rand.RangeInclusive(1, 3) : 1;
                for (int i = 0; i < targets; i++)
                {
                    int level = habitat.CanMigrate ? (habitat.IsRareRegular ? 30 : 12) : 40;
                    Pawn pawn = PokemonEcologyDirector.Spawn(habitat, map, anchor, level + Rand.RangeInclusive(0, 7));
                    if (pawn == null) continue;
                    site.targets.Add(pawn.thingIDNumber);
                    if (!habitat.CanMigrate) SpecialEncounterRegistry.ApplyChallenge(habitat, pawn, map, true);
                    else if (habitat.IsRareRegular)
                        pawn.TryGetComp<CompPokemon>().ApplyAlphaPromotion(pawn, false);
                }

                var companions = PokemonHabitatCatalog.InBiome(map.Biome.defName)
                    .Where(d => d != habitat && d.CanMigrate).ToList();
                if (companions.Count == 0)
                    companions = habitat.habitatTags.SelectMany(PokemonHabitatCatalog.WithTag).Where(d => d != habitat && d.CanMigrate).Distinct().ToList();
                int number = Math.Min(6 - site.targets.Count, Rand.RangeInclusive(2, 4));
                for (int i = 0; i < number && companions.Count > 0; i++)
                {
                    IntVec3 cell = CellFinder.RandomClosewalkCellNear(anchor, map, 10);
                    PokemonEcologyDirector.Spawn(companions.RandomElement(), map, cell, habitat.IsRareRegular ? 24 : 12);
                }

                if (site.targets.Count > 0)
                {
                    site.status = PokemonWorldSiteStatus.Entered;
                    GameComponent_RimPoke.Instance.RegisterSeen(habitat.species.defName);
                }
                else
                {
                    site.status = PokemonWorldSiteStatus.Failed;
                    Map home = Find.Maps.Find(m => m.uniqueID == site.homeMapId);
                    PokemonSurveyService.AddPermit(habitat);
                    PokemonSurveyService.Refund(site.cost, home);
                }
                site.cost = null;
            }
            catch (Exception exception)
            {
                site.status = site.targets.Count > 0 ? PokemonWorldSiteStatus.Entered : PokemonWorldSiteStatus.Failed;
                if (site.targets.Count == 0)
                {
                    Map home = Find.Maps.Find(m => m.uniqueID == site.homeMapId);
                    PokemonSurveyService.AddPermit(habitat);
                    PokemonSurveyService.Refund(site.cost, home);
                    Messages.Message(PokemonEcologyDirector.Text("SpawnFailed"), MessageTypeDefOf.NegativeEvent);
                }
                site.cost = null;
                Log.Error("[RimPoke] Habitat population failed for " + site.species + ": " + exception);
            }
            finally
            {
                Rand.PopState();
            }
        }
    }
}
