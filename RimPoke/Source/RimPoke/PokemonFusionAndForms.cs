using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class ExtendedFormSpec
    {
        public string formId;
        public string label;
        public string type1;
        public string type2;
        public float phyAtkMult;
        public float spAtkMult;
        public float defMult;
        public string overrideAbility;
        public string signatureMove1;
        public string signatureMove2;
        public string dynamicMoveType;
        public float scaleMult;
        public bool hasTint;
        public Color tintColor;

        public ExtendedFormSpec(
            string formId,
            string label,
            string type1,
            string type2,
            float phyAtkMult,
            float spAtkMult,
            float defMult,
            string overrideAbility,
            string signatureMove1,
            string signatureMove2,
            string dynamicMoveType,
            float scaleMult,
            bool hasTint,
            Color tintColor)
        {
            this.formId = formId;
            this.label = label;
            this.type1 = type1;
            this.type2 = type2;
            this.phyAtkMult = phyAtkMult;
            this.spAtkMult = spAtkMult;
            this.defMult = defMult;
            this.overrideAbility = overrideAbility ?? "";
            this.signatureMove1 = signatureMove1 ?? "";
            this.signatureMove2 = signatureMove2 ?? "";
            this.dynamicMoveType = dynamicMoveType ?? "";
            this.scaleMult = scaleMult > 0.1f ? scaleMult : 1.0f;
            this.hasTint = hasTint;
            this.tintColor = tintColor;
        }
    }

    public class FusionRecipeSpec
    {
        public string fusionFormId;
        public string groupKey;
        public string hostSpeciesKey;
        public string partnerSpeciesKey;
        public string label;

        public FusionRecipeSpec(string fusionFormId, string groupKey, string hostSpeciesKey, string partnerSpeciesKey, string label)
        {
            this.fusionFormId = fusionFormId;
            this.groupKey = groupKey;
            this.hostSpeciesKey = hostSpeciesKey;
            this.partnerSpeciesKey = partnerSpeciesKey;
            this.label = label;
        }
    }

    public static class PokemonFusionAndFormsHelper
    {
        private static readonly Dictionary<string, ExtendedFormSpec> Registry = new Dictionary<string, ExtendedFormSpec>();
        private static bool initialized = false;

        public static readonly string[] AllEighteenTypes = new string[]
        {
            "一般", "火", "水", "电", "草", "冰", "格斗", "毒", "地面",
            "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        public static readonly string[] AllEighteenTypeKeys = new string[]
        {
            "normal", "fire", "water", "electric", "grass", "ice", "fighting", "poison", "ground",
            "flying", "psychic", "bug", "rock", "ghost", "dragon", "dark", "steel", "fairy"
        };

        public static readonly FusionRecipeSpec[] FusionRecipes = new FusionRecipeSpec[]
        {
            new FusionRecipeSpec("kyurem_white", "kyurem", "kyurem", "reshiram", "焰白酋雷姆（酋雷姆 + 莱希拉姆）"),
            new FusionRecipeSpec("kyurem_black", "kyurem", "kyurem", "zekrom", "暗黑酋雷姆（酋雷姆 + 捷克罗姆）"),
            new FusionRecipeSpec("necrozma_dusk", "necrozma", "necrozma", "solgaleo", "奈克洛兹玛·黄昏之鬃（+ 索尔迦雷欧）"),
            new FusionRecipeSpec("necrozma_dawn", "necrozma", "necrozma", "lunala", "奈克洛兹玛·拂晓之翼（+ 露奈雅拉）"),
            new FusionRecipeSpec("calyrex_ice", "calyrex", "calyrex", "glastrier", "蕾冠王·骑白马的样子（+ 雪暴马）"),
            new FusionRecipeSpec("calyrex_shadow", "calyrex", "calyrex", "spectrier", "蕾冠王·骑黑马的样子（+ 灵幽马）")
        };

        private static void Add(
            string formId, string label, string t1, string t2,
            float phy, float spa, float def,
            string ab, string m1, string m2, string dynType,
            float scale, Color tint, bool useTint)
        {
            Registry[formId] = new ExtendedFormSpec(
                formId, label, t1, t2, phy, spa, def, ab, m1, m2, dynType, scale, useTint, tint);
        }

        private static Color GetTypeTintColor(string typeCn)
        {
            if (typeCn == "火") return new Color(1.00f, 0.58f, 0.42f);
            if (typeCn == "水") return new Color(0.50f, 0.80f, 1.00f);
            if (typeCn == "电") return new Color(1.00f, 0.94f, 0.48f);
            if (typeCn == "草") return new Color(0.56f, 0.98f, 0.62f);
            if (typeCn == "冰") return new Color(0.68f, 0.96f, 1.00f);
            if (typeCn == "格斗") return new Color(0.98f, 0.56f, 0.48f);
            if (typeCn == "毒") return new Color(0.84f, 0.58f, 0.98f);
            if (typeCn == "地面") return new Color(0.94f, 0.80f, 0.54f);
            if (typeCn == "飞行") return new Color(0.76f, 0.90f, 1.00f);
            if (typeCn == "超能力") return new Color(1.00f, 0.64f, 0.86f);
            if (typeCn == "虫") return new Color(0.80f, 0.95f, 0.52f);
            if (typeCn == "岩石") return new Color(0.88f, 0.80f, 0.60f);
            if (typeCn == "幽灵") return new Color(0.68f, 0.58f, 0.98f);
            if (typeCn == "龙") return new Color(0.62f, 0.68f, 1.00f);
            if (typeCn == "恶") return new Color(0.62f, 0.56f, 0.72f);
            if (typeCn == "钢") return new Color(0.82f, 0.88f, 0.95f);
            if (typeCn == "妖精") return new Color(1.00f, 0.74f, 0.94f);
            return new Color(0.96f, 0.96f, 0.98f);
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            // ========== 方案 A：6 种正式传说合体形态 ==========
            Add("kyurem_white", "焰白酋雷姆", "龙", "冰", 1.18f, 1.48f, 1.18f, "涡轮火焰",
                "PKC_Ab_IceBurn", "PKC_Ab_FusionFlare", "", 1.24f, new Color(1.00f, 0.84f, 0.76f), true);
            Add("kyurem_black", "暗黑酋雷姆", "龙", "冰", 1.48f, 1.18f, 1.18f, "兆级电压",
                "PKC_Ab_FreezeShock", "PKC_Ab_FusionBolt", "", 1.24f, new Color(0.72f, 0.86f, 1.00f), true);
            Add("necrozma_dusk", "奈克洛兹玛·黄昏之鬃", "超能力", "钢", 1.42f, 1.18f, 1.26f, "棱镜装甲",
                "PKC_Ab_SunsteelStrike", "PKC_Ab_PhotonGeyser", "", 1.22f, new Color(1.00f, 0.90f, 0.62f), true);
            Add("necrozma_dawn", "奈克洛兹玛·拂晓之翼", "超能力", "幽灵", 1.18f, 1.42f, 1.24f, "棱镜装甲",
                "PKC_Ab_MoongeistBeam", "PKC_Ab_PhotonGeyser", "", 1.22f, new Color(0.72f, 0.68f, 1.00f), true);
            Add("calyrex_ice", "蕾冠王·骑白马的样子", "超能力", "冰", 1.50f, 1.12f, 1.38f, "人马一体（白马）",
                "PKC_Ab_GlacialLance", "", "", 1.26f, new Color(0.76f, 0.95f, 1.00f), true);
            Add("calyrex_shadow", "蕾冠王·骑黑马的样子", "超能力", "幽灵", 1.12f, 1.54f, 1.12f, "人马一体（黑马）",
                "PKC_Ab_AstralBarrage", "", "", 1.26f, new Color(0.72f, 0.60f, 0.98f), true);

            // ========== 方案 B：神兽 / 幻兽全形态 ==========
            Add("zacian_crowned", "苍响·剑之王", "妖精", "钢", 1.42f, 1.08f, 1.18f, "不挠之剑",
                "PKC_Ab_BehemothBlade", "", "", 1.16f, new Color(0.78f, 0.94f, 1.00f), true);
            Add("zamazenta_crowned", "藏玛然特·盾之王", "格斗", "钢", 1.22f, 1.05f, 1.45f, "不屈之盾",
                "PKC_Ab_BehemothBash", "", "", 1.16f, new Color(1.00f, 0.78f, 0.76f), true);
            Add("dialga_origin", "帝牙卢卡·起源形态", "钢", "龙", 1.08f, 1.26f, 1.24f, "压迫感",
                "PKC_Ab_RoarOfTime", "", "", 1.16f, new Color(0.76f, 0.92f, 1.00f), true);
            Add("palkia_origin", "帕路奇亚·起源形态", "水", "龙", 1.14f, 1.28f, 1.14f, "压迫感",
                "PKC_Ab_SpacialRend", "", "", 1.16f, new Color(1.00f, 0.80f, 0.96f), true);

            // 厄诡椪 4 面具形态
            Add("ogerpon_teal", "厄诡椪·碧草面具", "草", "", 1.14f, 1.05f, 1.06f, "不服输",
                "PKC_Ab_IvyCudgel", "", "草", 1.05f, new Color(0.66f, 1.00f, 0.72f), true);
            Add("ogerpon_wellspring", "厄诡椪·水井面具", "草", "水", 1.18f, 1.08f, 1.16f, "储水",
                "PKC_Ab_IvyCudgel", "", "水", 1.06f, new Color(0.58f, 0.86f, 1.00f), true);
            Add("ogerpon_hearthflame", "厄诡椪·火灶面具", "草", "火", 1.32f, 1.12f, 1.04f, "破格",
                "PKC_Ab_IvyCudgel", "", "火", 1.06f, new Color(1.00f, 0.64f, 0.46f), true);
            Add("ogerpon_cornerstone", "厄诡椪·础石面具", "草", "岩石", 1.18f, 1.05f, 1.26f, "结实",
                "PKC_Ab_IvyCudgel", "", "岩石", 1.06f, new Color(0.92f, 0.84f, 0.64f), true);

            // 盖诺赛克特 4 卡带形态
            Add("genesect_burn", "盖诺赛克特·火焰卡带", "虫", "钢", 1.12f, 1.18f, 1.06f, "下载",
                "PKC_Ab_TechnoBlast", "", "火", 1.04f, new Color(1.00f, 0.66f, 0.56f), true);
            Add("genesect_shock", "盖诺赛克特·闪电卡带", "虫", "钢", 1.12f, 1.18f, 1.06f, "下载",
                "PKC_Ab_TechnoBlast", "", "电", 1.04f, new Color(1.00f, 0.96f, 0.58f), true);
            Add("genesect_chill", "盖诺赛克特·冰冻卡带", "虫", "钢", 1.12f, 1.18f, 1.06f, "下载",
                "PKC_Ab_TechnoBlast", "", "冰", 1.04f, new Color(0.70f, 0.96f, 1.00f), true);
            Add("genesect_douse", "盖诺赛克特·水流卡带", "虫", "钢", 1.12f, 1.18f, 1.06f, "下载",
                "PKC_Ab_TechnoBlast", "", "水", 1.04f, new Color(0.60f, 0.84f, 1.00f), true);

            // 基格尔德 3 形态（含群聚变形完全体）
            Add("zygarde_ten", "基格尔德·10%形态", "龙", "地面", 1.14f, 0.92f, 0.88f, "气场破坏",
                "PKC_Ab_ThousandArrows", "", "", 0.88f, new Color(0.62f, 1.00f, 0.72f), true);
            Add("zygarde_fifty", "基格尔德·50%形态", "龙", "地面", 1.12f, 1.08f, 1.16f, "群聚变形",
                "PKC_Ab_ThousandWaves", "", "", 1.06f, new Color(0.58f, 0.96f, 0.68f), true);
            Add("zygarde_complete", "基格尔德·完全体形态", "龙", "地面", 1.32f, 1.28f, 1.48f, "群聚变形",
                "PKC_Ab_CoreEnforcer", "PKC_Ab_NihilLight", "", 1.36f, new Color(0.55f, 1.00f, 0.78f), true);

            // 四云神灵兽形态
            Add("tornadus_therian", "龙卷云·灵兽形态", "飞行", "", 1.10f, 1.16f, 1.18f, "再生力",
                "", "", "", 1.08f, new Color(0.72f, 1.00f, 0.78f), true);
            Add("thundurus_therian", "雷电云·灵兽形态", "电", "飞行", 1.10f, 1.32f, 1.05f, "蓄电",
                "", "", "", 1.08f, new Color(0.74f, 0.92f, 1.00f), true);
            Add("landorus_therian", "土地云·灵兽形态", "地面", "飞行", 1.32f, 1.06f, 1.12f, "威吓",
                "", "", "", 1.08f, new Color(1.00f, 0.82f, 0.60f), true);
            Add("enamorus_therian", "眷恋云·灵兽形态", "妖精", "飞行", 1.08f, 1.22f, 1.32f, "防尘",
                "", "", "", 1.08f, new Color(1.00f, 0.74f, 0.88f), true);

            // 凯路迪欧 / 武道熊师 / 赫月月月熊
            Add("keldeo_resolute", "凯路迪欧·觉悟的样子", "水", "格斗", 1.10f, 1.24f, 1.08f, "正义之心",
                "PKC_Ab_SecretSword", "", "", 1.06f, new Color(0.68f, 0.94f, 1.00f), true);
            Add("urshifu_single", "武道熊师·一击流", "格斗", "恶", 1.30f, 0.95f, 1.10f, "无形拳",
                "PKC_Ab_WickedBlow", "", "", 1.08f, new Color(0.76f, 0.66f, 0.82f), true);
            Add("urshifu_rapid", "武道熊师·连击流", "格斗", "水", 1.26f, 0.98f, 1.12f, "无形拳",
                "PKC_Ab_SurgingStrikes", "", "", 1.08f, new Color(0.64f, 0.86f, 1.00f), true);
            Add("ursaluna_bloodmoon", "月月熊·赫月", "地面", "一般", 1.02f, 1.42f, 1.22f, "心眼",
                "PKC_Ab_BloodMoon", "", "", 1.14f, new Color(1.00f, 0.64f, 0.58f), true);

            // 太乐巴戈斯（太晶形态 / 星晶形态）
            Add("terapagos_terastal", "太乐巴戈斯·太晶形态", "一般", "", 1.16f, 1.22f, 1.28f, "太晶甲壳",
                "PKC_Ab_TeraStarstorm", "", "", 1.12f, new Color(0.68f, 0.94f, 1.00f), true);
            Add("terapagos_stellar", "太乐巴戈斯·星晶形态", "一般", "", 1.36f, 1.48f, 1.40f, "归零化境",
                "PKC_Ab_TeraStarstorm", "", "星晶", 1.32f, new Color(0.84f, 0.96f, 1.00f), true);

            // 故勒顿 / 密勒顿（骑乘形态 ↔ 完整战斗形态）
            Add("koraidon_ride", "故勒顿·疾驰形态", "格斗", "龙", 0.92f, 0.92f, 1.02f, "绯红脉动",
                "", "", "", 1.02f, new Color(1.00f, 0.78f, 0.66f), true);
            Add("koraidon_battle", "故勒顿·完全形态", "格斗", "龙", 1.36f, 1.08f, 1.18f, "绯红脉动",
                "", "", "", 1.16f, new Color(1.00f, 0.62f, 0.46f), true);
            Add("miraidon_ride", "密勒顿·行驶形态", "电", "龙", 0.92f, 0.92f, 1.02f, "强子引擎",
                "", "", "", 1.02f, new Color(0.76f, 0.78f, 1.00f), true);
            Add("miraidon_battle", "密勒顿·完整形态", "电", "龙", 1.08f, 1.38f, 1.16f, "强子引擎",
                "", "", "", 1.16f, new Color(0.66f, 0.72f, 1.00f), true);

            // 阿尔宙斯 18 属性石板 & 银伴战兽 18 属性记忆
            for (int i = 0; i < AllEighteenTypes.Length; i++)
            {
                string tCn = AllEighteenTypes[i];
                string tKey = AllEighteenTypeKeys[i];
                Color tc = GetTypeTintColor(tCn);
                Add("arceus_" + tKey, string.Format("阿尔宙斯（{0}石板）", tCn), tCn, "",
                    1.16f, 1.16f, 1.16f, "多属性", "PKC_Ab_Judgment", "", tCn, 1.08f, tc, tKey != "normal");
                Add("silvally_" + tKey, string.Format("银伴战兽（{0}记忆）", tCn), tCn, "",
                    1.14f, 1.14f, 1.10f, "ＡＲ系统", "PKC_Ab_MultiAttack", "", tCn, 1.04f, tc, tKey != "normal");
            }

            // ========== 方案 C：8 种实时战斗动态变形 + 5 种环境/季节/拍档形态 ==========
            Add("aegislash_shield", "坚盾剑怪·盾牌形态", "钢", "幽灵", 0.72f, 0.72f, 1.58f, "战斗切换",
                "PKC_Ab_KingSShield", "", "", 1.00f, new Color(0.84f, 0.88f, 0.98f), true);
            Add("aegislash_blade", "坚盾剑怪·刀剑形态", "钢", "幽灵", 1.56f, 1.56f, 0.72f, "战斗切换",
                "", "", "", 1.08f, new Color(1.00f, 0.82f, 0.56f), true);

            Add("wishiwashi_school", "弱丁鱼·鱼群形态", "水", "", 1.65f, 1.65f, 1.60f, "鱼群",
                "", "", "", 1.42f, new Color(0.64f, 0.88f, 1.00f), true);
            Add("darmanitan_zen", "达摩狒狒·达摩模式", "火", "超能力", 0.75f, 1.55f, 1.38f, "达摩模式",
                "", "", "", 1.04f, new Color(0.80f, 0.78f, 1.00f), true);
            Add("minior_meteor", "小陨星·流星的样子", "岩石", "飞行", 0.85f, 0.85f, 1.48f, "界限盾壳",
                "", "", "", 1.02f, new Color(0.86f, 0.80f, 0.72f), true);
            Add("minior_core", "小陨星·核心显现", "岩石", "飞行", 1.45f, 1.45f, 0.80f, "界限盾壳",
                "", "", "", 0.94f, new Color(1.00f, 0.72f, 0.90f), true);

            Add("eiscue_ice", "冰砌鹅·结冻头", "冰", "", 1.02f, 1.00f, 1.28f, "结冻头",
                "", "", "", 1.04f, new Color(0.76f, 0.96f, 1.00f), true);
            Add("eiscue_noice", "冰砌鹅·解冻头", "冰", "", 1.16f, 1.05f, 0.86f, "结冻头",
                "", "", "", 0.96f, new Color(0.92f, 0.96f, 1.00f), false);

            Add("cramorant_gulping", "古月鸟·一口吞（衔刺梭鱼）", "飞行", "水", 1.10f, 1.12f, 1.05f, "一口导弹",
                "PKC_Ab_Surf", "", "", 1.04f, new Color(0.74f, 0.92f, 1.00f), true);
            Add("cramorant_gorging", "古月鸟·大口吞（衔皮卡丘）", "飞行", "水", 1.14f, 1.16f, 1.08f, "一口导弹",
                "PKC_Ab_Dive", "", "", 1.06f, new Color(1.00f, 0.94f, 0.62f), true);

            Add("morpeko_full", "莫鲁贝可·满腹花纹", "电", "恶", 1.10f, 1.05f, 1.08f, "饱了又饿",
                "PKC_Ab_AuraWheel", "", "电", 1.00f, new Color(1.00f, 0.94f, 0.68f), true);
            Add("morpeko_hangry", "莫鲁贝可·空腹花纹", "电", "恶", 1.32f, 1.10f, 0.92f, "饱了又饿",
                "PKC_Ab_AuraWheel", "", "恶", 1.04f, new Color(0.78f, 0.60f, 0.92f), true);

            Add("palafin_hero", "海豚侠·全能形态", "水", "", 1.62f, 1.38f, 1.28f, "全能变身",
                "PKC_Ab_JetPunch", "PKC_Ab_WaveCrash", "", 1.22f, new Color(0.60f, 0.84f, 1.00f), true);

            // 环境与季节形态
            Add("castform_sunny", "飘浮泡泡·太阳的样子", "火", "", 1.12f, 1.28f, 1.04f, "阴晴不定",
                "", "", "火", 1.02f, new Color(1.00f, 0.64f, 0.44f), true);
            Add("castform_rainy", "飘浮泡泡·雨水的样子", "水", "", 1.08f, 1.26f, 1.08f, "阴晴不定",
                "", "", "水", 1.02f, new Color(0.56f, 0.84f, 1.00f), true);
            Add("castform_snowy", "飘浮泡泡·雪云的样子", "冰", "", 1.08f, 1.26f, 1.08f, "阴晴不定",
                "", "", "冰", 1.02f, new Color(0.72f, 0.96f, 1.00f), true);

            Add("cherrim_sunshine", "樱花儿·晴天形态", "草", "", 1.32f, 1.22f, 1.26f, "花之礼",
                "", "", "", 1.06f, new Color(1.00f, 0.78f, 0.88f), true);

            Add("season_spring", "春之样子", "草", "一般", 1.05f, 1.05f, 1.05f, "", "", "", "", 1.00f, new Color(1.00f, 0.84f, 0.92f), true);
            Add("season_summer", "夏之样子", "草", "一般", 1.08f, 1.05f, 1.04f, "", "", "", "", 1.00f, new Color(0.72f, 1.00f, 0.72f), true);
            Add("season_fall", "秋之样子", "草", "一般", 1.08f, 1.08f, 1.04f, "", "", "", "", 1.00f, new Color(1.00f, 0.78f, 0.56f), true);
            Add("season_winter", "冬之样子", "草", "一般", 1.04f, 1.06f, 1.12f, "", "", "", "", 1.02f, new Color(0.84f, 0.92f, 1.00f), true);

            // 花舞鸟 4 风格
            Add("oricorio_baile", "花舞鸟·热辣热辣风格", "火", "飞行", 1.08f, 1.20f, 1.05f, "舞者",
                "PKC_Ab_RevelationDance", "", "火", 1.02f, new Color(1.00f, 0.58f, 0.52f), true);
            Add("oricorio_pompom", "花舞鸟·啪滋啪滋风格", "电", "飞行", 1.08f, 1.20f, 1.05f, "舞者",
                "PKC_Ab_RevelationDance", "", "电", 1.02f, new Color(1.00f, 0.94f, 0.54f), true);
            Add("oricorio_pau", "花舞鸟·呼拉呼拉风格", "超能力", "飞行", 1.06f, 1.22f, 1.08f, "舞者",
                "PKC_Ab_RevelationDance", "", "超能力", 1.02f, new Color(1.00f, 0.72f, 0.88f), true);
            Add("oricorio_sensu", "花舞鸟·轻盈轻盈风格", "幽灵", "飞行", 1.06f, 1.22f, 1.08f, "舞者",
                "PKC_Ab_RevelationDance", "", "幽灵", 1.02f, new Color(0.76f, 0.64f, 0.98f), true);

            // 吃吼霸 + 米立龙（发号施令 3 姿势加成）
            Add("dondozo_cmd_curly", "吃吼霸·发号施令（上弓·强攻）", "水", "", 1.56f, 1.32f, 1.38f, "天然",
                "PKC_Ab_OrderUp", "", "", 1.28f, new Color(1.00f, 0.82f, 0.62f), true);
            Add("dondozo_cmd_droopy", "吃吼霸·发号施令（下垂·铁壁）", "水", "", 1.36f, 1.28f, 1.58f, "天然",
                "PKC_Ab_OrderUp", "", "", 1.28f, new Color(1.00f, 0.76f, 0.86f), true);
            Add("dondozo_cmd_stretchy", "吃吼霸·发号施令（平挺·疾行）", "水", "", 1.42f, 1.34f, 1.42f, "天然",
                "PKC_Ab_OrderUp", "", "", 1.28f, new Color(1.00f, 0.96f, 0.62f), true);

            // ========== 方案 D：外观收藏与终局彩蛋 ==========
            Add("burmy_plant", "结草儿·草木蓑衣", "虫", "", 1.04f, 1.04f, 1.08f, "", "", "", "", 1.00f, new Color(0.72f, 0.98f, 0.72f), true);
            Add("burmy_sandy", "结草儿·砂土蓑衣", "虫", "", 1.06f, 1.02f, 1.12f, "", "", "", "", 1.00f, new Color(0.95f, 0.84f, 0.64f), true);
            Add("burmy_trash", "结草儿·垃圾蓑衣", "虫", "", 1.04f, 1.04f, 1.16f, "", "", "", "", 1.00f, new Color(1.00f, 0.74f, 0.84f), true);

            Add("furfrou_heart", "多丽米亚·心形造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(1.00f, 0.78f, 0.88f), true);
            Add("furfrou_star", "多丽米亚·星形造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(1.00f, 0.94f, 0.66f), true);
            Add("furfrou_diamond", "多丽米亚·菱形造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(0.78f, 0.94f, 1.00f), true);
            Add("furfrou_debutante", "多丽米亚·淑女造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(1.00f, 0.92f, 0.72f), true);
            Add("furfrou_matron", "多丽米亚·贵妇造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(0.86f, 0.74f, 1.00f), true);
            Add("furfrou_dandy", "多丽米亚·绅士造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(0.72f, 0.96f, 0.78f), true);
            Add("furfrou_lareine", "多丽米亚·女王造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(0.70f, 0.84f, 1.00f), true);
            Add("furfrou_kabuki", "多丽米亚·歌舞伎造型", "一般", "", 1.06f, 1.06f, 1.10f, "毛皮大衣", "", "", "", 1.02f, new Color(1.00f, 0.72f, 0.68f), true);
            Add("furfrou_pharaoh", "多丽米亚·国王造型", "一般", "", 1.08f, 1.08f, 1.12f, "毛皮大衣", "", "", "", 1.04f, new Color(1.00f, 0.88f, 0.56f), true);

            Add("pikachu_rockstar", "摇滚皮卡丘", "电", "", 1.16f, 1.12f, 1.06f, "避雷针", "PKC_Ab_MeteorMash", "", "", 1.03f, new Color(1.00f, 0.72f, 0.64f), true);
            Add("pikachu_belle", "贵妇皮卡丘", "电", "", 1.10f, 1.18f, 1.08f, "避雷针", "PKC_Ab_IcicleCrash", "", "", 1.03f, new Color(0.76f, 0.92f, 1.00f), true);
            Add("pikachu_popstar", "偶像皮卡丘", "电", "", 1.10f, 1.18f, 1.08f, "避雷针", "PKC_Ab_DrainingKiss", "", "", 1.03f, new Color(1.00f, 0.76f, 0.92f), true);
            Add("pikachu_phd", "博士皮卡丘", "电", "", 1.08f, 1.22f, 1.10f, "避雷针", "PKC_Ab_ElectricTerrain", "", "", 1.03f, new Color(0.86f, 0.88f, 1.00f), true);
            Add("pikachu_libre", "假面摔角手皮卡丘", "电", "", 1.24f, 1.08f, 1.10f, "避雷针", "PKC_Ab_FlyingPress", "", "", 1.05f, new Color(1.00f, 0.82f, 0.56f), true);
            Add("pikachu_cosplay", "换装皮卡丘·经典", "电", "", 1.12f, 1.12f, 1.06f, "避雷针", "", "", "", 1.02f, new Color(1.00f, 0.94f, 0.70f), true);

            Add("xerneas_active", "哲尔尼亚斯·活跃模式", "妖精", "", 1.20f, 1.28f, 1.12f, "妖精气场",
                "", "", "", 1.12f, new Color(0.82f, 0.94f, 1.00f), true);
            Add("eternatus_eternamax", "无极汰那·无极巨化", "毒", "龙", 1.45f, 1.58f, 1.65f, "压迫感",
                "PKC_Ab_Eternabeam", "PKC_Ab_DynamaxCannon", "", 1.55f, new Color(0.95f, 0.42f, 0.78f), true);
        }

        public static ExtendedFormSpec FindExtendedSpec(string formId)
        {
            if (string.IsNullOrEmpty(formId) || formId == "normal") return null;
            EnsureInitialized();
            ExtendedFormSpec spec;
            return Registry.TryGetValue(formId, out spec) ? spec : null;
        }

        public static string GetOverrideAbility(string formId)
        {
            ExtendedFormSpec s = FindExtendedSpec(formId);
            return s != null ? (s.overrideAbility ?? "") : "";
        }

        public static float GetRenderScaleMultiplier(string formId)
        {
            ExtendedFormSpec s = FindExtendedSpec(formId);
            return s != null ? s.scaleMult : 1.0f;
        }

        public static bool TryGetRenderTint(string formId, out Color tint)
        {
            ExtendedFormSpec s = FindExtendedSpec(formId);
            if (s != null && s.hasTint)
            {
                tint = s.tintColor;
                return true;
            }
            tint = Color.white;
            return false;
        }

        public static string ResolveDynamicMoveType(Pawn caster, CompPokemon cp, string abilityDefName, string defaultMoveType)
        {
            if (cp == null || string.IsNullOrEmpty(abilityDefName)) return defaultMoveType;
            EnsureInitialized();
            ExtendedFormSpec spec = FindExtendedSpec(cp.activeSpecialForm);
            string spk = cp.Props != null ? (cp.Props.speciesKey ?? "") : "";

            if (abilityDefName == "PKC_Ab_Judgment" && spk == "arceus" && spec != null && !string.IsNullOrEmpty(spec.dynamicMoveType))
                return spec.dynamicMoveType;
            if (abilityDefName == "PKC_Ab_MultiAttack" && spk == "silvally" && spec != null && !string.IsNullOrEmpty(spec.dynamicMoveType))
                return spec.dynamicMoveType;
            if (abilityDefName == "PKC_Ab_IvyCudgel" && spk == "ogerpon" && spec != null && !string.IsNullOrEmpty(spec.dynamicMoveType))
                return spec.dynamicMoveType;
            if (abilityDefName == "PKC_Ab_TechnoBlast" && spk == "genesect" && spec != null && !string.IsNullOrEmpty(spec.dynamicMoveType))
                return spec.dynamicMoveType;
            if (abilityDefName == "PKC_Ab_RevelationDance")
            {
                if (spk == "oricorio" && spec != null && !string.IsNullOrEmpty(spec.dynamicMoveType))
                    return spec.dynamicMoveType;
                string revT1, revT2;
                cp.GetActiveTypes(caster, out revT1, out revT2);
                if (!string.IsNullOrEmpty(revT1))
                    return revT1;
            }
            if (abilityDefName == "PKC_Ab_AuraWheel" && spk == "morpeko")
                return cp.activeSpecialForm == "morpeko_hangry" ? "恶" : "电";
            if (abilityDefName == "PKC_Ab_TeraStarstorm" && spk == "terapagos" && cp.activeSpecialForm == "terapagos_stellar")
                return "星晶";

            if (cp.GetEffectiveAbilityName(caster) == "湿润之声")
            {
                AbilityDef soundAd = DefDatabase<AbilityDef>.GetNamed(abilityDefName, false);
                if (soundAd != null && PokemonTraitRuntime.IsSoundMove(soundAd.defName))
                {
                    return "水";
                }
            }

            return defaultMoveType;
        }

        public static bool IsFusionForm(string formId)
        {
            if (string.IsNullOrEmpty(formId)) return false;
            for (int i = 0; i < FusionRecipes.Length; i++)
            {
                if (FusionRecipes[i].fusionFormId == formId) return true;
            }
            return false;
        }

        public static bool CanBeManuallySwitchedAtAltar(string speciesKey)
        {
            if (string.IsNullOrEmpty(speciesKey)) return false;
            return speciesKey == "deoxys" || speciesKey == "shaymin" || speciesKey == "giratina"
                || speciesKey == "hoopa" || speciesKey == "meloetta" || speciesKey == "dialga"
                || speciesKey == "palkia" || speciesKey == "zacian" || speciesKey == "zamazenta"
                || speciesKey == "ogerpon" || speciesKey == "genesect" || speciesKey == "zygarde"
                || speciesKey == "tornadus" || speciesKey == "thundurus" || speciesKey == "landorus"
                || speciesKey == "enamorus" || speciesKey == "keldeo" || speciesKey == "urshifu"
                || speciesKey == "ursaluna" || speciesKey == "terapagos" || speciesKey == "koraidon"
                || speciesKey == "miraidon" || speciesKey == "arceus" || speciesKey == "silvally"
                || speciesKey == "oricorio" || speciesKey == "furfrou" || speciesKey == "pikachu"
                || speciesKey == "kyurem" || speciesKey == "necrozma" || speciesKey == "calyrex";
        }

        public static string[] GetExtendedFormIdsForSpecies(string speciesKey)
        {
            if (speciesKey == "zacian") return new string[] { "normal", "zacian_crowned" };
            if (speciesKey == "zamazenta") return new string[] { "normal", "zamazenta_crowned" };
            if (speciesKey == "dialga") return new string[] { "normal", "dialga_origin" };
            if (speciesKey == "palkia") return new string[] { "normal", "palkia_origin" };
            if (speciesKey == "ogerpon") return new string[] { "ogerpon_teal", "ogerpon_wellspring", "ogerpon_hearthflame", "ogerpon_cornerstone" };
            if (speciesKey == "genesect") return new string[] { "normal", "genesect_burn", "genesect_shock", "genesect_chill", "genesect_douse" };
            if (speciesKey == "zygarde") return new string[] { "zygarde_ten", "zygarde_fifty", "zygarde_complete" };
            if (speciesKey == "tornadus") return new string[] { "normal", "tornadus_therian" };
            if (speciesKey == "thundurus") return new string[] { "normal", "thundurus_therian" };
            if (speciesKey == "landorus") return new string[] { "normal", "landorus_therian" };
            if (speciesKey == "enamorus") return new string[] { "normal", "enamorus_therian" };
            if (speciesKey == "keldeo") return new string[] { "normal", "keldeo_resolute" };
            if (speciesKey == "urshifu") return new string[] { "urshifu_single", "urshifu_rapid" };
            if (speciesKey == "ursaluna") return new string[] { "normal", "ursaluna_bloodmoon" };
            if (speciesKey == "terapagos") return new string[] { "normal", "terapagos_terastal", "terapagos_stellar" };
            if (speciesKey == "koraidon") return new string[] { "koraidon_ride", "koraidon_battle" };
            if (speciesKey == "miraidon") return new string[] { "miraidon_ride", "miraidon_battle" };
            if (speciesKey == "oricorio") return new string[] { "oricorio_baile", "oricorio_pompom", "oricorio_pau", "oricorio_sensu" };
            if (speciesKey == "furfrou")
            {
                return new string[]
                {
                    "normal", "furfrou_heart", "furfrou_star", "furfrou_diamond",
                    "furfrou_debutante", "furfrou_matron", "furfrou_dandy",
                    "furfrou_lareine", "furfrou_kabuki", "furfrou_pharaoh"
                };
            }
            if (speciesKey == "pikachu")
            {
                return new string[]
                {
                    "normal", "pikachu_rockstar", "pikachu_belle", "pikachu_popstar",
                    "pikachu_phd", "pikachu_libre", "pikachu_cosplay"
                };
            }
            if (speciesKey == "arceus")
            {
                string[] arr = new string[AllEighteenTypeKeys.Length];
                for (int i = 0; i < AllEighteenTypeKeys.Length; i++) arr[i] = "arceus_" + AllEighteenTypeKeys[i];
                return arr;
            }
            if (speciesKey == "silvally")
            {
                string[] arr = new string[AllEighteenTypeKeys.Length];
                for (int i = 0; i < AllEighteenTypeKeys.Length; i++) arr[i] = "silvally_" + AllEighteenTypeKeys[i];
                return arr;
            }
            return new string[0];
        }

        public static void GrantFormSignatureMoves(Pawn pawn, CompPokemon cp, string formId, out string learnedMsg)
        {
            learnedMsg = "";
            if (pawn == null || cp == null || pawn.abilities == null) return;
            ExtendedFormSpec s = FindExtendedSpec(formId);
            if (s == null) return;

            string[] moves = new string[] { s.signatureMove1, s.signatureMove2 };
            List<string> gained = new List<string>();
            for (int i = 0; i < moves.Length; i++)
            {
                string defN = moves[i];
                if (string.IsNullOrEmpty(defN)) continue;
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(defN, false);
                if (ad == null) continue;
                if (!cp.learnedTmAbilities.Contains(defN))
                {
                    cp.learnedTmAbilities.Add(defN);
                }
                if (pawn.abilities.GetAbility(ad, false) == null)
                {
                    pawn.abilities.GainAbility(ad);
                    gained.Add(ad.label);
                }
            }
            if (gained.Count > 0)
            {
                learnedMsg = string.Format("，并领悟招牌技【{0}】", string.Join(" / ", gained.ToArray()));
            }
        }

        // ==================== 方案 A：无损合体与分离引擎 ====================
        public static bool TryFusePair(Pawn host, Pawn partner, string fusionFormId)
        {
            if (host == null || partner == null || host == partner || host.Dead || partner.Dead) return false;
            CompPokemon hostComp = host.TryGetComp<CompPokemon>();
            CompPokemon partnerComp = partner.TryGetComp<CompPokemon>();
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            if (hostComp == null || partnerComp == null || gc == null) return false;

            if (hostComp.fusedPartnerId > 0 || gc.HasFusedPartner(host.thingIDNumber))
            {
                PKC_UI.Message("该主体宝可梦当前已处于合体状态，请先解除合体后再重新融合。", host, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (partnerComp.fusedPartnerId > 0 || gc.HasFusedPartner(partner.thingIDNumber))
            {
                PKC_UI.Message("副体宝可梦当前正处于另一合体状态，无法作为融合材料。", partner, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Map map = host.Map ?? partner.Map;
            IntVec3 pos = host.Spawned ? host.Position : partner.Position;

            if (partner.Spawned)
            {
                partner.DeSpawn(DestroyMode.Vanish);
            }
            if (Find.WorldPawns != null && !Find.WorldPawns.Contains(partner))
            {
                Find.WorldPawns.PassToWorld(partner, RimWorld.Planet.PawnDiscardDecideMode.KeepForever);
            }

            gc.RegisterFusedPartner(host.thingIDNumber, partner);
            hostComp.fusedPartnerId = partner.thingIDNumber;
            hostComp.fusedFormId = fusionFormId;
            hostComp.activeSpecialForm = fusionFormId;

            string learnedMsg;
            GrantFormSignatureMoves(host, hostComp, fusionFormId, out learnedMsg);
            if (host.Drawer != null && host.Drawer.renderer != null)
            {
                host.Drawer.renderer.SetAllGraphicsDirty();
            }

            if (map != null && pos.IsValid && pos.InBounds(map))
            {
                Vector3 vp = pos.ToVector3Shifted();
                hostComp.TriggerChargeAnim(0.60f);
                PokemonVfxHelper.SpawnAwakeningBurst(map, vp, new Color(0.75f, 0.95f, 1.0f), 1.65f);
                PokemonVfxFrames.SpawnAwakeningFrameVfx(map, vp, new Color(0.75f, 0.95f, 1.0f), "mega");
                FleckMaker.ThrowLightningGlow(vp, map, 3.2f);
                FleckMaker.ThrowMetaPuff(vp, map);
                PKC_UI.ThrowText(vp, map, "★合体完成·" + PokemonSpecialFormHelper.GetFormLabel(fusionFormId) + "!", new Color(0.75f, 0.95f, 1.0f), 3.0f);
                PokemonAudio.PlaySfx("MegaAwaken", map, pos);
                PokemonAudio.PlayCry(host);
            }
            PKC_UI.Message(
                string.Format("基因共鸣爆发！{0} 与 {1} 成功无损合体为【{2}】{3}！（副体已完好收纳，随时可一键分离）",
                    host.LabelShortCap, partner.LabelShortCap, PokemonSpecialFormHelper.GetFormLabel(fusionFormId), learnedMsg),
                host, MessageTypeDefOf.PositiveEvent, true);
            return true;
        }

        public static bool TrySeparateFusion(Pawn host, Map fallbackMap, IntVec3 fallbackPos, bool silent)
        {
            if (host == null) return false;
            CompPokemon hostComp = host.TryGetComp<CompPokemon>();
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            if (hostComp == null || gc == null) return false;

            Pawn partner = gc.PopFusedPartner(host.thingIDNumber);
            string oldFormLabel = PokemonSpecialFormHelper.GetFormLabel(hostComp.fusedFormId);

            hostComp.fusedPartnerId = -1;
            hostComp.fusedFormId = "";
            if (IsFusionForm(hostComp.activeSpecialForm))
            {
                hostComp.activeSpecialForm = "";
            }
            if (host.Drawer != null && host.Drawer.renderer != null)
            {
                host.Drawer.renderer.SetAllGraphicsDirty();
            }

            if (partner == null)
            {
                return false;
            }

            Map targetMap = (host.Spawned && host.Map != null) ? host.Map : (fallbackMap ?? Find.AnyPlayerHomeMap);
            IntVec3 anchor = (host.Spawned && host.Map != null) ? host.Position : fallbackPos;
            if (targetMap != null)
            {
                if (!anchor.IsValid || !anchor.InBounds(targetMap))
                {
                    anchor = DropCellFinder.TradeDropSpot(targetMap);
                }
                IntVec3 spawnCell;
                if (!CellFinder.TryFindRandomCellNear(anchor, targetMap, 3, delegate(IntVec3 c) { return c.Standable(targetMap) && !c.Fogged(targetMap); }, out spawnCell))
                {
                    spawnCell = anchor;
                }
                if (Find.WorldPawns != null && Find.WorldPawns.Contains(partner))
                {
                    Find.WorldPawns.RemovePawn(partner);
                }
                if (!partner.Spawned)
                {
                    GenSpawn.Spawn(partner, spawnCell, targetMap, WipeMode.Vanish);
                }
                if (partner.Faction != Faction.OfPlayer)
                {
                    partner.SetFaction(Faction.OfPlayer, null);
                }
                Vector3 vp = spawnCell.ToVector3Shifted();
                FleckMaker.ThrowLightningGlow(vp, targetMap, 2.4f);
                FleckMaker.ThrowMetaPuff(vp, targetMap);
                if (!silent)
                {
                    PKC_UI.ThrowText(vp, targetMap, "合体解除·" + partner.LabelShortCap + " 归队!", new Color(0.82f, 0.96f, 0.85f), 2.5f);
                    PKC_UI.Message(
                        string.Format("【{0}】已平稳解除合体！{1} 与 {2} 均完好无损地回到了营地。",
                            oldFormLabel, host.LabelShortCap, partner.LabelShortCap),
                        partner, MessageTypeDefOf.PositiveEvent, true);
                }
            }
            return true;
        }

        public static void OpenFusionMenu(Map map, string groupFilter)
        {
            if (map == null) return;
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            List<FloatMenuOption> opts = new List<FloatMenuOption>();

            // 先列可解除合体的现有合体个体
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null || cp.fusedPartnerId <= 0) continue;
                string spk = cp.Props.speciesKey ?? "";
                if (!string.IsNullOrEmpty(groupFilter) && spk != groupFilter) continue;

                Pawn capturedHost = p;
                opts.Add(new FloatMenuOption(
                    string.Format("【解除合体】{0}（当前：{1}）", p.LabelShortCap, PokemonSpecialFormHelper.GetFormLabel(cp.fusedFormId)),
                    delegate
                    {
                        TrySeparateFusion(capturedHost, capturedHost.Map, capturedHost.Position, false);
                    }));
            }

            // 再列可发起合体的配对
            for (int ri = 0; ri < FusionRecipes.Length; ri++)
            {
                FusionRecipeSpec rec = FusionRecipes[ri];
                if (!string.IsNullOrEmpty(groupFilter) && rec.groupKey != groupFilter) continue;

                List<Pawn> hosts = new List<Pawn>();
                List<Pawn> partners = new List<Pawn>();
                for (int i = 0; i < allies.Count; i++)
                {
                    Pawn p = allies[i];
                    if (p == null || p.Dead || p.Downed) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp == null || cp.fusedPartnerId > 0) continue;
                    string spk = cp.Props.speciesKey ?? "";
                    if (spk == rec.hostSpeciesKey) hosts.Add(p);
                    if (spk == rec.partnerSpeciesKey) partners.Add(p);
                }

                for (int hi = 0; hi < hosts.Count; hi++)
                {
                    for (int pi = 0; pi < partners.Count; pi++)
                    {
                        Pawn h = hosts[hi];
                        Pawn pt = partners[pi];
                        string fid = rec.fusionFormId;
                        opts.Add(new FloatMenuOption(
                            string.Format("【执行合体】{0} + {1} → {2}", h.LabelShortCap, pt.LabelShortCap, rec.label),
                            delegate
                            {
                                TryFusePair(h, pt, fid);
                            }));
                    }
                }
            }

            if (opts.Count == 0)
            {
                PKC_UI.Message("当前地图缺少可匹配合体的己方传说宝可梦（需将主体与副体均释放到地图上）。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        // ==================== 方案 B/C/D：实时自动形态同步与战斗动态变形 ====================
        private static bool IsPawnInCombat(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null) return false;
            if (pawn.Drafted) return true;
            if (pawn.mindState != null && pawn.mindState.enemyTarget != null) return true;
            if (pawn.CurJob != null && (pawn.CurJob.def == JobDefOf.AttackMelee || pawn.CurJob.def == JobDefOf.AttackStatic || pawn.CurJob.def == PokemonDefOf.PKC_CastElementalMove))
                return true;
            // 检测 14 格内是否存在敌对目标
            IReadOnlyList<Pawn> allPawns = pawn.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn other = allPawns[i];
                if (other != null && other != pawn && !other.Dead && !other.Downed
                    && GenHostility.HostileTo(pawn, other)
                    && other.Position.DistanceToSquared(pawn.Position) <= 196f)
                {
                    return true;
                }
            }
            return false;
        }

        private static void SetDynamicFormSilent(Pawn pawn, CompPokemon cp, string newForm, string toast, Color color)
        {
            if (cp == null || string.Equals(cp.activeSpecialForm, newForm, StringComparison.Ordinal)) return;
            cp.activeSpecialForm = newForm ?? "";
            string learnedMsg;
            GrantFormSignatureMoves(pawn, cp, cp.activeSpecialForm, out learnedMsg);
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            if (pawn != null && pawn.Spawned && pawn.Map != null && !string.IsNullOrEmpty(toast))
            {
                cp.TriggerChargeAnim(0.45f);
                PokemonVfxHelper.SpawnShockwaveRing(pawn.Map, pawn.DrawPos, color, 1.4f, 22);
                PokemonAudio.PlaySfx("TeraBurst", pawn.Map, pawn.Position);
                PKC_UI.ThrowText(pawn.Position.ToVector3Shifted(), pawn.Map, toast, color, 2.2f);
            }
        }

        public static void TickDynamicAndItemForms(Pawn pawn, CompPokemon cp, int now)
        {
            if (pawn == null || cp == null || pawn.Dead || !pawn.Spawned || pawn.Map == null) return;
            EnsureInitialized();
            string spk = cp.Props != null ? (cp.Props.speciesKey ?? "") : "";
            string held = cp.heldItemDefName ?? "";
            float hpPct = (pawn.health != null && pawn.health.summaryHealth != null)
                ? pawn.health.summaryHealth.SummaryHealthPercent
                : 1.0f;
            bool inCombat = IsPawnInCombat(pawn);
            Map map = pawn.Map;

            // --- 1. 携带道具驱动的传说神兽形态联动 ---
            if (spk == "zacian")
            {
                if (held == "PKC_RustedRelic")
                    SetDynamicFormSilent(pawn, cp, "zacian_crowned", "苍响·剑之王觉醒!", new Color(0.76f, 0.94f, 1.0f));
                else if (cp.activeSpecialForm == "zacian_crowned")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "zamazenta")
            {
                if (held == "PKC_RustedRelic")
                    SetDynamicFormSilent(pawn, cp, "zamazenta_crowned", "藏玛然特·盾之王觉醒!", new Color(1.0f, 0.78f, 0.76f));
                else if (cp.activeSpecialForm == "zamazenta_crowned")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "dialga")
            {
                if (held == "PKC_OriginOrb")
                    SetDynamicFormSilent(pawn, cp, "dialga_origin", "帝牙卢卡·起源显现!", new Color(0.76f, 0.92f, 1.0f));
                else if (cp.activeSpecialForm == "dialga_origin")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "palkia")
            {
                if (held == "PKC_OriginOrb")
                    SetDynamicFormSilent(pawn, cp, "palkia_origin", "帕路奇亚·起源显现!", new Color(1.0f, 0.80f, 0.96f));
                else if (cp.activeSpecialForm == "palkia_origin")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "ogerpon")
            {
                string maskForm = "ogerpon_teal";
                if (held == "PKC_WellspringMask") maskForm = "ogerpon_wellspring";
                else if (held == "PKC_HearthflameMask") maskForm = "ogerpon_hearthflame";
                else if (held == "PKC_CornerstoneMask") maskForm = "ogerpon_cornerstone";
                else if (held == "PKC_TealMask") maskForm = "ogerpon_teal";
                else if (!string.IsNullOrEmpty(cp.activeSpecialForm)) maskForm = cp.activeSpecialForm;
                SetDynamicFormSilent(pawn, cp, maskForm, "面具切换·" + PokemonSpecialFormHelper.GetFormLabel(maskForm), new Color(0.75f, 1.0f, 0.78f));
                return;
            }
            if (spk == "genesect")
            {
                if (held == "PKC_BurnDrive") SetDynamicFormSilent(pawn, cp, "genesect_burn", "装填·火焰卡带", new Color(1.0f, 0.65f, 0.55f));
                else if (held == "PKC_ShockDrive") SetDynamicFormSilent(pawn, cp, "genesect_shock", "装填·闪电卡带", new Color(1.0f, 0.95f, 0.55f));
                else if (held == "PKC_ChillDrive") SetDynamicFormSilent(pawn, cp, "genesect_chill", "装填·冰冻卡带", new Color(0.70f, 0.96f, 1.0f));
                else if (held == "PKC_DouseDrive") SetDynamicFormSilent(pawn, cp, "genesect_douse", "装填·水流卡带", new Color(0.60f, 0.84f, 1.0f));
                return;
            }

            // --- 2. 基格尔德群聚变形（仅特性为「群聚变形」时半血自动晋升完全体并回复部分伤势） ---
            if (spk == "zygarde")
            {
                if (cp.GetEffectiveAbilityName(pawn) == "群聚变形" && hpPct <= 0.55f && cp.activeSpecialForm != "zygarde_complete")
                {
                    SetDynamicFormSilent(pawn, cp, "zygarde_complete", "★群聚变形·基格尔德完全体!", new Color(0.55f, 1.00f, 0.78f));
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 35f);
                }
                return;
            }

            // --- 3. 故勒顿 / 密勒顿（骑乘形态 ↔ 战斗形态自动切换） ---
            if (spk == "koraidon" || spk == "miraidon")
            {
                bool isKora = spk == "koraidon";
                string desired = inCombat ? (isKora ? "koraidon_battle" : "miraidon_battle") : (isKora ? "koraidon_ride" : "miraidon_ride");
                SetDynamicFormSilent(pawn, cp, desired,
                    inCombat ? (isKora ? "故勒顿·战斗完全形态!" : "密勒顿·完整战斗形态!") : "",
                    isKora ? new Color(1.0f, 0.65f, 0.45f) : new Color(0.68f, 0.75f, 1.0f));

                if (!inCombat && PokemonDefOf.PKC_RideMode != null && pawn.health != null && pawn.health.hediffSet != null)
                {
                    Hediff rm = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RideMode);
                    if (rm != null) pawn.health.RemoveHediff(rm);
                    pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_RideMode, pawn, null), null, null, null);
                }
                return;
            }

            // --- 4. 太乐巴戈斯（太晶化时自动升格星晶形态并触发归零化境） ---
            if (spk == "terapagos")
            {
                if (cp.IsTerastallized(pawn))
                {
                    if (cp.activeSpecialForm != "terapagos_stellar")
                    {
                        SetDynamicFormSilent(pawn, cp, "terapagos_stellar", "★星晶升格·归零化境!", new Color(0.84f, 0.96f, 1.00f));
                        // 归零化境：净化暴雨/沙尘/剧毒天气回归晴朗
                        if (map.weatherManager != null)
                        {
                            WeatherDef clearW = DefDatabase<WeatherDef>.GetNamed("Clear", false);
                            if (clearW != null && map.weatherManager.curWeather != clearW)
                            {
                                map.weatherManager.TransitionTo(clearW);
                            }
                        }
                    }
                }
                else if (cp.activeSpecialForm == "terapagos_stellar")
                {
                    SetDynamicFormSilent(pawn, cp, "terapagos_terastal", "", Color.white);
                }
                return;
            }

            // --- 5. 无极汰那（极巨化时展现终局无极巨化形态） ---
            if (spk == "eternatus")
            {
                bool isDmax = pawn.health != null && pawn.health.hediffSet != null
                    && PokemonDefOf.PKC_Dynamaxed != null
                    && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null;
                if (isDmax)
                    SetDynamicFormSilent(pawn, cp, "eternatus_eternamax", "★终局降临·无极巨化无极汰那!", new Color(1.0f, 0.42f, 0.78f));
                else if (cp.activeSpecialForm == "eternatus_eternamax")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }

            // --- 6. 哲尔尼亚斯（战斗活跃 / 非战斗放松） ---
            if (spk == "xerneas")
            {
                if (inCombat)
                    SetDynamicFormSilent(pawn, cp, "xerneas_active", "生命鹿角·活跃模式!", new Color(0.82f, 0.94f, 1.00f));
                else if (cp.activeSpecialForm == "xerneas_active")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }

            // --- 7. 方案 C：8 种实时战斗动态变形 ---
            if (spk == "aegislash")
            {
                if (!inCombat && cp.activeSpecialForm != "aegislash_shield")
                {
                    SetDynamicFormSilent(pawn, cp, "aegislash_shield", "战斗切换·盾牌形态", new Color(0.84f, 0.88f, 0.98f));
                }
                else if (string.IsNullOrEmpty(cp.activeSpecialForm))
                {
                    SetDynamicFormSilent(pawn, cp, "aegislash_shield", "", Color.white);
                }
                return;
            }
            if (spk == "wishiwashi")
            {
                if (cp.EffectiveLevel >= 20 && hpPct > 0.25f)
                    SetDynamicFormSilent(pawn, cp, "wishiwashi_school", "★鱼群集结!", new Color(0.60f, 0.88f, 1.0f));
                else if (cp.activeSpecialForm == "wishiwashi_school")
                    SetDynamicFormSilent(pawn, cp, "", "鱼群散开了...", new Color(0.82f, 0.88f, 0.96f));
                return;
            }
            if (spk == "darmanitan")
            {
                if (hpPct <= 0.50f && cp.GetEffectiveAbilityName(pawn) == "达摩模式")
                    SetDynamicFormSilent(pawn, cp, "darmanitan_zen", "达摩模式·冥想爆发!", new Color(0.82f, 0.76f, 1.0f));
                else if (hpPct > 0.50f && cp.activeSpecialForm == "darmanitan_zen")
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "minior")
            {
                if (hpPct <= 0.50f)
                    SetDynamicFormSilent(pawn, cp, "minior_core", "界限盾壳破碎·核心显现!", new Color(1.0f, 0.72f, 0.90f));
                else
                    SetDynamicFormSilent(pawn, cp, "minior_meteor", "", Color.white);
                return;
            }
            if (spk == "eiscue")
            {
                bool weatherSuppressedEis = PokemonTraitRuntime.IsWeatherSuppressed(map, pawn, null);
                bool coldOrSnow = (!weatherSuppressedEis && map.weatherManager != null && map.weatherManager.curWeather != null && map.weatherManager.curWeather.snowRate > 0.05f)
                    || pawn.Position.GetTemperature(map) <= 0f;
                if (coldOrSnow && now < cp.iceFaceBrokenUntilTick && cp.GetEffectiveAbilityName(pawn) == "结冻头")
                {
                    cp.iceFaceBrokenUntilTick = 0;
                    SetDynamicFormSilent(pawn, cp, "eiscue_ice", "风雪重铸·结冻头再生!", new Color(0.74f, 0.96f, 1.0f));
                }
                else if (now >= cp.iceFaceBrokenUntilTick)
                {
                    SetDynamicFormSilent(pawn, cp, "eiscue_ice", "", Color.white);
                }
                else
                {
                    SetDynamicFormSilent(pawn, cp, "eiscue_noice", "", Color.white);
                }
                return;
            }
            if (spk == "morpeko")
            {
                float foodPct = (pawn.needs != null && pawn.needs.food != null) ? pawn.needs.food.CurLevelPercentage : 1.0f;
                if (foodPct < 0.50f)
                    SetDynamicFormSilent(pawn, cp, "morpeko_hangry", "空腹花纹·暴躁恶系!", new Color(0.80f, 0.60f, 0.95f));
                else
                    SetDynamicFormSilent(pawn, cp, "morpeko_full", "", Color.white);
                return;
            }
            if (spk == "palafin")
            {
                if (cp.palafinHeroReady && cp.activeSpecialForm != "palafin_hero")
                {
                    SetDynamicFormSilent(pawn, cp, "palafin_hero", "★全能变身·海豚侠英雄降临!", new Color(0.60f, 0.86f, 1.0f));
                }
                return;
            }

            // --- 8. 吃吼霸 + 米立龙：发号施令双宠协同 ---
            if (spk == "dondozo")
            {
                Pawn nearbyTatsu = null;
                IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, pawn.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn ally = allies[i];
                        if (ally == null || ally == pawn || ally.Dead || ally.Downed) continue;
                        CompPokemon acp = ally.TryGetComp<CompPokemon>();
                        if (acp != null && acp.Props != null && acp.Props.speciesKey == "tatsugiri"
                            && ally.Position.DistanceToSquared(pawn.Position) <= 144f)
                        {
                            nearbyTatsu = ally;
                            break;
                        }
                    }
                }
                if (nearbyTatsu != null && (inCombat || IsPawnInCombat(nearbyTatsu)))
                {
                    CompPokemon tcp = nearbyTatsu.TryGetComp<CompPokemon>();
                    int posture = tcp != null ? Math.Abs(nearbyTatsu.thingIDNumber) % 3 : 0;
                    string cmdForm = posture == 1 ? "dondozo_cmd_droopy" : (posture == 2 ? "dondozo_cmd_stretchy" : "dondozo_cmd_curly");
                    SetDynamicFormSilent(pawn, cp, cmdForm, "★发号施令·米立龙进驻指挥!", new Color(1.0f, 0.84f, 0.58f));
                    if (PokemonDefOf.PKC_TatsugiriCommand != null && pawn.health != null && pawn.health.hediffSet != null)
                    {
                        Hediff oldC = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TatsugiriCommand);
                        if (oldC != null) pawn.health.RemoveHediff(oldC);
                        pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_TatsugiriCommand, pawn, null), null, null, null);
                    }
                    // 米立龙获得短暂护盾保护
                    if (PokemonDefOf.PKC_ProtectShield != null && nearbyTatsu.health != null && nearbyTatsu.health.hediffSet != null
                        && nearbyTatsu.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ProtectShield) == null)
                    {
                        nearbyTatsu.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ProtectShield, nearbyTatsu, null), null, null, null);
                    }
                }
                else if (cp.activeSpecialForm.StartsWith("dondozo_cmd_", StringComparison.Ordinal))
                {
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                }
                return;
            }

            // --- 9. 环境与季节自动形态 ---
            if (spk == "castform")
            {
                if (PokemonTraitRuntime.IsWeatherSuppressed(map, pawn, null) || cp.GetEffectiveAbilityName(pawn) != "阴晴不定")
                {
                    if (!string.IsNullOrEmpty(cp.activeSpecialForm))
                    {
                        SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                    }
                    return;
                }
                WeatherDef w = map.weatherManager != null ? map.weatherManager.curWeather : null;
                float temp = pawn.Position.GetTemperature(map);
                if ((w != null && w.snowRate > 0.05f) || temp <= 0f)
                    SetDynamicFormSilent(pawn, cp, "castform_snowy", "阴晴不定·雪云形态", new Color(0.74f, 0.96f, 1.0f));
                else if (w != null && w.rainRate > 0.05f)
                    SetDynamicFormSilent(pawn, cp, "castform_rainy", "阴晴不定·雨水形态", new Color(0.58f, 0.84f, 1.0f));
                else if (GenLocalDate.HourInteger(map) >= 7 && GenLocalDate.HourInteger(map) <= 18 && temp >= 18f)
                    SetDynamicFormSilent(pawn, cp, "castform_sunny", "阴晴不定·太阳形态", new Color(1.0f, 0.66f, 0.44f));
                else
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                return;
            }
            if (spk == "cherrim")
            {
                bool weatherSuppressedCh = PokemonTraitRuntime.IsWeatherSuppressed(map, pawn, null);
                WeatherDef w = map.weatherManager != null ? map.weatherManager.curWeather : null;
                bool sunnyDay = !weatherSuppressedCh && cp.GetEffectiveAbilityName(pawn) == "花之礼"
                    && (w == null || (w.rainRate < 0.05f && w.snowRate < 0.05f))
                    && GenLocalDate.HourInteger(map) >= 7 && GenLocalDate.HourInteger(map) <= 18;
                if (sunnyDay)
                {
                    SetDynamicFormSilent(pawn, cp, "cherrim_sunshine", "花之礼·晴天绽放!", new Color(1.0f, 0.78f, 0.88f));
                    if (PokemonDefOf.PKC_FlowerGiftBuff != null)
                    {
                        IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, pawn.Faction);
                        if (allies != null)
                        {
                            for (int i = 0; i < allies.Count; i++)
                            {
                                Pawn ally = allies[i];
                                if (ally == null || ally.Dead || ally.health == null || ally.health.hediffSet == null) continue;
                                if (ally.Position.DistanceToSquared(pawn.Position) <= 49f)
                                {
                                    Hediff oldFg = ally.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FlowerGiftBuff);
                                    if (oldFg != null) ally.health.RemoveHediff(oldFg);
                                    ally.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_FlowerGiftBuff, ally, null), null, null, null);
                                }
                            }
                        }
                    }
                }
                else if (cp.activeSpecialForm == "cherrim_sunshine")
                {
                    SetDynamicFormSilent(pawn, cp, "", "", Color.white);
                }
                return;
            }
            if (spk == "deerling" || spk == "sawsbuck")
            {
                Season s = GenLocalDate.Season(map);
                string sf = "season_spring";
                if (s == Season.Summer || s == Season.PermanentSummer) sf = "season_summer";
                else if (s == Season.Fall) sf = "season_fall";
                else if (s == Season.Winter || s == Season.PermanentWinter) sf = "season_winter";
                SetDynamicFormSilent(pawn, cp, sf, "", Color.white);
                return;
            }
            if (spk == "burmy")
            {
                Room room = pawn.GetRoom(RegionType.Set_Passable);
                TerrainDef terr = pawn.Position.GetTerrain(map);
                string bf = "burmy_plant";
                if (room != null && !room.PsychologicallyOutdoors) bf = "burmy_trash";
                else if (terr != null && (terr.defName.IndexOf("Sand", StringComparison.OrdinalIgnoreCase) >= 0
                    || terr.defName.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0
                    || terr.defName.IndexOf("Gravel", StringComparison.OrdinalIgnoreCase) >= 0))
                    bf = "burmy_sandy";
                SetDynamicFormSilent(pawn, cp, bf, "", Color.white);
                return;
            }
            if (spk == "furfrou" && !string.IsNullOrEmpty(cp.activeSpecialForm) && cp.activeSpecialForm.StartsWith("furfrou_", StringComparison.Ordinal))
            {
                // 华丽造型的多丽米亚定期令周边殖民者心旷神怡
                if (PokemonDefOf.PKC_Thought_PettedPokemon != null && Rand.Chance(0.35f))
                {
                    IReadOnlyList<Pawn> cols = map.mapPawns.FreeColonistsSpawned;
                    for (int i = 0; i < cols.Count; i++)
                    {
                        Pawn c = cols[i];
                        if (c != null && !c.Dead && c.Position.DistanceToSquared(pawn.Position) <= 36f
                            && c.needs != null && c.needs.mood != null && c.needs.mood.thoughts != null && c.needs.mood.thoughts.memories != null)
                        {
                            c.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PettedPokemon, null, null);
                        }
                    }
                }
            }
        }

        // 在招式施放时触发：坚盾剑怪切换、古月鸟衔鱼
        public static void OnMoveUsed(Pawn caster, CompPokemon cp, string abilityDefName, string moveKind, string specBehavior)
        {
            if (caster == null || cp == null || caster.Dead) return;
            string spk = cp.Props != null ? (cp.Props.speciesKey ?? "") : "";

            if (spk == "aegislash")
            {
                if (abilityDefName == "PKC_Ab_KingSShield" || specBehavior == "protect" || specBehavior == "spiky_protect")
                {
                    SetDynamicFormSilent(caster, cp, "aegislash_shield", "王者盾牌·铁壁切换!", new Color(0.84f, 0.88f, 0.98f));
                }
                else if (moveKind == "single" || moveKind == "aoe")
                {
                    SetDynamicFormSilent(caster, cp, "aegislash_blade", "战斗切换·刀剑出鞘!", new Color(1.00f, 0.82f, 0.56f));
                }
            }
            else if (spk == "cramorant")
            {
                if (abilityDefName == "PKC_Ab_Surf" || abilityDefName == "PKC_Ab_Dive")
                {
                    float hpPct = (caster.health != null && caster.health.summaryHealth != null) ? caster.health.summaryHealth.SummaryHealthPercent : 1.0f;
                    if (hpPct <= 0.50f)
                    {
                        cp.cramorantCharge = 2;
                        SetDynamicFormSilent(caster, cp, "cramorant_gorging", "一口导弹·衔住皮卡丘!", new Color(1.00f, 0.94f, 0.56f));
                    }
                    else
                    {
                        cp.cramorantCharge = 1;
                        SetDynamicFormSilent(caster, cp, "cramorant_gulping", "一口导弹·衔住刺梭鱼!", new Color(0.74f, 0.92f, 1.00f));
                    }
                }
            }
        }

        // 在受击前触发：冰砌鹅结冻头免疫首击物理攻击、古月鸟一口导弹反吐
        public static bool TryHandlePreDamageFormEffect(Pawn pawn, CompPokemon cp, ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = false;
            if (pawn == null || cp == null || pawn.Dead || dinfo.Amount <= 0.5f) return false;
            string spk = cp.Props != null ? (cp.Props.speciesKey ?? "") : "";
            int now = Find.TickManager.TicksGame;

            // 冰砌鹅·结冻头：抵挡物理伤害一次并进入解冻头提速（遵循破格穿透；招式路径直接读取真实物理/特殊标记）
            if (spk == "eiscue" && cp.GetEffectiveAbilityName(pawn) == "结冻头"
                && now >= cp.iceFaceBrokenUntilTick && dinfo.Instigator != pawn)
            {
                Pawn instP = dinfo.Instigator as Pawn;
                string atkAbIce = PokemonTraitRuntime.InPokemonMoveDamage
                    ? PokemonTraitRuntime.CurrentMoveAttackerAb
                    : (instP != null && instP.TryGetComp<CompPokemon>() != null
                        ? PokemonTraitRuntime.NormalizeAbilityName(instP.TryGetComp<CompPokemon>().GetEffectiveAbilityName(instP))
                        : "");
                if (!PokemonTraitRuntime.IsMoldBreaker(atkAbIce))
                {
                    bool isPhysicalHit = PokemonTraitRuntime.InPokemonMoveDamage
                        ? PokemonTraitRuntime.CurrentMoveIsPhysical
                        : (dinfo.Def == DamageDefOf.Blunt || dinfo.Def == DamageDefOf.Cut
                            || dinfo.Def == DamageDefOf.Stab || dinfo.Def == DamageDefOf.Scratch
                            || dinfo.Def == DamageDefOf.Bite || dinfo.Def == DamageDefOf.Crush);
                    if (isPhysicalHit)
                    {
                        cp.iceFaceBrokenUntilTick = now + 12000;
                        absorbed = true;
                        SetDynamicFormSilent(pawn, cp, "eiscue_noice", "结冻头碎裂·免疫物理打击!", new Color(0.78f, 0.96f, 1.0f));
                        if (PokemonDefOf.PKC_SpeedUp != null && pawn.health != null && pawn.health.hediffSet != null
                            && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpeedUp) == null)
                        {
                            pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpeedUp, pawn, null), null, null, null);
                        }
                        return true;
                    }
                }
            }

            // 古月鸟·一口导弹：蓄能状态下受击立刻反吐反伤并附带减防或麻痹
            if (spk == "cramorant" && cp.cramorantCharge > 0 && dinfo.Instigator is Pawn)
            {
                Pawn attacker = dinfo.Instigator as Pawn;
                int mode = cp.cramorantCharge;
                cp.cramorantCharge = 0;
                SetDynamicFormSilent(pawn, cp, "", mode == 2 ? "反吐皮卡丘·电击麻痹!" : "反吐刺梭鱼·击破防御!", new Color(1.00f, 0.88f, 0.45f));
                if (attacker != null && !attacker.Dead && attacker != pawn)
                {
                    DamageInfo spitDmg = new DamageInfo(mode == 2 ? DamageDefOf.ElectricalBurn : DamageDefOf.Blunt,
                        18f, 0.35f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, attacker, false, false, QualityCategory.Normal, false, false);
                    bool prevInMove = PokemonTraitRuntime.InPokemonMoveDamage;
                    bool prevIsPhys = PokemonTraitRuntime.CurrentMoveIsPhysical;
                    string prevAtkAb = PokemonTraitRuntime.CurrentMoveAttackerAb;
                    PokemonTraitRuntime.InPokemonMoveDamage = false;
                    PokemonTraitRuntime.CurrentMoveIsPhysical = false;
                    PokemonTraitRuntime.CurrentMoveAttackerAb = "";
                    try
                    {
                        attacker.TakeDamage(spitDmg);
                    }
                    finally
                    {
                        PokemonTraitRuntime.InPokemonMoveDamage = prevInMove;
                        PokemonTraitRuntime.CurrentMoveIsPhysical = prevIsPhys;
                        PokemonTraitRuntime.CurrentMoveAttackerAb = prevAtkAb;
                    }
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, mode == 2 ? "PKC_Paralysis" : "PKC_DefDown", pawn);
                }
            }

            return false;
        }
    }

    // ==================== 新增道具 CompUseEffect（全部继承 CompProperties_UseEffect） ====================
    public class CompProperties_UseEffectFusionRelic : CompProperties_UseEffect
    {
        public string fusionGroup = "";

        public CompProperties_UseEffectFusionRelic()
        {
            this.compClass = typeof(CompUseEffect_FusionRelic);
        }
    }

    public class CompUseEffect_FusionRelic : CompUseEffect
    {
        public CompProperties_UseEffectFusionRelic Props
        {
            get { return (CompProperties_UseEffectFusionRelic)this.props; }
        }

        private Map ResolveMap(Pawn usedBy)
        {
            if (usedBy != null && usedBy.Map != null) return usedBy.Map;
            if (this.parent != null && this.parent.Map != null) return this.parent.Map;
            return Find.CurrentMap;
        }

        private string RelicLabel
        {
            get
            {
                if (this.parent != null && this.parent.def != null && !string.IsNullOrEmpty(this.parent.def.label))
                {
                    return this.parent.def.label;
                }
                return "合体道具";
            }
        }

        private string TargetLabel
        {
            get
            {
                string g = this.Props != null ? (this.Props.fusionGroup ?? "") : "";
                if (g == "necrozma") return "奈克洛兹玛";
                if (g == "calyrex") return "蕾冠王";
                return "酋雷姆";
            }
        }

        private void OpenFusionMenu(Pawn usedBy)
        {
            Map map = this.ResolveMap(usedBy);
            if (map == null)
            {
                PKC_UI.Message(this.RelicLabel + "需要在殖民地地图上使用。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            PokemonFusionAndFormsHelper.OpenFusionMenu(map, this.Props.fusionGroup);
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            this.OpenFusionMenu(usedBy);
        }

        // 直接入口：不依赖 UseItem 工作、寻路或物品预定，选中物品即可打开合体菜单。
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned)
            {
                yield break;
            }
            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display(this.RelicLabel + "：合体 / 分离");
            cmd.defaultDesc = PKC_L10n.Display("直接打开" + this.TargetLabel + "合体/分离菜单，不需要小人走到物品旁。");
            cmd.icon = this.parent.def.uiIcon;
            cmd.action = delegate { this.OpenFusionMenu(null); };
            yield return cmd;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption o in base.CompFloatMenuOptions(selPawn))
            {
                yield return o;
            }
            yield return new FloatMenuOption(
                this.RelicLabel + "：打开合体 / 分离菜单",
                delegate { this.OpenFusionMenu(selPawn); });
        }
    }

    public class CompProperties_UseEffectFormRelic : CompProperties_UseEffect
    {
        public string relicKind = "";

        public CompProperties_UseEffectFormRelic()
        {
            this.compClass = typeof(CompUseEffect_FormRelic);
        }
    }

    public class CompUseEffect_FormRelic : CompUseEffect
    {
        public CompProperties_UseEffectFormRelic Props
        {
            get { return (CompProperties_UseEffectFormRelic)this.props; }
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : Find.CurrentMap;
            if (map == null) return;
            string kind = this.Props.relicKind ?? "";
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);

            // 花蜜直接作用于花舞鸟
            if (kind == "nectar_red" || kind == "nectar_yellow" || kind == "nectar_pink" || kind == "nectar_purple")
            {
                string targetForm = kind == "nectar_yellow" ? "oricorio_pompom"
                    : (kind == "nectar_pink" ? "oricorio_pau"
                    : (kind == "nectar_purple" ? "oricorio_sensu" : "oricorio_baile"));
                List<Pawn> birds = new List<Pawn>();
                for (int i = 0; i < allies.Count; i++)
                {
                    Pawn p = allies[i];
                    if (p == null || p.Dead) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null && cp.Props != null && cp.Props.speciesKey == "oricorio") birds.Add(p);
                }
                if (birds.Count == 1)
                {
                    PokemonSpecialFormHelper.ApplyFormChange(birds[0], birds[0].TryGetComp<CompPokemon>(), targetForm);
                    return;
                }
                if (birds.Count > 1)
                {
                    List<FloatMenuOption> bOpts = new List<FloatMenuOption>();
                    for (int i = 0; i < birds.Count; i++)
                    {
                        Pawn b = birds[i];
                        bOpts.Add(new FloatMenuOption(string.Format("为 {0} 切换风格", b.LabelShortCap), delegate
                        {
                            PokemonSpecialFormHelper.ApplyFormChange(b, b.TryGetComp<CompPokemon>(), targetForm);
                        }));
                    }
                    Find.WindowStack.Add(PKC_UI.FloatMenu(bOpts));
                    return;
                }
                if (kind != "nectar_red")
                {
                    PKC_UI.Message("当前地图没有已释放的己方【花舞鸟】。", MessageTypeDefOf.RejectInput, false);
                }
                return;
            }

            // 现形镜 / 创世石板矩阵 / 记忆存储中枢 / 造型剪刀 / 换装皮卡丘礼箱
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null || cp.Props == null) continue;
                string spk = cp.Props.speciesKey ?? "";

                bool match = false;
                if (kind == "reveal_glass") match = (spk == "tornadus" || spk == "thundurus" || spk == "landorus" || spk == "enamorus");
                else if (kind == "arceus_plate") match = (spk == "arceus");
                else if (kind == "silvally_memory") match = (spk == "silvally");
                else if (kind == "furfrou_trim") match = (spk == "furfrou");
                else if (kind == "cosplay_pikachu") match = (spk == "pikachu");
                if (!match) continue;

                Pawn captured = p;
                CompPokemon capturedComp = cp;
                string curLbl = PokemonSpecialFormHelper.GetFormLabel(cp.activeSpecialForm);
                opts.Add(new FloatMenuOption(string.Format("{0}（当前：{1}）", p.LabelShortCap, curLbl), delegate
                {
                    string[] fids = PokemonSpecialFormHelper.GetFormIdsForSpecies(capturedComp.Props.speciesKey);
                    List<FloatMenuOption> sub = new List<FloatMenuOption>();
                    for (int fi = 0; fi < fids.Length; fi++)
                    {
                        string fid = fids[fi];
                        sub.Add(new FloatMenuOption("切换至：" + PokemonSpecialFormHelper.GetFormLabel(fid), delegate
                        {
                            PokemonSpecialFormHelper.ApplyFormChange(captured, capturedComp, fid);
                        }));
                    }
                    if (sub.Count > 0) Find.WindowStack.Add(PKC_UI.FloatMenu(sub));
                }));
            }

            if (opts.Count == 0)
            {
                PKC_UI.Message("当前地图未找到可响应此宝物的己方对应宝可梦。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }
    }
}
