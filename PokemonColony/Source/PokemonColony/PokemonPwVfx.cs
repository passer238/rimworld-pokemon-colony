using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // PokeWorld PWCE 帧序列特效播放器（全面激活 1,062 帧 + 18 属性差异化映射）。
    // 贴图位于 Textures/Effects/PokeWorld/PWCE/<Set>/，帧名从 00.png 开始。
    public class Thing_PokemonFrameVfx : Thing
    {
        public string frameSet = "";
        public string singleFrame = "";
        public int frameCount = 16;
        public int frameTicks = 1;
        public int durationTicks = 24;
        public bool beam = false;
        public float angleDeg = 0f;
        public Vector3 startPos;
        public Vector3 endPos;
        public Color tintColor = Color.white;
        public float scale = 1f;
        private int ageTicks = 0;

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        private static Material GetFrameMaterial(string set, string frame)
        {
            string texPath = "Effects/PokeWorld/PWCE/" + set + "/" + frame;
            Material mat;
            if (MatCache.TryGetValue(texPath, out mat)) return mat;
            if (ContentFinder<Texture2D>.Get(texPath, false) == null) return null;
            mat = MaterialPool.MatFrom(texPath, ShaderDatabase.MoteGlow, Color.white);
            MatCache[texPath] = mat;
            return mat;
        }

        protected override void Tick()
        {
            this.ageTicks++;
            if (this.ageTicks >= Math.Max(4, this.durationTicks) && !this.Destroyed)
            {
                this.Destroy(DestroyMode.Vanish);
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (string.IsNullOrEmpty(this.frameSet)) return;
            int idx = this.ageTicks / Math.Max(1, this.frameTicks);
            if (idx < 0) idx = 0;
            if (idx >= this.frameCount) idx = this.frameCount - 1;
            string frame = string.IsNullOrEmpty(this.singleFrame) ? idx.ToString("00") : this.singleFrame;
            Material mat = GetFrameMaterial(this.frameSet, frame);
            if (mat == null) return;

            float dur = Math.Max(4f, (float)this.durationTicks);
            float t = Mathf.Clamp01(this.ageTicks / dur);
            float alpha = t < 0.12f ? (t / 0.12f) : (t > 0.7f ? Mathf.Clamp01(1f - (t - 0.7f) / 0.3f) : 1f);
            Color c = new Color(this.tintColor.r, this.tintColor.g, this.tintColor.b, this.tintColor.a * alpha);
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, c);

            float yAlt = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.09f;
            if (this.beam)
            {
                Vector3 a = this.startPos;
                Vector3 b = this.endPos;
                Vector3 diff = b - a;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist < 0.2f) return;
                Vector3 mid = (a + b) * 0.5f;
                mid.y = yAlt;
                float angle = Mathf.Atan2(diff.x, diff.z) * Mathf.Rad2Deg;
                Matrix4x4 trs = Matrix4x4.TRS(mid, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(this.scale, 1f, dist));
                Graphics.DrawMesh(MeshPool.plane10, trs, mat, 0, null, 0, mpb);
                return;
            }

            Vector3 center = new Vector3(this.endPos.x, yAlt, this.endPos.z);
            Matrix4x4 m = Matrix4x4.TRS(center, Quaternion.AngleAxis(this.angleDeg, Vector3.up), new Vector3(this.scale, 1f, this.scale));
            Graphics.DrawMesh(MeshPool.plane10, m, mat, 0, null, 0, mpb);
        }
    }

    public static class PokemonPwVfx
    {
        public static int SpawnedCount = 0;
        private static readonly HashSet<string> CheckedSets = new HashSet<string>();
        private static readonly HashSet<string> ExistingSets = new HashSet<string>();
        private static readonly Dictionary<string, int> FrameCountCache = new Dictionary<string, int>(StringComparer.Ordinal);

        public static string TypeKey(string moveType)
        {
            if (string.IsNullOrEmpty(moveType)) return "Normal";
            if (moveType == "火") return "Fire";
            if (moveType == "水") return "Water";
            if (moveType == "草") return "Grass";
            if (moveType == "电") return "Plasma";
            if (moveType == "冰") return "Ice";
            if (moveType == "超能力") return "Psychic";
            if (moveType == "幽灵") return "Ghost";
            if (moveType == "恶") return "Dark";
            if (moveType == "妖精") return "Fairy";
            if (moveType == "龙") return "Dragon";
            if (moveType == "飞行") return "Flying";
            if (moveType == "岩石") return "Rock";
            if (moveType == "地面") return "Ground";
            if (moveType == "钢") return "Steel";
            if (moveType == "毒") return "Poison";
            if (moveType == "虫") return "Bug";
            if (moveType == "格斗") return "Fighting";
            return "Normal";
        }

        private static bool SetExists(string set)
        {
            if (string.IsNullOrEmpty(set)) return false;
            if (CheckedSets.Contains(set)) return ExistingSets.Contains(set);
            CheckedSets.Add(set);
            bool ok = ContentFinder<Texture2D>.Get("Effects/PokeWorld/PWCE/" + set + "/00", false) != null;
            if (ok) ExistingSets.Add(set);
            return ok;
        }

        private static int GetFrameCount(string set)
        {
            if (!SetExists(set)) return 0;
            int cached;
            if (FrameCountCache.TryGetValue(set, out cached)) return cached;
            int count = 0;
            while (ContentFinder<Texture2D>.Get(
                "Effects/PokeWorld/PWCE/" + set + "/" + count.ToString("00"), false) != null)
            {
                count++;
            }
            FrameCountCache[set] = count;
            return count;
        }

        private static string PickSet(params string[] sets)
        {
            for (int i = 0; i < sets.Length; i++)
            {
                if (SetExists(sets[i])) return sets[i];
            }
            return null;
        }

        private static string Pick(string prefix, string suffix)
        {
            string set = "PixelFx144/" + prefix + suffix;
            return SetExists(set) ? set : null;
        }

        private static string PickAny(string prefix, params string[] suffixes)
        {
            for (int i = 0; i < suffixes.Length; i++)
            {
                string set = Pick(prefix, suffixes[i]);
                if (set != null) return set;
            }
            return null;
        }

        private static string PickTypedBeam(string type)
        {
            if (type == "Fire" || type == "Grass")
                return PickSet("PixelFx144/BEAM_Solar", "PixelFx144/BEAM_Force", "ETFX129/BW2Streak129", "Hybrid150/Solar");
            if (type == "Water")
                return PickSet("Evolution182/PressureColumn", "PixelFx144/BEAM_Aurora", "PixelFx144/BEAM_Spectrum", "Hybrid150/Aurora");
            if (type == "Plasma")
                return PickSet("ETFX129/ETFXArc129", "PixelFx144/BEAM_Aurora", "PixelFx144/BEAM_Force", "Hybrid150/Aurora");
            if (type == "Ice")
                return PickSet("PixelFx144/BEAM_Ice", "PixelFx144/BEAM_Aurora", "Hybrid150/Ice");
            if (type == "Ghost" || type == "Dark")
                return PickSet("PixelFx144/BEAM_Spectrum", "PixelFx144/BEAM_Psychic", "Hybrid150/Spectrum");
            if (type == "Fairy" || type == "Psychic")
                return PickSet("PixelFx144/BEAM_Psychic", "PixelFx144/BEAM_Aurora", "PixelFx144/BEAM_Spectrum", "Hybrid150/Psychic");
            if (type == "Dragon" || type == "Steel")
                return PickSet("PixelFx144/BEAM_Force", "PixelFx144/BEAM_Spectrum", "Hybrid150/Force");
            return PickSet("PixelFx144/BEAM_Force", "PixelFx144/BEAM_Solar", "PixelFx144/BEAM_Aurora", "ETFX129/BW2Streak129");
        }

        private static string PickTypedOrb(string type)
        {
            if (type == "Fire") return PickSet("ETFX130/ETFXFlame130", "PixelFx144/ORB_Fire", "OriginalBW2/BW2Fire", "Imported166/EmberBloom", "PixelFx133/Fire");
            if (type == "Water") return PickSet("PixelFx144/ORB_Water", "OriginalBW2/BW2Water", "Colony184/Waterline", "Hybrid150/Bubble", "PixelFx133/Water");
            if (type == "Grass" || type == "Bug") return PickSet("PixelFx144/ORB_Grass", "OriginalBW2/BW2Leaf", "PixelFx133/Leaf");
            if (type == "Plasma") return PickSet("PixelFx144/ORB_Plasma", "OriginalBW2/BW2Electric", "ETFX129/ETFXArc129", "Imported166/LightningStrike");
            if (type == "Ice") return PickSet("PixelFx144/ORB_Ice", "OriginalBW2/BW2Ice", "ETFX129/ETFXCrystal129", "PixelFx133/Frost", "Hybrid150/Ice");
            if (type == "Ghost" || type == "Dark" || type == "Poison") return PickSet("PixelFx144/ORB_Shadow", "OriginalBW2/BW2Ghost", "Layer166/ShadowBall");
            if (type == "Flying") return PickSet("PixelFx133/Wind", "ETFX129/ETFXWave129", "Layer166/Twister");
            if (type == "Rock" || type == "Ground") return PickSet("OriginalBW2/BW2Rock", "OriginalBW2/BW2Mud", "Hybrid150/Rock", "Hybrid150/Spire");
            if (type == "Fairy") return PickSet("ETFX130/ETFXGlow130", "PixelFx133/Moon", "ETFX129/ETFXGlint129", "PixelFx144/ORB_Arcane", "Hybrid150/Aurora");
            if (type == "Dragon" || type == "Steel") return PickSet("Hybrid150/Force", "ETFX129/ETFXCrystal129", "PixelFx144/ORB_Arcane");
            if (type == "Psychic") return PickSet("PixelFx144/ORB_Arcane", "ETFX129/ETFXGlint129", "Hybrid150/Psychic");
            return PickSet("Layer166/Swift", "OriginalBW2/BW2Glow", "PixelFx133/Ring", "PixelFx144/ORB_Arcane");
        }

        private static string PickTypedImpact(string type)
        {
            if (type == "Fire") return PickSet("Jeff134/FireHit", "OriginalBW2/BW2Fire", "ETFX130/ETFXFlame130", "Imported166/EmberBloom", "PixelFx133/Fire");
            if (type == "Water") return PickSet("ETFX129/ETFXSplash129", "Imported166/WaterBurst", "OriginalBW2/BW2Water", "PixelFx144/HIT_Liquid", "PixelFx133/Water");
            if (type == "Plasma") return PickSet("Imported166/LightningStrike", "OriginalBW2/BW2Electric", "PixelFx144/HIT_Shock");
            if (type == "Ice") return PickSet("Jeff134/IceHit", "OriginalBW2/BW2Ice", "ETFX129/ETFXCrystal129", "PixelFx144/HIT_Frost", "Jeff134/IceDrift");
            if (type == "Grass" || type == "Bug") return PickSet("OriginalBW2/BW2Needle", "PixelFx133/Leaf", "OriginalBW2/BW2Leaf", "Hybrid150/Burst");
            if (type == "Ghost" || type == "Dark" || type == "Poison") return PickSet("Jeff134/ShadowHit", "ETFX129/ETFXMist129", "OriginalBW2/BW2Ghost", "Layer166/ShadowBall", "PixelFx133/Smoke");
            if (type == "Flying") return PickSet("ETFX129/ETFXWave129", "PixelFx133/Wind", "Layer166/Twister", "Jeff134/Trail");
            if (type == "Rock") return PickSet("OriginalBW2/BW2Rock", "Hybrid150/Rock", "Hybrid150/Spire", "PixelFx144/HIT_Blunt");
            if (type == "Ground") return PickSet("OriginalBW2/BW2Mud", "Hybrid150/Spire", "Hybrid150/Rock", "PixelFx144/HIT_Blunt");
            if (type == "Fairy") return PickSet("ETFX129/ETFXGlint129", "PixelFx133/Moon", "Hybrid150/Aurora", "PixelFx144/WAVE_Psychic");
            if (type == "Psychic") return PickSet("Hybrid150/Psychic", "ETFX130/ETFXGlow130", "PixelFx144/WAVE_Psychic");
            if (type == "Fighting" || type == "Steel") return PickSet("Jeff134/SwordHit", "OriginalBW2/BW2Hit", "PixelFx144/HIT_Blunt", "PixelFx144/HIT_Shock");
            if (type == "Dragon") return PickSet("Hybrid150/Crest", "Hybrid150/Force", "PixelFx144/HIT_Shock");
            return PickSet("OriginalBW2/BW2Hit", "PixelFx144/HIT_Blunt", "Jeff134/Smoke", "Layer166/Swift");
        }

        private static string PickTypedMelee(string type)
        {
            if (type == "Grass" || type == "Bug") return PickSet("PixelFx144/TRACE_Thorns", "PixelFx144/TRACE_Whip", "OriginalBW2/BW2Needle", "PixelFx133/Claw");
            if (type == "Ghost" || type == "Dark") return PickSet("Hybrid150/Crescent", "ETFX129/ETFXSlash129", "PixelFx144/TRACE_Slash", "Jeff134/Slash");
            if (type == "Flying") return PickSet("PixelFx144/TRACE_Sweep", "ETFX129/ETFXWave129", "PixelFx133/Wind", "PixelFx144/TRACE_Slash");
            if (type == "Steel" || type == "Dragon") return PickSet("Jeff134/SwordHit", "ETFX129/ETFXSlash129", "OriginalBW2/BW2Claw", "PixelFx133/Claw");
            return PickSet("OriginalBW2/BW2Claw", "ETFX129/ETFXSlash129", "PixelFx144/TRACE_Slash", "PixelFx133/Claw", "PixelFx144/TRACE_Sweep", "Jeff134/Slash");
        }

        private static bool IsSoundMove(string defName, string moveLabel)
        {
            string n = defName ?? "";
            string l = moveLabel ?? "";
            return n.IndexOf("Sound", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Voice", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Screech", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Roar", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Sing", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("BugBuzz", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Boomburst", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("HyperVoice", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Overdrive", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("TorchSong", StringComparison.OrdinalIgnoreCase) >= 0
                || l.Contains("音") || l.Contains("吼") || l.Contains("歌") || l.Contains("声");
        }

        public static void SpawnLightningCombo(Map map, Vector3 center, Color color)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            string[] braidPool = new string[] { "Strike129/braid2", "Strike129/braid3", "Strike129/braid4", "Strike129/fork" };
            string braid = PickSet(braidPool[Rand.RangeInclusive(0, braidPool.Length - 1)], "Strike129/hair");
            if (braid != null) Spawn(map, cell, braid, 0, center, center, Color.white, 1.55f, 18, false, "", 0f);
            string nodeSet = PickSet("Strike129/node");
            if (nodeSet != null) Spawn(map, cell, nodeSet, 0, center, center, color, 1.25f, 16, false, "", 0f);
            string ringSet = PickSet("Strike129/ring");
            if (ringSet != null) Spawn(map, cell, ringSet, 0, center, center, color, 1.60f, 20, false, "", 0f);
            string scorchSet = PickSet("Strike129/scorch");
            if (scorchSet != null) Spawn(map, cell, scorchSet, 0, center, center, new Color(0.95f, 0.85f, 0.65f, 0.78f), 1.35f, 28, false, "", 0f);
        }

        public static void SpawnCast(
            Pawn caster,
            LocalTargetInfo target,
            string abilityDefName,
            string moveLabel,
            string moveCategory,
            string moveKind,
            string moveType,
            TypeMoveInfo info,
            float aoeRadius)
        {
            if (caster == null || !caster.Spawned || caster.Map == null || info == null) return;
            string type = TypeKey(moveType);
            string set = null;
            bool beam = false;
            if (moveKind == "heal")
            {
                set = PickSet("PixelFx133/Heal", "PixelFx144/ORB_Grass", "PixelFx133/Moon", "Hybrid150/Bubble");
            }
            else if (moveKind == "buff")
            {
                set = PickSet("Hybrid150/Crest", "PixelFx133/Ring", "PixelFx144/ORB_Arcane", "PixelFx133/Heal");
            }
            else if (moveKind == "aoe")
            {
                if (IsSoundMove(abilityDefName, moveLabel)) set = PickSet("PixelFx144/WAVE_Sound", "ETFX129/ETFXWave129");
                else if (type == "Water") set = PickSet("Colony184/Waterline", "Hybrid150/Rain", "Imported166/WaterBurst", "PixelFx144/WAVE_Vortex");
                else if (type == "Fire") set = PickSet("Imported166/EmberBloom", "ETFX130/ETFXFlame130", "Hybrid150/Burst", "PixelFx133/Fire");
                else if (type == "Plasma") set = PickSet("Imported166/LightningStrike", "ETFX129/ETFXArc129", "PixelFx144/WAVE_Vortex", "Hybrid150/Burst");
                else if (type == "Rock" || type == "Ground") set = PickSet("Hybrid150/Rock", "Hybrid150/Spire", "OriginalBW2/BW2Rock", "PixelFx144/WAVE_Vortex");
                else if (type == "Flying") set = PickSet("Layer166/Twister", "ETFX129/ETFXWave129", "PixelFx133/Wind", "PixelFx144/WAVE_Vortex");
                else if (type == "Ice") set = PickSet("Jeff134/IceDrift", "ETFX129/ETFXCrystal129", "Hybrid150/Ice", "PixelFx133/Frost");
                else set = PickAny("WAVE_", "Sound", "Psychic", "Vortex") ?? PickSet("Hybrid150/Burst", "PixelFx133/Ring");
            }
            else if (IsSoundMove(abilityDefName, moveLabel))
            {
                set = PickSet("PixelFx144/WAVE_Sound", "ETFX129/ETFXWave129");
            }
            else if (PokemonVfxHelper.IsBeamMove(abilityDefName, moveLabel, moveCategory))
            {
                beam = true;
                set = PickTypedBeam(type) ?? PickTypedOrb(type);
            }
            else if (PokemonVfxHelper.IsSlashOrMeleeMove(abilityDefName, moveLabel, moveCategory))
            {
                set = PickTypedMelee(type);
            }
            else
            {
                set = PickTypedOrb(type) ?? PickTypedImpact(type);
            }
            if (set == null && SetExists("PixelFx144/ORB_Fire")) set = "PixelFx144/ORB_Fire";
            if (set == null) return;

            Map map = caster.Map;
            Vector3 from = caster.DrawPos;
            Vector3 to = target.IsValid
                ? (target.Thing != null ? target.Thing.DrawPos : target.Cell.ToVector3Shifted())
                : from + caster.Rotation.FacingCell.ToVector3();
            IntVec3 cell = to.ToIntVec3();
            if (!cell.InBounds(map)) cell = caster.Position;
            Vector3 dir = to - from;
            float angle = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
            float sc = moveKind == "aoe" ? Mathf.Clamp(aoeRadius * 0.65f, 1.3f, 3.2f) : (beam ? 0.9f : 1.2f);
            Spawn(map, cell, set, 0, from, to, info.textColor, sc, beam ? 18 : 20, beam, "", angle);
        }

        public static void SpawnImpact(Map map, Vector3 attackerPos, Vector3 hitPos, string abilityDefName, string moveLabel, string moveCategory, string moveType, TypeMoveInfo info)
        {
            if (map == null || info == null) return;
            string type = TypeKey(moveType);
            string set;
            if (PokemonVfxHelper.IsSlashOrMeleeMove(abilityDefName, moveLabel, moveCategory))
                set = PickTypedMelee(type);
            else
                set = PickTypedImpact(type) ?? PickTypedOrb(type);
            if (set == null) return;
            IntVec3 cell = hitPos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Vector3 dir = hitPos - attackerPos;
            float angle = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
            Spawn(map, cell, set, 0, attackerPos, hitPos, info.textColor, 1.15f, 18, false, "", angle);
            if (type == "Plasma" && PokemonVfxHelper.IsSkyStrikeMove(abilityDefName, moveLabel))
            {
                SpawnLightningCombo(map, hitPos, info.textColor);
            }
        }

        public static void SpawnEvolutionStageFx(Map map, Vector3 center, Color color, float scale, bool burstPhase)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            float sc = Mathf.Max(1.3f, scale);
            if (!burstPhase)
            {
                string tide = PickSet("Evolution183/TideWave", "Hybrid150/Force", "PixelFx133/Ring");
                if (tide != null) Spawn(map, cell, tide, 0, center, center, color, sc * 1.15f, 44, false, "", 0f);
                string col = PickSet("Evolution182/PressureColumn", "PixelFx144/BEAM_Aurora");
                if (col != null) Spawn(map, cell, col, 0, center, center, Color.Lerp(color, Color.white, 0.45f), sc * 0.95f, 52, false, "", 0f);
                string elems = PickSet("Evolution175/EvoElements", "ETFX129/ETFXGlint129");
                if (elems != null) Spawn(map, cell, elems, 0, center, center, Color.white, sc * 0.90f, 36, false, "", 0f);
            }
            else
            {
                string flash = PickSet("Evolution183/EvoFlash", "ETFX130/ETFXGlow130", "Hybrid150/Spectrum");
                if (flash != null) Spawn(map, cell, flash, 0, center, center, Color.white, sc * 1.55f, 32, false, "", 0f);
                string spec = PickSet("Hybrid150/Spectrum", "PixelFx144/ORB_Arcane", "PixelFx133/Moon");
                if (spec != null) Spawn(map, cell, spec, 0, center, center, color, sc * 1.35f, 28, false, "", 0f);
            }
        }

        public static void SpawnEvolutionBurst(Map map, Vector3 center, Color color, float scale)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            string set = PickSet("Hybrid150/Spectrum", "PixelFx144/ORB_Arcane", "PixelFx133/Moon", "PixelFx133/Ring");
            if (set == null) return;
            Spawn(map, cell, set, 0, center, center, color, Mathf.Max(1.3f, scale), 28, false, "", 0f);
        }

        public static void SpawnAwakeningFrameVfx(Map map, Vector3 center, Color color, string kind)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            string set;
            if (kind == "dynamax") set = PickSet("PixelFx144/WAVE_Vortex", "Hybrid150/Burst", "Imported166/LightningStrike");
            else if (kind == "tera") set = PickSet("Hybrid150/Aurora", "Hybrid150/Spectrum", "PixelFx133/Moon");
            else if (kind == "zmove") set = PickSet("Imported166/LightningStrike", "Hybrid150/Burst", "Hybrid150/Crest");
            else set = PickSet("Hybrid150/Spectrum", "Hybrid150/Crest", "PixelFx144/ORB_Arcane");
            if (set == null) return;
            Spawn(map, cell, set, 0, center, center, color, 1.65f, 26, false, "", 0f);
        }

        public static Thing_PokemonFrameVfx Spawn(
            Map map, IntVec3 cell, string set, int frames,
            Vector3 start, Vector3 end, Color tint, float scale, int duration,
            bool beam, string singleFrame)
        {
            return Spawn(map, cell, set, frames, start, end, tint, scale, duration, beam, singleFrame, 0f);
        }

        public static Thing_PokemonFrameVfx Spawn(
            Map map, IntVec3 cell, string set, int frames,
            Vector3 start, Vector3 end, Color tint, float scale, int duration,
            bool beam, string singleFrame, float angleDeg)
        {
            if (map == null || !cell.InBounds(map)) return null;
            if (!SetExists(set)) return null;
            ThingDef fxDef = PokemonDefOf.PKC_PokeWorldVfx;
            if (fxDef == null) fxDef = DefDatabase<ThingDef>.GetNamed("PKC_PokeWorldVfx", false);
            if (fxDef == null) return null;
            int availableFrames = GetFrameCount(set);
            if (availableFrames <= 0) return null;
            Thing_PokemonFrameVfx fx = GenSpawn.Spawn(fxDef, cell, map, WipeMode.Vanish) as Thing_PokemonFrameVfx;
            if (fx == null) return null;
            fx.frameSet = set;
            fx.singleFrame = singleFrame ?? "";
            fx.frameCount = Math.Max(1, frames > 0 ? Math.Min(frames, availableFrames) : availableFrames);
            fx.durationTicks = Math.Max(4, duration);
            fx.frameTicks = Math.Max(1, fx.durationTicks / fx.frameCount);
            fx.beam = beam;
            fx.angleDeg = angleDeg;
            fx.startPos = start;
            fx.endPos = end;
            fx.tintColor = tint;
            fx.scale = Mathf.Max(0.1f, scale);
            SpawnedCount++;
            return fx;
        }
    }
}
