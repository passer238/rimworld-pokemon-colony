using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimPoke
{
    public enum PokemonSurveyStatus { Unknown, Rumored, Located, Tracked }
    public enum EcologyMissionKind { ScoutRegion, TrackSpecies, LureMigration, SpecialInvestigation }
    public enum EcologyMissionStatus { Running, Waiting, Completed, Cancelled }
    public enum EcologyDifficulty { Standard, Natural, Collector }

    public sealed class PokemonSurveyRecord : IExposable
    {
        public string species;
        public PokemonSurveyStatus status;
        public int permits;
        public int lureFailures;
        public int lureReady;
        public int passiveFailures;
        public int passiveReady;

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.species, "pkcSurveySpecies");
            Scribe_Values.Look(ref this.status, "pkcSurveyStatus");
            Scribe_Values.Look(ref this.permits, "pkcSurveyPermits");
            Scribe_Values.Look(ref this.lureFailures, "pkcSurveyLureFailures");
            Scribe_Values.Look(ref this.lureReady, "pkcSurveyLureReady");
            Scribe_Values.Look(ref this.passiveFailures, "pkcSurveyPassiveFailures");
            Scribe_Values.Look(ref this.passiveReady, "pkcSurveyPassiveReady");
        }
    }

    public sealed class PokemonEcologyMission : IExposable
    {
        public int id;
        public int mapId;
        public string species;
        public string region;
        public PokemonHabitatTag tag;
        public EcologyMissionKind kind;
        public EcologyMissionStatus status;
        public int start;
        public int finish;
        public int seed;
        public float workTotal;
        public float workRemaining;
        public List<ThingDefCountClass> cost;

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.id, "pkcMissionId");
            Scribe_Values.Look(ref this.mapId, "pkcMissionMapId");
            Scribe_Values.Look(ref this.species, "pkcMissionSpecies");
            Scribe_Values.Look(ref this.region, "pkcMissionRegion");
            Scribe_Values.Look(ref this.tag, "pkcMissionTag");
            Scribe_Values.Look(ref this.kind, "pkcMissionKind");
            Scribe_Values.Look(ref this.status, "pkcMissionStatus");
            Scribe_Values.Look(ref this.start, "pkcMissionStart");
            Scribe_Values.Look(ref this.finish, "pkcMissionFinish");
            Scribe_Values.Look(ref this.seed, "pkcMissionSeed");
            Scribe_Values.Look(ref this.workTotal, "pkcMissionWorkTotal");
            Scribe_Values.Look(ref this.workRemaining, "pkcMissionWorkRemaining");
            Scribe_Collections.Look(ref this.cost, "pkcMissionCost", LookMode.Deep);
        }
    }

    public sealed class PokemonMigrationHistory : IExposable
    {
        public int mapId;
        public List<string> recent = new List<string>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.mapId, "pkcMigrationMapId");
            Scribe_Collections.Look(ref this.recent, "pkcMigrationRecent", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.recent == null) this.recent = new List<string>();
        }
    }

    public sealed class PokemonSpecialEncounter : IExposable
    {
        public string species;
        public int pawnId = -1;
        public int readyTick;
        public int daysActiveUntil;
        public int siteId = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.species, "pkcSpecialSpecies");
            Scribe_Values.Look(ref this.pawnId, "pkcSpecialPawnId", -1);
            Scribe_Values.Look(ref this.readyTick, "pkcSpecialReadyTick");
            Scribe_Values.Look(ref this.daysActiveUntil, "pkcSpecialActiveUntil");
            Scribe_Values.Look(ref this.siteId, "pkcSpecialSiteId", -1);
        }
    }

    public sealed class PokemonEcologyState : IExposable, IThingHolder
    {
        private int nextMissionId = 1;
        private List<PokemonSurveyRecord> records = new List<PokemonSurveyRecord>();
        private Dictionary<string, PokemonSurveyRecord> bySpecies = new Dictionary<string, PokemonSurveyRecord>(StringComparer.Ordinal);
        public List<PokemonEcologyMission> missions = new List<PokemonEcologyMission>();
        public List<PokemonMigrationHistory> migrations = new List<PokemonMigrationHistory>();
        public List<PokemonSpecialEncounter> specialEncounters = new List<PokemonSpecialEncounter>();
        public ThingOwner<Thing> pending;

        public PokemonEcologyState()
        {
            this.pending = new ThingOwner<Thing>(this, false, LookMode.Deep);
        }

        public int NewMissionId() { return this.nextMissionId++; }

        public PokemonSurveyRecord Record(string species, bool create = false)
        {
            PokemonSurveyRecord result;
            if (this.bySpecies.TryGetValue(species, out result)) return result;
            if (!create) return null;
            result = new PokemonSurveyRecord { species = species };
            this.records.Add(result);
            this.bySpecies.Add(species, result);
            return result;
        }

        public void Raise(string species, PokemonSurveyStatus status)
        {
            PokemonSurveyRecord record = this.Record(species, true);
            if (status > record.status) record.status = status;
        }

        public IReadOnlyList<string> Recent(Map map)
        {
            PokemonMigrationHistory history = this.migrations.Find(x => x.mapId == map.uniqueID);
            return history != null ? history.recent : null;
        }

        public void RecordMigration(Map map, string species)
        {
            PokemonMigrationHistory history = this.migrations.Find(x => x.mapId == map.uniqueID);
            if (history == null)
            {
                history = new PokemonMigrationHistory { mapId = map.uniqueID };
                this.migrations.Add(history);
            }
            history.recent.Add(species);
            if (history.recent.Count > 3) history.recent.RemoveAt(0);
        }

        public IThingHolder ParentHolder { get { return null; } }
        public ThingOwner GetDirectlyHeldThings() { return this.pending; }
        public void GetChildHolders(List<IThingHolder> children)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(children, this.pending);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref this.nextMissionId, "pkcEcologyNextMissionId", 1);
            Scribe_Collections.Look(ref this.records, "pkcEcologyReports", LookMode.Deep);
            Scribe_Collections.Look(ref this.missions, "pkcEcologyMissions", LookMode.Deep);
            Scribe_Collections.Look(ref this.migrations, "pkcEcologyMigrationHistory", LookMode.Deep);
            Scribe_Collections.Look(ref this.specialEncounters, "pkcEcologySpecialEncounters", LookMode.Deep);
            Scribe_Deep.Look(ref this.pending, "pkcEcologyPending", this);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (this.records == null) this.records = new List<PokemonSurveyRecord>();
                if (this.missions == null) this.missions = new List<PokemonEcologyMission>();
                if (this.migrations == null) this.migrations = new List<PokemonMigrationHistory>();
                if (this.specialEncounters == null) this.specialEncounters = new List<PokemonSpecialEncounter>();
                if (this.pending == null) this.pending = new ThingOwner<Thing>(this, false, LookMode.Deep);
                this.bySpecies = this.records.Where(x => x != null && !string.IsNullOrEmpty(x.species))
                    .GroupBy(x => x.species, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            }
        }
    }

    public class PokemonEcologyRulesDef : Def
    {
        public List<ThingDefCountClass> scoutCost;
        public List<ThingDefCountClass> trackCost;
        public List<ThingDefCountClass> lureCost;
        public List<ThingDefCountClass> siteCost;
        public List<ThingDefCountClass> specialSurveyCost;
        public List<ThingDefCountClass> specialSiteCost;
        public List<ThingDefCountClass> beaconCost;
        public int scoutTicks = 30000;
        public int trackTicks = 60000;
        public int lureTicks = 30000;
        public int lureCooldown = 120000;
        public float lureChance = 0.75f;
        public int specialSurveyTicks = 120000;
        public int specialCooldown = 300000;
    }

    [DefOf]
    public static class PokemonEcologyDefOf
    {
        public static PokemonEcologyRulesDef PKC_EcologyRules;
        public static ResearchProjectDef PKC_EcologyObservation;
        public static ResearchProjectDef PKC_LongRangeTracking;
        public static ResearchProjectDef PKC_EcologicalEngineering;
        public static ResearchProjectDef PKC_PokemonFieldCapture;
        public static ResearchProjectDef PKC_LegendarySignalResearch;
        public static ThingDef PKC_EcologyStation;
        public static ThingDef PKC_EcologyRegulator;
        public static ThingDef PKC_LegendaryBeacon;
        public static JobDef PKC_EcologySurveyWork;
        public static WorldObjectDef PKC_WildHabitatSite;
        public static SitePartDef PKC_HabitatForest;
        public static SitePartDef PKC_HabitatCave;
        public static SitePartDef PKC_HabitatWetland;
        public static SitePartDef PKC_HabitatTropical;
        public static SitePartDef PKC_HabitatSnow;
        public static SitePartDef PKC_HabitatDesert;
        public static SitePartDef PKC_HabitatRuins;

        static PokemonEcologyDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PokemonEcologyDefOf));
        }
    }
}
