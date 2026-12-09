using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class Thing_FilledPokeBall : ThingWithComps, IThingHolder
    {
        public ThingOwner<Pawn> innerContainer;

        public Thing_FilledPokeBall()
        {
            this.innerContainer = new ThingOwner<Pawn>(this, true, LookMode.Deep);
        }

        public Pawn ContainedPawn
        {
            get
            {
                return this.innerContainer != null && this.innerContainer.Count > 0
                    ? this.innerContainer[0]
                    : null;
            }
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, this.GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return this.innerContainer;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look<ThingOwner<Pawn>>(ref this.innerContainer, "pkcInnerBallPawn", new object[] { this });
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.innerContainer == null)
            {
                this.innerContainer = new ThingOwner<Pawn>(this, true, LookMode.Deep);
            }
        }

        public static Thing_FilledPokeBall CreateFromPawn(Pawn pawn, Map map, IntVec3 spawnPos)
        {
            if (pawn == null || pawn.Dead || map == null || PokemonDefOf.PKC_FilledPokeBall == null)
            {
                return null;
            }
            if (pawn.Spawned)
            {
                pawn.DeSpawn(DestroyMode.Vanish);
            }
            Thing_FilledPokeBall ball = (Thing_FilledPokeBall)ThingMaker.MakeThing(PokemonDefOf.PKC_FilledPokeBall, null);
            if (!ball.innerContainer.TryAdd(pawn, true))
            {
                GenSpawn.Spawn(pawn, spawnPos, map, WipeMode.Vanish);
                ball.Destroy(DestroyMode.Vanish);
                return null;
            }
            CompPokemon recComp = pawn.TryGetComp<CompPokemon>();
            string ballDefName = recComp != null ? recComp.caughtBallDefName : "";
            GenPlace.TryPlaceThing(ball, spawnPos, map, ThingPlaceMode.Near, null, null, default(Rot4));
            Vector3 vpos = spawnPos.ToVector3Shifted();
            PokemonVfxHelper.SpawnBallRecallVisual(map, vpos, ballDefName);
            return ball;
        }

        public bool ReleasePawn(Map map, IntVec3 targetCell)
        {
            if (map == null || this.ContainedPawn == null)
            {
                return false;
            }
            Pawn pawn = this.ContainedPawn;
            this.innerContainer.Remove(pawn);
            IntVec3 spot = targetCell.InBounds(map) && targetCell.Walkable(map)
                ? targetCell
                : CellFinder.RandomClosewalkCellNear(this.PositionHeld, map, 3, null);
            GenSpawn.Spawn(pawn, spot, map, WipeMode.Vanish);
            CompPokemon relComp = pawn.TryGetComp<CompPokemon>();
            if (relComp != null && relComp.Props != null && relComp.Props.speciesKey == "palafin")
            {
                relComp.palafinHeroReady = true;
                if (relComp.activeSpecialForm != "palafin_hero")
                {
                    PokemonSpecialFormHelper.ApplyFormChange(pawn, relComp, "palafin_hero");
                }
            }
            Vector3 vpos = spot.ToVector3Shifted();
            string relBallDef = relComp != null ? relComp.caughtBallDefName : "";
            PokemonVfxHelper.SpawnBallReleaseVisual(map, vpos, relComp != null && relComp.isShiny, relBallDef);
            if (relComp != null)
            {
                relComp.TriggerJoyAnim(0.60f);
            }
            PokemonAudio.PlayCry(pawn);
            if (!this.Destroyed)
            {
                this.Destroy(DestroyMode.Vanish);
            }
            return true;
        }

        public bool HealContainedPawn()
        {
            Pawn p = this.ContainedPawn;
            if (p == null || p.Dead)
            {
                return false;
            }
            CompPokemon.FullRestorePawn(p);
            return true;
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (this.innerContainer != null && this.innerContainer.Count > 0 && this.MapHeld != null)
            {
                Map m = this.MapHeld;
                IntVec3 pos = this.PositionHeld;
                List<Pawn> dump = new List<Pawn>();
                for (int i = 0; i < this.innerContainer.Count; i++)
                {
                    dump.Add(this.innerContainer[i]);
                }
                for (int i = 0; i < dump.Count; i++)
                {
                    this.innerContainer.Remove(dump[i]);
                    GenSpawn.Spawn(dump[i], pos, m, WipeMode.Vanish);
                }
            }
            base.Destroy(mode);
        }

        public override string LabelNoCount
        {
            get
            {
                Pawn p = this.ContainedPawn;
                if (p == null)
                {
                    return base.LabelNoCount;
                }
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                string shiny = (cp != null && cp.isShiny) ? "★" : "";
                int lv = cp != null ? cp.EffectiveLevel : 1;
                return string.Format("精灵球（{0}{1} Lv.{2}）", shiny, p.LabelShortCap, lv);
            }
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            Pawn p = this.ContainedPawn;
            if (p == null)
            {
                return baseStr;
            }
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            string info = cp != null
                ? string.Format("收录伙伴：{0}{1} | Lv.{2} | 性格：{3} | 特性：{4} | 亲密：{5}",
                    cp.isShiny ? "★闪光 " : "",
                    p.LabelShortCap,
                    cp.EffectiveLevel,
                    PokemonNatureHelper.GetNatureTag(cp.natureName),
                    cp.abilityName,
                    cp.friendship)
                : p.LabelShortCap;
            return PKC_L10n.Display(string.IsNullOrEmpty(baseStr) ? info : baseStr + "\n" + info);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }
            if (this.Spawned && this.Map != null && this.ContainedPawn != null)
            {
                Command_Action cmd = new Command_Action();
                cmd.defaultLabel = PKC_L10n.Display("放出：" + this.ContainedPawn.LabelShortCap);
                cmd.defaultDesc = PKC_L10n.Display("打开精灵球并在指定地点释放内部的宝可梦伙伴出战或协助营地。");
                cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ReleaseIcon", false);
                cmd.action = delegate
                {
                    TargetingParameters tp = new TargetingParameters();
                    tp.canTargetLocations = true;
                    tp.canTargetSelf = false;
                    tp.validator = delegate(TargetInfo targ)
                    {
                        return this.Map != null && targ.Cell.InBounds(this.Map) && targ.Cell.Walkable(this.Map);
                    };
                    Find.Targeter.BeginTargeting(tp, delegate(LocalTargetInfo chosen)
                    {
                        this.ReleasePawn(this.Map, chosen.Cell);
                    }, null, null, null, false);
                };
                yield return cmd;
            }
        }
    }
}
