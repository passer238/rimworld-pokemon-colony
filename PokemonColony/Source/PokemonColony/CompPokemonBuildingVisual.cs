using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public class CompProperties_PokemonBuildingVisual : CompProperties
    {
        public string visualKind = "pc";

        public CompProperties_PokemonBuildingVisual()
        {
            this.compClass = typeof(CompPokemonBuildingVisual);
        }
    }

    // 建筑工作状态与动态指示灯叠加层：纯运行时绘制，零 Scribe 存档开销。
    [StaticConstructorOnStartup]
    public class CompPokemonBuildingVisual : ThingComp
    {
        private static Material matLed;
        private static Material matScreenGlow;
        private static Material matHealOrb;
        private static Material matEnergyCoil;
        private static Material matWaterWheel;
        private static Material matRadarWave;
        private static Material matSparkArc;
        private static bool matsLoaded = false;

        public CompProperties_PokemonBuildingVisual Props
        {
            get { return (CompProperties_PokemonBuildingVisual)this.props; }
        }

        private static void EnsureMaterials()
        {
            if (matsLoaded) return;
            matsLoaded = true;
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingLed", false) != null)
                matLed = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingLed", ShaderDatabase.MoteGlow, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingScreenGlow", false) != null)
                matScreenGlow = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingScreenGlow", ShaderDatabase.MoteGlow, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingHealOrb", false) != null)
                matHealOrb = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingHealOrb", ShaderDatabase.MoteGlow, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingEnergyCoil", false) != null)
                matEnergyCoil = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingEnergyCoil", ShaderDatabase.MoteGlow, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingWaterWheel", false) != null)
                matWaterWheel = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingWaterWheel", ShaderDatabase.Transparent, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingRadarWave", false) != null)
                matRadarWave = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingRadarWave", ShaderDatabase.MoteGlow, Color.white);
            if (ContentFinder<Texture2D>.Get("Things/Mote/PokemonColony/Vfx_BuildingSparkArc", false) != null)
                matSparkArc = MaterialPool.MatFrom("Things/Mote/PokemonColony/Vfx_BuildingSparkArc", ShaderDatabase.MoteGlow, Color.white);
        }

        private static void DrawOverlay(Vector3 basePos, Rot4 rot, float localX, float localZ, float scaleX, float scaleZ, Material mat, Color color, float rotDeg)
        {
            if (mat == null || color.a <= 0.01f) return;
            Vector3 offset = new Vector3(localX, 0f, localZ).RotatedBy(rot);
            float y = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.04f;
            Vector3 drawPos = new Vector3(basePos.x + offset.x, y, basePos.z + offset.z);
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, color);
            Quaternion q = rot.AsQuat * Quaternion.AngleAxis(rotDeg, Vector3.up);
            Matrix4x4 trs = Matrix4x4.TRS(drawPos, q, new Vector3(scaleX, 1f, scaleZ));
            Graphics.DrawMesh(MeshPool.plane10, trs, mat, 0, null, 0, mpb);
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null) return;
            EnsureMaterials();

            CompPowerTrader power = this.parent.TryGetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
            {
                return;
            }
            CompRefuelable refuel = this.parent.TryGetComp<CompRefuelable>();
            if (refuel != null && !refuel.HasFuel)
            {
                return;
            }

            float now = Time.realtimeSinceStartup;
            float phase = (this.parent.thingIDNumber % 37) * 0.37f;
            Vector3 pos = this.parent.DrawPos;
            Rot4 rot = this.parent.Rotation;
            string kind = this.Props != null ? (this.Props.visualKind ?? "") : "";

            if (kind == "healing")
            {
                CompHealingMachine healComp = this.parent.TryGetComp<CompHealingMachine>();
                float elapsed = healComp != null ? (now - healComp.LastHealRealtime) : 99f;
                bool activeWave = elapsed >= 0f && elapsed < 2.2f;
                bool cooling = healComp != null && healComp.IsCoolingDown;
                float speed = activeWave ? 12.0f : 2.6f;

                for (int r = 0; r < 2; r++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        float lx = (c - 1) * 0.27f;
                        float lz = (r == 0 ? 0.07f : -0.09f);
                        float pulse = 0.5f + 0.5f * Mathf.Sin(now * speed + c * 0.9f + r * 1.4f);
                        float alpha = activeWave ? (0.45f + 0.55f * pulse) : (cooling ? (0.14f + 0.16f * pulse) : (0.28f + 0.25f * pulse));
                        Color orbCol = activeWave
                            ? new Color(1.0f, 0.72f, 0.88f, alpha)
                            : new Color(0.95f, 0.55f, 0.75f, alpha);
                        DrawOverlay(pos, rot, lx, lz, 0.22f, 0.22f, matHealOrb, orbCol, 0f);
                    }
                }
                Color statusCol = cooling
                    ? new Color(1.0f, 0.78f, 0.28f, 0.75f + 0.2f * Mathf.Sin(now * 4f))
                    : new Color(0.32f, 1.0f, 0.55f, 0.78f + 0.18f * Mathf.Sin(now * 3f));
                DrawOverlay(pos, rot, -0.35f, -0.36f, 0.18f, 0.18f, matLed, statusCol, 0f);
                return;
            }

            if (kind == "incubator")
            {
                CompPokemonIncubator inc = this.parent.TryGetComp<CompPokemonIncubator>();
                bool hasEggs = inc != null && inc.hasNearbyEggs;
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * (hasEggs ? 4.2f : 1.8f) + phase);
                Color coilCol = hasEggs
                    ? new Color(1.0f, 0.80f, 0.35f, 0.35f + 0.42f * pulse)
                    : new Color(0.55f, 0.85f, 1.0f, 0.20f + 0.18f * pulse);
                DrawOverlay(pos, rot, 0f, -0.10f, 0.95f + 0.12f * pulse, 0.95f + 0.12f * pulse, matEnergyCoil, coilCol, now * (hasEggs ? 28f : 10f));
                Color ledCol = hasEggs ? new Color(1.0f, 0.85f, 0.25f, 0.88f) : new Color(0.35f, 0.95f, 0.55f, 0.72f);
                DrawOverlay(pos, rot, -0.18f, 0.44f, 0.18f, 0.18f, matLed, ledCol, 0f);
                return;
            }

            if (kind == "pc")
            {
                float scan = 0.5f + 0.5f * Mathf.Sin(now * 2.8f + phase);
                DrawOverlay(pos, rot, 0f, 0.08f, 0.62f, 0.48f, matScreenGlow, new Color(0.35f, 0.82f, 1.0f, 0.26f + 0.18f * scan), 0f);
                DrawOverlay(pos, rot, 0.25f, -0.36f, 0.16f, 0.16f, matLed, new Color(0.28f, 1.0f, 0.52f, 0.65f + 0.3f * scan), 0f);
                return;
            }

            if (kind == "weather")
            {
                float sweep = now * 75f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 3.2f + phase);
                DrawOverlay(pos, rot, 0f, 0.04f, 0.75f, 0.45f, matScreenGlow, new Color(0.45f, 0.92f, 1.0f, 0.24f + 0.14f * pulse), 0f);
                DrawOverlay(pos, rot, 0.42f, 0.12f, 0.52f, 0.52f, matEnergyCoil, new Color(0.42f, 0.90f, 1.0f, 0.30f + 0.28f * pulse), sweep);
                DrawOverlay(pos, rot, -0.45f, -0.28f, 0.16f, 0.16f, matLed, new Color(0.32f, 0.95f, 1.0f, 0.85f), 0f);
                return;
            }

            if (kind == "generator")
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 5.2f + phase);
                DrawOverlay(pos, rot, 0f, 0.05f, 1.05f, 1.05f, matEnergyCoil, new Color(1.0f, 0.88f, 0.32f, 0.32f + 0.32f * pulse), now * 55f);
                DrawOverlay(pos, rot, 0.32f, -0.35f, 0.20f, 0.20f, matLed, new Color(1.0f, 0.92f, 0.38f, 0.85f), 0f);
                return;
            }

            if (kind == "battery")
            {
                CompPowerBattery bat = this.parent.TryGetComp<CompPowerBattery>();
                float pct = (bat != null && bat.Props.storedEnergyMax > 1f) ? Mathf.Clamp01(bat.StoredEnergy / bat.Props.storedEnergyMax) : 0.6f;
                Color ledCol = pct >= 0.65f
                    ? new Color(0.32f, 1.0f, 0.52f, 0.85f)
                    : (pct >= 0.25f ? new Color(1.0f, 0.85f, 0.28f, 0.85f) : new Color(1.0f, 0.35f, 0.32f, 0.55f + 0.4f * Mathf.Abs(Mathf.Sin(now * 5f))));
                DrawOverlay(pos, rot, 0f, 0.18f, 0.24f, 0.24f, matLed, ledCol, 0f);
                if (pct > 0.1f)
                {
                    DrawOverlay(pos, rot, 0f, 0f, 0.68f, 0.68f, matEnergyCoil, new Color(ledCol.r, ledCol.g, ledCol.b, 0.18f + 0.22f * pct), now * 22f);
                }
                return;
            }

            if (kind == "greenhouse")
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 1.4f + phase);
                DrawOverlay(pos, rot, 0f, 0.05f, 1.85f, 1.85f, matScreenGlow, new Color(0.62f, 1.0f, 0.68f, 0.10f + 0.08f * pulse), 0f);
                DrawOverlay(pos, rot, -0.6f, -0.7f, 0.20f, 0.20f, matLed, new Color(0.45f, 1.0f, 0.58f, 0.72f), 0f);
                return;
            }

            if (kind == "cooler")
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 3.0f + phase);
                DrawOverlay(pos, rot, 0f, 0f, 0.72f, 0.72f, matEnergyCoil, new Color(0.52f, 0.90f, 1.0f, 0.22f + 0.22f * pulse), -now * 35f);
                DrawOverlay(pos, rot, 0.22f, -0.28f, 0.16f, 0.16f, matLed, new Color(0.45f, 0.92f, 1.0f, 0.82f), 0f);
                return;
            }

            if (kind == "medbed")
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 2.5f + phase);
                DrawOverlay(pos, rot, 0.25f, 0.55f, 0.22f, 0.22f, matLed, new Color(0.32f, 1.0f, 0.62f, 0.55f + 0.35f * pulse), 0f);
                DrawOverlay(pos, rot, -0.22f, 0.55f, 0.30f, 0.22f, matScreenGlow, new Color(0.45f, 0.95f, 0.85f, 0.28f + 0.16f * pulse), 0f);
                return;
            }

            if (kind == "sawmill" || kind == "fossil" || kind == "raidden" || kind == "altar" || kind == "daycare")
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 2.4f + phase);
                if (kind == "raidden")
                {
                    DrawOverlay(pos, rot, 0f, 0f, 1.35f + 0.15f * pulse, 1.35f + 0.15f * pulse, matEnergyCoil, new Color(0.86f, 0.38f, 0.95f, 0.28f + 0.30f * pulse), now * 24f);
                }
                else if (kind == "altar")
                {
                    DrawOverlay(pos, rot, 0f, 0.05f, 1.28f, 1.28f, matEnergyCoil, new Color(0.55f, 0.85f, 1.0f, 0.25f + 0.26f * pulse), -now * 20f);
                }
                else if (kind == "fossil")
                {
                    DrawOverlay(pos, rot, 0f, 0.05f, 0.95f, 0.95f, matEnergyCoil, new Color(0.95f, 0.72f, 0.32f, 0.24f + 0.24f * pulse), now * 30f);
                    DrawOverlay(pos, rot, -0.35f, -0.45f, 0.18f, 0.18f, matLed, new Color(0.42f, 1.0f, 0.65f, 0.80f), 0f);
                }
                else if (kind == "sawmill")
                {
                    DrawOverlay(pos, rot, 0.48f, -0.25f, 0.18f, 0.18f, matLed, new Color(0.95f, 0.78f, 0.25f, 0.65f + 0.25f * pulse), 0f);
                }
                else
                {
                    DrawOverlay(pos, rot, 0f, 0.25f, 0.22f, 0.22f, matLed, new Color(1.0f, 0.85f, 0.45f, 0.45f + 0.28f * pulse), 0f);
                }
                return;
            }

            float slowPulse = 0.5f + 0.5f * Mathf.Sin(now * 2.2f + phase);
            float fastPulse = 0.5f + 0.5f * Mathf.Sin(now * 5.8f + phase);

            if (kind == "gym")
            {
                DrawOverlay(pos, rot, 0f, 0.15f, 1.55f + 0.15f * slowPulse, 1.55f + 0.15f * slowPulse, matEnergyCoil, new Color(1.00f, 0.84f, 0.36f, 0.24f + 0.24f * slowPulse), now * 18f);
                DrawOverlay(pos, rot, -1.02f, -0.92f, 0.24f, 0.24f, matLed, new Color(1.00f, 0.88f, 0.35f, 0.65f + 0.30f * slowPulse), 0f);
                DrawOverlay(pos, rot, 1.02f, -0.92f, 0.24f, 0.24f, matLed, new Color(1.00f, 0.88f, 0.35f, 0.65f + 0.30f * slowPulse), 0f);
                return;
            }
            if (kind == "lure")
            {
                float waveT = (now * 0.7f + phase) % 1.0f;
                float waveS = 0.45f + waveT * 0.95f;
                float waveA = (1.0f - waveT) * 0.68f;
                DrawOverlay(pos, rot, 0f, 0.18f, waveS, waveS, matRadarWave, new Color(0.55f, 0.95f, 0.65f, waveA), now * 35f);
                DrawOverlay(pos, rot, 0f, 0.36f, 0.20f, 0.20f, matLed, new Color(0.45f, 1.00f, 0.58f, 0.72f + 0.25f * fastPulse), 0f);
                return;
            }
            if (kind == "training")
            {
                DrawOverlay(pos, rot, 0f, 0.05f, 0.78f + 0.08f * fastPulse, 0.78f + 0.08f * fastPulse, matEnergyCoil, new Color(1.00f, 0.58f, 0.28f, 0.26f + 0.24f * fastPulse), now * 45f);
                if (fastPulse > 0.72f)
                {
                    DrawOverlay(pos, rot, 0.12f, 0.18f, 0.46f, 0.46f, matSparkArc, new Color(1.00f, 0.88f, 0.48f, (fastPulse - 0.72f) * 3.0f), now * 90f);
                }
                return;
            }
            if (kind == "ballbench")
            {
                DrawOverlay(pos, rot, 0f, 0.05f, 0.72f, 0.42f, matScreenGlow, new Color(0.95f, 0.38f, 0.38f, 0.22f + 0.18f * slowPulse), 0f);
                float ledA = 0.45f + 0.50f * Mathf.Abs(Mathf.Sin(now * 4.5f + phase));
                float ledB = 0.45f + 0.50f * Mathf.Abs(Mathf.Cos(now * 4.5f + phase));
                DrawOverlay(pos, rot, -0.58f, -0.32f, 0.16f, 0.16f, matLed, new Color(1.00f, 0.40f, 0.36f, ledA), 0f);
                DrawOverlay(pos, rot, 0.58f, -0.32f, 0.16f, 0.16f, matLed, new Color(0.42f, 0.96f, 0.56f, ledB), 0f);
                return;
            }
            if (kind == "rotomrack")
            {
                DrawOverlay(pos, rot, -0.36f, 0.08f, 0.55f, 0.42f, matScreenGlow, new Color(0.45f, 0.90f, 1.00f, 0.24f + 0.18f * fastPulse), 0f);
                if (fastPulse > 0.45f)
                {
                    DrawOverlay(pos, rot, 0.26f, 0.15f, 0.65f, 0.65f, matSparkArc, new Color(1.00f, 0.62f, 0.28f, (fastPulse - 0.45f) * 1.6f), Mathf.Sin(now * 17f) * 40f);
                }
                DrawOverlay(pos, rot, 0.56f, -0.34f, 0.16f, 0.16f, matLed, new Color(1.00f, 0.72f, 0.28f, 0.85f), 0f);
                return;
            }
            if (kind == "expedition")
            {
                DrawOverlay(pos, rot, -0.22f, 0.12f, 0.95f, 0.60f, matScreenGlow, new Color(0.42f, 0.88f, 1.00f, 0.20f + 0.16f * slowPulse), 0f);
                DrawOverlay(pos, rot, 0.52f, 0.16f, 0.46f, 0.46f, matRadarWave, new Color(0.48f, 0.94f, 1.00f, 0.35f + 0.25f * slowPulse), -now * 28f);
                DrawOverlay(pos, rot, -0.68f, -0.34f, 0.16f, 0.16f, matLed, new Color(0.35f, 1.00f, 0.58f, 0.82f), 0f);
                return;
            }
            if (kind == "waterwheel")
            {
                DrawOverlay(pos, rot, 0f, 0.02f, 1.48f, 1.48f, matWaterWheel, new Color(1.0f, 1.0f, 1.0f, 0.88f), -now * 52f);
                DrawOverlay(pos, rot, 0f, 0.02f, 1.78f + 0.08f * slowPulse, 1.78f + 0.08f * slowPulse, matRadarWave, new Color(0.45f, 0.88f, 1.00f, 0.22f + 0.14f * slowPulse), now * 16f);
                return;
            }
            if (kind == "waterpost")
            {
                DrawOverlay(pos, rot, 0f, 0.04f, 0.82f, 0.82f, matWaterWheel, new Color(0.88f, 0.98f, 1.0f, 0.78f), now * 42f);
                DrawOverlay(pos, rot, 0f, 0.04f, 1.08f + 0.10f * slowPulse, 1.08f + 0.10f * slowPulse, matRadarWave, new Color(0.42f, 0.90f, 1.00f, 0.26f + 0.16f * slowPulse), -now * 20f);
                return;
            }
            if (kind == "workbench")
            {
                DrawOverlay(pos, rot, -0.45f, 0.18f, 0.62f, 0.52f, matScreenGlow, new Color(1.00f, 0.82f, 0.45f, 0.20f + 0.12f * slowPulse), 0f);
                DrawOverlay(pos, rot, 0.58f, -0.28f, 0.16f, 0.16f, matLed, new Color(0.42f, 0.96f, 0.55f, 0.75f), 0f);
                return;
            }
            if (kind == "herbalist")
            {
                DrawOverlay(pos, rot, 0.36f, 0.10f, 0.52f + 0.08f * slowPulse, 0.52f + 0.08f * slowPulse, matHealOrb, new Color(0.45f, 0.96f, 0.58f, 0.30f + 0.24f * slowPulse), 0f);
                DrawOverlay(pos, rot, -0.45f, 0.08f, 0.56f, 0.42f, matScreenGlow, new Color(0.72f, 1.00f, 0.55f, 0.18f + 0.12f * slowPulse), 0f);
                return;
            }
            if (kind == "berrypress")
            {
                DrawOverlay(pos, rot, 0f, 0.06f, 0.65f, 0.65f, matEnergyCoil, new Color(1.00f, 0.68f, 0.38f, 0.24f + 0.20f * fastPulse), now * 38f);
                DrawOverlay(pos, rot, 0f, -0.10f, 0.34f, 0.34f, matHealOrb, new Color(1.00f, 0.52f, 0.68f, 0.38f + 0.28f * slowPulse), 0f);
                return;
            }
            if (kind == "thunderpost")
            {
                if (fastPulse > 0.28f)
                {
                    DrawOverlay(pos, rot, 0f, 0.26f, 0.72f, 0.72f, matSparkArc, new Color(1.00f, 0.92f, 0.35f, (fastPulse - 0.28f) * 1.25f), now * 110f);
                }
                DrawOverlay(pos, rot, 0f, 0.32f, 0.22f, 0.22f, matLed, new Color(1.00f, 0.92f, 0.32f, 0.75f + 0.25f * fastPulse), 0f);
                return;
            }
            if (kind == "stealthrocks")
            {
                DrawOverlay(pos, rot, 0f, 0.02f, 0.85f + 0.08f * slowPulse, 0.85f + 0.08f * slowPulse, matEnergyCoil, new Color(0.92f, 0.66f, 0.35f, 0.22f + 0.20f * slowPulse), -now * 15f);
                DrawOverlay(pos, rot, 0f, 0.12f, 0.28f, 0.28f, matHealOrb, new Color(1.00f, 0.72f, 0.36f, 0.35f + 0.25f * slowPulse), 0f);
                return;
            }
            if (kind == "sporelantern")
            {
                DrawOverlay(pos, rot, 0f, 0.18f, 0.52f + 0.10f * slowPulse, 0.52f + 0.10f * slowPulse, matHealOrb, new Color(0.84f, 0.52f, 1.00f, 0.42f + 0.32f * slowPulse), 0f);
                DrawOverlay(pos, rot, 0f, 0.12f, 0.88f, 0.88f, matScreenGlow, new Color(0.78f, 0.48f, 0.98f, 0.18f + 0.14f * slowPulse), 0f);
                return;
            }
            if (kind == "tempbarrier")
            {
                DrawOverlay(pos, rot, 0f, 0.06f, 0.72f, 0.72f, matScreenGlow, new Color(0.55f, 0.90f, 1.00f, 0.20f + 0.16f * slowPulse), 0f);
                if (slowPulse > 0.55f)
                {
                    DrawOverlay(pos, rot, 0f, 0.10f, 0.55f, 0.55f, matSparkArc, new Color(0.75f, 0.96f, 1.00f, (slowPulse - 0.55f) * 1.8f), 32f);
                }
                return;
            }
            if (kind == "watchpost")
            {
                DrawOverlay(pos, rot, 0f, 0.24f, 1.05f, 1.05f, matRadarWave, new Color(1.00f, 0.86f, 0.45f, 0.32f + 0.22f * slowPulse), now * 65f);
                DrawOverlay(pos, rot, 0f, 0.38f, 0.18f, 0.18f, matLed, new Color(1.00f, 0.82f, 0.35f, 0.85f), 0f);
                return;
            }
            if (kind == "compost")
            {
                DrawOverlay(pos, rot, 0f, 0.06f, 1.15f, 0.65f, matScreenGlow, new Color(0.52f, 0.92f, 0.45f, 0.18f + 0.14f * slowPulse), 0f);
                DrawOverlay(pos, rot, -0.25f, 0.10f, 0.24f, 0.24f, matHealOrb, new Color(0.65f, 1.00f, 0.52f, 0.35f + 0.30f * slowPulse), 0f);
                return;
            }
            if (kind == "playground")
            {
                DrawOverlay(pos, rot, -0.35f, 0.16f, 0.32f, 0.32f, matHealOrb, new Color(1.00f, 0.86f, 0.52f, 0.25f + 0.22f * slowPulse), 0f);
                DrawOverlay(pos, rot, 0.35f, 0.16f, 0.32f, 0.32f, matHealOrb, new Color(1.00f, 0.72f, 0.82f, 0.25f + 0.22f * (1f - slowPulse)), 0f);
                return;
            }
            if (kind == "monument")
            {
                DrawOverlay(pos, rot, 0f, 0.12f, 1.55f + 0.10f * slowPulse, 1.55f + 0.10f * slowPulse, matEnergyCoil, new Color(1.00f, 0.92f, 0.58f, 0.26f + 0.24f * slowPulse), now * 16f);
                DrawOverlay(pos, rot, 0f, 0.25f, 1.10f, 1.10f, matScreenGlow, new Color(1.00f, 0.95f, 0.72f, 0.18f + 0.15f * slowPulse), 0f);
                return;
            }
            if (kind == "badgecabinet")
            {
                float glint = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * 2.8f + phase)), 4f);
                if (glint > 0.12f)
                {
                    DrawOverlay(pos, rot, (Mathf.Sin(now * 0.9f) > 0f ? 0.18f : -0.18f), 0.16f, 0.42f, 0.42f, matSparkArc, new Color(1.00f, 0.94f, 0.62f, glint * 0.75f), now * 45f);
                }
                return;
            }
            if (kind == "pikastatue")
            {
                DrawOverlay(pos, rot, 0f, 0.08f, 0.95f, 0.95f, matEnergyCoil, new Color(1.00f, 0.88f, 0.30f, 0.20f + 0.20f * slowPulse), now * 22f);
                DrawOverlay(pos, rot, -0.16f, 0.22f, 0.16f, 0.16f, matLed, new Color(1.00f, 0.35f, 0.28f, 0.45f + 0.35f * slowPulse), 0f);
                DrawOverlay(pos, rot, 0.16f, 0.22f, 0.16f, 0.16f, matLed, new Color(1.00f, 0.35f, 0.28f, 0.45f + 0.35f * slowPulse), 0f);
                return;
            }
            if (kind == "appraisal")
            {
                DrawOverlay(pos, rot, 0f, 0.10f, 0.68f, 0.45f, matScreenGlow, new Color(0.85f, 0.94f, 1.00f, 0.22f + 0.18f * slowPulse), 0f);
                if (slowPulse > 0.45f)
                {
                    DrawOverlay(pos, rot, 0.22f, 0.14f, 0.46f, 0.46f, matSparkArc, new Color(0.68f, 0.92f, 1.00f, (slowPulse - 0.45f) * 1.4f), -35f);
                }
            }
        }
    }
}
