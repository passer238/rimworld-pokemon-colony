using RimWorld;
using Verse;

namespace RimPoke
{
    public class IncidentWorker_PokemonMigration : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            IntVec3 cell;
            return base.CanFireNowSub(parms) && PokemonEcologyDirector.Slots(map) >= 2
                && PokemonEcologyDirector.Entry(map, out cell);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            int count;
            Pawn first = PokemonEcologyDirector.Migrate(parms.target as Map, false, out count);
            if (first == null) return false;
            this.SendStandardLetter(
                PokemonEcologyDirector.Text("MigrationTitle"),
                PokemonEcologyDirector.Text("MigrationLetter", first.kindDef.LabelCap, count),
                LetterDefOf.PositiveEvent, parms, first);
            return true;
        }
    }
}
