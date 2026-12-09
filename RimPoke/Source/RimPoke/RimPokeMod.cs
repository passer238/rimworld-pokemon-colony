using System;
using System.IO;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class RimPokeSettings : ModSettings
    {
        public float moveDamageMultiplier = 1.0f;
        public float expMultiplier = 1.0f;
        public float workSpeedMultiplier = 1.0f;
        public float catchRateMultiplier = 1.0f;
        public int shinyRateDenominator = 256;
        public float alphaSpawnChance = 0.03f;
        public float aiCooldownMultiplier = 1.0f;

        public bool friendlyFireSafe = true;
        public bool allowFireFreeRefuel = true;
        public bool allowPsychicResearch = true;
        public bool allowToxicFalloutImmunity = true;
        public bool enableHabitatRoomBonus = true;
        public bool strictOneGimmickPerPokemon = false;
        public bool requireItemForMegaAndZ = false;
        public bool allowElementalEnvEffects = true;
        public bool allowFireMoveIgnition = false;
        public bool enableElementalCombos = true;
        public bool enableCoverDestruction = true;
        public bool enableAutoRestockAndHeal = true;
        public bool enableAttributeColonyMechanics = true;
        public bool enableBattleStrain = true;
        public bool enableNatureAndSeasonLife = true;
        public bool enableWildMotherDefense = true;
        public bool enableAnimatedSprites = true;
        public bool enableIdleLookAround = true;
        public bool usePixelPointFilter = false;

        public bool enableEcologyDirector = true;
        public bool enableWorldHabitatSites = true;
        public bool enablePassiveCapture = true;
        public bool enableArtificialHabitats = true;
        public bool enableSpecialSpeciesHomePath = true;
        public float uncaughtSpeciesWeight = 2f;
        public float foreignMigrationWeight = 0.30f;
        public float surveySpeedMultiplier = 1f;
        public float ecologyRepeatWeight = 0.35f;
        public int maxActiveHabitatSites = 3;
        public int maxWildPokemonOnHomeMap = 18;
        public EcologyDifficulty ecologyDifficulty = EcologyDifficulty.Standard;

        public void ResetDefaults()
        {
            this.moveDamageMultiplier = 1.0f;
            this.expMultiplier = 1.0f;
            this.workSpeedMultiplier = 1.0f;
            this.catchRateMultiplier = 1.0f;
            this.shinyRateDenominator = 256;
            this.alphaSpawnChance = 0.03f;
            this.aiCooldownMultiplier = 1.0f;
            this.friendlyFireSafe = true;
            this.allowFireFreeRefuel = true;
            this.allowPsychicResearch = true;
            this.allowToxicFalloutImmunity = true;
            this.enableHabitatRoomBonus = true;
            this.strictOneGimmickPerPokemon = false;
            this.requireItemForMegaAndZ = false;
            this.allowElementalEnvEffects = true;
            this.allowFireMoveIgnition = false;
            this.enableElementalCombos = true;
            this.enableCoverDestruction = true;
            this.enableAutoRestockAndHeal = true;
            this.enableAttributeColonyMechanics = true;
            this.enableBattleStrain = true;
            this.enableNatureAndSeasonLife = true;
            this.enableWildMotherDefense = true;
            this.enableAnimatedSprites = true;
            this.enableIdleLookAround = true;
            this.usePixelPointFilter = false;
            this.enableEcologyDirector = true;
            this.enableWorldHabitatSites = true;
            this.enablePassiveCapture = true;
            this.enableArtificialHabitats = true;
            this.enableSpecialSpeciesHomePath = true;
            this.uncaughtSpeciesWeight = 2f;
            this.foreignMigrationWeight = 0.30f;
            this.surveySpeedMultiplier = 1f;
            this.ecologyRepeatWeight = 0.35f;
            this.maxActiveHabitatSites = 3;
            this.maxWildPokemonOnHomeMap = 18;
            this.ecologyDifficulty = EcologyDifficulty.Standard;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref this.enableEcologyDirector, "pkcEcoSet_enableEcologyDirector", true);
            Scribe_Values.Look(ref this.enableWorldHabitatSites, "pkcEcoSet_enableWorldHabitatSites", true);
            Scribe_Values.Look(ref this.enablePassiveCapture, "pkcEcoSet_enablePassiveCapture", true);
            Scribe_Values.Look(ref this.enableArtificialHabitats, "pkcEcoSet_enableArtificialHabitats", true);
            Scribe_Values.Look(ref this.enableSpecialSpeciesHomePath, "pkcEcoSet_enableSpecialSpeciesHomePath", true);
            Scribe_Values.Look(ref this.uncaughtSpeciesWeight, "pkcEcoSet_uncaughtSpeciesWeight", 2f);
            Scribe_Values.Look(ref this.foreignMigrationWeight, "pkcEcoSet_foreignMigrationWeight", 0.30f);
            Scribe_Values.Look(ref this.surveySpeedMultiplier, "pkcEcoSet_surveySpeedMultiplier", 1f);
            Scribe_Values.Look(ref this.ecologyRepeatWeight, "pkcEcoSet_ecologyRepeatWeight", 0.35f);
            Scribe_Values.Look(ref this.maxActiveHabitatSites, "pkcEcoSet_maxActiveHabitatSites", 3);
            Scribe_Values.Look(ref this.maxWildPokemonOnHomeMap, "pkcEcoSet_maxWildPokemonOnHomeMap", 18);
            Scribe_Values.Look(ref this.ecologyDifficulty, "pkcEcoSet_ecologyDifficulty", EcologyDifficulty.Standard);
            Scribe_Values.Look<float>(ref this.moveDamageMultiplier, "pkcSetMoveDmgMult", 1.0f, false);
            Scribe_Values.Look<float>(ref this.expMultiplier, "pkcSetExpMult", 1.0f, false);
            Scribe_Values.Look<float>(ref this.workSpeedMultiplier, "pkcSetWorkMult", 1.0f, false);
            Scribe_Values.Look<float>(ref this.catchRateMultiplier, "pkcSetCatchMult", 1.0f, false);
            Scribe_Values.Look<int>(ref this.shinyRateDenominator, "pkcSetShinyDenom", 256, false);
            Scribe_Values.Look<float>(ref this.alphaSpawnChance, "pkcSetAlphaChance", 0.03f, false);
            Scribe_Values.Look<float>(ref this.aiCooldownMultiplier, "pkcSetAiCdMult", 1.0f, false);
            Scribe_Values.Look<bool>(ref this.friendlyFireSafe, "pkcSetFriendlySafe", true, false);
            Scribe_Values.Look<bool>(ref this.allowFireFreeRefuel, "pkcSetFireRefuel", true, false);
            Scribe_Values.Look<bool>(ref this.allowPsychicResearch, "pkcSetPsychicRes", true, false);
            Scribe_Values.Look<bool>(ref this.allowToxicFalloutImmunity, "pkcSetToxicImmune", true, false);
            Scribe_Values.Look<bool>(ref this.enableHabitatRoomBonus, "pkcSetHabitatBonus", true, false);
            Scribe_Values.Look<bool>(ref this.strictOneGimmickPerPokemon, "pkcSetStrictGimmick", false, false);
            Scribe_Values.Look<bool>(ref this.requireItemForMegaAndZ, "pkcSetRequireGimmickItem", false, false);
            Scribe_Values.Look<bool>(ref this.allowElementalEnvEffects, "pkcSetEnvEffects", true, false);
            Scribe_Values.Look<bool>(ref this.allowFireMoveIgnition, "pkcSetFireIgnite", false, false);
            Scribe_Values.Look<bool>(ref this.enableElementalCombos, "pkcSetElemCombos", true, false);
            Scribe_Values.Look<bool>(ref this.enableCoverDestruction, "pkcSetCoverBreak", true, false);
            Scribe_Values.Look<bool>(ref this.enableAutoRestockAndHeal, "pkcSetAutoRestockHeal", true, false);
            Scribe_Values.Look<bool>(ref this.enableAttributeColonyMechanics, "pkcSetAttrColonyMech", true, false);
            Scribe_Values.Look<bool>(ref this.enableBattleStrain, "pkcSetBattleStrain", true, false);
            Scribe_Values.Look<bool>(ref this.enableNatureAndSeasonLife, "pkcSetNatureSeason", true, false);
            Scribe_Values.Look<bool>(ref this.enableWildMotherDefense, "pkcSetWildProtect", true, false);
            Scribe_Values.Look<bool>(ref this.enableAnimatedSprites, "pkcSetAnimSprites", true, false);
            Scribe_Values.Look<bool>(ref this.enableIdleLookAround, "pkcSetIdleLookAround", true, false);
            Scribe_Values.Look<bool>(ref this.usePixelPointFilter, "pkcSetPixelPointFilter", false, false);
        }
    }

    public class RimPokeMod : Mod
    {
        private static RimPokeSettings fallbackSettings = new RimPokeSettings();
        private static RimPokeMod instance;
        public static string ModRootDir { get; private set; }
        private RimPokeSettings settings;
        private Vector2 scrollPos = Vector2.zero;

        public RimPokeMod(ModContentPack content)
            : base(content)
        {
            instance = this;
            ModRootDir = content != null ? content.RootDir : "";
            this.settings = this.GetSettings<RimPokeSettings>();
        }

        public static RimPokeSettings Settings
        {
            get
            {
                if (instance != null)
                {
                    if (instance.settings == null)
                    {
                        instance.settings = instance.GetSettings<RimPokeSettings>();
                    }
                    if (instance.settings != null)
                    {
                        return instance.settings;
                    }
                }
                return fallbackSettings;
            }
        }

        public override string SettingsCategory()
        {
            return PKC_L10n.Display("RimPoke 边缘宝可梦");
        }

        // 打开随模组/安装包分发的本地 Wiki；优先找模组内 Wiki，其次找 Mods/Wiki 同级目录。
        public static void OpenWiki()
        {
            string root = ModRootDir;
            if (string.IsNullOrEmpty(root))
            {
                PKC_UI.Message("未找到模组目录，无法打开 Wiki。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            string[] relativePaths = new string[]
            {
                "Wiki/index.html",
                "wiki/index.html",
                "../Wiki/index.html",
                "../wiki/index.html",
                "../../Wiki/index.html",
                "../../wiki/index.html"
            };
            for (int i = 0; i < relativePaths.Length; i++)
            {
                try
                {
                    string relative = relativePaths[i].Replace('/', Path.DirectorySeparatorChar);
                    string full = Path.GetFullPath(Path.Combine(root, relative));
                    if (File.Exists(full))
                    {
                        Application.OpenURL(new Uri(full).AbsoluteUri);
                        return;
                    }
                }
                catch
                {
                }
            }
            PKC_UI.Message("未找到 Wiki 文件。请将 Wiki 文件夹放到 Mods/Wiki（与 Mods/RimPoke 同级），或放到模组目录的 Wiki/ 下。", MessageTypeDefOf.RejectInput, false);
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            RimPokeSettings s = Settings;
            Rect outRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 40f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 20f, 1560f);
            Widgets.BeginScrollView(outRect, ref this.scrollPos, viewRect, true);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            Text.Font = GameFont.Medium;
            list.Label(PKC_L10n.Display("战斗与历代爆发平衡"), -1f, (TipSignal?)null);
            Text.Font = GameFont.Small;

            s.moveDamageMultiplier = list.SliderLabeled(
                PKC_L10n.Display(string.Format("元素招式伤害倍率：{0:P0}（默认 100%）", s.moveDamageMultiplier)),
                s.moveDamageMultiplier, 0.4f, 2.0f, 0.55f, null);
            s.aiCooldownMultiplier = list.SliderLabeled(
                PKC_L10n.Display(string.Format("野生/自动 AI 施法冷却倍率：{0:P0}（越高越慢，默认 100%）", s.aiCooldownMultiplier)),
                s.aiCooldownMultiplier, 0.5f, 2.5f, 0.55f, null);
            list.CheckboxLabeled(PKC_L10n.Display("AOE 与远程招式友军防误伤保护（推荐开启，不波及友方与己方建筑）"), ref s.friendlyFireSafe, null);
            list.CheckboxLabeled(PKC_L10n.Display("历代爆发互斥规则（开启后单只宝可梦同时仅能激活 Mega/极巨/太晶/原始 之一）"), ref s.strictOneGimmickPerPokemon, null);
            list.CheckboxLabeled(PKC_L10n.Display("硬核爆发限制：发动 Mega/Z招式前必须先为该宝可梦携带对应进化石/Z手环"), ref s.requireItemForMegaAndZ, null);
            list.CheckboxLabeled(PKC_L10n.Display("元素招式环境交互（电克机械族附带 EMP、火/飞/岩克虫族与虫巢、水/冰灭火与降温）"), ref s.allowElementalEnvEffects, null);
            list.CheckboxLabeled(PKC_L10n.Display("高威火系招式在非己方地格落点小概率引燃着火（需开启环境交互）"), ref s.allowFireMoveIgnition, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用 9 大战场元素物理连携、状态连招、光照暗影与临时结晶掩体"), ref s.enableElementalCombos, null);
            list.CheckboxLabeled(PKC_L10n.Display("允许岩石/地面/格斗重型招式破拆敌方沙袋与掩体（绝不误拆己方建筑）"), ref s.enableCoverDestruction, null);

            list.GapLine(10f);
            Text.Font = GameFont.Medium;
            list.Label(PKC_L10n.Display("培育、捕获与野生生成"), -1f, (TipSignal?)null);
            Text.Font = GameFont.Small;

            s.expMultiplier = list.SliderLabeled(
                PKC_L10n.Display(string.Format("宝可梦经验获取倍率：{0:P0}（默认 100%）", s.expMultiplier)),
                s.expMultiplier, 0.5f, 3.0f, 0.55f, null);
            s.catchRateMultiplier = list.SliderLabeled(
                PKC_L10n.Display(string.Format("精灵球捕获倍率加成：{0:P0}（默认 100%）", s.catchRateMultiplier)),
                s.catchRateMultiplier, 0.5f, 2.5f, 0.55f, null);
            float shinyFloat = list.SliderLabeled(
                PKC_L10n.Display(string.Format("野生基础闪光概率：1 / {0}（越小越稀有，默认 1/256）", s.shinyRateDenominator)),
                s.shinyRateDenominator, 32f, 1024f, 0.55f, null);
            s.shinyRateDenominator = Mathf.Clamp(Mathf.RoundToInt(shinyFloat), 32, 1024);
            s.alphaSpawnChance = list.SliderLabeled(
                PKC_L10n.Display(string.Format("野生「霸主 / Alpha」自然刷新率：{0:P1}（默认 3.0%）", s.alphaSpawnChance)),
                s.alphaSpawnChance, 0.0f, 0.15f, 0.55f, null);

            list.GapLine(10f);
            Text.Font = GameFont.Medium;
            list.Label(PKC_L10n.Display("营地分工与环世界机制"), -1f, (TipSignal?)null);
            Text.Font = GameFont.Small;

            s.workSpeedMultiplier = list.SliderLabeled(
                PKC_L10n.Display(string.Format("宝可梦营地打工工作效率：{0:P0}（默认 100%）", s.workSpeedMultiplier)),
                s.workSpeedMultiplier, 0.5f, 2.5f, 0.55f, null);
            list.CheckboxLabeled(PKC_L10n.Display("允许火系伙伴为营地炉灶/火盆免费充能添柴"), ref s.allowFireFreeRefuel, null);
            list.CheckboxLabeled(PKC_L10n.Display("允许高科研适性宝可梦在研究台推进科技进度"), ref s.allowPsychicResearch, null);
            list.CheckboxLabeled(PKC_L10n.Display("毒系/钢系/超级免疫伙伴在毒尘暴期间自动免疫毒害"), ref s.allowToxicFalloutImmunity, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用室内「属性生态栖息室」美观与共鸣加成"), ref s.enableHabitatRoomBonus, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用脱战一次性携带道具自动补货与战后受伤自动排队就医"), ref s.enableAutoRestockAndHeal, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用全 18 属性生存生态、8 大营地双人组合与天灾反制体系"), ref s.enableAttributeColonyMechanics, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用高强连战轻度劳损护理（经恢复机或树果康复后回馈亲密与医疗经验）"), ref s.enableBattleStrain, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用 25 种性格日常活态行为与四季轮转生态迁徙"), ref s.enableNatureAndSeasonLife, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用野生族群护幼自卫机制（袭击一阶野生幼体会唤来附近高阶同伴护卫）"), ref s.enableWildMotherDefense, null);

            list.GapLine(10f);
            Text.Font = GameFont.Medium;
            list.Label(PKC_L10n.Display("视觉表现与运动动画 (B1 xBRZ + 四态序列帧)"), -1f, (TipSignal?)null);
            Text.Font = GameFont.Small;

            list.CheckboxLabeled(PKC_L10n.Display("启用宝可梦四态运动序列帧动画（扇翅、行走、待机、闭眼睡眠、攻击）"), ref s.enableAnimatedSprites, null);
            list.CheckboxLabeled(PKC_L10n.Display("启用待机东张西望与交互对视转头动画"), ref s.enableIdleLookAround, null);
            bool prevPoint = s.usePixelPointFilter;
            list.CheckboxLabeled(PKC_L10n.Display("使用锐利点采样（Point Filtering；关闭则对 xBRZ 平滑像素使用柔和 Bilinear 抗锯齿）"), ref s.usePixelPointFilter, null);
            if (prevPoint != s.usePixelPointFilter)
            {
                PokemonAnimAtlasCache.ClearCache();
            }

            list.GapLine(10f);
            Text.Font = GameFont.Medium;
            list.Label(PokemonEcologyDirector.Text("Settings"));
            Text.Font = GameFont.Small;
            list.CheckboxLabeled(PokemonEcologyDirector.Text("SetDirector"), ref s.enableEcologyDirector);
            list.CheckboxLabeled(PokemonEcologyDirector.Text("SetSites"), ref s.enableWorldHabitatSites);
            list.CheckboxLabeled(PokemonEcologyDirector.Text("SetCapture"), ref s.enablePassiveCapture);
            list.CheckboxLabeled(PokemonEcologyDirector.Text("SetHabitats"), ref s.enableArtificialHabitats);
            list.CheckboxLabeled(PokemonEcologyDirector.Text("SetBeacon"), ref s.enableSpecialSpeciesHomePath);
            if (list.ButtonText(PokemonEcologyDirector.Text("Mode", PokemonEcologyDirector.Text("Mode" + s.ecologyDifficulty))))
            {
                var modes = new System.Collections.Generic.List<FloatMenuOption>();
                foreach (EcologyDifficulty mode in Enum.GetValues(typeof(EcologyDifficulty)))
                {
                    EcologyDifficulty value = mode;
                    modes.Add(new FloatMenuOption(PokemonEcologyDirector.Text("Mode" + value), () => s.ecologyDifficulty = value));
                }
                Find.WindowStack.Add(new FloatMenu(modes));
            }
            s.uncaughtSpeciesWeight = list.SliderLabeled(PokemonEcologyDirector.Text("SetUncaught", s.uncaughtSpeciesWeight), s.uncaughtSpeciesWeight, 1f, 4f, 0.55f, null);
            s.foreignMigrationWeight = list.SliderLabeled(PokemonEcologyDirector.Text("SetForeign", s.foreignMigrationWeight.ToStringPercent()), s.foreignMigrationWeight, 0f, 0.6f, 0.55f, null);
            s.surveySpeedMultiplier = list.SliderLabeled(PokemonEcologyDirector.Text("SetSpeed", s.surveySpeedMultiplier), s.surveySpeedMultiplier, 0.5f, 3f, 0.55f, null);
            s.ecologyRepeatWeight = list.SliderLabeled(PokemonEcologyDirector.Text("SetRepeat", s.ecologyRepeatWeight.ToStringPercent()), s.ecologyRepeatWeight, 0.15f, 1f, 0.55f, null);
            s.maxActiveHabitatSites = Mathf.RoundToInt(list.SliderLabeled(PokemonEcologyDirector.Text("SetSiteLimit", s.maxActiveHabitatSites), s.maxActiveHabitatSites, 1f, 6f, 0.55f, null));
            s.maxWildPokemonOnHomeMap = Mathf.RoundToInt(list.SliderLabeled(PokemonEcologyDirector.Text("SetWildLimit", s.maxWildPokemonOnHomeMap), s.maxWildPokemonOnHomeMap, 4f, 40f, 0.55f, null));

            list.End();
            Widgets.EndScrollView();

            if (PKC_UI.ButtonText(new Rect(inRect.x, inRect.yMax - 32f, 180f, 30f), "恢复全部默认设置", true, true, true, null))
            {
                s.ResetDefaults();
                PKC_UI.Message("RimPoke 边缘宝可梦设置已恢复为默认值。", MessageTypeDefOf.NeutralEvent, false);
            }
            if (PKC_UI.ButtonText(new Rect(inRect.x + 190f, inRect.yMax - 32f, 180f, 30f), "打开 Wiki", true, true, true, null))
            {
                OpenWiki();
            }
            base.DoSettingsWindowContents(inRect);
        }
    }
}
