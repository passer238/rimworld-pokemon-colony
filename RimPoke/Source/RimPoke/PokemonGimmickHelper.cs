using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class MegaFormInfo
    {
        public string formId;
        public string label;
        public string type1;
        public string type2;
        public string megaAbility;
        public float atkMult;
        public float spAMult;
        public float defMult;
        public string weatherTrigger;
        public Color tintColor;

        public MegaFormInfo(
            string formId,
            string label,
            string type1,
            string type2,
            string megaAbility,
            float atkMult,
            float spAMult,
            float defMult,
            string weatherTrigger,
            Color tintColor)
        {
            this.formId = formId;
            this.label = label;
            this.type1 = type1;
            this.type2 = type2;
            this.megaAbility = megaAbility;
            this.atkMult = atkMult;
            this.spAMult = spAMult;
            this.defMult = defMult;
            this.weatherTrigger = weatherTrigger;
            this.tintColor = tintColor;
        }
    }

    public class GMaxSignatureInfo
    {
        public string speciesKey;
        public string maxMoveName;
        public string triggerType;
        public string effectKind;
        public Color color;

        public GMaxSignatureInfo(string speciesKey, string maxMoveName, string triggerType, string effectKind, Color color)
        {
            this.speciesKey = speciesKey;
            this.maxMoveName = maxMoveName;
            this.triggerType = triggerType;
            this.effectKind = effectKind;
            this.color = color;
        }
    }

    public class ZMoveSpecInfo
    {
        public string moveName;
        public string moveType;
        public string moveCategory;
        public float basePower;
        public float radius;
        public string specialTag;
        public Color color;

        public ZMoveSpecInfo(string moveName, string moveType, string moveCategory, float basePower, float radius, string specialTag, Color color)
        {
            this.moveName = moveName;
            this.moveType = moveType;
            this.moveCategory = moveCategory;
            this.basePower = basePower;
            this.radius = radius;
            this.specialTag = specialTag;
            this.color = color;
        }
    }

    public static class PokemonGimmickHelper
    {
        private static readonly Dictionary<string, List<MegaFormInfo>> MegaRegistry = new Dictionary<string, List<MegaFormInfo>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, GMaxSignatureInfo> GMaxRegistry = new Dictionary<string, GMaxSignatureInfo>(StringComparer.Ordinal);
        private static readonly Dictionary<string, ZMoveSpecInfo> ExclusiveZRegistry = new Dictionary<string, ZMoveSpecInfo>(StringComparer.Ordinal);
        private static readonly Dictionary<string, ZMoveSpecInfo> TypeZRegistry = new Dictionary<string, ZMoveSpecInfo>(StringComparer.Ordinal);

        static PokemonGimmickHelper()
        {
            InitMegaDatabase();
            InitGMaxDatabase();
            InitZMoveDatabase();
        }

        private static void AddMega(string speciesKey, MegaFormInfo info)
        {
            List<MegaFormInfo> list;
            if (!MegaRegistry.TryGetValue(speciesKey, out list))
            {
                list = new List<MegaFormInfo>();
                MegaRegistry[speciesKey] = list;
            }
            list.Add(info);
        }

        private static void InitMegaDatabase()
        {
            Color violet = new Color(0.92f, 0.72f, 1.00f, 1.0f);
            Color flameBlue = new Color(0.45f, 0.78f, 1.00f, 1.0f);
            Color emberGold = new Color(1.00f, 0.68f, 0.35f, 1.0f);
            Color emerald = new Color(0.55f, 0.98f, 0.70f, 1.0f);
            Color ocean = new Color(0.45f, 0.82f, 1.00f, 1.0f);
            Color frost = new Color(0.68f, 0.96f, 1.00f, 1.0f);
            Color steel = new Color(0.84f, 0.90f, 0.98f, 1.0f);

            AddMega("venusaur", new MegaFormInfo("venusaur_m", "Mega妙蛙花", "草", "毒", "厚脂肪", 1.12f, 1.22f, 1.28f, "", emerald));
            AddMega("charizard", new MegaFormInfo("charizard_x", "Mega喷火龙 X（火/龙）", "火", "龙", "硬爪", 1.38f, 1.18f, 1.18f, "", flameBlue));
            AddMega("charizard", new MegaFormInfo("charizard_y", "Mega喷火龙 Y（日照特攻）", "火", "飞行", "日照", 1.10f, 1.42f, 1.12f, "Clear", emberGold));
            AddMega("blastoise", new MegaFormInfo("blastoise_m", "Mega水箭龟", "水", "", "超级发射器", 1.12f, 1.34f, 1.22f, "", ocean));
            AddMega("beedrill", new MegaFormInfo("beedrill_m", "Mega大针蜂", "虫", "毒", "适应力", 1.42f, 1.00f, 1.00f, "", emberGold));
            AddMega("pidgeot", new MegaFormInfo("pidgeot_m", "Mega大比鸟", "一般", "飞行", "无防守", 1.05f, 1.36f, 1.08f, "", violet));
            AddMega("alakazam", new MegaFormInfo("alakazam_m", "Mega胡地", "超能力", "", "复制", 1.00f, 1.36f, 1.10f, "", violet));
            AddMega("slowbro", new MegaFormInfo("slowbro_m", "Mega呆壳兽", "水", "超能力", "硬壳盔甲", 1.05f, 1.28f, 1.42f, "", violet));
            AddMega("gengar", new MegaFormInfo("gengar_m", "Mega耿鬼", "幽灵", "毒", "踩影", 1.05f, 1.36f, 1.15f, "", violet));
            AddMega("kangaskhan", new MegaFormInfo("kangaskhan_m", "Mega袋兽", "一般", "", "亲子爱", 1.26f, 1.10f, 1.18f, "", emberGold));
            AddMega("pinsir", new MegaFormInfo("pinsir_m", "Mega凯罗斯", "虫", "飞行", "飞行皮肤", 1.34f, 1.05f, 1.18f, "", emberGold));
            AddMega("gyarados", new MegaFormInfo("gyarados_m", "Mega暴鲤龙", "水", "恶", "破格", 1.32f, 1.05f, 1.22f, "", ocean));
            AddMega("aerodactyl", new MegaFormInfo("aerodactyl_m", "Mega化石翼龙", "岩石", "飞行", "硬爪", 1.32f, 1.08f, 1.18f, "", steel));
            AddMega("mewtwo", new MegaFormInfo("mewtwo_x", "Mega超梦 X（物攻斗神）", "超能力", "格斗", "不屈之心", 1.45f, 1.15f, 1.15f, "", flameBlue));
            AddMega("mewtwo", new MegaFormInfo("mewtwo_y", "Mega超梦 Y（特攻极巅）", "超能力", "", "不眠", 1.12f, 1.42f, 1.12f, "", violet));

            AddMega("ampharos", new MegaFormInfo("ampharos_m", "Mega电龙", "电", "龙", "破格", 1.10f, 1.36f, 1.22f, "", emberGold));
            AddMega("steelix", new MegaFormInfo("steelix_m", "Mega大钢蛇", "钢", "地面", "沙之力", 1.28f, 1.05f, 1.38f, "", steel));
            AddMega("scizor", new MegaFormInfo("scizor_m", "Mega巨钳螳螂", "虫", "钢", "技术高手", 1.32f, 1.05f, 1.30f, "", emberGold));
            AddMega("heracross", new MegaFormInfo("heracross_m", "Mega赫拉克罗斯", "虫", "格斗", "连续攻击", 1.40f, 1.00f, 1.22f, "", violet));
            AddMega("houndoom", new MegaFormInfo("houndoom_m", "Mega黑鲁加", "恶", "火", "太阳之力", 1.10f, 1.32f, 1.15f, "", emberGold));
            AddMega("tyranitar", new MegaFormInfo("tyranitar_m", "Mega班基拉斯", "岩石", "恶", "扬沙", 1.30f, 1.10f, 1.30f, "Fog", emerald));

            AddMega("sceptile", new MegaFormInfo("sceptile_m", "Mega蜥蜴王", "草", "龙", "避雷针", 1.18f, 1.32f, 1.12f, "", emerald));
            AddMega("blaziken", new MegaFormInfo("blaziken_m", "Mega火焰鸡", "火", "格斗", "加速", 1.36f, 1.22f, 1.10f, "", emberGold));
            AddMega("swampert", new MegaFormInfo("swampert_m", "Mega巨沼怪", "水", "地面", "悠游自如", 1.34f, 1.10f, 1.24f, "", ocean));
            AddMega("gardevoir", new MegaFormInfo("gardevoir_m", "Mega沙奈朵", "超能力", "妖精", "妖精皮肤", 1.05f, 1.36f, 1.14f, "", violet));
            AddMega("sableye", new MegaFormInfo("sableye_m", "Mega勾魂眼", "恶", "幽灵", "魔法镜", 1.10f, 1.18f, 1.42f, "", violet));
            AddMega("mawile", new MegaFormInfo("mawile_m", "Mega大嘴娃", "钢", "妖精", "大力士", 1.25f, 1.05f, 1.30f, "", violet));
            AddMega("aggron", new MegaFormInfo("aggron_m", "Mega波士可多拉", "钢", "", "过滤", 1.28f, 1.00f, 1.42f, "", steel));
            AddMega("medicham", new MegaFormInfo("medicham_m", "Mega恰雷姆", "格斗", "超能力", "瑜伽之力", 1.36f, 1.15f, 1.12f, "", violet));
            AddMega("manectric", new MegaFormInfo("manectric_m", "Mega雷电兽", "电", "", "威吓", 1.05f, 1.32f, 1.16f, "", emberGold));
            AddMega("sharpedo", new MegaFormInfo("sharpedo_m", "Mega巨牙鲨", "水", "恶", "强壮之颚", 1.34f, 1.12f, 1.18f, "", ocean));
            AddMega("camerupt", new MegaFormInfo("camerupt_m", "Mega喷火驼", "火", "地面", "强行", 1.18f, 1.34f, 1.26f, "", emberGold));
            AddMega("altaria", new MegaFormInfo("altaria_m", "Mega七夕青鸟", "龙", "妖精", "妖精皮肤", 1.24f, 1.26f, 1.22f, "", violet));
            AddMega("banette", new MegaFormInfo("banette_m", "Mega诅咒娃娃", "幽灵", "", "恶作剧之心", 1.38f, 1.15f, 1.12f, "", violet));
            AddMega("absol", new MegaFormInfo("absol_m", "Mega阿勃梭鲁", "恶", "", "魔法镜", 1.32f, 1.24f, 1.08f, "", steel));
            AddMega("glalie", new MegaFormInfo("glalie_m", "Mega冰鬼护", "冰", "", "冰冻皮肤", 1.30f, 1.30f, 1.10f, "", frost));
            AddMega("salamence", new MegaFormInfo("salamence_m", "Mega暴飞龙", "龙", "飞行", "飞行皮肤", 1.30f, 1.18f, 1.28f, "", ocean));
            AddMega("metagross", new MegaFormInfo("metagross_m", "Mega巨金怪", "钢", "超能力", "硬爪", 1.28f, 1.15f, 1.28f, "", steel));
            AddMega("latias", new MegaFormInfo("latias_m", "Mega拉帝亚斯", "龙", "超能力", "飘浮", 1.12f, 1.28f, 1.28f, "", violet));
            AddMega("latios", new MegaFormInfo("latios_m", "Mega拉帝欧斯", "龙", "超能力", "飘浮", 1.24f, 1.34f, 1.18f, "", ocean));
            AddMega("rayquaza", new MegaFormInfo("rayquaza_m", "Mega烈空坐", "龙", "飞行", "德尔塔气流", 1.36f, 1.36f, 1.18f, "Clear", emerald));

            AddMega("lopunny", new MegaFormInfo("lopunny_m", "Mega长耳兔", "一般", "格斗", "胆量", 1.38f, 1.05f, 1.16f, "", emberGold));
            AddMega("garchomp", new MegaFormInfo("garchomp_m", "Mega烈咬陆鲨", "龙", "地面", "沙之力", 1.36f, 1.22f, 1.22f, "", ocean));
            AddMega("lucario", new MegaFormInfo("lucario_m", "Mega路卡利欧", "格斗", "钢", "适应力", 1.34f, 1.32f, 1.14f, "", flameBlue));
            AddMega("abomasnow", new MegaFormInfo("abomasnow_m", "Mega暴雪王", "草", "冰", "降雪", 1.28f, 1.28f, 1.24f, "SnowGentle", frost));
            AddMega("gallade", new MegaFormInfo("gallade_m", "Mega艾路雷朵", "超能力", "格斗", "锋锐", 1.36f, 1.05f, 1.22f, "", ocean));
            AddMega("audino", new MegaFormInfo("audino_m", "Mega差不多娃娃", "一般", "妖精", "再生力", 1.05f, 1.20f, 1.38f, "", violet));
            AddMega("diancie", new MegaFormInfo("diancie_m", "Mega蒂安希", "岩石", "妖精", "魔法镜", 1.34f, 1.34f, 1.16f, "", violet));
            AddMega("dragonite", new MegaFormInfo("dragonite_m", "Mega快龙（护岛觉醒）", "龙", "飞行", "龙皮肤", 1.32f, 1.22f, 1.24f, "", emberGold));

            // 《宝可梦传说 Z-A》新增 30 种 Mega 形态（总计 79 种全满）
            AddMega("raichu", new MegaFormInfo("raichu_x", "Mega雷丘 X（雷拳突击）", "电", "格斗", "电气皮肤", 1.40f, 1.12f, 1.15f, "", emberGold));
            AddMega("raichu", new MegaFormInfo("raichu_y", "Mega雷丘 Y（磁暴领主）", "电", "超能力", "冲浪之尾", 1.08f, 1.42f, 1.14f, "", flameBlue));
            AddMega("clefable", new MegaFormInfo("clefable_m", "Mega皮可西", "妖精", "飞行", "妖精皮肤", 1.05f, 1.34f, 1.30f, "", violet));
            AddMega("victreebel", new MegaFormInfo("victreebel_m", "Mega大食花", "草", "毒", "超级日光", 1.36f, 1.30f, 1.12f, "Clear", emerald));
            AddMega("starmie", new MegaFormInfo("starmie_m", "Mega宝石海星", "水", "超能力", "脑核之力", 1.08f, 1.40f, 1.18f, "", ocean));
            AddMega("meganium", new MegaFormInfo("meganium_m", "Mega大竺葵", "草", "妖精", "超级日光", 1.12f, 1.30f, 1.34f, "", emerald));
            AddMega("feraligatr", new MegaFormInfo("feraligatr_m", "Mega大力鳄", "水", "龙", "强壮之颚", 1.40f, 1.08f, 1.24f, "", ocean));
            AddMega("skarmory", new MegaFormInfo("skarmory_m", "Mega盔甲鸟", "钢", "飞行", "硬爪", 1.32f, 1.05f, 1.38f, "", steel));
            AddMega("froslass", new MegaFormInfo("froslass_m", "Mega雪妖女", "冰", "幽灵", "冰冻皮肤", 1.12f, 1.38f, 1.16f, "SnowGentle", frost));
            AddMega("emboar", new MegaFormInfo("emboar_m", "Mega炎武王", "火", "格斗", "火焰鬃毛", 1.42f, 1.18f, 1.18f, "", emberGold));
            AddMega("scolipede", new MegaFormInfo("scolipede_m", "Mega蜈蚣王", "虫", "毒", "加速", 1.38f, 1.05f, 1.22f, "", violet));
            AddMega("excadrill", new MegaFormInfo("excadrill_m", "Mega龙头地鼠", "地面", "钢", "贯穿钻", 1.42f, 1.05f, 1.22f, "Fog", steel));
            AddMega("eelektross", new MegaFormInfo("eelektross_m", "Mega麻麻鳗鱼王", "电", "", "鳗鳗高升", 1.30f, 1.34f, 1.18f, "", flameBlue));
            AddMega("scrafty", new MegaFormInfo("scrafty_m", "Mega头巾混混", "恶", "格斗", "波导防护", 1.34f, 1.05f, 1.34f, "", emberGold));
            AddMega("chandelure", new MegaFormInfo("chandelure_m", "Mega水晶灯火灵", "幽灵", "火", "辣椒喷发", 1.05f, 1.46f, 1.16f, "", violet));
            AddMega("chesnaught", new MegaFormInfo("chesnaught_m", "Mega布里卡隆", "草", "格斗", "波导防护", 1.34f, 1.08f, 1.40f, "", emerald));
            AddMega("delphox", new MegaFormInfo("delphox_m", "Mega妖火红狐", "火", "超能力", "超级日光", 1.05f, 1.42f, 1.20f, "", emberGold));
            AddMega("greninja", new MegaFormInfo("greninja_m", "Mega甲贺忍蛙", "水", "恶", "牵绊变身", 1.34f, 1.38f, 1.12f, "", ocean));
            AddMega("pyroar", new MegaFormInfo("pyroar_m", "Mega火炎狮", "火", "一般", "火焰鬃毛", 1.14f, 1.40f, 1.18f, "", emberGold));
            AddMega("malamar", new MegaFormInfo("malamar_m", "Mega乌贼王", "恶", "超能力", "唱反调", 1.34f, 1.28f, 1.22f, "", violet));
            AddMega("barbaracle", new MegaFormInfo("barbaracle_m", "Mega龟足巨铠", "岩石", "水", "硬爪", 1.38f, 1.08f, 1.32f, "", ocean));
            AddMega("dragalge", new MegaFormInfo("dragalge_m", "Mega毒藻龙", "毒", "龙", "适应力", 1.10f, 1.38f, 1.30f, "", violet));
            AddMega("hawlucha", new MegaFormInfo("hawlucha_m", "Mega摔角鹰人", "格斗", "飞行", "波导防护", 1.38f, 1.10f, 1.18f, "", emberGold));
            AddMega("floette", new MegaFormInfo("floette_m", "Mega花叶蒂（永恒之花）", "妖精", "", "妖精皮肤", 1.08f, 1.44f, 1.26f, "", violet));
            AddMega("zygarde", new MegaFormInfo("zygarde_m", "Mega基格尔德", "龙", "地面", "群聚变形", 1.38f, 1.34f, 1.36f, "", emerald));
            AddMega("crabominable", new MegaFormInfo("crabominable_m", "Mega好胜毛蟹", "格斗", "冰", "铁拳", 1.42f, 1.08f, 1.26f, "SnowGentle", frost));
            AddMega("golisopod", new MegaFormInfo("golisopod_m", "Mega具甲武者", "虫", "水", "硬壳盔甲", 1.38f, 1.08f, 1.38f, "", ocean));
            AddMega("drampa", new MegaFormInfo("drampa_m", "Mega老翁龙", "一般", "龙", "龙皮肤", 1.12f, 1.42f, 1.24f, "", steel));
            AddMega("magearna", new MegaFormInfo("magearna_m", "Mega玛机雅娜", "钢", "妖精", "魂心", 1.16f, 1.42f, 1.32f, "", steel));
            AddMega("falinks", new MegaFormInfo("falinks_m", "Mega列阵兵", "格斗", "钢", "波导防护", 1.38f, 1.12f, 1.32f, "", emberGold));
        }

        private static void InitGMaxDatabase()
        {
            GMaxSignatureInfo[] arr = new GMaxSignatureInfo[]
            {
                new GMaxSignatureInfo("venusaur", "超极巨灰飞鞭灭", "草", "vine_lash", new Color(0.45f, 0.96f, 0.50f)),
                new GMaxSignatureInfo("charizard", "超极巨地狱灭焰", "火", "wildfire", new Color(1.00f, 0.45f, 0.25f)),
                new GMaxSignatureInfo("blastoise", "超极巨水炮轰灭", "水", "cannonade", new Color(0.35f, 0.78f, 1.00f)),
                new GMaxSignatureInfo("butterfree", "超极巨蝶影蛊惑", "虫", "befuddle", new Color(0.72f, 0.95f, 0.45f)),
                new GMaxSignatureInfo("pikachu", "超极巨万雷轰顶", "电", "voltcrash", new Color(1.00f, 0.92f, 0.30f)),
                new GMaxSignatureInfo("meowth", "超极巨特大金币", "一般", "goldrush", new Color(1.00f, 0.88f, 0.38f)),
                new GMaxSignatureInfo("machamp", "超极巨会心一击", "格斗", "chistrike", new Color(0.98f, 0.50f, 0.35f)),
                new GMaxSignatureInfo("gengar", "超极巨幻影幽冥", "幽灵", "terror", new Color(0.68f, 0.45f, 0.96f)),
                new GMaxSignatureInfo("kingler", "超极巨激浪碎涛", "水", "foam_down", new Color(0.42f, 0.82f, 1.00f)),
                new GMaxSignatureInfo("lapras", "超极巨极光旋律", "冰", "resonance_veil", new Color(0.58f, 0.96f, 1.00f)),
                new GMaxSignatureInfo("eevee", "超极巨热情拥抱", "一般", "cuddle_heal", new Color(1.00f, 0.82f, 0.60f)),
                new GMaxSignatureInfo("snorlax", "超极巨资源再生", "一般", "replenish", new Color(0.75f, 0.95f, 0.72f)),
                new GMaxSignatureInfo("garbodor", "超极巨臭气熏天", "毒", "malodor", new Color(0.78f, 0.45f, 0.95f)),
                new GMaxSignatureInfo("melmetal", "超极巨液金穿击", "钢", "meltdown", new Color(0.78f, 0.86f, 0.95f)),
                new GMaxSignatureInfo("rillaboom", "超极巨狂擂乱打", "草", "vine_lash", new Color(0.45f, 0.96f, 0.48f)),
                new GMaxSignatureInfo("cinderace", "超极巨破阵火球", "火", "wildfire", new Color(1.00f, 0.48f, 0.25f)),
                new GMaxSignatureInfo("inteleon", "超极巨狙击神射", "水", "cannonade", new Color(0.38f, 0.80f, 1.00f)),
                new GMaxSignatureInfo("corviknight", "超极巨旋风袭卷", "飞行", "windrage_clear", new Color(0.72f, 0.86f, 1.00f)),
                new GMaxSignatureInfo("orbeetle", "超极巨天道酬勤", "超能力", "gravitas", new Color(0.95f, 0.50f, 0.85f)),
                new GMaxSignatureInfo("drednaw", "超极巨岩阵以待", "水", "stonesurge", new Color(0.55f, 0.82f, 0.95f)),
                new GMaxSignatureInfo("flapple", "超极巨酸液熔流", "草", "tartness", new Color(0.55f, 0.95f, 0.45f)),
                new GMaxSignatureInfo("appletun", "超极巨琼浆玉液", "草", "sweetness", new Color(0.60f, 0.98f, 0.68f)),
                new GMaxSignatureInfo("sandaconda", "超极巨沙尘漫天", "地面", "sandblast", new Color(0.92f, 0.76f, 0.45f)),
                new GMaxSignatureInfo("toxtricity", "超极巨异毒电音", "电", "stunshock", new Color(0.90f, 0.75f, 1.00f)),
                new GMaxSignatureInfo("centiskorch", "超极巨百火焚身", "火", "wildfire", new Color(1.00f, 0.45f, 0.25f)),
                new GMaxSignatureInfo("hatterene", "超极巨天谴雷诛", "妖精", "smite_mist", new Color(1.00f, 0.65f, 0.92f)),
                new GMaxSignatureInfo("grimmsnarl", "超极巨睡魔降临", "恶", "snooze", new Color(0.62f, 0.48f, 0.82f)),
                new GMaxSignatureInfo("alcremie", "超极巨幸福圆满", "妖精", "finale_heal", new Color(1.00f, 0.75f, 0.88f)),
                new GMaxSignatureInfo("duraludon", "超极巨劣化衰变", "龙", "depletion", new Color(0.58f, 0.72f, 1.00f)),
                new GMaxSignatureInfo("urshifu", "超极巨夺命一击", "格斗", "oneblow", new Color(0.96f, 0.42f, 0.35f))
            };
            for (int i = 0; i < arr.Length; i++)
            {
                GMaxRegistry[arr[i].speciesKey] = arr[i];
            }
        }

        private static void InitZMoveDatabase()
        {
            ExclusiveZRegistry["pikachu"] = new ZMoveSpecInfo("千万伏特", "电", "Special", 46f, 4.5f, "paralyze_high", new Color(1.00f, 0.92f, 0.25f));
            ExclusiveZRegistry["raichu"] = new ZMoveSpecInfo("驾雷驭电戏冲浪", "电", "Special", 44f, 4.2f, "paralyze", new Color(0.98f, 0.88f, 0.32f));
            ExclusiveZRegistry["eevee"] = new ZMoveSpecInfo("九彩升华齐聚顶", "一般", "Status", 0f, 6.0f, "extreme_evoboost", new Color(1.00f, 0.85f, 0.98f));
            ExclusiveZRegistry["snorlax"] = new ZMoveSpecInfo("认真起来大爆击", "一般", "Physical", 48f, 4.0f, "self_heal", new Color(0.96f, 0.78f, 0.45f));
            ExclusiveZRegistry["mew"] = new ZMoveSpecInfo("起源超新星大爆炸", "超能力", "Special", 46f, 5.2f, "psychic_terrain", new Color(1.00f, 0.62f, 0.92f));
            ExclusiveZRegistry["mimikyu"] = new ZMoveSpecInfo("亲密无间大乱揍", "妖精", "Physical", 45f, 3.8f, "intimidate", new Color(0.98f, 0.68f, 0.95f));
            ExclusiveZRegistry["kommo-o"] = new ZMoveSpecInfo("炽魂热舞烈音爆", "龙", "Special", 42f, 5.0f, "omni_boost", new Color(0.58f, 0.68f, 1.00f));
            ExclusiveZRegistry["decidueye"] = new ZMoveSpecInfo("遮天蔽日暗影箭", "幽灵", "Physical", 44f, 4.0f, "def_down", new Color(0.65f, 0.52f, 0.96f));
            ExclusiveZRegistry["incineroar"] = new ZMoveSpecInfo("极恶飞跃粉碎击", "恶", "Physical", 45f, 4.0f, "burn", new Color(0.98f, 0.45f, 0.32f));
            ExclusiveZRegistry["primarina"] = new ZMoveSpecInfo("海神庄严交响乐", "水", "Special", 45f, 4.8f, "team_heal", new Color(0.42f, 0.86f, 1.00f));
            ExclusiveZRegistry["solgaleo"] = new ZMoveSpecInfo("日光回旋下苍穹", "钢", "Physical", 48f, 4.5f, "sun_boost", new Color(1.00f, 0.86f, 0.42f));
            ExclusiveZRegistry["lunala"] = new ZMoveSpecInfo("月华飞溅落七星", "幽灵", "Special", 48f, 4.5f, "moon_boost", new Color(0.72f, 0.55f, 1.00f));
            ExclusiveZRegistry["marshadow"] = new ZMoveSpecInfo("七星夺魂腿", "格斗", "Physical", 47f, 3.8f, "atk_up", new Color(0.88f, 0.45f, 0.65f));
            // 补全 4 种缺失官方专属 Z 招式（全 17 专属 + 18 属性 = 35/35 全满）
            ExclusiveZRegistry["pichu"] = new ZMoveSpecInfo("皮卡皮卡必杀击", "电", "Physical", 46f, 4.2f, "paralyze_high", new Color(1.00f, 0.94f, 0.25f));
            ExclusiveZRegistry["tapu-koko"] = new ZMoveSpecInfo("巨人卫士・阿罗拉", "妖精", "Special", 48f, 5.0f, "omni_boost", new Color(1.00f, 0.78f, 0.25f));
            ExclusiveZRegistry["tapu-lele"] = new ZMoveSpecInfo("巨人卫士・阿罗拉", "妖精", "Special", 48f, 5.0f, "psychic_terrain", new Color(1.00f, 0.65f, 0.88f));
            ExclusiveZRegistry["tapu-bulu"] = new ZMoveSpecInfo("巨人卫士・阿罗拉", "妖精", "Physical", 48f, 5.0f, "team_heal", new Color(0.55f, 0.94f, 0.45f));
            ExclusiveZRegistry["tapu-fini"] = new ZMoveSpecInfo("巨人卫士・阿罗拉", "妖精", "Special", 48f, 5.0f, "team_heal", new Color(0.45f, 0.80f, 1.00f));
            ExclusiveZRegistry["necrozma"] = new ZMoveSpecInfo("焚天灭世炽光爆", "超能力", "Special", 52f, 5.5f, "sun_boost", new Color(1.00f, 0.92f, 0.42f));
            ExclusiveZRegistry["lycanroc"] = new ZMoveSpecInfo("狼啸石牙飓风暴", "岩石", "Physical", 46f, 4.4f, "def_down", new Color(0.92f, 0.76f, 0.42f));

            TypeZRegistry["一般"] = new ZMoveSpecInfo("究极无敌大冲撞", "一般", "Physical", 38f, 3.6f, "", new Color(0.92f, 0.92f, 0.92f));
            TypeZRegistry["火"] = new ZMoveSpecInfo("超强极限爆焰弹", "火", "Special", 40f, 4.2f, "burn", new Color(1.00f, 0.45f, 0.25f));
            TypeZRegistry["水"] = new ZMoveSpecInfo("超级水流大漩涡", "水", "Special", 40f, 4.2f, "", new Color(0.35f, 0.78f, 1.00f));
            TypeZRegistry["电"] = new ZMoveSpecInfo("终极伏特狂雷闪", "电", "Special", 40f, 4.2f, "paralyze", new Color(1.00f, 0.92f, 0.28f));
            TypeZRegistry["草"] = new ZMoveSpecInfo("绚烂缤纷花怒放", "草", "Special", 39f, 4.5f, "self_heal", new Color(0.42f, 0.96f, 0.48f));
            TypeZRegistry["冰"] = new ZMoveSpecInfo("激狂大地万里冰", "冰", "Special", 40f, 4.5f, "frost", new Color(0.58f, 0.96f, 1.00f));
            TypeZRegistry["格斗"] = new ZMoveSpecInfo("全力无双激烈拳", "格斗", "Physical", 41f, 3.6f, "atk_up", new Color(0.98f, 0.45f, 0.35f));
            TypeZRegistry["毒"] = new ZMoveSpecInfo("强酸剧毒灭绝劫", "毒", "Special", 39f, 4.2f, "toxic", new Color(0.78f, 0.45f, 0.96f));
            TypeZRegistry["地面"] = new ZMoveSpecInfo("地隆啸天大终结", "地面", "Physical", 41f, 4.4f, "", new Color(0.92f, 0.74f, 0.40f));
            TypeZRegistry["飞行"] = new ZMoveSpecInfo("极速俯冲轰烈撞", "飞行", "Physical", 40f, 3.8f, "speed_up", new Color(0.68f, 0.86f, 1.00f));
            TypeZRegistry["超能力"] = new ZMoveSpecInfo("至高精神破坏波", "超能力", "Special", 40f, 4.2f, "", new Color(1.00f, 0.48f, 0.78f));
            TypeZRegistry["虫"] = new ZMoveSpecInfo("绝对捕食回旋斩", "虫", "Physical", 39f, 4.0f, "", new Color(0.72f, 0.94f, 0.35f));
            TypeZRegistry["岩石"] = new ZMoveSpecInfo("毁天灭地巨岩坠", "岩石", "Physical", 41f, 4.2f, "", new Color(0.86f, 0.76f, 0.50f));
            TypeZRegistry["幽灵"] = new ZMoveSpecInfo("无尽暗夜之诱惑", "幽灵", "Special", 40f, 4.2f, "", new Color(0.58f, 0.45f, 0.96f));
            TypeZRegistry["龙"] = new ZMoveSpecInfo("究极巨龙震天地", "龙", "Physical", 42f, 4.5f, "", new Color(0.48f, 0.56f, 1.00f));
            TypeZRegistry["恶"] = new ZMoveSpecInfo("黑洞吞噬万物灭", "恶", "Physical", 40f, 4.5f, "", new Color(0.55f, 0.46f, 0.65f));
            TypeZRegistry["钢"] = new ZMoveSpecInfo("超绝螺旋连击", "钢", "Physical", 41f, 3.8f, "", new Color(0.78f, 0.86f, 0.95f));
            TypeZRegistry["妖精"] = new ZMoveSpecInfo("可爱星星飞天撞", "妖精", "Special", 40f, 4.2f, "", new Color(1.00f, 0.65f, 0.92f));
        }

        public static bool CanMegaEvolve(string speciesKey)
        {
            return !string.IsNullOrEmpty(speciesKey) && MegaRegistry.ContainsKey(speciesKey);
        }

        public static List<MegaFormInfo> GetMegaForms(string speciesKey)
        {
            List<MegaFormInfo> list;
            if (!string.IsNullOrEmpty(speciesKey) && MegaRegistry.TryGetValue(speciesKey, out list))
            {
                return list;
            }
            return null;
        }

        public static MegaFormInfo FindMegaForm(string speciesKey, string formId)
        {
            List<MegaFormInfo> list = GetMegaForms(speciesKey);
            if (list == null || list.Count == 0) return null;
            if (!string.IsNullOrEmpty(formId))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (string.Equals(list[i].formId, formId, StringComparison.Ordinal))
                    {
                        return list[i];
                    }
                }
            }
            return list[0];
        }

        public static bool CanGigantamax(string speciesKey)
        {
            return !string.IsNullOrEmpty(speciesKey) && GMaxRegistry.ContainsKey(speciesKey);
        }

        public static GMaxSignatureInfo GetGMaxSignature(string speciesKey)
        {
            GMaxSignatureInfo info;
            if (!string.IsNullOrEmpty(speciesKey) && GMaxRegistry.TryGetValue(speciesKey, out info))
            {
                return info;
            }
            return null;
        }

        public static string GetSpecialAwakenKind(string speciesKey)
        {
            if (speciesKey == "groudon") return "primal_groudon";
            if (speciesKey == "kyogre") return "primal_kyogre";
            if (speciesKey == "necrozma") return "ultra_necrozma";
            if (speciesKey == "greninja") return "battle_bond";
            return "";
        }

        public static ZMoveSpecInfo GetZMoveSpec(Pawn caster, CompPokemon comp)
        {
            if (comp != null && comp.Props != null && !string.IsNullOrEmpty(comp.Props.speciesKey))
            {
                ZMoveSpecInfo excl;
                if (ExclusiveZRegistry.TryGetValue(comp.Props.speciesKey, out excl))
                {
                    return excl;
                }
            }
            string typeKey = "一般";
            if (comp != null)
            {
                typeKey = comp.IsTerastallized(caster) ? comp.GetTeraType()
                    : (string.IsNullOrEmpty(comp.Props.primaryType) ? "一般" : comp.Props.primaryType);
            }
            ZMoveSpecInfo normalZ;
            if (TypeZRegistry.TryGetValue(typeKey, out normalZ))
            {
                return normalZ;
            }
            return TypeZRegistry["一般"];
        }

        public static bool HasExclusiveZMove(string speciesKey)
        {
            return !string.IsNullOrEmpty(speciesKey) && ExclusiveZRegistry.ContainsKey(speciesKey);
        }

        public static void ApplyMaxMoveSideEffect(Pawn caster, IntVec3 impactPos, Map map, string moveType)
        {
            if (caster == null || caster.Dead || map == null || !impactPos.InBounds(map))
            {
                return;
            }
            CompPokemon cComp = caster.TryGetComp<CompPokemon>();
            string spKey = (cComp != null && cComp.Props != null) ? (cComp.Props.speciesKey ?? "") : "";
            GMaxSignatureInfo gmax = GetGMaxSignature(spKey);

            if (gmax != null && string.Equals(gmax.triggerType, moveType, StringComparison.Ordinal))
            {
                MoteMaker.ThrowText(impactPos.ToVector3Shifted(), map, gmax.maxMoveName + "!", gmax.color, 2.7f);
                if (gmax.effectKind == "resonance_veil" && PokemonDefOf.PKC_AuroraVeilWall != null)
                {
                    ApplyBuffToAlliesAround(caster, map, 7.5f, PokemonDefOf.PKC_AuroraVeilWall.defName);
                }
                else if (gmax.effectKind == "cuddle_heal" || gmax.effectKind == "finale_heal" || gmax.effectKind == "sweetness")
                {
                    HealAlliesAround(caster, map, 7.0f, 24f);
                    ApplyBuffToAlliesAround(caster, map, 7.0f, "PKC_CalmMindBuff");
                }
                else if (gmax.effectKind == "replenish")
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(caster, 35f);
                }
                else if (gmax.effectKind == "windrage_clear")
                {
                    ClearEnemyHazardsAround(caster, impactPos, map, 7.5f);
                    ApplyBuffToAlliesAround(caster, map, 7.0f, "PKC_TailwindAura");
                }
                else if (gmax.effectKind == "goldrush" && caster.Faction == Faction.OfPlayer && ThingDefOf.Silver != null)
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
                    silver.stackCount = Rand.RangeInclusive(35, 65);
                    GenPlace.TryPlaceThing(silver, impactPos, map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
                else if (gmax.effectKind == "stonesurge" && PokemonDefOf.PKC_FieldHazard != null)
                {
                    SpawnTempHazard(impactPos, map, "stealthrock", caster.Faction == Faction.OfPlayer);
                }
                else if (gmax.effectKind == "wildfire")
                {
                    ApplyStatusToEnemiesAround(caster, impactPos, map, 5.2f, "PKC_ElementBurn");
                }
                else if (gmax.effectKind == "voltcrash" || gmax.effectKind == "stunshock")
                {
                    ApplyStatusToEnemiesAround(caster, impactPos, map, 5.2f, "PKC_Paralysis");
                }
                else if (gmax.effectKind == "befuddle" || gmax.effectKind == "snooze")
                {
                    ApplyStatusToEnemiesAround(caster, impactPos, map, 5.2f, "PKC_SporeSleep");
                }
                else if (gmax.effectKind == "malodor")
                {
                    ApplyStatusToEnemiesAround(caster, impactPos, map, 5.2f, "PKC_BadlyPoisoned");
                }
                else if (gmax.effectKind == "chistrike" || gmax.effectKind == "oneblow")
                {
                    ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_SwordsDanceBuff");
                }
                else
                {
                    ApplyStatusToEnemiesAround(caster, impactPos, map, 5.2f, "PKC_DefDown");
                }
                return;
            }

            // 标准 18 属性极巨招式效果
            string mt = string.IsNullOrEmpty(moveType) ? "一般" : moveType;
            MoteMaker.ThrowText(impactPos.ToVector3Shifted(), map, string.Format("极巨{0}·场域共振!", mt), new Color(1.0f, 0.55f, 0.72f), 2.3f);
            if (mt == "火") TransitionWeatherIfPresent(map, "Clear");
            else if (mt == "水") TransitionWeatherIfPresent(map, "Rain");
            else if (mt == "冰") TransitionWeatherIfPresent(map, "SnowGentle");
            else if (mt == "岩石") TransitionWeatherIfPresent(map, "Fog");
            else if (mt == "电" && PokemonDefOf.PKC_Terrain_Electric != null) ApplyBuffToAlliesAround(caster, map, 6.5f, PokemonDefOf.PKC_Terrain_Electric.defName);
            else if (mt == "草" && PokemonDefOf.PKC_Terrain_Grassy != null) ApplyBuffToAlliesAround(caster, map, 6.5f, PokemonDefOf.PKC_Terrain_Grassy.defName);
            else if (mt == "超能力" && PokemonDefOf.PKC_Terrain_Psychic != null) ApplyBuffToAlliesAround(caster, map, 6.5f, PokemonDefOf.PKC_Terrain_Psychic.defName);
            else if (mt == "妖精" && PokemonDefOf.PKC_Terrain_Misty != null) ApplyBuffToAlliesAround(caster, map, 6.5f, PokemonDefOf.PKC_Terrain_Misty.defName);
            else if (mt == "格斗") ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_SwordsDanceBuff");
            else if (mt == "毒") ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_SpAtkUp");
            else if (mt == "钢") ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_IronDefenseBuff");
            else if (mt == "地面") ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_SpDefUp");
            else if (mt == "飞行") ApplyBuffToAlliesAround(caster, map, 6.5f, "PKC_SpeedUp");
            else if (mt == "龙") ApplyStatusToEnemiesAround(caster, impactPos, map, 5.0f, "PKC_Intimidated");
            else if (mt == "虫") ApplyStatusToEnemiesAround(caster, impactPos, map, 5.0f, "PKC_SpAtkDown");
            else if (mt == "幽灵") ApplyStatusToEnemiesAround(caster, impactPos, map, 5.0f, "PKC_DefDown");
            else if (mt == "恶") ApplyStatusToEnemiesAround(caster, impactPos, map, 5.0f, "PKC_SpDefDown");
            else ApplyStatusToEnemiesAround(caster, impactPos, map, 5.0f, "PKC_Paralysis");
        }

        public static void ExecuteZMove(Pawn caster, LocalTargetInfo target)
        {
            if (caster == null || caster.Dead || !caster.Spawned || caster.Map == null)
            {
                return;
            }
            CompPokemon comp = caster.TryGetComp<CompPokemon>();
            if (comp == null) return;
            Map map = caster.Map;
            ZMoveSpecInfo spec = GetZMoveSpec(caster, comp);

            bool hasZRing = string.Equals(comp.heldItemDefName, "PKC_ZRing", StringComparison.Ordinal);
            comp.nextZMoveTick = Find.TickManager.TicksGame + (hasZRing ? 18000 : 24000);

            IntVec3 center = target.IsValid && target.Cell.InBounds(map) ? target.Cell : caster.Position;
            Vector3 cVec = center.ToVector3Shifted();
            TypeMoveInfo typeInfo = PokemonTypeChart.GetTypeMoveInfo(spec.moveType);

            FleckMaker.ThrowLightningGlow(caster.Position.ToVector3Shifted(), map, 2.8f);
            FleckMaker.ThrowLightningGlow(cVec, map, 3.6f);
            FleckMaker.ThrowDustPuffThick(cVec, map, 2.6f, spec.color);
            comp.TriggerChargeAnim(0.55f);
            comp.TriggerShootAnim(cVec - caster.DrawPos, 0.55f);
            PokemonVfxHelper.SpawnBeam(map, caster.DrawPos, cVec, spec.color, 0.95f, 26);
            PokemonVfxHelper.SpawnAwakeningBurst(map, cVec, spec.color, Mathf.Clamp(spec.radius * 0.42f, 1.35f, 2.3f));
            PokemonVfxFrames.SpawnAwakeningFrameVfx(map, cVec, spec.color, "zmove");
            MoteMaker.ThrowText(cVec, map, string.Format("Z必杀·{0}!", spec.moveName), spec.color, 3.0f);
            PokemonAudio.PlaySfx("ZMove", map, center);
            PokemonAudio.PlayCry(caster);

            if (spec.specialTag == "extreme_evoboost")
            {
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_SwordsDanceBuff");
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_SpAtkUp");
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_IronDefenseBuff");
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_SpDefUp");
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_SpeedUp");
                HealAlliesAround(caster, map, 6.0f, 30f);
                Messages.Message(string.Format("{0} 施展专属Z招式【{1}】！自身与周围伙伴全能力极致飞跃！", caster.LabelShortCap, spec.moveName),
                    caster, MessageTypeDefOf.PositiveEvent, false);
                return;
            }

            if (spec.specialTag == "psychic_terrain" && PokemonDefOf.PKC_Terrain_Psychic != null)
            {
                ApplyBuffToAlliesAround(caster, map, 7.5f, PokemonDefOf.PKC_Terrain_Psychic.defName);
            }
            else if (spec.specialTag == "omni_boost")
            {
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_DragonDanceBuff");
                ApplyBuffToAlliesAround(caster, map, 6.0f, "PKC_CalmMindBuff");
            }
            else if (spec.specialTag == "team_heal")
            {
                HealAlliesAround(caster, map, 6.5f, 28f);
            }
            else if (spec.specialTag == "self_heal")
            {
                Projectile_PokemonMove.HealPawnWoundsStatic(caster, 35f);
            }
            else if (spec.specialTag == "atk_up")
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(caster, "PKC_SwordsDanceBuff");
            }
            else if (spec.specialTag == "speed_up")
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(caster, "PKC_SpeedUp");
            }

            bool safeFriend = RimPokeMod.Settings.friendlyFireSafe;
            bool isPhys = string.Equals(spec.moveCategory, "Physical", StringComparison.Ordinal);
            float zRingMult = hasZRing ? 1.18f : 1.0f;
            float dmgSetting = RimPokeMod.Settings.moveDamageMultiplier;
            int hits = 0;

            string zAtkAb = comp.GetEffectiveAbilityName(caster);
            bool zIgnoreDef = PokemonTraitRuntime.IsMoldBreaker(zAtkAb);
            foreach (IntVec3 c in GenRadial.RadialCellsAround(center, spec.radius, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = new List<Thing>(c.GetThingList(map));
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn victim = tl[i] as Pawn;
                    if (victim == null || victim == caster || victim.Dead) continue;
                    if (safeFriend)
                    {
                        if (!GenHostility.HostileTo(caster, victim)) continue;
                        if (PokemonTraitRuntime.IsSameValidFaction(caster, victim)) continue;
                    }
                    else if (caster.Faction != Faction.OfPlayer && PokemonTraitRuntime.IsSameValidFaction(caster, victim))
                    {
                        continue;
                    }

                    CompPokemon defComp = victim.TryGetComp<CompPokemon>();
                    string zDefAb = defComp != null ? defComp.GetEffectiveAbilityName(victim) : "";
                    float rawEff = 1.0f;
                    if (spec.moveType == "星晶")
                    {
                        rawEff = (defComp != null && defComp.IsTerastallized(victim)) ? 2.0f : 1.15f;
                    }
                    else if (defComp != null)
                    {
                        string dt1, dt2;
                        defComp.GetDefenseTypes(victim, out dt1, out dt2);
                        rawEff = Projectile_PokemonMove.ComputeRawTypeEffectiveness(spec.moveType, dt1, dt2, zAtkAb);
                    }

                    // 接入属性吸收 / 飘浮 / 气球 / 神奇守护等特性免疫
                    if (defComp != null)
                    {
                        string zImmNote;
                        if (PokemonTraitRuntime.CheckMoveImmunity(caster, victim, defComp, zAtkAb, zDefAb, spec.moveType, spec.moveName, rawEff, out zImmNote)
                            || (!zIgnoreDef && zDefAb == "神奇守护" && rawEff < 1.85f))
                        {
                            string showImm = !string.IsNullOrEmpty(zImmNote) ? zImmNote : "神奇守护免伤";
                            MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, string.Format("{0}·{1}!", spec.moveName, showImm), typeInfo.textColor, 2.2f);
                            continue;
                        }
                    }

                    float eff = rawEff <= 0.01f ? 0.50f : rawEff;
                    float defTraitMult = defComp != null
                        ? PokemonTraitRuntime.GetDefenseDamageMultiplier(caster, victim, zAtkAb, zDefAb, spec.moveType, spec.moveName, "", isPhys)
                        : 1.0f;
                    float statRatio = comp.GetStatRatioForDamage(isPhys, defComp);
                    float stab = comp.HasType(spec.moveType) ? 1.30f : 1.05f;
                    float dmg = spec.basePower * (0.85f + Mathf.Min(comp.EffectiveLevel, 80) * 0.015f)
                        * statRatio * stab * eff * defTraitMult * zRingMult * dmgSetting;

                    bool hasProtect = victim.health != null && victim.health.hediffSet != null
                        && ((PokemonDefOf.PKC_ProtectShield != null && victim.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ProtectShield) != null)
                        || (PokemonDefOf.PKC_SpikyGuard != null && victim.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpikyGuard) != null));
                    if (hasProtect)
                    {
                        if (PokemonDefOf.PKC_ProtectShield != null)
                        {
                            Hediff ph = victim.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ProtectShield);
                            if (ph != null) victim.health.RemoveHediff(ph);
                        }
                        if (PokemonDefOf.PKC_SpikyGuard != null)
                        {
                            Hediff sh = victim.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpikyGuard);
                            if (sh != null) victim.health.RemoveHediff(sh);
                        }
                        dmg *= 0.45f;
                        MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "Z强力穿透守住!", new Color(1.0f, 0.85f, 0.35f), 2.1f);
                    }

                    bool wasDownedZ = victim.Downed;
                    DamageInfo dinfo = new DamageInfo(
                        typeInfo.damageDef != null ? typeInfo.damageDef : DamageDefOf.Blunt,
                        dmg, 0.70f, -1f, caster, null, null,
                        DamageInfo.SourceCategory.ThingOrUnknown, victim, true, true, QualityCategory.Normal, true, false
                    );
                    PokemonTraitRuntime.ApplyPokemonMoveDamage(victim, dinfo, isPhys, zAtkAb);
                    hits++;

                    if (defComp != null && dmg > 0f)
                    {
                        PokemonTraitRuntime.OnHitByElementalMove(caster, victim, defComp, spec.moveType, isPhys, dmg);
                    }
                    if (!victim.Dead)
                    {
                        if (spec.specialTag == "burn") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_ElementBurn", caster);
                        else if (spec.specialTag == "paralyze" || spec.specialTag == "paralyze_high") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_Paralysis", caster);
                        else if (spec.specialTag == "frost") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_FrostChill", caster);
                        else if (spec.specialTag == "toxic") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_BadlyPoisoned", caster);
                        else if (spec.specialTag == "intimidate") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_Intimidated", caster);
                        else if (spec.specialTag == "def_down") Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_DefDown", caster);
                    }
                    if (!wasDownedZ && (victim.Dead || victim.Downed) && caster.Faction == Faction.OfPlayer)
                    {
                        comp.GrantEvFromDefeated(victim);
                    }
                }
            }
            if (hits > 0 && caster.Faction == Faction.OfPlayer)
            {
                comp.AddExperience(18, true);
            }
            Messages.Message(string.Format("{0} 全力解放 Z 招式【{1}】，命中了 {2} 名敌方目标！", caster.LabelShortCap, spec.moveName, hits),
                caster, MessageTypeDefOf.PositiveEvent, false);
        }

        private static void TransitionWeatherIfPresent(Map map, string weatherDefName)
        {
            if (map == null || map.weatherManager == null || string.IsNullOrEmpty(weatherDefName)) return;
            WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(weatherDefName, false);
            if (wd != null && map.weatherManager.curWeather != wd)
            {
                map.weatherManager.TransitionTo(wd);
            }
        }

        private static void ApplyBuffToAlliesAround(Pawn caster, Map map, float rad, string hediffDefName)
        {
            if (caster == null || map == null || string.IsNullOrEmpty(hediffDefName)) return;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, rad, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn ally = tl[i] as Pawn;
                    if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(ally, hediffDefName);
                    }
                }
            }
        }

        private static void HealAlliesAround(Pawn caster, Map map, float rad, float amt)
        {
            if (caster == null || map == null) return;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(caster.Position, rad, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn ally = tl[i] as Pawn;
                    if (ally != null && !ally.Dead && (ally == caster || PokemonTraitRuntime.IsSameValidFaction(ally, caster)))
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(ally, amt);
                    }
                }
            }
        }

        private static void ApplyStatusToEnemiesAround(Pawn caster, IntVec3 center, Map map, float rad, string hediffDefName)
        {
            if (caster == null || map == null || string.IsNullOrEmpty(hediffDefName)) return;
            bool safe = RimPokeMod.Settings.friendlyFireSafe;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(center, rad, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn v = tl[i] as Pawn;
                    if (v == null || v == caster || v.Dead) continue;
                    if (safe && !GenHostility.HostileTo(caster, v)) continue;
                    if (PokemonTraitRuntime.IsSameValidFaction(caster, v) && (safe || caster.Faction != Faction.OfPlayer)) continue;
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(v, hediffDefName, caster);
                }
            }
        }

        private static void ClearEnemyHazardsAround(Pawn caster, IntVec3 center, Map map, float rad)
        {
            if (map == null) return;
            bool isCasterPlayer = caster != null && caster.Faction == Faction.OfPlayer;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(center, rad, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = new List<Thing>(c.GetThingList(map));
                for (int i = 0; i < tl.Count; i++)
                {
                    Building_FieldHazard hz = tl[i] as Building_FieldHazard;
                    if (hz != null && !hz.Destroyed && (caster == null || hz.friendlyToPlayer != isCasterPlayer))
                    {
                        hz.Destroy(DestroyMode.Vanish);
                    }
                }
            }
        }

        private static void SpawnTempHazard(IntVec3 center, Map map, string hKind, bool friendlyToPlayer)
        {
            if (map == null || PokemonDefOf.PKC_FieldHazard == null) return;
            foreach (IntVec3 hc in GenRadial.RadialCellsAround(center, 2.0f, true))
            {
                if (!hc.InBounds(map) || !hc.Standable(map) || hc.Fogged(map)) continue;
                if (hc.GetFirstThing(map, PokemonDefOf.PKC_FieldHazard) != null) continue;
                Building_FieldHazard hz = GenSpawn.Spawn(PokemonDefOf.PKC_FieldHazard, hc, map, WipeMode.Vanish) as Building_FieldHazard;
                if (hz != null)
                {
                    hz.hazardKind = hKind;
                    hz.friendlyToPlayer = friendlyToPlayer;
                    hz.remainingTriggers = 3;
                    break;
                }
            }
        }
    }
}
