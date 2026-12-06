using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PokemonColony
{
    public class PokemonLevelMoveRecord
    {
        public int reqLevel = 1;
        public string abilityDefName = "";

        public PokemonLevelMoveRecord()
        {
        }
    }

    public class PokemonLearnsetDef : Def
    {
        public string speciesKey = "";
        public List<PokemonLevelMoveRecord> levelUpMoves = new List<PokemonLevelMoveRecord>();
        public List<string> evolutionMoves = new List<string>();
        public List<string> reminderMoves = new List<string>();
        public List<string> tmMoves = new List<string>();
        public List<string> eggMoves = new List<string>();
    }

    public class PokemonRelearnCandidate
    {
        public AbilityDef abilityDef;
        public string sourceTag;
        public int sortOrder;

        public PokemonRelearnCandidate(AbilityDef abilityDef, string sourceTag, int sortOrder)
        {
            this.abilityDef = abilityDef;
            this.sourceTag = sourceTag;
            this.sortOrder = sortOrder;
        }
    }

    public static class PokemonLearnsetCatalog
    {
        private static Dictionary<string, PokemonLearnsetDef> bySpeciesKey;

        private static void EnsureIndex()
        {
            if (bySpeciesKey != null)
            {
                return;
            }
            bySpeciesKey = new Dictionary<string, PokemonLearnsetDef>(StringComparer.Ordinal);
            List<PokemonLearnsetDef> all = DefDatabase<PokemonLearnsetDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                PokemonLearnsetDef d = all[i];
                if (d != null && !string.IsNullOrEmpty(d.speciesKey) && !bySpeciesKey.ContainsKey(d.speciesKey))
                {
                    bySpeciesKey[d.speciesKey] = d;
                }
            }
        }

        public static PokemonLearnsetDef GetFor(string speciesKey)
        {
            if (string.IsNullOrEmpty(speciesKey))
            {
                return null;
            }
            EnsureIndex();
            PokemonLearnsetDef d;
            return bySpeciesKey.TryGetValue(speciesKey, out d) ? d : null;
        }

        public static List<ThingDef> GetPreEvoChainThingDefs(string currentThingDefName)
        {
            List<ThingDef> chain = new List<ThingDef>();
            string cur = currentThingDefName;
            for (int step = 0; step < 5; step++)
            {
                string prevDefName = PokemonEvolutionHelper.GetImmediatePreEvoDefName(cur);
                if (string.IsNullOrEmpty(prevDefName) || prevDefName == cur)
                {
                    break;
                }
                ThingDef prevTd = DefDatabase<ThingDef>.GetNamed(prevDefName, false);
                if (prevTd == null || chain.Contains(prevTd))
                {
                    break;
                }
                chain.Add(prevTd);
                cur = prevDefName;
            }
            return chain;
        }

        public static List<AbilityDef> GetEligibleTmAbilityDefs(string speciesKey)
        {
            List<AbilityDef> list = new List<AbilityDef>();
            PokemonLearnsetDef ls = GetFor(speciesKey);
            if (ls == null || ls.tmMoves == null)
            {
                return list;
            }
            for (int i = 0; i < ls.tmMoves.Count; i++)
            {
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(ls.tmMoves[i], false);
                if (ad != null && !list.Contains(ad))
                {
                    list.Add(ad);
                }
            }
            list.Sort(delegate(AbilityDef a, AbilityDef b)
            {
                return string.Compare(a.label, b.label, StringComparison.Ordinal);
            });
            return list;
        }

        public static HashSet<string> GetAllowedEggMoveDefNames(string childThingDefName)
        {
            HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(childThingDefName))
            {
                return allowed;
            }

            List<string> candidateThingDefNames = new List<string>();
            candidateThingDefNames.Add(childThingDefName);
            string baseDefName = PokemonEvolutionHelper.FindBaseFormDefName(childThingDefName);
            if (!string.IsNullOrEmpty(baseDefName) && !candidateThingDefNames.Contains(baseDefName))
            {
                candidateThingDefNames.Add(baseDefName);
            }
            List<ThingDef> preEvos = GetPreEvoChainThingDefs(childThingDefName);
            for (int i = 0; i < preEvos.Count; i++)
            {
                if (!candidateThingDefNames.Contains(preEvos[i].defName))
                {
                    candidateThingDefNames.Add(preEvos[i].defName);
                }
            }

            for (int i = 0; i < candidateThingDefNames.Count; i++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamed(candidateThingDefNames[i], false);
                CompProperties_Pokemon cp = td != null ? td.GetCompProperties<CompProperties_Pokemon>() : null;
                PokemonLearnsetDef ls = cp != null ? GetFor(cp.speciesKey) : null;
                if (ls != null && ls.eggMoves != null)
                {
                    for (int j = 0; j < ls.eggMoves.Count; j++)
                    {
                        if (!string.IsNullOrEmpty(ls.eggMoves[j]))
                        {
                            allowed.Add(ls.eggMoves[j]);
                        }
                    }
                }
            }
            return allowed;
        }

        private static void TryAddRelearnCandidate(
            Pawn pawn,
            List<PokemonRelearnCandidate> result,
            HashSet<string> seen,
            string abilityDefName,
            string sourceTag,
            int sortOrder)
        {
            if (string.IsNullOrEmpty(abilityDefName) || seen.Contains(abilityDefName))
            {
                return;
            }
            AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(abilityDefName, false);
            if (ad == null)
            {
                return;
            }
            if (pawn.abilities != null && pawn.abilities.GetAbility(ad, false) != null)
            {
                return;
            }
            seen.Add(abilityDefName);
            result.Add(new PokemonRelearnCandidate(ad, sourceTag, sortOrder));
        }

        public static List<PokemonRelearnCandidate> GetRelearnableCandidates(Pawn pawn, CompPokemon comp)
        {
            List<PokemonRelearnCandidate> result = new List<PokemonRelearnCandidate>();
            if (pawn == null || comp == null)
            {
                return result;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int curLv = comp.EffectiveLevel;
            PokemonLearnsetDef curLs = GetFor(comp.Props.speciesKey);

            if (curLs != null)
            {
                if (curLs.evolutionMoves != null)
                {
                    for (int i = 0; i < curLs.evolutionMoves.Count; i++)
                    {
                        TryAddRelearnCandidate(pawn, result, seen, curLs.evolutionMoves[i], "本形态·进化领悟技", 10);
                    }
                }
                if (curLs.reminderMoves != null)
                {
                    for (int i = 0; i < curLs.reminderMoves.Count; i++)
                    {
                        TryAddRelearnCandidate(pawn, result, seen, curLs.reminderMoves[i], "本形态·回忆招式", 20);
                    }
                }
                if (curLs.levelUpMoves != null)
                {
                    for (int i = 0; i < curLs.levelUpMoves.Count; i++)
                    {
                        PokemonLevelMoveRecord rec = curLs.levelUpMoves[i];
                        if (rec != null && curLv >= rec.reqLevel)
                        {
                            TryAddRelearnCandidate(
                                pawn, result, seen, rec.abilityDefName,
                                string.Format("本形态·Lv.{0} 升级招式", rec.reqLevel),
                                100 + rec.reqLevel
                            );
                        }
                    }
                }
            }

            // 回溯全部前进化形态（例如用进化石提前进化而错过的皮卡丘后续升级招式）
            List<ThingDef> preChain = GetPreEvoChainThingDefs(pawn.def.defName);
            for (int c = 0; c < preChain.Count; c++)
            {
                ThingDef preTd = preChain[c];
                CompProperties_Pokemon preCp = preTd.GetCompProperties<CompProperties_Pokemon>();
                PokemonLearnsetDef preLs = preCp != null ? GetFor(preCp.speciesKey) : null;
                if (preLs == null)
                {
                    continue;
                }
                if (preLs.evolutionMoves != null)
                {
                    for (int i = 0; i < preLs.evolutionMoves.Count; i++)
                    {
                        TryAddRelearnCandidate(
                            pawn, result, seen, preLs.evolutionMoves[i],
                            string.Format("前形态·{0} 进化技", preTd.label),
                            300 + c * 100
                        );
                    }
                }
                if (preLs.reminderMoves != null)
                {
                    for (int i = 0; i < preLs.reminderMoves.Count; i++)
                    {
                        TryAddRelearnCandidate(
                            pawn, result, seen, preLs.reminderMoves[i],
                            string.Format("前形态·{0} 回忆技", preTd.label),
                            310 + c * 100
                        );
                    }
                }
                if (preLs.levelUpMoves != null)
                {
                    for (int i = 0; i < preLs.levelUpMoves.Count; i++)
                    {
                        PokemonLevelMoveRecord rec = preLs.levelUpMoves[i];
                        if (rec != null && curLv >= rec.reqLevel)
                        {
                            TryAddRelearnCandidate(
                                pawn, result, seen, rec.abilityDefName,
                                string.Format("前形态·{0} Lv.{1}", preTd.label, rec.reqLevel),
                                320 + c * 100 + rec.reqLevel
                            );
                        }
                    }
                }
            }

            result.Sort(delegate(PokemonRelearnCandidate a, PokemonRelearnCandidate b)
            {
                int cmp = a.sortOrder.CompareTo(b.sortOrder);
                return cmp != 0 ? cmp : string.Compare(a.abilityDef.label, b.abilityDef.label, StringComparison.Ordinal);
            });
            return result;
        }
    }
}
