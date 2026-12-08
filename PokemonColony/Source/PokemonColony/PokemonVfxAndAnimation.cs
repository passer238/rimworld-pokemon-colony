using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public enum PokemonVfxStyle
    {
        Beam,         // 激光/闪电/高压射线（从施法者拉到目标点）
        Slash,        // 近战爪击/斩击弧光（叠加旋转扫掠）
        Ring,         // 冲击波/地震/AOE 扩散光环
        Pillar,       // 天降落雷/陨石/Z招式/觉醒冲天光柱
        Starburst,    // 暴击/进化/形态切换/命中星芒
        ShieldFlash,  // 守住/替身/减伤瞬间护盾闪光
        CaptureAnim,  // 精灵球抛投 + 能量吸收 + 摇晃 + 收服星花/挣脱爆发
        CaptureBeam,  // 精灵球收回/放出垂直能量光束
        RisingIcon,   // 漂浮上升渐隐图标（爱心、升级光环等）
        EggCrackBurst,// 宝可梦蛋破壳裂纹闪光
        EvolutionStage// 多阶段进化演出（白光新旧形态交替闪烁 + 光柱汇聚 + 爆闪现身）
    }

    [StaticConstructorOnStartup]
    public class Thing_PokemonVfx : Thing
    {
        public PokemonVfxStyle style = PokemonVfxStyle.Starburst;
        public Vector3 startPos;
        public Vector3 endPos;
        public Color tintColor = Color.white;
        public float startScale = 0.6f;
        public float endScale = 2.0f;
        public float beamWidth = 0.55f;
        public float baseAngle = 0f;
        public float spinSpeed = 0f;
        public int durationTicks = 24;
        public bool captureSuccess = true;
        public int captureShakeCount = 3;
        public string iconKey = "";
        public string ballDefName = "";
        public string evoOldTexPath = "";
        public string evoNewTexPath = "";
        public Pawn evoTargetPawn = null;
        private int ageTicks = 0;

        private static Material matBeam;
        private static Material matSlash;
        private static Material matRing;
        private static Material matPillar;
        private static Material matStarburst;
        private static Material matShield;
        private static Material matAuraRing;
        private static readonly Dictionary<string, Material> ExtraMats = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> BallMats = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> EvoSilMats = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static bool matsLoaded = false;

        private static void RegisterExtraMat(string key, string texName, Shader shader)
        {
            string fullPath = "Things/Mote/PokemonColony/" + texName;
            if (ContentFinder<Texture2D>.Get(fullPath, false) != null)
            {
                ExtraMats[key] = MaterialPool.MatFrom(fullPath, shader, Color.white);
            }
        }

        private static void EnsureMaterials()
        {
            if (matsLoaded) return;
            matsLoaded = true;
            matBeam = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Beam", ShaderDatabase.MoteGlow, Color.white);
            matSlash = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Slash", ShaderDatabase.MoteGlow, Color.white);
            matRing = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Ring", ShaderDatabase.MoteGlow, Color.white);
            matPillar = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Pillar", ShaderDatabase.MoteGlow, Color.white);
            matStarburst = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Starburst", ShaderDatabase.MoteGlow, Color.white);
            matShield = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_Shield", ShaderDatabase.MoteGlow, Color.white);
            matAuraRing = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_AuraRing", ShaderDatabase.MoteGlow, Color.white);

            // 带深色清晰描边的实体/图标材质使用 Transparent 避免加色混合吞噬轮廓
            RegisterExtraMat("CaptureBall", "Vfx_CaptureBall", ShaderDatabase.Transparent);
            RegisterExtraMat("HealHeart", "Vfx_HealHeart", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusZzz", "Vfx_StatusZzz", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusConfuse", "Vfx_StatusConfuse", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusPoison", "Vfx_StatusPoison", ShaderDatabase.Transparent);

            // 纯光效材质使用 MoteGlow
            RegisterExtraMat("CaptureBeam", "Vfx_CaptureBeam", ShaderDatabase.MoteGlow);
            RegisterExtraMat("ShinyStar", "Vfx_ShinyStar", ShaderDatabase.MoteGlow);
            RegisterExtraMat("LevelUpHalo", "Vfx_LevelUpHalo", ShaderDatabase.MoteGlow);
            RegisterExtraMat("EggCrack", "Vfx_EggCrack", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusIce", "Vfx_StatusIce", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusBolt", "Vfx_StatusBolt", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusFlame", "Vfx_StatusFlame", ShaderDatabase.MoteGlow);

            // v6.7 核心战斗状态、场地与印记叠加材质
            RegisterExtraMat("SubstituteDoll", "Vfx_SubstituteDoll", ShaderDatabase.Transparent);
            RegisterExtraMat("TeraCrown", "Vfx_TeraCrown", ShaderDatabase.Transparent);
            RegisterExtraMat("DynamaxCloud", "Vfx_DynamaxCloud", ShaderDatabase.Transparent);
            RegisterExtraMat("TerrainElectric", "Vfx_TerrainElectric", ShaderDatabase.MoteGlow);
            RegisterExtraMat("TerrainGrassy", "Vfx_TerrainGrassy", ShaderDatabase.Transparent);
            RegisterExtraMat("TerrainMisty", "Vfx_TerrainMisty", ShaderDatabase.MoteGlow);
            RegisterExtraMat("TerrainPsychic", "Vfx_TerrainPsychic", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatUp", "Vfx_StatUp", ShaderDatabase.Transparent);
            RegisterExtraMat("StatDown", "Vfx_StatDown", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusLeechSeed", "Vfx_StatusLeechSeed", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusSnare", "Vfx_StatusSnare", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusDaze", "Vfx_StatusDaze", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusLevitate", "Vfx_StatusLevitate", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusSafeguard", "Vfx_StatusSafeguard", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusTailwind", "Vfx_StatusTailwind", ShaderDatabase.MoteGlow);
            RegisterExtraMat("StatusDestinyBond", "Vfx_StatusDestinyBond", ShaderDatabase.MoteGlow);
            RegisterExtraMat("MarkWet", "Vfx_MarkWet", ShaderDatabase.Transparent);
            RegisterExtraMat("MarkShattered", "Vfx_MarkShattered", ShaderDatabase.Transparent);
            RegisterExtraMat("StatusCritFocus", "Vfx_StatusCritFocus", ShaderDatabase.MoteGlow);
        }

        public static Material GetShieldMaterial()
        {
            EnsureMaterials();
            return matShield;
        }

        public static Material GetAuraRingMaterial()
        {
            EnsureMaterials();
            return matAuraRing;
        }

        public static Material GetStarburstMaterial()
        {
            EnsureMaterials();
            return matStarburst;
        }

        public static Material GetExtraMaterial(string key)
        {
            EnsureMaterials();
            if (string.IsNullOrEmpty(key)) return null;
            Material m;
            return ExtraMats.TryGetValue(key, out m) ? m : null;
        }

        private static string ShortBallKey(string ballDefName)
        {
            if (string.IsNullOrEmpty(ballDefName)) return "PokeBall";
            return ballDefName.StartsWith("PKC_", StringComparison.Ordinal) ? ballDefName.Substring(4) : ballDefName;
        }

        public static Color GetBallAccentColor(string ballDefName)
        {
            string k = ShortBallKey(ballDefName);
            if (k == "GreatBall" || k == "DiveBall" || k == "WingBall") return new Color(0.32f, 0.72f, 1.00f);
            if (k == "UltraBall" || k == "FastBall" || k == "SparkBall" || k == "QuickBall") return new Color(1.00f, 0.85f, 0.28f);
            if (k == "MasterBall" || k == "OriginBall") return new Color(0.84f, 0.42f, 1.00f);
            if (k == "PremierBall") return new Color(0.96f, 0.96f, 1.00f);
            if (k == "NestBall" || k == "FriendBall" || k == "SafariBall") return new Color(0.45f, 0.94f, 0.48f);
            if (k == "NetBall" || k == "LureBall" || k == "JetBall" || k == "FeatherBall") return new Color(0.42f, 0.95f, 0.90f);
            if (k == "DuskBall" || k == "MoonBall" || k == "HeavyBall" || k == "GigatonBall") return new Color(0.55f, 0.65f, 0.95f);
            if (k == "HealBall" || k == "LoveBall" || k == "DreamBall") return new Color(1.00f, 0.58f, 0.85f);
            if (k == "LuxuryBall" || k == "LevelBall" || k == "TimerBall") return new Color(1.00f, 0.68f, 0.28f);
            if (k == "BeastBall") return new Color(0.38f, 0.82f, 1.00f);
            if (k == "CherishBall") return new Color(1.00f, 0.28f, 0.36f);
            return new Color(1.00f, 0.42f, 0.42f);
        }

        public static Material GetBallMaterial(string ballDefName)
        {
            EnsureMaterials();
            if (!string.IsNullOrEmpty(ballDefName))
            {
                Material cached;
                if (BallMats.TryGetValue(ballDefName, out cached)) return cached;
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(ballDefName);
                if (td != null && td.graphicData != null && !string.IsNullOrEmpty(td.graphicData.texPath))
                {
                    if (ContentFinder<Texture2D>.Get(td.graphicData.texPath, false) != null)
                    {
                        Material bm = MaterialPool.MatFrom(td.graphicData.texPath, ShaderDatabase.Transparent, Color.white);
                        BallMats[ballDefName] = bm;
                        return bm;
                    }
                }
                BallMats[ballDefName] = GetExtraMaterial("CaptureBall");
                return BallMats[ballDefName];
            }
            return GetExtraMaterial("CaptureBall");
        }

        private static Material GetEvoSilMaterial(string texPath)
        {
            if (string.IsNullOrEmpty(texPath)) return null;
            Material cached;
            if (EvoSilMats.TryGetValue(texPath, out cached)) return cached;
            if (ContentFinder<Texture2D>.Get(texPath, false) == null) return null;
            Material m = MaterialPool.MatFrom(texPath, ShaderDatabase.Transparent, Color.white);
            EvoSilMats[texPath] = m;
            return m;
        }

        protected override void Tick()
        {
            this.ageTicks++;
            if (this.style == PokemonVfxStyle.CaptureAnim && this.Map != null)
            {
                IntVec3 endCell = this.endPos.ToIntVec3();
                IntVec3 startCell = this.startPos.ToIntVec3();
                if (!endCell.InBounds(this.Map)) endCell = this.Position;
                if (!startCell.InBounds(this.Map)) startCell = endCell;

                if (this.ageTicks == 1)
                {
                    PokemonPwAudio.PlaySfx("BallThrow", this.Map, startCell);
                }
                else if (this.ageTicks == 15)
                {
                    PokemonPwAudio.PlaySfx("BallAbsorb", this.Map, endCell);
                }
                else if ((this.ageTicks == 26 && this.captureShakeCount >= 1)
                    || (this.ageTicks == 38 && this.captureShakeCount >= 2)
                    || (this.ageTicks == 50 && this.captureShakeCount >= 3))
                {
                    PokemonPwAudio.PlaySfx("BallShake", this.Map, endCell);
                }
                else if (this.ageTicks == 61)
                {
                    if (this.captureSuccess)
                    {
                        PokemonPwAudio.PlaySfx("CaptureSuccess", this.Map, endCell);
                    }
                    else
                    {
                        PokemonPwAudio.PlaySfx("CaptureBreak", this.Map, endCell);
                    }
                }
            }

            if (this.style == PokemonVfxStyle.EvolutionStage && this.Map != null)
            {
                IntVec3 ec = this.endPos.ToIntVec3();
                if (!ec.InBounds(this.Map)) ec = this.Position;
                if (this.ageTicks == 1)
                {
                    PokemonPwAudio.PlaySfx("EvolveStart", this.Map, ec);
                    PokemonPwVfx.SpawnEvolutionStageFx(this.Map, this.endPos, this.tintColor, this.endScale, false);
                }
                else if (this.ageTicks == 48)
                {
                    PokemonVfxHelper.SpawnShockwaveRing(this.Map, this.endPos, new Color(0.75f, 0.92f, 1.0f), this.endScale * 1.45f, 28);
                    PokemonPwVfx.Spawn(this.Map, ec, "Evolution175/EvoElements", 0, this.endPos, this.endPos, Color.white, Math.Max(1.2f, this.endScale), 36, false, "", 0f);
                }
                else if (this.ageTicks == 105)
                {
                    PokemonPwVfx.SpawnEvolutionStageFx(this.Map, this.endPos, this.tintColor, this.endScale, true);
                    PokemonVfxHelper.SpawnShockwaveRing(this.Map, this.endPos, Color.white, this.endScale * 2.35f, 26);
                    PokemonPwAudio.PlaySfx("EvolveFinish", this.Map, ec);
                    if (this.evoTargetPawn != null && !this.evoTargetPawn.Destroyed)
                    {
                        PokemonPwAudio.PlayCry(this.evoTargetPawn);
                        CompPokemon cpTarget = this.evoTargetPawn.TryGetComp<CompPokemon>();
                        if (cpTarget != null)
                        {
                            cpTarget.TriggerJoyAnim(0.75f);
                            if (cpTarget.isShiny && this.evoTargetPawn.Spawned)
                            {
                                PokemonVfxHelper.SpawnShinySparkleBurst(this.Map, this.evoTargetPawn.DrawPos);
                            }
                        }
                    }
                }
            }

            if (this.ageTicks >= Math.Max(4, this.durationTicks))
            {
                if (!this.Destroyed)
                {
                    this.Destroy(DestroyMode.Vanish);
                }
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            EnsureMaterials();
            float dur = Math.Max(4f, (float)this.durationTicks);
            float t = Mathf.Clamp01(this.ageTicks / dur);
            float alpha = 1.0f;
            if (t < 0.15f) alpha = t / 0.15f;
            else if (t > 0.55f) alpha = Mathf.Clamp01(1.0f - (t - 0.55f) / 0.45f);

            Color c = new Color(this.tintColor.r, this.tintColor.g, this.tintColor.b, this.tintColor.a * alpha);
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, c);

            float yAlt = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.08f;

            if (this.style == PokemonVfxStyle.CaptureAnim)
            {
                DrawCaptureAnim(yAlt);
                return;
            }

            if (this.style == PokemonVfxStyle.EvolutionStage)
            {
                DrawEvolutionStage(yAlt);
                return;
            }

            if (this.style == PokemonVfxStyle.CaptureBeam)
            {
                Material cbm = GetExtraMaterial("CaptureBeam");
                if (cbm == null) return;
                Vector3 a = this.startPos;
                Vector3 b = this.endPos;
                Vector3 diff = b - a;
                diff.y = 0f;
                if (diff.sqrMagnitude < 0.04f)
                {
                    a = new Vector3(b.x, b.y, b.z + 1.35f);
                    diff = b - a;
                    diff.y = 0f;
                }
                float dist = Mathf.Max(0.4f, diff.magnitude);
                Vector3 mid = (a + b) * 0.5f;
                mid.y = yAlt;
                float angle = Mathf.Atan2(diff.x, diff.z) * Mathf.Rad2Deg;
                float widthNow = Mathf.Lerp(this.startScale, this.endScale, t) * (1.0f - t * 0.35f);
                Matrix4x4 mat = Matrix4x4.TRS(mid, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(widthNow, 1f, dist));
                Graphics.DrawMesh(MeshPool.plane10, mat, cbm, 0, null, 0, mpb);
                return;
            }

            if (this.style == PokemonVfxStyle.RisingIcon)
            {
                Material rm = GetExtraMaterial(this.iconKey);
                if (rm == null) rm = matStarburst;
                if (rm == null) return;
                float ease = 1.0f - (1.0f - t) * (1.0f - t);
                float scaleNow = Mathf.Lerp(this.startScale, this.endScale, ease);
                float zRise = ease * Mathf.Max(0.45f, this.beamWidth);
                float sway = Mathf.Sin(t * Mathf.PI * 2.5f) * 0.08f;
                Vector3 pos = new Vector3(this.endPos.x + sway, yAlt + 0.04f, this.endPos.z + zRise);
                Matrix4x4 trs = Matrix4x4.TRS(pos, Quaternion.AngleAxis(this.baseAngle + this.spinSpeed * t, Vector3.up), new Vector3(scaleNow, 1f, scaleNow));
                Graphics.DrawMesh(MeshPool.plane10, trs, rm, 0, null, 0, mpb);
                return;
            }

            if (this.style == PokemonVfxStyle.EggCrackBurst)
            {
                Material em = GetExtraMaterial("EggCrack");
                if (em == null) em = matStarburst;
                if (em == null) return;
                float ease = 1.0f - (1.0f - t) * (1.0f - t);
                float scaleNow = Mathf.Lerp(this.startScale, this.endScale, ease);
                Vector3 pos = new Vector3(this.endPos.x, yAlt + 0.03f, this.endPos.z);
                Matrix4x4 trs = Matrix4x4.TRS(pos, Quaternion.AngleAxis(this.baseAngle + this.spinSpeed * t, Vector3.up), new Vector3(scaleNow, 1f, scaleNow));
                Graphics.DrawMesh(MeshPool.plane10, trs, em, 0, null, 0, mpb);
                return;
            }

            if (this.style == PokemonVfxStyle.Beam && matBeam != null)
            {
                Vector3 a = this.startPos;
                Vector3 b = this.endPos;
                Vector3 diff = b - a;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist < 0.15f) return;

                Vector3 mid = (a + b) * 0.5f;
                mid.y = yAlt;
                float angle = Mathf.Atan2(diff.x, diff.z) * Mathf.Rad2Deg;
                float pulse = 1.0f + 0.18f * Mathf.Sin(t * Mathf.PI * 5f);
                float widthNow = this.beamWidth * pulse * (1.0f - t * 0.35f);
                Matrix4x4 mat = Matrix4x4.TRS(mid, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(widthNow, 1f, dist));
                Graphics.DrawMesh(MeshPool.plane10, mat, matBeam, 0, null, 0, mpb);

                // 核心白色高亮细束
                Color coreC = new Color(1f, 1f, 1f, alpha * 0.85f);
                MaterialPropertyBlock coreMpb = new MaterialPropertyBlock();
                coreMpb.SetColor(ShaderPropertyIDs.Color, coreC);
                Matrix4x4 coreMat = Matrix4x4.TRS(new Vector3(mid.x, yAlt + 0.03f, mid.z), Quaternion.AngleAxis(angle, Vector3.up), new Vector3(widthNow * 0.42f, 1f, dist));
                Graphics.DrawMesh(MeshPool.plane10, coreMat, matBeam, 0, null, 0, coreMpb);
                return;
            }

            if (this.style == PokemonVfxStyle.Pillar && matPillar != null)
            {
                float heightNow = Mathf.Lerp(this.endScale * 1.45f, this.endScale * 2.15f, t);
                float widthNow = Mathf.Lerp(this.startScale, this.endScale * 0.72f, t) * (1.0f - t * 0.25f);
                Vector3 pos = new Vector3(this.endPos.x, yAlt, this.endPos.z + heightNow * 0.42f);
                Matrix4x4 mat = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(widthNow, 1f, heightNow));
                Graphics.DrawMesh(MeshPool.plane10, mat, matPillar, 0, null, 0, mpb);
                return;
            }

            Material useMat = matStarburst;
            if (this.style == PokemonVfxStyle.Slash) useMat = matSlash;
            else if (this.style == PokemonVfxStyle.Ring) useMat = matRing;
            else if (this.style == PokemonVfxStyle.ShieldFlash) useMat = matShield;
            if (useMat == null) return;

            float easeOut = 1.0f - (1.0f - t) * (1.0f - t);
            float sNow = Mathf.Lerp(this.startScale, this.endScale, easeOut);
            float rotNow = this.baseAngle + this.spinSpeed * t;
            Vector3 center = new Vector3(this.endPos.x, yAlt, this.endPos.z);
            if (this.style == PokemonVfxStyle.Slash)
            {
                // 斩击瞬间略微向前推进
                Vector3 fwd = new Vector3(Mathf.Sin(this.baseAngle * Mathf.Deg2Rad), 0f, Mathf.Cos(this.baseAngle * Mathf.Deg2Rad));
                center += fwd * (0.28f * easeOut);
            }
            Matrix4x4 trs2 = Matrix4x4.TRS(center, Quaternion.AngleAxis(rotNow, Vector3.up), new Vector3(sNow, 1f, sNow));
            Graphics.DrawMesh(MeshPool.plane10, trs2, useMat, 0, null, 0, mpb);
        }

        private void DrawEvolutionStage(float yAlt)
        {
            int tick = this.ageTicks;
            float sc = Mathf.Max(1.0f, this.endScale);
            if (tick <= 105)
            {
                float u = Mathf.Clamp01(tick / 105f);
                // 随阶段加速新旧形态纯白发光交替脉冲
                float freq = Mathf.Lerp(4f, 18f, u);
                bool showNew = u > 0.16f && (Mathf.Sin(u * freq * Mathf.PI) > 0f || u > 0.88f);
                string usePath = showNew
                    ? (!string.IsNullOrEmpty(this.evoNewTexPath) ? this.evoNewTexPath : this.evoOldTexPath)
                    : (!string.IsNullOrEmpty(this.evoOldTexPath) ? this.evoOldTexPath : this.evoNewTexPath);
                Material silMat = GetEvoSilMaterial(usePath);

                // 光柱与外环底光
                if (matPillar != null)
                {
                    float pa = 0.25f + 0.55f * Mathf.Sin(u * Mathf.PI);
                    MaterialPropertyBlock pmpb = new MaterialPropertyBlock();
                    pmpb.SetColor(ShaderPropertyIDs.Color, new Color(0.82f, 0.94f, 1.0f, pa));
                    Matrix4x4 pm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt - 0.02f, this.endPos.z + sc * 0.7f), Quaternion.identity, new Vector3(sc * (0.85f + 0.35f * u), 1f, sc * 2.2f));
                    Graphics.DrawMesh(MeshPool.plane10, pm, matPillar, 0, null, 0, pmpb);
                }
                if (matAuraRing != null)
                {
                    float rs = sc * (1.75f - 0.85f * u);
                    MaterialPropertyBlock rmpb = new MaterialPropertyBlock();
                    rmpb.SetColor(ShaderPropertyIDs.Color, new Color(0.70f, 0.90f, 1.0f, 0.75f));
                    Matrix4x4 rm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt, this.endPos.z), Quaternion.AngleAxis(tick * 6f, Vector3.up), new Vector3(rs, 1f, rs));
                    Graphics.DrawMesh(MeshPool.plane10, rm, matAuraRing, 0, null, 0, rmpb);
                }
                if (silMat != null)
                {
                    float pulse = 1.0f + 0.14f * Mathf.Sin(u * freq * Mathf.PI);
                    float ss = sc * pulse * 1.05f;
                    MaterialPropertyBlock smpb = new MaterialPropertyBlock();
                    smpb.SetColor(ShaderPropertyIDs.Color, new Color(1.0f, 1.0f, 1.0f, 0.85f));
                    Matrix4x4 sm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt + 0.05f, this.endPos.z), Quaternion.identity, new Vector3(ss, 1f, ss));
                    Graphics.DrawMesh(MeshPool.plane10, sm, silMat, 0, null, 0, smpb);
                }
                Material glow = GetExtraMaterial("ShinyStar");
                if (glow != null)
                {
                    float gs = sc * (0.45f + 0.75f * Math.Abs(Mathf.Sin(u * freq * Mathf.PI)));
                    MaterialPropertyBlock gmpb = new MaterialPropertyBlock();
                    gmpb.SetColor(ShaderPropertyIDs.Color, new Color(0.88f, 0.96f, 1.0f, 0.72f));
                    Matrix4x4 gm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt + 0.07f, this.endPos.z), Quaternion.AngleAxis(tick * 8f, Vector3.up), new Vector3(gs, 1f, gs));
                    Graphics.DrawMesh(MeshPool.plane10, gm, glow, 0, null, 0, gmpb);
                }
            }
            else
            {
                float u = Mathf.Clamp01((tick - 105) / (float)Math.Max(8, this.durationTicks - 105));
                float alpha = 1.0f - u;
                if (matStarburst != null)
                {
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    mpb.SetColor(ShaderPropertyIDs.Color, new Color(1.0f, 0.96f, 0.78f, alpha));
                    float ss = sc * Mathf.Lerp(1.1f, 3.2f, u);
                    Matrix4x4 sm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt + 0.06f, this.endPos.z), Quaternion.AngleAxis(u * 140f, Vector3.up), new Vector3(ss, 1f, ss));
                    Graphics.DrawMesh(MeshPool.plane10, sm, matStarburst, 0, null, 0, mpb);
                }
            }
        }

        private void DrawCaptureAnim(float yAlt)
        {
            Material ballMat = GetBallMaterial(this.ballDefName);
            Material beamMat = GetExtraMaterial("CaptureBeam");
            Material starMat = GetExtraMaterial("ShinyStar");
            if (ballMat == null) return;
            Color accent = GetBallAccentColor(this.ballDefName);
            string sk = ShortBallKey(this.ballDefName);
            bool eliteBall = sk == "MasterBall" || sk == "UltraBall" || sk == "CherishBall" || sk == "BeastBall" || sk == "OriginBall";

            int tick = this.ageTicks;
            Vector3 pos = this.endPos;
            float angleDeg = 0f;
            float ballScale = 0.56f;
            float ballAlpha = 1.0f;

            if (tick <= 14)
            {
                // 1. 抛物线飞行
                float u = tick / 14f;
                pos = Vector3.Lerp(this.startPos, this.endPos, u);
                pos.z += Mathf.Sin(u * Mathf.PI) * 1.15f;
                angleDeg = u * 540f;
                ballScale = Mathf.Lerp(0.45f, 0.58f, u);
            }
            else if (tick <= 24)
            {
                // 2. 落点球种配色光束吸收
                float u = (tick - 14) / 10f;
                pos = new Vector3(this.endPos.x, yAlt, this.endPos.z + 0.35f * (1f - u));
                if (beamMat != null)
                {
                    float ba = Mathf.Sin(u * Mathf.PI) * 0.92f;
                    MaterialPropertyBlock bmpb = new MaterialPropertyBlock();
                    bmpb.SetColor(ShaderPropertyIDs.Color, new Color(accent.r, accent.g, accent.b, ba));
                    Vector3 bMid = new Vector3(this.endPos.x, yAlt - 0.02f, this.endPos.z + 0.16f);
                    Matrix4x4 bm = Matrix4x4.TRS(bMid, Quaternion.identity, new Vector3(0.75f * (1.2f - u * 0.5f), 1f, 0.95f));
                    Graphics.DrawMesh(MeshPool.plane10, bm, beamMat, 0, null, 0, bmpb);
                }
                if (matRing != null)
                {
                    MaterialPropertyBlock rmpb = new MaterialPropertyBlock();
                    rmpb.SetColor(ShaderPropertyIDs.Color, new Color(accent.r, accent.g, accent.b, (1f - u) * 0.85f));
                    Matrix4x4 rm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt - 0.01f, this.endPos.z), Quaternion.identity, new Vector3(0.6f + u * 1.1f, 1f, 0.6f + u * 1.1f));
                    Graphics.DrawMesh(MeshPool.plane10, rm, matRing, 0, null, 0, rmpb);
                }
            }
            else if (tick <= 60)
            {
                // 3. 精灵球三连左右摇晃（每次 12 tick）
                int shakeIdx = (tick - 24) / 12;
                int subTick = (tick - 24) % 12;
                if (shakeIdx < this.captureShakeCount && subTick < 8)
                {
                    float su = subTick / 8f;
                    angleDeg = Mathf.Sin(su * Mathf.PI * 2f) * 26f;
                    pos.z += Mathf.Abs(Mathf.Sin(su * Mathf.PI)) * 0.07f;
                }
            }
            else
            {
                // 4. 终结判定：成功星花（珍稀球额外双环光爆）/ 失败球色爆裂环
                float u = Mathf.Clamp01((tick - 60) / (float)Math.Max(6, this.durationTicks - 60));
                ballAlpha = 1.0f - u * 0.9f;
                if (this.captureSuccess)
                {
                    if (starMat != null)
                    {
                        float[] starAngles = eliteBall
                            ? new float[] { -64f, -32f, 0f, 32f, 64f }
                            : new float[] { -48f, 0f, 48f };
                        Color starCol = eliteBall ? Color.Lerp(accent, new Color(1f, 0.94f, 0.48f), 0.5f) : new Color(1.0f, 0.92f, 0.42f);
                        for (int si = 0; si < starAngles.Length; si++)
                        {
                            float rad = starAngles[si] * Mathf.Deg2Rad;
                            float dist = 0.25f + u * 0.92f;
                            Vector3 sp = new Vector3(
                                this.endPos.x + Mathf.Sin(rad) * dist,
                                yAlt + 0.06f,
                                this.endPos.z + 0.15f + Mathf.Cos(rad) * dist * 0.8f
                            );
                            float sa = u < 0.25f ? (u / 0.25f) : (1f - (u - 0.25f) / 0.75f);
                            MaterialPropertyBlock smpb = new MaterialPropertyBlock();
                            smpb.SetColor(ShaderPropertyIDs.Color, new Color(starCol.r, starCol.g, starCol.b, Mathf.Clamp01(sa)));
                            Matrix4x4 sm = Matrix4x4.TRS(sp, Quaternion.AngleAxis(u * 180f, Vector3.up), new Vector3(0.45f, 1f, 0.45f));
                            Graphics.DrawMesh(MeshPool.plane10, sm, starMat, 0, null, 0, smpb);
                        }
                    }
                    if (eliteBall && matRing != null)
                    {
                        MaterialPropertyBlock empb = new MaterialPropertyBlock();
                        empb.SetColor(ShaderPropertyIDs.Color, new Color(accent.r, accent.g, accent.b, (1f - u) * 0.8f));
                        float rs = 0.5f + u * 1.45f;
                        Matrix4x4 erm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt + 0.01f, this.endPos.z), Quaternion.identity, new Vector3(rs, 1f, rs));
                        Graphics.DrawMesh(MeshPool.plane10, erm, matRing, 0, null, 0, empb);
                    }
                }
                else
                {
                    if (matRing != null)
                    {
                        MaterialPropertyBlock rmpb = new MaterialPropertyBlock();
                        rmpb.SetColor(ShaderPropertyIDs.Color, new Color(accent.r, accent.g, accent.b, 1f - u));
                        float rs = 0.7f + u * 1.6f;
                        Matrix4x4 rm = Matrix4x4.TRS(new Vector3(this.endPos.x, yAlt, this.endPos.z), Quaternion.identity, new Vector3(rs, 1f, rs));
                        Graphics.DrawMesh(MeshPool.plane10, rm, matRing, 0, null, 0, rmpb);
                    }
                }
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, new Color(1f, 1f, 1f, Mathf.Clamp01(ballAlpha)));
            Matrix4x4 ballTrs = Matrix4x4.TRS(new Vector3(pos.x, yAlt + 0.03f, pos.z), Quaternion.AngleAxis(angleDeg, Vector3.up), new Vector3(ballScale, 1f, ballScale));
            Graphics.DrawMesh(MeshPool.plane10, ballTrs, ballMat, 0, null, 0, mpb);
        }
    }

    public static class PokemonVfxHelper
    {
        public static Thing_PokemonVfx SpawnVfx(
            Map map,
            IntVec3 cell,
            PokemonVfxStyle style,
            Vector3 startPos,
            Vector3 endPos,
            Color color,
            float startScale,
            float endScale,
            int durationTicks,
            float beamWidth = 0.55f,
            float baseAngle = 0f,
            float spinSpeed = 0f)
        {
            if (map == null || PokemonDefOf.PKC_MoveVfxEffect == null || !cell.InBounds(map))
            {
                return null;
            }
            Thing_PokemonVfx fx = GenSpawn.Spawn(PokemonDefOf.PKC_MoveVfxEffect, cell, map, WipeMode.Vanish) as Thing_PokemonVfx;
            if (fx != null)
            {
                fx.style = style;
                fx.startPos = startPos;
                fx.endPos = endPos;
                fx.tintColor = color;
                fx.startScale = startScale;
                fx.endScale = endScale;
                fx.durationTicks = Math.Max(6, durationTicks);
                fx.beamWidth = beamWidth;
                fx.baseAngle = baseAngle;
                fx.spinSpeed = spinSpeed;
            }
            return fx;
        }

        public static string ResolvePawnSouthTexPath(Pawn pawn, CompPokemon comp)
        {
            if (pawn == null) return "";
            string vp;
            if (comp != null && PokemonSpriteVariants.TryGetVariantPath(pawn, comp, out vp))
            {
                return vp + "_south";
            }
            string folder = PokemonSpriteVariants.SpeciesFolder(pawn);
            if (!string.IsNullOrEmpty(folder))
            {
                string p = "Things/Pawn/Pokemon/" + folder + "/" + folder + "_south";
                if (ContentFinder<Texture2D>.Get(p, false) != null) return p;
            }
            return "";
        }

        public static void SpawnEvolutionStageVisual(
            Map map,
            Vector3 center,
            string oldTexPath,
            string newTexPath,
            Color color,
            float scale,
            Pawn newPawn)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Thing_PokemonVfx fx = SpawnVfx(map, cell, PokemonVfxStyle.EvolutionStage, center, center, color, scale, scale, 135, 0.5f, 0f, 0f);
            if (fx != null)
            {
                fx.evoOldTexPath = oldTexPath ?? "";
                fx.evoNewTexPath = newTexPath ?? "";
                fx.evoTargetPawn = newPawn;
            }
        }

        public static void SpawnCaptureSequence(Map map, Vector3 throwFrom, Vector3 targetPos, bool success)
        {
            SpawnCaptureSequence(map, throwFrom, targetPos, success, "");
        }

        public static void SpawnCaptureSequence(Map map, Vector3 throwFrom, Vector3 targetPos, bool success, string ballDefName)
        {
            if (map == null) return;
            IntVec3 cell = targetPos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Thing_PokemonVfx fx = SpawnVfx(map, cell, PokemonVfxStyle.CaptureAnim, throwFrom, targetPos, Color.white, 0.55f, 0.55f, 74, 0.55f, 0f, 0f);
            if (fx != null)
            {
                fx.captureSuccess = success;
                fx.captureShakeCount = success ? 3 : Rand.RangeInclusive(1, 2);
                fx.ballDefName = ballDefName ?? "";
            }
        }

        public static void SpawnBallRecallVisual(Map map, Vector3 pos)
        {
            SpawnBallRecallVisual(map, pos, "");
        }

        public static void SpawnBallRecallVisual(Map map, Vector3 pos, string ballDefName)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Color accent = Thing_PokemonVfx.GetBallAccentColor(ballDefName);
            Vector3 top = new Vector3(pos.x, pos.y, pos.z + 1.25f);
            SpawnVfx(map, cell, PokemonVfxStyle.CaptureBeam, top, pos, accent, 0.85f, 0.25f, 22, 0.6f, 0f, 0f);
            SpawnShockwaveRing(map, pos, accent, 0.9f, 18);
            PokemonPwAudio.PlaySfx("BallAbsorb", map, cell);
        }

        public static void SpawnBallReleaseVisual(Map map, Vector3 pos, bool isShiny)
        {
            SpawnBallReleaseVisual(map, pos, isShiny, "");
        }

        public static void SpawnBallReleaseVisual(Map map, Vector3 pos, bool isShiny, string ballDefName)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Color accent = Thing_PokemonVfx.GetBallAccentColor(ballDefName);
            Color beamCol = Color.Lerp(accent, Color.white, 0.35f);
            Vector3 top = new Vector3(pos.x, pos.y, pos.z + 1.35f);
            SpawnVfx(map, cell, PokemonVfxStyle.CaptureBeam, pos, top, beamCol, 0.35f, 0.95f, 22, 0.7f, 0f, 0f);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, pos, pos, beamCol, 0.4f, 1.55f, 18, 0.5f, 0f, 120f);
            PokemonPwAudio.PlaySfx("BallRelease", map, cell);
            if (isShiny)
            {
                SpawnShinySparkleBurst(map, pos);
            }
        }

        public static void SpawnLevelUpVisual(Map map, Vector3 pos)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Thing_PokemonVfx halo = SpawnVfx(map, cell, PokemonVfxStyle.RisingIcon, pos, pos, new Color(1.0f, 0.92f, 0.42f), 0.95f, 1.55f, 34, 0.85f, 0f, 95f);
            if (halo != null) halo.iconKey = "LevelUpHalo";
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, pos, pos, new Color(1.0f, 0.95f, 0.58f), 0.45f, 1.65f, 22, 0.5f, 0f, 130f);
            PokemonPwAudio.PlaySfx("LevelUp", map, cell);
        }

        public static void SpawnHealHeartVisual(Map map, Vector3 pos)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Thing_PokemonVfx heart = SpawnVfx(map, cell, PokemonVfxStyle.RisingIcon, pos, new Vector3(pos.x, pos.y, pos.z + 0.35f), Color.white, 0.42f, 0.62f, 36, 0.75f, 0f, 0f);
            if (heart != null) heart.iconKey = "HealHeart";
        }

        public static void SpawnShinySparkleBurst(Map map, Vector3 pos)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 120f + 20f;
                Vector3 offset = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * 0.45f, 0f, Mathf.Sin(ang * Mathf.Deg2Rad) * 0.45f);
                Thing_PokemonVfx star = SpawnVfx(map, cell, PokemonVfxStyle.RisingIcon, pos, pos + offset, new Color(1.0f, 0.94f, 0.52f), 0.45f, 0.72f, 32, 0.52f, ang, 140f);
                if (star != null) star.iconKey = "ShinyStar";
            }
            PokemonPwAudio.PlaySfx("ShinySparkle", map, cell);
        }

        public static void SpawnEggHatchVisual(Map map, Vector3 pos, bool isShiny)
        {
            if (map == null) return;
            IntVec3 cell = pos.ToIntVec3();
            if (!cell.InBounds(map)) return;
            SpawnVfx(map, cell, PokemonVfxStyle.EggCrackBurst, pos, pos, new Color(1.0f, 0.96f, 0.78f), 0.45f, 1.85f, 28, 0.5f, 0f, 55f);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, pos, pos, new Color(1.0f, 0.90f, 0.48f), 0.40f, 1.95f, 26, 0.5f, 0f, 140f);
            SpawnShockwaveRing(map, pos, new Color(1.0f, 0.92f, 0.62f), 1.35f, 24);
            PokemonPwAudio.PlaySfx("EggHatch", map, cell);
            if (isShiny)
            {
                SpawnShinySparkleBurst(map, pos);
            }
        }

        public static void SpawnBeam(Map map, Vector3 from, Vector3 to, Color color, float width, int durationTicks)
        {
            if (map == null) return;
            IntVec3 cell = to.ToIntVec3();
            if (!cell.InBounds(map)) cell = from.ToIntVec3();
            if (!cell.InBounds(map)) return;
            SpawnVfx(map, cell, PokemonVfxStyle.Beam, from, to, color, 1f, 1f, durationTicks, width, 0f, 0f);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, to, to, color, 0.5f, 1.55f, Math.Max(12, durationTicks - 4), 0.5f, Rand.Range(0f, 360f), 90f);
        }

        public static void SpawnSlash(Map map, Vector3 from, Vector3 to, Color color, float scale)
        {
            if (map == null) return;
            IntVec3 cell = to.ToIntVec3();
            if (!cell.InBounds(map)) return;
            Vector3 dir = to - from;
            float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            SpawnVfx(map, cell, PokemonVfxStyle.Slash, from, to, color, scale * 0.72f, scale * 1.35f, 14, 0.5f, angle - 35f, 95f);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, to, to, Color.Lerp(color, Color.white, 0.45f), 0.35f, scale * 0.95f, 12, 0.5f, Rand.Range(0f, 90f), 120f);
        }

        public static void SpawnShockwaveRing(Map map, Vector3 center, Color color, float radius, int durationTicks)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            float targetScale = Mathf.Clamp(radius * 2.15f, 1.6f, 14.0f);
            SpawnVfx(map, cell, PokemonVfxStyle.Ring, center, center, color, 0.5f, targetScale, durationTicks, 0.5f, Rand.Range(0f, 360f), 45f);
        }

        public static void SpawnSkyPillar(Map map, Vector3 center, Color color, float widthScale, int durationTicks)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            SpawnVfx(map, cell, PokemonVfxStyle.Pillar, center, center, color, widthScale * 0.9f, widthScale * 1.9f, durationTicks, 0.5f, 0f, 0f);
            SpawnVfx(map, cell, PokemonVfxStyle.Ring, center, center, color, 0.45f, widthScale * 2.6f, durationTicks + 6, 0.5f, 0f, 30f);
        }

        public static void SpawnAwakeningBurst(Map map, Vector3 center, Color color, float scale)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            SpawnSkyPillar(map, center, color, scale * 1.15f, 34);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, center, center, Color.Lerp(color, Color.white, 0.35f), 0.6f, scale * 2.4f, 28, 0.5f, 0f, 140f);
            SpawnShockwaveRing(map, center, color, scale * 1.9f, 30);
        }

        // 进化专用过渡：约 48 tick，白闪 + 光柱 + 双层冲击波 + 星芒。
        public static void SpawnEvolutionTransition(Map map, Vector3 center, Color color, float scale)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;

            Color white = Color.Lerp(color, Color.white, 0.68f);
            SpawnVfx(map, cell, PokemonVfxStyle.ShieldFlash, center, center, white,
                scale * 0.45f, scale * 1.85f, 18, 0.5f, 0f, 0f);
            SpawnSkyPillar(map, center, color, scale * 1.30f, 48);
            SpawnVfx(map, cell, PokemonVfxStyle.Starburst, center, center, white,
                0.40f, scale * 3.0f, 40, 0.5f, 0f, 180f);
            SpawnShockwaveRing(map, center, color, scale * 2.15f, 30);
            SpawnShockwaveRing(map, center, white, scale * 2.75f, 44);
            PokemonPwVfx.SpawnEvolutionBurst(map, center, color, scale);
        }

        public static void SpawnShieldFlash(Map map, Vector3 center, Color color, float scale)
        {
            if (map == null) return;
            IntVec3 cell = center.ToIntVec3();
            if (!cell.InBounds(map)) return;
            SpawnVfx(map, cell, PokemonVfxStyle.ShieldFlash, center, center, color, scale * 0.85f, scale * 1.45f, 20, 0.5f, 0f, 0f);
        }

        // 按招式名/分类自动识别专属视觉表现形态（光束 / 斩击 / 天降落雷陨石 / 冲击波）
        public static bool IsBeamMove(string defName, string moveLabel, string moveCategory)
        {
            if (string.Equals(moveCategory, "Physical", StringComparison.Ordinal)) return false;
            string n = defName ?? "";
            string l = moveLabel ?? "";
            return n.IndexOf("Beam", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Ray", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Cannon", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Flamethrower", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Thunderbolt", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("HydroPump", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Blast", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Geyser", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Bolt", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("WaterGun", StringComparison.OrdinalIgnoreCase) >= 0
                || l.Contains("光线") || l.Contains("光束") || l.Contains("光炮") || l.Contains("水炮")
                || l.Contains("喷射") || l.Contains("十万伏特") || l.Contains("电磁炮") || l.Contains("极巨炮")
                || l.Contains("无极光束") || l.Contains("暗影之光") || l.Contains("光子喷涌");
        }

        public static bool IsSkyStrikeMove(string defName, string moveLabel)
        {
            string n = defName ?? "";
            string l = moveLabel ?? "";
            return n.IndexOf("Thunder", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Meteor", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Draco", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Judgment", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Blizzard", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Sky", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Moon", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Starstorm", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Astral", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Icicle", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("RockSlide", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Eruption", StringComparison.OrdinalIgnoreCase) >= 0
                || l.Contains("打雷") || l.Contains("流星") || l.Contains("制裁") || l.Contains("暴风雪")
                || l.Contains("落雷") || l.Contains("天降") || l.Contains("血月") || l.Contains("星碎")
                || l.Contains("星群") || l.Contains("陨石");
        }

        public static bool IsSlashOrMeleeMove(string defName, string moveLabel, string moveCategory)
        {
            if (string.Equals(moveCategory, "Physical", StringComparison.Ordinal)) return true;
            string n = defName ?? "";
            string l = moveLabel ?? "";
            return n.IndexOf("Slash", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Claw", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Blade", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Sword", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Cut", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Bite", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Punch", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Kick", StringComparison.OrdinalIgnoreCase) >= 0
                || l.Contains("斩") || l.Contains("爪") || l.Contains("拳") || l.Contains("剑") || l.Contains("咬");
        }

        // 在招式施放瞬间播发对应动画状态（攻击前冲/蓄力 + 音效 + 视觉起手）
        public static void TriggerCastVisuals(
            Pawn caster,
            CompPokemon comp,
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
            Map map = caster.Map;
            Vector3 from = caster.DrawPos;
            Vector3 to = target.IsValid
                ? (target.Thing != null ? target.Thing.DrawPos : target.Cell.ToVector3Shifted())
                : from + caster.Rotation.FacingCell.ToVector3();

            PokemonPwAudio.PlayMoveSound(caster, abilityDefName, moveType, moveCategory, moveKind, moveLabel);
            PokemonPwVfx.SpawnCast(caster, target, abilityDefName, moveLabel, moveCategory, moveKind, moveType, info, aoeRadius);

            // 驱动宝可梦动作动画（强化/治疗/天气蓄力播 Charge，近距离物理斩击播 Attack + 前冲，远程/光束/AOE 播 Shoot）
            if (comp != null)
            {
                if (moveKind == "buff" || moveKind == "heal" || moveKind == "weather" || moveKind == "wish")
                {
                    comp.TriggerChargeAnim(0.45f);
                }
                else if (IsSlashOrMeleeMove(abilityDefName, moveLabel, moveCategory)
                    && moveKind != "aoe"
                    && (to - from).sqrMagnitude <= 25f)
                {
                    comp.TriggerLungeAnim(to - from);
                }
                else
                {
                    comp.TriggerShootAnim(to - from, 0.48f);
                }
            }

            Color col = info.textColor;
            if (moveKind == "buff" || moveKind == "heal")
            {
                SpawnShockwaveRing(map, from, moveKind == "heal" ? new Color(0.55f, 1.0f, 0.72f) : col, 1.35f, 22);
                SpawnVfx(map, caster.Position, PokemonVfxStyle.Starburst, from, from, col, 0.45f, 1.45f, 18, 0.5f, 0f, 120f);
                if (moveKind == "heal")
                {
                    SpawnHealHeartVisual(map, from);
                }
                return;
            }
            if (moveKind == "aoe")
            {
                float r = aoeRadius > 0.5f ? aoeRadius : 3.5f;
                SpawnShockwaveRing(map, to, col, r, 26);
                if (IsSkyStrikeMove(abilityDefName, moveLabel))
                {
                    SpawnSkyPillar(map, to, col, Mathf.Clamp(r * 0.45f, 1.1f, 2.5f), 26);
                }
                else if (IsBeamMove(abilityDefName, moveLabel, moveCategory))
                {
                    SpawnBeam(map, from, to, col, 0.75f, 20);
                }
                return;
            }

            // 单体技能起手差异化特效
            if (IsBeamMove(abilityDefName, moveLabel, moveCategory))
            {
                SpawnBeam(map, from, to, col, 0.58f, 18);
            }
            else if (IsSkyStrikeMove(abilityDefName, moveLabel))
            {
                SpawnSkyPillar(map, to, col, 1.15f, 22);
            }
            else if (IsSlashOrMeleeMove(abilityDefName, moveLabel, moveCategory))
            {
                float distSq = (to - from).sqrMagnitude;
                if (distSq <= 16f)
                {
                    SpawnSlash(map, from, to, col, 1.25f);
                }
            }
        }

        // 在投射物命中时触发差异化终结特效
        public static void TriggerImpactVisuals(
            Map map,
            Vector3 attackerPos,
            Vector3 hitPos,
            string abilityDefName,
            string moveLabel,
            string moveCategory,
            string moveType,
            TypeMoveInfo info,
            float effectiveness)
        {
            if (map == null || info == null) return;
            Color col = info.textColor;
            float boost = effectiveness >= 1.9f ? 1.35f : 1.0f;

            PokemonPwVfx.SpawnImpact(map, attackerPos, hitPos, abilityDefName, moveLabel, moveCategory, moveType, info);

            if (IsSlashOrMeleeMove(abilityDefName, moveLabel, moveCategory))
            {
                SpawnSlash(map, attackerPos, hitPos, col, 1.15f * boost);
            }
            else if (IsSkyStrikeMove(abilityDefName, moveLabel))
            {
                SpawnSkyPillar(map, hitPos, col, 1.05f * boost, 20);
            }
            else
            {
                IntVec3 cell = hitPos.ToIntVec3();
                if (cell.InBounds(map))
                {
                    SpawnVfx(map, cell, PokemonVfxStyle.Starburst, hitPos, hitPos, col, 0.45f, 1.35f * boost, 14, 0.5f, Rand.Range(0f, 90f), 110f);
                }
                if (effectiveness >= 1.9f)
                {
                    SpawnShockwaveRing(map, hitPos, col, 1.55f, 18);
                }
            }
        }

        private static void DrawStatusIconMesh(Material mat, Vector3 pos, float scale, float rotDeg, Color col)
        {
            if (mat == null) return;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, col);
            Matrix4x4 trs = Matrix4x4.TRS(pos, Quaternion.AngleAxis(rotDeg, Vector3.up), new Vector3(scale, 1f, scale));
            Graphics.DrawMesh(MeshPool.plane10, trs, mat, 0, null, 0, mpb);
        }

        // 绘制持续状态光环（护盾球罩/壁垒、爆发法阵、太晶晶冠、闪光星辉、6 大异常持续动画）
        public static void DrawPersistentPawnOverlays(Pawn pawn, CompPokemon comp, Vector3 drawPos)
        {
            if (pawn == null || comp == null || pawn.Dead || !pawn.Spawned) return;
            if (pawn.health == null || pawn.health.hediffSet == null) return;

            float time = Time.realtimeSinceStartup + (pawn.thingIDNumber % 37) * 0.37f;
            HediffSet hs = pawn.health.hediffSet;
            float yBase = drawPos.y - 0.04f;
            float yOver = AltitudeLayer.MoteOverhead.AltitudeFor();

            // 0. 4 大战斗场地脚底地面光效（电气 / 青草 / 薄雾 / 精神）
            if (PokemonDefOf.PKC_Terrain_Electric != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Electric) != null)
            {
                Material tm = Thing_PokemonVfx.GetExtraMaterial("TerrainElectric");
                if (tm != null)
                {
                    float ts = 1.78f + 0.08f * Mathf.Sin(time * 6.0f);
                    DrawStatusIconMesh(tm, new Vector3(drawPos.x, yBase - 0.01f, drawPos.z - 0.08f), ts, (time * 24f) % 360f, new Color(1.0f, 0.94f, 0.45f, 0.72f));
                }
            }
            else if (PokemonDefOf.PKC_Terrain_Grassy != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Grassy) != null)
            {
                Material tm = Thing_PokemonVfx.GetExtraMaterial("TerrainGrassy");
                if (tm != null)
                {
                    float ts = 1.75f + 0.06f * Mathf.Sin(time * 2.6f);
                    DrawStatusIconMesh(tm, new Vector3(drawPos.x, yBase - 0.01f, drawPos.z - 0.08f), ts, (time * 10f) % 360f, new Color(1.0f, 1.0f, 1.0f, 0.85f));
                }
            }
            else if (PokemonDefOf.PKC_Terrain_Misty != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Misty) != null)
            {
                Material tm = Thing_PokemonVfx.GetExtraMaterial("TerrainMisty");
                if (tm != null)
                {
                    float ts = 1.82f + 0.08f * Mathf.Sin(time * 2.2f);
                    DrawStatusIconMesh(tm, new Vector3(drawPos.x, yBase - 0.01f, drawPos.z - 0.08f), ts, (-time * 14f) % 360f, new Color(1.0f, 0.76f, 0.95f, 0.76f));
                }
            }
            else if (PokemonDefOf.PKC_Terrain_Psychic != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Terrain_Psychic) != null)
            {
                Material tm = Thing_PokemonVfx.GetExtraMaterial("TerrainPsychic");
                if (tm != null)
                {
                    float ts = 1.78f + 0.07f * Mathf.Sin(time * 3.6f);
                    DrawStatusIconMesh(tm, new Vector3(drawPos.x, yBase - 0.01f, drawPos.z - 0.08f), ts, (time * 20f) % 360f, new Color(0.95f, 0.45f, 0.92f, 0.74f));
                }
            }

            // 1. 守住 / 尖刺防守 / 替身 / 反射壁·光墙·极光幕 / 神秘守护：护盾与替身玩偶
            bool hasProtect = (PokemonDefOf.PKC_ProtectShield != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_ProtectShield) != null)
                || (PokemonDefOf.PKC_SpikyGuard != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpikyGuard) != null);
            bool hasSub = PokemonDefOf.PKC_SubstituteDecoy != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SubstituteDecoy) != null;
            bool hasAurora = PokemonDefOf.PKC_AuroraVeilWall != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_AuroraVeilWall) != null;
            bool hasReflect = PokemonDefOf.PKC_ReflectWall != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_ReflectWall) != null;
            bool hasLight = PokemonDefOf.PKC_LightScreenWall != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_LightScreenWall) != null;
            if (hasProtect || hasSub || hasAurora || hasReflect || hasLight)
            {
                Material sm = Thing_PokemonVfx.GetShieldMaterial();
                if (sm != null)
                {
                    Color sc;
                    if (hasProtect) sc = new Color(0.55f, 0.94f, 1.00f, 0.68f);
                    else if (hasSub) sc = new Color(0.75f, 1.00f, 0.68f, 0.30f);
                    else if (hasAurora) sc = new Color(0.68f, 1.00f, 0.92f, 0.44f);
                    else if (hasReflect) sc = new Color(1.00f, 0.72f, 0.38f, 0.42f);
                    else sc = new Color(0.88f, 0.65f, 1.00f, 0.42f);
                    float pulse = 1.38f + 0.07f * Mathf.Sin(time * 5.2f);
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    mpb.SetColor(ShaderPropertyIDs.Color, sc);
                    Matrix4x4 trs = Matrix4x4.TRS(new Vector3(drawPos.x, yOver, drawPos.z), Quaternion.identity, new Vector3(pulse, 1f, pulse));
                    Graphics.DrawMesh(MeshPool.plane10, trs, sm, 0, null, 0, mpb);
                }
            }
            if (hasSub)
            {
                Material dollMat = Thing_PokemonVfx.GetExtraMaterial("SubstituteDoll");
                if (dollMat != null)
                {
                    float hop = Mathf.Abs(Mathf.Sin(time * 3.6f)) * 0.06f;
                    float ds = 0.60f + 0.03f * Mathf.Sin(time * 4.8f);
                    Vector3 dp = new Vector3(drawPos.x + 0.28f, yOver + 0.04f, drawPos.z - 0.14f + hop);
                    DrawStatusIconMesh(dollMat, dp, ds, Mathf.Sin(time * 3.6f) * 6f, Color.white);
                }
            }
            if (PokemonDefOf.PKC_SafeguardAura != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SafeguardAura) != null)
            {
                Material sgMat = Thing_PokemonVfx.GetExtraMaterial("StatusSafeguard");
                if (sgMat != null)
                {
                    float sgs = 1.48f + 0.06f * Mathf.Sin(time * 3.4f);
                    DrawStatusIconMesh(sgMat, new Vector3(drawPos.x, yOver + 0.01f, drawPos.z), sgs, (-time * 28f) % 360f, new Color(0.95f, 1.0f, 0.88f, 0.72f));
                }
            }

            // 2. 爆发 / 传说合体 / 发号施令 / 霸主头目 / 束缚 / 电磁浮游：脚下旋转脉动法阵光环
            Color auraCol = Color.clear;
            float auraScale = 1.35f;
            bool isDynamaxed = PokemonDefOf.PKC_Dynamaxed != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Dynamaxed) != null;
            if (isDynamaxed)
            {
                auraCol = new Color(1.00f, 0.28f, 0.56f, 0.72f);
                auraScale = 2.35f;
            }
            else if (comp.fusedPartnerId > 0)
            {
                auraCol = new Color(0.62f, 0.92f, 1.00f, 0.65f);
                auraScale = 1.65f;
            }
            else if (PokemonDefOf.PKC_MegaAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_MegaAwakening) != null)
            {
                auraCol = new Color(0.92f, 0.60f, 1.00f, 0.65f);
                auraScale = 1.55f;
            }
            else if (PokemonDefOf.PKC_PrimalAwakening != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_PrimalAwakening) != null)
            {
                bool isKy = comp.Props != null && comp.Props.speciesKey == "kyogre";
                auraCol = isKy ? new Color(0.35f, 0.85f, 1.00f, 0.70f) : new Color(1.00f, 0.48f, 0.25f, 0.70f);
                auraScale = 1.75f;
            }
            else if (PokemonDefOf.PKC_UltraBurst != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_UltraBurst) != null)
            {
                auraCol = new Color(1.00f, 0.94f, 0.48f, 0.72f);
                auraScale = 1.70f;
            }
            else if (PokemonDefOf.PKC_TatsugiriCommand != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_TatsugiriCommand) != null)
            {
                auraCol = new Color(1.00f, 0.78f, 0.35f, 0.68f);
                auraScale = 1.70f;
            }
            else if (comp.isAlpha)
            {
                auraCol = new Color(0.96f, 0.26f, 0.20f, 0.56f);
                auraScale = 1.65f;
            }

            if (auraCol.a > 0.05f)
            {
                Material am = Thing_PokemonVfx.GetAuraRingMaterial();
                if (am != null)
                {
                    float s = auraScale * (1.0f + 0.06f * Mathf.Sin(time * 3.6f));
                    float rot = (time * 38f) % 360f;
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    mpb.SetColor(ShaderPropertyIDs.Color, auraCol);
                    Matrix4x4 trs = Matrix4x4.TRS(new Vector3(drawPos.x, yBase, drawPos.z - 0.12f), Quaternion.AngleAxis(rot, Vector3.up), new Vector3(s, 1f, s));
                    Graphics.DrawMesh(MeshPool.plane10, trs, am, 0, null, 0, mpb);
                }
            }
            if (isDynamaxed)
            {
                Material dCloud = Thing_PokemonVfx.GetExtraMaterial("DynamaxCloud");
                if (dCloud != null)
                {
                    float dcs = 1.42f + 0.06f * Mathf.Sin(time * 3.0f);
                    DrawStatusIconMesh(dCloud, new Vector3(drawPos.x, yOver + 0.06f, drawPos.z + 0.76f), dcs, (time * 32f) % 360f, new Color(1.0f, 1.0f, 1.0f, 0.94f));
                }
            }
            if (PokemonDefOf.PKC_RootSnare != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_RootSnare) != null)
            {
                Material snMat = Thing_PokemonVfx.GetExtraMaterial("StatusSnare");
                if (snMat != null)
                {
                    float sns = 1.18f + 0.05f * Mathf.Sin(time * 4.2f);
                    DrawStatusIconMesh(snMat, new Vector3(drawPos.x, yBase + 0.01f, drawPos.z - 0.06f), sns, 0f, Color.white);
                }
            }
            if (PokemonDefOf.PKC_LevitateBuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_LevitateBuff) != null)
            {
                Material lvMat = Thing_PokemonVfx.GetExtraMaterial("StatusLevitate");
                if (lvMat != null)
                {
                    float lvs = 1.24f + 0.06f * Mathf.Sin(time * 5.2f);
                    DrawStatusIconMesh(lvMat, new Vector3(drawPos.x, yBase + 0.01f, drawPos.z - 0.12f), lvs, (time * 42f) % 360f, new Color(0.55f, 0.94f, 1.0f, 0.85f));
                }
            }

            // 3. 太晶化：头顶多面太晶皇冠 + 晶辉底芒
            if (comp.IsTerastallized(pawn))
            {
                TypeMoveInfo ti = PokemonTypeChart.GetTypeMoveInfo(comp.GetTeraType());
                Color baseTc = ti != null ? ti.textColor : new Color(0.85f, 0.95f, 1.0f);
                float bob = 0.58f + 0.045f * Mathf.Sin(time * 4.2f);
                Material stm = Thing_PokemonVfx.GetStarburstMaterial();
                if (stm != null)
                {
                    Color gleam = baseTc;
                    gleam.a = 0.58f;
                    DrawStatusIconMesh(stm, new Vector3(drawPos.x, yOver + 0.02f, drawPos.z + bob), 0.72f, (time * 55f) % 360f, gleam);
                }
                Material tcMat = Thing_PokemonVfx.GetExtraMaterial("TeraCrown");
                if (tcMat != null)
                {
                    Color tint = Color.Lerp(Color.white, baseTc, 0.42f);
                    tint.a = 0.98f;
                    DrawStatusIconMesh(tcMat, new Vector3(drawPos.x, yOver + 0.04f, drawPos.z + bob), 0.64f, Mathf.Sin(time * 2.5f) * 5f, tint);
                }
            }

            // 4. 闪光宝可梦：身周周期交替闪耀的 2 颗星辉
            if (comp.isShiny)
            {
                Material shMat = Thing_PokemonVfx.GetExtraMaterial("ShinyStar");
                if (shMat != null)
                {
                    for (int si = 0; si < 2; si++)
                    {
                        float phase = (time * 0.85f + si * 0.5f) % 1.0f;
                        float glint = Mathf.Sin(phase * Mathf.PI);
                        if (glint > 0.15f)
                        {
                            float ang = (si == 0 ? 0.65f : 3.75f) + time * 0.55f;
                            Vector3 sp = new Vector3(drawPos.x + Mathf.Cos(ang) * 0.48f, yOver + 0.05f, drawPos.z + 0.18f + Mathf.Sin(ang) * 0.34f);
                            DrawStatusIconMesh(shMat, sp, 0.28f + 0.12f * glint, time * 75f, new Color(1.0f, 0.94f, 0.55f, glint * 0.92f));
                        }
                    }
                }
            }

            // 5. 睡眠：头顶错峰飘升 Zzz
            bool sleeping = (PokemonDefOf.PKC_SporeSleep != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SporeSleep) != null)
                || (PokemonDefOf.PKC_RestSleep != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_RestSleep) != null)
                || (pawn.jobs != null && pawn.jobs.curDriver != null && pawn.jobs.curDriver.asleep);
            if (sleeping)
            {
                Material zm = Thing_PokemonVfx.GetExtraMaterial("StatusZzz");
                if (zm != null)
                {
                    for (int zi = 0; zi < 2; zi++)
                    {
                        float u = (time * 0.55f + zi * 0.5f) % 1.0f;
                        float a = u < 0.2f ? (u / 0.2f) : (1.0f - (u - 0.2f) / 0.8f);
                        Vector3 zp = new Vector3(drawPos.x + 0.16f + u * 0.28f, yOver + 0.06f, drawPos.z + 0.36f + u * 0.48f);
                        DrawStatusIconMesh(zm, zp, 0.22f + u * 0.14f, 0f, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                    }
                }
            }

            // 6. 麻痹：间歇闪动的金黄电弧
            if (PokemonDefOf.PKC_Paralysis != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Paralysis) != null)
            {
                Material bm = Thing_PokemonVfx.GetExtraMaterial("StatusBolt");
                if (bm != null)
                {
                    float pulse = Mathf.Sin(time * 9.5f);
                    if (pulse > 0.20f)
                    {
                        float side = Mathf.Sin(time * 2.3f) >= 0f ? 0.38f : -0.38f;
                        Vector3 bp = new Vector3(drawPos.x + side, yOver + 0.05f, drawPos.z + 0.12f);
                        DrawStatusIconMesh(bm, bp, 0.34f, side * 25f, new Color(1f, 0.94f, 0.45f, pulse));
                    }
                }
            }

            // 7. 灼伤：体侧上升火苗
            if (PokemonDefOf.PKC_ElementBurn != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_ElementBurn) != null)
            {
                Material fm = Thing_PokemonVfx.GetExtraMaterial("StatusFlame");
                if (fm != null)
                {
                    float u = (time * 1.1f) % 1.0f;
                    float a = u < 0.25f ? (u / 0.25f) : (1f - (u - 0.25f) / 0.75f);
                    Vector3 fp = new Vector3(drawPos.x - 0.32f + Mathf.Sin(time * 8f) * 0.05f, yOver + 0.05f, drawPos.z + 0.06f + u * 0.38f);
                    DrawStatusIconMesh(fm, fp, 0.32f, 0f, new Color(1f, 0.75f, 0.42f, Mathf.Clamp01(a) * 0.92f));
                }
            }

            // 8. 中毒 / 剧毒：交替浮升紫泡
            bool poisoned = (PokemonDefOf.PKC_BadlyPoisoned != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned) != null)
                || hs.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup) != null;
            if (poisoned)
            {
                Material pm = Thing_PokemonVfx.GetExtraMaterial("StatusPoison");
                if (pm != null)
                {
                    for (int pi = 0; pi < 2; pi++)
                    {
                        float u = (time * 0.75f + pi * 0.5f) % 1.0f;
                        float a = u < 0.2f ? (u / 0.2f) : (1f - (u - 0.2f) / 0.8f);
                        float xOff = (pi == 0 ? 0.30f : -0.24f) + Mathf.Sin(u * 5f) * 0.05f;
                        Vector3 pp = new Vector3(drawPos.x + xOff, yOver + 0.05f, drawPos.z + 0.08f + u * 0.42f);
                        DrawStatusIconMesh(pm, pp, 0.26f + u * 0.08f, 0f, new Color(1f, 1f, 1f, Mathf.Clamp01(a) * 0.92f));
                    }
                }
            }

            // 9. 冰冻 / 霜寒：左右脉动冰晶
            bool chilled = (PokemonDefOf.PKC_FrostChill != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_FrostChill) != null)
                || (PokemonDefOf.PKC_Mark_Chilled != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Mark_Chilled) != null);
            if (chilled)
            {
                Material im = Thing_PokemonVfx.GetExtraMaterial("StatusIce");
                if (im != null)
                {
                    float pulse = 0.65f + 0.25f * Mathf.Sin(time * 3.8f);
                    DrawStatusIconMesh(im, new Vector3(drawPos.x - 0.36f, yOver + 0.04f, drawPos.z + 0.16f), 0.32f, time * 25f, new Color(0.75f, 0.96f, 1f, pulse));
                    DrawStatusIconMesh(im, new Vector3(drawPos.x + 0.36f, yOver + 0.04f, drawPos.z + 0.22f), 0.28f, -time * 25f, new Color(0.75f, 0.96f, 1f, pulse));
                }
            }

            // 10. 混乱/挑衅/终焉诅咒/精神异常：头顶旋转金星
            bool confused = pawn.InMentalState
                || (PokemonDefOf.PKC_Taunted != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Taunted) != null)
                || (PokemonDefOf.PKC_PerishCurse != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_PerishCurse) != null);
            if (confused)
            {
                Material cm = Thing_PokemonVfx.GetExtraMaterial("StatusConfuse");
                if (cm != null)
                {
                    for (int ci = 0; ci < 3; ci++)
                    {
                        float ang = time * 3.6f + ci * (Mathf.PI * 2f / 3f);
                        Vector3 cp = new Vector3(drawPos.x + Mathf.Cos(ang) * 0.32f, yOver + 0.07f, drawPos.z + 0.56f + Mathf.Sin(ang) * 0.12f);
                        DrawStatusIconMesh(cm, cp, 0.22f, time * 90f, Color.white);
                    }
                }
            }

            // 11. 目眩 / 失准：头顶旋转黑紫漩涡
            if (PokemonDefOf.PKC_BlindDaze != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_BlindDaze) != null)
            {
                Material dzMat = Thing_PokemonVfx.GetExtraMaterial("StatusDaze");
                if (dzMat != null)
                {
                    DrawStatusIconMesh(dzMat, new Vector3(drawPos.x, yOver + 0.07f, drawPos.z + 0.54f), 0.44f, (-time * 135f) % 360f, new Color(1.0f, 1.0f, 1.0f, 0.92f));
                }
            }

            // 12. 能力上升 / 下降动态箭头（互不重叠）
            bool hasStatUp = (PokemonDefOf.PKC_SwordsDanceBuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SwordsDanceBuff) != null)
                || (PokemonDefOf.PKC_DragonDanceBuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_DragonDanceBuff) != null)
                || (PokemonDefOf.PKC_IronDefenseBuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_IronDefenseBuff) != null)
                || (PokemonDefOf.PKC_CalmMindBuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_CalmMindBuff) != null)
                || (PokemonDefOf.PKC_SpAtkUp != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkUp) != null)
                || (PokemonDefOf.PKC_SpDefUp != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpDefUp) != null)
                || (PokemonDefOf.PKC_SpeedUp != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpeedUp) != null)
                || (PokemonDefOf.PKC_EvasionUp != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_EvasionUp) != null);
            if (hasStatUp)
            {
                Material suMat = Thing_PokemonVfx.GetExtraMaterial("StatUp");
                if (suMat != null)
                {
                    float u = (time * 0.90f) % 1.0f;
                    float a = u < 0.2f ? (u / 0.2f) : (1.0f - (u - 0.2f) / 0.8f);
                    DrawStatusIconMesh(suMat, new Vector3(drawPos.x + 0.42f, yOver + 0.06f, drawPos.z + 0.04f + u * 0.40f), 0.34f, 0f, new Color(1f, 1f, 1f, Mathf.Clamp01(a) * 0.92f));
                }
            }
            bool hasStatDown = (PokemonDefOf.PKC_DefDown != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_DefDown) != null)
                || (PokemonDefOf.PKC_SpAtkDown != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpAtkDown) != null)
                || (PokemonDefOf.PKC_SpDefDown != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_SpDefDown) != null)
                || (PokemonDefOf.PKC_Intimidated != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Intimidated) != null)
                || (PokemonDefOf.PKC_EntryHazardDebuff != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_EntryHazardDebuff) != null);
            if (hasStatDown)
            {
                Material sdMat = Thing_PokemonVfx.GetExtraMaterial("StatDown");
                if (sdMat != null)
                {
                    float u = (time * 0.90f) % 1.0f;
                    float a = u < 0.2f ? (u / 0.2f) : (1.0f - (u - 0.2f) / 0.8f);
                    DrawStatusIconMesh(sdMat, new Vector3(drawPos.x - 0.42f, yOver + 0.06f, drawPos.z + 0.44f - u * 0.40f), 0.34f, 0f, new Color(1f, 1f, 1f, Mathf.Clamp01(a) * 0.92f));
                }
            }

            // 13. 寄生种子：交替漂升藤芽种子
            if (PokemonDefOf.PKC_LeechSeeded != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_LeechSeeded) != null)
            {
                Material lsMat = Thing_PokemonVfx.GetExtraMaterial("StatusLeechSeed");
                if (lsMat != null)
                {
                    for (int li = 0; li < 2; li++)
                    {
                        float u = (time * 0.72f + li * 0.5f) % 1.0f;
                        float a = u < 0.2f ? (u / 0.2f) : (1.0f - (u - 0.2f) / 0.8f);
                        float xOff = li == 0 ? -0.28f : 0.28f;
                        DrawStatusIconMesh(lsMat, new Vector3(drawPos.x + xOff, yOver + 0.05f, drawPos.z - 0.04f + u * 0.34f), 0.28f, Mathf.Sin(time * 4f + li) * 8f, new Color(1f, 1f, 1f, Mathf.Clamp01(a) * 0.94f));
                    }
                }
            }

            // 14. 其余高频战术状态（顺风 / 同命 / 潮湿 / 破甲 / 聚气挺住）
            if (PokemonDefOf.PKC_TailwindAura != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_TailwindAura) != null)
            {
                Material twMat = Thing_PokemonVfx.GetExtraMaterial("StatusTailwind");
                if (twMat != null)
                {
                    float u = (time * 1.15f) % 1.0f;
                    float a = u < 0.2f ? (u / 0.2f) : (1.0f - (u - 0.2f) / 0.8f);
                    DrawStatusIconMesh(twMat, new Vector3(drawPos.x - 0.22f + u * 0.44f, yOver + 0.04f, drawPos.z + 0.24f), 0.34f, 0f, new Color(0.65f, 1.0f, 0.92f, Mathf.Clamp01(a) * 0.82f));
                }
            }
            if (PokemonDefOf.PKC_DestinyBond != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_DestinyBond) != null)
            {
                Material dbMat = Thing_PokemonVfx.GetExtraMaterial("StatusDestinyBond");
                if (dbMat != null)
                {
                    float p = 0.55f + 0.35f * Mathf.Sin(time * 3.8f);
                    DrawStatusIconMesh(dbMat, new Vector3(drawPos.x, yOver + 0.05f, drawPos.z + 0.38f), 0.38f, Mathf.Sin(time * 2.5f) * 12f, new Color(0.92f, 0.48f, 1.0f, p));
                }
            }
            if (PokemonDefOf.PKC_Mark_Wet != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Mark_Wet) != null)
            {
                Material mwMat = Thing_PokemonVfx.GetExtraMaterial("MarkWet");
                if (mwMat != null)
                {
                    DrawStatusIconMesh(mwMat, new Vector3(drawPos.x + 0.30f, yOver + 0.05f, drawPos.z + 0.30f), 0.24f, 0f, new Color(1f, 1f, 1f, 0.88f));
                }
            }
            if (PokemonDefOf.PKC_Mark_Shattered != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_Mark_Shattered) != null)
            {
                Material msMat = Thing_PokemonVfx.GetExtraMaterial("MarkShattered");
                if (msMat != null)
                {
                    DrawStatusIconMesh(msMat, new Vector3(drawPos.x - 0.30f, yOver + 0.05f, drawPos.z + 0.30f), 0.26f, 0f, new Color(1f, 1f, 1f, 0.90f));
                }
            }
            if ((PokemonDefOf.PKC_CritFocus != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_CritFocus) != null)
                || (PokemonDefOf.PKC_EndureStance != null && hs.GetFirstHediffOfDef(PokemonDefOf.PKC_EndureStance) != null))
            {
                Material cfMat = Thing_PokemonVfx.GetExtraMaterial("StatusCritFocus");
                if (cfMat != null)
                {
                    float p = 0.65f + 0.30f * Mathf.Sin(time * 6.0f);
                    DrawStatusIconMesh(cfMat, new Vector3(drawPos.x, yOver + 0.06f, drawPos.z + 0.26f), 0.38f, (time * 48f) % 360f, new Color(1.0f, 0.72f, 0.35f, p));
                }
            }
        }
    }
}
