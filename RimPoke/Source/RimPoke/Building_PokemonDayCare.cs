using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public static class PokemonEvolutionHelper
    {
        private static Dictionary<string, string> reversePreEvoMap;

        private static void EnsureReverseMap()
        {
            if (reversePreEvoMap != null)
            {
                return;
            }
            reversePreEvoMap = new Dictionary<string, string>(StringComparer.Ordinal);
            List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef td = allDefs[i];
                CompProperties_Pokemon cp = td.GetCompProperties<CompProperties_Pokemon>();
                if (cp == null)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(cp.evolvesToDefName) && !reversePreEvoMap.ContainsKey(cp.evolvesToDefName))
                {
                    reversePreEvoMap[cp.evolvesToDefName] = td.defName;
                }
                if (cp.levelEvolutions != null)
                {
                    for (int j = 0; j < cp.levelEvolutions.Count; j++)
                    {
                        string t = cp.levelEvolutions[j].targetDefName;
                        if (!string.IsNullOrEmpty(t) && !reversePreEvoMap.ContainsKey(t))
                        {
                            reversePreEvoMap[t] = td.defName;
                        }
                    }
                }
                if (cp.stoneEvolutions != null)
                {
                    for (int j = 0; j < cp.stoneEvolutions.Count; j++)
                    {
                        string t = cp.stoneEvolutions[j].targetDefName;
                        if (!string.IsNullOrEmpty(t) && !reversePreEvoMap.ContainsKey(t))
                        {
                            reversePreEvoMap[t] = td.defName;
                        }
                    }
                }
            }
        }

        public static string GetImmediatePreEvoDefName(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return "";
            }
            EnsureReverseMap();
            string prev;
            return reversePreEvoMap.TryGetValue(defName, out prev) ? prev : "";
        }

        public static string FindBaseFormDefName(string defName)
        {
            EnsureReverseMap();
            string cur = defName;
            for (int step = 0; step < 5; step++)
            {
                string prev;
                if (!reversePreEvoMap.TryGetValue(cur, out prev) || string.IsNullOrEmpty(prev) || prev == cur)
                {
                    break;
                }
                cur = prev;
            }
            return cur;
        }
    }

    public class Building_PokemonDayCare : Building, IThingHolder
    {
        public ThingOwner<Pawn> parents;
        private int eggProgressTicks = 0;
        private const int EggCycleTicks = 15000;

        public Building_PokemonDayCare()
        {
            this.parents = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, this.GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return this.parents;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look<ThingOwner<Pawn>>(ref this.parents, "pkcDayCareParents", new object[] { this });
            Scribe_Values.Look<int>(ref this.eggProgressTicks, "pkcEggProgress", 0, false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.parents == null)
            {
                this.parents = new ThingOwner<Pawn>(this, false, LookMode.Deep);
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (!this.IsHashIntervalTick(250) || !this.Spawned || this.Map == null || this.parents == null)
            {
                return;
            }
            if (this.parents.Count < 2)
            {
                return;
            }
            if (!this.AreCompatible(this.parents[0], this.parents[1]))
            {
                return;
            }
            this.eggProgressTicks += 250;
            if (this.eggProgressTicks >= EggCycleTicks)
            {
                this.eggProgressTicks = 0;
                this.ProducePokemonEgg();
            }
        }

        public bool AreCompatible(Pawn a, Pawn b)
        {
            if (a == null || b == null) return false;
            CompPokemon ca = a.TryGetComp<CompPokemon>();
            CompPokemon cb = b.TryGetComp<CompPokemon>();
            if (ca == null || cb == null) return false;
            if (ca.Props.isLegendary || ca.Props.isRareSpecial || cb.Props.isLegendary || cb.Props.isRareSpecial)
            {
                return false;
            }
            if (a.def.defName == "PKC_Ditto" || b.def.defName == "PKC_Ditto")
            {
                return !(a.def.defName == "PKC_Ditto" && b.def.defName == "PKC_Ditto");
            }
            string baseA = PokemonEvolutionHelper.FindBaseFormDefName(a.def.defName);
            string baseB = PokemonEvolutionHelper.FindBaseFormDefName(b.def.defName);
            if (baseA == baseB) return true;
            if (ca.Props.primaryType == cb.Props.primaryType) return true;
            if (!string.IsNullOrEmpty(ca.Props.secondaryType) && cb.HasType(ca.Props.secondaryType)) return true;
            if (!string.IsNullOrEmpty(cb.Props.secondaryType) && ca.HasType(cb.Props.secondaryType)) return true;
            return false;
        }

        private void ProducePokemonEgg()
        {
            if (PokemonDefOf.PKC_PokemonEgg == null || this.Map == null)
            {
                return;
            }
            Pawn pA = this.parents[0];
            Pawn pB = this.parents[1];
            string targetSpecies = pA.def.defName == "PKC_Ditto"
                ? PokemonEvolutionHelper.FindBaseFormDefName(pB.def.defName)
                : (pB.def.defName == "PKC_Ditto"
                    ? PokemonEvolutionHelper.FindBaseFormDefName(pA.def.defName)
                    : PokemonEvolutionHelper.FindBaseFormDefName(Rand.Chance(0.5f) ? pA.def.defName : pB.def.defName));

            CompPokemon ca = pA.TryGetComp<CompPokemon>();
            CompPokemon cb = pB.TryGetComp<CompPokemon>();
            if (ca != null) ca.EnsureSixIvsInitialized(true);
            if (cb != null) cb.EnsureSixIvsInitialized(true);
            int ivA = ca != null ? ca.ivPotential : 15;
            int ivB = cb != null ? cb.ivPotential : 15;
            int childIv = Mathf.Clamp(Mathf.RoundToInt((Math.Max(ivA, ivB) * 0.7f + (ivA + ivB) * 0.15f)) + Rand.Range(-2, 4), 10, 31);
            bool parentShiny = (ca != null && ca.isShiny) || (cb != null && cb.isShiny);

            Thing_PokemonEgg egg = (Thing_PokemonEgg)ThingMaker.MakeThing(PokemonDefOf.PKC_PokemonEgg, null);
            egg.speciesDefName = targetSpecies;
            egg.inheritedIv = childIv;
            egg.boostedShinyChance = parentShiny;

            // 六项 IV 多维遗传（携带红线时必定精准遗传 5 项亲本 IV；无红线则遗传 3 项）
            bool hasDestinyKnot = (ca != null && string.Equals(ca.heldItemDefName, "PKC_DestinyKnot", StringComparison.Ordinal))
                || (cb != null && string.Equals(cb.heldItemDefName, "PKC_DestinyKnot", StringComparison.Ordinal));
            int[] ivRolls = new int[6];
            List<int> statIndices = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                statIndices.Add(i);
                ivRolls[i] = Rand.RangeInclusive(10, 31);
            }
            int inheritCount = hasDestinyKnot ? 5 : 3;
            for (int k = 0; k < inheritCount && statIndices.Count > 0; k++)
            {
                int pick = statIndices[Rand.Range(0, statIndices.Count)];
                statIndices.Remove(pick);
                CompPokemon donor = (ca != null && cb != null) ? (Rand.Chance(0.5f) ? ca : cb) : (ca ?? cb);
                if (donor != null)
                {
                    int donorVal = donor.GetIvByIndex(pick);
                    ivRolls[pick] = donorVal;
                }
            }
            egg.inheritedIvHp = ivRolls[0];
            egg.inheritedIvAtk = ivRolls[1];
            egg.inheritedIvDef = ivRolls[2];
            egg.inheritedIvSpA = ivRolls[3];
            egg.inheritedIvSpD = ivRolls[4];
            egg.inheritedIvSpe = ivRolls[5];
            egg.inheritedIv = Mathf.RoundToInt((ivRolls[0] + ivRolls[1] + ivRolls[2] + ivRolls[3] + ivRolls[4] + ivRolls[5]) / 6f);

            // 特性槽位遗传（60% 遗传核心亲本特性槽，含隐藏特性）
            CompPokemon baseParent = (pA.def.defName == "PKC_Ditto") ? cb : (pB.def.defName == "PKC_Ditto" ? ca : (Rand.Chance(0.5f) ? ca : cb));
            if (baseParent != null && baseParent.abilitySlot >= 0 && Rand.Chance(0.60f))
            {
                egg.inheritedAbilitySlot = baseParent.abilitySlot;
            }

            // 不变之石性格遗传（优先于同步特性）
            bool aEver = ca != null && ca.IsEverstoneEffective() && !string.IsNullOrEmpty(ca.natureName);
            bool bEver = cb != null && cb.IsEverstoneEffective() && !string.IsNullOrEmpty(cb.natureName);
            if (aEver && bEver)
            {
                egg.inheritedNature = Rand.Chance(0.5f) ? ca.natureName : cb.natureName;
            }
            else if (aEver)
            {
                egg.inheritedNature = ca.natureName;
            }
            else if (bEver)
            {
                egg.inheritedNature = cb.natureName;
            }
            else if (ca != null && ca.GetEffectiveAbilityName(pA) == "同步" && !string.IsNullOrEmpty(ca.natureName))
            {
                egg.inheritedNature = ca.natureName;
            }
            else if (cb != null && cb.GetEffectiveAbilityName(pB) == "同步" && !string.IsNullOrEmpty(cb.natureName))
            {
                egg.inheritedNature = cb.natureName;
            }

            // 环世界性格词条遗传
            List<string> traitsA = ca != null ? ca.rimTraits : null;
            List<string> traitsB = cb != null ? cb.rimTraits : null;
            bool anyAlphaParent = (ca != null && ca.isAlpha) || (cb != null && cb.isAlpha);
            egg.inheritedRimTraits = PokemonRimTraitHelper.MergeTraitsFromParents(traitsA, traitsB, anyAlphaParent);

            // 孵蛋遗传：若双亲学会了子代合法蛋招式列表中的任意招式，直接遗传给子代蛋
            HashSet<string> allowedEggMoves = PokemonLearnsetCatalog.GetAllowedEggMoveDefNames(targetSpecies);
            if (allowedEggMoves.Count > 0)
            {
                List<Pawn> parentList = new List<Pawn>();
                parentList.Add(pA);
                parentList.Add(pB);
                for (int pi = 0; pi < parentList.Count; pi++)
                {
                    Pawn parentPawn = parentList[pi];
                    if (parentPawn != null && parentPawn.abilities != null)
                    {
                        List<Ability> pAbs = parentPawn.abilities.AllAbilitiesForReading;
                        for (int ai = 0; ai < pAbs.Count; ai++)
                        {
                            Ability ab = pAbs[ai];
                            if (ab != null && ab.def != null && allowedEggMoves.Contains(ab.def.defName)
                                && !egg.inheritedEggMoves.Contains(ab.def.defName))
                            {
                                egg.inheritedEggMoves.Add(ab.def.defName);
                            }
                        }
                    }
                }
            }

            GenPlace.TryPlaceThing(egg, this.Position, this.Map, ThingPlaceMode.Near, null, null, default(Rot4));
            FleckMaker.ThrowMetaPuff(this.Position.ToVector3Shifted(), this.Map);
            string eggMoveSuffix = egg.inheritedEggMoves.Count > 0
                ? string.Format("（已遗传 {0} 项蛋招式！）", egg.inheritedEggMoves.Count)
                : "";
            PKC_UI.Message(
                string.Format("培育屋喜讯！发现了一枚【{0}】的宝可梦蛋{1}！保持在温暖处即可快速孵化。", egg.TargetLabel, eggMoveSuffix),
                egg,
                MessageTypeDefOf.PositiveEvent,
                true
            );
        }

        public bool TryAddParent(Pawn p)
        {
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer) return false;
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp == null) return false;
            if (cp.Props.isLegendary || cp.Props.isRareSpecial)
            {
                PKC_UI.Message("传说、幻之及悖谬宝可梦属于未发现蛋群，无法进入培育屋繁殖。", this, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (this.parents.Count >= 2)
            {
                PKC_UI.Message("培育屋最多同时寄放 2 只宝可梦。", this, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (p.Spawned) p.DeSpawn(DestroyMode.Vanish);
            return this.parents.TryAdd(p, false);
        }

        public bool RemoveParent(Pawn p)
        {
            if (p == null || this.Map == null || !this.parents.Contains(p)) return false;
            this.parents.Remove(p);
            IntVec3 spot = CellFinder.RandomClosewalkCellNear(this.Position, this.Map, 3, null);
            GenSpawn.Spawn(p, spot, this.Map, WipeMode.Vanish);
            return true;
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (this.parents != null && this.parents.Count > 0 && this.MapHeld != null)
            {
                Map m = this.MapHeld;
                IntVec3 pos = this.PositionHeld;
                List<Pawn> dump = new List<Pawn>();
                for (int i = 0; i < this.parents.Count; i++) dump.Add(this.parents[i]);
                for (int i = 0; i < dump.Count; i++)
                {
                    this.parents.Remove(dump[i]);
                    GenSpawn.Spawn(dump[i], pos, m, WipeMode.Vanish);
                }
            }
            base.Destroy(mode);
        }

        public override string GetInspectString()
        {
            string s = base.GetInspectString();
            string status;
            if (this.parents.Count < 2)
            {
                status = string.Format("培育屋寄放中：{0}/2 只（需配对 2 只同属或含百变怪的常规宝可梦）", this.parents.Count);
            }
            else if (!this.AreCompatible(this.parents[0], this.parents[1]))
            {
                status = "两只宝可梦蛋群属性不合，无法产蛋。请搭配同种、同属性或百变怪。";
            }
            else
            {
                int pct = Mathf.RoundToInt((this.eggProgressTicks / (float)EggCycleTicks) * 100f);
                CompPokemon c0 = this.parents[0].TryGetComp<CompPokemon>();
                CompPokemon c1 = this.parents[1].TryGetComp<CompPokemon>();
                bool knot = (c0 != null && c0.heldItemDefName == "PKC_DestinyKnot") || (c1 != null && c1.heldItemDefName == "PKC_DestinyKnot");
                bool ever = (c0 != null && c0.IsEverstoneEffective()) || (c1 != null && c1.IsEverstoneEffective());
                string breedNote = "";
                if (knot) breedNote += " [红线5V遗传]";
                if (ever) breedNote += " [不变石锁性格]";
                status = string.Format("培育中：{0} × {1} | 产蛋进度 {2}%{3}",
                    this.parents[0].LabelShortCap, this.parents[1].LabelShortCap, pct, breedNote);
            }
            return PKC_L10n.Display(string.IsNullOrEmpty(s) ? status : s + "\n" + status);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }
            if (this.Spawned && this.Faction == Faction.OfPlayer)
            {
                Command_Action cmd = new Command_Action();
                cmd.defaultLabel = PKC_L10n.Display("管理培育屋配对");
                cmd.defaultDesc = PKC_L10n.Display("打开宝可梦培育屋，放入同物种、同属性伙伴或万能「百变怪」培育高潜力后代宝可梦蛋！");
                cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/DayCareIcon", false);
                cmd.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_PokemonDayCare(this));
                };
                yield return cmd;
            }
        }
    }

    public class Dialog_PokemonDayCare : Window
    {
        private readonly Building_PokemonDayCare dayCare;
        private Vector2 scroll = Vector2.zero;

        public Dialog_PokemonDayCare(Building_PokemonDayCare dc)
        {
            this.dayCare = dc;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(720f, 540f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "宝可梦培育屋（最多寄放 2 只配对产蛋）");
            Text.Font = GameFont.Small;

            float y = inRect.y + 42f;
            Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 96f), new Color(0.14f, 0.16f, 0.14f, 0.9f));
            for (int i = 0; i < 2; i++)
            {
                Rect slot = new Rect(inRect.x + 12f, y + 8f + i * 42f, inRect.width - 24f, 36f);
                if (i < this.dayCare.parents.Count)
                {
                    Pawn p = this.dayCare.parents[i];
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    string heldNote = (cp != null && !string.IsNullOrEmpty(cp.heldItemDefName))
                        ? string.Format(" [携带:{0}]", PokemonHeldItemHelper.GetHeldItemLabel(cp.heldItemDefName))
                        : ((cp != null && cp.everstoneActive) ? " [不变之石]" : "");
                    string info = string.Format("槽位 {0}：{1}{2} Lv.{3} | {4} | 潜力:{5}{6}",
                        i + 1,
                        (cp != null && cp.isShiny) ? "★" : "",
                        p.LabelShortCap,
                        cp != null ? cp.EffectiveLevel : 1,
                        cp != null ? PokemonNatureHelper.GetNatureTag(cp.natureName) : "",
                        cp != null ? PokemonNatureHelper.GetPotentialGrade(cp.ivPotential) : "B",
                        heldNote);
                    PokemonUIHelpers.PawnNameLink(new Rect(slot.x, slot.y + 6f, slot.width - 90f, 24f), p, info,
                        GameFont.Small, null, null);
                    if (PKC_UI.ButtonText(new Rect(slot.xMax - 80f, slot.y + 2f, 75f, 30f), "领回", true, true, true, null))
                    {
                        this.dayCare.RemoveParent(p);
                        break;
                    }
                }
                else
                {
                    PKC_UI.Label(new Rect(slot.x, slot.y + 6f, slot.width, 24f), string.Format("槽位 {0}：空闲（可从下方选择己方常规宝可梦放入）", i + 1));
                }
            }

            y += 108f;
            PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 24f), "【地图上可寄放的己方宝可梦（传说/幻兽不可繁殖）】");
            y += 28f;

            List<Pawn> candidates = new List<Pawn>();
            if (this.dayCare.Map != null)
            {
                IReadOnlyList<Pawn> all = this.dayCare.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < all.Count; i++)
                {
                    Pawn mp = all[i];
                    CompPokemon cp = mp != null ? mp.TryGetComp<CompPokemon>() : null;
                    if (mp != null && !mp.Dead && cp != null && !cp.Props.isLegendary && !cp.Props.isRareSpecial)
                    {
                        candidates.Add(mp);
                    }
                }
            }

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 48f);
            float rowH = 38f;
            Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, candidates.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn c = candidates[i];
                CompPokemon cp = c.TryGetComp<CompPokemon>();
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                string txt = string.Format("{0}{1} Lv.{2} | {3}{4} | 潜力:{5} ({6})",
                    cp.isShiny ? "★" : "",
                    c.LabelShortCap,
                    cp.EffectiveLevel,
                    cp.Props.primaryType,
                    string.IsNullOrEmpty(cp.Props.secondaryType) ? "" : "/" + cp.Props.secondaryType,
                    PokemonNatureHelper.GetPotentialGrade(cp.ivPotential),
                    cp.abilityName);
                PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 6f, r.width - 96f, 24f), c, txt,
                    GameFont.Small, null, null);
                if (this.dayCare.parents.Count < 2 && PKC_UI.ButtonText(new Rect(r.xMax - 82f, r.y + 3f, 74f, 28f), "放入", true, true, true, null))
                {
                    this.dayCare.TryAddParent(c);
                    break;
                }
            }
            Widgets.EndScrollView();
        }
    }
}
