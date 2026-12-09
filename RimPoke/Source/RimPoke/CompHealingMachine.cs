using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class CompProperties_HealingMachine : CompProperties
    {
        public float radius = 9.0f;
        public int cooldownTicks = 1500;

        public CompProperties_HealingMachine()
        {
            this.compClass = typeof(CompHealingMachine);
        }
    }

    public class CompHealingMachine : ThingComp
    {
        private int readyTick = 0;
        private float lastHealRealtime = -999f;

        public CompProperties_HealingMachine Props
        {
            get { return (CompProperties_HealingMachine)this.props; }
        }

        public float LastHealRealtime
        {
            get { return this.lastHealRealtime; }
        }

        public bool IsCoolingDown
        {
            get { return Find.TickManager != null && Find.TickManager.TicksGame < this.readyTick; }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.readyTick, "pkcHealMachineReady", 0, false);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (!this.parent.Spawned || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            CompPowerTrader power = this.parent.TryGetComp<CompPowerTrader>();
            bool powered = power == null || power.PowerOn;
            int now = Find.TickManager.TicksGame;

            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display("宝可梦全队恢复");
            cmd.defaultDesc = PKC_L10n.Display("宝可梦中心经典治愈机！通电状态下立即为周围 9 格内的所有己方宝可梦（含濒死个体及精灵球内的伙伴）满血疗伤、解除全部异常并重置招式冷却！");
            cmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/HealMachineIcon", false);
            if (!powered)
            {
                PKC_UI.Disable(cmd, "需要接入电力才能启动回复舱。");
            }
            else if (now < this.readyTick)
            {
                float secs = (this.readyTick - now) / 60f;
                PKC_UI.Disable(cmd, string.Format("能量充能中（还需 {0:F0} 秒）。", secs));
            }
            cmd.action = delegate
            {
                this.ExecuteHealingWave();
            };
            yield return cmd;
        }

        private void ExecuteHealingWave()
        {
            Map map = this.parent.Map;
            if (map == null)
            {
                return;
            }
            int healedCount = 0;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(this.parent.Position, this.Props.radius, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn p = things[i] as Pawn;
                    if (p != null && !p.Dead && p.Faction == Faction.OfPlayer)
                    {
                        CompPokemon cp = p.TryGetComp<CompPokemon>();
                        if (cp != null)
                        {
                            CompPokemon.FullRestorePawn(p);
                            cp.AddFriendship(6);
                            cp.TriggerJoyAnim(0.60f);
                            PokemonVfxHelper.SpawnHealHeartVisual(map, p.DrawPos);
                            FleckMaker.ThrowLightningGlow(p.Position.ToVector3Shifted(), map, 1.35f);
                            healedCount++;
                        }
                        continue;
                    }
                    Thing_FilledPokeBall ball = things[i] as Thing_FilledPokeBall;
                    if (ball != null && ball.HealContainedPawn())
                    {
                        FleckMaker.ThrowLightningGlow(ball.Position.ToVector3Shifted(), map, 1.0f);
                        healedCount++;
                    }
                }
            }

            this.readyTick = Find.TickManager.TicksGame + this.Props.cooldownTicks;
            this.lastHealRealtime = Time.realtimeSinceStartup;
            Vector3 vpos = this.parent.Position.ToVector3Shifted();
            PokemonVfxHelper.SpawnShockwaveRing(map, vpos, new Color(1.0f, 0.72f, 0.88f), this.Props.radius, 28);
            FleckMaker.ThrowLightningGlow(vpos, map, 2.5f);
            FleckMaker.ThrowDustPuffThick(vpos, map, 2.2f, new Color(1.0f, 0.72f, 0.85f));
            PokemonAudio.PlaySfx("HealJingle", map, this.parent.Position);
            PKC_UI.Message(
                string.Format("回复完成！宝可梦中心回复机治愈了 {0} 只己方伙伴（外伤/异常/濒死与招式冷却全数恢复）。", healedCount),
                this.parent,
                MessageTypeDefOf.PositiveEvent,
                false
            );
        }
    }
}
