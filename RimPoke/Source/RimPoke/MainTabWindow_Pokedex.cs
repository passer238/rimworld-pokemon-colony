using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class MainTabWindow_Pokedex : MainTabWindow
    {
        private class DexFormOption
        {
            public string formKey;
            public string label;
        }

        private class DexEntry
        {
            public ThingDef raceDef;
            public CompProperties_Pokemon props;
            public int gen;
            public List<DexFormOption> formOptions;
        }

        private List<DexEntry> allEntries;
        private List<DexEntry> filteredEntries = new List<DexEntry>();
        private DexEntry selectedEntry;
        private DexEntry lastRenderedEntry;
        private int selectedFormIdx = 0;
        private bool previewShiny = false;
        private readonly Dictionary<string, Texture2D> previewTexCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private Vector2 listScroll = Vector2.zero;
        private string searchText = "";
        private string filterStatus = "全部";
        private int filterGen = 0;
        private string filterType = "全属性";
        private string filterGimmick = "全机制";
        private string lastLocateDefName = "";
        private int lastLocateIdx = 0;

        private static readonly string[] AllFilterTypes = new string[]
        {
            "全属性", "一般", "火", "水", "电", "草", "冰", "格斗", "毒", "地面",
            "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        private static readonly string[] AllFilterGimmicks = new string[]
        {
            "全机制", "可Mega进化", "可超极巨化", "专属Z招式", "传说/幻兽", "究极异兽"
        };

        private static bool IsUltraBeastId(int sid)
        {
            return (sid >= 793 && sid <= 799) || (sid >= 803 && sid <= 806);
        }

        public static void OpenEcology(string species, Map origin = null)
        {
            Map current = origin ?? Find.CurrentMap;
            Map home = PokemonEcologyDirector.Home(current) ? current : Find.AnyPlayerHomeMap;
            Find.WindowStack.Add(new Dialog_PokemonEcologyStation(home, PokemonHabitatCatalog.Find(species)));
        }

        public override Vector2 RequestedTabSize
        {
            get { return new Vector2(1020f, 680f); }
        }

        public override void PreOpen()
        {
            base.PreOpen();
            this.EnsureLoaded();
            this.RebuildFilter();
        }

        private void EnsureLoaded()
        {
            if (this.allEntries != null)
            {
                return;
            }
            this.allEntries = new List<DexEntry>();
            List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < defs.Count; i++)
            {
                ThingDef td = defs[i];
                CompProperties_Pokemon cp = td.GetCompProperties<CompProperties_Pokemon>();
                if (cp == null) continue;
                DexEntry e = new DexEntry();
                e.raceDef = td;
                e.props = cp;
                e.gen = CalcGen(cp.speciesId);
                this.allEntries.Add(e);
            }
            this.allEntries.Sort(delegate(DexEntry a, DexEntry b)
            {
                return a.props.speciesId.CompareTo(b.props.speciesId);
            });
            if (this.allEntries.Count > 0 && this.selectedEntry == null)
            {
                this.selectedEntry = this.allEntries[0];
            }
        }

        private static string CapKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return "Pikachu";
            // 物种键可能含连字符（如 nidoran-f / mr-mime / ho-oh / iron-treads），
            // 贴图目录采用去连字符并把每段首字母大写的驼峰命名（NidoranF / MrMime / HoOh）。
            string[] parts = key.Split(new char[] { '-', '_' });
            string result = "";
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i])) continue;
                result += char.ToUpper(parts[i][0]) + parts[i].Substring(1);
            }
            return string.IsNullOrEmpty(result) ? "Pikachu" : result;
        }

        private static int CalcGen(int id)
        {
            if (id <= 151) return 1;
            if (id <= 251) return 2;
            if (id <= 386) return 3;
            if (id <= 493) return 4;
            if (id <= 649) return 5;
            if (id <= 721) return 6;
            if (id <= 809) return 7;
            if (id <= 905) return 8;
            return 9;
        }

        private static string ShortFormLabel(string formKey, string fallbackLabel)
        {
            if (string.IsNullOrEmpty(formKey) || formKey == "normal") return "通常";
            if (!string.IsNullOrEmpty(fallbackLabel) && fallbackLabel != formKey)
            {
                int dot = fallbackLabel.IndexOf('·');
                if (dot >= 0 && dot + 1 < fallbackLabel.Length)
                {
                    return fallbackLabel.Substring(dot + 1);
                }
                return fallbackLabel;
            }
            if (formKey.StartsWith("mega_", StringComparison.Ordinal))
            {
                if (formKey.EndsWith("_x", StringComparison.Ordinal)) return "Mega X";
                if (formKey.EndsWith("_y", StringComparison.Ordinal)) return "Mega Y";
                return "Mega";
            }
            if (formKey.StartsWith("gmax_", StringComparison.Ordinal)) return "超极巨";
            if (formKey == "eternatus_eternamax") return "无极巨";
            if (formKey == "primal_groudon" || formKey == "primal_kyogre") return "原始回归";
            if (formKey == "ultra_necrozma") return "究极爆发";
            if (formKey == "ash_greninja") return "小智版";
            if (formKey.IndexOf("_spring_", StringComparison.Ordinal) >= 0) return "春";
            if (formKey.IndexOf("_summer_", StringComparison.Ordinal) >= 0) return "夏";
            if (formKey.IndexOf("_fall_", StringComparison.Ordinal) >= 0) return "秋";
            if (formKey.IndexOf("_winter_", StringComparison.Ordinal) >= 0) return "冬";
            if (formKey == "aegislash_shield") return "盾";
            if (formKey == "aegislash_blade") return "剑";
            if (formKey == "burmy_plant") return "草木";
            if (formKey == "burmy_sandy") return "砂土";
            if (formKey == "burmy_trash") return "垃圾";
            if (formKey == "castform_sunny") return "晴天";
            if (formKey == "castform_rainy") return "雨天";
            if (formKey == "castform_snowy") return "雪天";
            if (formKey == "cherrim_sunshine") return "晴天";
            if (formKey == "darmanitan_zen") return "达摩";
            if (formKey == "wishiwashi_school") return "鱼群";
            if (formKey == "cramorant_gulping") return "一口吞";
            if (formKey == "cramorant_gorging") return "大口吞";
            if (formKey == "eiscue_ice") return "结冻头";
            if (formKey == "eiscue_noice") return "解冻头";
            if (formKey == "palafin_hero") return "全能";
            if (formKey == "minior_meteor") return "流星";
            if (formKey == "minior_core") return "核心";
            if (formKey == "morpeko_full") return "满腹";
            if (formKey == "morpeko_hangry") return "空腹";
            if (formKey == "xerneas_active") return "活跃";
            if (formKey == "dondozo_cmd_curly") return "上弓合";
            if (formKey == "dondozo_cmd_droopy") return "下垂合";
            if (formKey == "dondozo_cmd_stretchy") return "平直合";
            int us = formKey.LastIndexOf('_');
            return us >= 0 && us + 1 < formKey.Length ? formKey.Substring(us + 1) : formKey;
        }

        private static bool HasAnyFormVisual(string fk)
        {
            if (string.IsNullOrEmpty(fk) || fk == "normal") return true;
            return ContentFinder<Texture2D>.Get("Things/Pawn/PokemonPortraitsForms/" + fk + "/" + fk, false) != null
                || ContentFinder<Texture2D>.Get("Things/Pawn/PokemonForms/" + fk + "/" + fk + "_south", false) != null;
        }

        private static void AddFormIfExists(List<DexFormOption> opts, HashSet<string> seen, string fk, string label)
        {
            if (string.IsNullOrEmpty(fk) || seen.Contains(fk)) return;
            if (!HasAnyFormVisual(fk)) return;
            seen.Add(fk);
            DexFormOption o = new DexFormOption();
            o.formKey = fk;
            o.label = ShortFormLabel(fk, label);
            opts.Add(o);
        }

        private static List<DexFormOption> BuildFormOptions(DexEntry e)
        {
            List<DexFormOption> opts = new List<DexFormOption>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            AddFormIfExists(opts, seen, "normal", "通常");
            if (e == null || e.props == null) return opts;
            string spk = e.props.speciesKey ?? "";

            // 1. Mega 形态
            List<MegaFormInfo> megas = PokemonGimmickHelper.GetMegaForms(spk);
            if (megas != null)
            {
                for (int i = 0; i < megas.Count; i++)
                {
                    if (megas[i] != null && !string.IsNullOrEmpty(megas[i].formId))
                    {
                        AddFormIfExists(opts, seen, "mega_" + megas[i].formId, megas[i].label);
                    }
                }
            }
            // 2. 超极巨 / 无极巨
            if (spk == "eternatus") AddFormIfExists(opts, seen, "eternatus_eternamax", "无极巨");
            else if (PokemonGimmickHelper.CanGigantamax(spk)) AddFormIfExists(opts, seen, "gmax_" + spk, "超极巨");

            // 3. 原始回归 / 究极爆发 / 羁绊
            string awaken = PokemonGimmickHelper.GetSpecialAwakenKind(spk);
            if (awaken == "battle_bond") AddFormIfExists(opts, seen, "ash_greninja", "小智版");
            else if (!string.IsNullOrEmpty(awaken)) AddFormIfExists(opts, seen, awaken, "");

            // 4. 合体形态
            for (int ri = 0; ri < PokemonFusionAndFormsHelper.FusionRecipes.Length; ri++)
            {
                FusionRecipeSpec rec = PokemonFusionAndFormsHelper.FusionRecipes[ri];
                if (rec != null && rec.hostSpeciesKey == spk)
                {
                    AddFormIfExists(opts, seen, rec.fusionFormId, rec.label);
                }
            }

            // 5. 拓展与固有切换形态
            string[] ext = PokemonFusionAndFormsHelper.GetExtendedFormIdsForSpecies(spk);
            if (ext != null)
            {
                for (int i = 0; i < ext.Length; i++)
                {
                    if (ext[i] != "normal")
                    {
                        AddFormIfExists(opts, seen, ext[i], PokemonSpecialFormHelper.GetFormLabel(ext[i]));
                    }
                }
            }

            // 6. 特殊生态/季节/战斗切换形态补全
            string[] extra = null;
            if (spk == "rotom") extra = new string[] { "rotom_heat", "rotom_wash", "rotom_frost", "rotom_fan", "rotom_mow" };
            else if (spk == "deoxys") extra = new string[] { "deoxys_attack", "deoxys_defense", "deoxys_speed" };
            else if (spk == "shaymin") extra = new string[] { "shaymin_sky" };
            else if (spk == "giratina") extra = new string[] { "giratina_origin" };
            else if (spk == "hoopa") extra = new string[] { "hoopa_unbound" };
            else if (spk == "meloetta") extra = new string[] { "meloetta_pirouette" };
            else if (spk == "burmy") extra = new string[] { "burmy_plant", "burmy_sandy", "burmy_trash" };
            else if (spk == "castform") extra = new string[] { "castform_sunny", "castform_rainy", "castform_snowy" };
            else if (spk == "cherrim") extra = new string[] { "cherrim_sunshine" };
            else if (spk == "minior") extra = new string[] { "minior_meteor", "minior_core" };
            else if (spk == "morpeko") extra = new string[] { "morpeko_full", "morpeko_hangry" };
            else if (spk == "aegislash") extra = new string[] { "aegislash_shield", "aegislash_blade" };
            else if (spk == "darmanitan") extra = new string[] { "darmanitan_zen" };
            else if (spk == "wishiwashi") extra = new string[] { "wishiwashi_school" };
            else if (spk == "cramorant") extra = new string[] { "cramorant_gulping", "cramorant_gorging" };
            else if (spk == "eiscue") extra = new string[] { "eiscue_ice", "eiscue_noice" };
            else if (spk == "palafin") extra = new string[] { "palafin_hero" };
            else if (spk == "xerneas") extra = new string[] { "xerneas_active" };
            else if (spk == "dondozo") extra = new string[] { "dondozo_cmd_curly", "dondozo_cmd_droopy", "dondozo_cmd_stretchy" };
            else if (spk == "deerling") extra = new string[] { "season_spring_deerling", "season_summer_deerling", "season_fall_deerling", "season_winter_deerling" };
            else if (spk == "sawsbuck") extra = new string[] { "season_spring_sawsbuck", "season_summer_sawsbuck", "season_fall_sawsbuck", "season_winter_sawsbuck" };
            if (extra != null)
            {
                for (int i = 0; i < extra.Length; i++)
                {
                    AddFormIfExists(opts, seen, extra[i], PokemonSpecialFormHelper.GetFormLabel(extra[i]));
                }
            }
            return opts;
        }

        private Texture2D ResolvePreviewPortrait(DexEntry e, string formKey, bool shiny)
        {
            if (e == null || e.props == null) return null;
            string cap = CapKey(e.props.speciesKey);
            string cacheKey = (e.raceDef != null ? e.raceDef.defName : cap) + "|" + formKey + "|" + (shiny ? "1" : "0");
            Texture2D tex;
            if (this.previewTexCache.TryGetValue(cacheKey, out tex)) return tex;

            if (!string.IsNullOrEmpty(formKey) && formKey != "normal")
            {
                if (shiny)
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonFormsShiny/" + formKey + "/" + formKey + "_Shiny_south", false);
                }
                else
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonPortraitsForms/" + formKey + "/" + formKey, false);
                    if (tex == null) tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonForms/" + formKey + "/" + formKey + "_south", false);
                }
            }
            else
            {
                if (shiny)
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonShiny/" + cap + "/" + cap + "_Shiny_south", false);
                }
                else
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonPortraits/" + cap + "/" + cap, false);
                    if (tex == null) tex = ContentFinder<Texture2D>.Get("Things/Pawn/Pokemon/" + cap + "/" + cap + "_south", false);
                }
            }
            if (tex != null) this.previewTexCache[cacheKey] = tex;
            return tex;
        }

        private void RebuildFilter()
        {
            this.filteredEntries.Clear();
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            string q = (this.searchText ?? "").Trim();

            for (int i = 0; i < this.allEntries.Count; i++)
            {
                DexEntry e = this.allEntries[i];
                if (this.filterGen > 0 && e.gen != this.filterGen) continue;

                bool seen = gc != null && gc.IsSeen(e.raceDef.defName);
                bool caught = gc != null && gc.IsCaught(e.raceDef.defName);
                bool shiny = gc != null && gc.IsShinyCaught(e.raceDef.defName);

                if (this.filterStatus == "已收服" && !caught) continue;
                if (this.filterStatus == "已遇见" && !seen) continue;
                if (this.filterStatus == "未登录" && (seen || caught)) continue;
                if (this.filterStatus == "★闪光" && !shiny) continue;

                if (this.filterType != "全属性")
                {
                    if (!string.Equals(e.props.primaryType, this.filterType, StringComparison.Ordinal)
                        && !string.Equals(e.props.secondaryType, this.filterType, StringComparison.Ordinal))
                    {
                        continue;
                    }
                }
                if (this.filterGimmick != "全机制")
                {
                    if (this.filterGimmick == "可Mega进化" && !PokemonGimmickHelper.CanMegaEvolve(e.props.speciesKey)) continue;
                    if (this.filterGimmick == "可超极巨化" && !PokemonGimmickHelper.CanGigantamax(e.props.speciesKey)) continue;
                    if (this.filterGimmick == "专属Z招式" && !PokemonGimmickHelper.HasExclusiveZMove(e.props.speciesKey)) continue;
                    if (this.filterGimmick == "传说/幻兽" && !e.props.isLegendary) continue;
                    if (this.filterGimmick == "究极异兽" && !IsUltraBeastId(e.props.speciesId)) continue;
                }

                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = e.raceDef.label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || e.props.speciesId.ToString() == q
                        || (!string.IsNullOrEmpty(e.props.primaryType) && e.props.primaryType.Contains(q))
                        || (!string.IsNullOrEmpty(e.props.secondaryType) && e.props.secondaryType.Contains(q));
                    if (!hit) continue;
                }
                this.filteredEntries.Add(e);
            }
            if (this.filteredEntries.Count > 0 && (this.selectedEntry == null || !this.filteredEntries.Contains(this.selectedEntry)))
            {
                this.selectedEntry = this.filteredEntries[0];
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            this.EnsureLoaded();
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            int seenCnt = gc != null ? gc.seenSpecies.Count : 0;
            int caughtCnt = gc != null ? gc.caughtSpecies.Count : 0;
            int shinyCnt = gc != null ? gc.shinyCaughtSpecies.Count : 0;

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width - 684f, 34f),
                string.Format("宝可梦全国图鉴（总共 {0} 种 | 已遭遇 {1} | 已收服 {2} | ★闪光 {3}）",
                    this.allEntries.Count, seenCnt, caughtCnt, shinyCnt));
            Text.Font = GameFont.Small;

            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 674f, inRect.y + 2f, 128f, 30f), "宝可梦名单", true, true, true, null))
            {
                if (Find.CurrentMap != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonRoster(Find.CurrentMap));
                }
                else
                {
                    PKC_UI.Message("当前没有已加载的殖民地地图。", MessageTypeDefOf.RejectInput, false);
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 540f, inRect.y + 2f, 128f, 30f), "宝可梦编队", true, true, true, null))
            {
                if (Find.CurrentMap != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonSquad(Find.CurrentMap));
                }
                else
                {
                    PKC_UI.Message("当前没有已加载的殖民地地图。", MessageTypeDefOf.RejectInput, false);
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 406f, inRect.y + 2f, 128f, 30f), "联盟委托板", true, true, true, null))
            {
                if (Find.CurrentMap != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonQuests(Find.CurrentMap));
                }
                else
                {
                    PKC_UI.Message("当前没有已加载的殖民地地图。", MessageTypeDefOf.RejectInput, false);
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 272f, inRect.y + 2f, 132f, 30f), "营地分工表", true, true, true, null))
            {
                if (Find.CurrentMap != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonWorkOverview(Find.CurrentMap));
                }
                else
                {
                    PKC_UI.Message("当前没有已加载的殖民地地图。", MessageTypeDefOf.RejectInput, false);
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.xMax - 136f, inRect.y + 2f, 136f, 30f), "远征派遣所", true, true, true, null))
            {
                Map curMap = Find.CurrentMap;
                if (curMap == null)
                {
                    PKC_UI.Message("当前没有已加载的殖民地地图。", MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    Building_ExpeditionBoard targetBoard = null;
                    foreach (Building_ExpeditionBoard b in curMap.listerBuildings.AllBuildingsColonistOfClass<Building_ExpeditionBoard>())
                    {
                        if (b != null && b.Spawned)
                        {
                            targetBoard = b;
                            break;
                        }
                    }
                    if (targetBoard != null)
                    {
                        Find.WindowStack.Add(new Dialog_PokemonExpedition(targetBoard));
                    }
                    else
                    {
                        PKC_UI.Message("当前地图尚未建造「宝可梦远征派遣所」，请先在「宝可梦设施」建造。", MessageTypeDefOf.RejectInput, false);
                    }
                }
            }

            // 筛选栏
            float y = inRect.y + 40f;
            string newSearch = Widgets.TextField(new Rect(inRect.x, y, 180f, 28f), this.searchText);
            if (newSearch != this.searchText)
            {
                this.searchText = newSearch;
                this.RebuildFilter();
            }

            string[] statuses = new string[] { "全部", "已收服", "已遇见", "未登录", "★闪光" };
            float sx = inRect.x + 190f;
            for (int i = 0; i < statuses.Length; i++)
            {
                string st = statuses[i];
                Color oldC = GUI.color;
                if (this.filterStatus == st) GUI.color = new Color(0.55f, 0.92f, 1.0f);
                if (PKC_UI.ButtonText(new Rect(sx, y, 68f, 28f), st, true, true, true, null))
                {
                    this.filterStatus = st;
                    this.RebuildFilter();
                }
                GUI.color = oldC;
                sx += 72f;
            }
            if (PKC_UI.ButtonText(new Rect(sx + 4f, y, 120f, 28f), "属性:" + this.filterType, true, true, true, null))
            {
                List<FloatMenuOption> typeOpts = new List<FloatMenuOption>();
                for (int ti = 0; ti < AllFilterTypes.Length; ti++)
                {
                    string pickType = AllFilterTypes[ti];
                    typeOpts.Add(new FloatMenuOption(pickType, delegate
                    {
                        this.filterType = pickType;
                        this.RebuildFilter();
                    }));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(typeOpts));
            }
            if (PKC_UI.ButtonText(new Rect(sx + 128f, y, 134f, 28f), "机制:" + this.filterGimmick, true, true, true, null))
            {
                List<FloatMenuOption> gOpts = new List<FloatMenuOption>();
                for (int gi = 0; gi < AllFilterGimmicks.Length; gi++)
                {
                    string pickG = AllFilterGimmicks[gi];
                    gOpts.Add(new FloatMenuOption(pickG, delegate
                    {
                        this.filterGimmick = pickG;
                        this.RebuildFilter();
                    }));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(gOpts));
            }
            if (PKC_UI.ButtonText(new Rect(sx + 266f, y, 64f, 28f), "重置", true, true, true, null))
            {
                this.searchText = "";
                this.filterStatus = "全部";
                this.filterGen = 0;
                this.filterType = "全属性";
                this.filterGimmick = "全机制";
                this.RebuildFilter();
            }
            if (PKC_UI.ButtonText(new Rect(sx + 338f, y, 90f, 28f), "Wiki 百科", true, true, true, null))
            {
                RimPokeMod.OpenWiki();
            }

            // 世代筛选条
            float gx = inRect.x;
            float gy = y + 34f;
            string[] genLabels = new string[] { "全世代", "关都1", "城都2", "丰缘3", "神奥4", "合众5", "卡洛斯6", "阿罗拉7", "伽勒尔8", "帕底亚9" };
            for (int g = 0; g < genLabels.Length; g++)
            {
                Color oldC = GUI.color;
                if (this.filterGen == g) GUI.color = new Color(1.0f, 0.88f, 0.45f);
                if (PKC_UI.ButtonText(new Rect(gx, gy, 62f, 26f), genLabels[g], true, true, true, null))
                {
                    this.filterGen = g;
                    this.RebuildFilter();
                }
                GUI.color = oldC;
                gx += 66f;
            }

            // 左侧列表
            float bodyY = gy + 34f;
            float bodyH = inRect.height - bodyY - 58f;
            float leftW = 520f;
            Rect listArea = new Rect(inRect.x, bodyY, leftW, bodyH);
            Widgets.DrawBoxSolid(listArea, new Color(0.10f, 0.11f, 0.14f, 0.90f));
            Widgets.DrawBox(listArea, 1);

            float rowH = 34f;
            Rect view = new Rect(0f, 0f, leftW - 22f, Math.Max(bodyH - 8f, this.filteredEntries.Count * rowH));
            Widgets.BeginScrollView(new Rect(listArea.x + 4f, listArea.y + 4f, listArea.width - 8f, listArea.height - 8f), ref this.listScroll, view, true);

            int firstVis = Math.Max(0, Mathf.FloorToInt(this.listScroll.y / rowH) - 1);
            int lastVis = Math.Min(this.filteredEntries.Count - 1, Mathf.CeilToInt((this.listScroll.y + bodyH) / rowH) + 1);
            for (int i = firstVis; i <= lastVis; i++)
            {
                DexEntry e = this.filteredEntries[i];
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 3f);
                bool sel = e == this.selectedEntry;
                Widgets.DrawBoxSolid(row, sel ? new Color(0.24f, 0.42f, 0.65f, 0.75f) : (i % 2 == 0 ? new Color(1f, 1f, 1f, 0.03f) : new Color(1f, 1f, 1f, 0.06f)));

                bool isCaught = gc != null && gc.IsCaught(e.raceDef.defName);
                bool isSeen = gc != null && gc.IsSeen(e.raceDef.defName);
                bool isShiny = gc != null && gc.IsShinyCaught(e.raceDef.defName);

                string badge = isShiny ? "★捕" : (isCaught ? "●捕" : (isSeen ? "○见" : "—"));
                string types = string.IsNullOrEmpty(e.props.secondaryType) ? e.props.primaryType : e.props.primaryType + "/" + e.props.secondaryType;
                GUI.color = isCaught ? Color.white : (isSeen ? new Color(0.85f, 0.88f, 0.92f) : new Color(0.55f, 0.58f, 0.62f));
                PKC_UI.Label(new Rect(row.x + 8f, row.y + 5f, row.width - 16f, 24f),
                    string.Format("#{0:000} {1}  [{2}]  {3}", e.props.speciesId, e.raceDef.label, types, badge));
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(row, true))
                {
                    this.selectedEntry = e;
                }
            }
            Widgets.EndScrollView();

            // 右侧详情面板
            Rect rightArea = new Rect(inRect.x + leftW + 16f, bodyY, inRect.width - leftW - 16f, bodyH);
            Widgets.DrawBoxSolid(rightArea, new Color(0.11f, 0.12f, 0.16f, 0.92f));
            Widgets.DrawBox(rightArea, 1);

            if (this.selectedEntry != null)
            {
                DexEntry e = this.selectedEntry;
                if (this.lastRenderedEntry != e)
                {
                    this.lastRenderedEntry = e;
                    this.selectedFormIdx = 0;
                    this.previewShiny = false;
                }
                if (e.formOptions == null)
                {
                    e.formOptions = BuildFormOptions(e);
                }
                int fCount = e.formOptions.Count;
                if (this.selectedFormIdx < 0 || this.selectedFormIdx >= fCount) this.selectedFormIdx = 0;
                DexFormOption curForm = fCount > 0 ? e.formOptions[this.selectedFormIdx] : null;
                string curFormKey = curForm != null ? curForm.formKey : "normal";

                Rect imgBox = new Rect(rightArea.x + 18f, rightArea.y + 16f, 112f, 112f);
                Widgets.DrawBoxSolid(imgBox, new Color(0.08f, 0.09f, 0.12f, 0.9f));
                Texture2D previewTex = this.ResolvePreviewPortrait(e, curFormKey, this.previewShiny);
                if (previewTex != null)
                {
                    GUI.DrawTexture(imgBox, previewTex, ScaleMode.ScaleToFit);
                }

                Text.Font = GameFont.Medium;
                PKC_UI.Label(new Rect(rightArea.x + 146f, rightArea.y + 18f, rightArea.width - 236f, 34f),
                    string.Format("#{0:000} {1}", e.props.speciesId, e.raceDef.label));
                Text.Font = GameFont.Small;

                // ★ 闪光预览开关按钮
                Color oldSc = GUI.color;
                if (this.previewShiny) GUI.color = new Color(1.0f, 0.88f, 0.42f);
                if (PKC_UI.ButtonText(new Rect(rightArea.xMax - 82f, rightArea.y + 20f, 68f, 26f), this.previewShiny ? "★闪光" : "☆闪光", true, true, true, null))
                {
                    this.previewShiny = !this.previewShiny;
                }
                GUI.color = oldSc;

                string statusDesc = (gc != null && gc.IsCaught(e.raceDef.defName))
                    ? (gc.IsShinyCaught(e.raceDef.defName) ? "图鉴状态：★ 已收服（含闪光记录）" : "图鉴状态：● 已收服")
                    : ((gc != null && gc.IsSeen(e.raceDef.defName)) ? "图鉴状态：○ 已目击野生个体" : "图鉴状态：尚未发现");
                PKC_UI.Label(new Rect(rightArea.x + 146f, rightArea.y + 54f, rightArea.width - 160f, 24f), statusDesc);
                PKC_UI.Label(new Rect(rightArea.x + 146f, rightArea.y + 78f, rightArea.width - 160f, 24f),
                    string.Format("第 {0} 世代 | 属性：{1}{2}", e.gen, e.props.primaryType,
                        string.IsNullOrEmpty(e.props.secondaryType) ? "" : " / " + e.props.secondaryType));
                PokemonUIHelpers.DrawTypeIcon(new Rect(rightArea.x + 118f, rightArea.y + 77f, 22f, 22f), e.props.primaryType);
                PKC_UI.Label(new Rect(rightArea.x + 146f, rightArea.y + 102f, rightArea.width - 160f, 24f),
                    string.Format("营地专精：{0} | 初始Lv.{1}",
                        string.IsNullOrEmpty(e.props.workSpecialty) ? "多能伙伴" : e.props.workSpecialty, e.props.baseLevel));

                float dy = rightArea.y + 134f;
                if (fCount > 1)
                {
                    if (fCount <= 5)
                    {
                        float bx = rightArea.x + 18f;
                        float bw = Mathf.Min(82f, (rightArea.width - 36f - (fCount - 1) * 4f) / fCount);
                        for (int fi = 0; fi < fCount; fi++)
                        {
                            Color fc = GUI.color;
                            if (this.selectedFormIdx == fi) GUI.color = new Color(0.55f, 0.90f, 1.0f);
                            if (PKC_UI.ButtonText(new Rect(bx, dy, bw, 24f), e.formOptions[fi].label, true, true, true, null))
                            {
                                this.selectedFormIdx = fi;
                            }
                            GUI.color = fc;
                            bx += bw + 4f;
                        }
                    }
                    else
                    {
                        if (PKC_UI.ButtonText(new Rect(rightArea.x + 18f, dy, 54f, 24f), "上一", true, true, true, null))
                        {
                            this.selectedFormIdx = (this.selectedFormIdx - 1 + fCount) % fCount;
                        }
                        string formDesc = string.Format("形态 ({0}/{1})：{2}", this.selectedFormIdx + 1, fCount, curForm != null ? curForm.label : "通常");
                        PKC_UI.Label(new Rect(rightArea.x + 78f, dy + 2f, rightArea.width - 156f, 22f), formDesc);
                        if (PKC_UI.ButtonText(new Rect(rightArea.xMax - 72f, dy, 54f, 24f), "下一", true, true, true, null))
                        {
                            this.selectedFormIdx = (this.selectedFormIdx + 1) % fCount;
                        }
                    }
                    dy += 30f;
                }

                PKC_UI.Label(new Rect(rightArea.x + 18f, dy, rightArea.width - 36f, 44f), e.raceDef.description);
                dy += 50f;

                string ab = PokemonAbilityHelper.AssignAbility(e.props.speciesKey, e.props.speciesId, e.props.primaryType, e.props.secondaryType, e.props.isLegendary);
                PKC_UI.Label(new Rect(rightArea.x + 18f, dy, rightArea.width - 36f, 42f),
                    string.Format("典型特性：【{0}】— {1}", ab, PokemonAbilityHelper.GetAbilityDesc(ab)));
                dy += 46f;

                if (PokemonTypeChart.CanMegaEvolve(e.props.speciesKey))
                {
                    GUI.color = new Color(1.0f, 0.72f, 0.95f);
                    PKC_UI.Label(new Rect(rightArea.x + 18f, dy, rightArea.width - 36f, 24f), "★ 该物种具备【超级进化（Mega Evolution）】潜能！");
                    GUI.color = Color.white;
                    dy += 28f;
                }

                if (e.props.levelEvolutions != null && e.props.levelEvolutions.Count > 0)
                {
                    List<string> p = new List<string>();
                    for (int i = 0; i < e.props.levelEvolutions.Count; i++)
                    {
                        p.Add(string.Format("{0}(Lv.{1})", e.props.levelEvolutions[i].targetLabel, e.props.levelEvolutions[i].requiredLevel));
                    }
                    PKC_UI.Label(new Rect(rightArea.x + 18f, dy, rightArea.width - 36f, 36f), "等级进化：" + string.Join("、", p.ToArray()));
                    dy += 40f;
                }
                if (e.props.stoneEvolutions != null && e.props.stoneEvolutions.Count > 0)
                {
                    List<string> sp = new List<string>();
                    for (int i = 0; i < e.props.stoneEvolutions.Count; i++)
                    {
                        ThingDef sd = DefDatabase<ThingDef>.GetNamed(e.props.stoneEvolutions[i].stoneDefName, false);
                        sp.Add(string.Format("{0}→{1}", sd != null ? sd.label : e.props.stoneEvolutions[i].stoneDefName, e.props.stoneEvolutions[i].targetLabel));
                    }
                    PKC_UI.Label(new Rect(rightArea.x + 18f, dy, rightArea.width - 36f, 42f), "道具进化：" + string.Join("、", sp.ToArray()));
                }

                List<Pawn> ownedMatches = new List<Pawn>();
                Map curMap = Find.CurrentMap;
                if (curMap != null && curMap.mapPawns != null)
                {
                    IReadOnlyList<Pawn> playerPawns = curMap.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    if (playerPawns != null)
                    {
                        for (int oi = 0; oi < playerPawns.Count; oi++)
                        {
                            Pawn op = playerPawns[oi];
                            if (op != null && !op.Dead && op.def == e.raceDef)
                            {
                                ownedMatches.Add(op);
                            }
                        }
                    }
                }
                float locY = rightArea.yMax - 40f;
                float footerWidth = rightArea.width - 36f;
                float ecologyWidth = Math.Min(100f, footerWidth * 0.29f);
                float locateWidth = Math.Min(146f, footerWidth * 0.39f);
                float ecologyX = rightArea.xMax - 18f - ecologyWidth;
                GUI.color = ownedMatches.Count > 0 ? new Color(0.55f, 0.95f, 0.65f) : new Color(0.68f, 0.72f, 0.78f);
                PKC_UI.Label(new Rect(rightArea.x + 18f, locY + 2f, footerWidth - ecologyWidth - locateWidth - 12f, 30f),
                    string.Format("当前地图已拥有：{0} 只", ownedMatches.Count));
                GUI.color = Color.white;
                if (Widgets.ButtonText(new Rect(ecologyX, locY, ecologyWidth, 30f),
                    PokemonEcologyDirector.Text("DexEcology")))
                    OpenEcology(e.raceDef.defName);
                if (ownedMatches.Count > 0
                    && PKC_UI.ButtonText(new Rect(ecologyX - locateWidth - 6f, locY, locateWidth, 30f), "定位已有伙伴", true, true, true, null))
                {
                    if (!string.Equals(this.lastLocateDefName, e.raceDef.defName, StringComparison.Ordinal))
                    {
                        this.lastLocateDefName = e.raceDef.defName;
                        this.lastLocateIdx = 0;
                    }
                    Pawn targetLocate = ownedMatches[this.lastLocateIdx % ownedMatches.Count];
                    this.lastLocateIdx = (this.lastLocateIdx + 1) % ownedMatches.Count;
                    CameraJumper.TryJumpAndSelect(targetLocate);
                }
            }

            // 底部图鉴里程碑领奖栏
            float my = inRect.yMax - 48f;
            PKC_UI.Label(new Rect(inRect.x, my + 8f, 118f, 28f), "图鉴成就奖励：");
            float mx = inRect.x + 118f;
            for (int i = 0; i < GameComponent_RimPoke.PokedexMilestones.Length; i++)
            {
                int m = GameComponent_RimPoke.PokedexMilestones[i];
                bool claimed = gc != null && gc.IsMilestoneClaimed(m);
                bool ready = gc != null && caughtCnt >= m && !claimed;
                Color oldC = GUI.color;
                if (claimed) GUI.color = new Color(0.55f, 0.72f, 0.55f);
                else if (ready) GUI.color = new Color(1.0f, 0.85f, 0.35f);
                else GUI.color = new Color(0.75f, 0.75f, 0.78f);

                string lbl = claimed ? m + "✓" : (ready ? m + "领奖!" : m.ToString());
                if (PKC_UI.ButtonText(new Rect(mx, my + 4f, 88f, 32f), lbl, true, true, true, null))
                {
                    if (ready && gc != null) gc.TryClaimMilestone(m);
                }
                GUI.color = oldC;
                mx += 94f;
            }
        }
    }
}
