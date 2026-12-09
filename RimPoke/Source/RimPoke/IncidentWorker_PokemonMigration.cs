using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    public class IncidentWorker_PokemonMigration : IncidentWorker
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

            List<PawnKindDef> allKinds = PokemonCatalogHelper.GetAllPokemonKinds();
            if (allKinds.Count == 0)
            {
                return false;
            }

            float mapTemp = map.mapTemperature.OutdoorTemp;
            List<PawnKindDef> suitable = new List<PawnKindDef>();
            for (int i = 0; i < allKinds.Count; i++)
            {
                PawnKindDef k = allKinds[i];
                float minT = k.race.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin, null);
                float maxT = k.race.GetStatValueAbstract(StatDefOf.ComfyTemperatureMax, null);
                if (mapTemp >= minT - 8f && mapTemp <= maxT + 8f)
                {
                    suitable.Add(k);
                }
            }
            if (suitable.Count == 0)
            {
                suitable = allKinds;
            }

            PawnKindDef chosen = suitable[Rand.Range(0, suitable.Count)];
            int count = Rand.RangeInclusive(2, 4);
            Pawn first = null;

            for (int i = 0; i < count; i++)
            {
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(entryCell, map, 5, null);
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

            base.SendStandardLetter(
                PKC_L10n.Display("野生宝可梦迁徙"),
                PKC_L10n.Display(string.Format("一群野生的 {0}（共 {1} 只）顺着海雾迁徙进入了你的领地！你可以使用精灵球收服它们作为营地伙伴。",
                    chosen.LabelCap, count)),
                LetterDefOf.PositiveEvent,
                parms,
                first
            );
            return true;
        }
    }
}
