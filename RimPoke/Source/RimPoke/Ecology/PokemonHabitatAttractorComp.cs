using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class CompProperties_PokemonHabitatAttractor : CompProperties
    {
        public int radius = 7;
        public int evaluationTicks = 5000;
        public int interval = 60000;
        public int supplyPerAttempt = 3;
        public float baseChance = 0.18f;

        public CompProperties_PokemonHabitatAttractor()
        {
            this.compClass = typeof(PokemonHabitatAttractorComp);
        }
    }

    public class PokemonHabitatAttractorComp : ThingComp
    {
        private PokemonHabitatTag environment = PokemonHabitatTag.Forest;
        private string selectedSpecies;
        private bool enabled;
        private int score;
        private int nextEvaluation;
        private int nextLure;
        private int stability;
        private int misses;

        private CompProperties_PokemonHabitatAttractor Props { get { return (CompProperties_PokemonHabitatAttractor)this.props; } }
        private CompRefuelable Supplies { get { return this.parent.TryGetComp<CompRefuelable>(); } }
        private bool Powered { get { return this.parent.TryGetComp<CompPowerTrader>().PowerOn; } }

        public static readonly PokemonHabitatTag[] Environments =
        {
            PokemonHabitatTag.Wetland, PokemonHabitatTag.Forest, PokemonHabitatTag.Snow,
            PokemonHabitatTag.Cave, PokemonHabitatTag.Magnetic,
            PokemonHabitatTag.Tropical, PokemonHabitatTag.Desert, PokemonHabitatTag.Ruins
        };

        public static int Limit
        {
            get { return PokemonEcologyDefOf.PKC_PokemonFieldCapture.IsFinished ? 4 : 2; }
        }

        public static int ActiveCount(Map map)
        {
            return map.listerThings.ThingsOfDef(PokemonEcologyDefOf.PKC_EcologyRegulator).Count(thing =>
            {
                var comp = thing.TryGetComp<PokemonHabitatAttractorComp>();
                return comp != null && comp.enabled && thing.Faction == Faction.OfPlayer;
            });
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref this.environment, "pkcHabitatEnvironment", PokemonHabitatTag.Forest);
            Scribe_Values.Look(ref this.selectedSpecies, "pkcHabitatTarget");
            Scribe_Values.Look(ref this.enabled, "pkcHabitatEnabled");
            Scribe_Values.Look(ref this.nextLure, "pkcHabitatNextLure");
            Scribe_Values.Look(ref this.stability, "pkcHabitatStability");
            Scribe_Values.Look(ref this.misses, "pkcHabitatMisses");
        }

        private bool Matching(PokemonHabitatDef def)
        {
            if (def.habitatTags.Contains(this.environment)) return true;
            if (this.environment == PokemonHabitatTag.Wetland)
                return def.habitatTags.Contains(PokemonHabitatTag.Coast);
            if (this.environment == PokemonHabitatTag.Cave)
                return def.habitatTags.Contains(PokemonHabitatTag.Mountain);
            return false;
        }

        public List<PokemonHabitatDef> Targets()
        {
            return PokemonHabitatCatalog.Regular.Where(def => Matching(def) &&
                PokemonSurveyService.Status(def) >= PokemonSurveyStatus.Located).ToList();
        }

        private void Evaluate()
        {
            Map map = this.parent.Map;
            if (map == null) return;
            int now = PokemonEcologyDirector.Now;
            this.nextEvaluation = now + this.Props.evaluationTicks;
            if (this.Powered && this.enabled)
                this.stability = Math.Min(15, this.stability + 3);
            else this.stability = 0;

            IntVec3 center = this.parent.Position;
            int water = 0, plants = 0, rock = 0, power = 0, roof = 0, snow = 0, dry = 0;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, this.Props.radius, true))
            {
                if (!cell.InBounds(map)) continue;
                bool roofed = cell.Roofed(map);
                if (roofed) roof++;
                if (map.snowGrid.GetDepth(cell) > 0.05f) snow++;
                TerrainDef terrain = cell.GetTerrain(map);
                if (terrain.IsWater || terrain.defName.IndexOf("Marsh", StringComparison.OrdinalIgnoreCase) >= 0) water++;
                if (!roofed && terrain.fertility < 0.35f && !terrain.IsWater) dry++;
                Plant plant = cell.GetPlant(map);
                if (plant != null && plant.Growth >= 0.3f) plants++;
                Building building = cell.GetEdifice(map);
                if (building == null || building.Position != cell) continue;
                if (building.def.building.isNaturalRock || building.Stuff != null && building.Stuff.IsStuff
                    && building.Stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Stony)) rock++;
                var trader = building.TryGetComp<CompPowerTrader>();
                if (trader != null && trader.PowerOn && building != this.parent) power++;
            }

            float temperature = GenTemperature.GetTemperatureForCell(center, map);
            int temperatureScore;
            int environmentScore;
            int facilityScore;
            switch (this.environment)
            {
                case PokemonHabitatTag.Wetland:
                    temperatureScore = Temperature(temperature, 4f, 33f);
                    environmentScore = Math.Min(25, water * 3);
                    facilityScore = Math.Min(20, plants * 2 + water);
                    break;
                case PokemonHabitatTag.Snow:
                    temperatureScore = Temperature(temperature, -55f, 2f);
                    environmentScore = Math.Min(25, snow * 3 + (temperature <= 0f ? 12 : 0));
                    facilityScore = Math.Min(20, rock * 2 + power * 5);
                    break;
                case PokemonHabitatTag.Cave:
                    temperatureScore = Temperature(temperature, -8f, 30f);
                    environmentScore = Math.Min(25, roof / 2 + rock);
                    facilityScore = Math.Min(20, rock * 3);
                    break;
                case PokemonHabitatTag.Magnetic:
                    temperatureScore = Temperature(temperature, -20f, 42f);
                    environmentScore = Math.Min(25, power * 6);
                    facilityScore = Math.Min(20, power * 3 + rock * 2);
                    break;
                case PokemonHabitatTag.Tropical:
                    temperatureScore = Temperature(temperature, 20f, 45f);
                    environmentScore = Math.Min(25, plants * 3);
                    facilityScore = Math.Min(20, plants + water * 2 + power);
                    break;
                case PokemonHabitatTag.Desert:
                    temperatureScore = Temperature(temperature, 15f, 52f);
                    environmentScore = Math.Min(25, dry / 2);
                    facilityScore = Math.Min(20, rock * 2 + dry / 4);
                    break;
                case PokemonHabitatTag.Ruins:
                    temperatureScore = Temperature(temperature, -8f, 34f);
                    environmentScore = Math.Min(25, rock * 2 + roof / 5);
                    facilityScore = Math.Min(20, rock * 2 + plants);
                    break;
                default:
                    temperatureScore = Temperature(temperature, 7f, 33f);
                    environmentScore = Math.Min(25, plants * 3);
                    facilityScore = Math.Min(20, plants * 2 + power);
                    break;
            }

            int foods = this.Supplies.HasFuel ? Mathf.Clamp(Mathf.RoundToInt(this.Supplies.Fuel * 1.5f), 1, 15) : 0;
            this.score = temperatureScore + environmentScore + facilityScore + foods + this.stability;
            if (environmentScore < 10) this.score = Math.Min(this.score, 39);
        }

        private static int Temperature(float actual, float min, float max)
        {
            float deviation = Mathf.Max(min - actual, actual - max);
            return Mathf.Clamp(25 - Mathf.RoundToInt(Mathf.Max(0, deviation) * 2f), 0, 25);
        }

        private string Blocked()
        {
            var map = this.parent.Map;
            if (!PokemonEcologyDirector.Enabled || !RimPokeMod.Settings.enableArtificialHabitats)
                return PokemonEcologyDirector.Text("Disabled");
            if (!this.enabled) return PokemonEcologyDirector.Text("RegOff");
            if (!this.Powered) return PokemonEcologyDirector.Text("RegNoPower");
            if (this.Supplies.Fuel < this.Props.supplyPerAttempt) return PokemonEcologyDirector.Text("RegNoFuel", this.Props.supplyPerAttempt);
            PokemonHabitatDef target = PokemonHabitatCatalog.Find(this.selectedSpecies);
            if (target == null || !target.CanMigrate || !Matching(target) || PokemonSurveyService.Status(target) < PokemonSurveyStatus.Located)
                return PokemonEcologyDirector.Text("SelectTarget");
            int threshold = target.IsRareRegular ? 70 : 40;
            if (this.score < threshold) return PokemonEcologyDirector.Text("RegNeedScore", threshold);
            if (PokemonEcologyDirector.Slots(map) <= 0) return PokemonEcologyDirector.Text("Capacity");
            return null;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250) || this.parent.Faction != Faction.OfPlayer ||
                !PokemonEcologyDirector.Home(this.parent.Map)) return;
            int now = PokemonEcologyDirector.Now;
            if (now >= this.nextEvaluation) this.Evaluate();
            if (now < this.nextLure || this.Blocked() != null) return;

            IntVec3 entry;
            if (!PokemonEcologyDirector.Entry(this.parent.Map, out entry, true)) return;
            var target = PokemonHabitatCatalog.Find(this.selectedSpecies);
            this.nextLure = now + this.Props.interval;
            this.Supplies.ConsumeFuel(this.Props.supplyPerAttempt);
            float chance = (this.Props.baseChance + 0.003f * Math.Max(0, this.score - 40)) * (target.IsRareRegular ? 0.55f : 1f);
            if (!Rand.Chance(chance + Math.Min(0.26f, this.misses * 0.04f)))
            {
                this.misses = Math.Min(8, this.misses + 1);
                return;
            }
            this.misses = 0;
            var pawn = PokemonEcologyDirector.Spawn(target, this.parent.Map, entry, stay: PokemonEcologyDirector.Day * 2);
            if (pawn != null)
                Messages.Message(PokemonEcologyDirector.Text("RegArrival", target.species.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
        }

        public override string CompInspectStringExtra()
        {
            if (!this.parent.Spawned) return null;
            return PokemonEcologyDirector.Text("RegScore", this.score, PokemonEcologyDirector.Text("Tag" + this.environment))
                + "\n" + (this.Blocked() ?? PokemonEcologyDirector.Text("RegReady"));
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            yield return new Command_Action
            {
                defaultLabel = PokemonEcologyDirector.Text("RegManage"),
                defaultDesc = PokemonEcologyDirector.Text("RegDesc"),
                icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PKC_Icon_HabitatManagement", false),
                action = () => Find.WindowStack.Add(new Dialog_PokemonHabitatManagement(this))
            };
        }

        public void DrawSettings(Listing_Standard list)
        {
            if (!this.parent.Spawned) return;
            Map map = this.parent.Map;
            list.Label(this.CompInspectStringExtra());
            list.Label(PokemonEcologyDirector.Text("RegActive", ActiveCount(map), Limit));
            var target = PokemonHabitatCatalog.Find(this.selectedSpecies);
            if (list.ButtonText(PokemonEcologyDirector.Text("Environment", PokemonEcologyDirector.Text("Tag" + this.environment))))
            {
                Find.WindowStack.Add(new FloatMenu(Environments.Select(tag => new FloatMenuOption(
                    PokemonEcologyDirector.Text("Tag" + tag), () =>
                    {
                        this.environment = tag;
                        this.selectedSpecies = null;
                        this.misses = 0;
                        this.nextEvaluation = 0;
                    })).ToList()));
            }
            if (list.ButtonText(PokemonEcologyDirector.Text("RegTarget", target != null ? target.species.LabelCap.ToString() : "—")))
            {
                var targets = this.Targets();
                if (targets.Count == 0)
                    Messages.Message(PokemonEcologyDirector.Text("RegNoTargets"), MessageTypeDefOf.RejectInput);
                else
                    Find.WindowStack.Add(new FloatMenu(targets.Select(entry => new FloatMenuOption(entry.species.LabelCap, () =>
                    {
                        this.selectedSpecies = entry.species.defName;
                        this.misses = 0;
                    })).ToList()));
            }

            bool wanted = this.enabled;
            list.CheckboxLabeled(PokemonEcologyDirector.Text("RegEnabled"), ref wanted);
            if (wanted != this.enabled)
            {
                if (wanted && ActiveCount(map) >= Limit)
                    Messages.Message(PokemonEcologyDirector.Text("RegLimit", Limit), MessageTypeDefOf.RejectInput);
                else
                {
                    this.enabled = wanted;
                    this.nextEvaluation = 0;
                    if (wanted) this.nextLure = Math.Max(this.nextLure, PokemonEcologyDirector.Now + this.Props.interval);
                }
            }
        }
    }

    public class Dialog_PokemonHabitatManagement : Window
    {
        private readonly PokemonHabitatAttractorComp regulator;
        public Dialog_PokemonHabitatManagement(PokemonHabitatAttractorComp regulator)
        {
            this.regulator = regulator;
            this.doCloseButton = true;
            this.doCloseX = true;
        }

        public override Vector2 InitialSize { get { return new Vector2(540f, 430f); } }

        public override void DoWindowContents(Rect rect)
        {
            var list = new Listing_Standard();
            list.Begin(rect);
            list.Label(PokemonEcologyDirector.Text("RegDesc"));
            list.GapLine();
            this.regulator.DrawSettings(list);
            list.End();
        }
    }
}
