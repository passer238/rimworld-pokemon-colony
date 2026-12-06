using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace PokemonColony
{
    public static class PokemonExpandedItemCatalog
    {
        public static readonly string[] AllFossilDefNames = new string[]
        {
            "PKC_HelixFossil",
            "PKC_DomeFossil",
            "PKC_OldAmber",
            "PKC_RootFossil",
            "PKC_ClawFossil",
            "PKC_SkullFossil",
            "PKC_ArmorFossil",
            "PKC_PlumeFossil",
            "PKC_JawFossil",
            "PKC_SailFossil",
            "PKC_GalarFossil",
            "PKC_CoverFossil"
        };

        public static readonly string[] ExpandedTacticalLootDefNames = new string[]
        {
            "PKC_HeavyDutyBoots",
            "PKC_RockyHelmet",
            "PKC_Eviolite",
            "PKC_AirBalloon",
            "PKC_SafetyGoggles",
            "PKC_WeaknessPolicy",
            "PKC_ExpertBelt",
            "PKC_ShellBell",
            "PKC_BlackSludge",
            "PKC_WideLens",
            "PKC_ScopeLens",
            "PKC_KingsRock",
            "PKC_FlameOrb",
            "PKC_ToxicOrb",
            "PKC_MetronomeItem",
            "PKC_LightClay",
            "PKC_LightBall",
            "PKC_ThickClub"
        };

        public static readonly string[] ExpandedEvoLootDefNames = new string[]
        {
            "PKC_MetalCoat",
            "PKC_KingsRock",
            "PKC_Protector",
            "PKC_Electirizer",
            "PKC_Magmarizer",
            "PKC_ReaperCloth",
            "PKC_RazorClaw",
            "PKC_RazorFang",
            "PKC_PrismScale",
            "PKC_SweetApple",
            "PKC_TartApple",
            "PKC_SyrupyApple",
            "PKC_AuspiciousArmor",
            "PKC_MaliciousArmor",
            "PKC_BlackAugurite",
            "PKC_PeatBlock"
        };

        public static string PickRandomFossilDefName()
        {
            return AllFossilDefNames[Rand.Range(0, AllFossilDefNames.Length)];
        }

        public static string PickRandomTacticalLootDefName()
        {
            return ExpandedTacticalLootDefNames[Rand.Range(0, ExpandedTacticalLootDefNames.Length)];
        }

        public static string PickRandomEvoLootDefName()
        {
            return ExpandedEvoLootDefNames[Rand.Range(0, ExpandedEvoLootDefNames.Length)];
        }
    }

    public class CompProperties_UseEffectSacredAsh : CompProperties_UseEffect
    {
        public CompProperties_UseEffectSacredAsh()
        {
            this.compClass = typeof(CompUseEffect_SacredAsh);
        }
    }

    public class CompUseEffect_SacredAsh : CompUseEffect
    {
        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : (this.parent != null ? this.parent.MapHeld : Find.CurrentMap);
            if (map == null)
            {
                return;
            }

            int revivedCount = 0;
            IReadOnlyList<Pawn> allies = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < allies.Count; i++)
            {
                Pawn p = allies[i];
                if (p == null || p.Dead || p.health == null || p.health.hediffSet == null) continue;
                if (p.TryGetComp<CompPokemon>() == null) continue;

                List<Hediff> snapshot = new List<Hediff>(p.health.hediffSet.hediffs);
                for (int hi = 0; hi < snapshot.Count; hi++)
                {
                    Hediff h = snapshot[hi];
                    Hediff_Injury inj = h as Hediff_Injury;
                    if (inj != null)
                    {
                        if (inj.TendableNow(false))
                        {
                            inj.Tended(1.0f, 1.0f, 0);
                        }
                        if (!inj.IsPermanent())
                        {
                            inj.Heal(9999f);
                        }
                        continue;
                    }
                    if ((PokemonDefOf.PKC_Fainted != null && h.def == PokemonDefOf.PKC_Fainted)
                        || (PokemonDefOf.PKC_Paralysis != null && h.def == PokemonDefOf.PKC_Paralysis)
                        || (PokemonDefOf.PKC_SporeSleep != null && h.def == PokemonDefOf.PKC_SporeSleep)
                        || (PokemonDefOf.PKC_RestSleep != null && h.def == PokemonDefOf.PKC_RestSleep)
                        || (PokemonDefOf.PKC_ElementBurn != null && h.def == PokemonDefOf.PKC_ElementBurn)
                        || (PokemonDefOf.PKC_FrostChill != null && h.def == PokemonDefOf.PKC_FrostChill)
                        || (PokemonDefOf.PKC_BadlyPoisoned != null && h.def == PokemonDefOf.PKC_BadlyPoisoned)
                        || (PokemonDefOf.PKC_Taunted != null && h.def == PokemonDefOf.PKC_Taunted)
                        || (PokemonDefOf.PKC_PerishCurse != null && h.def == PokemonDefOf.PKC_PerishCurse)
                        || h.def == HediffDefOf.ToxicBuildup)
                    {
                        p.health.RemoveHediff(h);
                    }
                }

                if (PokemonDefOf.PKC_HerbRecovery != null && p.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_HerbRecovery) == null)
                {
                    p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_HerbRecovery, p, null), null, null, null);
                }
                if (p.needs != null && p.needs.rest != null)
                {
                    p.needs.rest.CurLevel = p.needs.rest.MaxLevel;
                }
                if (p.Spawned)
                {
                    Vector3 vp = p.Position.ToVector3Shifted();
                    FleckMaker.ThrowLightningGlow(vp, map, 2.0f);
                    MoteMaker.ThrowText(vp, map, "圣灰降临·完全复苏!", new Color(1.0f, 0.88f, 0.35f), 2.5f);
                }
                revivedCount++;
            }

            SoundDef sd = DefDatabase<SoundDef>.GetNamed("PsychicShockLanceCast", false);
            if (sd != null && usedBy != null && usedBy.Spawned)
            {
                sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(usedBy.Position, map, false), MaintenanceType.None));
            }
            Messages.Message(
                string.Format("凤王的【圣灰】化作七彩虹光挥洒营地！全场 {0} 名己方宝可梦已完全复苏、伤势全清且异常净化！", revivedCount),
                usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid,
                MessageTypeDefOf.PositiveEvent,
                true
            );
        }
    }

    public class CompProperties_UseEffectMaxRepel : CompProperties_UseEffect
    {
        public CompProperties_UseEffectMaxRepel()
        {
            this.compClass = typeof(CompUseEffect_MaxRepel);
        }
    }

    public class CompUseEffect_MaxRepel : CompUseEffect
    {
        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            int now = Find.TickManager.TicksGame;
            if (gc != null)
            {
                int baseTick = gc.repelUntilTick > now ? gc.repelUntilTick : now;
                gc.repelUntilTick = baseTick + 30000;
            }
            if (usedBy != null && usedBy.Spawned && usedBy.Map != null)
            {
                FleckMaker.ThrowMetaPuff(usedBy.Position.ToVector3Shifted(), usedBy.Map);
                MoteMaker.ThrowText(usedBy.Position.ToVector3Shifted(), usedBy.Map, "黄金喷雾·12h防扰生效!", new Color(0.95f, 0.88f, 0.42f), 2.3f);
            }
            Messages.Message("已喷洒【黄金喷雾】！未来 12 小时内，靠近营地的 Lv.25 以下普通野生宝可梦将被柔和驱离。",
                usedBy != null ? new TargetInfo(usedBy) : TargetInfo.Invalid, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    public class CompProperties_UseEffectReviveFossil : CompProperties_UseEffect
    {
        public List<string> fossilSpeciesDefs = new List<string>();

        public CompProperties_UseEffectReviveFossil()
        {
            this.compClass = typeof(CompUseEffect_ReviveFossil);
        }
    }

    public class CompUseEffect_ReviveFossil : CompUseEffect
    {
        public CompProperties_UseEffectReviveFossil Props
        {
            get { return (CompProperties_UseEffectReviveFossil)this.props; }
        }

        private static bool HasCampReviveFacility(Map map)
        {
            if (map == null || map.listerBuildings == null) return false;
            if (PokemonDefOf.PKC_HealingMachine != null && map.listerBuildings.ColonistsHaveBuilding(PokemonDefOf.PKC_HealingMachine)) return true;
            if (PokemonDefOf.PKC_PokeWorkbench != null && map.listerBuildings.ColonistsHaveBuilding(PokemonDefOf.PKC_PokeWorkbench)) return true;
            if (PokemonDefOf.PKC_PokemonPC != null && map.listerBuildings.ColonistsHaveBuilding(PokemonDefOf.PKC_PokemonPC)) return true;
            return false;
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            Map map = (usedBy != null && usedBy.Map != null) ? usedBy.Map : (this.parent != null ? this.parent.MapHeld : Find.CurrentMap);
            if (map == null) map = Find.AnyPlayerHomeMap;
            if (map == null) return;

            IntVec3 baseCell = (usedBy != null && usedBy.Spawned && usedBy.Map == map)
                ? usedBy.Position
                : (this.parent != null && this.parent.PositionHeld.IsValid ? this.parent.PositionHeld : DropCellFinder.TradeDropSpot(map));

            string chosenKind = "PKC_Omanyte";
            if (this.Props.fossilSpeciesDefs != null && this.Props.fossilSpeciesDefs.Count > 0)
            {
                chosenKind = this.Props.fossilSpeciesDefs[Rand.Range(0, this.Props.fossilSpeciesDefs.Count)];
            }
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamed(chosenKind, false);
            if (pk == null) pk = DefDatabase<PawnKindDef>.GetNamed("PKC_Omanyte", false);
            if (pk == null) return;

            PawnGenerationRequest req = new PawnGenerationRequest(
                pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1,
                true, false, false, false, false, 0f, false, true, false, true, false,
                false, false, false, false, 0f, 0f, null, 1f, null, null, null, null,
                null, null, null, null, null, null, null, null, false, false, false, false,
                null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null,
                false, false, false, -1, 0, false
            );
            Pawn spawned = PawnGenerator.GeneratePawn(req);
            if (spawned == null) return;

            IntVec3 spawnSpot = CellFinder.RandomClosewalkCellNear(baseCell, map, 3, null);
            GenSpawn.Spawn(spawned, spawnSpot, map, WipeMode.Vanish);

            if (spawned.training != null && TrainableDefOf.Tameness != null && spawned.training.CanBeTrained(TrainableDefOf.Tameness))
            {
                spawned.training.SetWantedRecursive(TrainableDefOf.Tameness, true);
                spawned.training.Train(TrainableDefOf.Tameness, usedBy, true);
            }
            if (spawned.training != null && usedBy != null && usedBy.Faction == Faction.OfPlayer
                && spawned.training.CanBeTrained(TrainableDefOf.Obedience))
            {
                spawned.training.SetWantedRecursive(TrainableDefOf.Obedience, true);
                spawned.training.Train(TrainableDefOf.Obedience, usedBy, true);
            }

            bool hasFacility = HasCampReviveFacility(map);
            CompPokemon cp = spawned.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                cp.EnsureSixIvsInitialized(true);
                if (hasFacility)
                {
                    cp.level = Math.Max(cp.Props.baseLevel, 15);
                    cp.friendship = 110;
                    List<int> idxList = new List<int> { 0, 1, 2, 3, 4, 5 };
                    for (int k = 0; k < 3; k++)
                    {
                        int pick = Rand.Range(0, idxList.Count);
                        cp.SetIvByIndex(idxList[pick], 31);
                        idxList.RemoveAt(pick);
                    }
                    cp.RecalcIvAverage();
                }
                else
                {
                    cp.level = Math.Max(cp.Props.baseLevel, 12);
                    cp.friendship = 75;
                }
                cp.SyncLevelGrowthHediff(spawned);
                cp.SyncLearnedAbilities(spawned, false, -1);

                GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
                if (gc != null)
                {
                    gc.RegisterCaught(pk.defName, cp.isShiny);
                }
            }

            Vector3 vp = spawned.Position.ToVector3Shifted();
            FleckMaker.ThrowLightningGlow(vp, map, 2.6f);
            FleckMaker.ThrowMetaPuff(vp, map);
            MoteMaker.ThrowText(vp, map, "化石复原·" + spawned.LabelShortCap + "!", new Color(0.55f, 0.92f, 1.0f), 2.8f);
            Find.LetterStack.ReceiveLetter(
                "远古化石复原成功：" + spawned.LabelShortCap,
                string.Format("经过基因序列重建，沉睡亿万年的【{0}】从化石中苏醒并加入了你的营地！{1}",
                    spawned.LabelShortCap,
                    hasFacility ? "\n\n（检测到营地宝可梦设施，已为其完美校准 3 项 31 满个体值且初始 Lv.15！）" : "\n\n（营地暂未建造宝可梦回复机/工坊，本次以应急序列唤醒 Lv.12 幼体。）"),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spawned),
                null, null, null, null
            );
        }
    }
}
