using System.Collections.Generic;
using Verse;

namespace PokemonColony
{
    public class LeaguePartyMember
    {
        public string speciesDefName;
        public string speciesLabel;
        public int level = 20;

        public LeaguePartyMember()
        {
        }
    }

    public class LeagueStageEntry
    {
        public string stageId;
        public string trainerName;
        public string stageTypeLabel;
        public bool isLeague = false;
        public List<LeaguePartyMember> party = new List<LeaguePartyMember>();

        public LeagueStageEntry()
        {
        }
    }

    public class PokemonLeagueRegionDef : Def
    {
        public string regionId;
        public int generation = 1;
        public List<LeagueStageEntry> stages = new List<LeagueStageEntry>();

        public PokemonLeagueRegionDef()
        {
        }
    }
}
