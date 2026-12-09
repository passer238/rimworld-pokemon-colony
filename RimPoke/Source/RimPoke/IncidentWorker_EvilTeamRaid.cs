using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RimPoke
{
    public class EvilTeamConfig
    {
        public string teamName;
        public string leaderName;
        public string aceSpecies;
        public string[] roster;
        public Color uniformColor;

        public EvilTeamConfig(string teamName, string leaderName, string aceSpecies, string[] roster, Color uniformColor)
        {
            this.teamName = teamName;
            this.leaderName = leaderName;
            this.aceSpecies = aceSpecies;
            this.roster = roster;
            this.uniformColor = uniformColor;
        }
    }

    public class IncidentWorker_EvilTeamRaid : IncidentWorker
    {
        private static readonly EvilTeamConfig[] Teams = new EvilTeamConfig[]
        {
            new EvilTeamConfig("火箭队", "坂木", "PKC_Persian", new string[] { "PKC_Weezing", "PKC_Arbok", "PKC_Raticate", "PKC_Golbat" }, new Color(0.88f, 0.25f, 0.25f)),
            new EvilTeamConfig("银河队", "赤日", "PKC_Weavile", new string[] { "PKC_Skuntank", "PKC_Purugly", "PKC_Bronzong", "PKC_Golbat" }, new Color(0.35f, 0.78f, 0.85f)),
            new EvilTeamConfig("熔岩队", "赤焰松", "PKC_Camerupt", new string[] { "PKC_Numel", "PKC_Mightyena", "PKC_Golbat" }, new Color(0.92f, 0.42f, 0.25f)),
            new EvilTeamConfig("海洋队", "水梧桐", "PKC_Sharpedo", new string[] { "PKC_Carvanha", "PKC_Mightyena", "PKC_Golbat" }, new Color(0.28f, 0.56f, 0.90f)),
            new EvilTeamConfig("等离子队", "魁奇思", "PKC_Hydreigon", new string[] { "PKC_Watchog", "PKC_Liepard", "PKC_Krokorok", "PKC_Garbodor" }, new Color(0.68f, 0.72f, 0.88f)),
            new EvilTeamConfig("闪焰队", "弗拉达利", "PKC_Gyarados", new string[] { "PKC_Houndoom", "PKC_Scrafty", "PKC_Toxicroak" }, new Color(0.95f, 0.50f, 0.22f)),
            new EvilTeamConfig("骷髅队", "古兹马", "PKC_Golisopod", new string[] { "PKC_Hypno", "PKC_Muk", "PKC_Salazzle", "PKC_Golbat" }, new Color(0.75f, 0.48f, 0.82f)),
            new EvilTeamConfig("呐喊队", "聂梓", "PKC_Linoone", new string[] { "PKC_Zigzagoon", "PKC_Thievul", "PKC_Grimmsnarl" }, new Color(0.90f, 0.45f, 0.70f))
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }
            Map map = (Map)parms.target;
            if (map == null || Faction.OfAncientsHostile == null)
            {
                return false;
            }
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Hostile, false, null);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (map == null || Find.FactionManager == null)
            {
                return false;
            }
            EvilTeamConfig team = Teams[Rand.Range(0, Teams.Length)];
            FactionDef specificFacDef = PokemonDefOf.PKC_Faction_Rocket;
            if (team.teamName == "熔岩队" && PokemonDefOf.PKC_Faction_Magma != null)
            {
                specificFacDef = PokemonDefOf.PKC_Faction_Magma;
            }
            else if (team.teamName == "海洋队" && PokemonDefOf.PKC_Faction_Aqua != null)
            {
                specificFacDef = PokemonDefOf.PKC_Faction_Aqua;
            }
            else if (team.teamName == "银河队" && PokemonDefOf.PKC_Faction_Galactic != null)
            {
                specificFacDef = PokemonDefOf.PKC_Faction_Galactic;
            }

            Faction resolvedFac = specificFacDef != null ? Find.FactionManager.FirstFactionOfDef(specificFacDef) : null;
            Faction rocketFac = resolvedFac ?? (PokemonDefOf.PKC_Faction_Rocket != null
                ? Find.FactionManager.FirstFactionOfDef(PokemonDefOf.PKC_Faction_Rocket)
                : null);
            Faction hostileFac = rocketFac ?? Faction.OfAncientsHostile ?? Faction.OfPirates;
            if (hostileFac == null)
            {
                return false;
            }
            IntVec3 entryCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entryCell, map, CellFinder.EdgeRoadChance_Hostile, false, null))
            {
                return false;
            }
            float points = Mathf.Max(parms.points, 350f);
            int gruntCount = Mathf.Clamp(Mathf.RoundToInt(points / 260f), 2, 6);
            int pokeCount = Mathf.Clamp(Mathf.RoundToInt(points / 220f), 2, 7);
            bool withLeader = points >= 700f;

            List<Pawn> squad = new List<Pawn>();

            for (int i = 0; i < gruntCount; i++)
            {
                PawnKindDef humanKind = i == 0 && withLeader ? PawnKindDefOf.AncientSoldier_Leader : PawnKindDefOf.AncientSoldier;
                Pawn h = this.SpawnHumanRaider(humanKind, hostileFac, map, entryCell, team, i == 0 && withLeader);
                if (h != null)
                {
                    squad.Add(h);
                }
            }

            if (withLeader)
            {
                Pawn ace = this.SpawnPokemonRaider(team.aceSpecies, hostileFac, map, entryCell, 38);
                if (ace != null)
                {
                    squad.Add(ace);
                }
            }

            for (int i = 0; i < pokeCount; i++)
            {
                string kindDefName = team.roster[i % team.roster.Length];
                Pawn p = this.SpawnPokemonRaider(kindDefName, hostileFac, map, entryCell, 22);
                if (p != null)
                {
                    squad.Add(p);
                }
            }

            if (squad.Count == 0)
            {
                return false;
            }

            LordMaker.MakeNewLord(
                hostileFac,
                new LordJob_AssaultColony(hostileFac, false, true, false, true, true, false, false),
                map,
                squad
            );

            string leaderMsg = withLeader
                ? string.Format("\n\n警报！首领「{0}」及其王牌宝可梦亲自压阵！", team.leaderName)
                : "";
            base.SendStandardLetter(
                PKC_L10n.Display(string.Format("{0}来袭！", team.teamName)),
                PKC_L10n.Display(string.Format("邪恶势力【{0}】派出 {1} 名袭击者与伴随宝可梦从海岸边缘登陆，企图强夺你的营地物资与伙伴！{2}",
                    team.teamName, gruntCount, leaderMsg)),
                LetterDefOf.ThreatBig,
                parms,
                squad[0]
            );
            return true;
        }

        private Pawn SpawnHumanRaider(PawnKindDef kind, Faction fac, Map map, IntVec3 entry, EvilTeamConfig team, bool isLeader)
        {
            if (kind == null)
            {
                kind = PawnKindDefOf.Pirate;
            }
            IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 5, null);
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind, fac, PawnGenerationContext.NonPlayer, map.Tile,
                false, false, false, false, true, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn p = PawnGenerator.GeneratePawn(req);
            if (p == null)
            {
                return null;
            }
            if (isLeader)
            {
                p.Name = new NameSingle(string.Format("{0}首领·{1}", team.teamName, team.leaderName), false);
            }
            else
            {
                p.Name = new NameSingle(string.Format("{0}手下", team.teamName), false);
            }
            if (p.apparel != null)
            {
                List<Apparel> worn = p.apparel.WornApparel;
                for (int i = 0; i < worn.Count; i++)
                {
                    CompColorableUtility.SetColor(worn[i], team.uniformColor, false);
                }
            }
            GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
            if (isLeader && p.inventory != null)
            {
                if (team.teamName == "熔岩队")
                {
                    AddRaidLoot(p, "PKC_HeatRock", 1);
                    AddRaidLoot(p, "PKC_FireStone", 1);
                }
                else if (team.teamName == "海洋队")
                {
                    AddRaidLoot(p, "PKC_DampRock", 1);
                    AddRaidLoot(p, "PKC_DiveBall", 2);
                }
                else if (team.teamName == "银河队")
                {
                    AddRaidLoot(p, "PKC_TeraOrb", 1);
                    AddRaidLoot(p, "PKC_MetalCoat", 1);
                }
                else
                {
                    AddRaidLoot(p, "PKC_UltraBall", 2);
                    AddRaidLoot(p, "PKC_Nugget", 1);
                }
            }
            return p;
        }

        private static void AddRaidLoot(Pawn p, string defName, int count)
        {
            if (p == null || p.inventory == null || string.IsNullOrEmpty(defName) || count <= 0) return;
            ThingDef td = DefDatabase<ThingDef>.GetNamed(defName, false);
            if (td == null) return;
            Thing loot = ThingMaker.MakeThing(td, null);
            loot.stackCount = count;
            p.inventory.TryAddItemNotForSale(loot);
        }

        private Pawn SpawnPokemonRaider(string speciesDefName, Faction fac, Map map, IntVec3 entry, int minLv)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed(speciesDefName, false);
            if (kind == null)
            {
                kind = DefDatabase<PawnKindDef>.GetNamed("PKC_Golbat", false);
            }
            if (kind == null)
            {
                return null;
            }
            IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 5, null);
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind, fac, PawnGenerationContext.NonPlayer, map.Tile,
                false, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn p = PawnGenerator.GeneratePawn(req);
            if (p == null)
            {
                return null;
            }
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.level = Math.Max(cp.Props.baseLevel, minLv);
            }
            GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
            return p;
        }
    }
}
