using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    public class IncidentWorker_MassOutbreak : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }
            Map map = (Map)parms.target;
            if (map == null)
            {
                return false;
            }
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null)
            {
                return false;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return false;
            }

            List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(1, 2, false);
            if (pool.Count == 0)
            {
                pool = PokemonCatalogHelper.GetRegularPokemonKinds();
            }
            if (pool.Count == 0)
            {
                return false;
            }

            PawnKindDef chosen = pool[Rand.Range(0, pool.Count)];
            int count = Rand.RangeInclusive(5, 8);
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            float outbreakShinyRate = (gc != null && gc.shinyCharmActive) ? (1f / 5f) : (1f / 8f);

            Pawn first = null;
            int shinyCount = 0;

            for (int i = 0; i < count; i++)
            {
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 6, null);
                PawnGenerationRequest req = new PawnGenerationRequest(
                    chosen, null, PawnGenerationContext.NonPlayer, map.Tile,
                    false, false, false, false, false, 0f, false, true, false, true, false,
                    false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                    null, null, null, null, null, null, null, null, false, false, false, false,
                    null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                    false, false, false, -1, 0, false
                );
                Pawn p = PawnGenerator.GeneratePawn(req);
                if (p != null)
                {
                    GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        if (!cp.isShiny && Rand.Chance(outbreakShinyRate))
                        {
                            cp.isShiny = true;
                            if (PokemonDefOf.PKC_ShinyAura != null && p.health != null && p.health.hediffSet != null
                                && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_ShinyAura) == null)
                            {
                                p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_ShinyAura, p, null), null, null, null);
                            }
                            if (p.Drawer != null && p.Drawer.renderer != null)
                            {
                                p.Drawer.renderer.SetAllGraphicsDirty();
                            }
                        }
                        if (cp.isShiny)
                        {
                            shinyCount++;
                        }
                    }
                    if (first == null)
                    {
                        first = p;
                    }
                }
            }

            if (first == null)
            {
                return false;
            }

            string shinyTip = shinyCount > 0
                ? string.Format("\n\n★ 观测到其中出现了 {0} 只极其稀有的【闪光个体】！请赶快准备精灵球前去收服！", shinyCount)
                : "\n\n本次大量出现族群极易遇见高潜力与闪光个体（闪光率高达 1/8），不容错过！";

            base.SendStandardLetter(
                PKC_L10n.Display("野生宝可梦大量出现！"),
                PKC_L10n.Display(string.Format("领地监测到稀有的生态群聚现象：一大群野生【{0}】（共 {1} 只）正聚集在边缘林地！{2}",
                    chosen.LabelCap, count, shinyTip)),
                LetterDefOf.PositiveEvent,
                parms,
                first
            );
            return true;
        }
    }
}
