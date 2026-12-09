using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class Thing_PokemonEgg : ThingWithComps
    {
        public string speciesDefName = "PKC_Pikachu";
        public int inheritedIv = 18;
        public int inheritedIvHp = -1;
        public int inheritedIvAtk = -1;
        public int inheritedIvDef = -1;
        public int inheritedIvSpA = -1;
        public int inheritedIvSpD = -1;
        public int inheritedIvSpe = -1;
        public int inheritedAbilitySlot = -1;
        public string inheritedNature = "";
        public bool boostedShinyChance = false;
        public List<string> inheritedEggMoves = new List<string>();
        public List<string> inheritedRimTraits = new List<string>();
        private int hatchProgress = 0;
        private const int TotalHatchTicks = 15000;

        public string TargetLabel
        {
            get
            {
                PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(this.speciesDefName, false);
                return pk != null ? pk.label : this.speciesDefName;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<string>(ref this.speciesDefName, "pkcEggSpecies", "PKC_Pikachu", false);
            Scribe_Values.Look<int>(ref this.inheritedIv, "pkcEggIv", 18, false);
            Scribe_Values.Look<int>(ref this.inheritedIvHp, "pkcEggIvHp", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedIvAtk, "pkcEggIvAtk", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedIvDef, "pkcEggIvDef", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedIvSpA, "pkcEggIvSpA", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedIvSpD, "pkcEggIvSpD", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedIvSpe, "pkcEggIvSpe", -1, false);
            Scribe_Values.Look<int>(ref this.inheritedAbilitySlot, "pkcEggAbilitySlot", -1, false);
            Scribe_Values.Look<string>(ref this.inheritedNature, "pkcEggNature", "", false);
            Scribe_Values.Look<bool>(ref this.boostedShinyChance, "pkcEggBoostShiny", false, false);
            Scribe_Collections.Look<string>(ref this.inheritedEggMoves, "pkcEggInheritedMoves", LookMode.Value);
            if (this.inheritedEggMoves == null) this.inheritedEggMoves = new List<string>();
            Scribe_Collections.Look<string>(ref this.inheritedRimTraits, "pkcEggRimTraits", LookMode.Value);
            if (this.inheritedRimTraits == null) this.inheritedRimTraits = new List<string>();
            Scribe_Values.Look<int>(ref this.hatchProgress, "pkcEggProgress", 0, false);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Vector3 loc = drawLoc;
            if (this.Spawned && this.hatchProgress >= (TotalHatchTicks * 4) / 5)
            {
                float t = Time.realtimeSinceStartup * 7.5f + (this.thingIDNumber % 19) * 0.5f;
                float cycle = t % (Mathf.PI * 2f);
                if (cycle < 1.6f)
                {
                    loc.x += Mathf.Sin(cycle * 8f) * 0.05f;
                    loc.z += Mathf.Abs(Mathf.Sin(cycle * 4f)) * 0.03f;
                }
            }
            base.DrawAt(loc, flip);
        }

        protected override void Tick()
        {
            base.Tick();
            if (!this.IsHashIntervalTick(250) || !this.Spawned || this.Map == null)
            {
                return;
            }
            int step = this.HasWarmBoostNear() ? 550 : 250;
            this.hatchProgress += step;
            if (this.hatchProgress >= TotalHatchTicks)
            {
                this.HatchNow();
            }
        }

        private bool HasWarmBoostNear()
        {
            Map map = this.Map;
            if (map == null) return false;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(this.Position, 6.0f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn p = tl[i] as Pawn;
                    if (p != null && !p.Dead && p.Faction == Faction.OfPlayer)
                    {
                        CompPokemon cp = p.TryGetComp<CompPokemon>();
                        if (cp != null)
                        {
                            string pAb = cp.GetEffectiveAbilityName(p);
                            if (pAb == "火焰之躯" || pAb == "熔岩铠甲" || pAb == "蒸汽机" || cp.HasType("火")) return true;
                        }
                    }
                    if (tl[i].def.defName == "PKC_CampBrazier" || tl[i].def.defName == "PKC_Greenhouse" || tl[i].def.defName == "PKC_CampHearth")
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void AccelerateHatch(int ticks)
        {
            if (this.Destroyed || !this.Spawned) return;
            if (ticks <= 0) return;
            this.hatchProgress = Math.Min(TotalHatchTicks, this.hatchProgress + ticks);
            if (this.hatchProgress >= TotalHatchTicks)
            {
                this.HatchNow();
            }
        }
        private void HatchNow()
        {
            Map map = this.Map;
            IntVec3 pos = this.Position;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed(this.speciesDefName, false);
            if (kind == null)
            {
                Log.Error("[RimPoke] Pokemon egg has invalid speciesDefName '" + (this.speciesDefName ?? "null") + "'; egg destroyed instead of silently hatching Pikachu.");
                this.Destroy(DestroyMode.Vanish);
                return;
            }
            if (map == null)
            {
                this.Destroy(DestroyMode.Vanish);
                return;
            }

            PawnGenerationRequest req = new PawnGenerationRequest(
                kind, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1,
                true, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn child = PawnGenerator.GeneratePawn(req);
            if (child != null)
            {
                GenSpawn.Spawn(child, pos, map, WipeMode.Vanish);
                CompPokemon cp = child.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    cp.level = 1;
                    cp.xp = 0;
                    cp.ivPotential = Mathf.Clamp(this.inheritedIv, 0, 31);
                    if (this.inheritedIvHp >= 0)
                    {
                        cp.ivHp = this.inheritedIvHp;
                        cp.ivAtk = this.inheritedIvAtk;
                        cp.ivDef = this.inheritedIvDef;
                        cp.ivSpA = this.inheritedIvSpA;
                        cp.ivSpD = this.inheritedIvSpD;
                        cp.ivSpe = this.inheritedIvSpe;
                        cp.RecalcIvAverage();
                    }
                    else
                    {
                        cp.EnsureSixIvsInitialized(true);
                    }
                    if (this.inheritedAbilitySlot >= 0)
                    {
                        cp.AssignOfficialAbility(false, this.inheritedAbilitySlot);
                    }
                    if (!string.IsNullOrEmpty(this.inheritedNature))
                    {
                        cp.natureName = this.inheritedNature;
                    }
                    if (this.inheritedRimTraits != null && this.inheritedRimTraits.Count > 0)
                    {
                        cp.rimTraits = new List<string>(this.inheritedRimTraits);
                        PokemonRimTraitHelper.SyncTraitHediffs(child, cp);
                    }
                    GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
                    float shinyRate = this.boostedShinyChance ? (1f / 10f) : (1f / 20f);
                    if (gc != null && gc.shinyCharmActive)
                    {
                        shinyRate = Math.Max(shinyRate, 1f / 8f);
                    }
                    if (Rand.Chance(shinyRate))
                    {
                        cp.isShiny = true;
                        if (PokemonDefOf.PKC_ShinyAura != null && child.health != null && child.health.hediffSet != null
                            && child.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ShinyAura) == null)
                        {
                            child.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ShinyAura, child, null), null, null, null);
                        }
                        if (child.Drawer != null && child.Drawer.renderer != null)
                        {
                            child.Drawer.renderer.SetAllGraphicsDirty();
                        }
                    }
                    cp.friendship = 120;
                    if (this.inheritedEggMoves != null && this.inheritedEggMoves.Count > 0)
                    {
                        for (int emi = 0; emi < this.inheritedEggMoves.Count; emi++)
                        {
                            string emDef = this.inheritedEggMoves[emi];
                            if (!string.IsNullOrEmpty(emDef) && !cp.inheritedEggMoves.Contains(emDef))
                            {
                                cp.inheritedEggMoves.Add(emDef);
                            }
                        }
                    }
                    if (child.abilities != null)
                    {
                        List<Ability> spawnedAbs = new List<Ability>(child.abilities.AllAbilitiesForReading);
                        for (int sai = 0; sai < spawnedAbs.Count; sai++)
                        {
                            if (spawnedAbs[sai] != null && spawnedAbs[sai].def != null)
                            {
                                child.abilities.RemoveAbility(spawnedAbs[sai].def);
                            }
                        }
                    }
                    cp.SyncLevelGrowthHediff(child);
                    cp.SyncLearnedAbilities(child, false);
                    if (gc != null)
                    {
                        gc.RegisterCaught(child.def.defName, cp.isShiny);
                    }
                    if (PokemonDefOf.PKC_Thought_EggHatched != null && map != null && map.mapPawns != null)
                    {
                        IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                        if (colonists != null)
                        {
                            for (int ci = 0; ci < colonists.Count; ci++)
                            {
                                Pawn col = colonists[ci];
                                if (col != null && !col.Dead && col.needs != null && col.needs.mood != null
                                    && col.needs.mood.thoughts != null && col.needs.mood.thoughts.memories != null)
                                {
                                    col.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_EggHatched, null, null);
                                }
                            }
                        }
                    }
                }
                Vector3 vp = pos.ToVector3Shifted();
                PokemonVfxHelper.SpawnEggHatchVisual(map, vp, cp != null && cp.isShiny);
                if (cp != null)
                {
                    cp.TriggerJoyAnim(0.75f);
                }
                PokemonAudio.PlayCry(child);
                FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                string eggMoveText = "";
                if (this.inheritedEggMoves != null && this.inheritedEggMoves.Count > 0)
                {
                    List<string> emLabels = new List<string>();
                    for (int emi = 0; emi < this.inheritedEggMoves.Count; emi++)
                    {
                        AbilityDef ead = DefDatabase<AbilityDef>.GetNamed(this.inheritedEggMoves[emi], false);
                        if (ead != null) emLabels.Add(ead.label);
                    }
                    if (emLabels.Count > 0)
                    {
                        eggMoveText = string.Format("，继承遗传蛋招式【{0}】", string.Join("、", emLabels.ToArray()));
                    }
                }
                PKC_UI.Message(
                    string.Format("蛋孵化了！可爱的 {0}{1} 破壳而出{2}！（潜力评级：{3}）",
                        (cp != null && cp.isShiny) ? "★闪光 " : "",
                        child.LabelShortCap,
                        eggMoveText,
                        PokemonNatureHelper.GetPotentialGrade(this.inheritedIv)),
                    child,
                    MessageTypeDefOf.PositiveEvent,
                    true
                );
            }
            this.Destroy(DestroyMode.Vanish);
        }

        public override string LabelNoCount
        {
            get { return string.Format("宝可梦蛋（{0}）", this.TargetLabel); }
        }

        public override string GetInspectString()
        {
            string s = base.GetInspectString();
            int pct = Mathf.Clamp(Mathf.RoundToInt((this.hatchProgress / (float)TotalHatchTicks) * 100f), 0, 100);
            string warm = this.HasWarmBoostNear() ? "（火焰之躯/火盆孵化加速中 ×2.2！）" : "";
            string eggMoveLine = "";
            if (this.inheritedEggMoves != null && this.inheritedEggMoves.Count > 0)
            {
                List<string> labels = new List<string>();
                for (int i = 0; i < this.inheritedEggMoves.Count; i++)
                {
                    AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(this.inheritedEggMoves[i], false);
                    if (ad != null) labels.Add(ad.label);
                }
                if (labels.Count > 0)
                {
                    eggMoveLine = "\n遗传蛋招式：" + string.Join("、", labels.ToArray());
                }
            }
            string ivDetail = this.inheritedIvHp >= 0
                ? string.Format(" | 六维IV:{0}/{1}/{2}/{3}/{4}/{5}",
                    this.inheritedIvHp, this.inheritedIvAtk, this.inheritedIvDef,
                    this.inheritedIvSpA, this.inheritedIvSpD, this.inheritedIvSpe)
                : "";
            string extra = string.Format("即将孵化：{0} | 遗传潜力：{1} ({2}/31){3}\n孵化进度：{4}% {5}{6}",
                this.TargetLabel, PokemonNatureHelper.GetPotentialGrade(this.inheritedIv), this.inheritedIv, ivDetail, pct, warm, eggMoveLine);
            return PKC_L10n.Display(string.IsNullOrEmpty(s) ? extra : s + "\n" + extra);
        }
    }
}
