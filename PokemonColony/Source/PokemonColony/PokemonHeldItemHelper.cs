using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PokemonColony
{
    public static class PokemonHeldItemHelper
    {
        public static readonly string[] AllEquipableDefNames = new string[]
        {
            "PKC_LifeOrb",
            "PKC_ChoiceBand",
            "PKC_ChoiceSpecs",
            "PKC_ChoiceScarf",
            "PKC_FocusSash",
            "PKC_AssaultVest",
            "PKC_DestinyKnot",
            "PKC_PowerTrainingBand",
            "PKC_Leftovers",
            "PKC_LuckyEggCharm",
            "PKC_Everstone",
            "PKC_Charcoal",
            "PKC_MysticWater",
            "PKC_Magnet",
            "PKC_MiracleSeed",
            "PKC_AmuletCoin",
            "PKC_SitrusBerry",
            "PKC_LumBerry",
            "PKC_LeppaBerry",
            "PKC_MegaStone",
            "PKC_ZRing",
            "PKC_HeavyDutyBoots",
            "PKC_RockyHelmet",
            "PKC_Eviolite",
            "PKC_AirBalloon",
            "PKC_SafetyGoggles",
            "PKC_WeaknessPolicy",
            "PKC_ExpertBelt",
            "PKC_ShellBell",
            "PKC_BlackSludge",
            "PKC_WideLens",
            "PKC_ScopeLens",
            "PKC_KingsRock",
            "PKC_FlameOrb",
            "PKC_ToxicOrb",
            "PKC_MetronomeItem",
            "PKC_LightClay",
            "PKC_HeatRock",
            "PKC_DampRock",
            "PKC_IcyRock",
            "PKC_SmoothRock",
            "PKC_LightBall",
            "PKC_SoulDew",
            "PKC_ThickClub",
            "PKC_RustedRelic",
            "PKC_OriginOrb",
            "PKC_SilkScarf",
            "PKC_NeverMeltIce",
            "PKC_BlackBelt",
            "PKC_PoisonBarb",
            "PKC_SoftSand",
            "PKC_SharpBeak",
            "PKC_TwistedSpoon",
            "PKC_SilverPowder",
            "PKC_HardStone",
            "PKC_SpellTag",
            "PKC_DragonFang",
            "PKC_BlackGlasses",
            "PKC_MetalCoat",
            "PKC_FairyFeather",
            "PKC_RawstBerry",
            "PKC_AspearBerry",
            "PKC_YacheBerry",
            "PKC_ShucaBerry",
            "PKC_RoseliBerry",
            "PKC_ChopleBerry",
            "PKC_LiechiBerry",
            "PKC_RazorClaw",
            "PKC_RazorFang",
            // v5.4.0 新增实战携带物、属性减半果、危机果、面具与卡带
            "PKC_BoosterEnergy",
            "PKC_CovertCloak",
            "PKC_ClearAmulet",
            "PKC_EjectButton",
            "PKC_EjectPack",
            "PKC_RedCard",
            "PKC_ElectricSeed",
            "PKC_GrassySeed",
            "PKC_MistySeed",
            "PKC_PsychicSeed",
            "PKC_ThroatSpray",
            "PKC_LoadedDice",
            "PKC_PunchingGlove",
            "PKC_PowerHerb",
            "PKC_WhiteHerb",
            "PKC_MentalHerb",
            "PKC_TerrainExtender",
            "PKC_GripClaw",
            "PKC_BindingBand",
            "PKC_IronBall",
            "PKC_LaggingTail",
            "PKC_StickyBarb",
            "PKC_FlyingGem",
            "PKC_BurnDrive",
            "PKC_ShockDrive",
            "PKC_ChillDrive",
            "PKC_DouseDrive",
            "PKC_TealMask",
            "PKC_WellspringMask",
            "PKC_HearthflameMask",
            "PKC_CornerstoneMask",
            "PKC_SootheBell",
            "PKC_FigyBerry",
            "PKC_WikiBerry",
            "PKC_MagoBerry",
            "PKC_AguavBerry",
            "PKC_IapapaBerry",
            "PKC_OccaBerry",
            "PKC_PasshoBerry",
            "PKC_WacanBerry",
            "PKC_RindoBerry",
            "PKC_KebiaBerry",
            "PKC_CobaBerry",
            "PKC_PayapaBerry",
            "PKC_TangaBerry",
            "PKC_ChartiBerry",
            "PKC_KasibBerry",
            "PKC_HabanBerry",
            "PKC_ColburBerry",
            "PKC_BabiriBerry",
            "PKC_ChilanBerry",
            "PKC_GanlonBerry",
            "PKC_SalacBerry",
            "PKC_PetayaBerry",
            "PKC_ApicotBerry",
            "PKC_LansatBerry",
            "PKC_StarfBerry",
            "PKC_CustapBerry",
            "PKC_JabocaBerry",
            "PKC_RowapBerry",
            "PKC_KeeBerry",
            "PKC_MarangaBerry"
        };

        public static string GetTypeBoostElement(string defName)
        {
            if (defName == "PKC_Charcoal") return "火";
            if (defName == "PKC_MysticWater") return "水";
            if (defName == "PKC_Magnet") return "电";
            if (defName == "PKC_MiracleSeed") return "草";
            if (defName == "PKC_SilkScarf") return "一般";
            if (defName == "PKC_NeverMeltIce") return "冰";
            if (defName == "PKC_BlackBelt") return "格斗";
            if (defName == "PKC_PoisonBarb") return "毒";
            if (defName == "PKC_SoftSand") return "地面";
            if (defName == "PKC_SharpBeak") return "飞行";
            if (defName == "PKC_TwistedSpoon") return "超能力";
            if (defName == "PKC_SilverPowder") return "虫";
            if (defName == "PKC_HardStone") return "岩石";
            if (defName == "PKC_SpellTag") return "幽灵";
            if (defName == "PKC_DragonFang") return "龙";
            if (defName == "PKC_BlackGlasses") return "恶";
            if (defName == "PKC_MetalCoat") return "钢";
            if (defName == "PKC_FairyFeather") return "妖精";
            return "";
        }

        public static string GetResistBerryElement(string defName)
        {
            if (defName == "PKC_YacheBerry") return "冰";
            if (defName == "PKC_ShucaBerry") return "地面";
            if (defName == "PKC_RoseliBerry") return "妖精";
            if (defName == "PKC_ChopleBerry") return "格斗";
            if (defName == "PKC_OccaBerry") return "火";
            if (defName == "PKC_PasshoBerry") return "水";
            if (defName == "PKC_WacanBerry") return "电";
            if (defName == "PKC_RindoBerry") return "草";
            if (defName == "PKC_KebiaBerry") return "毒";
            if (defName == "PKC_CobaBerry") return "飞行";
            if (defName == "PKC_PayapaBerry") return "超能力";
            if (defName == "PKC_TangaBerry") return "虫";
            if (defName == "PKC_ChartiBerry") return "岩石";
            if (defName == "PKC_KasibBerry") return "幽灵";
            if (defName == "PKC_HabanBerry") return "龙";
            if (defName == "PKC_ColburBerry") return "恶";
            if (defName == "PKC_BabiriBerry") return "钢";
            if (defName == "PKC_ChilanBerry") return "一般";
            return "";
        }

        public static bool IsDualEvolutionEquipItem(string defName)
        {
            return defName == "PKC_MetalCoat"
                || defName == "PKC_KingsRock"
                || defName == "PKC_RazorClaw"
                || defName == "PKC_RazorFang";
        }

        public static bool IsEquipableHeldItem(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return false;
            }
            for (int i = 0; i < AllEquipableDefNames.Length; i++)
            {
                if (string.Equals(AllEquipableDefNames[i], defName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static string GetHeldItemLabel(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return "无";
            }
            ThingDef td = DefDatabase<ThingDef>.GetNamed(defName, false);
            return td != null ? td.label : defName;
        }

        public static string GetHeldItemEffectSummary(string defName)
        {
            if (string.IsNullOrEmpty(defName)) return "未携带任何道具，可通过下方按钮或直接使用携带道具装备。";
            if (defName == "PKC_LifeOrb") return "全攻击招式最终伤害 ×1.30，每次主动施招轻微自损少量生命（受濒死保护）。";
            if (defName == "PKC_ChoiceBand") return "物理攻击战力提升 ×1.35，强化物攻流招式与近战输出。";
            if (defName == "PKC_ChoiceSpecs") return "特殊攻击战力提升 ×1.35，大幅强化元素特殊技伤害。";
            if (defName == "PKC_ChoiceScarf") return "移动速度 +0.95、闪避 +10%，且全部主动招式冷却缩减 28%！";
            if (defName == "PKC_FocusSash") return "接近满血（≥85%）承受重击（≥14伤）时免疫该次致命伤害并自动消耗碎裂。";
            if (defName == "PKC_AssaultVest") return "特殊防御战力提升 ×1.40，但携带期间无法使用变化类招式。";
            if (defName == "PKC_DestinyKnot") return "培育屋配对时任一亲本携带，子代蛋必定精准遗传 5 项亲本高个体值（IV）！";
            if (defName == "PKC_PowerTrainingBand") return "击败敌对目标时获取的全部 6 项努力值（EV）产出直接提升 ×3！";
            if (defName == "PKC_Leftovers") return "战斗与日常中每隔片刻自动温和治愈 5 点伤势。";
            if (defName == "PKC_LuckyEggCharm") return "自然成长与特训经验大幅加速。";
            if (defName == "PKC_Everstone") return "抑制等级进化，且在培育屋中 100% 将自身性格遗传给后代！";
            if (defName == "PKC_Charcoal") return "所有火属性招式威力额外 ×1.25（其他属性仍享少许共振）。";
            if (defName == "PKC_MysticWater") return "所有水属性招式威力额外 ×1.25。";
            if (defName == "PKC_Magnet") return "所有电属性招式威力额外 ×1.25。";
            if (defName == "PKC_MiracleSeed") return "所有草属性招式威力额外 ×1.25。";
            if (defName == "PKC_AmuletCoin") return "施展「聚宝功」时掉落白银数量翻倍！";
            if (defName == "PKC_SitrusBerry") return "战局中生命值降至 50% 以下时自动瞬间吃掉并回复 38 点伤势（一次性）。";
            if (defName == "PKC_LumBerry") return "中麻痹/睡眠/灼伤/冰冻/中毒瞬间自动吃掉并立即解除全部异常（一次性）。";
            if (defName == "PKC_LeppaBerry") return "施展高冷却招式后自动吃掉并刷新全部技能冷却（一次性）。";
            if (defName == "PKC_MegaStone") return "蕴含超进化共鸣力的神秘进化石（开启硬核道具限制后为发动 Mega 进化必备凭证）。";
            if (defName == "PKC_ZRing") return "阿罗拉纯晶共鸣手环：携带时 Z 招式威力额外 +18% 且冷却 -25%（开启硬核限制后必备）。";
            if (defName == "PKC_HeavyDutyBoots") return "免疫「隐形岩」「撒菱」「毒菱」「黏黏网」全部战场阵地陷阱伤害与负面效果。";
            if (defName == "PKC_RockyHelmet") return "承受敌方近战贴身攻击时，自动反弹 11 点反震钝击伤害。";
            if (defName == "PKC_Eviolite") return "未到达最终进化阶段的宝可梦携带时，物防与特防双双提升 ×1.45。";
            if (defName == "PKC_AirBalloon") return "未破裂时完全免疫地面属性招式与地表阵地陷阱；受击破裂后短暂充气冷却恢复。";
            if (defName == "PKC_SafetyGoggles") return "全封闭护目镜：免疫毒尘暴侵蚀与催眠粉/孢子等粉尘异常效果。";
            if (defName == "PKC_WeaknessPolicy") return "遭到「效果绝佳（克制）」命中后立刻爆发剑舞物攻与特攻双重强化（冷却 2 小时）。";
            if (defName == "PKC_ExpertBelt") return "施展「效果绝佳（克制）」的属性招式时，最终伤害额外 ×1.25。";
            if (defName == "PKC_ShellBell") return "每次攻击命中造成伤害后，抽取伤害 22%（2~18 点）立即为自己治疗伤势。";
            if (defName == "PKC_BlackSludge") return "毒属性宝可梦携带时每 250 ticks 自愈 7 点伤势（非毒系携带则会缓慢蚀血）。";
            if (defName == "PKC_WideLens") return "全部主动招式命中率 ×1.15 且最终稳定性与威力 ×1.10。";
            if (defName == "PKC_ScopeLens") return "全部主动攻击招式的要害暴击率直接 +18%。";
            if (defName == "PKC_KingsRock") return "攻击命中时有 15% 概率造成目标畏缩硬直；也是呆呆兽/蚊香君的双用进化秘宝。";
            if (defName == "PKC_FlameOrb") return "接敌或征召时自动点燃可控灼伤，用于爆发「毅力」等特性潜能（每击 1.40×）。";
            if (defName == "PKC_ToxicOrb") return "接敌或征召时自动附加可控轻度毒素，配合「毒疗」特性高速自愈并防恶化。";
            if (defName == "PKC_MetronomeItem") return "连续重复施放同一个主动招式时，每次威力叠增 +12%（上限 +60%）。";
            if (defName == "PKC_LightClay") return "佩戴期间，自身激活的「反射壁」「光墙」「极光幕」减伤防护额外再强化 10%。";
            if (defName == "PKC_HeatRock") return "晴朗白昼下施展火属性招式时威力额外增强 ×1.15。";
            if (defName == "PKC_DampRock") return "雨雪潮湿天气下施展水属性招式时威力额外增强 ×1.15。";
            if (defName == "PKC_IcyRock") return "降雪与严寒气候下施展冰属性招式时威力额外增强 ×1.15。";
            if (defName == "PKC_SmoothRock") return "大风沙尘气候下施展岩石/地面/钢属性招式时威力额外增强 ×1.15。";
            if (defName == "PKC_LightBall") return "【皮卡丘】专属神器：携带期间双攻战力暴涨至 ×1.85！";
            if (defName == "PKC_SoulDew") return "【拉帝亚斯 / 拉帝欧斯】专属晶泪：超能力/龙系招式伤害 ×1.35 且特防 ×1.25！";
            if (defName == "PKC_ThickClub") return "【卡拉卡拉 / 嘎啦嘎啦】专属骨棒：物理攻击战力暴涨至 ×1.80！";
            if (defName == "PKC_RustedRelic") return "【苍响 / 藏玛然特】专属圣器：苍响物攻 ×1.45、藏玛然特双防 ×1.45 且钢系招式 ×1.25！";
            if (defName == "PKC_OriginOrb") return "【帝牙卢卡 / 帕路奇亚 / 骑拉帝纳】专属宝珠：双防 ×1.15 且龙/钢/水/幽灵招式 ×1.35！";
            if (defName == "PKC_SilkScarf") return "所有一般属性招式威力额外 ×1.25。";
            if (defName == "PKC_NeverMeltIce") return "所有冰属性招式威力额外 ×1.25。";
            if (defName == "PKC_BlackBelt") return "所有格斗属性招式威力额外 ×1.25。";
            if (defName == "PKC_PoisonBarb") return "所有毒属性招式威力额外 ×1.25。";
            if (defName == "PKC_SoftSand") return "所有地面属性招式威力额外 ×1.25。";
            if (defName == "PKC_SharpBeak") return "所有飞行属性招式威力额外 ×1.25。";
            if (defName == "PKC_TwistedSpoon") return "所有超能力属性招式威力额外 ×1.25。";
            if (defName == "PKC_SilverPowder") return "所有虫属性招式威力额外 ×1.25。";
            if (defName == "PKC_HardStone") return "所有岩石属性招式威力额外 ×1.25。";
            if (defName == "PKC_SpellTag") return "所有幽灵属性招式威力额外 ×1.25。";
            if (defName == "PKC_DragonFang") return "所有龙属性招式威力额外 ×1.25。";
            if (defName == "PKC_BlackGlasses") return "所有恶属性招式威力额外 ×1.25。";
            if (defName == "PKC_MetalCoat") return "所有钢属性招式威力额外 ×1.25；也是飞天螳螂与大岩蛇的双用进化秘宝。";
            if (defName == "PKC_FairyFeather") return "所有妖精属性招式威力额外 ×1.25。";
            if (defName == "PKC_RawstBerry") return "中灼伤状态瞬间自动吞食并立即解除灼伤（一次性）。";
            if (defName == "PKC_AspearBerry") return "陷入冰冻寒霜瞬间自动吞食并立即融冰解冻（一次性）。";
            if (defName == "PKC_YacheBerry") return "遭到「效果绝佳的冰系」招式命中时自动吞食并将伤害减半（一次性）。";
            if (defName == "PKC_ShucaBerry") return "遭到「效果绝佳的地面系」招式命中时自动吞食并将伤害减半（一次性）。";
            if (defName == "PKC_RoseliBerry") return "遭到「效果绝佳的妖精系」招式命中时自动吞食并将伤害减半（一次性）。";
            if (defName == "PKC_ChopleBerry") return "遭到「效果绝佳的格斗系」招式命中时自动吞食并将伤害减半（一次性）。";
            if (defName == "PKC_LiechiBerry") return "血量降至 35% 以下时自动吞食，瞬间全面激发物攻、特攻与速度三重强化（一次性）。";
            if (defName == "PKC_RazorClaw") return "双用进化秘宝：携带期间全部招式暴击率 +12%；对狃拉使用也可进化为玛狃拉。";
            if (defName == "PKC_RazorFang") return "双用进化秘宝：携带期间攻击有 12% 概率使敌方畏缩硬直；对天蝎使用也可进化为天蝎王。";
            return "提供宝可梦携带道具专属增益。";
        }

        public static void SyncHeldItemPassiveHediffs(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || pawn.Dead || comp == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (PokemonDefOf.PKC_ChoiceScarfSpeed != null)
            {
                bool shouldHaveScarf = string.Equals(comp.heldItemDefName, "PKC_ChoiceScarf", StringComparison.Ordinal);
                Hediff cur = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ChoiceScarfSpeed);
                if (shouldHaveScarf && cur == null)
                {
                    pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ChoiceScarfSpeed, pawn, null), null, null, null);
                }
                else if (!shouldHaveScarf && cur != null)
                {
                    pawn.health.RemoveHediff(cur);
                }
            }
        }

        public static void EquipHeldItem(Pawn pawn, CompPokemon comp, string newDefName, bool dropOldToGround)
        {
            if (pawn == null || comp == null || string.IsNullOrEmpty(newDefName))
            {
                return;
            }
            if (!IsEquipableHeldItem(newDefName))
            {
                return;
            }
            string oldDef = comp.heldItemDefName ?? "";
            if (!string.IsNullOrEmpty(oldDef) && dropOldToGround && pawn.Map != null && pawn.Spawned)
            {
                ThingDef oldTd = DefDatabase<ThingDef>.GetNamed(oldDef, false);
                if (oldTd != null)
                {
                    Thing refund = ThingMaker.MakeThing(oldTd, null);
                    GenPlace.TryPlaceThing(refund, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
            }
            comp.heldItemDefName = newDefName;
            SyncHeldItemPassiveHediffs(pawn, comp);
        }

        public static bool UnequipHeldItem(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null || comp == null || string.IsNullOrEmpty(comp.heldItemDefName))
            {
                return false;
            }
            string oldDef = comp.heldItemDefName;
            comp.heldItemDefName = "";
            SyncHeldItemPassiveHediffs(pawn, comp);
            if (pawn.Map != null && pawn.Spawned)
            {
                ThingDef oldTd = DefDatabase<ThingDef>.GetNamed(oldDef, false);
                if (oldTd != null)
                {
                    Thing dropped = ThingMaker.MakeThing(oldTd, null);
                    GenPlace.TryPlaceThing(dropped, pawn.Position, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
            }
            return true;
        }
    }
}
