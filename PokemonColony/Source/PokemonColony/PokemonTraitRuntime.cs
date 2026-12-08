using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    /// <summary>
    /// 宝可梦特性统一实时制运行时引擎（全 314 特性覆盖，C# 5.0，线程安全只读映射）。
    /// 注：严格避免与 CompPokemon / Projectile_PokemonMove 既有数值乘区重复叠加。
    /// </summary>
    public static class PokemonTraitRuntime
    {
        private static readonly Dictionary<string, string> LegacyAliasMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "漂浮", "飘浮" },
            { "天然", "纯朴" },
            { "焦炭", "焦香之躯" },
            { "充电", "蓄电池" },
            { "坚硬", "结实" },
            { "蓄水", "储水" },
            { "乾燥皮肤", "干燥皮肤" },
            { "滤镜", "过滤" },
            { "干旱", "日照" },
            { "食火", "引火" }
        };

        private static readonly HashSet<string> CritImmuneDefAbilities = new HashSet<string>(StringComparer.Ordinal)
        {
            "战斗盔甲", "硬壳盔甲", "尾甲"
        };

        private static readonly HashSet<string> MoldBreakerAbilities = new HashSet<string>(StringComparer.Ordinal)
        {
            "破格", "涡轮火焰", "兆级电压", "菌丝之力"
        };

        private static readonly HashSet<string> StatDropImmuneAbilities = new HashSet<string>(StringComparer.Ordinal)
        {
            "恒净之躯", "白色烟雾", "金属防护", "黄金之躯", "洁净之盐", "怪力钳", "健壮胸肌", "花幕", "看门犬", "镜甲"
        };

        private static readonly HashSet<string> SoundMoveNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "巨声", "爆音波", "虫鸣", "魅惑之声", "大声咆哮", "吵闹", "轮唱", "古老之歌",
            "回声", "破音", "泡影的咏叹调", "金属音", "刺耳声", "叫声", "吼叫", "灭亡之歌",
            "唱歌", "超音波", "草笛", "喋喋不休", "鳞片噪音", "异次元猛攻", "闪亮之音",
            "灵魂烈焰"
        };

        private static readonly HashSet<string> WindMoveNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "暴风", "起风", "空气斩", "空气利刃", "热风", "暴风雪", "冰冻之风", "妖精之风",
            "银色旋风", "奇异之风", "顺风", "吹飞", "沙尘暴", "花瓣舞", "枯叶风暴"
        };

        private static readonly HashSet<string> BallOrBombMoveNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "暗影球", "能量球", "波导弹", "污泥炸弹", "种子炸弹", "气合弹", "章鱼桶炮",
            "破坏光线", "加农光炮", "蛋蛋炸弹", "磁铁炸弹", "泥巴炸弹", "焦油射击",
            "种子机关枪", "岩石炮", "冰锥", "水炮", "精神强念", "气象球", "青草搅拌器",
            "花粉团", "烈焰弹", "酸性炸弹", "火焰弹"
        };

        /// <summary>
        /// 统一规范化特性中文名（兼容旧存档与旧代码别名，纯只读零分配，线程安全）。
        /// </summary>
        public static string NormalizeAbilityName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "";
            }
            string mapped;
            if (LegacyAliasMap.TryGetValue(raw, out mapped))
            {
                return mapped;
            }
            return raw;
        }

        public static bool IsMoldBreaker(string atkAb)
        {
            return !string.IsNullOrEmpty(atkAb) && MoldBreakerAbilities.Contains(atkAb);
        }

        public static bool IsFloatingTrait(string ab)
        {
            ab = NormalizeAbilityName(ab);
            return ab == "飘浮" || ab == "鳗鳗高升";
        }

        public static bool IsRecoilImmune(string ab)
        {
            ab = NormalizeAbilityName(ab);
            return ab == "魔法防守" || ab == "坚硬脑袋";
        }

        public static bool IsKnockbackImmune(Pawn p)
        {
            string ab = GetAb(p);
            return ab == "黏着" || ab == "吸盘";
        }

        public static bool IsWeatherSuppressed(Map map, Pawn attacker, Pawn defender)
        {
            string a = GetAb(attacker);
            string d = GetAb(defender);
            if (a == "气闸" || a == "无关天气" || d == "气闸" || d == "无关天气")
            {
                return true;
            }
            if (map != null && map.mapPawns != null)
            {
                IReadOnlyList<Pawn> list = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < list.Count; i++)
                {
                    Pawn p = list[i];
                    if (p == null || p.Dead) continue;
                    string pa = GetAb(p);
                    if (pa == "气闸" || pa == "无关天气") return true;
                }
            }
            return false;
        }

        private static string GetAb(Pawn p)
        {
            CompPokemon cp = p != null ? p.TryGetComp<CompPokemon>() : null;
            return cp != null ? NormalizeAbilityName(cp.GetEffectiveAbilityName(p)) : "";
        }

        public static bool IsGroundedImmune(Pawn defender, CompPokemon defComp, string defAb, string atkAb, string moveType)
        {
            if (moveType != "地面" || defender == null)
            {
                return false;
            }
            if (defComp != null && defComp.IsAirBalloonActive())
            {
                return true;
            }
            if (HasStatus(defender, PokemonDefOf.PKC_LevitateBuff))
            {
                return true;
            }
            if (defComp != null && string.Equals(defComp.activeSpecialForm, "giratina_origin", StringComparison.Ordinal))
            {
                return true;
            }
            if (IsMoldBreaker(atkAb))
            {
                return false;
            }
            return IsFloatingTrait(defAb) || defAb == "食土";
        }

        public static bool IsSoundMove(string moveName)
        {
            if (string.IsNullOrEmpty(moveName)) return false;
            if (SoundMoveNames.Contains(moveName)) return true;
            return moveName.IndexOf("音", StringComparison.Ordinal) >= 0
                || moveName.IndexOf("吼", StringComparison.Ordinal) >= 0
                || moveName.IndexOf("鸣", StringComparison.Ordinal) >= 0
                || moveName.IndexOf("歌", StringComparison.Ordinal) >= 0;
        }

        public static bool IsWindMove(string moveName)
        {
            if (string.IsNullOrEmpty(moveName)) return false;
            return WindMoveNames.Contains(moveName) || moveName.IndexOf("风", StringComparison.Ordinal) >= 0;
        }

        public static bool HasStatus(Pawn p, HediffDef hd)
        {
            return p != null && hd != null && p.health != null && p.health.hediffSet != null
                && p.health.hediffSet.GetFirstHediffOfDef(hd) != null;
        }

        public static bool HasAnyMajorBadStatus(Pawn p)
        {
            if (p == null || p.health == null || p.health.hediffSet == null) return false;
            return HasStatus(p, PokemonDefOf.PKC_Paralysis)
                || HasStatus(p, PokemonDefOf.PKC_SporeSleep)
                || HasStatus(p, PokemonDefOf.PKC_ElementBurn)
                || HasStatus(p, PokemonDefOf.PKC_FrostChill)
                || HasStatus(p, PokemonDefOf.PKC_BadlyPoisoned)
                || HasStatus(p, HediffDefOf.ToxicBuildup);
        }

        private static bool HasAnyPositiveBuff(Pawn p)
        {
            if (p == null || p.health == null || p.health.hediffSet == null) return false;
            return HasStatus(p, PokemonDefOf.PKC_SwordsDanceBuff)
                || HasStatus(p, PokemonDefOf.PKC_CalmMindBuff)
                || HasStatus(p, PokemonDefOf.PKC_DragonDanceBuff)
                || HasStatus(p, PokemonDefOf.PKC_IronDefenseBuff)
                || HasStatus(p, PokemonDefOf.PKC_SpAtkUp)
                || HasStatus(p, PokemonDefOf.PKC_SpDefUp)
                || HasStatus(p, PokemonDefOf.PKC_SpeedUp);
        }

        /// <summary>
        /// 拓展属性/特性免疫判断（飘浮/食土/焦香之躯/防弹/隔音/乘风/风力发电/神奇守护等）。
        /// </summary>
        public static bool CheckMoveImmunity(
            Pawn attacker,
            Pawn defender,
            CompPokemon defComp,
            string atkAb,
            string defAb,
            string moveType,
            string moveName,
            float effectiveness,
            out string immunityNote)
        {
            immunityNote = "";
            if (defender == null || defender.Dead) return false;
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);
            bool ignoreDef = IsMoldBreaker(atkAb);

            if (IsGroundedImmune(defender, defComp, defAb, atkAb, moveType))
            {
                if (defAb == "食土")
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(defender, 16f);
                    immunityNote = "食土吸地";
                }
                else
                {
                    immunityNote = IsFloatingTrait(defAb) ? "飘浮免地" : "浮空免地";
                }
                return true;
            }

            if (!ignoreDef)
            {
                if (moveType == "火" && (defAb == "引火" || defAb == "始源之海" || defAb == "焦香之躯"))
                {
                    if (defAb == "引火" && PokemonDefOf.PKC_FlashFireBoost != null && !HasStatus(defender, PokemonDefOf.PKC_FlashFireBoost))
                    {
                        defender.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_FlashFireBoost, defender, null), null, null, null);
                        immunityNote = "引火炽燃";
                    }
                    else if (defAb == "焦香之躯")
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_IronDefenseBuff");
                        immunityNote = "焦香之躯·铁壁";
                    }
                    else
                    {
                        immunityNote = defAb == "始源之海" ? "始源蒸发" : "引火免伤";
                    }
                    return true;
                }

                if (moveType == "水" && (defAb == "储水" || defAb == "引水" || defAb == "干燥皮肤" || defAb == "终结之地"))
                {
                    if (defAb == "引水")
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SpAtkUp");
                        immunityNote = "引水激增";
                    }
                    else if (defAb == "储水" || defAb == "干燥皮肤")
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(defender, 15f);
                        immunityNote = defAb + "回血";
                    }
                    else
                    {
                        immunityNote = "终结蒸发";
                    }
                    return true;
                }

                if (moveType == "电" && (defAb == "蓄电" || defAb == "避雷针" || defAb == "电气引擎"))
                {
                    if (defAb == "避雷针")
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SpAtkUp");
                        immunityNote = "避雷针激增";
                    }
                    else if (defAb == "电气引擎")
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SpeedUp");
                        immunityNote = "电驱提速";
                    }
                    else
                    {
                        Projectile_PokemonMove.HealPawnWoundsStatic(defender, 15f);
                        immunityNote = "蓄电充能";
                    }
                    return true;
                }

                if (moveType == "草" && defAb == "食草")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SwordsDanceBuff");
                    immunityNote = "食草猛进";
                    return true;
                }

                if (defAb == "隔音" && IsSoundMove(moveName))
                {
                    immunityNote = "隔音免疫";
                    return true;
                }

                if (defAb == "防弹" && !string.IsNullOrEmpty(moveName) && BallOrBombMoveNames.Contains(moveName))
                {
                    immunityNote = "防弹格挡";
                    return true;
                }

                if ((defAb == "乘风" || defAb == "风力发电") && IsWindMove(moveName))
                {
                    if (defAb == "乘风")
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SwordsDanceBuff");
                        immunityNote = "乘风而起";
                    }
                    else
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(defender, "PKC_SpAtkUp");
                        immunityNote = "风电充能";
                    }
                    return true;
                }

                if (defAb == "神奇守护" && effectiveness < 1.85f && effectiveness > 0.0f)
                {
                    immunityNote = "神奇守护免伤";
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 判定状态/削弱是否被防御或进攻特性拦截/反弹/穿透（含锐利目光/黏着/吸盘/腐蚀穿免疫）。
        /// </summary>
        public static bool IsStatusBlockedByTrait(Pawn target, string statusDefName, Pawn attacker, out string reason)
        {
            reason = "";
            if (target == null || target.Dead || string.IsNullOrEmpty(statusDefName)) return false;

            if (HasStatus(target, PokemonDefOf.PKC_SafeguardAura))
            {
                reason = "神秘结界·免疫异常";
                return true;
            }

            CompPokemon cp = target.TryGetComp<CompPokemon>();
            if (cp == null) return false;
            string ab = NormalizeAbilityName(cp.GetEffectiveAbilityName(target));
            string atkAb = attacker != null ? GetAb(attacker) : "";

            bool isStatDown = string.Equals(statusDefName, "PKC_Intimidated", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_SpAtkDown", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_DefDown", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_SpDefDown", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_EntryHazardDebuff", StringComparison.Ordinal);

            bool isSleep = string.Equals(statusDefName, "PKC_SporeSleep", StringComparison.Ordinal);
            bool isBurn = string.Equals(statusDefName, "PKC_ElementBurn", StringComparison.Ordinal);
            bool isPara = string.Equals(statusDefName, "PKC_Paralysis", StringComparison.Ordinal);
            bool isPoison = string.Equals(statusDefName, "PKC_BadlyPoisoned", StringComparison.Ordinal)
                || string.Equals(statusDefName, "ToxicBuildup", StringComparison.Ordinal);
            bool isFreeze = string.Equals(statusDefName, "PKC_FrostChill", StringComparison.Ordinal);
            bool isDaze = string.Equals(statusDefName, "PKC_BlindDaze", StringComparison.Ordinal);
            bool isTauntOrDaze = string.Equals(statusDefName, "PKC_Taunted", StringComparison.Ordinal) || isDaze;
            bool isSnare = string.Equals(statusDefName, "PKC_RootSnare", StringComparison.Ordinal);

            if (isPoison && atkAb == "腐蚀")
            {
                return false;
            }

            if (ab == "黄金之躯" || ab == "洁净之盐")
            {
                if (isStatDown || isSleep || isBurn || isPara || isPoison || isFreeze || isTauntOrDaze || isSnare)
                {
                    reason = ab + "·免疫";
                    return true;
                }
            }

            if (isDaze && ab == "锐利目光")
            {
                reason = "锐利目光·洞察失准";
                return true;
            }

            if (isStatDown && StatDropImmuneAbilities.Contains(ab))
            {
                if (ab == "看门犬" && attacker != null)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_SwordsDanceBuff");
                    reason = "看门犬·不降反升";
                    return true;
                }
                if (ab == "镜甲" && attacker != null && !attacker.Dead && attacker != target)
                {
                    HediffDef refHd = DefDatabase<HediffDef>.GetNamed(statusDefName, false);
                    if (refHd != null && !HasStatus(attacker, refHd))
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, statusDefName);
                        reason = "镜甲·反弹削弱";
                    }
                    else
                    {
                        reason = "镜甲·稳固";
                    }
                    return true;
                }
                reason = ab + "·稳固";
                return true;
            }

            if (isSleep && (ab == "不眠" || ab == "干劲" || ab == "绝对睡眠" || ab == "甜幕"))
            {
                reason = ab + "·清醒";
                return true;
            }
            if (isBurn && (ab == "水幕" || ab == "水泡" || ab == "热交换"))
            {
                if (ab == "热交换")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_SwordsDanceBuff");
                    reason = "热交换·激升";
                    return true;
                }
                reason = ab + "·阻燃";
                return true;
            }
            if (isPara && ab == "柔软")
            {
                reason = "柔软·免麻";
                return true;
            }
            if (isPoison && (ab == "免疫" || ab == "粉彩护幕"))
            {
                reason = ab + "·免疫中毒";
                return true;
            }
            if (isFreeze && ab == "熔岩铠甲")
            {
                reason = "熔岩铠甲·抗寒";
                return true;
            }
            if (isTauntOrDaze && (ab == "我行我素" || ab == "迟钝" || ab == "芳香幕"))
            {
                reason = ab + "·专注";
                return true;
            }
            if (isSnare && (ab == "逃跑" || ab == "黏着" || ab == "吸盘"))
            {
                if (ab == "逃跑")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_SpeedUp");
                    reason = "逃跑·极速脱身";
                }
                else
                {
                    reason = ab + "·稳住下盘";
                }
                return true;
            }
            if ((ab == "叶子防守" || ab == "防尘" || ab == "湿润之躯" || ab == "花幕")
                && target.Map != null && (isSleep || isBurn || isPara || isPoison || isFreeze))
            {
                bool sunny = target.Map.weatherManager != null && target.Map.weatherManager.curWeather != null
                    && target.Map.weatherManager.curWeather.rainRate < 0.05f && GenLocalDate.HourInteger(target.Map) >= 7 && GenLocalDate.HourInteger(target.Map) <= 18;
                bool rainy = target.Map.weatherManager != null && target.Map.weatherManager.curWeather != null
                    && target.Map.weatherManager.curWeather.rainRate > 0.05f;
                if ((ab == "叶子防守" && sunny) || (ab == "湿润之躯" && rainy) || ab == "防尘" || ab == "花幕")
                {
                    reason = ab + "·护盾";
                    return true;
                }
            }
            if (ab == "魔法镜" && !isStatDown && (isSleep || isPara || isPoison || isBurn || isTauntOrDaze || isSnare)
                && attacker != null && !attacker.Dead && attacker != target)
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, statusDefName);
                reason = "魔法镜·反射!";
                return true;
            }

            return false;
        }

        /// <summary>
        /// 进攻端补全未接通的特性输出倍率（严格剔除已在 CompPokemon/ComputeMoveDamage 计算的特性）。
        /// </summary>
        public static float GetAttackDamageMultiplier(
            Pawn attacker,
            Pawn defender,
            string atkAb,
            string defAb,
            string moveType,
            string moveName,
            bool isPhysical,
            float recoilRatio)
        {
            float mult = 1.0f;
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);
            string mn = moveName ?? "";

            if (atkAb == "舍身" && recoilRatio > 0f) mult *= 1.22f;
            else if (atkAb == "钢能力者" && moveType == "钢") mult *= 1.32f;
            else if (atkAb == "电晶体" && moveType == "电") mult *= 1.32f;
            else if (atkAb == "龙颚" && moveType == "龙") mult *= 1.32f;
            else if (atkAb == "搬岩" && moveType == "岩石") mult *= 1.30f;
            else if (atkAb == "庞克摇滚" && IsSoundMove(mn)) mult *= 1.30f;
            else if (atkAb == "湿润之声" && !isPhysical && IsSoundMove(mn)) mult *= 1.22f;
            else if ((atkAb == "一般皮肤" || atkAb == "般皮肤") && moveType == "一般") mult *= 1.22f;
            else if (atkAb == "活力" && isPhysical) mult *= 1.26f;
            else if (atkAb == "水泡" && moveType == "水") mult *= 1.50f;
            else if (atkAb == "灾祸之玉" && !isPhysical) mult *= 1.25f;
            else if (atkAb == "重金属" && isPhysical) mult *= 1.12f;
            else if (atkAb == "斗争心") mult *= 1.14f;
            else if (atkAb == "单纯" && HasAnyPositiveBuff(attacker)) mult *= 1.15f;
            else if ((atkAb == "螺旋尾鳍" || atkAb == "坚毅") && defender != null
                && (HasStatus(defender, PokemonDefOf.PKC_ReflectWall) || HasStatus(defender, PokemonDefOf.PKC_Taunted)))
            {
                mult *= 1.18f;
            }
            else if (atkAb == "变色" || atkAb == "拟态" || atkAb == "变身者" || atkAb == "幻觉"
                || atkAb == "ＡＲ系统" || atkAb == "太晶变形")
            {
                mult *= 1.10f;
            }
            else if (atkAb == "沙之力" && (moveType == "地面" || moveType == "岩石" || moveType == "钢")
                && attacker != null && attacker.Map != null && attacker.Map.weatherManager != null && attacker.Map.weatherManager.curWeather != null
                && (attacker.Map.weatherManager.curWeather.windSpeedFactor >= 1.2f
                    || attacker.Map.weatherManager.curWeather.defName.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                mult *= 1.28f;
            }
            else if (atkAb == "受热激升" && !isPhysical && HasStatus(attacker, PokemonDefOf.PKC_ElementBurn))
            {
                mult *= 1.42f;
            }
            else if (atkAb == "中毒激升" && isPhysical && (HasStatus(attacker, PokemonDefOf.PKC_BadlyPoisoned) || HasStatus(attacker, HediffDefOf.ToxicBuildup)))
            {
                mult *= 1.42f;
            }
            else if (atkAb == "分析" && defender != null && !defender.Dead && attacker != null
                && defender.Position.DistanceToSquared(attacker.Position) <= 18f)
            {
                mult *= 1.18f;
            }
            else if (atkAb == "蹲守" && defender != null && (HasStatus(defender, PokemonDefOf.PKC_RootSnare) || HasStatus(defender, PokemonDefOf.PKC_BlindDaze)))
            {
                mult *= 1.32f;
            }
            else if (atkAb == "暗黑气场" && moveType == "恶")
            {
                mult *= (defAb == "气场破坏") ? 0.80f : 1.25f;
            }
            else if (atkAb == "妖精气场" && moveType == "妖精")
            {
                mult *= (defAb == "气场破坏") ? 0.80f : 1.25f;
            }
            else if (atkAb == "慢出")
            {
                mult *= 1.22f;
            }
            else if (atkAb == "懒惰")
            {
                mult *= 1.15f;
            }
            else if (atkAb == "大将" && attacker != null && attacker.Map != null && attacker.Spawned)
            {
                if (attacker.Map.mapPawns.SpawnedPawnsInFaction(attacker.Faction).Count >= 3) mult *= 1.20f;
            }
            else if (atkAb == "软弱" && attacker != null && attacker.health != null && attacker.health.summaryHealth != null
                && attacker.health.summaryHealth.SummaryHealthPercent <= 0.48f)
            {
                mult *= 0.65f;
            }

            if (HasStatus(attacker, PokemonDefOf.PKC_SlowStart))
            {
                mult *= 0.68f;
            }

            // 队友光环增伤联动
            if (attacker != null && attacker.Map != null && attacker.Spawned)
            {
                IReadOnlyList<Pawn> allies = attacker.Map.mapPawns.SpawnedPawnsInFaction(attacker.Faction);
                if (allies != null)
                {
                    bool hasBattery = false;
                    bool hasVictory = false;
                    bool hasSteely = false;
                    bool hasPlus = false;
                    bool hasMinus = false;
                    bool hasPartnerCheer = false;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al.Dead || al.Downed) continue;
                        if (al.Position.DistanceToSquared(attacker.Position) > 81f) continue;
                        string alAb = GetAb(al);
                        if (alAb == "正电") hasPlus = true;
                        else if (alAb == "负电") hasMinus = true;
                        if (al == attacker) continue;
                        if (alAb == "蓄电池" || alAb == "化学之力") hasBattery = true;
                        else if (alAb == "胜利之星") hasVictory = true;
                        else if (alAb == "钢之意志" && moveType == "钢") hasSteely = true;
                        else if (alAb == "发号施令" || alAb == "同台共演" || alAb == "跟风" || alAb == "接球手" || alAb == "共生") hasPartnerCheer = true;
                    }
                    if (hasBattery && !isPhysical) mult *= 1.20f;
                    if (hasVictory) mult *= 1.10f;
                    if (hasSteely) mult *= 1.25f;
                    if (hasPlus && hasMinus && !isPhysical) mult *= 1.25f;
                    if (hasPartnerCheer) mult *= 1.10f;
                }
            }

            return mult;
        }

        public static void EvaluateCritModifiers(
            Pawn attacker,
            Pawn defender,
            string atkAb,
            string defAb,
            out float extraCritChance,
            out float critDamageMult)
        {
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);
            extraCritChance = 0f;
            critDamageMult = atkAb == "狙击手" ? 2.05f : 1.50f;

            if (!IsMoldBreaker(atkAb) && CritImmuneDefAbilities.Contains(defAb))
            {
                extraCritChance = -999f;
                return;
            }
            if (HasStatus(attacker, PokemonDefOf.PKC_CritFocus)) extraCritChance += 0.35f;
            if (atkAb == "超幸运") extraCritChance += 0.22f;
            if (atkAb == "不仁不义" && defender != null
                && (HasStatus(defender, PokemonDefOf.PKC_BadlyPoisoned) || HasStatus(defender, HediffDefOf.ToxicBuildup)))
            {
                extraCritChance += 1.00f;
            }
        }

        public static int AdjustHitCountByTrait(string atkAb, int maxHits, int rolledHits)
        {
            atkAb = NormalizeAbilityName(atkAb);
            if (atkAb == "连续攻击" && maxHits > 1)
            {
                return maxHits;
            }
            return rolledHits;
        }

        public static float GetSecondaryEffectChanceMult(string atkAb, string defAb)
        {
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);
            if (!IsMoldBreaker(atkAb) && (defAb == "鳞粉" || defAb == "洁净之盐")) return 0f;
            if (atkAb == "强行") return 0f;
            if (atkAb == "天恩") return 2.0f;
            return 1.0f;
        }

        /// <summary>
        /// 防守端补充减伤特性（含毛皮大衣/冰鳞粉/毛茸茸/草之毛皮/神奇鳞片/鲜艳之躯/女王的威严/心灵感应等）。
        /// </summary>
        public static float GetDefenseDamageMultiplier(
            Pawn attacker,
            Pawn defender,
            string atkAb,
            string defAb,
            string moveType,
            string moveName,
            string abilityDefName,
            bool isPhysical)
        {
            float mult = 1.0f;
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);

            if ((defAb == "心灵感应" || atkAb == "心灵感应") && attacker != null && defender != null
                && attacker != defender && !GenHostility.HostileTo(attacker, defender))
            {
                return 0f;
            }

            bool ignoreDef = IsMoldBreaker(atkAb);
            if (!ignoreDef)
            {
                if (defAb == "毛皮大衣" && isPhysical) mult *= 0.58f;
                else if (defAb == "冰鳞粉" && !isPhysical) mult *= 0.58f;
                else if (defAb == "毛茸茸")
                {
                    if (moveType == "火") mult *= 1.55f;
                    else if (isPhysical) mult *= 0.65f;
                }
                else if (defAb == "水泡" && moveType == "火") mult *= 0.50f;
                else if (defAb == "庞克摇滚" && IsSoundMove(moveName)) mult *= 0.50f;
                else if (defAb == "草之毛皮" && isPhysical && HasStatus(defender, PokemonDefOf.PKC_Terrain_Grassy)) mult *= 0.68f;
                else if (defAb == "神奇鳞片" && isPhysical && HasAnyMajorBadStatus(defender)) mult *= 0.68f;
                else if (defAb == "轻金属" || defAb == "笨拙") mult *= 0.92f;
                else if (defAb == "鲜艳之躯" || defAb == "女王的威严")
                {
                    bool isQuick = false;
                    if (!string.IsNullOrEmpty(abilityDefName))
                    {
                        AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(abilityDefName, false);
                        if (ad != null && ad.verbProperties != null && ad.verbProperties.warmupTime <= 0.15f) isQuick = true;
                    }
                    if (isQuick) mult *= 0.55f;
                    else mult *= 0.85f;
                }
                else if ((defAb == "多重鳞片" || defAb == "幻影防守")
                    && defender != null && defender.health != null && defender.health.summaryHealth != null
                    && defender.health.summaryHealth.SummaryHealthPercent >= 0.90f)
                {
                    mult *= 0.55f;
                }
            }

            // 友情防守光环
            if (defender != null && defender.Map != null && defender.Spawned)
            {
                IReadOnlyList<Pawn> allies = defender.Map.mapPawns.SpawnedPawnsInFaction(defender.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al == defender || al.Dead || al.Downed) continue;
                        if (al.Position.DistanceToSquared(defender.Position) > 64f) continue;
                        if (GetAb(al) == "友情防守")
                        {
                            mult *= 0.78f;
                            break;
                        }
                    }
                }
            }

            return mult;
        }

        public static float GetAccuracyMultiplier(Pawn attacker, CompPokemon atkComp, Pawn defender, bool isStatusMove)
        {
            float mult = 1.0f;
            string atkAb = atkComp != null ? NormalizeAbilityName(atkComp.GetEffectiveAbilityName(attacker)) : "";
            string defAb = defender != null ? GetAb(defender) : "";

            if (atkAb == "复眼") mult *= 1.30f;
            else if (atkAb == "锐利目光") mult *= 1.12f;
            else if (atkAb == "活力") mult *= 0.86f;
            else if (atkAb == "胜利之星") mult *= 1.15f;

            if (attacker != null && attacker.Map != null && attacker.Spawned)
            {
                IReadOnlyList<Pawn> allies = attacker.Map.mapPawns.SpawnedPawnsInFaction(attacker.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al.Dead || al.Downed || al.Position.DistanceToSquared(attacker.Position) > 64f) continue;
                        if (GetAb(al) == "发光")
                        {
                            mult *= 1.08f;
                            break;
                        }
                    }
                }
            }

            if (!IsMoldBreaker(atkAb))
            {
                if (defAb == "奇迹皮肤" && isStatusMove) mult *= 0.50f;
                else if (defAb == "蹒跚" && HasStatus(defender, PokemonDefOf.PKC_BlindDaze)) mult *= 0.70f;
            }

            return mult;
        }

        /// <summary>
        /// 实时制冷却调谐（瞬发突袭减冷却、疾风之翼/恶作剧之心/先行治疗提速、慢出/慢启动/敌对压迫感延迟）。
        /// </summary>
        public static float GetCooldownMultiplier(Pawn caster, CompPokemon cp, bool isQuickMove, bool isHealMove, string moveType, bool isStatusOnly)
        {
            float mult = isQuickMove ? 0.76f : 1.0f;
            if (cp == null || caster == null) return mult;

            string ab = NormalizeAbilityName(cp.GetEffectiveAbilityName(caster));
            if (ab == "轻装" && Find.TickManager.TicksGame < cp.unburdenUntilTick)
            {
                mult *= 0.75f;
            }
            else if (ab == "疾风之翼" && moveType == "飞行" && caster.health != null && caster.health.summaryHealth != null
                && caster.health.summaryHealth.SummaryHealthPercent >= 0.85f)
            {
                mult *= 0.72f;
            }
            else if (ab == "恶作剧之心" && isStatusOnly)
            {
                mult *= 0.75f;
            }
            else if (ab == "先行治疗" && isHealMove)
            {
                mult *= 0.70f;
            }
            else if (ab == "慢出")
            {
                mult *= 1.25f;
            }
            else if (ab == "懒惰")
            {
                mult *= 1.18f;
            }

            if (HasStatus(caster, PokemonDefOf.PKC_SlowStart))
            {
                mult *= 1.35f;
            }

            if (caster.Map != null && caster.Spawned)
            {
                IReadOnlyList<Pawn> allPawns = caster.Map.mapPawns.AllPawnsSpawned;
                if (allPawns != null)
                {
                    for (int i = 0; i < allPawns.Count; i++)
                    {
                        Pawn other = allPawns[i];
                        if (other == null || other == caster || other.Dead || other.Downed) continue;
                        if (!GenHostility.HostileTo(caster, other)) continue;
                        if (other.Position.DistanceToSquared(caster.Position) > 85f) continue;
                        if (GetAb(other) == "压迫感")
                        {
                            mult *= 1.28f;
                            break;
                        }
                    }
                }
            }

            return mult;
        }

        /// <summary>
        /// 受击后特性触发与近战接触反制（跳过远程兵器，并豁免远隔/魔法防守；含遇水凝固/愤怒穴位/电力转换/胆怯/毒满地/诱爆/飞出的内在物）。
        /// </summary>
        public static void OnPostDamageTaken(Pawn victim, CompPokemon defComp, Pawn attacker, float dmgAmount, bool isMeleeContact, DamageDef dmgDef)
        {
            if (victim == null || defComp == null) return;
            string ab = NormalizeAbilityName(defComp.GetEffectiveAbilityName(victim));
            Map map = victim.Map;

            if (!victim.Dead && dmgAmount >= 2.0f)
            {
                if (ab == "持久力" || ab == "遇水凝固")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_IronDefenseBuff");
                }
                else if (ab == "碎裂铠甲" && isMeleeContact)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                }
                else if (ab == "蒸汽机" && (dmgDef == DamageDefOf.Flame || dmgDef == DamageDefOf.Burn))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                }
                else if (ab == "电力转换")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpAtkUp");
                }
                else if (ab == "胆怯")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                }
                else if (ab == "愤怒穴位" && dmgAmount >= 15.0f)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SwordsDanceBuff");
                    if (map != null && victim.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "愤怒穴位·狂怒爆发!", new Color(1.0f, 0.35f, 0.30f), 2.1f);
                    }
                }
                else if (ab == "怒火冲天" && victim.health != null && victim.health.summaryHealth != null
                    && victim.health.summaryHealth.SummaryHealthPercent <= 0.50f)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpAtkUp");
                }
                else if (ab == "掉出种子" && map != null && victim.Spawned)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_RegenAura");
                }
            }

            // 危急脱离反应
            if (!victim.Dead && victim.health != null && victim.health.summaryHealth != null
                && victim.health.summaryHealth.SummaryHealthPercent <= 0.42f
                && (ab == "危险回避" || ab == "跃跃欲逃" || ab == "危险预知"))
            {
                if (!HasStatus(victim, PokemonDefOf.PKC_SpeedUp))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                    if (map != null && victim.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, ab + "·疾撤脱身!", new Color(0.65f, 0.95f, 1.0f), 2.0f);
                    }
                }
            }

            // 近战接触反制（跳过远隔与魔法防守）
            if (attacker != null && !attacker.Dead && attacker != victim && isMeleeContact)
            {
                string atkAb = GetAb(attacker);
                if (atkAb == "远隔" || atkAb == "魔法防守") return;

                if ((ab == "诱爆" || ab == "飞出的内在物") && (victim.Dead || victim.Downed) && atkAb != "湿气")
                {
                    DamageInfo burstDmg = new DamageInfo(DamageDefOf.Blunt, 12f, 0.2f, -1f, victim, null, null, DamageInfo.SourceCategory.ThingOrUnknown, attacker, false, false, QualityCategory.Normal, false, false);
                    attacker.TakeDamage(burstDmg);
                    if (map != null && attacker.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), map, ab + "·反爆重创!", new Color(1.0f, 0.50f, 0.32f), 2.1f);
                    }
                    return;
                }

                if (ab == "毒满地" && Rand.Chance(0.35f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_BadlyPoisoned");
                }
                else if (ab == "静电" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_Paralysis");
                }
                else if (ab == "火焰之躯" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_ElementBurn");
                }
                else if (ab == "毒刺" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "ToxicBuildup");
                }
                else if (ab == "孢子" && Rand.Chance(0.28f))
                {
                    float r = Rand.Value;
                    string sDef = r < 0.34f ? "PKC_Paralysis" : (r < 0.68f ? "PKC_SporeSleep" : "ToxicBuildup");
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, sDef);
                }
                else if (ab == "黏滑" || ab == "卷发" || ab == "棉絮" || ab == "吐沙")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_RootSnare");
                }
                else if ((ab == "迷人之躯" || ab == "木乃伊" || ab == "甩不掉的气味" || ab == "游魂") && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_BlindDaze");
                }
                else if (ab == "咒术之躯" && Rand.Chance(0.30f) && attacker.abilities != null)
                {
                    List<Ability> eabs = attacker.abilities.AllAbilitiesForReading;
                    if (eabs != null && eabs.Count > 0)
                    {
                        Ability pick = eabs[Rand.Range(0, eabs.Count)];
                        if (pick != null) pick.StartCooldown(360);
                        if (map != null && attacker.Position.InBounds(map))
                        {
                            MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), map, "咒术之躯·封锁冷却!", new Color(0.80f, 0.52f, 0.95f), 2.0f);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 打击命中后特质追加反馈（毒手/毒锁链/恶臭/毒傀儡/除障/顺手牵羊/魔术师/嘶鸣/魂心/灭亡之躯）。
        /// </summary>
        public static void OnDealDamagePost(Pawn attacker, CompPokemon atkComp, Pawn target, float totalDealt, bool isMelee)
        {
            if (attacker == null || attacker.Dead || target == null || atkComp == null || totalDealt <= 0f) return;
            string atkAb = NormalizeAbilityName(atkComp.GetEffectiveAbilityName(attacker));

            if (!target.Dead)
            {
                if (((atkAb == "毒手" && isMelee) || atkAb == "毒锁链") && Rand.Chance(0.28f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_BadlyPoisoned");
                }
                if (atkAb == "恶臭" && Rand.Chance(0.14f) && target.stances != null && target.stances.stagger != null)
                {
                    target.stances.stagger.StaggerFor(75);
                }
                if (atkAb == "毒傀儡" && HasStatus(target, PokemonDefOf.PKC_BadlyPoisoned))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_BlindDaze");
                }
                if (atkAb == "除障" && target.health != null && target.health.hediffSet != null)
                {
                    List<Hediff> ths = new List<Hediff>(target.health.hediffSet.hediffs);
                    for (int i = 0; i < ths.Count; i++)
                    {
                        Hediff h = ths[i];
                        if (h != null && ((PokemonDefOf.PKC_ReflectWall != null && h.def == PokemonDefOf.PKC_ReflectWall)
                            || (PokemonDefOf.PKC_LightScreenWall != null && h.def == PokemonDefOf.PKC_LightScreenWall)
                            || (PokemonDefOf.PKC_AuroraVeilWall != null && h.def == PokemonDefOf.PKC_AuroraVeilWall)))
                        {
                            target.health.RemoveHediff(h);
                        }
                    }
                }
                if ((atkAb == "顺手牵羊" || atkAb == "魔术师") && Rand.Chance(0.25f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_DefDown", attacker);
                }
            }

            if (target.Dead || target.Downed)
            {
                if (atkAb == "漆黑嘶鸣" || atkAb == "人马一体（黑马）")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_SpAtkUp");
                }
                else if (atkAb == "苍白嘶鸣" || atkAb == "人马一体（白马）")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_SwordsDanceBuff");
                }
                else if (atkAb == "魂心" || atkAb == "面影辉映")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_SpAtkUp");
                }
                else if (atkAb == "灭亡之躯" && isMelee)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_PerishCurse");
                }
            }
        }

        private static bool HasEnemyGasSuppression(Pawn pawn, Map map)
        {
            if (pawn == null || map == null || !pawn.Spawned) return false;
            IReadOnlyList<Pawn> list = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < list.Count; i++)
            {
                Pawn o = list[i];
                if (o == null || o == pawn || o.Dead || o.Downed || !GenHostility.HostileTo(pawn, o)) continue;
                if (o.Position.DistanceToSquared(pawn.Position) > 68f) continue;
                string oa = GetAb(o);
                if (oa == "化学变化气体" || oa == "紧张感") return true;
            }
            return false;
        }

        /// <summary>
        /// 周期脉动执行实时战斗与营地生态光环（全覆盖早起/飞毛腿/梦魇/怪药/款待/树果类/心情不定/预知梦/察觉/踩影/沙穴/磁力等）。
        /// </summary>
        public static void TickPeriodicAura(Pawn pawn, CompPokemon cp, int now)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null || cp == null) return;
            string ab = NormalizeAbilityName(cp.GetEffectiveAbilityName(pawn));
            Map map = pawn.Map;
            bool gasSuppressed = HasEnemyGasSuppression(pawn, map);

            if (!gasSuppressed && HasStatus(pawn, PokemonDefOf.PKC_RegenAura))
            {
                Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 2.2f);
            }

            bool inCombat = pawn.mindState != null && pawn.mindState.enemyTarget != null;
            if ((ab == "蜕皮" && Rand.Chance(0.32f)) || (ab == "自然回复" && !inCombat))
            {
                CureSingleNegStatus(pawn);
            }

            if (ab == "早起" && Rand.Chance(0.55f) && (HasStatus(pawn, PokemonDefOf.PKC_SporeSleep) || HasStatus(pawn, PokemonDefOf.PKC_RestSleep)))
            {
                CureSleepStatus(pawn);
            }

            if (ab == "飞毛腿" && HasAnyMajorBadStatus(pawn) && !HasStatus(pawn, PokemonDefOf.PKC_SpeedUp))
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, "PKC_SpeedUp");
            }

            if (ab == "慢启动" && inCombat && PokemonDefOf.PKC_SlowStart != null)
            {
                if (!HasStatus(pawn, PokemonDefOf.PKC_SlowStart) && now >= cp.nextSlowStartResetTick)
                {
                    pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SlowStart, pawn, null), null, null, null);
                    cp.nextSlowStartResetTick = now + 2400;
                    if (pawn.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(pawn.Position.ToVector3Shifted(), map, "慢启动·战前预热...", new Color(0.85f, 0.85f, 0.60f), 1.8f);
                    }
                }
            }

            if (inCombat && !gasSuppressed)
            {
                if ((ab == "预知梦" || ab == "察觉") && Rand.Chance(0.28f) && !HasStatus(pawn, PokemonDefOf.PKC_EvasionUp))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, "PKC_EvasionUp");
                }
                else if (ab == "心情不定" && Rand.Chance(0.40f))
                {
                    int mr = Rand.Range(0, 4);
                    string mDef = mr == 0 ? "PKC_SwordsDanceBuff" : (mr == 1 ? "PKC_SpAtkUp" : (mr == 2 ? "PKC_IronDefenseBuff" : "PKC_SpeedUp"));
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, mDef);
                }
            }

            if (ab == "梦魇" && inCombat)
            {
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 6.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn foe = tl[i] as Pawn;
                        if (foe == null || foe.Dead || !GenHostility.HostileTo(pawn, foe)) continue;
                        if (HasStatus(foe, PokemonDefOf.PKC_SporeSleep) || HasStatus(foe, PokemonDefOf.PKC_RestSleep))
                        {
                            foe.TakeDamage(new DamageInfo(DamageDefOf.Psychic, 4.0f, 0f, -1f, pawn, null, null, DamageInfo.SourceCategory.ThingOrUnknown, foe, false, false, QualityCategory.Normal, false, false));
                        }
                    }
                }
            }

            if ((ab == "踩影" || ab == "沙穴" || ab == "磁力") && PokemonDefOf.PKC_RootSnare != null)
            {
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 6.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn foe = tl[i] as Pawn;
                        if (foe == null || foe.Dead || foe.Downed || !GenHostility.HostileTo(pawn, foe)) continue;
                        CompPokemon fc = foe.TryGetComp<CompPokemon>();
                        string foeAb = fc != null ? NormalizeAbilityName(fc.GetEffectiveAbilityName(foe)) : "";
                        if (foeAb == "逃跑") continue;
                        if (ab == "沙穴" && (fc != null && (fc.HasType("飞行") || IsGroundedImmune(foe, fc, foeAb, ab, "地面")))) continue;
                        if (ab == "磁力")
                        {
                            bool isSteelOrMech = (foe.RaceProps != null && foe.RaceProps.IsMechanoid) || (fc != null && fc.HasType("钢"));
                            if (!isSteelOrMech) continue;
                        }
                        if (!HasStatus(foe, PokemonDefOf.PKC_RootSnare))
                        {
                            Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, "PKC_RootSnare");
                        }
                    }
                }
            }

            if ((ab == "治愈之心" || ab == "粉彩护幕" || ab == "怪药" || ab == "款待") && Rand.Chance(0.32f))
            {
                IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al == pawn || al.Dead || al.Position.DistanceToSquared(pawn.Position) > 36f) continue;
                        if (ab == "怪药" || ab == "款待") Projectile_PokemonMove.HealPawnWoundsStatic(al, 4.0f);
                        CureSingleNegStatus(al);
                    }
                }
            }

            if (ab == "甘露之蜜" && inCombat && Rand.Chance(0.35f))
            {
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 5.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = c.GetThingList(map);
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn foe = tl[i] as Pawn;
                        if (foe == null || foe.Dead || !GenHostility.HostileTo(pawn, foe)) continue;
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, "PKC_BlindDaze");
                    }
                }
            }

            if (!gasSuppressed && (ab == "收获" || ab == "反刍" || ab == "颊囊" || ab == "熟成" || ab == "贪吃鬼" || ab == "采蜜"))
            {
                if (pawn.health != null && pawn.health.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent < 0.78f && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.HealPawnWoundsStatic(pawn, 3.5f);
                }
                if (pawn.needs != null && pawn.needs.food != null && pawn.needs.food.CurLevelPercentage < 0.68f && Rand.Chance(0.18f))
                {
                    pawn.needs.food.CurLevel = Mathf.Min(1.0f, pawn.needs.food.CurLevel + 0.08f);
                }
            }

            if (ab == "捡球" && !inCombat && pawn.Faction == Faction.OfPlayer && Rand.Chance(0.06f))
            {
                cp.AddExperience(2, false);
            }
        }

        private static void CureSleepStatus(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) return;
            List<Hediff> hl = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                Hediff h = hl[i];
                if (h == null) continue;
                if ((PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                    || (PokemonDefOf.PKC_RestSleep != null && h.def == PokemonDefOf.PKC_RestSleep))
                {
                    p.health.RemoveHediff(h);
                }
            }
        }

        private static void CureSingleNegStatus(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) return;
            List<Hediff> hl = new List<Hediff>(p.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count; i++)
            {
                Hediff h = hl[i];
                if (h == null) continue;
                if ((PokemonDefOf.PKC_Paralysis != null && h.def == PokemonDefOf.PKC_Paralysis)
                    || (PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                    || (PokemonDefOf.PKC_ElementBurn != null && h.def == PokemonDefOf.PKC_ElementBurn)
                    || (PokemonDefOf.PKC_FrostChill != null && h.def == PokemonDefOf.PKC_FrostChill)
                    || (PokemonDefOf.PKC_BadlyPoisoned != null && h.def == PokemonDefOf.PKC_BadlyPoisoned)
                    || (PokemonDefOf.PKC_RootSnare != null && h.def == PokemonDefOf.PKC_RootSnare)
                    || (PokemonDefOf.PKC_BlindDaze != null && h.def == PokemonDefOf.PKC_BlindDaze)
                    || h.def == HediffDefOf.ToxicBuildup)
                {
                    p.health.RemoveHediff(h);
                    return;
                }
            }
        }
    }
}
