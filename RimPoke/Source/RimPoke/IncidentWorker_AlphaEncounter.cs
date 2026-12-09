using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    public class IncidentWorker_AlphaEncounter : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }
            Map map = (Map)parms.target;
            if (map == null || PokemonEcologyDirector.Slots(map) <= 0)
            {
                return false;
            }
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null || PokemonEcologyDirector.Slots(map) <= 0)
            {
                return false;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                return false;
            }

            List<PawnKindDef> pool = PokemonCatalogHelper.GetKindsByStage(2, 3, false);
            if (pool.Count == 0)
            {
                pool = PokemonCatalogHelper.GetRegularPokemonKinds();
            }
            if (pool.Count == 0)
            {
                return false;
            }

            PawnKindDef chosen = pool[Rand.Range(0, pool.Count)];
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
            if (p == null)
            {
                return false;
            }

            GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.ApplyAlphaPromotion(p, true);
            }
            FleckMaker.ThrowLightningGlow(loc.ToVector3Shifted(), map, 2.5f);

            string traitText = cp != null ? PokemonRimTraitHelper.FormatTraitsLine(cp.rimTraits) : "";
            base.SendStandardLetter(
                PKC_L10n.Display("霸主宝可梦现身！"),
                PKC_L10n.Display(string.Format("领地边缘传出沉重震颤——一头体型巨大（1.35×）的野生◆霸主【{0} Lv.{1}】现身了！\n\n携带词条：{2}\n保底 4V 高潜力并带有「霸主威压」！击败它会掉落银色王冠、巨大金珠、性格薄荷等稀有战利品；收服后将永久保留霸主形态与全套强力词条！",
                    chosen.LabelCap, cp != null ? cp.EffectiveLevel : 25, traitText)),
                LetterDefOf.PositiveEvent,
                parms,
                p
            );
            return true;
        }
    }
}
