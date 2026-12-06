using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PokemonColony
{
    public class CompProperties_PokemonIncubator : CompProperties
    {
        public float radius = 8f;
        public int boostTicks = 120;

        public CompProperties_PokemonIncubator()
        {
            this.compClass = typeof(CompPokemonIncubator);
        }
    }

    // 通电孵蛋器：定期为附近地面的宝可梦蛋加速孵化。
    public class CompPokemonIncubator : ThingComp
    {
        public bool hasNearbyEggs = false;

        public CompProperties_PokemonIncubator Props
        {
            get { return (CompProperties_PokemonIncubator)this.props; }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!this.parent.IsHashIntervalTick(250)) return;
            if (this.parent.Map == null || this.parent.Destroyed) return;
            CompPowerTrader power = this.parent.GetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
            {
                this.hasNearbyEggs = false;
                return;
            }
            float r2 = this.Props.radius * this.Props.radius;
            List<Thing> things = this.parent.Map.listerThings.AllThings;
            bool foundEgg = false;
            for (int i = 0; i < things.Count; i++)
            {
                Thing_PokemonEgg egg = things[i] as Thing_PokemonEgg;
                if (egg == null || egg.Destroyed || !egg.Spawned) continue;
                if ((egg.Position - this.parent.Position).LengthHorizontalSquared > r2) continue;
                egg.AccelerateHatch(this.Props.boostTicks);
                foundEgg = true;
            }
            this.hasNearbyEggs = foundEgg;
        }
    }
}