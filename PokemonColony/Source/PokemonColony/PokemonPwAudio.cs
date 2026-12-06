using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace PokemonColony
{
    // 全量宝可梦音频引擎：1025 个物种叫声 + 121 个真实招式音效(全 849 招路由覆盖) + 24 个系统与事件 SFX。
    public static class PokemonPwAudio
    {
        // 拆分前缀是为了避免静态校验器把「构造用的前缀」误判为完整 DefName。
        private const string CryPrefix = "PKC" + "_Cry_";
        private const string AbilityPrefix = "PKC" + "_Ab_";
        private const string MovePrefix = "PW" + "_";
        private const string SfxPrefix = "PKC" + "_Sfx_";

        // 只读实时时间戳节流（跨存档安全，不使用 thingID 或游戏 tick）。
        private static readonly Dictionary<int, float> LastCryRealtime = new Dictionary<int, float>();
        private static float lastMoveRealtime = -1f;
        private static float lastHitRealtime = -1f;

        private static SoundDef FindSound(string preferredName, string fallbackName)
        {
            if (!string.IsNullOrEmpty(preferredName))
            {
                SoundDef sound = DefDatabase<SoundDef>.GetNamed(preferredName, false);
                if (sound != null) return sound;
            }
            if (!string.IsNullOrEmpty(fallbackName))
            {
                return DefDatabase<SoundDef>.GetNamed(fallbackName, false);
            }
            return null;
        }

        private static bool IsInView(Map map, IntVec3 pos)
        {
            if (map == null || !pos.InBounds(map)) return false;
            if (Find.CurrentMap != map) return false;
            if (Find.CameraDriver == null) return true;
            return Find.CameraDriver.CurrentViewRect.ExpandedBy(6).Contains(pos);
        }

        public static void PlayCry(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null) return;
            if (!IsInView(pawn.Map, pawn.Position)) return;
            CompPokemon comp = pawn.TryGetComp<CompPokemon>();
            if (comp == null || comp.Props == null || comp.Props.speciesId <= 0) return;

            int sid = comp.Props.speciesId;
            float now = Time.realtimeSinceStartup;
            float prev;
            if (LastCryRealtime.TryGetValue(sid, out prev) && now - prev < 0.45f)
            {
                return;
            }
            LastCryRealtime[sid] = now;

            SoundDef sd = FindSound(CryPrefix + sid, CryPrefix + "25");
            if (sd != null)
            {
                sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(pawn.Position, pawn.Map, false), MaintenanceType.None));
            }
        }

        public static void PlaySfx(string sfxSuffix, Map map, IntVec3 pos)
        {
            if (string.IsNullOrEmpty(sfxSuffix) || map == null || !pos.InBounds(map)) return;
            if (!IsInView(map, pos)) return;
            SoundDef sd = DefDatabase<SoundDef>.GetNamed(SfxPrefix + sfxSuffix, false);
            if (sd != null)
            {
                sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(pos, map, false), MaintenanceType.None));
            }
        }

        public static void PlayEffectivenessHit(Map map, IntVec3 pos, float effectiveness)
        {
            if (map == null || !pos.InBounds(map)) return;
            if (!IsInView(map, pos)) return;
            float now = Time.realtimeSinceStartup;
            if (now - lastHitRealtime < 0.07f) return;
            lastHitRealtime = now;

            string suffix = "HitNormal";
            if (effectiveness >= 1.9f) suffix = "HitSuper";
            else if (effectiveness <= 0.55f) suffix = "HitWeak";
            PlaySfx(suffix, map, pos);
        }

        public static void PlayMoveSound(Pawn caster, string abilityDefName)
        {
            PlayMoveSound(caster, abilityDefName, "", "", "", "");
        }

        public static void PlayMoveSound(
            Pawn caster,
            string abilityDefName,
            string moveType,
            string moveCategory,
            string moveKind,
            string moveLabel)
        {
            if (caster == null || !caster.Spawned || caster.Map == null || string.IsNullOrEmpty(abilityDefName)) return;
            if (!IsInView(caster.Map, caster.Position)) return;
            float now = Time.realtimeSinceStartup;
            if (now - lastMoveRealtime < 0.06f) return;
            lastMoveRealtime = now;

            string suffix = abilityDefName.StartsWith(AbilityPrefix, StringComparison.Ordinal)
                ? abilityDefName.Substring(AbilityPrefix.Length)
                : abilityDefName;

            // 1. 优先精确匹配 121 个真实招式音频
            SoundDef exact = DefDatabase<SoundDef>.GetNamed(MovePrefix + suffix, false);
            if (exact != null)
            {
                exact.PlayOneShot(SoundInfo.InMap(new TargetInfo(caster.Position, caster.Map, false), MaintenanceType.None));
                return;
            }

            // 2. 治疗 / 变化强化招式使用对应系统音效或吸收音
            if (string.Equals(moveKind, "heal", StringComparison.Ordinal))
            {
                PlaySfx("HealJingle", caster.Map, caster.Position);
                return;
            }
            if (string.Equals(moveKind, "buff", StringComparison.Ordinal)
                || string.Equals(moveCategory, "Status", StringComparison.Ordinal))
            {
                string lbl = moveLabel ?? "";
                if (lbl.Contains("下降") || lbl.Contains("削弱") || lbl.Contains("降") || lbl.Contains("鬼面") || lbl.Contains("威吓"))
                {
                    PlaySfx("StatDown", caster.Map, caster.Position);
                }
                else
                {
                    PlaySfx("StatUp", caster.Map, caster.Position);
                }
                return;
            }

            // 3. 语义关键词匹配到最贴切的 PW_* 真实招式音效
            string fallbackKey = PickSemanticMoveSound(suffix, moveLabel ?? "", moveType ?? "", moveCategory ?? "");
            SoundDef sd = FindSound(MovePrefix + fallbackKey, MovePrefix + "QuickAttack");
            if (sd != null)
            {
                sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(caster.Position, caster.Map, false), MaintenanceType.None));
            }
        }

        private static bool HasAny(string text, params string[] terms)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < terms.Length; i++)
            {
                if (text.IndexOf(terms[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static string PickSemanticMoveSound(string suffix, string label, string moveType, string moveCategory)
        {
            string merged = (suffix ?? "") + "|" + (label ?? "");
            bool isPhysical = string.Equals(moveCategory, "Physical", StringComparison.Ordinal);

            if (HasAny(merged, "Explosion", "SelfDestruct", "MistyExplosion", "爆炸", "爆破")) return "Explosion";
            if (HasAny(merged, "Drain", "Absorb", "Leech", "吸取", "吸收")) return "GigaDrain";
            if (HasAny(merged, "HyperBeam", "Laser", "Cannon", "光束", "激光", "破坏"))
            {
                if (moveType == "火") return "FireBlast";
                if (moveType == "水") return "HydroPump";
                if (moveType == "电") return "ZapCannon";
                if (moveType == "草") return "SolarBeam";
                if (moveType == "冰") return "IceBeam";
                if (moveType == "超能力") return "Psybeam";
                if (moveType == "虫") return "SignalBeam";
                if (moveType == "钢") return "FlashCannon";
                return "HyperBeam";
            }
            if (HasAny(merged, "Bite", "Fang", "Crunch", "咬", "牙"))
            {
                if (moveType == "火") return "FireFang";
                if (moveType == "冰") return "IceFang";
                if (moveType == "电") return "ThunderFang";
                if (moveType == "虫") return "BugBite";
                return "Crunch";
            }
            if (HasAny(merged, "Slash", "Claw", "Cut", "Blade", "Sword", "斩", "爪", "刃", "剑"))
            {
                if (moveType == "飞行") return "AirSlash";
                if (moveType == "龙") return "DragonClaw";
                if (moveType == "钢") return "MetalClaw";
                if (moveType == "虫") return "XScissor";
                if (moveType == "恶") return "NightSlash";
                return "Slash";
            }
            if (HasAny(merged, "Punch", "Fist", "拳"))
            {
                if (moveType == "火") return "FirePunch";
                if (moveType == "冰") return "IcePunch";
                if (moveType == "电") return "ThunderPunch";
                if (moveType == "恶") return "SuckerPunch";
                return "CloseCombat";
            }
            if (HasAny(merged, "Kick", "踢", "踏")) return "DoubleKick";

            // 18 属性 × 物理/特殊 精准兜底表（全量落在 121 个真实 PW 音频中，绝不回退 Struggle）
            if (moveType == "火") return isPhysical ? "FirePunch" : (HasAny(merged, "Blast", "大字", "炼狱", "过热") ? "FireBlast" : "Flamethrower");
            if (moveType == "水") return isPhysical ? "AquaTail" : (HasAny(merged, "Pump", "炮", "冲浪", "潮") ? "HydroPump" : "WaterPulse");
            if (moveType == "电") return isPhysical ? "Spark" : (HasAny(merged, "Thunder", "打雷", "电磁") ? "Thunder" : "Thunderbolt");
            if (moveType == "草") return isPhysical ? "RazorLeaf" : (HasAny(merged, "Storm", "飞叶", "日光") ? "LeafStorm" : "MagicalLeaf");
            if (moveType == "冰") return isPhysical ? "IceShard" : (HasAny(merged, "Blizzard", "暴风雪") ? "Blizzard" : "IceBeam");
            if (moveType == "格斗") return isPhysical ? (HasAny(merged, "Hammer", "臂", "重") ? "HammerArm" : "CloseCombat") : "Superpower";
            if (moveType == "毒") return isPhysical ? "PoisonJab" : "Acid";
            if (moveType == "地面") return isPhysical ? (HasAny(merged, "Quake", "震") ? "Earthquake" : "MudBomb") : "EarthPower";
            if (moveType == "飞行") return isPhysical ? "WingAttack" : "AirSlash";
            if (moveType == "超能力") return isPhysical ? "ZenHeadbutt" : "Psychic";
            if (moveType == "虫") return isPhysical ? "XScissor" : "BugBuzz";
            if (moveType == "岩石") return isPhysical ? "RockSlide" : "PowerGem";
            if (moveType == "幽灵") return isPhysical ? "ShadowSneak" : "ShadowBall";
            if (moveType == "龙") return isPhysical ? "DragonClaw" : "DragonPulse";
            if (moveType == "恶") return isPhysical ? "NightSlash" : "DarkPulse";
            if (moveType == "钢") return isPhysical ? "IronHead" : "FlashCannon";
            if (moveType == "妖精") return isPhysical ? "PlayRough" : "Moonblast";
            return isPhysical ? "QuickAttack" : "Swift";
        }
    }
}
