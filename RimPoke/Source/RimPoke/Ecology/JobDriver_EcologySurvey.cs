using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimPoke
{
    public class WorkGiver_EcologySurvey : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest { get { return ThingRequest.ForDef(PokemonEcologyDefOf.PKC_EcologyStation); } }
        public override PathEndMode PathEndMode { get { return PathEndMode.InteractionCell; } }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !PokemonEcologyDirector.Home(pawn.Map) || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)
                || StatDefOf.ResearchSpeed.Worker.IsDisabledFor(pawn) || PokemonSurveyService.NextResearch(pawn.Map) == null;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing thing, bool forced = false)
        {
            return thing.Faction == Faction.OfPlayer && !thing.IsForbidden(pawn) && !this.ShouldSkip(pawn, forced)
                && pawn.CanReserve(thing, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing thing, bool forced = false)
        {
            return JobMaker.MakeJob(PokemonEcologyDefOf.PKC_EcologySurveyWork, thing);
        }
    }

    public class JobDriver_EcologySurvey : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return this.pawn.Reserve(this.job.targetA, this.job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil work = ToilMaker.MakeToil("EcologySurvey");
            work.defaultCompleteMode = ToilCompleteMode.Never;
            work.activeSkill = () => SkillDefOf.Intellectual;
            work.tickAction = () =>
            {
                if (StatDefOf.ResearchSpeed.Worker.IsDisabledFor(this.pawn))
                {
                    this.EndJobWith(JobCondition.Incompletable);
                    return;
                }
                var mission = PokemonSurveyService.NextResearch(this.Map);
                if (mission == null)
                {
                    this.EndJobWith(JobCondition.Succeeded);
                    return;
                }
                this.pawn.rotationTracker.FaceTarget(this.job.targetA);
                float speed = Mathf.Max(0.1f, this.pawn.GetStatValue(StatDefOf.ResearchSpeed));
                mission.workRemaining = Mathf.Max(0f, mission.workRemaining - speed);
                if (this.pawn.skills != null) this.pawn.skills.Learn(SkillDefOf.Intellectual, 0.03f);
            };
            yield return work;
        }
    }
}
