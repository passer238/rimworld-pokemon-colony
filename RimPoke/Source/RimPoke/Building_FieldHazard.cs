using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public class Building_FieldHazard : Building
    {
        public string hazardKind = "stealthrock";
        public int remainingTriggers = 3;
        public bool friendlyToPlayer = true;
        private int nextTriggerTick = 0;

        private static readonly Dictionary<string, Material> HazardMats =
            new Dictionary<string, Material>(StringComparer.Ordinal);

        private static Material GetHazardMaterial(string kind)
        {
            string key = string.IsNullOrEmpty(kind) ? "stealthrock" : kind;
            Material cached;
            if (HazardMats.TryGetValue(key, out cached))
            {
                return cached;
            }
            string texName = "FieldHazard_StealthRock";
            if (key == "spikes") texName = "FieldHazard_Spikes";
            else if (key == "toxicspikes") texName = "FieldHazard_ToxicSpikes";
            else if (key == "stickyweb") texName = "FieldHazard_StickyWeb";

            string fullPath = "Things/Building/RimPoke/" + texName;
            Material mat = null;
            if (ContentFinder<Texture2D>.Get(fullPath, false) != null)
            {
                mat = MaterialPool.MatFrom(fullPath, ShaderDatabase.Transparent, Color.white);
            }
            HazardMats[key] = mat;
            return mat;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Material mat = GetHazardMaterial(this.hazardKind);
            if (mat == null)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }
            float now = Time.realtimeSinceStartup + (this.thingIDNumber % 23) * 0.29f;
            float y = AltitudeLayer.FloorEmplacement.AltitudeFor() + 0.02f;
            Vector3 pos = new Vector3(drawLoc.x, y, drawLoc.z);
            float scale = 0.94f;
            Color col = Color.white;
            if (this.hazardKind == "stealthrock")
            {
                pos.z += 0.03f * Mathf.Sin(now * 3.2f);
                scale = 0.96f;
            }
            else if (this.hazardKind == "toxicspikes")
            {
                float p = 0.5f + 0.5f * Mathf.Sin(now * 3.8f);
                col = new Color(1.0f, 0.90f + 0.10f * p, 1.0f, 0.92f + 0.08f * p);
            }
            else if (this.hazardKind == "stickyweb")
            {
                scale = 0.98f + 0.025f * Mathf.Sin(now * 2.1f);
            }
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, col);
            Matrix4x4 trs = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(scale, 1f, scale));
            Graphics.DrawMesh(MeshPool.plane10, trs, mat, 0, null, 0, mpb);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<string>(ref this.hazardKind, "pkcHazardKind", "stealthrock", false);
            Scribe_Values.Look<int>(ref this.remainingTriggers, "pkcHazardLeft", 3, false);
            Scribe_Values.Look<bool>(ref this.friendlyToPlayer, "pkcHazardFriendlyPlayer", true, false);
            Scribe_Values.Look<int>(ref this.nextTriggerTick, "pkcHazardNextTick", 0, false);
        }

        public override string LabelNoCount
        {
            get
            {
                if (this.hazardKind == "spikes") return "战场陷阱·撒菱";
                if (this.hazardKind == "toxicspikes") return "战场陷阱·毒菱";
                if (this.hazardKind == "stickyweb") return "战场陷阱·黏黏网";
                return "战场陷阱·隐形岩";
            }
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string info = string.Format("{0}（剩余触发次数：{1}｜仅敌方生效）", this.LabelNoCount, this.remainingTriggers);
            return PKC_L10n.Display(string.IsNullOrEmpty(baseStr) ? info : baseStr + "\n" + info);
        }

        protected override void Tick()
        {
            base.Tick();
            if (!this.Spawned || this.Map == null)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (now % 25 != 0 || now < this.nextTriggerTick)
            {
                return;
            }

            Map map = this.Map;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(this.Position, 1.45f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn p = tl[i] as Pawn;
                    if (p == null || p.Dead || p.Downed || !p.Spawned) continue;
                    bool isValidTarget = this.friendlyToPlayer
                        ? p.HostileTo(Faction.OfPlayer)
                        : (p.Faction == Faction.OfPlayer);
                    if (!isValidTarget) continue;

                    if (this.ApplyHazardToPawn(p, map))
                    {
                        this.nextTriggerTick = now + 50;
                        this.remainingTriggers--;
                        if (this.remainingTriggers <= 0 && !this.Destroyed)
                        {
                            this.Destroy(DestroyMode.Vanish);
                        }
                        return;
                    }
                }
            }
        }

        private bool ApplyHazardToPawn(Pawn p, Map map)
        {
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp != null && (string.Equals(cp.heldItemDefName, "PKC_HeavyDutyBoots", StringComparison.Ordinal)
                || cp.GetEffectiveAbilityName(p) == "魔法防守"))
            {
                return false;
            }
            bool airBalloon = cp != null && cp.IsAirBalloonActive();
            bool isFlyingOrLevitate = airBalloon
                || PokemonTraitRuntime.HasStatus(p, PokemonDefOf.PKC_LevitateBuff)
                || (cp != null && (cp.HasType("飞行")
                    || PokemonTraitRuntime.IsFloatingTrait(cp.GetEffectiveAbilityName(p))
                    || string.Equals(cp.activeSpecialForm, "giratina_origin", StringComparison.Ordinal)));
            Vector3 vpos = p.Position.ToVector3Shifted();

            if (this.hazardKind == "toxicspikes")
            {
                if (isFlyingOrLevitate) return false;
                if (cp != null && cp.HasType("毒"))
                {
                    PKC_UI.ThrowText(vpos, map, "毒系吸收·毒菱清除!", new Color(0.75f, 0.55f, 0.95f), 2.1f);
                    this.remainingTriggers = 1;
                    return true;
                }
                if (cp != null && cp.HasType("钢"))
                {
                    return false;
                }
                if (PokemonDefOf.PKC_BadlyPoisoned != null && p.health != null && p.health.hediffSet != null)
                {
                    Hediff h = p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_BadlyPoisoned);
                    if (h == null)
                    {
                        h = HediffMaker.MakeHediff(PokemonDefOf.PKC_BadlyPoisoned, p, null);
                        p.health.AddHediff(h, null, null, null);
                    }
                    else
                    {
                        h.Severity = Mathf.Min(1.0f, h.Severity + 0.25f);
                    }
                }
                PKC_UI.ThrowText(vpos, map, "踩中·毒菱剧毒!", new Color(0.80f, 0.45f, 0.95f), 2.1f);
                FleckMaker.ThrowDustPuff(p.Position, map, 1.3f);
                PokemonVfxFrames.SpawnHazardTriggerVfx(map, vpos, this.hazardKind);
                return true;
            }

            if (this.hazardKind == "stickyweb")
            {
                if (isFlyingOrLevitate) return false;
                if (PokemonDefOf.PKC_EntryHazardDebuff != null)
                {
                    Projectile_PokemonMove.ApplyStatusByDefNameStatic(p, PokemonDefOf.PKC_EntryHazardDebuff.defName);
                }
                PKC_UI.ThrowText(vpos, map, "踩中·黏黏网减速!", new Color(0.82f, 0.95f, 0.55f), 2.1f);
                PokemonVfxFrames.SpawnHazardTriggerVfx(map, vpos, this.hazardKind);
                return true;
            }

            if (this.hazardKind == "spikes")
            {
                if (isFlyingOrLevitate) return false;
                DamageInfo dinfo = new DamageInfo(DamageDefOf.Cut, 13f, 0.25f, -1f, this, null, null, DamageInfo.SourceCategory.ThingOrUnknown, p, true, false, QualityCategory.Normal, false, false);
                p.TakeDamage(dinfo);
                PKC_UI.ThrowText(vpos, map, "踩中·尖刺撒菱!", new Color(0.88f, 0.78f, 0.58f), 2.0f);
                FleckMaker.ThrowDustPuff(p.Position, map, 1.2f);
                PokemonVfxFrames.SpawnHazardTriggerVfx(map, vpos, this.hazardKind);
                return true;
            }

            // stealthrock 默认：对飞行/火/冰/虫属性格外致命
            float eff = 1.0f;
            if (cp != null)
            {
                string t1, t2;
                cp.GetDefenseTypes(p, out t1, out t2);
                eff = PokemonTypeChart.GetEffectiveness("岩石", t1, t2);
            }
            float dmg = Mathf.Clamp(14f * eff, 7f, 34f);
            DamageInfo rinfo = new DamageInfo(DamageDefOf.Cut, dmg, 0.35f, -1f, this, null, null, DamageInfo.SourceCategory.ThingOrUnknown, p, true, false, QualityCategory.Normal, false, false);
            p.TakeDamage(rinfo);
            PKC_UI.ThrowText(vpos, map, eff >= 1.9f ? "隐形岩·重创效果绝佳!" : "踩中·隐形尖岩!", new Color(0.86f, 0.72f, 0.50f), 2.1f);
            FleckMaker.ThrowDustPuff(p.Position, map, 1.4f);
            PokemonVfxFrames.SpawnHazardTriggerVfx(map, vpos, this.hazardKind);
            return true;
        }
    }
}
