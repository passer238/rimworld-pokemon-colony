using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimPoke
{
    public class Projectile_PokemonMove : Projectile
    {
        public string overrideMoveType = "";
        public float overrideBasePower = 0f;
        public string overrideMoveName = "";
        public string overrideMoveCategory = "Special";
        public int overrideAccuracy = 0;
        public string overrideAlwaysHitWeather = "";
        public float overrideDrainRatio = 0f;
        public float overrideRecoilRatio = 0f;
        public int overrideHitCountMin = 1;
        public int overrideHitCountMax = 1;
        public string overrideStatusDefName = "";
        public float overrideStatusChance = 0f;
        public string overrideSelfBoostHediff = "";
        public string overrideFoeDebuffHediff = "";
        public bool overrideIsOhko = false;
        public string overrideSpecialBehavior = "";
        public string overrideAbilityDefName = "";
        public int overrideMetronomeCount = -1;
        internal bool electricCharge;
        private int trailTickCounter = 0;

        private static readonly Dictionary<string, Material> ShapeMats =
            new Dictionary<string, Material>(StringComparer.Ordinal);

        private static Material GetShapeMaterial(string shapeKey)
        {
            if (string.IsNullOrEmpty(shapeKey)) return null;
            Material cached;
            if (ShapeMats.TryGetValue(shapeKey, out cached)) return cached;
            string texPath = "Things/Projectile/RimPoke/Proj_" + shapeKey;
            Material mat = null;
            if (ContentFinder<Texture2D>.Get(texPath, false) != null)
            {
                mat = MaterialPool.MatFrom(texPath, ShaderDatabase.Transparent, Color.white);
            }
            ShapeMats[shapeKey] = mat;
            return mat;
        }

        private string ResolveProjectileShapeKey()
        {
            string ab = this.overrideAbilityDefName ?? "";
            string mn = this.overrideMoveName ?? "";
            string mt = this.overrideMoveType ?? "";

            if (ab.IndexOf("Slash", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Blade", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("RazorWind", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("AirCutter", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("空气斩") || mn.Contains("风刃") || mn.Contains("居合") || mn.Contains("利刃") || mn.Contains("飞叶快刀"))
            {
                return "CrescentBlade";
            }
            if (ab.IndexOf("Icicle", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("IceShard", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("FreezeDry", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("冰锥") || mn.Contains("冰柱") || mn.Contains("冰砾") || mn.Contains("冰冻干燥") || mn.Contains("暴风雪"))
            {
                return "IcicleSpear";
            }
            if (ab.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("PowerGem", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("HeadSmash", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("尖石") || mn.Contains("岩崩") || mn.Contains("落石") || mn.Contains("宝石") || mn.Contains("岩石"))
            {
                return "RockShard";
            }
            if (ab.IndexOf("Leaf", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Seed", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Petal", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("飞叶") || mn.Contains("种子") || mn.Contains("花瓣") || mn.Contains("魔法叶"))
            {
                return "LeafDart";
            }
            if (ab.IndexOf("Thunder", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Bolt", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Volt", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Discharge", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("伏特") || mn.Contains("雷") || mn.Contains("电击") || mn.Contains("电磁") || mn.Contains("放电"))
            {
                return "LightningBolt";
            }
            if (ab.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Hydro", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Shuriken", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Scald", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("水炮") || mn.Contains("水枪") || mn.Contains("手里剑") || mn.Contains("水流") || mn.Contains("浊流"))
            {
                return "WaterJet";
            }
            if (ab.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Wisp", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Hex", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Poltergeist", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("暗影") || mn.Contains("鬼火") || mn.Contains("怨念") || mn.Contains("灵骚") || mn.Contains("黑夜魔影"))
            {
                return "ShadowWisp";
            }
            if (ab.IndexOf("Sound", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Voice", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Buzz", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Boomburst", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Snarl", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("声波") || mn.Contains("虫鸣") || mn.Contains("巨声") || mn.Contains("爆音波") || mn.Contains("大喊") || mn.Contains("回声"))
            {
                return "SoundWave";
            }
            if (ab.IndexOf("Bone", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Boomerang", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Gear", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("骨") || mn.Contains("回力") || mn.Contains("齿轮") || mn.Contains("飞盘"))
            {
                return "BoneClub";
            }
            if (ab.IndexOf("Draco", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("Meteor", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("DragonPulse", StringComparison.OrdinalIgnoreCase) >= 0
                || ab.IndexOf("SacredFire", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.Contains("流星") || mn.Contains("龙星") || mn.Contains("龙之波动") || mn.Contains("圣火"))
            {
                return "DragonComet";
            }

            if (mt == "虫" && ab.IndexOf("Bug", StringComparison.OrdinalIgnoreCase) >= 0) return "SoundWave";
            return null;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            string shapeKey = ResolveProjectileShapeKey();
            Material mat = GetShapeMaterial(shapeKey);
            if (mat == null)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }
            float drawSz = (this.def != null && this.def.graphicData != null) ? this.def.graphicData.drawSize.x * 1.18f : 0.92f;
            float spin = (shapeKey == "BoneClub" || shapeKey == "LeafDart") ? ((Time.realtimeSinceStartup * 720f) % 360f) : 0f;
            TypeMoveInfo ti = PokemonTypeChart.GetTypeMoveInfo(string.IsNullOrEmpty(this.overrideMoveType) ? "一般" : this.overrideMoveType);
            Color tc = ti != null ? Color.Lerp(Color.white, ti.textColor, 0.25f) : Color.white;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, tc);
            Quaternion rot = this.ExactRotation * Quaternion.AngleAxis(spin, Vector3.up);
            Matrix4x4 trs = Matrix4x4.TRS(drawLoc, rot, new Vector3(drawSz, 1f, drawSz));
            Graphics.DrawMesh(MeshPool.plane10, trs, mat, 0, null, 0, mpb);
        }

        private static void ThrowTrailFleck(FleckDef fdef, Vector3 dp, Map map, Color col, float scale, float speed, float rotRate)
        {
            if (fdef == null || map == null || map.flecks == null) return;
            FleckCreationData data = FleckMaker.GetDataStatic(dp, map, fdef, scale);
            data.rotation = Rand.Range(0f, 360f);
            data.rotationRate = rotRate;
            data.velocityAngle = Rand.Range(0f, 360f);
            data.velocitySpeed = speed;
            data.instanceColor = col;
            map.flecks.CreateFleck(data);
        }

        protected override void Tick()
        {
            base.Tick();
            if (this.Destroyed || this.Map == null) return;
            this.trailTickCounter++;
            if (this.trailTickCounter % 2 == 0)
            {
                Vector3 dp = this.DrawPos;
                if (dp.ToIntVec3().InBounds(this.Map))
                {
                    string mt = string.IsNullOrEmpty(this.overrideMoveType) ? "一般" : this.overrideMoveType;
                    TypeMoveInfo ti = PokemonTypeChart.GetTypeMoveInfo(mt);
                    Color tc = ti != null ? ti.textColor : Color.white;
                    if (mt == "火")
                    {
                        FleckMaker.ThrowFireGlow(dp, this.Map, 0.68f);
                        FleckMaker.ThrowMicroSparks(dp, this.Map);
                    }
                    else if (mt == "龙")
                    {
                        FleckMaker.ThrowFireGlow(dp, this.Map, 0.60f);
                        if (PokemonDefOf.PKC_Fleck_TrailFairy != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailFairy, dp, this.Map, new Color(0.65f, 0.45f, 1.0f), 0.58f, 0.45f, 120f);
                        }
                    }
                    else if (mt == "电")
                    {
                        FleckMaker.ThrowMicroSparks(dp, this.Map);
                        FleckMaker.ThrowLightningGlow(dp, this.Map, 0.65f);
                    }
                    else if (mt == "水")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailWater != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailWater, dp, this.Map, new Color(0.75f, 0.94f, 1.0f), 0.55f, 0.42f, 45f);
                        }
                        else
                        {
                            FleckMaker.WaterSplash(dp, this.Map, 0.65f, 0.9f);
                        }
                    }
                    else if (mt == "冰")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailIce != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailIce, dp, this.Map, new Color(0.85f, 0.97f, 1.0f), 0.54f, 0.35f, 95f);
                        }
                        else
                        {
                            FleckMaker.ThrowAirPuffUp(dp, this.Map);
                        }
                    }
                    else if (mt == "草")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailLeaf != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailLeaf, dp, this.Map, Color.white, 0.56f, 0.52f, 140f);
                        }
                        else
                        {
                            FleckMaker.ThrowDustPuffThick(dp, this.Map, 0.58f, tc);
                        }
                    }
                    else if (mt == "虫")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailBug != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailBug, dp, this.Map, new Color(0.82f, 1.0f, 0.45f), 0.54f, 0.48f, 70f);
                        }
                        else
                        {
                            FleckMaker.ThrowMicroSparks(dp, this.Map);
                        }
                    }
                    else if (mt == "毒")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailPoison != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailPoison, dp, this.Map, Color.white, 0.54f, 0.36f, 25f);
                        }
                        else
                        {
                            FleckMaker.ThrowSmoke(dp, this.Map, 0.62f);
                        }
                    }
                    else if (mt == "恶")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailDark != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailDark, dp, this.Map, new Color(0.82f, 0.42f, 0.95f), 0.62f, 0.38f, 110f);
                        }
                        else
                        {
                            FleckMaker.ThrowSmoke(dp, this.Map, 0.65f);
                        }
                    }
                    else if (mt == "岩石")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailRock != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailRock, dp, this.Map, Color.white, 0.52f, 0.55f, 160f);
                        }
                        else
                        {
                            FleckMaker.ThrowDustPuff(dp, this.Map, 0.85f);
                        }
                    }
                    else if (mt == "地面")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailRock != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailRock, dp, this.Map, new Color(0.95f, 0.84f, 0.64f), 0.50f, 0.45f, 120f);
                        }
                        FleckMaker.ThrowDustPuffThick(dp, this.Map, 0.58f, tc);
                    }
                    else if (mt == "飞行")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailWind != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailWind, dp, this.Map, new Color(0.84f, 0.96f, 1.0f), 0.58f, 0.55f, 90f);
                        }
                        else
                        {
                            FleckMaker.ThrowAirPuffUp(dp, this.Map);
                        }
                    }
                    else if (mt == "钢")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailSteel != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailSteel, dp, this.Map, new Color(0.90f, 0.94f, 1.0f), 0.55f, 0.50f, 140f);
                        }
                        else
                        {
                            FleckMaker.ThrowMicroSparks(dp, this.Map);
                        }
                    }
                    else if (mt == "格斗")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailFighting != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailFighting, dp, this.Map, new Color(1.0f, 0.62f, 0.28f), 0.60f, 0.52f, 80f);
                        }
                        else
                        {
                            FleckMaker.ThrowFireGlow(dp, this.Map, 0.42f);
                        }
                    }
                    else if (mt == "妖精")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailFairy != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailFairy, dp, this.Map, new Color(1.0f, 0.72f, 0.92f), 0.58f, 0.44f, 110f);
                        }
                        else
                        {
                            FleckMaker.ThrowLightningGlow(dp, this.Map, 0.65f);
                        }
                    }
                    else if (mt == "超能力")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailFairy != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailFairy, dp, this.Map, new Color(0.98f, 0.42f, 0.85f), 0.60f, 0.40f, 95f);
                        }
                        else
                        {
                            FleckMaker.ThrowLightningGlow(dp, this.Map, 0.70f);
                        }
                    }
                    else if (mt == "幽灵")
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailDark != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailDark, dp, this.Map, new Color(0.72f, 0.48f, 1.0f), 0.60f, 0.35f, 85f);
                        }
                        else
                        {
                            FleckMaker.ThrowLightningGlow(dp, this.Map, 0.65f);
                        }
                    }
                    else
                    {
                        if (PokemonDefOf.PKC_Fleck_TrailWind != null)
                        {
                            ThrowTrailFleck(PokemonDefOf.PKC_Fleck_TrailWind, dp, this.Map, new Color(1.0f, 1.0f, 1.0f, 0.65f), 0.48f, 0.35f, 60f);
                        }
                        else
                        {
                            FleckMaker.ThrowDustPuffThick(dp, this.Map, 0.65f, tc);
                        }
                    }
                }
            }
        }

        public static bool RollMoveHit(Map map, int accuracy, string alwaysHitInWeather)
        {
            return RollMoveHit(null, null, map, accuracy, alwaysHitInWeather, false);
        }

        public static bool RollMoveHit(Pawn attacker, Map map, int accuracy, string alwaysHitInWeather)
        {
            return RollMoveHit(attacker, null, map, accuracy, alwaysHitInWeather, false);
        }

        public static bool IsMoveAlwaysHit(Pawn attacker, Pawn defender, Map map, int accuracy, string alwaysHitInWeather)
        {
            if (accuracy <= 0)
            {
                return true;
            }
            CompPokemon atkComp = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            CompPokemon defComp = defender != null ? defender.TryGetComp<CompPokemon>() : null;
            string atkAb = atkComp != null ? atkComp.GetEffectiveAbilityName(attacker) : "";
            string defAb = defComp != null ? defComp.GetEffectiveAbilityName(defender) : "";
            if (atkAb == "无防守" || defAb == "无防守")
            {
                return true;
            }
            if (map != null && map.weatherManager != null && map.weatherManager.curWeather != null
                && !string.IsNullOrEmpty(alwaysHitInWeather)
                && !PokemonTraitRuntime.IsWeatherSuppressed(map, attacker, defender))
            {
                if (string.Equals(alwaysHitInWeather, "Rain", StringComparison.Ordinal)
                    && map.weatherManager.curWeather.rainRate > 0.1f)
                {
                    return true;
                }
                if (string.Equals(alwaysHitInWeather, "Snow", StringComparison.Ordinal)
                    && map.weatherManager.curWeather.snowRate > 0.1f)
                {
                    return true;
                }
            }
            return false;
        }

        public static float ComputeRawTypeEffectiveness(string moveType, string defT1, string defT2, string atkAbility)
        {
            float eff = PokemonTypeChart.GetEffectiveness(moveType, defT1, defT2);
            if ((atkAbility == "心眼" || atkAbility == "胆量")
                && eff <= 0.01f
                && (moveType == "一般" || moveType == "格斗")
                && (defT1 == "幽灵" || defT2 == "幽灵"))
            {
                string otherType = defT1 == "幽灵" ? defT2 : defT1;
                if (string.IsNullOrEmpty(otherType) || otherType == "幽灵")
                {
                    return 1.0f;
                }
                return PokemonTypeChart.GetEffectiveness(moveType, otherType, "");
            }
            return eff;
        }

        internal static float GetTypeEffectiveness(Pawn target, CompPokemon comp, string moveType, string attackerAbility)
        {
            if (moveType == "星晶") return comp != null && comp.IsTerastallized(target) ? 2f : 1.15f;
            if (comp == null) return 1f;
            string first, second;
            comp.GetDefenseTypes(target, out first, out second);
            return ComputeRawTypeEffectiveness(moveType, first, second, attackerAbility);
        }

        public static bool RollMoveHit(Pawn attacker, Pawn defender, Map map, int accuracy, string alwaysHitInWeather, bool isStatusMove)
        {
            float chance = GetMoveHitChance(attacker, defender, map, accuracy, alwaysHitInWeather, isStatusMove);
            return chance >= 1f || (chance > 0f && Rand.Chance(chance));
        }

        internal static float GetMoveHitChance(Pawn attacker, Pawn defender, Map map, int accuracy, string alwaysHitInWeather, bool isStatusMove)
        {
            if (IsMoveAlwaysHit(attacker, defender, map, accuracy, alwaysHitInWeather)) return 1f;
            CompPokemon atkComp = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            float accChance = accuracy / 100f;
            accChance *= PokemonTraitRuntime.GetAccuracyMultiplier(attacker, atkComp, defender, isStatusMove);
            if (atkComp != null)
            {
                if (string.Equals(atkComp.heldItemDefName, "PKC_WideLens", StringComparison.Ordinal))
                {
                    accChance *= 1.15f;
                }
                if (atkComp.HasRimTrait("谨慎射手")) accChance += 0.15f;
                else if (atkComp.HasRimTrait("扳机狂")) accChance -= 0.08f;
            }
            if (attacker != null && PokemonDefOf.PKC_WatchPostBuff != null && attacker.health != null && attacker.health.hediffSet != null
                && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_WatchPostBuff) != null)
            {
                accChance += 0.12f;
            }
            return Mathf.Clamp01(accChance);
        }

        internal static string GetWeatherDodge(Pawn defender, Map map, string defenderAbility, bool weatherSuppressed)
        {
            if (defender == null || map == null || weatherSuppressed || map.weatherManager == null) return "";
            WeatherDef weather = map.weatherManager.curWeather;
            if (weather == null) return "";
            if (defenderAbility == "雪隐" && (weather.snowRate > 0.05f || defender.Position.GetTemperature(map) <= 2f))
                return "雪隐";
            if (defenderAbility == "沙隐" && (weather.defName.IndexOf("Sand", StringComparison.OrdinalIgnoreCase) >= 0
                || weather.defName.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0
                || weather.defName.IndexOf("DryThunderstorm", StringComparison.OrdinalIgnoreCase) >= 0))
                return "沙隐";
            return "";
        }

        internal static float GetTerrainDodge(Pawn defender, Map map)
        {
            return Mathf.Clamp(PokemonElementalComboHelper.GetTerrainAndLightDodgeBonus(defender, map)
                + PokemonSquadSynergyHelper.GetSquadDodgeBonus(defender), 0f, 0.45f);
        }

        internal static string RollDamageMoveEvasion(Pawn defender, Map map, string defenderAbility, bool weatherSuppressed)
        {
            string weatherDodge = GetWeatherDodge(defender, map, defenderAbility, weatherSuppressed);
            if (weatherDodge.Length > 0 && Rand.Chance(0.20f)) return weatherDodge;
            float terrainDodge = GetTerrainDodge(defender, map);
            return terrainDodge > 0.01f && Rand.Chance(terrainDodge) ? "地形身法" : "";
        }

        internal static float GetExpectedHitCount(CompProperties_AbilityPokemonMove move, string attackerAbility)
        {
            if (move.hitCountMax <= 1 || move.hitCountMax < move.hitCountMin) return 1f;
            if (attackerAbility == "连续攻击") return move.hitCountMax;
            if (move.hitCountMin == 2 && move.hitCountMax == 5) return 3.1f;
            return (move.hitCountMin + move.hitCountMax) * 0.5f;
        }

        public static int RollHitCount(int minHits, int maxHits)
        {
            if (maxHits <= 1 || maxHits < minHits)
            {
                return 1;
            }
            if (minHits == maxHits)
            {
                return minHits;
            }
            if (minHits == 2 && maxHits == 5)
            {
                float r = Rand.Value;
                if (r < 0.35f) return 2;
                if (r < 0.70f) return 3;
                if (r < 0.85f) return 4;
                return 5;
            }
            return Rand.RangeInclusive(minHits, maxHits);
        }

        public static void ApplyStatusByDefNameStatic(Pawn p, string defName)
        {
            ApplyStatusByDefNameStatic(p, defName, null);
        }

        public static void ApplyStatusByDefNameStatic(Pawn p, string defName, Pawn attacker)
        {
            if (p == null || p.Dead || string.IsNullOrEmpty(defName) || p.health == null || p.health.hediffSet == null)
            {
                return;
            }
            HediffDef hd = DefDatabase<HediffDef>.GetNamed(defName, false);
            if (hd == null) return;
            CompPokemon cpCheck = p.TryGetComp<CompPokemon>();
            PokemonStatusGroup group = PokemonStatusHelper.Classify(defName);
            bool isStatDown = group == PokemonStatusGroup.StatDrop;
            string targetAb = cpCheck != null ? cpCheck.GetEffectiveAbilityName(p) : "";
            CompPokemon atkCpCheck = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            string atkAbCheck = atkCpCheck != null ? atkCpCheck.GetEffectiveAbilityName(attacker) : "";
            string statusBlock = PokemonStatusHelper.GetApplicationBlock(p, hd, attacker, targetAb, atkAbCheck);
            if (!string.IsNullOrEmpty(statusBlock))
            {
                if (p.Spawned && p.Map != null)
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, statusBlock, new Color(0.92f, 0.90f, 0.55f), 2.0f);
                return;
            }
            bool ignoreDefStatus = PokemonTraitRuntime.IsMoldBreaker(atkAbCheck);
            if (!ignoreDefStatus && targetAb == "精神力" && string.Equals(defName, "PKC_Intimidated", StringComparison.Ordinal))
            {
                return;
            }
            if (!ignoreDefStatus && targetAb == "唱反调" && isStatDown)
            {
                string revDef = "PKC_SwordsDanceBuff";
                if (string.Equals(defName, "PKC_SpAtkDown", StringComparison.Ordinal)) revDef = "PKC_SpAtkUp";
                else if (string.Equals(defName, "PKC_DefDown", StringComparison.Ordinal) || string.Equals(defName, "PKC_SpDefDown", StringComparison.Ordinal)) revDef = "PKC_IronDefenseBuff";
                else if (string.Equals(defName, "PKC_EntryHazardDebuff", StringComparison.Ordinal)) revDef = "PKC_SpeedUp";
                HediffDef revHd = DefDatabase<HediffDef>.GetNamed(revDef, false);
                if (revHd != null && p.health.hediffSet.GetFirstHediffOfDef(revHd) == null)
                {
                    p.health.AddHediff(HediffMaker.MakeHediff(revHd, p, null), null, null, null);
                }
                if (p.Spawned && p.Map != null)
                {
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, "唱反调·逆转强化!", new Color(0.95f, 0.65f, 1.0f), 2.1f);
                }
                return;
            }
            string blockReason;
            if (PokemonTraitRuntime.IsStatusBlockedByTrait(p, defName, attacker, out blockReason))
            {
                if (!string.IsNullOrEmpty(blockReason) && p.Spawned && p.Map != null)
                {
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map, blockReason, new Color(0.92f, 0.90f, 0.55f), 2.0f);
                }
                return;
            }

            bool statusApplied = false;
            if (hd == HediffDefOf.ToxicBuildup)
            {
                Hediff h = p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                if (h == null)
                {
                    h = HediffMaker.MakeHediff(HediffDefOf.ToxicBuildup, p, null);
                    h.Severity = 0.25f;
                    p.health.AddHediff(h, null, null, null);
                }
                else
                {
                    h.Severity = Mathf.Min(1f, h.Severity + 0.20f);
                }
                statusApplied = true;
            }
            else if (p.health.hediffSet.GetFirstHediffOfDef(hd) == null)
            {
                p.health.AddHediff(HediffMaker.MakeHediff(hd, p, null), null, null, null);
                statusApplied = true;
            }

            if (statusApplied)
            {
                PokemonTraitRuntime.TryPropagateSynchronize(p, defName, attacker);
            }

            if (statusApplied && isStatDown && attacker != null && attacker != p
                && GenHostility.HostileTo(p, attacker) && (targetAb == "不服输" || targetAb == "好胜"))
            {
                HediffDef counterHd = targetAb == "不服输" ? PokemonDefOf.PKC_SwordsDanceBuff : PokemonDefOf.PKC_SpAtkUp;
                if (counterHd != null && p.health.hediffSet.GetFirstHediffOfDef(counterHd) == null)
                {
                    p.health.AddHediff(HediffMaker.MakeHediff(counterHd, p, null), null, null, null);
                }
                if (p.Spawned && p.Map != null)
                {
                    MoteMaker.ThrowText(p.Position.ToVector3Shifted(), p.Map,
                        targetAb == "不服输" ? "不服输·斗志爆发!" : "好胜·特攻爆发!",
                        new Color(1.0f, 0.58f, 0.35f), 2.1f);
                }
            }
        }

        public static void HealPawnWoundsStatic(Pawn ally, float amount)
        {
            if (ally == null || ally.Dead || amount <= 0f || ally.health == null || ally.health.hediffSet == null)
            {
                return;
            }
            float pool = amount;
            List<Hediff> hl = new List<Hediff>(ally.health.hediffSet.hediffs);
            for (int i = 0; i < hl.Count && pool > 0f; i++)
            {
                Hediff_Injury inj = hl[i] as Hediff_Injury;
                if (inj != null && !inj.IsPermanent())
                {
                    float delta = Math.Min(pool, inj.Severity);
                    inj.Heal(delta);
                    pool -= delta;
                }
            }
        }

        public static float ComputeMoveDamage(
            Pawn attacker,
            Pawn targetPawn,
            string moveType,
            float overrideBasePower,
            TypeMoveInfo info,
            out bool absorbedByAbility,
            bool suppressCritToast)
        {
            return ComputeMoveDamage(attacker, targetPawn, moveType, "Special", overrideBasePower, info, out absorbedByAbility, suppressCritToast);
        }

        public static float ComputeMoveDamage(
            Pawn attacker,
            Pawn targetPawn,
            string moveType,
            string moveCategory,
            float overrideBasePower,
            TypeMoveInfo info,
            out bool absorbedByAbility,
            bool suppressCritToast)
        {
            return ComputeMoveDamage(
                attacker, targetPawn, moveType, moveCategory, overrideBasePower, info,
                out absorbedByAbility, suppressCritToast, ""
            );
        }

        public static float ComputeMoveDamage(
            Pawn attacker,
            Pawn targetPawn,
            string moveType,
            string moveCategory,
            float overrideBasePower,
            TypeMoveInfo info,
            out bool absorbedByAbility,
            bool suppressCritToast,
            string abilityDefName)
        {
            return ComputeMoveDamage(
                attacker, targetPawn, moveType, moveCategory, overrideBasePower, info,
                out absorbedByAbility, suppressCritToast, abilityDefName, "", 0f
            );
        }

        public static float ComputeMoveDamage(
            Pawn attacker,
            Pawn targetPawn,
            string moveType,
            string moveCategory,
            float overrideBasePower,
            TypeMoveInfo info,
            out bool absorbedByAbility,
            bool suppressCritToast,
            string abilityDefName,
            string moveName,
            float recoilRatio)
        {
            return ComputeMoveDamage(
                attacker, targetPawn, moveType, moveCategory, overrideBasePower, info,
                out absorbedByAbility, suppressCritToast, abilityDefName, moveName, recoilRatio, -1
            );
        }

        public static float ComputeMoveDamage(
            Pawn attacker,
            Pawn targetPawn,
            string moveType,
            string moveCategory,
            float overrideBasePower,
            TypeMoveInfo info,
            out bool absorbedByAbility,
            bool suppressCritToast,
            string abilityDefName,
            string moveName,
            float recoilRatio,
            int metronomeCountOverride)
        {
            PokemonMoveImmunity immunity;
            float damage = ComputeMoveDamage(attacker, targetPawn, moveType, moveCategory, overrideBasePower, info,
                out immunity, suppressCritToast, abilityDefName, moveName, recoilRatio, metronomeCountOverride);
            absorbedByAbility = immunity != PokemonMoveImmunity.None && immunity != PokemonMoveImmunity.Type
                && immunity != PokemonMoveImmunity.Protection;
            if (absorbedByAbility) PokemonTraitRuntime.ApplyImmunityReaction(targetPawn, immunity);
            return damage;
        }

        internal static float ComputeMoveDamage(
            Pawn attacker, Pawn targetPawn, string moveType, string moveCategory, float overrideBasePower,
            TypeMoveInfo info, out PokemonMoveImmunity immunity, bool suppressCritToast, string abilityDefName,
            string moveName, float recoilRatio, int metronomeCountOverride = -1, bool predict = false, bool electricCharge = false)
        {
            IList<string> moveTags = PokemonMoveTags.ForMove(abilityDefName);
            immunity = PokemonMoveImmunity.None;
            int level = 10;
            int moveTier = 0;
            int ivPot = 15;
            bool isShiny = false;
            bool isSpecial = false;
            bool stab = true;
            float critChance = 1.0f / 16.0f;
            string atkAbility = "";
            bool isPhysical = string.Equals(moveCategory, "Physical", StringComparison.Ordinal);

            CompPokemon atkComp = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            float skinMult = 1.0f;
            if (atkComp != null)
            {
                moveType = PokemonTraitRuntime.ResolveEffectiveMoveType(attacker, atkComp, abilityDefName, moveName, moveType, out skinMult);
                level = atkComp.EffectiveLevel;
                moveTier = atkComp.movePowerTier;
                ivPot = atkComp.ivPotential;
                isShiny = atkComp.isShiny;
                isSpecial = atkComp.Props.isLegendary || atkComp.Props.isRareSpecial;
                atkAbility = atkComp.GetEffectiveAbilityName(attacker);
                stab = atkComp.HasType(moveType);
                if (!stab && attacker.health != null && attacker.health.hediffSet != null
                    && PokemonDefOf.PKC_TransformedForm != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TransformedForm) != null
                    && !string.IsNullOrEmpty(atkComp.transformedType)
                    && string.Equals(atkComp.transformedType, moveType, StringComparison.Ordinal))
                {
                    stab = true;
                }
                if (atkComp.friendship >= 180)
                {
                    critChance = 1.0f / 10.0f;
                }
                if (atkComp.HasRimTrait("谨慎射手"))
                {
                    critChance = Mathf.Min(0.45f, critChance * 1.8f);
                }
                if (string.Equals(atkComp.heldItemDefName, "PKC_ScopeLens", StringComparison.Ordinal))
                {
                    critChance = Mathf.Min(0.55f, critChance + 0.18f);
                }
                else if (string.Equals(atkComp.heldItemDefName, "PKC_RazorClaw", StringComparison.Ordinal))
                {
                    critChance = Mathf.Min(0.55f, critChance + 0.12f);
                }
            }

            CompPokemon defComp = targetPawn != null ? targetPawn.TryGetComp<CompPokemon>() : null;
            bool ignoreDef = PokemonTraitRuntime.IsMoldBreaker(atkAbility);
            float rawTypeEffectiveness = 1.0f;
            float defAbilityEffMult = 1.0f;
            string defAbility = defComp != null ? defComp.GetEffectiveAbilityName(targetPawn) : "";
            if (moveType == "星晶")
            {
                rawTypeEffectiveness = (defComp != null && defComp.IsTerastallized(targetPawn)) ? 2.0f : 1.15f;
            }
            else if (defComp != null)
            {
                string defT1, defT2;
                defComp.GetDefenseTypes(targetPawn, out defT1, out defT2);
                rawTypeEffectiveness = ComputeRawTypeEffectiveness(moveType, defT1, defT2, atkAbility);
                // 德尔塔气流与棱镜装甲不受破格无视，且不改写 rawTypeEffectiveness
                if (defAbility == "德尔塔气流" && rawTypeEffectiveness >= 1.9f && (defT1 == "飞行" || defT2 == "飞行") && (moveType == "电" || moveType == "冰" || moveType == "岩石"))
                {
                    defAbilityEffMult *= 0.5f;
                }
                if (defAbility == "棱镜装甲" && rawTypeEffectiveness >= 1.9f)
                {
                    defAbilityEffMult *= 0.75f;
                }
                if (!ignoreDef)
                {
                    if (defAbility == "太晶甲壳" && rawTypeEffectiveness > 0.5f
                        && targetPawn.health != null && targetPawn.health.summaryHealth != null
                        && targetPawn.health.summaryHealth.SummaryHealthPercent >= 0.95f)
                    {
                        defAbilityEffMult *= (0.5f / rawTypeEffectiveness);
                    }
                    if (defAbility == "厚脂肪" && (moveType == "火" || moveType == "冰"))
                    {
                        defAbilityEffMult *= 0.5f;
                    }
                    if (defAbility == "耐热" && moveType == "火")
                    {
                        defAbilityEffMult *= 0.5f;
                    }
                    if (defAbility == "干燥皮肤" && moveType == "火")
                    {
                        defAbilityEffMult *= 1.25f;
                    }
                    if ((defAbility == "过滤" || defAbility == "坚硬岩石") && rawTypeEffectiveness >= 1.9f)
                    {
                        defAbilityEffMult *= 0.75f;
                    }
                }
            }
            immunity = PokemonTraitRuntime.EvaluateMoveImmunity(
                targetPawn, defComp, atkAbility, defAbility, moveType, abilityDefName, rawTypeEffectiveness);
            float baseP = overrideBasePower > 0.1f ? overrideBasePower : info.basePower;
            if (immunity == PokemonMoveImmunity.Protection) return baseP;
            if (immunity != PokemonMoveImmunity.None) return 0f;
            if (rawTypeEffectiveness <= 0.55f && atkAbility == "有色眼镜")
            {
                defAbilityEffMult *= 1.50f;
            }

            float levelFactor = 0.80f + Mathf.Min(level, 80) * 0.014f;
            float tierFactor = 1.0f + moveTier * 0.14f;
            float ivFactor = 0.94f + (ivPot / 31f) * 0.16f;
            bool isTeraStabMatch = atkComp != null && atkComp.IsTerastallized(attacker)
                && string.Equals(atkComp.GetTeraType(), moveType, StringComparison.Ordinal);
            float stabFactor = 1.0f;
            if (isTeraStabMatch)
            {
                stabFactor = stab ? (atkAbility == "适应力" ? 1.75f : 1.60f) : 1.35f;
            }
            else if (stab)
            {
                stabFactor = atkAbility == "适应力" ? 1.50f : 1.25f;
            }
            float watchPostFactor = (attacker != null && PokemonDefOf.PKC_WatchPostBuff != null
                && attacker.health != null && attacker.health.hediffSet != null
                && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_WatchPostBuff) != null) ? 1.10f : 1.0f;
            float setDmgMult = RimPokeMod.Settings.moveDamageMultiplier;
            Map map = attacker != null ? attacker.Map : null;
            bool weatherSuppressed = PokemonTraitRuntime.IsWeatherSuppressed(map, attacker, targetPawn);
            float weatherFactor = weatherSuppressed
                ? 1.0f : PokemonTypeChart.GetWeatherMultiplier(map, moveType);
            float extraCrit;
            float critDamageMult;
            PokemonTraitRuntime.EvaluateCritModifiers(attacker, targetPawn, atkAbility, defAbility, out extraCrit, out critDamageMult);
            float finalCritChance = extraCrit > -100f ? Mathf.Clamp01(critChance + extraCrit) : 0f;
            float critFactor = 1f;
            if (predict) critFactor = Mathf.Lerp(1f, critDamageMult, finalCritChance);
            else if (finalCritChance > 0f && Rand.Chance(finalCritChance)) critFactor = critDamageMult;
            float shinyFactor = isShiny ? 1.12f : 1.0f;
            float specialFactor = isSpecial ? 1.25f : 1.0f;
            float statRatioFactor = atkComp != null ? atkComp.GetStatRatioForDamage(isPhysical, defComp) : 1.0f;

            float traitAtkFactor = 1.0f;
            if (atkAbility == "技术高手" && baseP <= 15f)
            {
                traitAtkFactor *= 1.32f;
            }
            if (atkAbility == "强行")
            {
                traitAtkFactor *= 1.20f;
            }
            if ((atkAbility == "铁拳" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Punch))
                || (atkAbility == "锋锐" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Slicing))
                || (atkAbility == "强壮之颚" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Bite))
                || (atkAbility == "超级发射器" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Pulse)))
            {
                traitAtkFactor *= 1.16f;
            }

            float lowHpFactor = 1.0f;
            if (attacker != null && attacker.health != null && attacker.health.summaryHealth != null
                && attacker.health.summaryHealth.SummaryHealthPercent <= 0.35f)
            {
                if ((atkAbility == "猛火" && moveType == "火")
                    || (atkAbility == "激流" && moveType == "水")
                    || (atkAbility == "茂盛" && moveType == "草")
                    || (atkAbility == "虫之预感" && moveType == "虫"))
                {
                    lowHpFactor = 1.50f;
                }
            }

            float wallDefFactor = 1.0f;
            bool defHasLightClay = defComp != null && string.Equals(defComp.heldItemDefName, "PKC_LightClay", StringComparison.Ordinal);
            float screenMult = defHasLightClay ? 0.58f : 0.68f;
            float veilMult = defHasLightClay ? 0.62f : 0.72f;
            if (targetPawn != null && targetPawn.health != null && targetPawn.health.hediffSet != null)
            {
                if (isPhysical && PokemonDefOf.PKC_ReflectWall != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ReflectWall) != null)
                    wallDefFactor *= screenMult;
                if (!isPhysical && PokemonDefOf.PKC_LightScreenWall != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_LightScreenWall) != null)
                    wallDefFactor *= screenMult;
                if (PokemonDefOf.PKC_AuroraVeilWall != null && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_AuroraVeilWall) != null)
                    wallDefFactor *= veilMult;
            }

            float flashFireFactor = 1.0f;
            float megaFactor = 1.0f;
            float typeBoostFactor = 1.0f;
            float terrainFactor = 1.0f;
            float heldDmgFactor = 1.0f;
            if (attacker != null && attacker.health != null && attacker.health.hediffSet != null)
            {
                if (moveType == "火" && PokemonDefOf.PKC_FlashFireBoost != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FlashFireBoost) != null)
                {
                    flashFireFactor = 1.30f;
                }
                if (PokemonDefOf.PKC_MegaAwakening != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
                {
                    megaFactor = 1.35f;
                }
                if (PokemonDefOf.PKC_TypeBoost != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_TypeBoost) != null)
                {
                    typeBoostFactor = 1.20f;
                }
                if (moveType == "电" && PokemonDefOf.PKC_Terrain_Electric != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Electric) != null)
                {
                    terrainFactor *= 1.30f;
                }
                else if (moveType == "草" && PokemonDefOf.PKC_Terrain_Grassy != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Grassy) != null)
                {
                    terrainFactor *= 1.30f;
                }
                else if (moveType == "超能力" && PokemonDefOf.PKC_Terrain_Psychic != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Psychic) != null)
                {
                    terrainFactor *= 1.30f;
                }
            }
            if (moveType == "龙" && targetPawn != null && targetPawn.health != null && targetPawn.health.hediffSet != null
                && PokemonDefOf.PKC_Terrain_Misty != null
                && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Misty) != null)
            {
                terrainFactor *= 0.60f;
            }
            if (atkComp != null && !string.IsNullOrEmpty(atkComp.heldItemDefName))
            {
                string hd = atkComp.heldItemDefName;
                string spk = atkComp.Props.speciesKey ?? "";
                if (hd == "PKC_LifeOrb") heldDmgFactor *= 1.30f;
                else if (hd == "PKC_ExpertBelt" && rawTypeEffectiveness >= 1.9f) heldDmgFactor *= 1.25f;
                else if (hd == "PKC_WideLens") heldDmgFactor *= 1.10f;
                else if (hd == "PKC_MetronomeItem")
                {
                    int metCnt = metronomeCountOverride >= 0 ? metronomeCountOverride : atkComp.consecutiveMoveCount;
                    if (metCnt > 0)
                    {
                        heldDmgFactor *= (1.0f + Mathf.Min(5, metCnt) * 0.12f);
                    }
                }
                else if (hd == "PKC_SoulDew" && (spk == "latias" || spk == "latios") && (moveType == "超能力" || moveType == "龙"))
                {
                    heldDmgFactor *= 1.35f;
                }
                else if (hd == "PKC_RustedRelic" && (spk == "zacian" || spk == "zamazenta") && moveType == "钢")
                {
                    heldDmgFactor *= 1.25f;
                }
                else if (hd == "PKC_OriginOrb"
                    && (spk == "dialga" || spk == "palkia" || spk == "giratina")
                    && (moveType == "龙" || moveType == "钢" || moveType == "水" || moveType == "幽灵"))
                {
                    heldDmgFactor *= 1.35f;
                }
                else if (!weatherSuppressed && hd == "PKC_HeatRock" && moveType == "火" && map != null && map.weatherManager != null && map.weatherManager.curWeather != null
                    && map.weatherManager.curWeather.rainRate < 0.05f && GenLocalDate.HourInteger(map) >= 7 && GenLocalDate.HourInteger(map) <= 18)
                {
                    heldDmgFactor *= 1.15f;
                }
                else if (!weatherSuppressed && hd == "PKC_DampRock" && moveType == "水" && map != null && map.weatherManager != null && map.weatherManager.curWeather != null
                    && map.weatherManager.curWeather.rainRate > 0.05f)
                {
                    heldDmgFactor *= 1.15f;
                }
                else if (!weatherSuppressed && hd == "PKC_IcyRock" && moveType == "冰" && map != null && map.weatherManager != null && map.weatherManager.curWeather != null
                    && (map.weatherManager.curWeather.snowRate > 0.05f || map.mapTemperature.OutdoorTemp <= 2f))
                {
                    heldDmgFactor *= 1.15f;
                }
                else if (!weatherSuppressed && hd == "PKC_SmoothRock" && (moveType == "岩石" || moveType == "地面" || moveType == "钢")
                    && map != null && map.weatherManager != null && map.weatherManager.curWeather != null
                    && map.weatherManager.curWeather.windSpeedFactor >= 1.2f)
                {
                    heldDmgFactor *= 1.15f;
                }

                string boostElem = PokemonHeldItemHelper.GetTypeBoostElement(hd);
                if (!string.IsNullOrEmpty(boostElem) && string.Equals(boostElem, moveType, StringComparison.Ordinal))
                {
                    heldDmgFactor *= 1.25f;
                }
                else if (hd == "PKC_BoosterEnergy") heldDmgFactor *= 1.25f;
                else if (hd == "PKC_PunchingGlove" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Punch)) heldDmgFactor *= 1.18f;
                else if (hd == "PKC_ThroatSpray" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Sound)) heldDmgFactor *= 1.20f;
                else if (hd == "PKC_LoadedDice") heldDmgFactor *= 1.18f;
                else if (hd == "PKC_PowerHerb") heldDmgFactor *= 1.16f;
                else if (hd == "PKC_FlyingGem" && moveType == "飞行") heldDmgFactor *= 1.35f;
                else if (hd == "PKC_BurnDrive" && moveType == "火") heldDmgFactor *= 1.25f;
                else if (hd == "PKC_ShockDrive" && moveType == "电") heldDmgFactor *= 1.25f;
                else if (hd == "PKC_ChillDrive" && moveType == "冰") heldDmgFactor *= 1.25f;
                else if (hd == "PKC_DouseDrive" && moveType == "水") heldDmgFactor *= 1.25f;
                else if ((hd == "PKC_TealMask" && moveType == "草")
                    || (hd == "PKC_WellspringMask" && moveType == "水")
                    || (hd == "PKC_HearthflameMask" && moveType == "火")
                    || (hd == "PKC_CornerstoneMask" && moveType == "岩石"))
                {
                    heldDmgFactor *= 1.22f;
                }
            }

            float brainForceFactor = (atkAbility == "脑核之力" && rawTypeEffectiveness >= 1.9f) ? 1.30f : 1.0f;
            float megaContactFactor = (atkAbility == "硬爪" && PokemonMoveTags.Has(moveTags, PokemonMoveTags.Contact)) ? 1.25f : 1.0f;
            float v54TraitFactor = 1.0f;
            if (atkAbility == "火焰鬃毛" && moveType == "火") v54TraitFactor *= 1.50f;
            if (atkAbility == "一猩一意" && isPhysical) v54TraitFactor *= 1.40f;
            if (atkAbility == "强子引擎" && !isPhysical) v54TraitFactor *= 1.30f;
            if (atkAbility == "超级日光" && (moveType == "火" || moveType == "草")) v54TraitFactor *= 1.25f;
            if (atkAbility == "贯穿钻" || atkAbility == "穿透") wallDefFactor = 1.0f;
            if (atkAbility == "速击")
            {
                if (predict) v54TraitFactor *= Mathf.Lerp(1f, 1.22f, 0.30f);
                else if (Rand.Chance(0.30f)) v54TraitFactor *= 1.22f;
            }
            if (atkAbility == "愤怒甲壳" && attacker != null && attacker.health != null && attacker.health.summaryHealth != null && attacker.health.summaryHealth.SummaryHealthPercent <= 0.55f) v54TraitFactor *= 1.30f;
            if (defComp != null)
            {
                if (!ignoreDef && defAbility == "波导防护" && isPhysical) v54TraitFactor *= 0.50f;
                if (defAbility == "面影辉映") v54TraitFactor *= 0.82f;
                if (defAbility == "群聚变形" && targetPawn.health != null && targetPawn.health.summaryHealth != null && targetPawn.health.summaryHealth.SummaryHealthPercent <= 0.50f) v54TraitFactor *= 0.72f;
                if (defAbility == "灾祸之简" && isPhysical) v54TraitFactor *= 0.75f;
                if (defAbility == "灾祸之鼎" && !isPhysical) v54TraitFactor *= 0.75f;
            }
            if (atkAbility == "灾祸之剑" && isPhysical) v54TraitFactor *= 1.25f;
            if (atkComp != null && attacker != null && attacker.Map != null && attacker.Spawned)
            {
                IReadOnlyList<Pawn> nearbyAllies = PokemonTraitRuntime.SafeGetFactionPawns(attacker.Map, attacker.Faction);
                if (nearbyAllies != null)
                {
                    for (int ai = 0; ai < nearbyAllies.Count; ai++)
                    {
                        Pawn ally = nearbyAllies[ai];
                        if (ally == null || ally == attacker || ally.Dead || !ally.Spawned) continue;
                        if (ally.Position.DistanceToSquared(attacker.Position) > 25) continue;
                        CompPokemon ac = ally.TryGetComp<CompPokemon>();
                        if (ac != null && ac.GetEffectiveAbilityName(ally) == "能量点")
                        {
                            v54TraitFactor *= 1.25f;
                            break;
                        }
                    }
                }
            }
            float dynamaxMult = (attacker != null && PokemonDefOf.PKC_Dynamaxed != null
                && attacker.health != null && attacker.health.hediffSet != null
                && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null) ? 1.38f : 1.0f;
            float trainerSynergyFactor = PokemonTrainerGearHelper.HasNearbySynergyTrainer(attacker) ? 1.10f : 1.0f;
            float mechCounterFactor = (RimPokeMod.Settings.allowElementalEnvEffects
                && moveType == "电" && targetPawn != null && targetPawn.RaceProps != null
                && targetPawn.RaceProps.IsMechanoid) ? 1.35f : 1.0f;
            float insectCounterFactor = (RimPokeMod.Settings.allowElementalEnvEffects
                && (moveType == "火" || moveType == "飞行" || moveType == "岩石")
                && targetPawn != null && targetPawn.RaceProps != null
                && targetPawn.RaceProps.Insect && targetPawn.TryGetComp<CompPokemon>() == null) ? 1.35f : 1.0f;
            string dummyComboTag;
            bool dummyDreamHeal;
            float comboFactor = PokemonElementalComboHelper.EvaluateComboMultiplier(
                attacker, targetPawn, moveType, abilityDefName, out dummyComboTag, out dummyDreamHeal);
            float terrainLightFactor = PokemonElementalComboHelper.GetTerrainAndLightDamageMult(attacker, targetPawn, map, moveType);
            float squadDmgFactor = PokemonSquadSynergyHelper.GetSquadDamageMult(attacker, targetPawn, moveType);
            float squadDefFactor = PokemonSquadSynergyHelper.GetSquadDefenseMult(targetPawn, moveType);

            float traitRuntimeAtk = PokemonTraitRuntime.GetAttackDamageMultiplier(
                attacker, targetPawn, atkAbility, defAbility,
                moveType, moveName, isPhysical, recoilRatio, moveTags);
            float traitRuntimeDef = PokemonTraitRuntime.GetDefenseDamageMultiplier(
                attacker, targetPawn, atkAbility, defAbility,
                moveType, moveName, abilityDefName, isPhysical);

            bool boostedByCharge = electricCharge || (predict && moveType == "电"
                && PokemonTraitRuntime.HasStatus(attacker, PokemonDefOf.PKC_ElectricCharge));
            float chargeFactor = boostedByCharge ? PokemonTraitRuntime.ElectricChargeMultiplier : 1f;
            return baseP * levelFactor * tierFactor * ivFactor * statRatioFactor * traitAtkFactor * chargeFactor
                * stabFactor * skinMult * weatherFactor * critFactor * lowHpFactor * flashFireFactor
                * megaFactor * megaContactFactor * brainForceFactor * v54TraitFactor * traitRuntimeAtk * traitRuntimeDef
                * dynamaxMult * shinyFactor * specialFactor
                * typeBoostFactor * wallDefFactor * terrainFactor * heldDmgFactor * watchPostFactor
                * trainerSynergyFactor * mechCounterFactor * insectCounterFactor * comboFactor * terrainLightFactor
                * squadDmgFactor * squadDefFactor * setDmgMult * rawTypeEffectiveness * defAbilityEffMult;
        }

        public static void ApplyElementalEnvironmentEffect(Pawn attacker, Pawn targetPawn, IntVec3 pos, Map map, string moveType, float power)
        {
            if (!RimPokeMod.Settings.allowElementalEnvEffects || map == null || !pos.InBounds(map))
            {
                return;
            }
            if (moveType == "电" && targetPawn != null && !targetPawn.Dead
                && targetPawn.RaceProps != null && targetPawn.RaceProps.IsMechanoid
                && DamageDefOf.EMP != null && Rand.Chance(0.45f))
            {
                float empAmt = Mathf.Clamp(power * 0.25f, 4f, 18f);
                DamageInfo empDinfo = new DamageInfo(DamageDefOf.EMP, empAmt, 0f, -1f, attacker, null, null, DamageInfo.SourceCategory.ThingOrUnknown, targetPawn, false, false, QualityCategory.Normal, false, false);
                targetPawn.TakeDamage(empDinfo);
                MoteMaker.ThrowText(pos.ToVector3Shifted(), map, "电弧EMP·克制机械!", new Color(0.55f, 0.92f, 1.0f), 2.1f);
            }
            if ((moveType == "火" || moveType == "飞行" || moveType == "岩石")
                && targetPawn != null && !targetPawn.Dead
                && targetPawn.RaceProps != null && targetPawn.RaceProps.Insect
                && targetPawn.TryGetComp<CompPokemon>() == null)
            {
                if (moveType == "火" && Rand.Chance(0.45f))
                {
                    if (DamageDefOf.Burn != null)
                    {
                        float burnAmt = Mathf.Clamp(power * 0.22f, 4f, 16f);
                        DamageInfo burnDinfo = new DamageInfo(DamageDefOf.Burn, burnAmt, 0f, -1f, attacker, null, null, DamageInfo.SourceCategory.ThingOrUnknown, targetPawn, false, false, QualityCategory.Normal, false, false);
                        targetPawn.TakeDamage(burnDinfo);
                    }
                    if (PokemonDefOf.PKC_ElementBurn != null && targetPawn.health != null && targetPawn.health.hediffSet != null
                        && targetPawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) == null)
                    {
                        targetPawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ElementBurn, targetPawn, null), null, null, null);
                    }
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, "烈焰焚虫·克制虫族!", new Color(1.0f, 0.56f, 0.26f), 2.1f);
                }
            }
            if (moveType == "火" || moveType == "飞行" || moveType == "岩石")
            {
                foreach (IntVec3 hc in GenRadial.RadialCellsAround(pos, 2.2f, true))
                {
                    if (!hc.InBounds(map)) continue;
                    List<Thing> htl = new List<Thing>(hc.GetThingList(map));
                    for (int hi = 0; hi < htl.Count; hi++)
                    {
                        Hive hive = htl[hi] as Hive;
                        if (hive != null && !hive.Destroyed)
                        {
                            float hiveDmg = Mathf.Clamp(power * 0.45f, 8f, 26f);
                            DamageDef hd = (moveType == "火" && DamageDefOf.Burn != null) ? DamageDefOf.Burn : DamageDefOf.Blunt;
                            hive.TakeDamage(new DamageInfo(hd, hiveDmg, 0f, -1f, attacker, null, null, DamageInfo.SourceCategory.ThingOrUnknown, hive, false, false, QualityCategory.Normal, false, false));
                            if (hive.Destroyed && attacker != null && attacker.Faction == Faction.OfPlayer)
                            {
                                ThingDef jellyDef = ThingDefOf.InsectJelly;
                                if (jellyDef != null)
                                {
                                    Thing jelly = ThingMaker.MakeThing(jellyDef, null);
                                    jelly.stackCount = Rand.RangeInclusive(6, 12);
                                    GenPlace.TryPlaceThing(jelly, hc, map, ThingPlaceMode.Near);
                                    MoteMaker.ThrowText(hc.ToVector3Shifted(), map, "清剿虫巢·额外虫胶!", new Color(0.98f, 0.85f, 0.35f), 2.3f);
                                }
                            }
                        }
                    }
                }
            }
            if (moveType == "水" || moveType == "冰")
            {
                if (moveType == "冰")
                {
                    Room rm = pos.GetRoom(map);
                    if (rm != null && !rm.UsesOutdoorTemperature)
                    {
                        GenTemperature.PushHeat(pos, map, -18f);
                    }
                }
                float rad = moveType == "水" ? 1.8f : 1.4f;
                int extCount = 0;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, rad, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Fire f = tl[i] as Fire;
                        if (f != null && !f.Destroyed)
                        {
                            f.Destroy(DestroyMode.Vanish);
                            extCount++;
                        }
                    }
                }
                if (extCount > 0)
                {
                    FleckMaker.ThrowMetaPuff(pos.ToVector3Shifted(), map);
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, "元素扑灭火焰!", new Color(0.45f, 0.85f, 1.0f), 2.0f);
                }
            }
            if (moveType == "火" && RimPokeMod.Settings.allowFireMoveIgnition)
            {
                bool inHome = map.IsPlayerHome && map.areaManager != null && map.areaManager.Home != null && map.areaManager.Home[pos];
                if (!inHome && !pos.GetTerrain(map).IsWater && Rand.Chance(0.32f))
                {
                    FireUtility.TryStartFireIn(pos, map, 0.35f, attacker);
                }
            }
        }

        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            Map map = this.Map;
            IntVec3 pos = this.Position;
            Pawn attacker = this.launcher as Pawn;

            if (blockedByShield || hitThing == null)
            {
                base.Impact(hitThing, blockedByShield);
                return;
            }
            if (RimPokeMod.Settings.friendlyFireSafe && attacker != null && attacker.Faction == Faction.OfPlayer)
            {
                Pawn hpCheck = hitThing as Pawn;
                if (hpCheck != null && hpCheck.Faction == Faction.OfPlayer && !GenHostility.HostileTo(attacker, hpCheck))
                {
                    base.Impact(null, false);
                    return;
                }
                if (hitThing is Building && hitThing.Faction == Faction.OfPlayer)
                {
                    base.Impact(null, false);
                    return;
                }
            }

            CompPokemon atkComp = attacker != null ? attacker.TryGetComp<CompPokemon>() : null;
            string rawMoveType = this.overrideMoveType;
            if (string.IsNullOrEmpty(rawMoveType) && atkComp != null)
            {
                rawMoveType = string.IsNullOrEmpty(atkComp.Props.primaryType) ? "一般" : atkComp.Props.primaryType;
            }
            if (string.IsNullOrEmpty(rawMoveType))
            {
                rawMoveType = "一般";
            }
            float outerSkinMult;
            string rawShownName = !string.IsNullOrEmpty(this.overrideMoveName) ? this.overrideMoveName : "";
            string moveType = atkComp != null
                ? PokemonTraitRuntime.ResolveEffectiveMoveType(attacker, atkComp, this.overrideAbilityDefName, rawShownName, rawMoveType, out outerSkinMult)
                : rawMoveType;

            TypeMoveInfo info = PokemonTypeChart.GetTypeMoveInfo(moveType);
            string shownMoveName = !string.IsNullOrEmpty(this.overrideMoveName) ? this.overrideMoveName : info.moveName;
            Pawn targetPawn = hitThing as Pawn;
            CompPokemon defComp = targetPawn != null ? targetPawn.TryGetComp<CompPokemon>() : null;
            string impAtkAb = atkComp != null ? atkComp.GetEffectiveAbilityName(attacker) : "";
            string impDefAb = defComp != null ? defComp.GetEffectiveAbilityName(targetPawn) : "";
            bool weatherSuppressed = PokemonTraitRuntime.IsWeatherSuppressed(map, attacker, targetPawn);

            // 命中率与天气必中判定（接入无防守/复眼/奇迹皮肤/蹒跚）
            bool isStatusMoveImpact = string.Equals(this.overrideMoveCategory, "Status", StringComparison.Ordinal);
            bool alwaysHit = IsMoveAlwaysHit(attacker, targetPawn, map, this.overrideAccuracy, this.overrideAlwaysHitWeather);
            if (!alwaysHit && !RollMoveHit(attacker, targetPawn, map, this.overrideAccuracy, this.overrideAlwaysHitWeather, isStatusMoveImpact))
            {
                if (map != null && pos.InBounds(map))
                {
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, shownMoveName + "·未命中!", new Color(0.80f, 0.80f, 0.85f), 2.1f);
                }
                base.Impact(hitThing, blockedByShield);
                return;
            }

            // 闪避判定前移至 ComputeMoveDamage 之前，避免闪避后仍触发属性吸收回血/加 Buff；必中招式豁免闪避
            if (!alwaysHit && defComp != null)
            {
                string evasion = RollDamageMoveEvasion(targetPawn, map, impDefAb, weatherSuppressed || PokemonTraitRuntime.IsMoldBreaker(impAtkAb));
                if (evasion.Length > 0)
                {
                    if (map != null && pos.InBounds(map))
                        MoteMaker.ThrowText(pos.ToVector3Shifted(), map, evasion + "·闪避!", new Color(0.82f, 0.94f, 1.0f), 2.1f);
                    base.Impact(hitThing, blockedByShield);
                    return;
                }
            }

            PokemonMoveImmunity immunity;
            // 传入 rawMoveType，确保 ComputeMoveDamage 内部通过 ResolveEffectiveMoveType 保留皮肤 1.20x 倍率且不重复叠加
            float singleDamage = ComputeMoveDamage(
                attacker, targetPawn, rawMoveType, this.overrideMoveCategory, this.overrideBasePower, info,
                out immunity, false, this.overrideAbilityDefName, shownMoveName, this.overrideRecoilRatio,
                this.overrideMetronomeCount, electricCharge: this.electricCharge
            );
            string evalComboTag;
            bool evalDreamHeal;
            PokemonElementalComboHelper.EvaluateComboMultiplier(
                attacker, targetPawn, moveType, this.overrideAbilityDefName, out evalComboTag, out evalDreamHeal);

            if (immunity != PokemonMoveImmunity.None && immunity != PokemonMoveImmunity.Protection)
            {
                string note = PokemonTraitRuntime.ApplyImmunityReaction(targetPawn, immunity);
                if (map != null && pos.InBounds(map))
                {
                    PokemonTypeChart.SpawnElementalImpactEffects(map, pos, info);
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, shownMoveName + "·" + note + "!", info.textColor, 2.3f);
                }
                base.Impact(hitThing, blockedByShield);
                return;
            }

            float effectiveness = GetTypeEffectiveness(targetPawn, defComp, moveType, impAtkAb);
            float weatherFactor = weatherSuppressed
                ? 1.0f : PokemonTypeChart.GetWeatherMultiplier(map, moveType);

            int hitCount = RollHitCount(this.overrideHitCountMin, this.overrideHitCountMax);
            if (atkComp != null)
            {
                hitCount = PokemonTraitRuntime.AdjustHitCountByTrait(atkComp.GetEffectiveAbilityName(attacker), this.overrideHitCountMax, hitCount);
            }
            if (this.overrideIsOhko && singleDamage > 0f)
            {
                singleDamage *= 2.4f;
            }

            bool isFalseSwipe = string.Equals(this.overrideSpecialBehavior, "falseswipe", StringComparison.Ordinal);
            bool falseSwipeSpared = false;
            IList<string> moveTags = PokemonMoveTags.ForMove(this.overrideAbilityDefName);
            if (isFalseSwipe && immunity == PokemonMoveImmunity.None && targetPawn != null && !targetPawn.Dead
                && (!PokemonTraitRuntime.HasStatus(targetPawn, PokemonDefOf.PKC_SubstituteDecoy)
                    || PokemonMoveTags.BypassesSubstitute(moveTags, impAtkAb)))
            {
                float targetHpPct = targetPawn.health != null && targetPawn.health.summaryHealth != null
                    ? targetPawn.health.summaryHealth.SummaryHealthPercent : 1.0f;
                if (targetHpPct <= 0.38f)
                {
                    singleDamage = 0f;
                    falseSwipeSpared = true;
                    if (!targetPawn.Downed && PokemonDefOf.PKC_SporeSleep != null)
                    {
                        ApplyStatusByDefNameStatic(targetPawn, PokemonDefOf.PKC_SporeSleep.defName, attacker);
                    }
                    if (map != null && pos.InBounds(map))
                    {
                        MoteMaker.ThrowText(pos.ToVector3Shifted(), map, "点到为止·安全击晕!", new Color(0.95f, 0.90f, 0.45f), 2.3f);
                    }
                }
                else
                {
                    singleDamage = Mathf.Min(singleDamage, 9f);
                }
            }

            bool isPhysicalMoveImpact = string.Equals(this.overrideMoveCategory, "Physical", StringComparison.Ordinal);
            bool wasTargetDowned = targetPawn != null && targetPawn.Downed;
            PokemonMoveHitSummary hitSummary = new PokemonMoveHitSummary();
            if (singleDamage > 0f)
            {
                DamageInfo dinfo = new DamageInfo(
                    info.damageDef ?? DamageDefOf.Blunt, singleDamage, 0.35f, this.ExactRotation.eulerAngles.y,
                    this.launcher, null, this.equipmentDef, DamageInfo.SourceCategory.ThingOrUnknown, this.intendedTarget.Thing,
                    true, true, QualityCategory.Normal, true, false
                );
                bool parentalBond = !isFalseSwipe && !this.overrideIsOhko && hitCount == 1 && impAtkAb == "亲子爱";
                hitSummary = PokemonTraitRuntime.ApplyMoveHits(
                    hitThing, dinfo, isPhysicalMoveImpact, impAtkAb, moveTags, moveType, effectiveness, hitCount, parentalBond);
            }
            float totalDealt = hitSummary.HealthDamage;

            // 清除之烟 / 高速旋转：单目标命中后仅清除目标正面增益与壁垒（不误清敌方入场减速）；高速旋转额外清扫施法者周围场地陷阱
            if (hitSummary.ConnectedHits > 0 && string.Equals(this.overrideSpecialBehavior, "clear_effects", StringComparison.Ordinal))
            {
                if (hitSummary.TargetEffectHits > 0 && targetPawn != null && !targetPawn.Dead
                    && this.overrideAbilityDefName != "PKC_Ab_RapidSpin")
                {
                    CompAbilityEffect_PokemonMove.ClearPositiveBuffsOnly(targetPawn);
                    if (map != null && pos.InBounds(map))
                    {
                        MoteMaker.ThrowText(pos.ToVector3Shifted(), map, shownMoveName + "·清除增益!", info.textColor, 2.0f);
                    }
                }
                if (string.Equals(this.overrideAbilityDefName, "PKC_Ab_RapidSpin", StringComparison.Ordinal)
                    && attacker != null && !attacker.Dead && attacker.Spawned && map != null)
                {
                    int clearedHz = 0;
                    foreach (IntVec3 hc in GenRadial.RadialCellsAround(attacker.Position, 2.2f, true))
                    {
                        if (!hc.InBounds(map)) continue;
                        List<Thing> htl = new List<Thing>(hc.GetThingList(map));
                        for (int hi = 0; hi < htl.Count; hi++)
                        {
                            Building_FieldHazard hz = htl[hi] as Building_FieldHazard;
                            if (hz != null && !hz.Destroyed)
                            {
                                hz.Destroy(DestroyMode.Vanish);
                                clearedHz++;
                            }
                        }
                    }
                    if (attacker.health != null && attacker.health.hediffSet != null)
                    {
                        List<Hediff> ahs = new List<Hediff>(attacker.health.hediffSet.hediffs);
                        for (int ai = 0; ai < ahs.Count; ai++)
                        {
                            Hediff ah = ahs[ai];
                            if (ah != null && ((PokemonDefOf.PKC_EntryHazardDebuff != null && ah.def == PokemonDefOf.PKC_EntryHazardDebuff)
                                || (PokemonDefOf.PKC_RootSnare != null && ah.def == PokemonDefOf.PKC_RootSnare)))
                            {
                                attacker.health.RemoveHediff(ah);
                                clearedHz++;
                            }
                        }
                    }
                    if (clearedHz > 0 && attacker.Position.InBounds(map))
                    {
                        MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), map, "高速旋转·清障脱困!", new Color(0.75f, 0.95f, 1.0f), 2.0f);
                    }
                }
            }

            if (totalDealt > 0f && atkComp != null && attacker != null && !attacker.Dead
                && string.Equals(atkComp.heldItemDefName, "PKC_ShellBell", StringComparison.Ordinal))
            {
                HealPawnWoundsStatic(attacker, Mathf.Clamp(totalDealt * 0.22f, 2f, 18f));
            }
            if (totalDealt > 0f && defComp != null && targetPawn != null && !targetPawn.Dead && effectiveness >= 1.9f
                && string.Equals(defComp.heldItemDefName, "PKC_WeaknessPolicy", StringComparison.Ordinal)
                && Find.TickManager.TicksGame >= defComp.heldItemCooldownUntilTick)
            {
                defComp.heldItemCooldownUntilTick = Find.TickManager.TicksGame + 5000;
                ApplyStatusByDefNameStatic(targetPawn, "PKC_SwordsDanceBuff");
                ApplyStatusByDefNameStatic(targetPawn, "PKC_SpAtkUp");
                if (map != null && pos.InBounds(map))
                {
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, "弱点保险爆发!", new Color(1.0f, 0.45f, 0.35f), 2.4f);
                }
            }
            if (hitSummary.TargetEffectHits > 0 && atkComp != null && targetPawn != null && !targetPawn.Dead && !targetPawn.Downed)
            {
                float flinchChance = string.Equals(atkComp.heldItemDefName, "PKC_KingsRock", StringComparison.Ordinal)
                    ? 0.15f
                    : (string.Equals(atkComp.heldItemDefName, "PKC_RazorFang", StringComparison.Ordinal) ? 0.12f : 0f);
                if (flinchChance > 0f && hitSummary.RollTargetEffect(flinchChance))
                {
                    PokemonTraitRuntime.TryApplyFlinch(targetPawn, 85, true);
                }
            }

            // 吸血回复效果（若对手为污泥浆特性，吸血者反受等量毒素反噬）
            if (this.overrideDrainRatio > 0f && totalDealt > 0f && attacker != null && !attacker.Dead)
            {
                float healVal = Mathf.Clamp(totalDealt * this.overrideDrainRatio, 2f, 38f);
                if (defComp != null && defComp.GetEffectiveAbilityName(targetPawn) == "污泥浆")
                {
                    DamageInfo oozeDmg = new DamageInfo(
                        DamageDefOf.Burn, healVal * 0.65f, 0f, -1f, targetPawn, null, null,
                        DamageInfo.SourceCategory.ThingOrUnknown, attacker, false, false, QualityCategory.Normal, false, false
                    );
                    attacker.TakeDamage(oozeDmg);
                    if (attacker.Spawned && attacker.Map != null)
                    {
                        MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), attacker.Map, "污泥浆·反噬吸血!", new Color(0.75f, 0.35f, 0.85f), 2.1f);
                    }
                }
                else
                {
                    HealPawnWoundsStatic(attacker, healVal);
                    if (attacker.Spawned && attacker.Map != null)
                    {
                        FleckMaker.ThrowDustPuffThick(attacker.Position.ToVector3Shifted(), attacker.Map, 1.3f, new Color(0.55f, 1.0f, 0.65f));
                    }
                }
            }

            // 反伤效果（温和扣除且尊重濒死保护；魔法防守/坚硬脑袋免疫反伤）
            float recoilDamageBasis = totalDealt + hitSummary.SubstituteDamage;
            if (this.overrideRecoilRatio > 0f && recoilDamageBasis > 0f && attacker != null && !attacker.Dead
                && (atkComp == null || !PokemonTraitRuntime.IsRecoilImmune(atkComp.GetEffectiveAbilityName(attacker))))
            {
                float recoilDmg = Mathf.Clamp(recoilDamageBasis * this.overrideRecoilRatio * 0.45f, 1.5f, 12f);
                DamageInfo rinfo = new DamageInfo(
                    DamageDefOf.Blunt, recoilDmg, 0f, -1f, attacker, null, null,
                    DamageInfo.SourceCategory.ThingOrUnknown, attacker, false, false, QualityCategory.Normal, false, false
                );
                attacker.TakeDamage(rinfo);
            }

            // 施法者自身能力强化或敌方异常/削弱
            if (hitSummary.ConnectedHits > 0 && !string.IsNullOrEmpty(this.overrideSelfBoostHediff) && attacker != null && !attacker.Dead)
            {
                float chance = this.overrideStatusChance > 0f ? this.overrideStatusChance : 1.0f;
                if (Rand.Chance(chance))
                {
                    ApplyStatusByDefNameStatic(attacker, this.overrideSelfBoostHediff);
                }
            }

            if (targetPawn != null && !targetPawn.Dead && hitSummary.TargetEffectHits > 0)
            {
                float secMult = PokemonTraitRuntime.GetSecondaryEffectChanceMult(
                    atkComp != null ? atkComp.GetEffectiveAbilityName(attacker) : "",
                    defComp != null ? defComp.GetEffectiveAbilityName(targetPawn) : ""
                );
                if (!string.IsNullOrEmpty(this.overrideStatusDefName))
                {
                    float stChance = (this.overrideStatusChance > 0f ? this.overrideStatusChance : 0.20f) * secMult;
                    if (stChance > 0f && hitSummary.RollTargetEffect(Mathf.Clamp01(stChance)))
                    {
                        ApplyStatusByDefNameStatic(targetPawn, this.overrideStatusDefName, attacker);
                    }
                }
                else if (info.statusHediff != null && secMult > 0f && hitSummary.RollTargetEffect(Mathf.Clamp01(info.statusChance * secMult)))
                {
                    ApplyStatusByDefNameStatic(targetPawn, info.statusHediff.defName, attacker);
                }

                if (!string.IsNullOrEmpty(this.overrideFoeDebuffHediff) && secMult > 0f && hitSummary.RollTargetEffect(Mathf.Clamp01((this.overrideStatusChance > 0f ? this.overrideStatusChance : 0.25f) * secMult)))
                {
                    ApplyStatusByDefNameStatic(targetPawn, this.overrideFoeDebuffHediff, attacker);
                }
            }
            if (atkComp != null && targetPawn != null && totalDealt > 0f)
            {
                bool isProjectileMelee = PokemonMoveTags.MakesContact(moveTags, impAtkAb, attacker);
                PokemonTraitRuntime.OnDealDamagePost(attacker, atkComp, targetPawn, totalDealt, isProjectileMelee, wasTargetDowned);
            }
            if (defComp != null && targetPawn != null && totalDealt > 0f)
            {
                PokemonTraitRuntime.OnHitByElementalMove(attacker, targetPawn, defComp, moveType, isPhysicalMoveImpact, totalDealt);
            }

            if (string.Equals(this.overrideSpecialBehavior, "payday", StringComparison.Ordinal)
                && attacker != null && attacker.Faction == Faction.OfPlayer && totalDealt > 0f && map != null && pos.InBounds(map))
            {
                int coins = Rand.RangeInclusive(12, 26);
                if (atkComp != null && string.Equals(atkComp.heldItemDefName, "PKC_AmuletCoin", StringComparison.Ordinal))
                {
                    coins *= 2;
                }
                if (ThingDefOf.Silver != null)
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
                    silver.stackCount = coins;
                    GenPlace.TryPlaceThing(silver, pos, map, ThingPlaceMode.Near, null, null, default(Rot4));
                    MoteMaker.ThrowText(pos.ToVector3Shifted(), map, string.Format("聚宝功·掉落白银×{0}!", coins), new Color(1.0f, 0.92f, 0.40f), 2.3f);
                }
            }

            if (map != null && pos.InBounds(map) && !falseSwipeSpared)
            {
                PokemonTypeChart.SpawnElementalImpactEffects(map, pos, info);
                PokemonVfxHelper.TriggerImpactVisuals(
                    map,
                    attacker != null && attacker.Spawned ? attacker.DrawPos : this.origin,
                    pos.ToVector3Shifted(),
                    this.overrideAbilityDefName,
                    shownMoveName,
                    this.overrideMoveCategory,
                    moveType,
                    info,
                    effectiveness
                );
                PokemonAudio.PlayEffectivenessHit(map, pos, effectiveness);
                string tag = shownMoveName;
                if (hitSummary.ConnectedHits > 1) tag += string.Format("×{0}连击", hitSummary.ConnectedHits);
                if (this.overrideIsOhko && totalDealt > 0f) tag += "[一击必杀!]";
                if (weatherFactor > 1.05f) tag += "[天候+]";
                if (effectiveness >= 1.9f) tag += "·效果绝佳!";
                else if (effectiveness <= 0.01f) tag += "·没有效果";
                else if (effectiveness <= 0.55f) tag += "·效果微弱";
                MoteMaker.ThrowText(pos.ToVector3Shifted(), map, tag, info.textColor, 2.2f);
            }

            if (atkComp != null && attacker != null && !attacker.Dead)
            {
                if (totalDealt > 0f && map != null && pos.InBounds(map)
                    && PokemonDefOf.PKC_Dynamaxed != null && attacker.health != null && attacker.health.hediffSet != null
                    && attacker.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null)
                {
                    PokemonGimmickHelper.ApplyMaxMoveSideEffect(attacker, pos, map, moveType);
                }
            }
            if (totalDealt > 0f && map != null && pos.InBounds(map))
            {
                ApplyElementalEnvironmentEffect(attacker, targetPawn, pos, map, moveType, totalDealt);
                PokemonElementalComboHelper.TriggerComboSideEffects(
                    attacker, targetPawn, pos, map, moveType, this.overrideAbilityDefName, totalDealt, evalComboTag, evalDreamHeal);
                PokemonElementalComboHelper.TryDamageEnemyCoverAt(attacker, pos, map, moveType, singleDamage);
            }
            if (atkComp != null && attacker != null && totalDealt > 0f)
            {
                bool justDefeated = targetPawn != null && !wasTargetDowned && (targetPawn.Dead || targetPawn.Downed);
                if (justDefeated && !attacker.Dead)
                {
                    string killAtkAb = atkComp.GetEffectiveAbilityName(attacker);
                    if (killAtkAb == "自信过度")
                    {
                        ApplyStatusByDefNameStatic(attacker, "PKC_SwordsDanceBuff");
                    }
                    else if (killAtkAb == "异兽提升")
                    {
                        string boostDef = atkComp.Props != null && atkComp.Props.baseSpA > atkComp.Props.baseAtk
                            ? "PKC_SpAtkUp" : "PKC_SwordsDanceBuff";
                        ApplyStatusByDefNameStatic(attacker, boostDef);
                        if (attacker.Spawned && attacker.Map != null)
                        {
                            MoteMaker.ThrowText(attacker.Position.ToVector3Shifted(), attacker.Map, "异兽提升!", new Color(0.85f, 0.55f, 1.0f), 2.1f);
                        }
                    }
                    atkComp.TryAutoAwakenBattleBondOnKill(attacker);
                }
                if (attacker.Faction == Faction.OfPlayer)
                {
                    atkComp.AddExperience(6, true);
                    if (justDefeated)
                    {
                        atkComp.GrantEvFromDefeated(targetPawn);
                        RimPokeMechanics.TryDarkTypePickpocketLoot(attacker, targetPawn, map);
                    }
                    if (this.overrideBasePower >= 22f)
                    {
                        RimPokeMechanics.TryInflictBattleStrain(attacker, atkComp, true);
                    }
                }
            }
            if (defComp != null && targetPawn != null && !targetPawn.Dead && targetPawn.Faction == Faction.OfPlayer && totalDealt > 0f)
            {
                RimPokeMechanics.TryInflictBattleStrain(targetPawn, defComp, false);
            }

            base.Impact(hitThing, blockedByShield);
        }
    }

    public class JobDriver_CastPokemonMove : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Toil wait = new Toil();
            wait.initAction = delegate
            {
                this.pawn.pather.StopDead();
                Thing t = this.TargetA.Thing;
                if (t == null || t.Destroyed || !t.Spawned)
                {
                    this.EndJobWith(JobCondition.Incompletable);
                    return;
                }
                this.pawn.rotationTracker.FaceTarget(t);
            };
            wait.tickAction = delegate
            {
                Thing t = this.TargetA.Thing;
                if (t == null || t.Destroyed || !t.Spawned)
                {
                    this.EndJobWith(JobCondition.Incompletable);
                    return;
                }
                this.pawn.rotationTracker.FaceTarget(t);
            };
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = 16;
            yield return wait;

            Toil fire = new Toil();
            fire.initAction = delegate
            {
                Thing target = this.TargetA.Thing;
                if (target == null || target.Destroyed || !target.Spawned || this.pawn.Map == null)
                {
                    return;
                }
                CompPokemon comp = this.pawn.TryGetComp<CompPokemon>();
                string chosenType = "一般";
                if (comp != null)
                {
                    comp.nextMoveTick = Find.TickManager.TicksGame + 200;
                    if (this.job.count == 1 && !string.IsNullOrEmpty(comp.Props.secondaryType))
                    {
                        chosenType = comp.Props.secondaryType;
                    }
                    else
                    {
                        chosenType = string.IsNullOrEmpty(comp.Props.primaryType) ? "一般" : comp.Props.primaryType;
                    }
                }
                TypeMoveInfo info = PokemonTypeChart.GetTypeMoveInfo(chosenType);
                if (comp != null)
                {
                    comp.TriggerShootAnim(target.DrawPos - this.pawn.DrawPos, 0.45f);
                }
                if (PokemonVfxHelper.IsBeamMove("", info.moveName, "Special"))
                {
                    PokemonVfxHelper.SpawnBeam(this.pawn.Map, this.pawn.DrawPos, target.DrawPos, info.textColor, 0.52f, 16);
                }
                ThingDef projDef = null;
                if (!string.IsNullOrEmpty(info.projectileDefName))
                {
                    projDef = DefDatabase<ThingDef>.GetNamed(info.projectileDefName, false);
                }
                if (projDef == null)
                {
                    projDef = PokemonDefOf.PKC_ElementalMoveProjectile;
                }
                if (projDef == null)
                {
                    return;
                }

                Projectile proj = (Projectile)GenSpawn.Spawn(projDef, this.pawn.Position, this.pawn.Map, WipeMode.Vanish);
                Projectile_PokemonMove pm = proj as Projectile_PokemonMove;
                if (pm != null)
                {
                    pm.overrideMoveType = chosenType;
                    pm.electricCharge = PokemonTraitRuntime.ConsumeElectricCharge(this.pawn, chosenType);
                }
                proj.Launch(this.pawn, this.pawn.DrawPos, target, target, ProjectileHitFlags.IntendedTarget, false, null, null);
            };
            fire.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return fire;
        }
    }

    public class JobGiver_PokemonElementalAttack : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null)
            {
                return null;
            }
            if (PokemonDefOf.PKC_RestSleep != null && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null)
            {
                return null;
            }
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                return null;
            }

            // 1. 优先使用 RimWorld 原生 Ability 技能系统
            if (pawn.abilities != null && pawn.abilities.AllAbilitiesForReading.Count > 0)
            {
                Job nativeJob = this.TryPickNativeAbilityJob(pawn, comp);
                if (nativeJob != null)
                {
                    return nativeJob;
                }
            }

            // 2. 兼容回退旧的通用远程攻击
            if (PokemonDefOf.PKC_CastElementalMove == null) return null;
            if (Find.TickManager.TicksGame < comp.nextMoveTick) return null;

            Pawn bestTarget = this.FindNearestEnemy(pawn, 0f, 15.0f * 15.0f);
            if (bestTarget == null) return null;
            return JobMaker.MakeJob(PokemonDefOf.PKC_CastElementalMove, bestTarget);
        }

        private Pawn FindNearestEnemy(Pawn pawn, float minDistSq, float maxDistSq)
        {
            Pawn best = null;
            float bestSq = maxDistSq;
            IReadOnlyList<Pawn> allPawns = pawn.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn other = allPawns[i];
                if (other == null || other == pawn || other.Dead || other.Downed || !other.Spawned) continue;
                if (!GenHostility.HostileTo(pawn, other)) continue;
                float dSq = (other.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq < minDistSq || dSq > bestSq) continue;
                if (GenSight.LineOfSight(pawn.Position, other.Position, pawn.Map, true, null, 0, 0))
                {
                    bestSq = dSq;
                    best = other;
                }
            }
            return best;
        }

        private Job TryPickNativeAbilityJob(Pawn pawn, CompPokemon comp)
        {
            List<Ability> abilities = pawn.abilities.AllAbilitiesForReading;
            bool isTaunted = PokemonDefOf.PKC_Taunted != null && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Taunted) != null;
            bool blockStatus = isTaunted || (comp != null && string.Equals(comp.heldItemDefName, "PKC_AssaultVest", StringComparison.Ordinal));
            float rangeMult = 1.0f;
            float hpPct = pawn.health != null && pawn.health.summaryHealth != null
                ? pawn.health.summaryHealth.SummaryHealthPercent
                : 1.0f;

            int tactic = comp != null ? comp.aiTacticPreset : 0;

            // 团队辅助战术或残血自救：优先治疗己方伤员与自身
            if (!blockStatus && (tactic == 3 || hpPct < 0.65f))
            {
                Pawn healTarget = null;
                if (tactic == 3 && pawn.Map != null && pawn.Faction == Faction.OfPlayer)
                {
                    float lowestHp = 0.82f;
                    IReadOnlyList<Pawn> allies = pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                    if (allies != null)
                    {
                        for (int ai = 0; ai < allies.Count; ai++)
                        {
                            Pawn ap = allies[ai];
                            if (ap == null || ap.Dead || ap.Position.DistanceToSquared(pawn.Position) > 196f) continue;
                            float aHp = (ap.health != null && ap.health.summaryHealth != null) ? ap.health.summaryHealth.SummaryHealthPercent : 1.0f;
                            if (aHp < lowestHp)
                            {
                                lowestHp = aHp;
                                healTarget = ap;
                            }
                        }
                    }
                }
                if (healTarget != null || hpPct < 0.65f)
                {
                    Pawn chosenHealTarget = healTarget ?? pawn;
                    for (int i = 0; i < abilities.Count; i++)
                    {
                        Ability ab = abilities[i];
                        if (ab == null || ab.def == null || !ab.CanCast || ab.OnCooldown || !ab.def.aiCanUse) continue;
                        if (comp != null && comp.IsAbilityAutoCastDisabled(ab.def.defName)) continue;
                        CompAbilityEffect_PokemonMove eff = ab.CompOfType<CompAbilityEffect_PokemonMove>();
                        if (eff != null && (eff.Props.moveKind == "heal" || eff.Props.specialBehavior == "cleanse_heal"))
                        {
                            if (eff.Props.specialBehavior == "rest" && (chosenHealTarget != pawn || hpPct >= 0.65f))
                            {
                                continue;
                            }
                            Pawn finalHealTarget = ab.def.targetRequired ? chosenHealTarget : pawn;
                            if (!ab.def.targetRequired && chosenHealTarget != pawn && eff.Props.moveKind == "heal" && hpPct >= 0.82f)
                            {
                                // 自身目标型纯单体治疗不用于给满血自己奶队友（cleanse_heal 群体解异常允许放）
                                if (eff.Props.specialBehavior != "cleanse_heal" && eff.Props.aoeRadius <= 0.1f) continue;
                            }
                            return ab.GetJob(new LocalTargetInfo(finalHealTarget), LocalTargetInfo.Invalid);
                        }
                    }
                }
            }

            float maxFind = 16.0f * rangeMult;
            Pawn bestTarget = this.FindNearestEnemy(pawn, 0f, maxFind * maxFind);
            if (bestTarget == null)
            {
                return null;
            }

            // 接敌且尚未强化时，按 AI 战术决定释放增益技能概率
            float buffProb = tactic == 1 ? 0.85f : (tactic == 3 ? 0.55f : (tactic == 0 ? 0.10f : 0.25f));
            if (!blockStatus && Rand.Chance(buffProb))
            {
                for (int i = 0; i < abilities.Count; i++)
                {
                    Ability ab = abilities[i];
                    if (ab == null || ab.def == null || !ab.CanCast || ab.OnCooldown || !ab.def.aiCanUse) continue;
                    if (comp != null && comp.IsAbilityAutoCastDisabled(ab.def.defName)) continue;
                    CompAbilityEffect_PokemonMove eff = ab.CompOfType<CompAbilityEffect_PokemonMove>();
                    if (eff != null && eff.Props.moveKind == "buff" && !string.IsNullOrEmpty(eff.Props.applyHediffDefName))
                    {
                        HediffDef hd = DefDatabase<HediffDef>.GetNamed(eff.Props.applyHediffDefName, false);
                        if (hd != null && pawn.health != null && pawn.health.hediffSet != null
                            && pawn.health.hediffSet.GetFirstHediffOfDef(hd) == null)
                        {
                            return ab.GetJob(new LocalTargetInfo(pawn), LocalTargetInfo.Invalid);
                        }
                    }
                }
            }

            Ability bestAbility = null;
            float bestScore = 0f;
            string aiAtkAb = comp != null ? comp.GetEffectiveAbilityName(pawn) : "";

            for (int i = 0; i < abilities.Count; i++)
            {
                Ability ab = abilities[i];
                if (ab == null || ab.def == null || !ab.CanCast || ab.OnCooldown || !ab.def.aiCanUse) continue;
                if (comp != null && comp.IsAbilityAutoCastDisabled(ab.def.defName)) continue;
                CompAbilityEffect_PokemonMove eff = ab.CompOfType<CompAbilityEffect_PokemonMove>();
                if (eff == null) continue;
                string mk = eff.Props.moveKind ?? "single";
                string spec = eff.Props.specialBehavior ?? "";
                // 杜绝 AI 主动释放自爆/牺牲技与无效果水溅跃
                if (spec == "selfdestruct" || spec == "splash") continue;
                if (blockStatus && string.Equals(eff.Props.moveCategory, "Status", StringComparison.Ordinal)) continue;
                if (mk != "single" && mk != "aoe" && mk != "status") continue;

                float range = (ab.def.verbProperties != null ? ab.def.verbProperties.range : 16f) * rangeMult;
                float dSq = (bestTarget.Position - pawn.Position).LengthHorizontalSquared;
                if (dSq > range * range) continue;

                float score = ScoreMove(pawn, comp, bestTarget, ab.def, eff.Props, aiAtkAb, tactic);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestAbility = ab;
                }
            }

            if (bestAbility != null)
            {
                Pawn castTarget = bestAbility.def.targetRequired ? bestTarget : pawn;
                return bestAbility.GetJob(new LocalTargetInfo(castTarget), LocalTargetInfo.Invalid);
            }
            return null;
        }

        internal static float ScoreMove(
            Pawn caster, CompPokemon comp, Pawn target, AbilityDef ability, CompProperties_AbilityPokemonMove move,
            string attackerAbility, int tactic)
        {
            float skin;
            string moveType = PokemonTraitRuntime.ResolveEffectiveMoveType(caster, comp, ability.defName, ability.label, move.moveType, out skin);
            bool isStatus = move.moveCategory == "Status" || move.moveKind == "status";
            bool isArea = move.moveKind == "aoe" || (isStatus && move.aoeRadius > 0.1f);
            if (!isArea) return ScoreMoveTarget(caster, target, ability, move, moveType, attackerAbility, isStatus, tactic);

            float score = 0f;
            IntVec3 center = ability.targetRequired ? target.Position : caster.Position;
            float radius = move.aoeRadius > 0.1f ? move.aoeRadius : 3.5f;
            Map map = caster.Map;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, radius, true))
            {
                if (!cell.InBounds(map)) continue;
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn candidate = things[i] as Pawn;
                    if (!PokemonTraitRuntime.CanAffectAreaTarget(caster, candidate)) continue;
                    float value = ScoreMoveTarget(caster, candidate, ability, move, moveType, attackerAbility, isStatus, tactic);
                    score += GenHostility.HostileTo(caster, candidate) ? value : -value * 1.5f;
                }
            }
            return score;
        }

        private static float ScoreMoveTarget(Pawn caster, Pawn target, AbilityDef ability, CompProperties_AbilityPokemonMove move,
            string moveType, string attackerAbility, bool isStatus, int tactic)
        {
            CompPokemon defender = target.TryGetComp<CompPokemon>();
            string defenderAbility = defender != null ? defender.GetEffectiveAbilityName(target) : "";
            float effectiveness = Projectile_PokemonMove.GetTypeEffectiveness(target, defender, moveType, attackerAbility);
            PokemonMoveImmunity immunity = PokemonTraitRuntime.EvaluateMoveImmunity(
                target, defender, attackerAbility, defenderAbility, moveType, ability.defName, effectiveness, isStatus);
            if (immunity != PokemonMoveImmunity.None) return 0f;

            Map map = caster.Map;
            float chance = Projectile_PokemonMove.GetMoveHitChance(caster, target, map, move.accuracy, move.alwaysHitInWeather, isStatus);
            if (isStatus && PokemonTraitRuntime.ReflectsStatusMove(attackerAbility, defenderAbility, ability.defName)) return 0f;

            float statusValue = 0f;
            {
                string statusDefName = move.applyHediffDefName;
                if (!string.IsNullOrEmpty(statusDefName))
                {
                    HediffDef status = DefDatabase<HediffDef>.GetNamedSilentFail(statusDefName);
                    if (status != null && !PokemonTraitRuntime.HasStatus(target, status)
                        && PokemonStatusHelper.GetApplicationBlock(target, status, caster, defenderAbility, attackerAbility).Length == 0)
                        statusValue += 12f;
                }
            }
            if (!string.IsNullOrEmpty(move.foeDebuffHediff))
            {
                HediffDef debuff = DefDatabase<HediffDef>.GetNamedSilentFail(move.foeDebuffHediff);
                if (debuff != null && !PokemonTraitRuntime.HasStatus(target, debuff)) statusValue += 7f;
            }
            if (isStatus) return statusValue * chance * (tactic == 2 ? 2.3f : 1f);

            if (defender != null && !Projectile_PokemonMove.IsMoveAlwaysHit(caster, target, map, move.accuracy, move.alwaysHitInWeather))
            {
                bool suppressed = PokemonTraitRuntime.IsMoldBreaker(attackerAbility) || PokemonTraitRuntime.IsWeatherSuppressed(map, caster, target);
                if (Projectile_PokemonMove.GetWeatherDodge(target, map, defenderAbility, suppressed).Length > 0) chance *= 0.80f;
                float terrainDodge = Projectile_PokemonMove.GetTerrainDodge(target, map);
                if (terrainDodge > 0.01f) chance *= 1f - terrainDodge;
            }
            PokemonMoveImmunity damageImmunity;
            float perHit = Projectile_PokemonMove.ComputeMoveDamage(caster, target, move.moveType, move.moveCategory,
                move.powerOverride, PokemonTypeChart.GetTypeMoveInfo(moveType), out damageImmunity,
                true, ability.defName, ability.label, move.recoilRatio, predict: true);
            float hits = Projectile_PokemonMove.GetExpectedHitCount(move, attackerAbility);
            bool ohko = move.specialBehavior == "ohko";
            if (ohko) perHit *= 2.4f;
            if (hits == 1f && !ohko && move.specialBehavior != "falseswipe" && attackerAbility == "亲子爱") hits += 0.35f;
            float nominal = perHit * hits;
            if (PokemonTraitRuntime.HasStatus(target, PokemonDefOf.PKC_SubstituteDecoy)
                && !PokemonMoveTags.BypassesSubstitute(move.moveTags, attackerAbility))
            {
                float substitute = defender != null && defender.substituteShieldHp > 0f ? defender.substituteShieldHp : 35f;
                float blocked = Mathf.Min(nominal, Mathf.Ceil(substitute / Mathf.Max(1f, perHit)) * perHit);
                nominal -= blocked * 0.65f;
                statusValue *= blocked < perHit * hits ? 0.5f : 0f;
            }
            float statusChance = move.statusChance > 0f ? move.statusChance : 0.25f;
            return chance * (nominal * (tactic == 0 ? 1.20f : 1f) + statusValue * statusChance * (tactic == 2 ? 2.3f : 1f));
        }
    }

    public class JobGiver_PokemonTacticalCommand : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null || pawn.Faction != Faction.OfPlayer)
            {
                return null;
            }
            if (PokemonDefOf.PKC_RestSleep != null && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null)
            {
                return null;
            }
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null)
            {
                return null;
            }

            if (comp.assignedWatchPostId >= 0)
            {
                Building watchPost = null;
                foreach (Building b in pawn.Map.listerBuildings.AllBuildingsColonistOfClass<Building>())
                {
                    if (b != null && b.Spawned && b.thingIDNumber == comp.assignedWatchPostId)
                    {
                        watchPost = b;
                        break;
                    }
                }
                if (watchPost == null)
                {
                    comp.assignedWatchPostId = -1;
                }
                else
                {
                    comp.combatStance = 2;
                    comp.holdPosition = watchPost.Position;
                    if ((pawn.Position - watchPost.Position).LengthHorizontalSquared > 2)
                    {
                        return JobMaker.MakeJob(JobDefOf.Goto, watchPost.Position);
                    }
                    if (PokemonDefOf.PKC_WatchPostBuff != null && pawn.health != null && pawn.health.hediffSet != null)
                    {
                        Hediff oldWb = pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_WatchPostBuff);
                        if (oldWb != null) pawn.health.RemoveHediff(oldWb);
                        pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_WatchPostBuff, pawn, null), null, null, null);
                    }
                    return null;
                }
            }

            if (comp.combatStance == 2)
            {
                if (comp.holdPosition.IsValid && comp.holdPosition.InBounds(pawn.Map) && comp.holdPosition.Standable(pawn.Map))
                {
                    if ((pawn.Position - comp.holdPosition).LengthHorizontalSquared > 4)
                    {
                        return JobMaker.MakeJob(JobDefOf.Goto, comp.holdPosition);
                    }
                }
            }
            else if (comp.combatStance == 1)
            {
                Pawn master = pawn.playerSettings != null ? pawn.playerSettings.Master : null;
                if (master != null && !master.Dead && !master.Downed && master.Spawned && master.Map == pawn.Map)
                {
                    if ((pawn.Position - master.Position).LengthHorizontalSquared > 36)
                    {
                        IntVec3 spot = CellFinder.RandomClosewalkCellNear(master.Position, pawn.Map, 3, null);
                        if (spot.IsValid && spot.InBounds(pawn.Map) && spot.Standable(pawn.Map))
                        {
                            return JobMaker.MakeJob(JobDefOf.Goto, spot);
                        }
                    }
                }
            }

            // 战后自动排队前往回复机 / 病床疗伤
            if (!pawn.Drafted && RimPokeMod.Settings.enableAutoRestockAndHeal && comp.autoHealEnabled
                && pawn.health != null && pawn.health.summaryHealth != null
                && pawn.health.summaryHealth.SummaryHealthPercent < 0.65f)
            {
                bool hasEnemy = false;
                IReadOnlyList<Pawn> mapPawns = pawn.Map.mapPawns.AllPawnsSpawned;
                if (mapPawns != null)
                {
                    for (int ei = 0; ei < mapPawns.Count; ei++)
                    {
                        Pawn ep = mapPawns[ei];
                        if (ep != null && !ep.Dead && !ep.Downed && GenHostility.HostileTo(pawn, ep)
                            && ep.Position.DistanceToSquared(pawn.Position) <= 324f)
                        {
                            hasEnemy = true;
                            break;
                        }
                    }
                }
                if (!hasEnemy)
                {
                    Building bestMed = null;
                    float bestSq = float.MaxValue;
                    foreach (Building b in pawn.Map.listerBuildings.AllBuildingsColonistOfClass<Building>())
                    {
                        if (b == null || !b.Spawned) continue;
                        if (b.def == PokemonDefOf.PKC_HealingMachine)
                        {
                            CompPowerTrader pow = b.TryGetComp<CompPowerTrader>();
                            if (pow != null && !pow.PowerOn) continue;
                        }
                        else if (b.def != PokemonDefOf.PKC_CampMedBed && b.def != PokemonDefOf.PKC_AdvancedMedBed)
                        {
                            continue;
                        }
                        float sq = b.Position.DistanceToSquared(pawn.Position);
                        if (sq < bestSq)
                        {
                            bestSq = sq;
                            bestMed = b;
                        }
                    }
                    if (bestMed != null && bestSq > 9f)
                    {
                        IntVec3 healSpot = CellFinder.RandomClosewalkCellNear(bestMed.Position, pawn.Map, 2, null);
                        if (healSpot.IsValid && healSpot.InBounds(pawn.Map) && healSpot.Standable(pawn.Map))
                        {
                            return JobMaker.MakeJob(JobDefOf.Goto, healSpot);
                        }
                    }
                }
            }
            return null;
        }
    }
}
