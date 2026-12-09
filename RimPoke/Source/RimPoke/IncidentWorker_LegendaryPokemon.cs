using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimPoke
{
    public class IncidentWorker_LegendaryPokemon : IncidentWorker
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

            List<PokemonHabitatDef> pool = SpecialEncounterRegistry.LegacyPool();
            if (pool.Count == 0)
            {
                return false;
            }
            PokemonHabitatDef habitat = pool[Rand.Range(0, pool.Count)];
            PawnKindDef chosen = habitat.kind;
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
            p.TryGetComp<CompPokemon>().ecologyDepartureTick = PokemonEcologyDirector.Now + PokemonEcologyDirector.Day * 3;
            SpecialEncounterRegistry.RecordPawn(habitat, p);
            FleckMaker.ThrowLightningGlow(loc.ToVector3Shifted(), map, 2.8f);

            string weatherExtra = "";
            if (p.def.defName == "PKC_Groudon" && map.weatherManager != null)
            {
                WeatherDef clearW = DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (clearW != null)
                {
                    map.weatherManager.TransitionTo(clearW);
                    weatherExtra = "\n\n【终结之地·烈日降临】固拉多的炽热威能驱散了阴云，天地化作灼热大晴天！";
                }
            }
            else if (p.def.defName == "PKC_Kyogre" && map.weatherManager != null)
            {
                WeatherDef stormW = DefDatabase<WeatherDef>.GetNamed("RainyThunderstorm", false);
                if (stormW != null)
                {
                    map.weatherManager.TransitionTo(stormW);
                    weatherExtra = "\n\n【始源之海·骤雨雷暴】盖欧卡唤醒了无边狂潮，雷暴暴雨瞬间倾泻全图！";
                }
            }
            else if (p.def.defName == "PKC_Rayquaza" && map.weatherManager != null)
            {
                WeatherDef clearW = DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (clearW != null)
                {
                    map.weatherManager.TransitionTo(clearW);
                    weatherExtra = "\n\n【德尔塔气流·驱散风暴】裂空座自臭氧层俯冲而下，一切极端风暴重归晴朗！";
                }
            }

            base.SendStandardLetter(
                PKC_L10n.Display("传说宝可梦降临"),
                PKC_L10n.Display(string.Format("一道奇异光芒划过天际，野生的稀有传说伙伴 {0} 降临在领地边缘！若你有高级球或大师球，切勿错过收服良机。{1}",
                    chosen.LabelCap, weatherExtra)),
                LetterDefOf.PositiveEvent,
                parms,
                p
            );
            return true;
        }
    }
}
