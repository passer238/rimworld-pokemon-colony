using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class CompProperties_MuseumDecor : CompProperties
    {
        public string decorKind = "cabinet";

        public CompProperties_MuseumDecor()
        {
            this.compClass = typeof(CompMuseumDecor);
        }
    }

    public class CompMuseumDecor : ThingComp
    {
        public CompProperties_MuseumDecor Props
        {
            get { return (CompProperties_MuseumDecor)this.props; }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || PokemonDefOf.PKC_Thought_VisitedMuseum == null)
            {
                return;
            }
            Map map = this.parent.Map;
            float rad = string.Equals(this.Props.decorKind, "monument", StringComparison.Ordinal) ? 10f : 8f;
            float radSq = rad * rad;
            IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            if (colonists == null) return;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c == null || c.Dead || c.Downed) continue;
                if (c.Position.DistanceToSquared(this.parent.Position) <= radSq
                    && c.needs != null && c.needs.mood != null
                    && c.needs.mood.thoughts != null && c.needs.mood.thoughts.memories != null)
                {
                    c.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_VisitedMuseum, null, null);
                }
            }
        }

        public override string CompInspectStringExtra()
        {
            GameComponent_RimPoke gc = GameComponent_RimPoke.Instance;
            if (gc == null) return "";
            int caught = gc.caughtSpecies != null ? gc.caughtSpecies.Count : 0;
            int shiny = gc.shinyCaughtSpecies != null ? gc.shinyCaughtSpecies.Count : 0;
            int gyms = gc.clearedLeagueStages != null ? gc.clearedLeagueStages.Count : 0;
            return PKC_L10n.Display(string.Format("荣誉记录：图鉴 {0}/1025（★闪光 {1}）｜已征服联盟关卡 {2} 关", caught, shiny, gyms));
        }
    }

    public class CompProperties_PokemonPlayground : CompProperties
    {
        public CompProperties_PokemonPlayground()
        {
            this.compClass = typeof(CompPokemonPlayground);
        }
    }

    public class CompPokemonPlayground : ThingComp
    {
        private int nextPlayTick = 0;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<int>(ref this.nextPlayTick, "pkcPlaygroundNextTick", 0, false);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            int now = Find.TickManager.TicksGame;
            bool ready = now >= this.nextPlayTick;
            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display(ready ? "伴侣嬉戏时光（+亲密/+心情）" : string.Format("嬉戏休息({0:0.0}h)", (this.nextPlayTick - now) / 2500f));
            cmd.defaultDesc = PKC_L10n.Display("呼唤周围 8 格内的伙伴与殖民者一同在秋千架嬉戏！使周边己方宝可梦亲密度 +6，并回复殖民者 25% 娱乐值与触发正向互动心情！");
            cmd.icon = ContentFinder<Texture2D>.Get("Things/Building/RimPoke/PokemonPlayground", false);
            cmd.Disabled = !ready;
            cmd.action = delegate
            {
                this.TriggerPlaytime();
            };
            yield return cmd;
        }

        private void TriggerPlaytime()
        {
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null) return;
            Map map = this.parent.Map;
            IntVec3 pos = this.parent.Position;
            this.nextPlayTick = Find.TickManager.TicksGame + 5000;

            int pokeCount = 0;
            int humanCount = 0;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, 8.5f, true))
            {
                if (!c.InBounds(map)) continue;
                List<Thing> tl = c.GetThingList(map);
                for (int i = 0; i < tl.Count; i++)
                {
                    Pawn p = tl[i] as Pawn;
                    if (p == null || p.Dead || p.Downed || !p.Spawned || p.Faction != Faction.OfPlayer) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp != null)
                    {
                        cp.AddFriendship(6);
                        cp.TriggerJoyAnim(0.60f);
                        PokemonVfxHelper.SpawnHealHeartVisual(map, p.DrawPos);
                        PKC_UI.ThrowText(p.Position.ToVector3Shifted(), map, "好感度 +6!", new Color(1.0f, 0.72f, 0.85f), 2.1f);
                        pokeCount++;
                    }
                    else if (p.RaceProps != null && p.RaceProps.Humanlike)
                    {
                        if (p.needs != null && p.needs.joy != null)
                        {
                            p.needs.joy.CurLevel = Mathf.Min(p.needs.joy.MaxLevel, p.needs.joy.CurLevel + 0.25f);
                        }
                        if (PokemonDefOf.PKC_Thought_PettedPokemon != null && p.needs != null && p.needs.mood != null
                            && p.needs.mood.thoughts != null && p.needs.mood.thoughts.memories != null)
                        {
                            p.needs.mood.thoughts.memories.TryGainMemory(PokemonDefOf.PKC_Thought_PettedPokemon, null, null);
                        }
                        humanCount++;
                    }
                }
            }

            FleckMaker.ThrowLightningGlow(pos.ToVector3Shifted(), map, 2.2f);
            PokemonVfxHelper.SpawnShockwaveRing(map, pos.ToVector3Shifted(), new Color(1.0f, 0.78f, 0.88f), 2.4f, 24);
            PokemonAudio.PlaySfx("HealJingle", map, pos);
            PKC_UI.Message(
                string.Format("欢乐嬉戏时光！附近 {0} 只宝可梦伙伴亲密度提升、{1} 名殖民者心旷神怡。", pokeCount, humanCount),
                new TargetInfo(pos, map, false), MessageTypeDefOf.PositiveEvent, false
            );
        }
    }

    public static class PokemonSpecialFormHelper
    {
        private class FormSpec
        {
            public string formId;
            public string label;
            public string type1;
            public string type2;
            public float phyAtkMult;
            public float spAtkMult;
            public float defMult;
            public string signatureMove;

            public FormSpec(string formId, string label, string type1, string type2, float phyAtkMult, float spAtkMult, float defMult, string signatureMove)
            {
                this.formId = formId;
                this.label = label;
                this.type1 = type1;
                this.type2 = type2;
                this.phyAtkMult = phyAtkMult;
                this.spAtkMult = spAtkMult;
                this.defMult = defMult;
                this.signatureMove = signatureMove;
            }
        }

        private static readonly FormSpec[] AllForms = new FormSpec[]
        {
            new FormSpec("rotom_heat", "加热洛托姆（微波炉）", "电", "火", 1.15f, 1.22f, 1.16f, "PKC_Ab_Overheat"),
            new FormSpec("rotom_wash", "清洗洛托姆（洗衣机）", "电", "水", 1.15f, 1.22f, 1.18f, "PKC_Ab_HydroPump"),
            new FormSpec("rotom_frost", "结冰洛托姆（电冰箱）", "电", "冰", 1.15f, 1.22f, 1.16f, "PKC_Ab_Blizzard"),
            new FormSpec("rotom_fan", "旋转洛托姆（电风扇）", "电", "飞行", 1.15f, 1.22f, 1.16f, "PKC_Ab_AirSlash"),
            new FormSpec("rotom_mow", "切割洛托姆（割草机）", "电", "草", 1.15f, 1.22f, 1.16f, "PKC_Ab_LeafStorm"),
            new FormSpec("deoxys_attack", "代欧奇希斯·攻击形态", "超能力", "", 1.45f, 1.45f, 0.65f, "PKC_Ab_PsychoBoost"),
            new FormSpec("deoxys_defense", "代欧奇希斯·防御形态", "超能力", "", 0.78f, 0.78f, 1.55f, "PKC_Ab_IronDefense"),
            new FormSpec("deoxys_speed", "代欧奇希斯·速度形态", "超能力", "", 1.08f, 1.08f, 1.05f, "PKC_Ab_ExtremeSpeed"),
            new FormSpec("shaymin_sky", "谢米·天空形态", "草", "飞行", 1.15f, 1.25f, 0.96f, "PKC_Ab_AirSlash"),
            new FormSpec("giratina_origin", "骑拉帝纳·起源形态", "幽灵", "龙", 1.20f, 1.20f, 0.94f, "PKC_Ab_ShadowForce"),
            new FormSpec("hoopa_unbound", "解放胡帕", "超能力", "恶", 1.38f, 1.38f, 1.05f, "PKC_Ab_DarkPulse"),
            new FormSpec("meloetta_pirouette", "美洛耶塔·舞步形态", "一般", "格斗", 1.32f, 0.90f, 1.05f, "PKC_Ab_CloseCombat")
        };

        private static FormSpec FindSpec(string formId)
        {
            if (string.IsNullOrEmpty(formId) || formId == "normal") return null;
            for (int i = 0; i < AllForms.Length; i++)
            {
                if (string.Equals(AllForms[i].formId, formId, StringComparison.Ordinal))
                {
                    return AllForms[i];
                }
            }
            return null;
        }

        public static string GetFormLabel(string formId)
        {
            if (string.IsNullOrEmpty(formId) || formId == "normal") return "通常形态";
            FormSpec s = FindSpec(formId);
            if (s != null) return s.label;
            ExtendedFormSpec ext = PokemonFusionAndFormsHelper.FindExtendedSpec(formId);
            return ext != null ? ext.label : formId;
        }

        public static bool TryGetFormTypes(string formId, out string t1, out string t2)
        {
            FormSpec s = FindSpec(formId);
            if (s != null)
            {
                t1 = s.type1;
                t2 = s.type2 ?? "";
                return true;
            }
            ExtendedFormSpec ext = PokemonFusionAndFormsHelper.FindExtendedSpec(formId);
            if (ext != null && !string.IsNullOrEmpty(ext.type1))
            {
                t1 = ext.type1;
                t2 = ext.type2 ?? "";
                return true;
            }
            t1 = "";
            t2 = "";
            return false;
        }

        public static float GetFormAtkMultiplier(string formId, bool isPhysical)
        {
            FormSpec s = FindSpec(formId);
            if (s != null) return isPhysical ? s.phyAtkMult : s.spAtkMult;
            ExtendedFormSpec ext = PokemonFusionAndFormsHelper.FindExtendedSpec(formId);
            if (ext != null) return isPhysical ? ext.phyAtkMult : ext.spAtkMult;
            return 1.0f;
        }

        public static float GetFormDefMultiplier(string formId)
        {
            FormSpec s = FindSpec(formId);
            if (s != null) return s.defMult;
            ExtendedFormSpec ext = PokemonFusionAndFormsHelper.FindExtendedSpec(formId);
            if (ext != null) return ext.defMult;
            return 1.0f;
        }

        public static string[] GetFormIdsForSpecies(string speciesKey)
        {
            if (speciesKey == "rotom")
            {
                return new string[] { "normal", "rotom_heat", "rotom_wash", "rotom_frost", "rotom_fan", "rotom_mow" };
            }
            if (speciesKey == "deoxys")
            {
                return new string[] { "normal", "deoxys_attack", "deoxys_defense", "deoxys_speed" };
            }
            if (speciesKey == "shaymin")
            {
                return new string[] { "normal", "shaymin_sky" };
            }
            if (speciesKey == "giratina")
            {
                return new string[] { "normal", "giratina_origin" };
            }
            if (speciesKey == "hoopa")
            {
                return new string[] { "normal", "hoopa_unbound" };
            }
            if (speciesKey == "meloetta")
            {
                return new string[] { "normal", "meloetta_pirouette" };
            }
            return PokemonFusionAndFormsHelper.GetExtendedFormIdsForSpecies(speciesKey);
        }

        public static void ApplyFormChange(Pawn pawn, CompPokemon cp, string formId)
        {
            if (pawn == null || cp == null) return;
            cp.activeSpecialForm = (formId == "normal") ? "" : (formId ?? "");

            FormSpec s = FindSpec(cp.activeSpecialForm);
            string learnedMsg = "";
            if (s != null && !string.IsNullOrEmpty(s.signatureMove) && pawn.abilities != null)
            {
                AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(s.signatureMove, false);
                if (ad != null)
                {
                    if (!cp.learnedTmAbilities.Contains(s.signatureMove))
                    {
                        cp.learnedTmAbilities.Add(s.signatureMove);
                    }
                    if (pawn.abilities.GetAbility(ad, false) == null)
                    {
                        pawn.abilities.GainAbility(ad);
                        learnedMsg = string.Format("，并立即领悟招牌招式【{0}】", ad.label);
                    }
                }
            }
            else
            {
                PokemonFusionAndFormsHelper.GrantFormSignatureMoves(pawn, cp, cp.activeSpecialForm, out learnedMsg);
            }
            if (cp.activeSpecialForm == "deoxys_speed" && PokemonDefOf.PKC_SpeedUp != null
                && pawn.health != null && pawn.health.hediffSet != null
                && pawn.health.hediffSet.GetFirstHediffOfDef(PokemonDefOf.PKC_SpeedUp) == null)
            {
                pawn.health.AddHediff(HediffMaker.MakeHediff(PokemonDefOf.PKC_SpeedUp, pawn, null), null, null, null);
            }
            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }

            if (pawn.Spawned && pawn.Map != null)
            {
                Vector3 vp = pawn.Position.ToVector3Shifted();
                PokemonVfxHelper.SpawnAwakeningBurst(pawn.Map, vp, new Color(0.55f, 0.92f, 1.0f), 1.25f);
                FleckMaker.ThrowLightningGlow(vp, pawn.Map, 2.5f);
                FleckMaker.ThrowMetaPuff(vp, pawn.Map);
                PKC_UI.ThrowText(vp, pawn.Map, string.Format("形态转换·{0}!", GetFormLabel(cp.activeSpecialForm)), new Color(0.55f, 0.92f, 1.0f), 2.6f);
            }
            PKC_UI.Message(
                string.Format("{0} 已切换为【{1}】{2}！", pawn.LabelShortCap, GetFormLabel(cp.activeSpecialForm), learnedMsg),
                pawn, MessageTypeDefOf.PositiveEvent, true
            );
        }
    }

    public class CompProperties_FormChanger : CompProperties
    {
        public string changerKind = "rotom";

        public CompProperties_FormChanger()
        {
            this.compClass = typeof(CompFormChanger);
        }
    }

    public class CompFormChanger : ThingComp
    {
        public CompProperties_FormChanger Props
        {
            get { return (CompProperties_FormChanger)this.props; }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }
            if (this.parent == null || !this.parent.Spawned || this.parent.Map == null || this.parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            bool isRotom = string.Equals(this.Props.changerKind, "rotom", StringComparison.Ordinal);
            Command_Action cmd = new Command_Action();
            cmd.defaultLabel = PKC_L10n.Display(isRotom ? "切换洛托姆家电形态" : "全形态调谐 / 传说合体");
            cmd.defaultDesc = PKC_L10n.Display(isRotom
                ? "扫描地图中已收服的洛托姆，自由附身至微波炉/洗衣机/电冰箱/电风扇/割草机或还原通常形态。"
                : "扫描地图中已收服的传说神兽、幻兽及可换装伙伴，自由调谐全部专属形态（含阿尔宙斯18石板、银伴战兽18记忆、四云神、基格尔德、武道熊师、花舞鸟、多丽米亚、换装皮卡丘等），并支持酋雷姆/奈克洛兹玛/蕾冠王无损合体与分离！");
            cmd.icon = ContentFinder<Texture2D>.Get(
                isRotom ? "Things/Building/RimPoke/RotomApplianceRack" : "Things/Building/RimPoke/MythicFormAltar",
                false
            );
            cmd.action = delegate
            {
                this.OpenTargetSelectMenu(isRotom);
            };
            yield return cmd;

            if (!isRotom)
            {
                Command_Action fuseCmd = new Command_Action();
                fuseCmd.defaultLabel = PKC_L10n.Display("传说无损合体 / 分离");
                fuseCmd.defaultDesc = PKC_L10n.Display("执行或解除 6 种正式双宝可梦合体（焰白/暗黑酋雷姆、黄昏之鬃/拂晓之翼奈克洛兹玛、骑白马/黑马蕾冠王），副体完好无损随时归队。");
                fuseCmd.icon = ContentFinder<Texture2D>.Get("Things/Item/RimPoke/DNASplicers", false);
                fuseCmd.action = delegate
                {
                    PokemonFusionAndFormsHelper.OpenFusionMenu(this.parent.Map, "");
                };
                yield return fuseCmd;
            }
        }

        private void OpenTargetSelectMenu(bool isRotom)
        {
            Map map = this.parent.Map;
            if (map == null) return;
            IReadOnlyList<Pawn> spawned = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            List<FloatMenuOption> opts = new List<FloatMenuOption>();

            if (spawned != null)
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    Pawn p = spawned[i];
                    if (p == null || p.Dead) continue;
                    CompPokemon cp = p.TryGetComp<CompPokemon>();
                    if (cp == null) continue;
                    string spk = cp.Props.speciesKey ?? "";
                    bool match = isRotom
                        ? (spk == "rotom")
                        : PokemonFusionAndFormsHelper.CanBeManuallySwitchedAtAltar(spk);
                    if (!match) continue;

                    Pawn pickedPawn = p;
                    CompPokemon pickedComp = cp;
                    string curLabel = PokemonSpecialFormHelper.GetFormLabel(cp.activeSpecialForm);
                    if (spk == "kyurem" || spk == "necrozma" || spk == "calyrex")
                    {
                        opts.Add(new FloatMenuOption(string.Format("{0}（当前：{1} → 合体/分离）", p.LabelShortCap, curLabel), delegate
                        {
                            PokemonFusionAndFormsHelper.OpenFusionMenu(map, spk);
                        }));
                        continue;
                    }
                    opts.Add(new FloatMenuOption(string.Format("{0}（当前：{1}）", p.LabelShortCap, curLabel), delegate
                    {
                        this.OpenFormSelectMenu(pickedPawn, pickedComp);
                    }));
                }
            }

            if (opts.Count == 0)
            {
                PKC_UI.Message(
                    isRotom ? "当前地图没有已释放的己方【洛托姆】。" : "当前地图没有已释放的可调谐专属形态己方宝可梦。",
                    MessageTypeDefOf.RejectInput, false
                );
                return;
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }

        private void OpenFormSelectMenu(Pawn pawn, CompPokemon cp)
        {
            string spk = cp.Props.speciesKey ?? "";
            string[] forms = PokemonSpecialFormHelper.GetFormIdsForSpecies(spk);
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < forms.Length; i++)
            {
                string fid = forms[i];
                string lbl = PokemonSpecialFormHelper.GetFormLabel(fid);
                opts.Add(new FloatMenuOption("切换至：" + lbl, delegate
                {
                    PokemonSpecialFormHelper.ApplyFormChange(pawn, cp, fid);
                }));
            }
            if (opts.Count > 0)
            {
                Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
            }
        }
    }
}
