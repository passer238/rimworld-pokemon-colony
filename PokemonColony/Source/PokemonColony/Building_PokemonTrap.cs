using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public class Building_PokemonTrap : Building_Trap
    {
        protected override void SpringSub(Pawn p)
        {
            if (p == null || !this.Spawned || this.Map == null)
            {
                return;
            }
            Map map = this.Map;
            IntVec3 pos = this.Position;
            Vector3 vpos = pos.ToVector3Shifted();
            string defName = this.def.defName;

            if (defName == "PKC_ThunderPost")
            {
                DamageInfo dinfo = new DamageInfo(DamageDefOf.ElectricalBurn, 24f, 0.35f, -1f, this, null, null, DamageInfo.SourceCategory.ThingOrUnknown, null, true, true, QualityCategory.Normal, true, false);
                p.TakeDamage(dinfo);
                DamageInfo stunInfo = new DamageInfo(DamageDefOf.Stun, 12f, 0f, -1f, this, null, null, DamageInfo.SourceCategory.ThingOrUnknown, null, true, false, QualityCategory.Normal, true, false);
                p.TakeDamage(stunInfo);
                if (!p.Dead && PokemonDefOf.PKC_Paralysis != null && p.health != null && p.health.hediffSet != null)
                {
                    p.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_Paralysis, p, null), null, null, null);
                }
                FleckMaker.ThrowLightningGlow(vpos, map, 1.8f);
                FleckMaker.ThrowMicroSparks(vpos, map);
            }
            else if (defName == "PKC_StealthRocks")
            {
                DamageInfo dinfo = new DamageInfo(DamageDefOf.Cut, 42f, 0.50f, -1f, this, null, null, DamageInfo.SourceCategory.ThingOrUnknown, null, true, true, QualityCategory.Normal, true, false);
                p.TakeDamage(dinfo);
                FleckMaker.ThrowDustPuff(pos, map, 1.6f);
            }
            else if (defName == "PKC_SporeLantern")
            {
                FleckMaker.ThrowDustPuffThick(vpos, map, 2.4f, new Color(0.55f, 0.85f, 0.45f));
                if (PokemonDefOf.PKC_SporeSleep != null)
                {
                    foreach (IntVec3 cell in GenRadial.RadialCellsAround(pos, 2.8f, true))
                    {
                        if (!cell.InBounds(map))
                        {
                            continue;
                        }
                        List<Thing> things = cell.GetThingList(map);
                        for (int i = 0; i < things.Count; i++)
                        {
                            Pawn victim = things[i] as Pawn;
                            if (victim == null || victim.Dead || victim.Faction == Faction.OfPlayer)
                            {
                                continue;
                            }
                            if (victim.health != null && victim.health.hediffSet != null)
                            {
                                victim.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SporeSleep, victim, null), null, null, null);
                            }
                        }
                    }
                }
            }
        }
    }
}
