using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class CompProperties_TempBarrier : CompProperties
    {
        public int durationTicks = 1500;

        public CompProperties_TempBarrier()
        {
            this.compClass = typeof(CompTempBarrier);
        }
    }

    public class CompTempBarrier : ThingComp
    {
        public int expireTick = 0;

        public CompProperties_TempBarrier Props
        {
            get { return (CompProperties_TempBarrier)this.props; }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad && this.expireTick <= 0)
            {
                this.expireTick = Find.TickManager.TicksGame + (this.Props != null ? this.Props.durationTicks : 1500);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.expireTick, "pkcBarrierExpireTick", 0, false);
        }

        public override void CompTick()
        {
            base.CompTick();
            if (this.parent == null || !this.parent.Spawned || this.parent.Destroyed) return;
            int now = Find.TickManager.TicksGame;
            if (now % 30 == 0 && this.expireTick > 0 && now >= this.expireTick)
            {
                if (this.parent.Map != null)
                {
                    FleckMaker.ThrowMetaPuff(this.parent.Position.ToVector3Shifted(), this.parent.Map);
                }
                this.parent.Destroy(DestroyMode.Vanish);
            }
        }

        public static void SpawnBarrierNear(Pawn caster, IntVec3 towardCell, Map map)
        {
            if (caster == null || map == null || PokemonDefOf.PKC_TempBarrier == null) return;
            if (!RimPokeMod.Settings.enableElementalCombos) return;

            IntVec3 origin = caster.Position;
            IntVec3 dir = towardCell.IsValid ? (towardCell - origin) : IntVec3.South;
            int dx = dir.x == 0 ? 0 : (dir.x > 0 ? 1 : -1);
            int dz = dir.z == 0 ? 0 : (dir.z > 0 ? 1 : -1);
            if (dx == 0 && dz == 0) dz = 1;

            IntVec3 baseSpot = origin + new IntVec3(dx * 2, 0, dz * 2);
            if (!baseSpot.InBounds(map)) baseSpot = origin + new IntVec3(dx, 0, dz);

            IntVec3 perp = (dx != 0 && dz == 0) ? new IntVec3(0, 0, 1) : new IntVec3(1, 0, 0);
            IntVec3[] candidates = new IntVec3[] { baseSpot, baseSpot + perp, baseSpot - perp };

            int placed = 0;
            for (int i = 0; i < candidates.Length && placed < 2; i++)
            {
                IntVec3 c = candidates[i];
                if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map)) continue;
                if (c.GetFirstBuilding(map) != null || c.GetEdifice(map) != null) continue;
                Building_Door door = c.GetDoor(map);
                if (door != null) continue;

                Thing b = GenSpawn.Spawn(PokemonDefOf.PKC_TempBarrier, c, map, WipeMode.Vanish);
                if (b != null)
                {
                    b.SetFaction(caster.Faction, null);
                    FleckMaker.ThrowLightningGlow(c.ToVector3Shifted(), map, 1.3f);
                    placed++;
                }
            }
            if (placed > 0 && caster.Spawned)
            {
                MoteMaker.ThrowText(caster.Position.ToVector3Shifted(), map, "构筑元素结晶掩体!", new Color(0.55f, 0.92f, 1.0f), 2.1f);
            }
        }
    }

    public static class PokemonAiTacticHelper
    {
        public const int TacticCount = 4;

        public static string GetLabel(int preset)
        {
            if (preset == 1) return "强化起手";
            if (preset == 2) return "异常控场";
            if (preset == 3) return "团队辅助";
            return "全力输出";
        }

        public static string GetDesc(int preset)
        {
            if (preset == 1) return "接敌初期优先施放剑舞/龙舞/冥想/双墙等强化技，完成增益后全力轰炸";
            if (preset == 2) return "优先对尚未陷入异常的目标施放麻痹/睡眠/剧毒/威吓/撒菱等干扰技";
            if (preset == 3) return "优先为残血己方殖民者与伙伴治疗、清异常、立防护壁并兼顾攻击";
            return "以最大克制伤害、元素物理连携及残血收割为第一优先";
        }
    }

    public static class PokemonElementalComboHelper
    {
        private static bool HasHediff(Pawn p, HediffDef def)
        {
            return p != null && !p.Dead && def != null && p.health != null && p.health.hediffSet != null
                && p.health.hediffSet.GetFirstHediffOfDef(def) != null;
        }

        public static bool HasAnyAilmentOrDebuff(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) return false;
            return HasHediff(p, PokemonDefOf.PKC_Paralysis)
                || HasHediff(p, PokemonDefOf.PKC_SporeSleep)
                || HasHediff(p, PokemonDefOf.PKC_RestSleep)
                || HasHediff(p, PokemonDefOf.PKC_ElementBurn)
                || HasHediff(p, PokemonDefOf.PKC_FrostChill)
                || HasHediff(p, PokemonDefOf.PKC_BadlyPoisoned)
                || HasHediff(p, HediffDefOf.ToxicBuildup)
                || HasHediff(p, PokemonDefOf.PKC_Taunted)
                || HasHediff(p, PokemonDefOf.PKC_LeechSeeded)
                || HasHediff(p, PokemonDefOf.PKC_Mark_Wet)
                || HasHediff(p, PokemonDefOf.PKC_Mark_Chilled)
                || HasHediff(p, PokemonDefOf.PKC_Mark_Shattered);
        }

        private static bool HasSleepStatus(Pawn p)
        {
            return HasHediff(p, PokemonDefOf.PKC_SporeSleep) || HasHediff(p, PokemonDefOf.PKC_RestSleep);
        }

        private static bool HasPoisonStatus(Pawn p)
        {
            return HasHediff(p, PokemonDefOf.PKC_BadlyPoisoned) || HasHediff(p, HediffDefOf.ToxicBuildup);
        }

        public static float EvaluateComboMultiplier(Pawn attacker, Pawn target, string moveType, string abilityDefName, out string comboTag, out bool isDreamEaterHeal)
        {
            comboTag = "";
            isDreamEaterHeal = false;
            if (!RimPokeMod.Settings.enableElementalCombos || target == null || target.Dead)
            {
                return 1.0f;
            }

            float mult = 1.0f;

            // 1. 点名招牌状态联动招式
            if (string.Equals(abilityDefName, "PKC_Ab_Hex", StringComparison.Ordinal) && HasAnyAilmentOrDebuff(target))
            {
                mult *= 1.60f;
                comboTag = "祸不单行·异常追击!";
            }
            else if (string.Equals(abilityDefName, "PKC_Ab_Venoshock", StringComparison.Ordinal) && HasPoisonStatus(target))
            {
                mult *= 1.80f;
                comboTag = "毒液冲击·猛毒处决!";
            }
            else if (string.Equals(abilityDefName, "PKC_Ab_DreamEater", StringComparison.Ordinal) && HasSleepStatus(target))
            {
                mult *= 1.35f;
                isDreamEaterHeal = true;
                comboTag = "食梦·汲取生命!";
            }

            Map map = target.Map ?? (attacker != null ? attacker.Map : null);
            bool isRaining = map != null && !PokemonTraitRuntime.IsWeatherSuppressed(map, attacker, target)
                && map.weatherManager != null && map.weatherManager.curWeather != null
                && map.weatherManager.curWeather.rainRate > 0.10f;
            bool isWet = HasHediff(target, PokemonDefOf.PKC_Mark_Wet) || isRaining;
            bool isChilled = HasHediff(target, PokemonDefOf.PKC_Mark_Chilled) || HasHediff(target, PokemonDefOf.PKC_FrostChill);

            // 2. 九大战场元素物理连携
            string reactionTag = "";
            if (moveType == "电" && isWet)
            {
                mult *= 1.30f;
                reactionTag = "高压感电!";
            }
            else if (moveType == "火" && isChilled)
            {
                mult *= 1.35f;
                reactionTag = "融冰爆汽!";
            }
            else if (moveType == "冰" && isWet)
            {
                mult *= 1.20f;
                reactionTag = "深度冻结!";
            }
            else if (moveType == "火" && HasPoisonStatus(target))
            {
                mult *= 1.25f;
                reactionTag = "沼气爆燃!";
            }
            else if (moveType == "火" && HasHediff(target, PokemonDefOf.PKC_LeechSeeded))
            {
                mult *= 1.35f;
                reactionTag = "烈焰燃尽!";
            }
            else if (moveType == "飞行" && (HasHediff(target, PokemonDefOf.PKC_ElementBurn) || isChilled || isWet || HasPoisonStatus(target)))
            {
                mult *= 1.18f;
                reactionTag = "风暴扩散!";
            }
            else if ((moveType == "钢" || moveType == "格斗") && (HasHediff(target, PokemonDefOf.PKC_Mark_Shattered) || HasHediff(target, PokemonDefOf.PKC_DefDown)))
            {
                mult *= 1.45f;
                reactionTag = "碎甲重击!";
            }
            else if ((moveType == "超能力" || moveType == "幽灵" || moveType == "恶")
                && (HasSleepStatus(target) || HasHediff(target, PokemonDefOf.PKC_Intimidated) || HasHediff(target, PokemonDefOf.PKC_Taunted)))
            {
                mult *= 1.40f;
                reactionTag = "精神崩裂!";
            }
            else if (moveType == "妖精" && HasFriendlyDragonNearby(attacker, map, 8.5f))
            {
                mult *= 1.18f;
                reactionTag = "圣域镇压!";
            }

            if (string.IsNullOrEmpty(comboTag) && !string.IsNullOrEmpty(reactionTag))
            {
                comboTag = reactionTag;
            }
            return mult;
        }

        private static bool HasFriendlyDragonNearby(Pawn attacker, Map map, float rad)
        {
            if (attacker == null || map == null || !attacker.Spawned) return false;
            float radSq = rad * rad;
            IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, attacker.Faction);
            if (allies == null) return false;
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn ap = allies[i];
                if (ap == null || ap == attacker || ap.Dead) continue;
                if (ap.Position.DistanceToSquared(attacker.Position) > radSq) continue;
                CompPokemon ac = ap.TryGetComp<CompPokemon>();
                if (ac != null && ac.HasType("龙")) return true;
            }
            return false;
        }

        public static void TriggerComboSideEffects(Pawn attacker, Pawn target, IntVec3 pos, Map map, string moveType, string abilityDefName, float dealtDamage, string comboTag, bool isDreamEaterHeal)
        {
            if (!RimPokeMod.Settings.enableElementalCombos || map == null || !pos.InBounds(map))
            {
                return;
            }

            if (isDreamEaterHeal && attacker != null && !attacker.Dead && dealtDamage > 0f)
            {
                Projectile_PokemonMove.HealPawnWoundsStatic(attacker, Mathf.Clamp(dealtDamage * 0.55f, 4f, 42f));
            }

            if (!string.IsNullOrEmpty(comboTag))
            {
                MoteMaker.ThrowText(pos.ToVector3Shifted(), map, comboTag, new Color(1.0f, 0.85f, 0.38f), 2.5f);
            }

            if (comboTag == "高压感电!" && attacker != null && dealtDamage > 0f)
            {
                int arcs = 0;
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, 2.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count && arcs < 2; i++)
                    {
                        Pawn other = tl[i] as Pawn;
                        if (other == null || other == target || other == attacker || other.Dead) continue;
                        if (!GenHostility.HostileTo(attacker, other)) continue;
                        float arcDmg = Mathf.Clamp(dealtDamage * 0.35f, 3f, 22f);
                        DamageDef ddef = (other.RaceProps != null && other.RaceProps.IsMechanoid && DamageDefOf.EMP != null) ? DamageDefOf.EMP : DamageDefOf.Burn;
                        DamageInfo dinfo = new DamageInfo(ddef, arcDmg, 0f, -1f, attacker, null, null, DamageInfo.SourceCategory.ThingOrUnknown, other, false, false, QualityCategory.Normal, false, false);
                        other.TakeDamage(dinfo);
                        if (Rand.Chance(0.35f)) Projectile_PokemonMove.ApplyStatusByDefNameStatic(other, "PKC_Paralysis", attacker);
                        arcs++;
                    }
                }
                if (target != null && !target.Dead && Rand.Chance(0.45f))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_Paralysis", attacker);
                }
            }
            else if (comboTag == "融冰爆汽!")
            {
                if (target != null && !target.Dead && target.health != null && target.health.hediffSet != null)
                {
                    Hediff h1 = PokemonDefOf.PKC_Mark_Chilled != null ? target.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Mark_Chilled) : null;
                    if (h1 != null) target.health.RemoveHediff(h1);
                    Hediff h2 = PokemonDefOf.PKC_FrostChill != null ? target.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) : null;
                    if (h2 != null) target.health.RemoveHediff(h2);
                }
                FleckMaker.ThrowSmoke(pos.ToVector3Shifted(), map, 2.2f);
                FleckMaker.ThrowSmoke(pos.ToVector3Shifted(), map, 1.8f);
            }
            else if (comboTag == "深度冻结!" && target != null && !target.Dead)
            {
                PokemonTraitRuntime.TryApplyFlinch(target, 140, false);
            }
            else if (comboTag == "沼气爆燃!" && attacker != null && dealtDamage > 0f)
            {
                foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, 2.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    List<Thing> tl = new List<Thing>(c.GetThingList(map));
                    for (int i = 0; i < tl.Count; i++)
                    {
                        Pawn other = tl[i] as Pawn;
                        if (other == null || other == attacker || other.Dead) continue;
                        if (!GenHostility.HostileTo(attacker, other)) continue;
                        float blastDmg = Mathf.Clamp(dealtDamage * 0.30f, 3f, 20f);
                        DamageInfo dinfo = new DamageInfo(DamageDefOf.Burn, blastDmg, 0.2f, -1f, attacker, null, null, DamageInfo.SourceCategory.ThingOrUnknown, other, false, false, QualityCategory.Normal, false, false);
                        other.TakeDamage(dinfo);
                    }
                }
                FleckMaker.ThrowMicroSparks(pos.ToVector3Shifted(), map);
            }
            else if (comboTag == "烈焰燃尽!" && target != null && !target.Dead)
            {
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_ElementBurn", attacker);
                Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_DefDown", attacker);
            }
            else if (comboTag == "风暴扩散!" && attacker != null && target != null && !target.Dead)
            {
                string spreadDef = null;
                if (HasHediff(target, PokemonDefOf.PKC_ElementBurn)) spreadDef = "PKC_ElementBurn";
                else if (HasHediff(target, PokemonDefOf.PKC_Mark_Chilled)) spreadDef = "PKC_Mark_Chilled";
                else if (HasHediff(target, PokemonDefOf.PKC_Mark_Wet)) spreadDef = "PKC_Mark_Wet";
                else if (HasHediff(target, HediffDefOf.ToxicBuildup)) spreadDef = "ToxicBuildup";

                if (!string.IsNullOrEmpty(spreadDef))
                {
                    foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, 3.5f, true))
                    {
                        if (!c.InBounds(map)) continue;
                        List<Thing> tl = c.GetThingList(map);
                        for (int i = 0; i < tl.Count; i++)
                        {
                            Pawn other = tl[i] as Pawn;
                            if (other != null && other != target && other != attacker && !other.Dead && GenHostility.HostileTo(attacker, other))
                            {
                                Projectile_PokemonMove.ApplyStatusByDefNameStatic(other, spreadDef, attacker);
                            }
                        }
                    }
                }
            }
            else if (comboTag == "精神崩裂!" && target != null && !target.Dead)
            {
                PokemonTraitRuntime.TryApplyFlinch(target, 75, false);
            }
            else if (comboTag == "圣域镇压!" && attacker != null)
            {
                IReadOnlyList<Pawn> allies = PokemonTraitRuntime.SafeGetFactionPawns(map, attacker.Faction);
                if (allies != null)
                {
                    for (int i = 0; i < allies.Count; i++)
                    {
                        Pawn ap = allies[i];
                        if (ap == null || ap.Dead || ap.Position.DistanceToSquared(attacker.Position) > 72.25f) continue;
                        CompPokemon ac = ap.TryGetComp<CompPokemon>();
                        if (ac != null && ac.HasType("龙") && ap.health != null && ap.health.hediffSet != null)
                        {
                            Hediff spDown = PokemonDefOf.PKC_SpAtkDown != null ? ap.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkDown) : null;
                            if (spDown != null) ap.health.RemoveHediff(spDown);
                            Hediff intm = PokemonDefOf.PKC_Intimidated != null ? ap.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) : null;
                            if (intm != null) ap.health.RemoveHediff(intm);
                        }
                    }
                }
                if (target != null && !target.Dead && GenHostility.HostileTo(attacker, target))
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, "PKC_Intimidated", attacker);
                }
            }

            // 为存活目标留下后续可触发元素印记
            if (target != null && !target.Dead && dealtDamage > 0f)
            {
                if (moveType == "水" && PokemonDefOf.PKC_Mark_Wet != null)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, PokemonDefOf.PKC_Mark_Wet.defName);
                }
                else if (moveType == "冰" && PokemonDefOf.PKC_Mark_Chilled != null && comboTag != "融冰爆汽!")
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, PokemonDefOf.PKC_Mark_Chilled.defName);
                }
                else if ((moveType == "岩石" || moveType == "地面") && PokemonDefOf.PKC_Mark_Shattered != null)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(target, PokemonDefOf.PKC_Mark_Shattered.defName);
                }
            }
        }

        private static bool IsCellDark(Pawn p, Map map)
        {
            if (p == null || !p.Spawned || map == null || map.glowGrid == null || !p.Position.InBounds(map)) return false;
            return map.glowGrid.PsychGlowAt(p.Position) == PsychGlow.Dark;
        }

        private static bool IsCellInFoliage(Pawn p, Map map)
        {
            if (p == null || !p.Spawned || map == null || !p.Position.InBounds(map)) return false;
            List<Thing> tl = p.Position.GetThingList(map);
            for (int i = 0; i < tl.Count; i++)
            {
                Plant pl = tl[i] as Plant;
                if (pl != null && pl.Growth >= 0.35f) return true;
            }
            return false;
        }

        public static float GetTerrainAndLightDamageMult(Pawn attacker, Pawn target, Map map, string moveType)
        {
            if (!RimPokeMod.Settings.enableElementalCombos || attacker == null || map == null) return 1.0f;
            float mult = 1.0f;
            if ((moveType == "幽灵" || moveType == "恶") && IsCellDark(attacker, map))
            {
                mult *= 1.18f;
            }
            if ((moveType == "草" || moveType == "虫") && IsCellInFoliage(attacker, map))
            {
                mult *= 1.10f;
            }
            return mult;
        }

        public static float GetTerrainAndLightDodgeBonus(Pawn defender, Map map)
        {
            if (!RimPokeMod.Settings.enableElementalCombos || defender == null || map == null) return 0f;
            CompPokemon dc = defender.TryGetComp<CompPokemon>();
            if (dc == null) return 0f;
            float bonus = 0f;
            if ((dc.HasType("幽灵") || dc.HasType("恶")) && IsCellDark(defender, map))
            {
                bonus += 0.12f;
            }
            if ((dc.HasType("草") || dc.HasType("虫")) && IsCellInFoliage(defender, map))
            {
                bonus += 0.12f;
            }
            return bonus;
        }

        public static void TryDamageEnemyCoverAt(Pawn attacker, IntVec3 pos, Map map, string moveType, float power)
        {
            if (!RimPokeMod.Settings.enableCoverDestruction || map == null || !pos.InBounds(map)) return;
            if (moveType != "岩石" && moveType != "地面" && moveType != "格斗") return;

            float dmg = Mathf.Clamp(power * 1.6f, 12f, 65f);
            foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, 1.5f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = new List<Thing>(c.GetThingList(map));
                for (int i = 0; i < tl.Count; i++)
                {
                    Building b = tl[i] as Building;
                    if (b == null || b.Destroyed || b.def == null || b.def.fillPercent < 0.30f) continue;
                    if (b.Faction == Faction.OfPlayer) continue;
                    if (attacker != null && b.Faction == attacker.Faction) continue;
                    DamageInfo di = new DamageInfo(DamageDefOf.Blunt, dmg, 0.5f, -1f, attacker, null, null,
                        DamageInfo.SourceCategory.ThingOrUnknown, b, false, false, QualityCategory.Normal, false, false);
                    b.TakeDamage(di);
                }
            }
        }
    }

    public class SquadSynergyInfo
    {
        public string id;
        public string title;
        public string desc;

        public SquadSynergyInfo(string id, string title, string desc)
        {
            this.id = id;
            this.title = title;
            this.desc = desc;
        }
    }

    public static class PokemonSquadSynergyHelper
    {
        private static int cachedBucket = -1;
        private static int cachedMapId = -1;
        private static PokemonSquad cachedSquad = null;
        private static List<SquadSynergyInfo> cachedList = new List<SquadSynergyInfo>();

        public static void ResetRuntimeState()
        {
            cachedBucket = -1;
            cachedMapId = -1;
            cachedSquad = null;
            cachedList = new List<SquadSynergyInfo>();
        }

        private static bool HasSynergyId(List<SquadSynergyInfo> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].id == id) return true;
            }
            return false;
        }

        public static List<SquadSynergyInfo> GetActiveSynergies(Map map, PokemonSquad squad)
        {
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            int bucket = now / 120;
            int mapId = map != null ? map.uniqueID : -1;
            if (bucket == cachedBucket && mapId == cachedMapId && cachedSquad == squad && cachedList != null)
            {
                return cachedList;
            }
            cachedBucket = bucket;
            cachedMapId = mapId;
            cachedSquad = squad;
            List<SquadSynergyInfo> res = new List<SquadSynergyInfo>();

            if (squad == null || squad.memberIds == null || squad.memberIds.Count < 2 || map == null || map.mapPawns == null)
            {
                cachedList = res;
                return res;
            }

            IReadOnlyList<Pawn> spawned = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            if (spawned == null)
            {
                cachedList = res;
                return res;
            }

            int fire = 0, grass = 0, water = 0, elec = 0, rock = 0, ground = 0, steel = 0;
            int ice = 0, ghost = 0, dark = 0, psy = 0, dragon = 0, fairy = 0, fight = 0;
            bool hasSunAb = false, hasRainAb = false, hasElecField = false;

            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn p = spawned[i];
                if (p == null || p.Dead || !squad.Contains(p.thingIDNumber)) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null) continue;
                if (cp.HasType("火")) fire++;
                if (cp.HasType("草")) grass++;
                if (cp.HasType("水")) water++;
                if (cp.HasType("电")) elec++;
                if (cp.HasType("岩石")) rock++;
                if (cp.HasType("地面")) ground++;
                if (cp.HasType("钢")) steel++;
                if (cp.HasType("冰")) ice++;
                if (cp.HasType("幽灵")) ghost++;
                if (cp.HasType("恶")) dark++;
                if (cp.HasType("超能力")) psy++;
                if (cp.HasType("龙")) dragon++;
                if (cp.HasType("妖精")) fairy++;
                if (cp.HasType("格斗")) fight++;

                string ab = cp.GetEffectiveAbilityName(p);
                if (ab == "日照" || ab == "叶绿素" || ab == "古代活性") hasSunAb = true;
                if (ab == "降雨" || ab == "悠游自如" || ab == "蓄电") hasRainAb = true;
                if (ab == "电气制造者" || ab == "夸克充能") hasElecField = true;
            }

            if ((fire >= 1 && grass >= 1) || (hasSunAb && (fire + grass) >= 2))
            {
                res.Add(new SquadSynergyInfo("sun", "【晴天烈阳阵】", "全主力火/草招式威力+12%，冰伤减免-10%"));
            }
            if (((water >= 1 && elec >= 1) || (hasRainAb && (water + elec) >= 2)) && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("rain", "【雨天雷暴阵】", "全主力水/电威力+12%，火伤减免-15%"));
            }
            int sandCats = (rock > 0 ? 1 : 0) + (ground > 0 ? 1 : 0) + (steel > 0 ? 1 : 0);
            if (sandCats >= 2 && (rock + ground + steel) >= 2 && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("sand", "【沙暴铁壁阵】", "全主力受到伤害-12%，岩/地/钢进攻+10%"));
            }
            if (ice >= 1 && (water + ghost) >= 1 && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("snow", "【雪原极寒阵】", "冰系招式+12%，全主力闪避率+6%"));
            }
            if ((hasElecField || (elec >= 1 && steel >= 1 && (elec + steel) >= 2)) && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("electric_future", "【电气未来阵】", "电/钢威力+12%，全主力技能冷却-12%"));
            }
            if (psy >= 1 && (ghost + dark) >= 1 && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("psychic_shadow", "【超能暗影控场阵】", "超能/幽灵/恶+12%，全主力冷却-10%"));
            }
            int dfCats = (dragon > 0 ? 1 : 0) + (fairy > 0 ? 1 : 0) + (fight > 0 ? 1 : 0);
            if (dfCats >= 2 && (dragon + fairy) >= 1 && res.Count < 2)
            {
                res.Add(new SquadSynergyInfo("dragon_fairy", "【圣光龙骑阵】", "对霸主/机械族/虫族伤害+14%，全主力闪避+6%"));
            }

            cachedList = res;
            return res;
        }

        // 兼容旧调用：默认取第 1 编队。
        public static List<SquadSynergyInfo> GetActiveSynergies(Map map)
        {
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            PokemonSquad squad = (gc != null && gc.squads != null && gc.squads.Count > 0) ? gc.squads[0] : null;
            return GetActiveSynergies(map, squad);
        }

        private static PokemonSquad GetSquad(Pawn p)
        {
            if (p == null) return null;
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            return gc != null ? gc.GetSquadOf(p.thingIDNumber) : null;
        }

        private static bool IsInActiveSquad(Pawn p)
        {
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer) return false;
            return GetSquad(p) != null;
        }

        public static float GetSquadDamageMult(Pawn attacker, Pawn target, string moveType)
        {
            if (!IsInActiveSquad(attacker)) return 1.0f;
            List<SquadSynergyInfo> list = GetActiveSynergies(attacker.Map, GetSquad(attacker));
            if (list.Count == 0) return 1.0f;
            float mult = 1.0f;
            if (HasSynergyId(list, "sun") && (moveType == "火" || moveType == "草")) mult *= 1.12f;
            if (HasSynergyId(list, "rain") && (moveType == "水" || moveType == "电")) mult *= 1.12f;
            if (HasSynergyId(list, "sand") && (moveType == "岩石" || moveType == "地面" || moveType == "钢")) mult *= 1.10f;
            if (HasSynergyId(list, "snow") && moveType == "冰") mult *= 1.12f;
            if (HasSynergyId(list, "electric_future") && (moveType == "电" || moveType == "钢")) mult *= 1.12f;
            if (HasSynergyId(list, "psychic_shadow") && (moveType == "超能力" || moveType == "幽灵" || moveType == "恶")) mult *= 1.12f;
            if (HasSynergyId(list, "sun") && target != null && target.RaceProps != null && target.RaceProps.Insect && target.TryGetComp<CompPokemon>() == null)
            {
                mult *= 1.14f;
            }
            if (HasSynergyId(list, "dragon_fairy") && target != null)
            {
                CompPokemon tc = target.TryGetComp<CompPokemon>();
                bool bossOrMechOrBug = (target.RaceProps != null && (target.RaceProps.IsMechanoid || (target.RaceProps.Insect && tc == null))) || (tc != null && tc.isAlpha);
                if (bossOrMechOrBug) mult *= 1.14f;
            }
            return mult;
        }

        public static float GetSquadDefenseMult(Pawn defender, string incomingType)
        {
            if (!IsInActiveSquad(defender)) return 1.0f;
            List<SquadSynergyInfo> list = GetActiveSynergies(defender.Map, GetSquad(defender));
            if (list.Count == 0) return 1.0f;
            float mult = 1.0f;
            if (HasSynergyId(list, "sand")) mult *= 0.88f;
            if (HasSynergyId(list, "rain") && incomingType == "火") mult *= 0.85f;
            if (HasSynergyId(list, "sun") && incomingType == "冰") mult *= 0.90f;
            return mult;
        }

        public static float GetSquadCooldownMult(Pawn caster)
        {
            if (!IsInActiveSquad(caster)) return 1.0f;
            List<SquadSynergyInfo> list = GetActiveSynergies(caster.Map, GetSquad(caster));
            if (list.Count == 0) return 1.0f;
            if (HasSynergyId(list, "electric_future")) return 0.88f;
            if (HasSynergyId(list, "psychic_shadow")) return 0.90f;
            return 0.93f;
        }

        public static float GetSquadDodgeBonus(Pawn defender)
        {
            if (!IsInActiveSquad(defender)) return 0f;
            List<SquadSynergyInfo> list = GetActiveSynergies(defender.Map, GetSquad(defender));
            if (HasSynergyId(list, "snow") || HasSynergyId(list, "dragon_fairy")) return 0.06f;
            return 0f;
        }
    }
}
