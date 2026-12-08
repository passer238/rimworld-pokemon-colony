using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class TypeMoveInfo
    {
        public string moveName;
        public float basePower;
        public Color textColor;
        public DamageDef damageDef;
        public HediffDef statusHediff;
        public float statusChance;
        public string projectileDefName;
        public string hitSoundDefName;
        public string hitEffectKind;

        public TypeMoveInfo(
            string moveName,
            float basePower,
            Color textColor,
            DamageDef damageDef,
            HediffDef statusHediff,
            float statusChance,
            string projectileDefName,
            string hitSoundDefName,
            string hitEffectKind)
        {
            this.moveName = moveName;
            this.basePower = basePower;
            this.textColor = textColor;
            this.damageDef = damageDef;
            this.statusHediff = statusHediff;
            this.statusChance = statusChance;
            this.projectileDefName = projectileDefName;
            this.hitSoundDefName = hitSoundDefName;
            this.hitEffectKind = hitEffectKind;
        }
    }

    public static class PokemonNatureHelper
    {
        public static void GetFiveStatModifiers(
            string natureName,
            out float atkMult,
            out float defMult,
            out float spAMult,
            out float spDMult,
            out float spdMult)
        {
            atkMult = 1.0f;
            defMult = 1.0f;
            spAMult = 1.0f;
            spDMult = 1.0f;
            spdMult = 1.0f;
            if (string.IsNullOrEmpty(natureName))
            {
                return;
            }
            // +物攻：怕寂寞(-防)、固执(-特攻)、顽皮(-特防)、勇敢(-速度)
            if (natureName == "怕寂寞") { atkMult = 1.10f; defMult = 0.90f; }
            else if (natureName == "固执") { atkMult = 1.10f; spAMult = 0.90f; }
            else if (natureName == "顽皮") { atkMult = 1.10f; spDMult = 0.90f; }
            else if (natureName == "勇敢") { atkMult = 1.10f; spdMult = 0.90f; }
            // +物防：大胆(-攻)、淘气(-特攻)、乐天(-特防)、悠闲(-速度)
            else if (natureName == "大胆") { defMult = 1.10f; atkMult = 0.90f; }
            else if (natureName == "淘气") { defMult = 1.10f; spAMult = 0.90f; }
            else if (natureName == "乐天") { defMult = 1.10f; spDMult = 0.90f; }
            else if (natureName == "悠闲") { defMult = 1.10f; spdMult = 0.90f; }
            // +特攻：内敛(-攻)、慢吞吞(-防)、马虎(-特防)、冷静(-速度)
            else if (natureName == "内敛") { spAMult = 1.10f; atkMult = 0.90f; }
            else if (natureName == "慢吞吞") { spAMult = 1.10f; defMult = 0.90f; }
            else if (natureName == "马虎") { spAMult = 1.10f; spDMult = 0.90f; }
            else if (natureName == "冷静") { spAMult = 1.10f; spdMult = 0.90f; }
            // +特防：温和(-攻)、温顺(-防)、慎重(-特攻)、自大(-速度)
            else if (natureName == "温和") { spDMult = 1.10f; atkMult = 0.90f; }
            else if (natureName == "温顺") { spDMult = 1.10f; defMult = 0.90f; }
            else if (natureName == "慎重") { spDMult = 1.10f; spAMult = 0.90f; }
            else if (natureName == "自大") { spDMult = 1.10f; spdMult = 0.90f; }
            // +速度：胆小(-攻)、急躁(-防)、爽朗(-特攻)、天真(-特防)
            else if (natureName == "胆小") { spdMult = 1.10f; atkMult = 0.90f; }
            else if (natureName == "急躁") { spdMult = 1.10f; defMult = 0.90f; }
            else if (natureName == "爽朗") { spdMult = 1.10f; spAMult = 0.90f; }
            else if (natureName == "天真") { spdMult = 1.10f; spDMult = 0.90f; }
        }

        public static void GetNatureModifiers(string natureName, out float atkMult, out float defMult, out float spdMult)
        {
            float atk, def, spA, spD, spd;
            GetFiveStatModifiers(natureName, out atk, out def, out spA, out spD, out spd);
            atkMult = Math.Max(atk, spA);
            if (atk < 0.99f && spA >= 1.0f) atkMult = Math.Max(1.0f, atk);
            defMult = (def + spD) * 0.5f;
            spdMult = spd;
        }

        public static string GetNatureTag(string natureName)
        {
            if (string.IsNullOrEmpty(natureName))
            {
                return "认真(均衡)";
            }
            float a, d, sa, sd, sp;
            GetFiveStatModifiers(natureName, out a, out d, out sa, out sd, out sp);
            if (Mathf.Approximately(a, 1f) && Mathf.Approximately(d, 1f)
                && Mathf.Approximately(sa, 1f) && Mathf.Approximately(sd, 1f) && Mathf.Approximately(sp, 1f))
            {
                return natureName + "(均衡)";
            }
            string plus = a > 1.01f ? "+物攻" : (d > 1.01f ? "+物防" : (sa > 1.01f ? "+特攻" : (sd > 1.01f ? "+特防" : "+速度")));
            string minus = a < 0.99f ? "/-物攻" : (d < 0.99f ? "/-物防" : (sa < 0.99f ? "/-特攻" : (sd < 0.99f ? "/-特防" : "/-速度")));
            return string.Format("{0}({1}{2})", natureName, plus, minus);
        }

        public static string GetPotentialGrade(int iv)
        {
            if (iv >= 28) return "S·超绝";
            if (iv >= 21) return "A·优秀";
            if (iv >= 12) return "B·良好";
            return "C·普通";
        }
    }

    public static class PokemonAbilityHelper
    {
        public static readonly string[] AllAbilities = new string[]
        {
            "威吓", "猛火", "激流", "茂盛", "引火",
            "储水", "蓄电", "飘浮", "厚脂肪", "静电",
            "火焰之躯", "毒刺", "结实", "捡拾", "同步"
        };

        public static string AssignAbility(string speciesKey, int speciesId, string primaryType, string secondaryType, bool isLegendary)
        {
            if (!string.IsNullOrEmpty(speciesKey))
            {
                if (speciesKey == "meowth" || speciesKey == "zigzagoon" || speciesKey == "teddiursa" || speciesKey == "ambipom" || speciesKey == "pachirisu")
                    return "捡拾";
                if (speciesKey == "gyarados" || speciesKey == "arcanine" || speciesKey == "salamence" || speciesKey == "staraptor" || speciesKey == "luxray" || speciesKey == "incineroar")
                    return "威吓";
                if (speciesKey == "gengar" || speciesKey == "latios" || speciesKey == "latias" || speciesKey == "hydreigon" || speciesKey == "flygon" || speciesKey == "koffing" || speciesKey == "weezing")
                    return "飘浮";
                if (speciesKey == "snorlax" || speciesKey == "miltank" || speciesKey == "walrein" || speciesKey == "hariyama")
                    return "厚脂肪";
                if (speciesKey == "pikachu" || speciesKey == "raichu" || speciesKey == "voltorb" || speciesKey == "electabuzz" || speciesKey == "mareep")
                    return "静电";
                if (speciesKey == "talonflame" || speciesKey == "magcargo" || speciesKey == "chandelure" || speciesKey == "volcarona")
                    return "火焰之躯";
            }

            bool isFire = primaryType == "火" || secondaryType == "火";
            bool isWater = primaryType == "水" || secondaryType == "水";
            bool isGrass = primaryType == "草" || secondaryType == "草";
            bool isElec = primaryType == "电" || secondaryType == "电";
            bool isIce = primaryType == "冰" || secondaryType == "冰";
            bool isPoison = primaryType == "毒" || secondaryType == "毒";
            bool isRockSteel = primaryType == "岩石" || secondaryType == "岩石" || primaryType == "钢" || secondaryType == "钢";
            bool isGhostPsy = primaryType == "幽灵" || secondaryType == "幽灵" || primaryType == "超能力" || secondaryType == "超能力";
            bool isDragonDarkFight = primaryType == "龙" || primaryType == "恶" || primaryType == "格斗";

            int bucket = Math.Abs(speciesId) % 3;
            if (isFire)
            {
                if (bucket == 0) return "猛火";
                if (bucket == 1) return "引火";
                return "火焰之躯";
            }
            if (isWater)
            {
                if (bucket == 0) return "激流";
                if (bucket == 1) return "储水";
                return "厚脂肪";
            }
            if (isGrass)
            {
                if (bucket == 0) return "茂盛";
                if (bucket == 1) return "同步";
                return "捡拾";
            }
            if (isElec)
            {
                return bucket == 0 ? "静电" : "蓄电";
            }
            if (isIce)
            {
                return bucket == 0 ? "厚脂肪" : "飘浮";
            }
            if (isPoison)
            {
                return bucket == 0 ? "毒刺" : "威吓";
            }
            if (isRockSteel)
            {
                return bucket == 0 ? "结实" : "威吓";
            }
            if (isGhostPsy)
            {
                return bucket == 0 ? "飘浮" : "同步";
            }
            if (isDragonDarkFight || isLegendary)
            {
                return bucket == 0 ? "威吓" : (bucket == 1 ? "结实" : "同步");
            }
            return bucket == 0 ? "捡拾" : (bucket == 1 ? "威吓" : "同步");
        }

        public static string GetAbilityDesc(string ability)
        {
            string norm = PokemonTraitRuntime.NormalizeAbilityName(ability);
            PokemonTraitDef xmlDef = PokemonTraitCatalog.GetByLabel(norm);
            if (xmlDef != null && !string.IsNullOrEmpty(xmlDef.description))
            {
                return xmlDef.description;
            }
            ability = norm;
            if (ability == "威吓") return "接敌或对战周期脉动震慑周围敌人降低攻击精度";
            if (ability == "猛火") return "生命低于35%时火系招式威力×1.5";
            if (ability == "激流") return "生命低于35%时水系招式威力×1.5";
            if (ability == "茂盛") return "生命低于35%时草系招式威力×1.5";
            if (ability == "引火") return "免疫火系与火焰伤害并激化火力×1.3";
            if (ability == "储水") return "吸收水系招式伤害并回复自身生命";
            if (ability == "蓄电") return "免疫电击与麻痹并回复自身生命";
            if (ability == "飘浮") return "免疫全部地面属性伤害并越过地面陷阱";
            if (ability == "厚脂肪") return "冰与火属性伤害减半";
            if (ability == "静电") return "受近战攻击时30%几率令敌人麻痹";
            if (ability == "火焰之躯") return "加速周边孵蛋并30%几率灼伤近战敌";
            if (ability == "毒刺") return "受近战攻击时30%几率使敌人中毒";
            if (ability == "结实") return "承受重击时大幅减伤免于被一击秒杀";
            if (ability == "捡拾") return "每隔一段时间自动捡回树果/精灵球/金珠";
            if (ability == "同步") return "受异常波及并吸引相同性格的野生伙伴";
            if (ability == "画皮") return "战斗中初次受击时自动抵挡全部伤害(冷却后重塑)";
            if (ability == "魔法防守") return "免疫命玉/反伤/场地毒菱钉子/污泥与环境持续扣血";
            if (ability == "变幻自如" || ability == "自由者") return "出手招式时暂时将自身属性转变为所用招式属性";
            if (ability == "纯朴") return "攻防结算时无视双方剑舞/龙舞/威吓/冥想等能力变化";
            if (ability == "唱反调") return "受到威吓等负面降攻时逆转为强化自身攻防";
            if (ability == "不服输") return "遭受威吓或降攻降速干扰时攻击力大幅反扑提升";
            if (ability == "好胜") return "遭受威吓或降攻干扰时特攻大幅提升";
            if (ability == "黄金之躯") return "金属躯体完全免疫常规异常状态与威吓干扰";
            if (ability == "异兽提升") return "击倒对手后吸收能量触发战意强化提升出力";
            if (ability == "古代活性") return "晴朗白昼或极热环境下全攻防能力大幅激发";
            if (ability == "夸克充能") return "电气场地或暴雨雷电交加环境下全攻防大幅激发";
            if (ability == "电气制造者") return "接敌时展开电气场地(加电威/防睡眠)";
            if (ability == "青草制造者") return "接敌时展开青草场地(加草威/缓回血)";
            if (ability == "薄雾制造者") return "接敌时展开薄雾场地(护异常/弱化龙)";
            if (ability == "精神制造者") return "接敌时展开精神场地(加超能威)";
            if (ability == "叶绿素") return "晴天日光环境下速度大幅提升";
            if (ability == "拨沙") return "沙尘或大风环境下速度大幅提升";
            if (ability == "拨雪") return "风雪或严寒环境下速度大幅提升";
            if (ability == "悠游自如") return "雨天潮湿环境下速度大幅提升";
            if (ability == "轻装") return "携带果子或一次性道具消耗后招式冷却缩短25%";
            if (ability == "湿气") return "周边10格内完全抑制自爆与大爆炸触发";
            if (ability == "精神力") return "免疫畏缩打断与威吓干扰";
            if (ability == "雪隐") return "风雪或严寒环境下闪避敌方招式率提高20%";
            if (ability == "沙隐") return "大风或沙尘环境下闪避敌方招式率提高20%";
            return "平衡的营地伙伴特质";
        }
    }

    public static class PokemonTypeChart
    {
        private static readonly Dictionary<string, string[]> StrongMap = new Dictionary<string, string[]>();
        private static readonly Dictionary<string, string[]> ResistMap = new Dictionary<string, string[]>();
        private static readonly Dictionary<string, string[]> ImmuneMap = new Dictionary<string, string[]>();

        private static readonly HashSet<string> MegaCapableKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "charizard", "venusaur", "blastoise", "mewtwo", "gengar", "alakazam", "gyarados",
            "dragonite", "scizor", "tyranitar", "gardevoir", "gallade", "salamence", "metagross",
            "garchomp", "lucario", "rayquaza", "blaziken", "sceptile", "swampert", "camerupt",
            "sharpedo", "aggron", "beedrill", "pidgeot", "houndoom", "absol", "altaria"
        };

        static PokemonTypeChart()
        {
            StrongMap["火"] = new string[] { "草", "冰", "虫", "钢" };
            StrongMap["水"] = new string[] { "火", "地面", "岩石" };
            StrongMap["电"] = new string[] { "水", "飞行" };
            StrongMap["草"] = new string[] { "水", "地面", "岩石" };
            StrongMap["冰"] = new string[] { "草", "地面", "飞行", "龙" };
            StrongMap["格斗"] = new string[] { "一般", "冰", "岩石", "恶", "钢" };
            StrongMap["毒"] = new string[] { "草", "妖精" };
            StrongMap["地面"] = new string[] { "火", "电", "毒", "岩石", "钢" };
            StrongMap["飞行"] = new string[] { "草", "格斗", "虫" };
            StrongMap["超能力"] = new string[] { "格斗", "毒" };
            StrongMap["虫"] = new string[] { "草", "超能力", "恶" };
            StrongMap["岩石"] = new string[] { "火", "冰", "飞行", "虫" };
            StrongMap["幽灵"] = new string[] { "超能力", "幽灵" };
            StrongMap["龙"] = new string[] { "龙" };
            StrongMap["恶"] = new string[] { "超能力", "幽灵" };
            StrongMap["钢"] = new string[] { "冰", "岩石", "妖精" };
            StrongMap["妖精"] = new string[] { "格斗", "龙", "恶" };

            ResistMap["一般"] = new string[] { "岩石", "钢" };
            ResistMap["火"] = new string[] { "火", "水", "岩石", "龙" };
            ResistMap["水"] = new string[] { "水", "草", "龙" };
            ResistMap["电"] = new string[] { "电", "草", "龙" };
            ResistMap["草"] = new string[] { "火", "草", "毒", "飞行", "虫", "龙", "钢" };
            ResistMap["冰"] = new string[] { "火", "水", "冰", "钢" };
            ResistMap["格斗"] = new string[] { "毒", "飞行", "超能力", "虫", "妖精" };
            ResistMap["毒"] = new string[] { "毒", "地面", "岩石", "幽灵" };
            ResistMap["地面"] = new string[] { "草", "虫" };
            ResistMap["飞行"] = new string[] { "电", "岩石", "钢" };
            ResistMap["超能力"] = new string[] { "超能力", "钢" };
            ResistMap["虫"] = new string[] { "火", "格斗", "毒", "飞行", "幽灵", "钢", "妖精" };
            ResistMap["岩石"] = new string[] { "格斗", "地面", "钢" };
            ResistMap["幽灵"] = new string[] { "恶" };
            ResistMap["龙"] = new string[] { "钢" };
            ResistMap["恶"] = new string[] { "格斗", "恶", "妖精" };
            ResistMap["钢"] = new string[] { "火", "水", "电", "钢" };
            ResistMap["妖精"] = new string[] { "火", "毒", "钢" };

            ImmuneMap["一般"] = new string[] { "幽灵" };
            ImmuneMap["电"] = new string[] { "地面" };
            ImmuneMap["格斗"] = new string[] { "幽灵" };
            ImmuneMap["毒"] = new string[] { "钢" };
            ImmuneMap["地面"] = new string[] { "飞行" };
            ImmuneMap["超能力"] = new string[] { "恶" };
            ImmuneMap["幽灵"] = new string[] { "一般" };
            ImmuneMap["龙"] = new string[] { "妖精" };
        }

        public static bool CanMegaEvolve(string speciesKey)
        {
            return PokemonGimmickHelper.CanMegaEvolve(speciesKey);
        }

        private static bool ContainsType(Dictionary<string, string[]> dict, string atk, string def)
        {
            if (string.IsNullOrEmpty(atk) || string.IsNullOrEmpty(def))
            {
                return false;
            }
            string[] arr;
            if (!dict.TryGetValue(atk, out arr))
            {
                return false;
            }
            for (int i = 0; i < arr.Length; i++)
            {
                if (string.Equals(arr[i], def, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static float GetEffectiveness(string atkType, string defType1, string defType2)
        {
            if (string.IsNullOrEmpty(atkType))
            {
                return 1.0f;
            }
            float mult = 1.0f;
            string[] defs = new string[] { defType1, defType2 };
            for (int i = 0; i < defs.Length; i++)
            {
                string d = defs[i];
                if (string.IsNullOrEmpty(d))
                {
                    continue;
                }
                if (ContainsType(ImmuneMap, atkType, d))
                {
                    return 0.0f;
                }
                if (ContainsType(StrongMap, atkType, d))
                {
                    mult *= 2.0f;
                }
                else if (ContainsType(ResistMap, atkType, d))
                {
                    mult *= 0.5f;
                }
            }
            return mult;
        }

        public static float GetWeatherMultiplier(Map map, string moveType)
        {
            if (map == null || map.weatherManager == null || string.IsNullOrEmpty(moveType))
            {
                return 1.0f;
            }
            WeatherManager wm = map.weatherManager;
            float rain = wm.RainRate;
            float snow = wm.SnowRate;
            float sand = wm.SandRate;
            string wName = wm.curWeather != null ? wm.curWeather.defName : string.Empty;

            bool isRain = rain > 0.2f || wName.Contains("Rain") || wName.Contains("Thunderstorm");
            bool isThunder = wName.Contains("Thunder");
            bool isSnow = snow > 0.2f || wName.Contains("Snow");
            bool isSand = sand > 0.2f || wm.CurWindSpeedFactor >= 1.6f;

            if (isThunder && moveType == "电") return 1.25f;
            if (isRain)
            {
                if (moveType == "水") return 1.35f;
                if (moveType == "火") return 0.65f;
            }
            if (isSnow && moveType == "冰") return 1.35f;
            if (isSand)
            {
                if (moveType == "岩石" || moveType == "地面" || moveType == "飞行") return 1.25f;
            }

            float temp = map.mapTemperature != null ? map.mapTemperature.OutdoorTemp : 21f;
            if (!isRain && !isSnow && temp >= 29f)
            {
                if (moveType == "火") return 1.35f;
                if (moveType == "水") return 0.70f;
            }
            return 1.0f;
        }

        public static TypeMoveInfo GetTypeMoveInfo(string typeZh)
        {
            if (typeZh == "火")
                return new TypeMoveInfo("喷射火焰", 16f, new Color(1.0f, 0.45f, 0.20f), DamageDefOf.Flame, PokemonDefOf.PKC_ElementBurn, 0.25f, "PKC_Proj_Fire", "Sfx_Ember", "fire");
            if (typeZh == "水")
                return new TypeMoveInfo("水炮", 16f, new Color(0.30f, 0.72f, 1.0f), DamageDefOf.Blunt, null, 0f, "PKC_Proj_Water", "Sfx_WaterPulse", "water");
            if (typeZh == "电")
                return new TypeMoveInfo("十万伏特", 15f, new Color(1.0f, 0.88f, 0.25f), DamageDefOf.ElectricalBurn, PokemonDefOf.PKC_Paralysis, 0.22f, "PKC_Proj_Electric", "Sfx_ThunderShock", "electric");
            if (typeZh == "草")
                return new TypeMoveInfo("飞叶风暴", 15f, new Color(0.45f, 0.88f, 0.35f), DamageDefOf.Cut, PokemonDefOf.PKC_SporeSleep, 0.14f, "PKC_Proj_Grass", "Sfx_RazorLeaf", "grass");
            if (typeZh == "冰")
                return new TypeMoveInfo("冰冻光束", 15f, new Color(0.55f, 0.92f, 1.0f), DamageDefOf.Frostbite, PokemonDefOf.PKC_FrostChill, 0.22f, "PKC_Proj_Ice", "Sfx_IceShard", "ice");
            if (typeZh == "格斗")
                return new TypeMoveInfo("波导弹", 17f, new Color(0.92f, 0.45f, 0.30f), DamageDefOf.Blunt, null, 0f, "PKC_Proj_Fighting", "Sfx_CloseCombat", "impact");
            if (typeZh == "毒")
                return new TypeMoveInfo("污泥炸弹", 14f, new Color(0.75f, 0.40f, 0.88f), DamageDefOf.Burn, HediffDefOf.ToxicBuildup, 0.30f, "PKC_Proj_Poison", "Sfx_Acid", "poison");
            if (typeZh == "地面")
                return new TypeMoveInfo("大地之力", 16f, new Color(0.84f, 0.65f, 0.36f), DamageDefOf.Crush, null, 0f, "PKC_Proj_Ground", "Sfx_EarthPower", "earth");
            if (typeZh == "飞行")
                return new TypeMoveInfo("空气斩", 15f, new Color(0.70f, 0.85f, 1.0f), DamageDefOf.Cut, null, 0f, "PKC_Proj_Flying", "Sfx_AirSlash", "wind");
            if (typeZh == "超能力")
                return new TypeMoveInfo("精神强念", 16f, new Color(0.98f, 0.45f, 0.78f), DamageDefOf.Psychic, null, 0f, "PKC_Proj_Psychic", "Sfx_Psybeam", "psychic");
            if (typeZh == "虫")
                return new TypeMoveInfo("虫鸣", 14f, new Color(0.66f, 0.82f, 0.24f), DamageDefOf.Cut, null, 0f, "PKC_Proj_Bug", "Sfx_BugBuzz", "grass");
            if (typeZh == "岩石")
                return new TypeMoveInfo("尖石攻击", 17f, new Color(0.78f, 0.70f, 0.50f), DamageDefOf.Cut, null, 0f, "PKC_Proj_Rock", "Sfx_RockSlide", "earth");
            if (typeZh == "幽灵")
                return new TypeMoveInfo("暗影球", 16f, new Color(0.56f, 0.44f, 0.82f), DamageDefOf.Psychic, null, 0f, "PKC_Proj_Ghost", "Sfx_ShadowBall", "ghost");
            if (typeZh == "龙")
                return new TypeMoveInfo("龙之波动", 18f, new Color(0.45f, 0.55f, 1.0f), DamageDefOf.Burn, null, 0f, "PKC_Proj_Dragon", "Sfx_DragonPulse", "dragon");
            if (typeZh == "恶")
                return new TypeMoveInfo("恶之波动", 16f, new Color(0.55f, 0.48f, 0.55f), DamageDefOf.Blunt, null, 0f, "PKC_Proj_Dark", "Sfx_DarkPulse", "ghost");
            if (typeZh == "钢")
                return new TypeMoveInfo("加农光炮", 16f, new Color(0.78f, 0.82f, 0.88f), DamageDefOf.Bullet, null, 0f, "PKC_Proj_Steel", "Sfx_FlashCannon", "electric");
            if (typeZh == "妖精")
                return new TypeMoveInfo("月亮之力", 16f, new Color(1.0f, 0.65f, 0.86f), DamageDefOf.Psychic, null, 0f, "PKC_Proj_Fairy", "Sfx_Moonblast", "fairy");
            return new TypeMoveInfo("破坏光线", 15f, new Color(0.95f, 0.92f, 0.80f), DamageDefOf.Blunt, null, 0f, "PKC_Proj_Normal", "Sfx_Tackle", "impact");
        }

        public static void SpawnElementalImpactEffects(Map map, IntVec3 pos, TypeMoveInfo info)
        {
            if (map == null || !pos.InBounds(map) || info == null)
            {
                return;
            }
            Vector3 vpos = pos.ToVector3Shifted();
            string k = info.hitEffectKind;

            if (k == "fire")
            {
                FleckMaker.ThrowFireGlow(vpos, map, 1.5f);
                FleckMaker.ThrowSmoke(vpos, map, 1.3f);
                FleckMaker.ThrowMicroSparks(vpos, map);
            }
            else if (k == "water")
            {
                FleckMaker.WaterSplash(vpos, map, 1.8f, 2.2f);
                FleckMaker.ThrowDustPuffThick(vpos, map, 1.6f, new Color(0.45f, 0.82f, 1.0f));
            }
            else if (k == "electric")
            {
                FleckMaker.ThrowLightningGlow(vpos, map, 1.8f);
                FleckMaker.ThrowMicroSparks(vpos, map);
            }
            else if (k == "ice")
            {
                FleckMaker.ThrowDustPuffThick(vpos, map, 1.8f, new Color(0.70f, 0.95f, 1.0f));
                FleckMaker.ThrowLightningGlow(vpos, map, 1.2f);
            }
            else if (k == "grass")
            {
                FleckMaker.ThrowDustPuffThick(vpos, map, 1.7f, new Color(0.48f, 0.88f, 0.42f));
                FleckMaker.ThrowMetaPuff(vpos, map);
            }
            else if (k == "poison")
            {
                FleckMaker.ThrowDustPuffThick(vpos, map, 2.0f, new Color(0.72f, 0.35f, 0.85f));
                FleckMaker.ThrowSmoke(vpos, map, 1.2f);
            }
            else if (k == "earth")
            {
                FleckMaker.ThrowDustPuffThick(vpos, map, 2.1f, new Color(0.76f, 0.60f, 0.42f));
                FleckMaker.ThrowSmoke(vpos, map, 1.1f);
            }
            else if (k == "wind")
            {
                FleckMaker.ThrowAirPuffUp(vpos, map);
                FleckMaker.ThrowDustPuff(pos, map, 1.4f);
            }
            else if (k == "psychic" || k == "fairy" || k == "dragon")
            {
                FleckMaker.ThrowLightningGlow(vpos, map, 1.7f);
                FleckMaker.ThrowDustPuffThick(vpos, map, 1.5f, info.textColor);
            }
            else if (k == "ghost")
            {
                FleckMaker.ThrowSmoke(vpos, map, 1.6f);
                FleckMaker.ThrowDustPuffThick(vpos, map, 1.6f, new Color(0.45f, 0.35f, 0.68f));
            }
            else
            {
                FleckMaker.ThrowLightningGlow(vpos, map, 1.2f);
                FleckMaker.ThrowDustPuff(pos, map, 1.3f);
            }

            if (!string.IsNullOrEmpty(info.hitSoundDefName))
            {
                SoundDef sd = DefDatabase<SoundDef>.GetNamed(info.hitSoundDefName, false);
                if (sd != null)
                {
                    sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(pos, map, false), MaintenanceType.None));
                }
            }
        }
    }
}
