using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class Building_PokemonEcologyStation : Building
    {
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
            if (this.Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = PokemonEcologyDirector.Text("OpenStation"),
                defaultDesc = PokemonEcologyDirector.Text("StationDesc"),
                icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PKC_Icon_Survey", false),
                action = () => Find.WindowStack.Add(new Dialog_PokemonEcologyStation(this.Map))
            };
            if (PokemonEcologyDirector.State.pending.Count > 0)
                yield return Dialog_PokemonEcologyStation.ClaimCommand(this);
        }

        public override string GetInspectString()
        {
            return base.GetInspectString() + "\n" + PokemonEcologyDirector.Text("QueueCount",
                PokemonEcologyDirector.State.missions.Count(mission => mission.mapId == this.Map.uniqueID));
        }
    }

    public class Building_PokemonLegendaryBeacon : Building
    {
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
            if (this.Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = PokemonEcologyDirector.Text("SpecialReport"),
                defaultDesc = PokemonEcologyDirector.Text("BeaconDesc"),
                icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PKC_Icon_LegendarySignal", false),
                action = () => Find.WindowStack.Add(new Dialog_PokemonEcologyStation(this.Map, null, null, true))
            };
        }
    }

    public class Dialog_PokemonEcologyStation : Window
    {
        private Map map;
        private PokemonHabitatDef selected;
        private string biome;
        private PokemonHabitatTag tag = PokemonHabitatTag.Forest;
        private string query = "";
        private bool filterEnvironment;
        private bool encyclopedia;
        private int dexFilter;
        private int rarity;
        private readonly Building_ExpeditionBoard board;
        private Vector2 targetScroll;
        private Vector2 actionScroll;
        private Vector2 dataScroll;
        private ThingDef ball;
        private List<PokemonHabitatDef> visibleTargets;

        public Dialog_PokemonEcologyStation(Map map, PokemonHabitatDef selected = null,
            Building_ExpeditionBoard board = null, bool special = false)
        {
            this.map = PokemonEcologyDirector.Home(map) ? map : Find.AnyPlayerHomeMap;
            this.selected = selected;
            this.board = board;
            this.rarity = special ? 3 : 0;
            this.doCloseX = true;
            this.doCloseButton = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize { get { return new Vector2(1150f, 720f); } }

        private static string T(string key, params NamedArgument[] args) { return PokemonEcologyDirector.Text(key, args); }

        public static string RegionName(string biome, PokemonHabitatTag tag)
        {
            if (biome == null) return T("Tag" + tag);
            BiomeDef def = DefDatabase<BiomeDef>.GetNamedSilentFail(biome);
            return def == null ? biome : def.LabelCap.ToString();
        }

        public static string SpeciesName(PokemonHabitatDef target, bool encyclopedia = false)
        {
            var game = GameComponent_RimPoke.Instance;
            return encyclopedia || game.IsSeen(target.species.defName) ||
                PokemonSurveyService.Status(target) >= PokemonSurveyStatus.Located
                ? T("SpeciesNumber", target.Pokemon.speciesId, target.species.LabelCap)
                : T("HiddenSpecies", target.Pokemon.speciesId);
        }

        public static Command_Action ClaimCommand(Thing anchor)
        {
            return new Command_Action
            {
                defaultLabel = T("Claim", PokemonEcologyDirector.State.pending.Count),
                defaultDesc = T("ClaimDesc"),
                icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PKC_Icon_ClaimReward", false),
                action = () => OpenClaimMenu(anchor.Map, anchor.Position)
            };
        }

        private static void OpenClaimMenu(Map map, IntVec3 position)
        {
            var options = PokemonEcologyDirector.State.pending.Select(item => new FloatMenuOption(item.LabelCap, () =>
            {
                if (!PokemonPassiveCaptureService.Claim(map, position, item))
                    Messages.Message(T("ClaimFailed"), MessageTypeDefOf.RejectInput);
            })).ToList();
            if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ChooseRegion()
        {
            var options = Enum.GetValues(typeof(PokemonHabitatTag)).Cast<PokemonHabitatTag>()
                .Select(t => new FloatMenuOption(RegionName(null, t), () =>
                {
                    this.biome = null;
                    this.tag = t;
                    this.filterEnvironment = true;
                    this.visibleTargets = null;
                })).ToList();
            var biomes = PokemonHabitatCatalog.Regular.SelectMany(d => d.regions.Select(r => r.biome)).Distinct().OrderBy(b => b);
            foreach (string biomeName in biomes)
            {
                string name = biomeName;
                options.Add(new FloatMenuOption(RegionName(name, this.tag), () =>
                {
                    this.biome = name;
                    this.filterEnvironment = true;
                    this.visibleTargets = null;
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private List<PokemonHabitatDef> Filter()
        {
            if (this.visibleTargets != null) return this.visibleTargets;
            var game = GameComponent_RimPoke.Instance;
            IEnumerable<PokemonHabitatDef> source = this.filterEnvironment
                ? PokemonSurveyService.RegionPool(this.biome, this.tag) : PokemonHabitatCatalog.All;
            string search = this.query.Trim();
            this.visibleTargets = source.Where(d =>
            {
                string name = d.species.defName;
                var status = PokemonSurveyService.Status(d);
                if (!this.encyclopedia && status == PokemonSurveyStatus.Unknown) return false;
                if (this.rarity == 1 && (!d.CanMigrate || d.IsRareRegular)
                    || this.rarity == 2 && !d.IsRareRegular
                    || this.rarity == 3 && (d.CanMigrate || d.IsFossil)
                    || this.rarity == 4 && !d.IsFossil)
                    return false;
                bool caught = game.IsCaught(name);
                if (this.dexFilter == 1 && caught || this.dexFilter == 2 && !caught || this.dexFilter == 3 && !game.IsSeen(name))
                    return false;
                return search.Length == 0 || SpeciesName(d, this.encyclopedia).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            }).OrderBy(d => d.Pokemon.speciesId).ToList();
            return this.visibleTargets;
        }

        public override void DoWindowContents(Rect rect)
        {
            var game = GameComponent_RimPoke.Instance;
            if (game == null || this.map == null) { Widgets.Label(rect, T("NeedHome")); return; }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0, 0, rect.width - 120, 34), T("OpenStation"));
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0, 38, rect.width - 100, 30), T("StationSummary", PokemonHabitatCatalog.All.Count,
                PokemonHabitatCatalog.Regular.Count, PokemonWorldHabitatService.Sites.Count(),
                PokemonHabitatAttractorComp.ActiveCount(this.map), PokemonHabitatAttractorComp.Limit));
            if (Widgets.ButtonText(new Rect(rect.width - 184, 0, 148, 30), this.map.Parent.LabelCap))
            {
                Find.WindowStack.Add(new FloatMenu(Find.Maps.Where(m => m.IsPlayerHome)
                    .Select(home => new FloatMenuOption(home.Parent.LabelCap, () => this.map = home)).ToList()));
            }

            float left = rect.width * 0.28f;
            float middle = rect.width * 0.34f;
            float height = rect.height - 114f;
            this.DrawFilters(new Rect(0, 69, left - 8, height));
            this.DrawTarget(new Rect(left, 69, middle - 10, height));
            this.DrawActions(new Rect(left + middle, 69, rect.width - left - middle, height));
        }

        private void DrawFilters(Rect rect)
        {
            float w = rect.width;
            if (Widgets.ButtonText(new Rect(rect.x, rect.y, w, 29), T("Region", RegionName(this.biome, this.tag))))
                this.ChooseRegion();
            bool filter = this.filterEnvironment;
            Widgets.CheckboxLabeled(new Rect(rect.x, rect.y + 32, w, 25), T("OnlyRegion"), ref filter);
            if (filter != this.filterEnvironment) { this.filterEnvironment = filter; this.visibleTargets = null; }
            string[] rarityKeys = { "AnyRarity", "Regular", "RareRegular", "Special", "Fossil" };
            string[] dexKeys = { "AnyDex", "Uncaught", "Caught", "Seen" };
            if (Widgets.ButtonText(new Rect(rect.x, rect.y + 61, w / 2 - 3, 28), T(rarityKeys[this.rarity])))
            {
                this.rarity = (this.rarity + 1) % rarityKeys.Length;
                this.visibleTargets = null;
            }
            if (Widgets.ButtonText(new Rect(rect.x + w / 2 + 2, rect.y + 61, w / 2 - 2, 28), T(dexKeys[this.dexFilter])))
            {
                this.dexFilter = (this.dexFilter + 1) % dexKeys.Length;
                this.visibleTargets = null;
            }
            var project = PokemonEcologyDefOf.PKC_LongRangeTracking;
            bool encyclopediaMode = this.encyclopedia;
            var modeRect = new Rect(rect.x, rect.y + 92, w, 25);
            Widgets.CheckboxLabeled(modeRect, T("Encyclopedia"), ref encyclopediaMode, !project.IsFinished);
            if (!project.IsFinished) TooltipHandler.TipRegion(modeRect, T("Research", project.LabelCap));
            if (encyclopediaMode != this.encyclopedia) { this.encyclopedia = encyclopediaMode; this.visibleTargets = null; }
            string next = Widgets.TextField(new Rect(rect.x, rect.y + 120, w, 28), this.query);
            if (next != this.query) { this.query = next; this.visibleTargets = null; }

            var targets = this.Filter();
            var region = new Rect(rect.x, rect.y + 154, w, rect.height - 154);
            if (targets.Count == 0) { Widgets.Label(region, T("NoVisible")); return; }
            const float row = 28;
            var content = new Rect(0, 0, w - 18, Math.Max(region.height, row * targets.Count));
            Widgets.BeginScrollView(region, ref this.targetScroll, content);
            int first = Mathf.Max(0, Mathf.FloorToInt(this.targetScroll.y / row));
            int end = Mathf.Min(targets.Count, first + Mathf.CeilToInt(region.height / row) + 1);
            for (int i = first; i < end; i++)
            {
                var item = targets[i];
                Rect line = new Rect(0, row * i, content.width, row - 2);
                if (item == this.selected) Widgets.DrawBoxSolid(line, new Color(0.18f, 0.32f, 0.35f));
                if (Widgets.ButtonText(line, SpeciesName(item, this.encyclopedia), false))
                {
                    this.selected = item;
                    this.ball = null;
                    this.actionScroll = Vector2.zero;
                    this.dataScroll = Vector2.zero;
                }
            }
            Widgets.EndScrollView();
        }

        private void DrawTarget(Rect rect)
        {
            bool hasTarget = this.selected != null;
            var view = new Rect(0, 0, rect.width - 18, Math.Max(rect.height, hasTarget ? 470 : 85));
            Widgets.BeginScrollView(rect, ref this.dataScroll, view);
            var list = new Listing_Standard();
            list.Begin(view);
            if (hasTarget)
            {
                PokemonHabitatDef target = this.selected;
                var status = PokemonSurveyService.Status(target);
                var record = PokemonEcologyDirector.State.Record(target.species.defName);
                bool caught = GameComponent_RimPoke.Instance.IsCaught(target.species.defName);
                list.Label(SpeciesName(target, this.encyclopedia));
                list.Label(T(caught ? "Caught" : "Uncaught") + " · " + T("Status" + status));
                bool showDetails = status >= PokemonSurveyStatus.Located || this.encyclopedia;
                if (target.IsFossil)
                {
                    list.Label(T("Fossil"));
                    if (!showDetails) list.Label(T("FossilOnly"));
                    else if (target.fossilItems.Count > 0)
                        list.Label(T("FossilRevival", string.Join(" / ", target.fossilItems.Select(item => item.LabelCap.ToString()).ToArray())));
                    else list.Label(T("FossilEvolution"));
                }
                else if (status >= PokemonSurveyStatus.Rumored || this.encyclopedia)
                {
                    list.Label(T("Habitat", string.Join(" / ", target.habitatTags.Select(t => T("Tag" + t)).ToArray())));
                    if (showDetails)
                    {
                        if (target.regions.Count > 0)
                        {
                            list.Label(T("NativeBiomes", string.Join(" / ", target.regions.Select(r => RegionName(r.biome, this.tag)).ToArray())));
                            list.Label(T(target.WeightIn(this.map.Biome.defName) > 0 ? "Local" : "Foreign"));
                        }
                        list.Label(T("Risk", T(target.CanMigrate ? target.IsRareRegular ? "RiskMedium" : "RiskLow" : "RiskHigh")));
                        list.Label(T(target.CanMigrate ? "NormalPaths" : "SpecialPaths"));
                        if (!target.CanMigrate) list.Label(SpecialEncounterRegistry.TrialName(target));
                    }
                }
                else list.Label(T("NeedClue"));
                if (showDetails)
                {
                    var parents = PokemonHabitatCatalog.EvolutionSources(target.species.defName);
                    if (parents.Count > 0)
                        list.Label(T("EvolutionSources", string.Join(" / ", parents.Select(d => SpeciesName(d, this.encyclopedia)).ToArray())));
                }
                if (!target.IsFossil) list.Label(T("Permits", record == null ? 0 : record.permits));
                if (record != null && target.CanMigrate)
                    list.Label(T("Pity", record.lureFailures, record.passiveFailures));
                foreach (var site in PokemonWorldHabitatService.Sites.Where(s => s.species == target.species.defName))
                {
                    if (list.ButtonText(site.Label)) CameraJumper.TryJumpAndSelect(site);
                }
            }
            else list.Label(T("SelectTarget"));
            list.GapLine();
            list.Label(T("QueueCount", PokemonEcologyDirector.State.missions.Count(m => m.mapId == this.map.uniqueID)));
            foreach (var mission in PokemonEcologyDirector.State.missions.Where(m => m.mapId == this.map.uniqueID).ToList())
            {
                var target = PokemonHabitatCatalog.Find(mission.species);
                string label = target == null ? RegionName(mission.region, mission.tag) : target.species.LabelCap.ToString();
                list.Label(label + " · " + T("Mission" + mission.kind));
                list.Label(mission.workTotal > 0f ? T("ResearchWork", (1f - mission.workRemaining / mission.workTotal).ToStringPercent())
                    : mission.status == EcologyMissionStatus.Waiting ? PokemonSurveyService.WaitingReason(this.map)
                    : T("TimeLeft", Math.Max(0, mission.finish - PokemonEcologyDirector.Now).ToStringTicksToPeriod()));
                if (list.ButtonText(T("CancelRefund")))
                {
                    PokemonSurveyService.Cancel(mission, this.map);
                    this.visibleTargets = null;
                }
            }
            list.End();
            Widgets.EndScrollView();
        }

        private void DrawActions(Rect rect)
        {
            bool detailed = this.selected != null;
            var content = new Rect(0, 0, rect.width - 18, Math.Max(rect.height, detailed ? 630 : 300));
            Widgets.BeginScrollView(rect, ref this.actionScroll, content);
            var list = new Listing_Standard();
            list.Begin(content);
            if (this.board == null) this.SurveyButton(list, EcologyMissionKind.ScoutRegion, null);
            this.ExpeditionButton(list, ExpeditionMissionType.ScoutHabitat, null);
            if (detailed && this.selected.CanMigrate)
            {
                if (this.board == null)
                {
                    this.SurveyButton(list, EcologyMissionKind.TrackSpecies, this.selected);
                    this.SurveyButton(list, EcologyMissionKind.LureMigration, this.selected);
                }
                this.ExpeditionButton(list, ExpeditionMissionType.TrackSpecies, this.selected);
                this.ExpeditionButton(list, ExpeditionMissionType.CaptureSpecies, this.selected);
            }
            if (detailed && !this.selected.CanMigrate && SpecialEncounterRegistry.HasDirectTrial(this.selected) && this.board == null)
            {
                this.SurveyButton(list, EcologyMissionKind.SpecialInvestigation, this.selected);
                ActionRow(list, T("BeaconAction"), SpecialEncounterRegistry.CheckHome(this.map, this.selected),
                    PokemonSurveyService.PriceLabel(SpecialEncounterRegistry.TrialCost(this.selected, false)), delegate
                    {
                        string reason;
                        if (!SpecialEncounterRegistry.TryHome(this.map, this.selected, out reason)) Reject(reason);
                    }, "UI/RimPoke/PKC_Icon_LegendarySignal");
            }
            if (detailed && this.board == null && (this.selected.CanMigrate || SpecialEncounterRegistry.HasDirectTrial(this.selected)))
            {
                ActionRow(list, T("CreateSite"), PokemonWorldHabitatService.Check(this.map, this.selected),
                    PokemonSurveyService.PriceLabel(PokemonWorldHabitatService.Cost(this.selected)), delegate
                    {
                        string reason;
                        if (!PokemonWorldHabitatService.Create(this.map, this.selected, out reason)) Reject(reason);
                    }, "UI/RimPoke/PKC_Icon_CreateHabitatSite");
            }
            var state = PokemonEcologyDirector.State;
            if (state.pending.Count > 0 && list.ButtonText(T("Claim", state.pending.Count)))
            {
                Thing anchor = this.board;
                if (anchor == null)
                    anchor = this.map.listerThings.ThingsOfDef(PokemonEcologyDefOf.PKC_EcologyStation).FirstOrDefault(x => x.Faction == Faction.OfPlayer);
                if (anchor == null) anchor = PokemonPassiveCaptureService.Board(this.map);
                if (anchor != null) OpenClaimMenu(this.map, anchor.Position);
                else Reject(T("NeedBoard"));
            }
            list.End();
            Widgets.EndScrollView();
        }

        private void SurveyButton(Listing_Standard list, EcologyMissionKind kind, PokemonHabitatDef target)
        {
            string cost = PokemonSurveyService.PriceLabel(PokemonSurveyService.Cost(kind));
            int duration = PokemonSurveyService.Duration(kind, target);
            string time = kind == EcologyMissionKind.LureMigration ? duration.ToStringTicksToPeriod()
                : T("EstimatedWork", Mathf.RoundToInt(duration * 0.40f).ToStringTicksToPeriod());
            if (kind == EcologyMissionKind.LureMigration)
            {
                var record = PokemonEcologyDirector.State.Record(target.species.defName);
                float chance = record != null && record.lureFailures >= 2 ? 1f : PokemonSurveyService.Rules.lureChance;
                time += " · " + T("Odds", chance.ToStringPercent());
            }
            ActionRow(list, T("Mission" + kind), PokemonSurveyService.Check(this.map, kind, target, this.biome, this.tag),
                cost + " · " + time, delegate
                {
                    string reason;
                    if (!PokemonSurveyService.Start(this.map, kind, target, this.biome, this.tag, out reason)) Reject(reason);
                    this.visibleTargets = null;
                }, kind == EcologyMissionKind.LureMigration ? "UI/RimPoke/PKC_Icon_LureMigration"
                    : kind == EcologyMissionKind.TrackSpecies ? "UI/RimPoke/PKC_Icon_TrackSpecies" : "UI/RimPoke/PKC_Icon_Survey");
        }

        private void ExpeditionButton(Listing_Standard list, ExpeditionMissionType type, PokemonHabitatDef target)
        {
            if (type == ExpeditionMissionType.CaptureSpecies)
            {
                List<ThingDef> balls = PokemonPassiveCaptureService.Balls(target.IsRareRegular);
                if (this.ball == null || !balls.Contains(this.ball)) this.ball = balls.FirstOrDefault();
                if (list.ButtonText(T("Ball", this.ball == null ? "—" : this.ball.LabelCap.ToString())))
                    Find.WindowStack.Add(new FloatMenu(balls.Select(def => new FloatMenuOption(def.LabelCap, () => this.ball = def)).ToList()));
            }
            var dispatch = this.board != null && this.board.Map == this.map ? this.board : PokemonPassiveCaptureService.Board(this.map);
            string blocked = PokemonPassiveCaptureService.Check(dispatch, type, target, this.biome, this.tag, this.ball);
            string cost = type != ExpeditionMissionType.CaptureSpecies || this.ball != null
                ? PokemonSurveyService.PriceLabel(PokemonPassiveCaptureService.Cost(type, target, this.ball)) : "";
            ActionRow(list, T("Exp" + type), blocked, cost, delegate
            {
                Find.WindowStack.Add(new Dialog_PokemonExpedition(dispatch, new PokemonFieldExpedition
                {
                    type = type, species = target == null ? null : target.species.defName,
                    biome = this.biome, tag = this.tag, ball = this.ball
                }));
                this.Close();
            }, "UI/RimPoke/PKC_Icon_PassiveExpedition");
        }

        private static void ActionRow(Listing_Standard list, string label, string blocked, string details, Action action, string texture)
        {
            Rect rect = list.GetRect(28f);
            var icon = ContentFinder<Texture2D>.Get(texture, false);
            if (icon != null) GUI.DrawTexture(new Rect(rect.x, rect.y, 27, 27), icon, ScaleMode.ScaleToFit);
            Rect button = new Rect(rect.x + 29, rect.y, rect.width - 29, rect.height);
            if (Widgets.ButtonText(button, label, true, true, blocked == null)) action();
            if (blocked != null) TooltipHandler.TipRegion(button, blocked);
            if (details.Length > 0) list.Label(details);
            if (blocked != null) list.Label(blocked);
            list.Gap(5);
        }

        private static void Reject(string reason)
        {
            Messages.Message(reason, MessageTypeDefOf.RejectInput);
        }
    }

    public class Dialog_PokemonHabitatSite : Window
    {
        private readonly PokemonHabitatSite site;

        public Dialog_PokemonHabitatSite(PokemonHabitatSite site)
        {
            this.site = site;
            this.doCloseX = true;
            this.doCloseButton = true;
        }

        public override Vector2 InitialSize { get { return new Vector2(535, 390); } }

        public override void DoWindowContents(Rect rect)
        {
            var list = new Listing_Standard();
            list.Begin(rect);
            list.Label(this.site.Label);
            list.Label(this.site.GetInspectString());
            Map home = Find.Maps.Find(m => m.uniqueID == this.site.homeMapId && m.IsPlayerHome);
            if (list.ButtonText(PokemonEcologyDirector.Text("OpenDex")))
                MainTabWindow_Pokedex.OpenEcology(this.site.species, home);
            if (!this.site.Destroyed && home != null && list.ButtonText(PokemonEcologyDirector.Text("CaravanToSite")))
            {
                this.Close();
                var planner = Find.WorldRoutePlanner;
                if (planner.Active) planner.Stop();
                Find.WindowStack.Add(new Dialog_FormCaravan(home));
                planner.TryAddWaypoint(this.site.Tile);
            }
            var board = PokemonPassiveCaptureService.Board(home);
            if (board != null && list.ButtonText(PokemonEcologyDirector.Text("JumpBoard")))
            {
                this.Close();
                CameraJumper.TryJumpAndSelect(board);
            }
            list.End();
        }
    }

    public partial class Dialog_PokemonExpedition
    {
        private void DrawField(Rect rect)
        {
            var active = this.board.fieldExpedition;
            var mission = active ?? this.fieldMission;
            Widgets.Label(new Rect(0, 0, rect.width, 32), mission.Label);
            if (active != null)
            {
                int remaining = Math.Max(0, this.board.finishTick - PokemonEcologyDirector.Now);
                Widgets.Label(new Rect(0, 38, rect.width, 30),
                    PokemonEcologyDirector.Text("TimeLeft", remaining.ToStringTicksToPeriod()));
                float frac = 1f - remaining / (float)Math.Max(1, this.board.finishTick - this.board.startTick);
                Widgets.FillableBar(new Rect(0, 73, rect.width, 18), Mathf.Clamp01(frac));
                for (int i = 0; i < this.board.expeditionPawns.Count; i++)
                    Widgets.Label(new Rect(0, 104 + i * 25, rect.width, 24), this.board.expeditionPawns[i].LabelCap);
                return;
            }
            var team = this.candidates.Where(c => c.selected).ToList();
            var pawns = team.Select(c => c.pawn).ToList();
            int ticks;
            float chance;
            PokemonPassiveCaptureService.Preview(this.board.Map, mission, pawns, out ticks, out chance);
            Widgets.Label(new Rect(0, 38, rect.width, 25), PokemonEcologyDirector.Text("ExpPreview",
                team.Count, ticks.ToStringTicksToPeriod(), chance.ToStringPercent()));
            string blocked = PokemonPassiveCaptureService.Check(this.board, mission.type, mission.Target,
                mission.biome, mission.tag, mission.ball) ?? PokemonPassiveCaptureService.TeamCheck(mission.type, mission.Target, pawns);
            if (blocked != null) Widgets.Label(new Rect(0, 68, rect.width - 178, 31), blocked);
            if (Widgets.ButtonText(new Rect(rect.width - 168, 62, 166, 30), PokemonEcologyDirector.Text("Depart"), true, true, blocked == null))
            {
                string reason;
                if (this.board.LaunchField(mission, pawns, team.Select(c => c.sourcePc).ToList(), out reason)) this.Close();
                else Messages.Message(reason, MessageTypeDefOf.RejectInput);
            }

            var list = new Rect(0, 102, rect.width, rect.height - 104);
            var content = new Rect(0, 0, rect.width - 18, Math.Max(list.height, this.candidates.Count * 29f));
            Widgets.BeginScrollView(list, ref this.scroll, content);
            int first = Mathf.Max(0, Mathf.FloorToInt(this.scroll.y / 29f));
            int end = Mathf.Min(this.candidates.Count, first + Mathf.CeilToInt(list.height / 29f) + 1);
            for (int i = first; i < end; i++)
            {
                var member = this.candidates[i];
                var comp = member.pawn.TryGetComp<CompPokemon>();
                Widgets.CheckboxLabeled(new Rect(0, 29 * i, content.width - 5, 25),
                    PokemonEcologyDirector.Text("TeamPawn", member.pawn.LabelCap, comp.EffectiveLevel,
                        member.sourcePc == null ? "-" : member.sourcePc.LabelCap.ToString()),
                    ref member.selected, !member.selected && team.Count >= 6);
            }
            Widgets.EndScrollView();
        }
    }
}
