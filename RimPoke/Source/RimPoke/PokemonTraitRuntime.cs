using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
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
            { "食火", "引火" },
            { "AR系统", "ＡＲ系统" },
            { "零之变形", "全能变身" }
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

        // 排除 PKC_Ab_LunarDance（本 Mod 实现为 selfdestruct 自爆濒死招式，不能强制舞者被动自爆倒地）
        private static readonly HashSet<string> DanceMoveDefNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "PKC_Ab_SwordsDance", "PKC_Ab_DragonDance", "PKC_Ab_QuiverDance", "PKC_Ab_VictoryDance",
            "PKC_Ab_FieryDance", "PKC_Ab_PetalDance", "PKC_Ab_RevelationDance", "PKC_Ab_AquaStep",
            "PKC_Ab_FeatherDance", "PKC_Ab_TeeterDance", "PKC_Ab_ClangorousSoul"
        };

        private static readonly HashSet<string> SelfOnlyDanceMoveDefNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "PKC_Ab_SwordsDance", "PKC_Ab_DragonDance", "PKC_Ab_QuiverDance", "PKC_Ab_VictoryDance",
            "PKC_Ab_ClangorousSoul"
        };

        private static readonly HashSet<string> UntraceableAbilities = new HashSet<string>(StringComparer.Ordinal)
        {
            "复制", "奇幻变换", "多属性", "ＡＲ系统", "幻觉", "变身者", "画皮", "结冻头",
            "战斗切换", "群聚变形", "鱼群", "牵绊变身", "界限盾壳", "异兽提升", "古代活性",
            "夸克充能", "神奇守护", "花之礼", "阴晴不定", "全能变身", "发号施令", "太晶变形",
            "化学变化气体", "同步"
        };

        private static readonly HashSet<string> UnsuppressableByGasAbilities = new HashSet<string>(StringComparer.Ordinal)
        {
            "多属性", "ＡＲ系统", "画皮", "结冻头", "战斗切换", "群聚变形", "鱼群",
            "牵绊变身", "界限盾壳", "奇幻变换", "太晶变形", "全能变身", "化学变化气体",
            "强子引擎", "绯红脉动", "古代活性", "夸克充能"
        };

        private static bool IsDancerEchoExecuting = false;
        private static bool IsSynchronizePropagating = false;
        private static bool IsReactiveBurstExecuting = false;

        // 宝可梦招式伤害线程上下文（隔离 PostPreApplyDamage 重复减伤并传递真实物理/破格标记）
        [ThreadStatic]
        public static bool InPokemonMoveDamage;
        [ThreadStatic]
        public static bool CurrentMoveIsPhysical;
        [ThreadStatic]
        public static string CurrentMoveAttackerAb;
        [ThreadStatic]
        private static bool InGasLookup;

        // 化学变化气体地图级轻量缓存（主线程每 30 tick 刷新一次，无双弹瓦斯时 O(1) 返回）
        private static int CachedGasMapId = -1;
        private static int CachedGasTick = -9999;
        private static bool CachedGasPresent = false;

        /// <summary>
        /// 安全的同阵营已生成 Pawn 查询：野生无阵营（faction == null）直接返回 null，避免红字与 NRE。
        /// </summary>
        public static IReadOnlyList<Pawn> SafeGetFactionPawns(Map map, Faction faction)
        {
            if (map == null || faction == null || map.mapPawns == null) return null;
            return map.mapPawns.SpawnedPawnsInFaction(faction);
        }

        /// <summary>
        /// 判断两个单位是否属于同一个有效非空阵营（防止野生 null == null 误判为友军）。
        /// </summary>
        public static bool IsSameValidFaction(Pawn a, Pawn b)
        {
            return a != null && b != null && a.Faction != null && a.Faction == b.Faction;
        }

        public static bool IsAbilityUnsuppressableByGas(string ab)
        {
            return string.IsNullOrEmpty(ab) || UnsuppressableByGasAbilities.Contains(NormalizeAbilityName(ab));
        }

        /// <summary>
        /// 在宝可梦招式伤害上下文中执行 TakeDamage，支持嵌套安全恢复。
        /// </summary>
        public static void ApplyPokemonMoveDamage(Thing target, DamageInfo dinfo, bool isPhysical, string attackerAb)
        {
            if (target == null || target.Destroyed) return;
            bool prevIn = InPokemonMoveDamage;
            bool prevPhys = CurrentMoveIsPhysical;
            string prevAb = CurrentMoveAttackerAb;
            InPokemonMoveDamage = true;
            CurrentMoveIsPhysical = isPhysical;
            CurrentMoveAttackerAb = attackerAb ?? "";
            try
            {
                target.TakeDamage(dinfo);
            }
            finally
            {
                InPokemonMoveDamage = prevIn;
                CurrentMoveIsPhysical = prevPhys;
                CurrentMoveAttackerAb = prevAb;
            }
        }

        /// <summary>
        /// 统一解析招式最终属性（动态形态属性 + 湿润之声 + 一般皮肤 + 五大属性皮肤），并输出皮肤倍率（湿润之声与一般皮肤倍率在 GetAttackDamageMultiplier 结算，不重复叠加）。
        /// </summary>
        public static string ResolveEffectiveMoveType(
            Pawn attacker,
            CompPokemon atkComp,
            string abilityDefName,
            string moveName,
            string baseMoveType,
            out float skinMult)
        {
            skinMult = 1.0f;
            string t = string.IsNullOrEmpty(baseMoveType) ? "一般" : baseMoveType;
            if (atkComp == null) return t;

            t = PokemonFusionAndFormsHelper.ResolveDynamicMoveType(attacker, atkComp, abilityDefName, t);
            string atkAb = NormalizeAbilityName(atkComp.GetEffectiveAbilityName(attacker));
            if (atkAb == "湿润之声")
            {
                string checkName = moveName;
                if (string.IsNullOrEmpty(checkName) && !string.IsNullOrEmpty(abilityDefName))
                {
                    AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(abilityDefName, false);
                    if (ad != null) checkName = ad.label;
                }
                if (IsSoundMove(checkName))
                {
                    return "水";
                }
            }
            if ((atkAb == "一般皮肤" || atkAb == "般皮肤") && t != "星晶")
            {
                return "一般";
            }
            if (t == "一般")
            {
                if (atkAb == "妖精皮肤") { skinMult = 1.20f; return "妖精"; }
                if (atkAb == "飞行皮肤") { skinMult = 1.20f; return "飞行"; }
                if (atkAb == "冰冻皮肤") { skinMult = 1.20f; return "冰"; }
                if (atkAb == "电气皮肤") { skinMult = 1.20f; return "电"; }
                if (atkAb == "龙皮肤") { skinMult = 1.20f; return "龙"; }
            }
            return t;
        }

        /// <summary>
        /// 检查目标周围 8.5 格内是否存在敌对「紧张感 / 人马一体」压制树果食用。
        /// </summary>
        public static bool HasEnemyUnnerve(Pawn pawn, Map map)
        {
            if (pawn == null || map == null || !pawn.Spawned || !UnityData.IsInMainThread) return false;
            IReadOnlyList<Pawn> list = map.mapPawns.AllPawnsSpawned;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                Pawn o = list[i];
                if (o == null || o == pawn || o.Dead || o.Downed || !GenHostility.HostileTo(pawn, o)) continue;
                if (o.Position.DistanceToSquared(pawn.Position) > 72f) continue;
                string oa = GetAb(o);
                if (oa == "紧张感" || oa == "人马一体（黑马）" || oa == "人马一体（白马）") return true;
            }
            return false;
        }

        public static bool IsDanceMove(string abilityDefName)
        {
            return !string.IsNullOrEmpty(abilityDefName) && DanceMoveDefNames.Contains(abilityDefName);
        }

        public static bool IsElectricSurgeActive(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null) return false;
            if (HasEnemyGasSuppression(pawn, pawn.Map)) return false;
            if (HasStatus(pawn, PokemonDefOf.PKC_Terrain_Electric)) return true;
            if (IsWeatherSuppressed(pawn.Map, pawn, null)) return false;
            WeatherDef cw = pawn.Map.weatherManager != null ? pawn.Map.weatherManager.curWeather : null;
            return cw != null && cw.defName != null
                && cw.defName.IndexOf("Thunderstorm", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// 统一畏缩硬直入口：处理精神力免疫与不屈之心提速（均尊重化学变化气体压制）。
        /// </summary>
        public static bool TryApplyFlinch(Pawn target, int ticks, bool showFlinchText)
        {
            if (target == null || target.Dead || target.Downed || ticks <= 0) return false;
            if (target.stances == null || target.stances.stagger == null) return false;
            CompPokemon cp = target.TryGetComp<CompPokemon>();
            bool gasSuppressed = target.Spawned && target.Map != null && HasEnemyGasSuppression(target, target.Map);
            string ab = (!gasSuppressed && cp != null) ? NormalizeAbilityName(cp.GetEffectiveAbilityName(target)) : "";
            if (ab == "精神力")
            {
                if (showFlinchText && target.Spawned && target.Map != null && target.Position.InBounds(target.Map))
                {
                    MoteMaker.ThrowText(target.Position.ToVector3Shifted(), target.Map, "精神力·免疫畏缩!", new Color(0.72f, 0.90f, 1.0f), 1.9f);
                }
                return false;
            }
            target.stances.stagger.StaggerFor(ticks);
            if (showFlinchText && target.Spawned && target.Map != null && target.Position.InBounds(target.Map))
            {
                MoteMaker.ThrowText(target.Position.ToVector3Shifted(), target.Map, "畏缩硬直!", new Color(1.0f, 0.85f, 0.45f), 2.0f);
            }
            if (ab == "不屈之心" && cp != null && Find.TickManager != null)
            {
                int now = Find.TickManager.TicksGame;
                if (now >= cp.nextSteadfastTick)
                {
                    cp.nextSteadfastTick = now + 60;
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_SpeedUp");
                    if (target.Spawned && target.Map != null && target.Position.InBounds(target.Map))
                    {
                        MoteMaker.ThrowText(target.Position.ToVector3Shifted(), target.Map, "不屈之心·速度跃升!", new Color(0.55f, 0.95f, 1.0f), 2.1f);
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// 招式属性受击钩子（正义之心：恶属性伤害升物攻；碎裂铠甲：物理招式伤害降防提速；遇水凝固：水属性升防；蒸汽机：火/水属性提速）。
        /// </summary>
        public static void OnHitByElementalMove(Pawn attacker, Pawn victim, CompPokemon defComp, string moveType, bool isPhysical, float totalDealt)
        {
            if (victim == null || victim.Dead || victim.Downed || defComp == null || totalDealt <= 0f) return;
            if (victim.Spawned && victim.Map != null && HasEnemyGasSuppression(victim, victim.Map)) return;
            string defAb = NormalizeAbilityName(defComp.GetEffectiveAbilityName(victim));
            if (defAb == "正义之心" && moveType == "恶")
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SwordsDanceBuff");
                if (victim.Spawned && victim.Map != null && victim.Position.InBounds(victim.Map))
                {
                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), victim.Map, "正义之心·攻击提升!", new Color(0.55f, 0.92f, 1.0f), 2.1f);
                }
            }
            else if (defAb == "遇水凝固" && moveType == "水")
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_IronDefenseBuff");
                if (victim.Spawned && victim.Map != null && victim.Position.InBounds(victim.Map))
                {
                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), victim.Map, "遇水凝固·防御强化!", new Color(0.85f, 0.72f, 0.45f), 2.0f);
                }
            }
            else if (defAb == "蒸汽机" && (moveType == "火" || moveType == "水"))
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                if (victim.Spawned && victim.Map != null && victim.Position.InBounds(victim.Map))
                {
                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), victim.Map, "蒸汽机·极速增压!", new Color(1.0f, 0.72f, 0.42f), 2.0f);
                }
            }
            else if (defAb == "碎裂铠甲" && isPhysical && Find.TickManager != null)
            {
                int nowWa = Find.TickManager.TicksGame;
                if (nowWa >= defComp.nextWeakArmorTick)
                {
                    defComp.nextWeakArmorTick = nowWa + 60;
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_DefDown");
                }
            }
        }

        /// <summary>
        /// 同步特性：自身陷入中毒/麻痹/灼伤后，将其传染给施加者（带重入锁、化学变化气体与实际生效校验）。
        /// </summary>
        public static void TryPropagateSynchronize(Pawn victim, string statusDefName, Pawn attacker)
        {
            if (IsSynchronizePropagating || victim == null || victim.Dead || attacker == null || attacker.Dead || attacker == victim) return;
            if (!victim.Spawned || victim.Map == null || !attacker.Spawned || attacker.Map != victim.Map) return;
            if (HasEnemyGasSuppression(victim, victim.Map)) return;
            bool syncable = string.Equals(statusDefName, "PKC_Paralysis", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_ElementBurn", StringComparison.Ordinal)
                || string.Equals(statusDefName, "PKC_BadlyPoisoned", StringComparison.Ordinal)
                || string.Equals(statusDefName, "ToxicBuildup", StringComparison.Ordinal);
            if (!syncable) return;
            if (GetAb(victim) != "同步") return;

            HediffDef syncHd = DefDatabase<HediffDef>.GetNamed(statusDefName, false);
            if (syncHd == null) return;
            bool hadBefore = HasStatus(attacker, syncHd);
            float prevSev = 0f;
            if (hadBefore && syncHd == HediffDefOf.ToxicBuildup && attacker.health != null && attacker.health.hediffSet != null)
            {
                Hediff existingTox = attacker.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                if (existingTox != null) prevSev = existingTox.Severity;
            }

            IsSynchronizePropagating = true;
            try
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, statusDefName, victim);
                bool tookEffect = (!hadBefore && HasStatus(attacker, syncHd));
                if (!tookEffect && syncHd == HediffDefOf.ToxicBuildup && attacker.health != null && attacker.health.hediffSet != null)
                {
                    Hediff curTox = attacker.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                    if (curTox != null && curTox.Severity > prevSev + 0.01f) tookEffect = true;
                }
                if (tookEffect && victim.Position.InBounds(victim.Map))
                {
                    MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), victim.Map, "同步·异常传染!", new Color(0.88f, 0.62f, 1.0f), 2.1f);
                }
            }
            finally
            {
                IsSynchronizePropagating = false;
            }
        }

        private static Pawn FindNearestHostilePawn(Pawn self, float radius, bool requirePokemon)
        {
            if (self == null || !self.Spawned || self.Map == null) return null;
            float bestDistSq = radius * radius;
            Pawn best = null;
            IReadOnlyList<Pawn> all = self.Map.mapPawns.AllPawnsSpawned;
            if (all == null) return null;
            for (int i = 0; i < all.Count; i++)
            {
                Pawn o = all[i];
                if (o == null || o == self || o.Dead || o.Downed) continue;
                if (!GenHostility.HostileTo(self, o)) continue;
                if (requirePokemon && o.TryGetComp<CompPokemon>() == null) continue;
                float dsq = o.Position.DistanceToSquared(self.Position);
                if (dsq <= bestDistSq)
                {
                    bestDistSq = dsq;
                    best = o;
                }
            }
            return best;
        }

        /// <summary>
        /// 下载特性：比较对手物防与特防，对手物防较低则强化物攻，否则强化特攻。
        /// </summary>
        public static void TryTriggerDownload(Pawn pawn, CompPokemon cp, Pawn preferredTarget, int now)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null || cp == null) return;
            if (NormalizeAbilityName(cp.GetEffectiveAbilityName(pawn)) != "下载") return;
            if (HasEnemyGasSuppression(pawn, pawn.Map)) return;

            Map map = pawn.Map;
            Pawn target = preferredTarget;
            if (target == null || target.Dead || !target.Spawned || target.Map != map
                || !GenHostility.HostileTo(pawn, target)
                || target.Position.DistanceToSquared(pawn.Position) > 324f)
            {
                Pawn mt = pawn.mindState != null ? pawn.mindState.enemyTarget as Pawn : null;
                if (mt != null && !mt.Dead && mt.Spawned && mt.Map == map
                    && GenHostility.HostileTo(pawn, mt)
                    && mt.Position.DistanceToSquared(pawn.Position) <= 324f)
                {
                    target = mt;
                }
                else
                {
                    target = FindNearestHostilePawn(pawn, 14f, false);
                }
            }
            if (target == null || target.Dead)
            {
                cp.lastDownloadTargetId = -1;
                return;
            }
            if (target.thingIDNumber == cp.lastDownloadTargetId && now < cp.nextDownloadTick)
            {
                return;
            }

            cp.lastDownloadTargetId = target.thingIDNumber;
            cp.nextDownloadTick = now + 1800;

            float defVal;
            float spDefVal;
            CompPokemon targetCp = target.TryGetComp<CompPokemon>();
            if (targetCp != null)
            {
                defVal = targetCp.GetEffectiveDefensePowerScore(true, false);
                spDefVal = targetCp.GetEffectiveDefensePowerScore(false, false);
            }
            else
            {
                defVal = target.GetStatValue(StatDefOf.ArmorRating_Sharp, true);
                spDefVal = target.GetStatValue(StatDefOf.ArmorRating_Heat, true);
            }

            bool boostPhysical = defVal < spDefVal - 0.01f;
            Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, boostPhysical ? "PKC_SwordsDanceBuff" : "PKC_SpAtkUp");
            if (pawn.Position.InBounds(map))
            {
                MoteMaker.ThrowText(
                    pawn.Position.ToVector3Shifted(),
                    map,
                    boostPhysical ? "下载分析·物攻强化!" : "下载分析·特攻强化!",
                    boostPhysical ? new Color(1.0f, 0.62f, 0.35f) : new Color(0.55f, 0.88f, 1.0f),
                    2.1f
                );
            }
        }

        private static bool TryExtractTraceableAbility(Pawn pawn, Pawn candidate, Map map, out string tracedAb)
        {
            tracedAb = "";
            if (pawn == null || candidate == null || candidate == pawn || candidate.Dead || candidate.Downed || !candidate.Spawned || candidate.Map != map)
            {
                return false;
            }
            if (!GenHostility.HostileTo(pawn, candidate)) return false;
            if (candidate.Position.DistanceToSquared(pawn.Position) > 196f) return false;
            CompPokemon fc = candidate.TryGetComp<CompPokemon>();
            if (fc == null) return false;
            string foeAb = NormalizeAbilityName(fc.GetEffectiveAbilityName(candidate));
            if (string.IsNullOrEmpty(foeAb) || UntraceableAbilities.Contains(foeAb)) return false;
            tracedAb = foeAb;
            return true;
        }

        /// <summary>
        /// 复制特性：入战、首击前或 Mega 进化时复制 14 格内敌方宝可梦的可复制特性（持续 40 秒），无可用目标时临摹节奏提升特攻。
        /// </summary>
        public static void TryTriggerTrace(Pawn pawn, CompPokemon cp, int now)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null || cp == null) return;
            if (cp.GetRawEffectiveAbilityName(pawn) != "复制") return;
            Map map = pawn.Map;
            if (HasEnemyGasSuppression(pawn, map)) return;
            if (!string.IsNullOrEmpty(cp.tracedAbilityName) && now < cp.tracedAbilityUntilTick) return;

            string bestAb = "";
            Pawn enemyTarget = pawn.mindState != null ? pawn.mindState.enemyTarget as Pawn : null;
            if (!TryExtractTraceableAbility(pawn, enemyTarget, map, out bestAb))
            {
                IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
                if (all != null)
                {
                    float bestDistSq = 196f;
                    for (int i = 0; i < all.Count; i++)
                    {
                        Pawn o = all[i];
                        string candAb;
                        if (!TryExtractTraceableAbility(pawn, o, map, out candAb)) continue;
                        float dsq = o.Position.DistanceToSquared(pawn.Position);
                        if (dsq <= bestDistSq)
                        {
                            bestDistSq = dsq;
                            bestAb = candAb;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(bestAb))
            {
                cp.tracedAbilityName = bestAb;
                cp.tracedAbilityUntilTick = now + 2400;
                if (pawn.Position.InBounds(map))
                {
                    MoteMaker.ThrowText(
                        pawn.Position.ToVector3Shifted(),
                        map,
                        string.Format("复制·习得「{0}」!", bestAb),
                        new Color(0.78f, 0.65f, 1.0f),
                        2.2f
                    );
                }
                return;
            }

            // 面对人类/机械族或无任何可复制特性敌方时的兜底：临摹节奏提升特攻
            Pawn anyHostile = FindNearestHostilePawn(pawn, 14f, false);
            if (anyHostile != null && now >= cp.nextTraceFallbackTick)
            {
                cp.nextTraceFallbackTick = now + 2400;
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, "PKC_SpAtkUp");
                if (pawn.Position.InBounds(map))
                {
                    MoteMaker.ThrowText(pawn.Position.ToVector3Shifted(), map, "复制·节奏临摹(特攻↑)!", new Color(0.78f, 0.65f, 1.0f), 2.0f);
                }
            }
        }

        /// <summary>
        /// 供非玩家（敌方/野生）宝可梦在 CompTick 周期调用的轻量实时特性同步（复制 / 冲浪之尾）。
        /// </summary>
        public static void TickNonPlayerCombatTraits(Pawn pawn, CompPokemon cp, int now)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null || cp == null) return;
            bool gasSuppressed = HasEnemyGasSuppression(pawn, pawn.Map);
            string rawAb = cp.GetRawEffectiveAbilityName(pawn);
            if (rawAb == "复制" && !gasSuppressed)
            {
                bool hasThreat = (pawn.mindState != null && pawn.mindState.enemyTarget != null)
                    || FindNearestHostilePawn(pawn, 14f, false) != null;
                if (hasThreat)
                {
                    TryTriggerTrace(pawn, cp, now);
                }
                else if (!string.IsNullOrEmpty(cp.tracedAbilityName))
                {
                    cp.tracedAbilityName = "";
                    cp.tracedAbilityUntilTick = 0;
                }
            }
            string effAb = NormalizeAbilityName(cp.GetEffectiveAbilityName(pawn));
            if (effAb == "冲浪之尾" && IsElectricSurgeActive(pawn)
                && PokemonDefOf.PKC_SpeedUp != null && !HasStatus(pawn, PokemonDefOf.PKC_SpeedUp))
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(pawn, "PKC_SpeedUp");
            }
        }

        private static bool IsValidDancerTarget(Pawn dancer, Pawn candidate, Map map, float maxRangeSq, bool requireLos)
        {
            if (dancer == null || candidate == null || candidate == dancer || candidate.Dead || !candidate.Spawned || candidate.Map != map)
            {
                return false;
            }
            if (!GenHostility.HostileTo(dancer, candidate))
            {
                return false;
            }
            if (candidate.Position.DistanceToSquared(dancer.Position) > maxRangeSq)
            {
                return false;
            }
            if (requireLos && !GenSight.LineOfSight(dancer.Position, candidate.Position, map, true))
            {
                return false;
            }
            return true;
        }

        private static Pawn FindBestDancerHostileTarget(Pawn dancer, Map map, float maxRangeSq, bool requireLos)
        {
            if (dancer == null || !dancer.Spawned || map == null) return null;
            IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
            if (all == null) return null;
            float bestDistSq = maxRangeSq;
            Pawn best = null;
            for (int i = 0; i < all.Count; i++)
            {
                Pawn o = all[i];
                if (o == null || o == dancer || o.Dead || o.Downed || !o.Spawned || o.Map != map) continue;
                if (!GenHostility.HostileTo(dancer, o)) continue;
                float dsq = o.Position.DistanceToSquared(dancer.Position);
                if (dsq > bestDistSq) continue;
                if (requireLos && !GenSight.LineOfSight(dancer.Position, o.Position, map, true)) continue;
                bestDistSq = dsq;
                best = o;
            }
            return best;
        }

        /// <summary>
        /// 舞者特性：场上任意单位使出跳舞招式后，14 格内存活舞者宝可梦立即免费复刻该跳舞招式（带重入锁、射程/视线校验与 180 tick 冷却）。
        /// </summary>
        public static void TriggerDancerEchoes(Pawn origCaster, AbilityDef moveDef, LocalTargetInfo origTarget)
        {
            if (IsDancerEchoExecuting || origCaster == null || !origCaster.Spawned || origCaster.Map == null || moveDef == null) return;
            if (!IsDanceMove(moveDef.defName)) return;

            CompProperties_AbilityPokemonMove moveProps = null;
            if (moveDef.comps != null)
            {
                for (int ci = 0; ci < moveDef.comps.Count; ci++)
                {
                    CompProperties_AbilityPokemonMove mp = moveDef.comps[ci] as CompProperties_AbilityPokemonMove;
                    if (mp != null)
                    {
                        moveProps = mp;
                        break;
                    }
                }
            }
            if (moveProps != null && string.Equals(moveProps.specialBehavior, "selfdestruct", StringComparison.Ordinal))
            {
                return;
            }
            bool isStatusDance = moveProps != null && string.Equals(moveProps.moveCategory, "Status", StringComparison.Ordinal);

            Map map = origCaster.Map;
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            if (allPawns == null || allPawns.Count == 0) return;

            List<Pawn> dancers = null;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (p == null || p == origCaster || p.Dead || p.Downed || !p.Spawned) continue;
                if (p.Position.DistanceToSquared(origCaster.Position) > 196f) continue;
                if (HasStatus(p, PokemonDefOf.PKC_SporeSleep) || HasStatus(p, PokemonDefOf.PKC_RestSleep) || HasStatus(p, PokemonDefOf.PKC_FrostChill)) continue;
                if (isStatusDance && HasStatus(p, PokemonDefOf.PKC_Taunted)) continue;
                CompPokemon dcp = p.TryGetComp<CompPokemon>();
                if (dcp == null || NormalizeAbilityName(dcp.GetEffectiveAbilityName(p)) != "舞者") continue;
                if (isStatusDance && string.Equals(dcp.heldItemDefName, "PKC_AssaultVest", StringComparison.Ordinal)) continue;
                if (now < dcp.nextDancerEchoTick) continue;
                if (HasEnemyGasSuppression(p, map)) continue;
                if (dancers == null) dancers = new List<Pawn>();
                dancers.Add(p);
            }
            if (dancers == null || dancers.Count == 0) return;

            bool selfOnly = SelfOnlyDanceMoveDefNames.Contains(moveDef.defName);
            float maxRange = (moveDef.verbProperties != null && moveDef.verbProperties.range > 0f) ? moveDef.verbProperties.range : 16.9f;
            float maxRangeSq = maxRange * maxRange;
            bool requireLos = moveDef.verbProperties != null && moveDef.verbProperties.requireLineOfSight;

            IsDancerEchoExecuting = true;
            try
            {
                for (int i = 0; i < dancers.Count; i++)
                {
                    Pawn dancer = dancers[i];
                    if (dancer == null || dancer.Dead || dancer.Downed || !dancer.Spawned || dancer.Map != map) continue;
                    CompPokemon dcp = dancer.TryGetComp<CompPokemon>();
                    if (dcp == null) continue;

                    LocalTargetInfo echoTarget;
                    if (selfOnly)
                    {
                        echoTarget = new LocalTargetInfo(dancer);
                    }
                    else
                    {
                        Pawn tPawn = null;
                        if (IsValidDancerTarget(dancer, origCaster, map, maxRangeSq, requireLos))
                        {
                            tPawn = origCaster;
                        }
                        else if (origTarget.Pawn != null && IsValidDancerTarget(dancer, origTarget.Pawn, map, maxRangeSq, requireLos))
                        {
                            tPawn = origTarget.Pawn;
                        }
                        else if (dancer.mindState != null && dancer.mindState.enemyTarget is Pawn)
                        {
                            Pawn mt = (Pawn)dancer.mindState.enemyTarget;
                            if (IsValidDancerTarget(dancer, mt, map, maxRangeSq, requireLos)) tPawn = mt;
                        }
                        if (tPawn == null)
                        {
                            tPawn = FindBestDancerHostileTarget(dancer, map, maxRangeSq, requireLos);
                        }
                        if (tPawn == null) continue;
                        echoTarget = new LocalTargetInfo(tPawn);
                    }

                    try
                    {
                        Ability_PokemonMove echoAb = new Ability_PokemonMove(dancer, moveDef);
                        CompAbilityEffect_PokemonMove eff = echoAb.CompOfType<CompAbilityEffect_PokemonMove>();
                        if (eff == null) continue;

                        dcp.nextDancerEchoTick = now + 180;
                        dcp.TriggerJoyAnim(0.45f);
                        if (dancer.Position.InBounds(map))
                        {
                            MoteMaker.ThrowText(dancer.Position.ToVector3Shifted(), map, "舞者连锁·" + moveDef.label + "!", new Color(1.0f, 0.72f, 0.88f), 2.1f);
                        }
                        eff.Apply(echoTarget, echoTarget);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning("[RimPoke] Dancer echo failed for " + moveDef.defName + ": " + ex.Message);
                    }
                }
            }
            finally
            {
                IsDancerEchoExecuting = false;
            }
        }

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
            if (IsMoldBreaker(atkAb))
            {
                return false;
            }
            if (defComp != null && string.Equals(defComp.activeSpecialForm, "giratina_origin", StringComparison.Ordinal))
            {
                return true;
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
                    if (defAb == "引火" && PokemonDefOf.PKC_FlashFireBoost != null && defender.health != null && !HasStatus(defender, PokemonDefOf.PKC_FlashFireBoost))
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
        /// 只读免疫判定（供 AI 评分选招使用，绝不触发回血、加 Buff 等副作用）。
        /// </summary>
        public static bool IsMoveImmuneReadOnly(
            Pawn defender,
            CompPokemon defComp,
            string atkAb,
            string defAb,
            string moveType,
            string moveName,
            float effectiveness)
        {
            if (defender == null || defender.Dead) return false;
            atkAb = NormalizeAbilityName(atkAb);
            defAb = NormalizeAbilityName(defAb);
            bool ignoreDef = IsMoldBreaker(atkAb);

            if (IsGroundedImmune(defender, defComp, defAb, atkAb, moveType))
            {
                return true;
            }
            if (!ignoreDef)
            {
                if (moveType == "火" && (defAb == "引火" || defAb == "始源之海" || defAb == "焦香之躯")) return true;
                if (moveType == "水" && (defAb == "储水" || defAb == "引水" || defAb == "干燥皮肤" || defAb == "终结之地")) return true;
                if (moveType == "电" && (defAb == "蓄电" || defAb == "避雷针" || defAb == "电气引擎")) return true;
                if (moveType == "草" && defAb == "食草") return true;
                if (defAb == "隔音" && IsSoundMove(moveName)) return true;
                if (defAb == "防弹" && !string.IsNullOrEmpty(moveName) && BallOrBombMoveNames.Contains(moveName)) return true;
                if ((defAb == "乘风" || defAb == "风力发电") && IsWindMove(moveName)) return true;
                if (defAb == "神奇守护" && effectiveness < 1.85f && effectiveness > 0.0f) return true;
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
            bool isLeech = string.Equals(statusDefName, "PKC_LeechSeeded", StringComparison.Ordinal);

            // 神秘守护/幸运咒语：仅拦截明确负面异常状态，严禁拦截正面增益与自我睡觉(PKC_RestSleep)
            if ((isSleep || isBurn || isPara || isPoison || isFreeze || isTauntOrDaze || isSnare || isLeech)
                && HasStatus(target, PokemonDefOf.PKC_SafeguardAura))
            {
                reason = "神秘结界·免疫异常";
                return true;
            }

            CompPokemon cp = target.TryGetComp<CompPokemon>();
            if (cp == null) return false;
            string ab = NormalizeAbilityName(cp.GetEffectiveAbilityName(target));
            string atkAb = attacker != null ? GetAb(attacker) : "";

            if (isPoison && atkAb == "腐蚀")
            {
                return false;
            }

            // 破格系（含菌丝之力）：施放变化招式与附带异常时不受对手特性妨碍（神秘结界已在上方优先结算，不穿透结界）
            if (IsMoldBreaker(atkAb))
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

            if (isDaze && (ab == "锐利目光" || ab == "发光"))
            {
                reason = ab + "·洞察失准";
                return true;
            }

            // 花幕光环：8 格内存在花幕友军（或草系自身携带花幕）时，保护草属性友军免疫异常状态与能力降低
            if ((isStatDown || isSleep || isBurn || isPara || isPoison || isFreeze)
                && cp.HasType("草") && target.Map != null && target.Spawned && target.Faction != null)
            {
                IReadOnlyList<Pawn> alliesFv = SafeGetFactionPawns(target.Map, target.Faction);
                if (alliesFv != null)
                {
                    for (int i = 0; i < alliesFv.Count; i++)
                    {
                        Pawn al = alliesFv[i];
                        if (al == null || al.Dead || al.Downed) continue;
                        if (al.Position.DistanceToSquared(target.Position) > 64f) continue;
                        if (GetAb(al) == "花幕" && !HasEnemyGasSuppression(al, target.Map))
                        {
                            reason = "花幕·草系护佑";
                            return true;
                        }
                    }
                }
            }

            if (isStatDown && StatDropImmuneAbilities.Contains(ab) && (ab != "花幕" || cp.HasType("草")))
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

            if (isSleep)
            {
                if (ab == "不眠" || ab == "干劲" || ab == "绝对睡眠" || ab == "甜幕")
                {
                    reason = ab + "·清醒";
                    return true;
                }
                if (target.Map != null && target.Spawned && target.Faction != null)
                {
                    IReadOnlyList<Pawn> alliesSv = SafeGetFactionPawns(target.Map, target.Faction);
                    if (alliesSv != null)
                    {
                        for (int i = 0; i < alliesSv.Count; i++)
                        {
                            Pawn al = alliesSv[i];
                            if (al == null || al == target || al.Dead || al.Downed) continue;
                            if (al.Position.DistanceToSquared(target.Position) > 64f) continue;
                            if (GetAb(al) == "甜幕" && !HasEnemyGasSuppression(al, target.Map))
                            {
                                reason = "甜幕·友军清醒";
                                return true;
                            }
                        }
                    }
                }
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
                bool wSuppressed = IsWeatherSuppressed(target.Map, target, attacker);
                bool sunny = !wSuppressed && target.Map.weatherManager != null && target.Map.weatherManager.curWeather != null
                    && target.Map.weatherManager.curWeather.rainRate < 0.05f && GenLocalDate.HourInteger(target.Map) >= 7 && GenLocalDate.HourInteger(target.Map) <= 18;
                bool rainy = !wSuppressed && target.Map.weatherManager != null && target.Map.weatherManager.curWeather != null
                    && target.Map.weatherManager.curWeather.rainRate > 0.05f;
                if ((ab == "叶子防守" && sunny) || (ab == "湿润之躯" && rainy) || ab == "防尘" || (ab == "花幕" && cp.HasType("草")))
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
            else if (atkAb == "湿润之声" && IsSoundMove(mn)) mult *= 1.22f;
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
            else if (atkAb == "不挠之剑" && isPhysical)
            {
                mult *= 1.25f;
            }
            else if (atkAb == "绯红脉动" && isPhysical)
            {
                bool sunPulse = attacker != null && attacker.Map != null && !IsWeatherSuppressed(attacker.Map, attacker, defender)
                    && ((attacker.Map.weatherManager != null && attacker.Map.weatherManager.curWeather != null
                        && attacker.Map.weatherManager.curWeather.rainRate < 0.05f
                        && attacker.Map.weatherManager.curWeather.snowRate < 0.05f
                        && GenLocalDate.HourInteger(attacker.Map) >= 7 && GenLocalDate.HourInteger(attacker.Map) <= 18)
                        || (attacker.Spawned && attacker.Position.GetTemperature(attacker.Map) >= 26f));
                mult *= sunPulse ? 1.30f : 1.12f;
            }
            else if (atkAb == "沙之力" && (moveType == "地面" || moveType == "岩石" || moveType == "钢")
                && attacker != null && attacker.Map != null && !IsWeatherSuppressed(attacker.Map, attacker, defender)
                && attacker.Map.weatherManager != null && attacker.Map.weatherManager.curWeather != null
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
                IReadOnlyList<Pawn> overlordAllies = SafeGetFactionPawns(attacker.Map, attacker.Faction);
                if (overlordAllies != null && overlordAllies.Count >= 3) mult *= 1.20f;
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
                IReadOnlyList<Pawn> allies = SafeGetFactionPawns(attacker.Map, attacker.Faction);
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
                    if ((atkAb == "正电" || atkAb == "负电") && hasPlus && hasMinus && !isPhysical) mult *= 1.25f;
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
                else if (defAb == "洁净之盐" && moveType == "幽灵") mult *= 0.50f;
                else if (defAb == "庞克摇滚" && IsSoundMove(moveName)) mult *= 0.50f;
                else if (defAb == "草之毛皮" && isPhysical && HasStatus(defender, PokemonDefOf.PKC_Terrain_Grassy)) mult *= 0.68f;
                else if (defAb == "神奇鳞片" && isPhysical && HasAnyMajorBadStatus(defender)) mult *= 0.68f;
                else if (defAb == "轻金属" || defAb == "笨拙") mult *= 0.92f;
                else if (defAb == "鲜艳之躯" || defAb == "女王的威严" || defAb == "尾甲")
                {
                    bool isQuick = false;
                    if (!string.IsNullOrEmpty(abilityDefName))
                    {
                        AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(abilityDefName, false);
                        if (ad != null && ad.verbProperties != null && ad.verbProperties.warmupTime <= 0.15f) isQuick = true;
                    }
                    if (isQuick) mult *= 0.55f;
                    else if (defAb != "尾甲") mult *= 0.85f;
                }
                else if (defAb == "多重鳞片"
                    && defender != null && defender.health != null && defender.health.summaryHealth != null
                    && defender.health.summaryHealth.SummaryHealthPercent >= 0.90f)
                {
                    mult *= 0.55f;
                }
                else if (defAb == "不屈之盾")
                {
                    mult *= 0.80f;
                }
            }

            // 幻影防守不受破格无视
            if (defAb == "幻影防守"
                && defender != null && defender.health != null && defender.health.summaryHealth != null
                && defender.health.summaryHealth.SummaryHealthPercent >= 0.90f)
            {
                mult *= 0.55f;
            }

            // 友情防守光环
            if (defender != null && defender.Map != null && defender.Spawned)
            {
                IReadOnlyList<Pawn> allies = SafeGetFactionPawns(defender.Map, defender.Faction);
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

            if (attacker != null && attacker.Map != null && attacker.Spawned && attacker.Faction != null)
            {
                IReadOnlyList<Pawn> allies = SafeGetFactionPawns(attacker.Map, attacker.Faction);
                if (allies != null)
                {
                    bool hasIlluminate = false;
                    bool hasVictoryStar = false;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn al = allies[i];
                        if (al == null || al.Dead || al.Downed || al.Position.DistanceToSquared(attacker.Position) > 64f) continue;
                        string alAb = GetAb(al);
                        if (alAb == "发光" && !HasEnemyGasSuppression(al, attacker.Map)) hasIlluminate = true;
                        else if (al != attacker && alAb == "胜利之星" && !HasEnemyGasSuppression(al, attacker.Map)) hasVictoryStar = true;
                        if (hasIlluminate && hasVictoryStar) break;
                    }
                    if (hasIlluminate) mult *= 1.08f;
                    if (hasVictoryStar) mult *= 1.08f;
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
            else if (ab == "冲浪之尾" && IsElectricSurgeActive(caster))
            {
                mult *= 0.72f;
            }
            else if (ab == "菌丝之力" && isStatusOnly)
            {
                mult *= 1.30f;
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
                if (ab == "持久力")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_IronDefenseBuff");
                }
                else if (ab == "碎裂铠甲" && isMeleeContact && (map == null || !HasEnemyGasSuppression(victim, map)))
                {
                    int nowWa = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
                    if (nowWa >= defComp.nextWeakArmorTick)
                    {
                        defComp.nextWeakArmorTick = nowWa + 60;
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_SpeedUp");
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_DefDown");
                    }
                }
                else if (ab == "辣椒喷发" && attacker != null && !attacker.Dead && attacker != victim
                    && map != null && attacker.Spawned && attacker.Map == map
                    && GenHostility.HostileTo(victim, attacker)
                    && !HasEnemyGasSuppression(victim, map))
                {
                    int nowSp = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
                    if (nowSp >= defComp.nextSpicySprayTick && GetAb(attacker) != "魔法防守"
                        && !HasStatus(attacker, PokemonDefOf.PKC_ElementBurn))
                    {
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_ElementBurn", victim);
                        if (HasStatus(attacker, PokemonDefOf.PKC_ElementBurn))
                        {
                            defComp.nextSpicySprayTick = nowSp + 120;
                            if (attacker.Position.InBounds(map))
                            {
                                MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), map, "辣椒喷发·灼辣反噬!", new Color(1.0f, 0.42f, 0.22f), 2.1f);
                            }
                        }
                    }
                }
                else if (ab == "蒸汽机" && !InPokemonMoveDamage && dmgDef == DamageDefOf.Flame)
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

                if ((ab == "诱爆" || ab == "飞出的内在物") && (victim.Dead || victim.Downed)
                    && (ab == "飞出的内在物" || atkAb != "湿气") && !IsReactiveBurstExecuting)
                {
                    IsReactiveBurstExecuting = true;
                    bool prevInMove = InPokemonMoveDamage;
                    bool prevIsPhys = CurrentMoveIsPhysical;
                    string prevAtkAb = CurrentMoveAttackerAb;
                    InPokemonMoveDamage = false;
                    CurrentMoveIsPhysical = false;
                    CurrentMoveAttackerAb = "";
                    try
                    {
                        DamageInfo burstDmg = new DamageInfo(DamageDefOf.Blunt, 12f, 0.2f, -1f, victim, null, null, DamageInfo.SourceCategory.ThingOrUnknown, attacker, false, false, QualityCategory.Normal, false, false);
                        attacker.TakeDamage(burstDmg);
                        if (map != null && attacker.Spawned && attacker.Map == map && attacker.Position.InBounds(map))
                        {
                            MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), map, ab + "·反爆重创!", new Color(1.0f, 0.50f, 0.32f), 2.1f);
                        }
                    }
                    finally
                    {
                        InPokemonMoveDamage = prevInMove;
                        CurrentMoveIsPhysical = prevIsPhys;
                        CurrentMoveAttackerAb = prevAtkAb;
                        IsReactiveBurstExecuting = false;
                    }
                    return;
                }

                if (ab == "灭亡之躯" && !victim.Dead && GenHostility.HostileTo(victim, attacker))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_PerishCurse", victim);
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(victim, "PKC_PerishCurse", attacker);
                    if (map != null && victim.Spawned && victim.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(victim.Position.ToVector3Shifted(), map, "灭亡之躯·共鸣诅咒!", new Color(0.75f, 0.45f, 0.95f), 2.1f);
                    }
                }
                else if (ab == "毒满地" && Rand.Chance(0.35f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_BadlyPoisoned", victim);
                }
                else if (ab == "静电" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_Paralysis", victim);
                }
                else if (ab == "火焰之躯" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_ElementBurn", victim);
                }
                else if (ab == "毒刺" && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "ToxicBuildup", victim);
                }
                else if (ab == "孢子" && Rand.Chance(0.28f))
                {
                    float r = Rand.Value;
                    string sDef = r < 0.34f ? "PKC_Paralysis" : (r < 0.68f ? "PKC_SporeSleep" : "ToxicBuildup");
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, sDef, victim);
                }
                else if (ab == "黏滑" || ab == "卷发" || ab == "棉絮" || ab == "吐沙")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_RootSnare", victim);
                }
                else if ((ab == "迷人之躯" || ab == "木乃伊" || ab == "甩不掉的气味" || ab == "游魂") && Rand.Chance(0.30f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_BlindDaze", victim);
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
        /// 打击命中后特质追加反馈（毒手/毒锁链/恶臭/毒傀儡/除障/顺手牵羊/魔术师/嘶鸣/魂心/牵绊变身）。
        /// </summary>
        public static void OnDealDamagePost(Pawn attacker, CompPokemon atkComp, Pawn target, float totalDealt, bool isMelee)
        {
            OnDealDamagePost(attacker, atkComp, target, totalDealt, isMelee, false);
        }

        public static void OnDealDamagePost(Pawn attacker, CompPokemon atkComp, Pawn target, float totalDealt, bool isMelee, bool wasTargetDownedBefore)
        {
            if (attacker == null || attacker.Dead || target == null || atkComp == null || totalDealt <= 0f) return;
            string atkAb = NormalizeAbilityName(atkComp.GetEffectiveAbilityName(attacker));

            if (!target.Dead)
            {
                if (((atkAb == "毒手" && isMelee) || atkAb == "毒锁链") && Rand.Chance(0.28f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_BadlyPoisoned", attacker);
                }
                if (atkAb == "恶臭" && Rand.Chance(0.14f))
                {
                    TryApplyFlinch(target, 75, false);
                }
                if (atkAb == "毒傀儡" && HasStatus(target, PokemonDefOf.PKC_BadlyPoisoned))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_BlindDaze", attacker);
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

            if (!wasTargetDownedBefore && (target.Dead || target.Downed))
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
                else if (atkAb == "牵绊变身")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_SpAtkUp");
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(attacker, "PKC_SpeedUp");
                    if (attacker.Spawned && attacker.Map != null && attacker.Position.InBounds(attacker.Map))
                    {
                        MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), attacker.Map, "牵绊变身·羁绊激荡!", new Color(0.45f, 0.85f, 1.0f), 2.1f);
                    }
                }
            }
        }

        public static bool HasEnemyGasSuppression(Pawn pawn, Map map)
        {
            if (InGasLookup || pawn == null || map == null || !pawn.Spawned || !UnityData.IsInMainThread) return false;
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            IReadOnlyList<Pawn> list = map.mapPawns.AllPawnsSpawned;
            if (list == null || list.Count == 0) return false;

            InGasLookup = true;
            try
            {
                if (CachedGasMapId != map.uniqueID || now < CachedGasTick || now - CachedGasTick >= 30)
                {
                    CachedGasMapId = map.uniqueID;
                    CachedGasTick = now;
                    CachedGasPresent = false;
                    for (int gi = 0; gi < list.Count; gi++)
                    {
                        Pawn gp = list[gi];
                        if (gp == null || gp.Dead || gp.Downed) continue;
                        CompPokemon gcp = gp.TryGetComp<CompPokemon>();
                        if (gcp != null && gcp.GetRawEffectiveAbilityName(gp) == "化学变化气体")
                        {
                            CachedGasPresent = true;
                            break;
                        }
                    }
                }
                if (!CachedGasPresent) return false;

                for (int i = 0; i < list.Count; i++)
                {
                    Pawn o = list[i];
                    if (o == null || o == pawn || o.Dead || o.Downed || !GenHostility.HostileTo(pawn, o)) continue;
                    if (o.Position.DistanceToSquared(pawn.Position) > 68f) continue;
                    CompPokemon ocp = o.TryGetComp<CompPokemon>();
                    if (ocp != null && ocp.GetRawEffectiveAbilityName(o) == "化学变化气体") return true;
                }
                return false;
            }
            finally
            {
                InGasLookup = false;
            }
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
            string rawAb = cp.GetRawEffectiveAbilityName(pawn);
            if (rawAb == "复制" && !gasSuppressed)
            {
                if (inCombat || FindNearestHostilePawn(pawn, 14f, false) != null)
                {
                    TryTriggerTrace(pawn, cp, now);
                    ab = NormalizeAbilityName(cp.GetEffectiveAbilityName(pawn));
                }
                else if (!string.IsNullOrEmpty(cp.tracedAbilityName))
                {
                    cp.tracedAbilityName = "";
                    cp.tracedAbilityUntilTick = 0;
                    ab = "复制";
                }
            }
            if (ab == "下载")
            {
                TryTriggerDownload(pawn, cp, null, now);
            }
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

            if (ab == "慢启动" && inCombat && PokemonDefOf.PKC_SlowStart != null && pawn.health != null)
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
                            Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, "PKC_RootSnare", pawn);
                        }
                    }
                }
            }

            if ((ab == "治愈之心" || ab == "粉彩护幕" || ab == "怪药" || ab == "款待") && Rand.Chance(0.32f))
            {
                IReadOnlyList<Pawn> allies = SafeGetFactionPawns(map, pawn.Faction);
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
                        Projectile_PokemonMove.ApplyStatusByDefNameStatic(foe, "PKC_BlindDaze", pawn);
                    }
                }
            }

            bool unnerved = HasEnemyUnnerve(pawn, map);
            bool isBerryTrait = (ab == "收获" || ab == "反刍" || ab == "颊囊" || ab == "熟成" || ab == "贪吃鬼");
            if (!gasSuppressed && ((isBerryTrait && !unnerved) || ab == "采蜜"))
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
