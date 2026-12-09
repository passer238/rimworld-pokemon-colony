using System;
using System.Collections.Generic;
using Verse;

namespace RimPoke
{
    internal enum PokemonMoveImmunity
    {
        None, Type, Protection, Fainted, Substitute, AirBalloon, Floating, Levitate, Powder, Weather,
        EarthEater, FlashFire, WellBakedBody, StormDrain, WaterAbsorb, LightningRod, MotorDrive,
        VoltAbsorb, SapSipper, Soundproof, Bulletproof, WindRider, WonderGuard, GoodAsGold
    }

    public enum PokemonHitOutcome
    {
        None,
        AbilityImmune,
        Protected,
        SubstituteAbsorbed,
        DisguiseAbsorbed,
        ShieldAbsorbed,
        Hit,
        NoDamage
    }

    public struct PokemonMoveHitResult
    {
        public PokemonHitOutcome Outcome;
        public bool AccuracyPassed;
        public bool ContactMade;
        public float NominalDamage;
        public float HealthDamage;
        public float ShieldDamage;
        public bool ProtectionReduced;

        public bool ReachedTarget
        {
            get { return this.AccuracyPassed && (this.Outcome == PokemonHitOutcome.Hit || this.Outcome == PokemonHitOutcome.NoDamage
                || this.Outcome == PokemonHitOutcome.DisguiseAbsorbed); }
        }

        public bool CanApplyTargetEffects
        {
            get { return this.ReachedTarget && !this.ProtectionReduced; }
        }

        public static PokemonMoveHitResult NoHit(float nominalDamage, PokemonHitOutcome outcome)
        {
            PokemonMoveHitResult result = new PokemonMoveHitResult();
            result.Outcome = outcome;
            result.NominalDamage = Math.Max(0f, nominalDamage);
            return result;
        }
    }

    internal struct PokemonMoveHitSummary
    {
        public float HealthDamage;
        public float SubstituteDamage;
        public int ConnectedHits;
        public int TargetEffectHits;

        public void Add(PokemonMoveHitResult hit)
        {
            this.HealthDamage += hit.HealthDamage;
            if (hit.Outcome == PokemonHitOutcome.SubstituteAbsorbed) this.SubstituteDamage += hit.ShieldDamage;
            if (hit.ReachedTarget || hit.Outcome == PokemonHitOutcome.SubstituteAbsorbed || hit.Outcome == PokemonHitOutcome.ShieldAbsorbed)
                this.ConnectedHits++;
            if (hit.CanApplyTargetEffects) this.TargetEffectHits++;
        }

        public bool RollTargetEffect(float chance)
        {
            for (int i = 0; i < this.TargetEffectHits; i++)
            {
                if (Rand.Chance(chance)) return true;
            }
            return false;
        }
    }

    internal sealed class PokemonMoveHitContext
    {
        public Thing Target;
        public Pawn Attacker;
        public string MoveType;
        public float Effectiveness;
        public IList<string> MoveTags;
        public bool IsZMove;
        public bool ProtectionReduced;
        public int HitIndex;
        public bool ContactMade;
        public float NominalDamage;
        public float ShieldDamage;
        public PokemonHitOutcome AbsorptionOutcome;

        public PokemonMoveHitResult CreateResult(float healthDamage)
        {
            PokemonMoveHitResult result = new PokemonMoveHitResult();
            result.Outcome = this.AbsorptionOutcome != PokemonHitOutcome.None
                ? this.AbsorptionOutcome
                : (healthDamage > 0f ? PokemonHitOutcome.Hit : PokemonHitOutcome.NoDamage);
            result.AccuracyPassed = true;
            result.ContactMade = this.ContactMade;
            result.NominalDamage = this.NominalDamage;
            result.HealthDamage = Math.Max(0f, healthDamage);
            result.ShieldDamage = Math.Max(0f, this.ShieldDamage);
            result.ProtectionReduced = this.ProtectionReduced;
            result.ContactMade &= result.ReachedTarget;
            return result;
        }

        public void RecordAbsorption(PokemonHitOutcome outcome, float shieldDamage)
        {
            if (this.AbsorptionOutcome == PokemonHitOutcome.None)
            {
                this.AbsorptionOutcome = outcome;
            }
            this.ShieldDamage += Math.Max(0f, shieldDamage);
        }

        public void RecordShieldDamage(float shieldDamage)
        {
            this.ShieldDamage += Math.Max(0f, shieldDamage);
        }
    }
}
