using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    internal static class PokemonMoveDialogUtil
    {
        public static CompProperties_AbilityPokemonMove FindMoveProps(AbilityDef ad)
        {
            if (ad == null || ad.comps == null)
            {
                return null;
            }
            for (int i = 0; i < ad.comps.Count; i++)
            {
                CompProperties_AbilityPokemonMove mp = ad.comps[i] as CompProperties_AbilityPokemonMove;
                if (mp != null)
                {
                    return mp;
                }
            }
            return null;
        }
    }

    public class Dialog_LearnPokemonTM : Window
    {
        private readonly Pawn targetPawn;
        private readonly IntVec3 refundPos;
        private readonly Map refundMap;
        private Vector2 scroll = Vector2.zero;
        private bool consumedSuccess = false;
        private string searchQuery = "";
        private string typeFilter = "全部";

        private static readonly string[] TypeFilters = new string[]
        {
            "全部", "一般", "火", "水", "电", "草", "冰", "格斗", "毒", "地面",
            "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        public Dialog_LearnPokemonTM(Pawn targetPawn, Map map, IntVec3 pos)
        {
            this.targetPawn = targetPawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(820f, 620f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_MoveTM != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_MoveTM, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消传授，招式学习器已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            if (this.targetPawn.abilities == null)
            {
                this.targetPawn.abilities = new Pawn_AbilityTracker(this.targetPawn);
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("招式学习器传授：{0}（已掌握 {1} 项原生技能｜按本物种官方可学 TM 列表筛选）",
                    this.targetPawn.LabelShortCap, this.targetPawn.abilities.AllAbilitiesForReading.Count));
            Text.Font = GameFont.Small;

            float y = inRect.y + 38f;
            if (comp.movePowerTier < 5)
            {
                if (PKC_UI.ButtonText(new Rect(inRect.x, y, inRect.width, 32f),
                    string.Format("【通用选项】全面淬炼招式威力 +1 阶（当前 +{0}/5 阶，所有技能伤害额外 +14%）", comp.movePowerTier),
                    true, true, true, null))
                {
                    comp.movePowerTier++;
                    comp.AddFriendship(20);
                    comp.AddExperience(80, true);
                    this.consumedSuccess = true;
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.5f);
                    }
                    PKC_UI.Message(string.Format("{0} 淬炼了全体技能，招式强化阶数提升至 +{1}！", this.targetPawn.LabelShortCap, comp.movePowerTier),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                    this.Close(true);
                    return;
                }
                y += 38f;
            }

            // 搜索与属性筛选栏
            PKC_UI.Label(new Rect(inRect.x, y, 64f, 24f), "搜索招式:");
            this.searchQuery = Widgets.TextField(new Rect(inRect.x + 68f, y, 190f, 26f), this.searchQuery ?? "");
            if (PKC_UI.ButtonText(new Rect(inRect.x + 266f, y, 145f, 26f), "属性筛选：" + this.typeFilter, true, true, true, null))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                for (int ti = 0; ti < TypeFilters.Length; ti++)
                {
                    string picked = TypeFilters[ti];
                    opts.Add(new FloatMenuOption(picked, delegate { this.typeFilter = picked; }));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
            }

            List<AbilityDef> allEligible = PokemonAbilityLearnset.GetEligibleTmAbilityDefs(comp.Props);
            List<AbilityDef> filtered = new List<AbilityDef>();
            string q = (this.searchQuery ?? "").Trim();
            for (int i = 0; i < allEligible.Count; i++)
            {
                AbilityDef ad = allEligible[i];
                if (ad == null) continue;
                CompProperties_AbilityPokemonMove cp = PokemonMoveDialogUtil.FindMoveProps(ad);
                if (this.typeFilter != "全部")
                {
                    string mt = cp != null ? cp.moveType : "";
                    if (!string.Equals(mt, this.typeFilter, StringComparison.Ordinal))
                    {
                        continue;
                    }
                }
                if (!string.IsNullOrEmpty(q))
                {
                    bool hitLabel = ad.label != null && ad.label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hitDesc = ad.description != null && ad.description.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hitLabel && !hitDesc)
                    {
                        continue;
                    }
                }
                filtered.Add(ad);
            }

            PKC_UI.Label(new Rect(inRect.x + 422f, y + 3f, inRect.width - 422f, 24f),
                string.Format("官方兼容 TM：共 {0} 招（筛选显示 {1} 招）", allEligible.Count, filtered.Count));
            y += 32f;

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
            if (filtered.Count == 0)
            {
                PKC_UI.Label(listRect, allEligible.Count == 0
                    ? "该宝可梦按官方图鉴设定没有可兼容学习的招式学习器（如鲤鱼王、未知图腾等特殊物种）。您仍可点击上方【淬炼招式威力】提升技能伤害。"
                    : "没有符合当前筛选条件的可学招式，请清空搜索关键词或切换属性筛选。");
                return;
            }

            float rowH = 48f;
            Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, filtered.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

            for (int i = 0; i < filtered.Count; i++)
            {
                AbilityDef ad = filtered[i];
                bool alreadyKnown = this.targetPawn.abilities.GetAbility(ad, false) != null;
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                if (ad.uiIcon != null)
                {
                    GUI.DrawTexture(new Rect(r.x + 6f, r.y + 6f, 32f, 32f), ad.uiIcon, ScaleMode.ScaleToFit);
                }

                PKC_UI.Label(new Rect(r.x + 44f, r.y + 3f, r.width - 140f, 22f), ad.label);
                GUI.color = new Color(0.76f, 0.82f, 0.90f);
                PKC_UI.Label(new Rect(r.x + 44f, r.y + 23f, r.width - 140f, 20f), ad.description);
                GUI.color = Color.white;

                if (alreadyKnown)
                {
                    GUI.color = new Color(0.55f, 0.78f, 0.55f);
                    PKC_UI.Label(new Rect(r.xMax - 82f, r.y + 12f, 76f, 24f), "已掌握");
                    GUI.color = Color.white;
                }
                else if (PKC_UI.ButtonText(new Rect(r.xMax - 88f, r.y + 8f, 80f, 28f), "学习招式", true, true, true, null))
                {
                    this.targetPawn.abilities.GainAbility(ad);
                    if (!comp.learnedTmAbilities.Contains(ad.defName))
                    {
                        comp.learnedTmAbilities.Add(ad.defName);
                    }
                    comp.AddFriendship(20);
                    comp.AddExperience(80, true);
                    this.consumedSuccess = true;
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.8f);
                    }
                    PKC_UI.Message(string.Format("传授成功！{0} 学会了原生技能【{1}】！", this.targetPawn.LabelShortCap, ad.label),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, true);
                    Widgets.EndScrollView();
                    this.Close(true);
                    return;
                }
            }
            Widgets.EndScrollView();
        }
    }

    public class Dialog_MoveRelearner : Window
    {
        private readonly Pawn targetPawn;
        private readonly IntVec3 refundPos;
        private readonly Map refundMap;
        private Vector2 scroll = Vector2.zero;
        private bool consumedSuccess = false;
        private string searchQuery = "";

        public Dialog_MoveRelearner(Pawn targetPawn, Map map, IntVec3 pos)
        {
            this.targetPawn = targetPawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(820f, 620f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_HeartScale != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_HeartScale, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消回忆，心之鳞片已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            if (this.targetPawn.abilities == null)
            {
                this.targetPawn.abilities = new Pawn_AbilityTracker(this.targetPawn);
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("心之鳞片·招式回忆：{0}（Lv.{1}｜可补学回忆技、进化技及前进化形态漏学招式）",
                    this.targetPawn.LabelShortCap, comp.EffectiveLevel));
            Text.Font = GameFont.Small;

            float y = inRect.y + 38f;
            if (PKC_UI.ButtonText(new Rect(inRect.x, y, inRect.width, 32f),
                "【通用选项】重置全部招式与专属技能冷却，并提升大量亲密度与经验值",
                true, true, true, null))
            {
                comp.nextMoveTick = 0;
                comp.nextSpecialTick = 0;
                List<Ability> abs = this.targetPawn.abilities.AllAbilitiesForReading;
                for (int i = 0; i < abs.Count; i++)
                {
                    if (abs[i] != null) abs[i].ResetCooldown();
                }
                comp.AddFriendship(35);
                comp.AddExperience(120, true);
                this.consumedSuccess = true;
                if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                {
                    FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.6f);
                }
                PKC_UI.Message(string.Format("{0} 沐浴了心之鳞片光辉，全部招式冷却已重置！", this.targetPawn.LabelShortCap),
                    this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                this.Close(true);
                return;
            }
            y += 38f;

            PKC_UI.Label(new Rect(inRect.x, y + 3f, 64f, 24f), "搜索回忆:");
            this.searchQuery = Widgets.TextField(new Rect(inRect.x + 68f, y, 220f, 26f), this.searchQuery ?? "");

            List<PokemonRelearnCandidate> allCandidates = PokemonLearnsetCatalog.GetRelearnableCandidates(this.targetPawn, comp);
            List<PokemonRelearnCandidate> filtered = new List<PokemonRelearnCandidate>();
            string q = (this.searchQuery ?? "").Trim();
            for (int i = 0; i < allCandidates.Count; i++)
            {
                PokemonRelearnCandidate c = allCandidates[i];
                if (string.IsNullOrEmpty(q)
                    || (c.abilityDef.label != null && c.abilityDef.label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (c.sourceTag != null && c.sourceTag.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    filtered.Add(c);
                }
            }

            PKC_UI.Label(new Rect(inRect.x + 300f, y + 3f, inRect.width - 300f, 24f),
                string.Format("可回忆 / 补学招式：{0} 项（已保留无限招式池，不会忘却旧招）", filtered.Count));
            y += 32f;

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
            if (filtered.Count == 0)
            {
                PKC_UI.Label(listRect, "当前没有待补学或可回忆的前形态/回忆招式，您可点击上方【重置全部招式冷却】直接使用鳞片效果。");
                return;
            }

            float rowH = 50f;
            Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, filtered.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

            for (int i = 0; i < filtered.Count; i++)
            {
                PokemonRelearnCandidate cand = filtered[i];
                AbilityDef ad = cand.abilityDef;
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                if (ad.uiIcon != null)
                {
                    GUI.DrawTexture(new Rect(r.x + 6f, r.y + 7f, 32f, 32f), ad.uiIcon, ScaleMode.ScaleToFit);
                }

                PKC_UI.Label(new Rect(r.x + 44f, r.y + 3f, r.width - 148f, 22f),
                    string.Format("{0}  [{1}]", ad.label, cand.sourceTag));
                GUI.color = new Color(0.76f, 0.82f, 0.90f);
                PKC_UI.Label(new Rect(r.x + 44f, r.y + 24f, r.width - 148f, 20f), ad.description);
                GUI.color = Color.white;

                if (PKC_UI.ButtonText(new Rect(r.xMax - 92f, r.y + 9f, 84f, 28f), "回忆招式", true, true, true, null))
                {
                    this.targetPawn.abilities.GainAbility(ad);
                    if (!comp.learnedTmAbilities.Contains(ad.defName))
                    {
                        comp.learnedTmAbilities.Add(ad.defName);
                    }
                    comp.AddFriendship(35);
                    comp.AddExperience(120, true);
                    this.consumedSuccess = true;
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.8f);
                    }
                    PKC_UI.Message(string.Format("回忆成功！{0} 重新领悟了【{1}】！", this.targetPawn.LabelShortCap, ad.label),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, true);
                    Widgets.EndScrollView();
                    this.Close(true);
                    return;
                }
            }
            Widgets.EndScrollView();
        }
    }

    public class Dialog_PokemonMoveManager : Window
    {
        private readonly Pawn targetPawn;
        private Vector2 scroll = Vector2.zero;
        private Vector2 detailScroll = Vector2.zero;
        private int tabIndex = 0;

        public Dialog_PokemonMoveManager(Pawn targetPawn)
        {
            this.targetPawn = targetPawn;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(840f, 650f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            if (this.targetPawn.abilities == null)
            {
                this.targetPawn.abilities = new Pawn_AbilityTracker(this.targetPawn);
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("招式总览与技能栏管理：{0}（Lv.{1}｜共掌握 {2} 项技能）",
                    this.targetPawn.LabelShortCap, comp.EffectiveLevel, this.targetPawn.abilities.AllAbilitiesForReading.Count));
            Text.Font = GameFont.Small;

            float y = inRect.y + 38f;
            float tabW = (inRect.width - 16f) / 3f;
            if (PKC_UI.ButtonText(new Rect(inRect.x, y, tabW, 30f),
                this.tabIndex == 0 ? "▶ 【已掌握招式 & 底部栏控制】" : "【已掌握招式 & 底部栏控制】", true, true, true, null))
            {
                this.tabIndex = 0;
                this.scroll = Vector2.zero;
            }
            if (PKC_UI.ButtonText(new Rect(inRect.x + tabW + 8f, y, tabW, 30f),
                this.tabIndex == 1 ? "▶ 【本物种官方升级路线图】" : "【本物种官方升级路线图】", true, true, true, null))
            {
                this.tabIndex = 1;
                this.scroll = Vector2.zero;
            }
            if (PKC_UI.ButtonText(new Rect(inRect.x + (tabW + 8f) * 2f, y, tabW, 30f),
                this.tabIndex == 2 ? "▶ 【能力面板（六维/IV/EV/特性）】" : "【能力面板（六维/IV/EV/特性）】", true, true, true, null))
            {
                this.tabIndex = 2;
                this.scroll = Vector2.zero;
            }
            y += 38f;

            if (this.tabIndex == 0)
            {
                List<Ability> known = this.targetPawn.abilities.AllAbilitiesForReading;
                if (PKC_UI.ButtonText(new Rect(inRect.x, y, 180f, 26f), "全部显示在底部技能栏", true, true, true, null))
                {
                    comp.hiddenBarAbilities.Clear();
                }
                if (PKC_UI.ButtonText(new Rect(inRect.x + 188f, y, 220f, 26f), "一键隐藏低威基础攻击/变化技", true, true, true, null))
                {
                    for (int i = 0; i < known.Count; i++)
                    {
                        Ability ab = known[i];
                        if (ab == null || ab.def == null) continue;
                        CompProperties_AbilityPokemonMove cp = PokemonMoveDialogUtil.FindMoveProps(ab.def);
                        if (cp == null) continue;
                        bool lowAttack = cp.moveKind == "single" && cp.powerOverride > 0f && cp.powerOverride <= 14f;
                        bool weakStatus = cp.moveKind == "status" && cp.powerOverride <= 0.1f && cp.applyHediffDefName != "PKC_Paralysis" && cp.applyHediffDefName != "PKC_ElementBurn" && cp.applyHediffDefName != "PKC_SporeSleep" && cp.applyHediffDefName != "ToxicBuildup";
                        if (lowAttack || weakStatus)
                        {
                            comp.SetMoveHiddenOnBar(ab.def.defName, true);
                        }
                    }
                }
                PKC_UI.Label(new Rect(inRect.x + 416f, y + 3f, inRect.width - 416f, 24f),
                    "提示：隐藏仅精简底部图标，不会遗忘任何已学招式！");
                y += 32f;

                Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
                float rowH = 48f;
                Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, known.Count * rowH));
                Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

                for (int i = 0; i < known.Count; i++)
                {
                    Ability ab = known[i];
                    if (ab == null || ab.def == null) continue;
                    bool isHidden = comp.IsMoveHiddenOnBar(ab.def.defName);
                    Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                    Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                    if (ab.def.uiIcon != null)
                    {
                        GUI.DrawTexture(new Rect(r.x + 6f, r.y + 6f, 32f, 32f), ab.def.uiIcon, ScaleMode.ScaleToFit);
                    }
                    PKC_UI.Label(new Rect(r.x + 44f, r.y + 3f, r.width - 252f, 22f), ab.def.label);
                    GUI.color = new Color(0.76f, 0.82f, 0.90f);
                    PKC_UI.Label(new Rect(r.x + 44f, r.y + 23f, r.width - 252f, 20f), ab.def.description);
                    GUI.color = Color.white;

                    bool aiOff = comp.IsAbilityAutoCastDisabled(ab.def.defName);
                    Color prevAiC = GUI.color;
                    GUI.color = aiOff ? new Color(0.95f, 0.68f, 0.56f) : new Color(0.65f, 0.96f, 0.72f);
                    if (PKC_UI.ButtonText(new Rect(r.xMax - 204f, r.y + 10f, 88f, 26f),
                        aiOff ? "仅手动" : "AI自动", true, true, true, null))
                    {
                        comp.SetAbilityAutoCastDisabled(ab.def.defName, !aiOff);
                    }
                    GUI.color = prevAiC;

                    bool showOnBar = !isHidden;
                    GameFont oldCheckboxFont = Text.Font;
                    Text.Font = GameFont.Tiny;
                    Widgets.CheckboxLabeled(new Rect(r.xMax - 110f, r.y + 10f, 104f, 26f), PKC_L10n.Display(showOnBar ? "栏位显示" : "已隐藏"), ref showOnBar, false, null, null, false, false);
                    Text.Font = oldCheckboxFont;
                    comp.SetMoveHiddenOnBar(ab.def.defName, !showOnBar);
                }
                Widgets.EndScrollView();
            }
            else if (this.tabIndex == 1)
            {
                PokemonLearnsetDef ls = PokemonLearnsetCatalog.GetFor(comp.Props.speciesKey);
                if (ls == null)
                {
                    PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 40f), "未找到官方物种学习表数据。");
                    return;
                }

                List<PokemonRelearnCandidate> rows = new List<PokemonRelearnCandidate>();
                if (ls.evolutionMoves != null)
                {
                    for (int i = 0; i < ls.evolutionMoves.Count; i++)
                    {
                        AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(ls.evolutionMoves[i], false);
                        if (ad != null) rows.Add(new PokemonRelearnCandidate(ad, "进化瞬间领悟", 0));
                    }
                }
                if (ls.levelUpMoves != null)
                {
                    for (int i = 0; i < ls.levelUpMoves.Count; i++)
                    {
                        PokemonLevelMoveRecord rec = ls.levelUpMoves[i];
                        AbilityDef ad = rec != null ? DefDatabase<AbilityDef>.GetNamed(rec.abilityDefName, false) : null;
                        if (ad != null) rows.Add(new PokemonRelearnCandidate(ad, string.Format("Lv.{0} 自动领悟", rec.reqLevel), rec.reqLevel));
                    }
                }
                if (ls.reminderMoves != null)
                {
                    for (int i = 0; i < ls.reminderMoves.Count; i++)
                    {
                        AbilityDef ad = DefDatabase<AbilityDef>.GetNamed(ls.reminderMoves[i], false);
                        if (ad != null) rows.Add(new PokemonRelearnCandidate(ad, "心之鳞片回忆技", 1000));
                    }
                }

                Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
                float rowH = 44f;
                Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, rows.Count * rowH));
                Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

                for (int i = 0; i < rows.Count; i++)
                {
                    PokemonRelearnCandidate row = rows[i];
                    AbilityDef ad = row.abilityDef;
                    bool knownFlag = this.targetPawn.abilities.GetAbility(ad, false) != null;
                    Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                    Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                    if (ad.uiIcon != null)
                    {
                        GUI.DrawTexture(new Rect(r.x + 6f, r.y + 5f, 30f, 30f), ad.uiIcon, ScaleMode.ScaleToFit);
                    }
                    PKC_UI.Label(new Rect(r.x + 42f, r.y + 3f, r.width - 150f, 20f),
                        string.Format("[{0}] {1}", row.sourceTag, ad.label));
                    GUI.color = new Color(0.76f, 0.82f, 0.90f);
                    PKC_UI.Label(new Rect(r.x + 42f, r.y + 21f, r.width - 150f, 18f), ad.description);
                    GUI.color = knownFlag ? new Color(0.55f, 0.85f, 0.55f) : new Color(0.95f, 0.82f, 0.45f);
                    PKC_UI.Label(new Rect(r.xMax - 95f, r.y + 10f, 88f, 24f), knownFlag ? "✓ 已掌握" : "未领悟");
                    GUI.color = Color.white;
                }
                Widgets.EndScrollView();
            }
            else
            {
                comp.EnsureSixIvsInitialized(true);
                Rect panel = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
                List<int> aptIndices = new List<int>();
                for (int wi = 0; wi < PokemonWorkHelper.WorkKeys.Length; wi++)
                {
                    if (PokemonWorkHelper.GetAptitudeLevel(comp, PokemonWorkHelper.WorkKeys[wi]) > 0)
                    {
                        aptIndices.Add(wi);
                    }
                }
                int traitCount = comp.rimTraits != null ? comp.rimTraits.Count : 0;
                float traitBoxH = 34f + Math.Max(1, traitCount) * 22f;
                int workRows = Math.Max(1, (aptIndices.Count + 4) / 5);
                float workBoxH = 42f + workRows * 30f;
                float contentH = 74f + traitBoxH + 6f + workBoxH + 6f + 24f + 180f + 4f + 28f + 68f + 38f;

                float viewW = panel.width - 18f;
                Rect viewRect = new Rect(0f, 0f, viewW, Math.Max(panel.height, contentH));
                Widgets.BeginScrollView(panel, ref this.detailScroll, viewRect, true);
                float curY = 2f;

                string abSlotLabel = comp.abilitySlot == 2 ? "【隐藏特性】" : (comp.abilitySlot == 1 ? "【普通特性2】" : "【普通特性1】");
                string curTrait = string.IsNullOrEmpty(comp.abilityName) ? "同步" : comp.abilityName;
                string traitDesc = PokemonTraitCatalog.GetDescription(curTrait);

                string spKeyTag = comp.Props.speciesKey ?? "";
                List<string> gimmickTags = new List<string>();
                if (PokemonGimmickHelper.CanMegaEvolve(spKeyTag)) gimmickTags.Add("Mega进化");
                if (PokemonGimmickHelper.CanGigantamax(spKeyTag)) gimmickTags.Add("超极巨化");
                else gimmickTags.Add("极巨化");
                if (PokemonGimmickHelper.HasExclusiveZMove(spKeyTag)) gimmickTags.Add("专属Z招式");
                string spAwk = PokemonGimmickHelper.GetSpecialAwakenKind(spKeyTag);
                if (!string.IsNullOrEmpty(spAwk)) gimmickTags.Add("特殊觉醒");
                gimmickTags.Add("太晶化(" + comp.GetTeraType() + ")");

                Widgets.DrawBoxSolid(new Rect(0f, curY, viewW, 66f), new Color(1f, 1f, 1f, 0.05f));
                PKC_UI.Label(new Rect(10f, curY + 4f, viewW - 20f, 22f),
                    string.Format("官方特性：{0} {1} | 性格：{2} | 太晶：{3}系 | 个体：{4}",
                        curTrait, abSlotLabel, PokemonNatureHelper.GetNatureTag(comp.natureName), comp.GetTeraType(), comp.GetIvTag()));
                GUI.color = new Color(0.78f, 0.86f, 0.95f);
                PKC_UI.Label(new Rect(10f, curY + 25f, viewW - 20f, 20f), "特性说明：" + traitDesc);
                GUI.color = new Color(1.0f, 0.88f, 0.58f);
                PKC_UI.Label(new Rect(10f, curY + 45f, viewW - 20f, 20f), "历代爆发体系：" + string.Join(" · ", gimmickTags.ToArray()));
                GUI.color = Color.white;
                curY += 72f;

                // 环世界词条与霸主标记栏
                Widgets.DrawBoxSolid(new Rect(0f, curY, viewW, traitBoxH), new Color(1f, 1f, 1f, 0.05f));
                string alphaTag = comp.isAlpha ? "   |   【★ 野外霸主血脉统御：全能力与体型大幅强化】" : "";
                if (comp.isAlpha) GUI.color = new Color(1.0f, 0.72f, 0.35f);
                PKC_UI.Label(new Rect(10f, curY + 4f, viewW - 20f, 22f),
                    string.Format("环世界词条：{0}{1}", PokemonRimTraitHelper.FormatTraitsLine(comp.rimTraits), alphaTag));
                GUI.color = Color.white;
                float ty = curY + 28f;
                if (traitCount == 0)
                {
                    GUI.color = new Color(0.72f, 0.76f, 0.82f);
                    PKC_UI.Label(new Rect(14f, ty, viewW - 28f, 20f), "暂无额外生态词条。");
                    GUI.color = Color.white;
                }
                else
                {
                    for (int ti = 0; ti < traitCount; ti++)
                    {
                        string tName = comp.rimTraits[ti];
                        bool isNeg = PokemonRimTraitHelper.IsNegativeTrait(tName);
                        GUI.color = isNeg ? new Color(0.95f, 0.62f, 0.58f) : new Color(0.68f, 0.92f, 0.78f);
                        PKC_UI.Label(new Rect(14f, ty, viewW - 28f, 20f),
                            string.Format("· [{0}]：{1}", tName, PokemonRimTraitHelper.GetTraitDesc(tName)));
                        GUI.color = Color.white;
                        ty += 22f;
                    }
                }
                curY += traitBoxH + 6f;

                // 个人营地分工适性与活动区域管控栏
                Widgets.DrawBoxSolid(new Rect(0f, curY, viewW, workBoxH), new Color(1f, 1f, 1f, 0.05f));
                PKC_UI.Label(new Rect(10f, curY + 6f, 210f, 24f),
                    string.Format("营地原生分工（{0} 项适性）：", aptIndices.Count));
                Color oldWorkBtnCol = GUI.color;
                GUI.color = comp.autoWorkEnabled ? new Color(0.65f, 0.96f, 0.72f) : new Color(0.95f, 0.68f, 0.55f);
                if (PKC_UI.ButtonText(new Rect(222f, curY + 4f, 148f, 26f),
                    comp.autoWorkEnabled ? "自动打工：已开启" : "自动打工：已暂停", true, true, true, null))
                {
                    comp.autoWorkEnabled = !comp.autoWorkEnabled;
                }
                GUI.color = oldWorkBtnCol;

                bool canSetArea = this.targetPawn.Faction == Faction.OfPlayer && this.targetPawn.playerSettings != null && this.targetPawn.Map != null;
                Area curArea = canSetArea ? this.targetPawn.playerSettings.AreaRestrictionInPawnCurrentMap : null;
                string areaText = canSetArea ? string.Format("活动区：{0}", curArea != null ? curArea.Label : "无限制") : "活动区：未驯服";
                if (PKC_UI.ButtonText(new Rect(378f, curY + 4f, 180f, 26f), areaText, true, true, canSetArea, null) && canSetArea)
                {
                    Pawn areaPawn = this.targetPawn;
                    List<FloatMenuOption> areaOpts = new List<FloatMenuOption>();
                    areaOpts.Add(new FloatMenuOption("无限制（全图允许）", delegate
                    {
                        if (areaPawn.playerSettings != null) areaPawn.playerSettings.AreaRestrictionInPawnCurrentMap = null;
                    }));
                    List<Area> allAreas = areaPawn.Map.areaManager.AllAreas;
                    for (int ai = 0; ai < allAreas.Count; ai++)
                    {
                        Area a = allAreas[ai];
                        if (a != null && a.AssignableAsAllowed())
                        {
                            Area pickedArea = a;
                            areaOpts.Add(new FloatMenuOption(pickedArea.Label, delegate
                            {
                                if (areaPawn.playerSettings != null) areaPawn.playerSettings.AreaRestrictionInPawnCurrentMap = pickedArea;
                            }));
                        }
                    }
                    Find.WindowStack.Add(PKC_UI.FloatMenu(areaOpts));
                }

                if (PKC_UI.ButtonText(new Rect(viewW - 190f, curY + 4f, 180f, 26f), "打开全营地分工表", true, true, true, null))
                {
                    if (this.targetPawn.Map != null)
                    {
                        Find.WindowStack.Add(new Dialog_PokemonWorkOverview(this.targetPawn.Map));
                    }
                }

                float wy = curY + 36f;
                if (aptIndices.Count == 0)
                {
                    GUI.color = new Color(0.75f, 0.78f, 0.84f);
                    PKC_UI.Label(new Rect(12f, wy + 2f, viewW - 24f, 22f), "该物种暂无特定营地工种适性。");
                    GUI.color = Color.white;
                }
                else
                {
                    float cellW = (viewW - 20f - 24f) / 5f;
                    for (int ai = 0; ai < aptIndices.Count; ai++)
                    {
                        int wi = aptIndices[ai];
                        string wKey = PokemonWorkHelper.WorkKeys[wi];
                        string wLbl = PokemonWorkHelper.WorkLabels[wi];
                        int wLv = PokemonWorkHelper.GetAptitudeLevel(comp, wKey);
                        bool disabled = comp.IsWorkKeyDisabled(wKey);
                        int col = ai % 5;
                        int row = ai / 5;
                        Rect btnR = new Rect(10f + col * (cellW + 6f), wy + row * 30f, cellW, 25f);
                        Color prev = GUI.color;
                        GUI.color = disabled ? new Color(0.72f, 0.56f, 0.56f) : (wLv >= 4 ? new Color(1.0f, 0.88f, 0.48f) : new Color(0.68f, 0.94f, 0.76f));
                        string cap = string.Format("{0} Lv{1} [{2}]", wLbl, wLv, disabled ? "×" : "✓");
                        if (PKC_UI.ButtonText(btnR, cap, true, true, true, null))
                        {
                            comp.SetWorkKeyDisabled(wKey, !disabled);
                        }
                        GUI.color = prev;
                    }
                }
                curY += workBoxH + 6f;

                PKC_UI.Label(new Rect(0f, curY, viewW, 22f),
                    string.Format("六维能力明细（努力值总和：{0} / 510，击败敌人按官方努力值产出自动累积）", comp.GetTotalEv()));
                curY += 24f;

                string[] statLabels = new string[] { "HP 生命", "物攻 Atk", "物防 Def", "特攻 SpA", "特防 SpD", "速度 Spe" };
                int[] baseArr = new int[] { comp.Props.baseHp, comp.Props.baseAtk, comp.Props.baseDef, comp.Props.baseSpA, comp.Props.baseSpD, comp.Props.baseSpe };
                int[] ivArr = new int[] { comp.ivHp, comp.ivAtk, comp.ivDef, comp.ivSpA, comp.ivSpD, comp.ivSpe };
                int[] evArr = new int[] { comp.evHp, comp.evAtk, comp.evDef, comp.evSpA, comp.evSpD, comp.evSpe };
                Color[] barCols = new Color[]
                {
                    new Color(0.45f, 0.85f, 0.45f), new Color(0.95f, 0.45f, 0.40f),
                    new Color(0.92f, 0.72f, 0.35f), new Color(0.55f, 0.72f, 0.98f),
                    new Color(0.62f, 0.85f, 0.78f), new Color(0.92f, 0.58f, 0.88f)
                };

                for (int si = 0; si < 6; si++)
                {
                    Rect r = new Rect(0f, curY, viewW, 28f);
                    Widgets.DrawBoxSolid(r, si % 2 == 0 ? new Color(1f, 1f, 1f, 0.03f) : new Color(1f, 1f, 1f, 0.06f));
                    PKC_UI.Label(new Rect(r.x + 8f, r.y + 3f, 84f, 22f), statLabels[si]);

                    float fillPct = Mathf.Clamp01(baseArr[si] / 180f);
                    Rect barBg = new Rect(r.x + 96f, r.y + 6f, 260f, 16f);
                    Widgets.DrawBoxSolid(barBg, new Color(0.15f, 0.15f, 0.18f, 0.85f));
                    Widgets.DrawBoxSolid(new Rect(barBg.x, barBg.y, barBg.width * fillPct, barBg.height), barCols[si]);

                    PKC_UI.Label(new Rect(r.x + 368f, r.y + 3f, 90f, 22f), string.Format("种族：{0}", baseArr[si]));

                    if (ivArr[si] >= 31) GUI.color = new Color(1.0f, 0.86f, 0.35f);
                    PKC_UI.Label(new Rect(r.x + 464f, r.y + 3f, 110f, 22f),
                        ivArr[si] >= 31 ? "IV：31 [V!]" : string.Format("IV：{0}/31", ivArr[si]));
                    GUI.color = Color.white;

                    PKC_UI.Label(new Rect(r.x + 584f, r.y + 3f, 120f, 22f), string.Format("EV：{0}/252", evArr[si]));
                    curY += 30f;
                }

                curY += 4f;
                float phyAtkScore = comp.GetEffectiveAttackPowerScore(true);
                float spAtkScore = comp.GetEffectiveAttackPowerScore(false);
                PKC_UI.Label(new Rect(8f, curY, viewW - 16f, 24f),
                    string.Format("当前实战进攻评估：物理招式战力 {0:F1}   |   特殊招式战力 {1:F1}（综合种族值、五维性格、IV、EV、特性与携带道具）",
                        phyAtkScore, spAtkScore));
                curY += 28f;

                // 单格携带道具管理栏
                Widgets.DrawBoxSolid(new Rect(0f, curY, viewW, 62f), new Color(1f, 1f, 1f, 0.05f));
                string heldLbl = PokemonHeldItemHelper.GetHeldItemLabel(comp.heldItemDefName);
                string heldDesc = PokemonHeldItemHelper.GetHeldItemEffectSummary(comp.heldItemDefName);
                PKC_UI.Label(new Rect(10f, curY + 5f, viewW - 280f, 24f),
                    string.Format("单格携带道具：【{0}】", heldLbl));
                if (PKC_UI.ButtonText(new Rect(viewW - 260f, curY + 4f, 150f, 26f), "装备库存携带物", true, true, true, null))
                {
                    this.OpenEquipHeldItemMenu(comp);
                }
                if (PKC_UI.ButtonText(new Rect(viewW - 102f, curY + 4f, 92f, 26f), "卸下返还", true, true, !string.IsNullOrEmpty(comp.heldItemDefName), null))
                {
                    if (!string.IsNullOrEmpty(comp.heldItemDefName))
                    {
                        PokemonHeldItemHelper.UnequipHeldItem(this.targetPawn, comp);
                        PKC_UI.Message(string.Format("已从 {0} 卸下【{1}】并放回脚下。", this.targetPawn.LabelShortCap, heldLbl),
                            this.targetPawn, MessageTypeDefOf.NeutralEvent, false);
                    }
                }
                GUI.color = new Color(0.78f, 0.86f, 0.95f);
                PKC_UI.Label(new Rect(10f, curY + 32f, viewW - 20f, 26f), "携带效果：" + heldDesc);
                GUI.color = Color.white;
                curY += 68f;

                // 旧存档一键迁移按钮
                if (PKC_UI.ButtonText(new Rect(0f, curY, 248f, 28f), "同步官方招式与特性（旧档迁移）", true, true, true, null))
                {
                    Pawn tp = this.targetPawn;
                    CompPokemon cpMig = comp;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        PKC_L10n.Display(string.Format("确定要将【{0}】对齐到本物种当前版本的官方特性、六项个体值及所有应领悟招式吗？（不会删除已学的 TM 或蛋招式）", tp.LabelShortCap)),
                        delegate
                        {
                            if (!tp.Dead)
                            {
                                int added = cpMig.MigrateLegacyAbilitiesAndTrait(tp);
                                PKC_UI.Message(
                                    string.Format("迁移同步完成！{0} 已校准官方特性，并新补全 {1} 项官方招式。", tp.LabelShortCap, added),
                                    tp, MessageTypeDefOf.PositiveEvent, false);
                            }
                        },
                        true,
                        null,
                        WindowLayer.Dialog
                    ));
                }
                GUI.color = new Color(0.76f, 0.82f, 0.90f);
                PKC_UI.Label(new Rect(258f, curY + 4f, viewW - 258f, 24f),
                    "老存档升级后可点此按钮，安全校准本物种官方特性并补齐对应等级升级技。");
                GUI.color = Color.white;
                Widgets.EndScrollView();
            }
        }

        private void OpenEquipHeldItemMenu(CompPokemon comp)
        {
            Map map = this.targetPawn != null ? this.targetPawn.Map : null;
            if (map == null || comp == null)
            {
                return;
            }
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            for (int i = 0; i < PokemonHeldItemHelper.AllEquipableDefNames.Length; i++)
            {
                string defName = PokemonHeldItemHelper.AllEquipableDefNames[i];
                ThingDef td = DefDatabase<ThingDef>.GetNamed(defName, false);
                if (td == null) continue;
                List<Thing> items = map.listerThings.ThingsOfDef(td);
                int totalCount = 0;
                for (int ti = 0; ti < items.Count; ti++)
                {
                    Thing it = items[ti];
                    if (it != null && !it.Destroyed && it.Spawned && !it.IsForbidden(Faction.OfPlayer))
                    {
                        totalCount += it.stackCount;
                    }
                }
                if (totalCount <= 0) continue;

                string pickedDef = defName;
                ThingDef pickedTd = td;
                opts.Add(new FloatMenuOption(
                    string.Format("{0}（可用×{1}）— {2}", td.label, totalCount, PokemonHeldItemHelper.GetHeldItemEffectSummary(defName)),
                    delegate
                    {
                        if (this.targetPawn == null || this.targetPawn.Dead || this.targetPawn.Map == null) return;
                        List<Thing> liveItems = this.targetPawn.Map.listerThings.ThingsOfDef(pickedTd);
                        Thing chosenThing = null;
                        for (int li = 0; li < liveItems.Count; li++)
                        {
                            Thing candidate = liveItems[li];
                            if (candidate != null && !candidate.Destroyed && candidate.Spawned && !candidate.IsForbidden(Faction.OfPlayer))
                            {
                                chosenThing = candidate;
                                break;
                            }
                        }
                        if (chosenThing == null)
                        {
                            PKC_UI.Message("地图库存中已找不到该携带道具。", MessageTypeDefOf.RejectInput, false);
                            return;
                        }
                        chosenThing.SplitOff(1).Destroy(DestroyMode.Vanish);
                        PokemonHeldItemHelper.EquipHeldItem(this.targetPawn, comp, pickedDef, true);
                        PKC_UI.Message(string.Format("{0} 已装备携带道具【{1}】！", this.targetPawn.LabelShortCap, pickedTd.label),
                            this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                    },
                    MenuOptionPriority.Default, null, null, 0f, null, null, true, 0));
            }
            if (opts.Count == 0)
            {
                opts.Add(new FloatMenuOption("当前地图仓库暂无可用携带道具（可在工坊制造或商队购买）", null, MenuOptionPriority.Default, null, null, 0f, null, null, true, 0));
            }
            Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
        }
    }

    public class Dialog_PokemonNatureMint : Window
    {
        private static readonly string[] AllNatures = new string[]
        {
            "勤奋", "怕寂寞", "固执", "顽皮", "勇敢",
            "大胆", "坦率", "淘气", "乐天", "悠闲",
            "内敛", "慢吞吞", "害羞", "马虎", "冷静",
            "温和", "温顺", "慎重", "浮躁", "自大",
            "胆小", "急躁", "爽朗", "天真", "认真"
        };

        private readonly Pawn targetPawn;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private Vector2 scroll = Vector2.zero;
        private bool consumedSuccess = false;

        public Dialog_PokemonNatureMint(Pawn pawn, Map map, IntVec3 pos)
        {
            this.targetPawn = pawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(680f, 540f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_NatureMint != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_NatureMint, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消使用，性格薄荷已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("性格薄荷重塑：{0}（当前：{1}）", this.targetPawn.LabelShortCap, PokemonNatureHelper.GetNatureTag(comp.natureName)));
            Text.Font = GameFont.Small;

            float y = inRect.y + 40f;
            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 44f);
            float rowH = 38f;
            Rect view = new Rect(0f, 0f, listRect.width - 18f, AllNatures.Length * rowH);
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);

            for (int i = 0; i < AllNatures.Length; i++)
            {
                string nat = AllNatures[i];
                bool isCur = string.Equals(comp.natureName, nat, StringComparison.Ordinal);
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                PKC_UI.Label(new Rect(r.x + 10f, r.y + 6f, r.width - 130f, 24f), PokemonNatureHelper.GetNatureTag(nat));
                if (isCur)
                {
                    GUI.color = new Color(0.55f, 0.85f, 0.55f);
                    PKC_UI.Label(new Rect(r.xMax - 100f, r.y + 6f, 92f, 24f), "当前性格");
                    GUI.color = Color.white;
                }
                else
                {
                    string pickedNature = nat;
                    if (PKC_UI.ButtonText(new Rect(r.xMax - 108f, r.y + 3f, 98f, 28f), "选定切换", true, true, true, null))
                    {
                        comp.natureName = pickedNature;
                        PokemonRimTraitHelper.SyncTraitHediffs(this.targetPawn, comp);
                        comp.AddFriendship(15);
                        this.consumedSuccess = true;
                        if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                        {
                            FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.5f);
                        }
                        PKC_UI.Message(string.Format("{0} 享用性格薄荷后，性格转变为【{1}】！",
                            this.targetPawn.LabelShortCap, PokemonNatureHelper.GetNatureTag(pickedNature)),
                            this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                        Widgets.EndScrollView();
                        this.Close(true);
                        return;
                    }
                }
            }
            Widgets.EndScrollView();
        }
    }

    public class Dialog_PokemonBottleCap : Window
    {
        private static readonly string[] StatNames = new string[] { "HP 生命", "物攻 Atk", "物防 Def", "特攻 SpA", "特防 SpD", "速度 Spe" };
        private readonly Pawn targetPawn;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private bool consumedSuccess = false;

        public Dialog_PokemonBottleCap(Pawn pawn, Map map, IntVec3 pos)
        {
            this.targetPawn = pawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(580f, 400f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_BottleCap != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_BottleCap, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消极限特训，银色王冠已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }
            comp.EnsureSixIvsInitialized(true);

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("银色王冠·极限特训：{0}（{1}）", this.targetPawn.LabelShortCap, comp.GetIvTag()));
            Text.Font = GameFont.Small;

            float y = inRect.y + 40f;
            PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 24f), "请选择任意 1 项未满个体值（IV），将其极限锻造提升至满分 31 (V)：");
            y += 30f;

            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int val = comp.GetIvByIndex(idx);
                Rect r = new Rect(inRect.x, y, inRect.width, 36f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                PKC_UI.Label(new Rect(r.x + 12f, r.y + 6f, 180f, 24f), StatNames[idx]);
                PKC_UI.Label(new Rect(r.x + 200f, r.y + 6f, 140f, 24f), val >= 31 ? "当前 IV：31 [已满 V]" : string.Format("当前 IV：{0} / 31", val));
                if (val < 31)
                {
                    if (PKC_UI.ButtonText(new Rect(r.xMax - 140f, r.y + 4f, 130f, 28f), "极限特训 → 31", true, true, true, null))
                    {
                        comp.SetIvByIndex(idx, 31);
                        comp.RecalcIvAverage();
                        comp.AddFriendship(20);
                        this.consumedSuccess = true;
                        if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                        {
                            FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.8f);
                        }
                        PKC_UI.Message(string.Format("银色王冠特训成功！{0} 的【{1}】个体值已提升至 31 (V)！",
                            this.targetPawn.LabelShortCap, StatNames[idx]),
                            this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                        this.Close(true);
                        return;
                    }
                }
                y += 40f;
            }
        }
    }

    public class Dialog_PokemonAbilityPatch : Window
    {
        private readonly Pawn targetPawn;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private bool consumedSuccess = false;

        public Dialog_PokemonAbilityPatch(Pawn pawn, Map map, IntVec3 pos)
        {
            this.targetPawn = pawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(660f, 380f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_AbilityPatch != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_AbilityPatch, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消切换特性，特性膏药已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("特性膏药切换：{0}（当前：{1}）", this.targetPawn.LabelShortCap, comp.abilityName));
            Text.Font = GameFont.Small;

            float y = inRect.y + 40f;
            List<int> slots = new List<int>();
            List<string> labels = new List<string>();
            List<string> titles = new List<string>();
            if (!string.IsNullOrEmpty(comp.Props.ability1)) { slots.Add(0); labels.Add(comp.Props.ability1); titles.Add("普通特性 1"); }
            if (!string.IsNullOrEmpty(comp.Props.ability2)) { slots.Add(1); labels.Add(comp.Props.ability2); titles.Add("普通特性 2"); }
            if (!string.IsNullOrEmpty(comp.Props.hiddenAbility)) { slots.Add(2); labels.Add(comp.Props.hiddenAbility); titles.Add("梦境·隐藏特性"); }

            if (slots.Count <= 1)
            {
                PKC_UI.Label(new Rect(inRect.x, y, inRect.width, 40f), "该宝可梦物种仅拥有唯一官方特性，可直接关闭窗口退还特性膏药。");
                return;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                int slotIdx = slots[i];
                string abName = labels[i];
                string slotTitle = titles[i];
                bool isCur = comp.abilitySlot == slotIdx && string.Equals(comp.abilityName, abName, StringComparison.Ordinal);

                Rect r = new Rect(inRect.x, y, inRect.width, 72f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.09f));
                PKC_UI.Label(new Rect(r.x + 10f, r.y + 6f, r.width - 140f, 24f), string.Format("【{0}】{1}", slotTitle, abName));
                GUI.color = new Color(0.76f, 0.84f, 0.94f);
                PKC_UI.Label(new Rect(r.x + 10f, r.y + 30f, r.width - 140f, 36f), PokemonTraitCatalog.GetDescription(abName));
                GUI.color = Color.white;

                if (isCur)
                {
                    GUI.color = new Color(0.55f, 0.85f, 0.55f);
                    PKC_UI.Label(new Rect(r.xMax - 110f, r.y + 22f, 100f, 24f), "当前生效中");
                    GUI.color = Color.white;
                }
                else if (PKC_UI.ButtonText(new Rect(r.xMax - 118f, r.y + 18f, 108f, 32f), "激活此特性", true, true, true, null))
                {
                    comp.AssignOfficialAbility(false, slotIdx);
                    comp.AddFriendship(20);
                    this.consumedSuccess = true;
                    if (this.targetPawn.Spawned && this.targetPawn.Map != null)
                    {
                        FleckMaker.ThrowLightningGlow(this.targetPawn.Position.ToVector3Shifted(), this.targetPawn.Map, 1.8f);
                    }
                    PKC_UI.Message(string.Format("特性膏药生效！{0} 的特性已切换为【{1}】({2})！",
                        this.targetPawn.LabelShortCap, comp.abilityName, slotTitle),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, true);
                    this.Close(true);
                    return;
                }
                y += 78f;
            }
        }
    }

    public class Dialog_PokemonEvReset : Window
    {
        private static readonly string[] StatNames = new string[] { "HP 生命", "物攻 Atk", "物防 Def", "特攻 SpA", "特防 SpD", "速度 Spe" };
        private readonly Pawn targetPawn;
        private readonly Map refundMap;
        private readonly IntVec3 refundPos;
        private bool consumedSuccess = false;

        public Dialog_PokemonEvReset(Pawn pawn, Map map, IntVec3 pos)
        {
            this.targetPawn = pawn;
            this.refundMap = map;
            this.refundPos = pos;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(580f, 440f); }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!this.consumedSuccess && this.refundMap != null && PokemonDefOf.PKC_ResetEvBerry != null)
            {
                Thing refund = ThingMaker.MakeThing(PokemonDefOf.PKC_ResetEvBerry, null);
                GenPlace.TryPlaceThing(refund, this.refundPos, this.refundMap, ThingPlaceMode.Near, null, null, default(Rot4));
                PKC_UI.Message("已取消洗点，清点秘果已放回原处。", MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            CompPokemon comp = this.targetPawn != null ? this.targetPawn.TryGetComp<CompPokemon>() : null;
            if (comp == null || this.targetPawn.Dead)
            {
                this.Close(true);
                return;
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("清点秘果·努力值重置：{0}（总计 {1}/510）", this.targetPawn.LabelShortCap, comp.GetTotalEv()));
            Text.Font = GameFont.Small;

            float y = inRect.y + 40f;
            int[] evVals = new int[] { comp.evHp, comp.evAtk, comp.evDef, comp.evSpA, comp.evSpD, comp.evSpe };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int curVal = evVals[idx];
                Rect r = new Rect(inRect.x, y, inRect.width, 36f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                PKC_UI.Label(new Rect(r.x + 12f, r.y + 6f, 160f, 24f), StatNames[idx]);
                PKC_UI.Label(new Rect(r.x + 180f, r.y + 6f, 140f, 24f), string.Format("当前 EV：{0} / 252", curVal));
                if (curVal > 0 && PKC_UI.ButtonText(new Rect(r.xMax - 130f, r.y + 4f, 120f, 28f), "清空此项", true, true, true, null))
                {
                    if (idx == 0) comp.evHp = 0;
                    else if (idx == 1) comp.evAtk = 0;
                    else if (idx == 2) comp.evDef = 0;
                    else if (idx == 3) comp.evSpA = 0;
                    else if (idx == 4) comp.evSpD = 0;
                    else comp.evSpe = 0;
                    comp.AddFriendship(25);
                    this.consumedSuccess = true;
                    PKC_UI.Message(string.Format("{0} 吃下清点秘果，清空了【{1}】努力值并大幅提升了亲密度！",
                        this.targetPawn.LabelShortCap, StatNames[idx]),
                        this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                    this.Close(true);
                    return;
                }
                y += 40f;
            }

            y += 10f;
            if (comp.GetTotalEv() > 0 && PKC_UI.ButtonText(new Rect(inRect.x, y, inRect.width, 34f), "【全部清零】一口气重置全部 6 项努力值 (+25 亲密)", true, true, true, null))
            {
                comp.evHp = 0; comp.evAtk = 0; comp.evDef = 0; comp.evSpA = 0; comp.evSpD = 0; comp.evSpe = 0;
                comp.AddFriendship(25);
                this.consumedSuccess = true;
                PKC_UI.Message(string.Format("{0} 吃下清点秘果，已清空全部努力值 EV，可重新自由培养！", this.targetPawn.LabelShortCap),
                    this.targetPawn, MessageTypeDefOf.PositiveEvent, false);
                this.Close(true);
            }
        }
    }

    public class Dialog_PokemonWorkOverview : Window
    {
        private static readonly string[] TypeFilterPool = new string[]
        {
            "一般", "火", "水", "草", "电", "冰",
            "格斗", "毒", "地面", "飞行", "超能力", "虫",
            "岩石", "幽灵", "龙", "恶", "钢", "妖精"
        };

        private readonly Map map;
        private Vector2 scroll = Vector2.zero;
        private string searchText = "";
        private string typeFilter = "";
        private int statusFilterMode = 0; // 0:全部 1:仅打工中 2:仅受伤/劳损

        public Dialog_PokemonWorkOverview(Map map)
        {
            this.map = map;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(1240f, 700f); }
        }

        private static string GetShortAiLabel(int preset)
        {
            if (preset == 1) return "强化";
            if (preset == 2) return "控场";
            if (preset == 3) return "辅助";
            return "全力";
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (this.map == null)
            {
                this.Close(true);
                return;
            }

            List<Pawn> allPawns = new List<Pawn>();
            List<Pawn> spawned = this.map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            int synergyActiveCount = 0;
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn p = spawned[i];
                if (p == null || p.Dead) continue;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null) continue;
                allPawns.Add(p);
                if (!string.IsNullOrEmpty(RimPokeMechanics.FormatActiveSynergiesBadge(p, cp)))
                {
                    synergyActiveCount++;
                }
            }

            allPawns.Sort(delegate(Pawn a, Pawn b)
            {
                CompPokemon ca = a.TryGetComp<CompPokemon>();
                CompPokemon cb = b.TryGetComp<CompPokemon>();
                int alphaCmp = (cb != null && cb.isAlpha ? 1 : 0).CompareTo(ca != null && ca.isAlpha ? 1 : 0);
                if (alphaCmp != 0) return alphaCmp;
                int lvCmp = (cb != null ? cb.EffectiveLevel : 0).CompareTo(ca != null ? ca.EffectiveLevel : 0);
                if (lvCmp != 0) return lvCmp;
                return string.Compare(a.LabelShortCap, b.LabelShortCap, StringComparison.Ordinal);
            });

            List<Pawn> filtered = new List<Pawn>();
            string q = (this.searchText ?? "").Trim();
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null) continue;
                if (this.statusFilterMode == 1 && !cp.autoWorkEnabled) continue;
                if (this.statusFilterMode == 2)
                {
                    float hpP = (p.health != null && p.health.summaryHealth != null) ? p.health.summaryHealth.SummaryHealthPercent : 1.0f;
                    bool strained = RimPokeMechanics.HasAnyBattleStrain(p);
                    if (hpP >= 0.99f && !strained) continue;
                }
                if (!string.IsNullOrEmpty(this.typeFilter) && !cp.HasType(this.typeFilter)) continue;

                if (!string.IsNullOrEmpty(q))
                {
                    string traitLine = PokemonRimTraitHelper.FormatTraitsLine(cp.rimTraits);
                    string spName = p.def != null ? (p.def.label ?? "") : "";
                    string tStr = (cp.Props.primaryType ?? "") + "/" + (cp.Props.secondaryType ?? "");
                    bool match = p.LabelShortCap.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || spName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || traitLine.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || tStr.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!match) continue;
                }
                filtered.Add(p);
            }

            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f),
                string.Format("全营地宝可梦工单总表（在营：{0} 只｜显示：{1} 只｜双人共鸣生效：{2} 只）",
                    allPawns.Count, filtered.Count, synergyActiveCount));
            Text.Font = GameFont.Small;

            float y = inRect.y + 36f;
            this.searchText = Widgets.TextField(new Rect(inRect.x, y, 140f, 28f), this.searchText ?? "");

            string typeBtnLabel = string.IsNullOrEmpty(this.typeFilter) ? "属性：全部" : ("属性：" + this.typeFilter);
            if (PKC_UI.ButtonText(new Rect(inRect.x + 146f, y, 102f, 28f), typeBtnLabel, true, true, true, null))
            {
                List<FloatMenuOption> tOpts = new List<FloatMenuOption>();
                tOpts.Add(new FloatMenuOption("全部属性（清除筛选）", delegate { this.typeFilter = ""; }));
                for (int ti = 0; ti < TypeFilterPool.Length; ti++)
                {
                    string pickType = TypeFilterPool[ti];
                    tOpts.Add(new FloatMenuOption(pickType + "系", delegate { this.typeFilter = pickType; }));
                }
                Find.WindowStack.Add(PKC_UI.FloatMenu(tOpts));
            }

            Color prevC = GUI.color;
            if (this.statusFilterMode == 1) GUI.color = new Color(0.58f, 0.94f, 0.72f);
            else if (this.statusFilterMode == 2) GUI.color = new Color(1.0f, 0.68f, 0.50f);
            string stBtnLabel = this.statusFilterMode == 1 ? "筛选：仅打工"
                : (this.statusFilterMode == 2 ? "筛选：受伤/劳损" : "筛选：全部状态");
            if (PKC_UI.ButtonText(new Rect(inRect.x + 254f, y, 118f, 28f), stBtnLabel, true, true, true, null))
            {
                this.statusFilterMode = (this.statusFilterMode + 1) % 3;
            }
            GUI.color = prevC;

            if (PKC_UI.ButtonText(new Rect(inRect.x + 378f, y, 110f, 28f), "全员开启打工", true, true, true, null))
            {
                for (int i = 0; i < filtered.Count; i++)
                {
                    CompPokemon cp = filtered[i].TryGetComp<CompPokemon>();
                    if (cp != null) cp.autoWorkEnabled = true;
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.x + 494f, y, 118f, 28f), "全员专注战斗", true, true, true, null))
            {
                for (int i = 0; i < filtered.Count; i++)
                {
                    CompPokemon cp = filtered[i].TryGetComp<CompPokemon>();
                    if (cp != null) cp.autoWorkEnabled = false;
                }
            }
            if (PKC_UI.ButtonText(new Rect(inRect.x + 618f, y, 128f, 28f), "恢复全部默认工种", true, true, true, null))
            {
                for (int i = 0; i < filtered.Count; i++)
                {
                    CompPokemon cp = filtered[i].TryGetComp<CompPokemon>();
                    if (cp == null) continue;
                    for (int k = 0; k < PokemonWorkHelper.WorkKeys.Length; k++)
                    {
                        cp.SetWorkKeyDisabled(PokemonWorkHelper.WorkKeys[k], false);
                    }
                }
            }

            GUI.color = new Color(0.75f, 0.86f, 0.94f);
            Text.Font = GameFont.Tiny;
            PKC_UI.Label(new Rect(inRect.x + 754f, y + 4f, inRect.width - 754f, 24f),
                "提示：严格遵循允许区域；同室搭配水+草/火+钢/电+超能/妖精+超能/幽灵+恶/地+岩/冰+水/飞+龙可激活营地双人共鸣！");
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            y += 34f;

            // 13 项工种 + 战术与状态总表表头
            float colNameW = 178f;
            float colAutoW = 46f;
            float colAreaW = 74f;
            float workCellW = 38f;
            float colWorkTotalW = PokemonWorkHelper.WorkLabels.Length * workCellW; // 13 * 38 = 494
            float colTacticW = 94f;
            float colHeldW = 88f;

            Rect headerR = new Rect(inRect.x, y, inRect.width - 18f, 26f);
            Widgets.DrawBoxSolid(headerR, new Color(0.18f, 0.22f, 0.28f, 0.92f));
            Text.Anchor = TextAnchor.MiddleLeft;
            PKC_UI.Label(new Rect(headerR.x + 6f, headerR.y, colNameW - 6f, 26f), "宝可梦 · 体能 / 共鸣");
            Text.Anchor = TextAnchor.MiddleCenter;
            float hx = headerR.x + colNameW;
            PKC_UI.Label(new Rect(hx, headerR.y, colAutoW, 26f), "打工"); hx += colAutoW;
            PKC_UI.Label(new Rect(hx, headerR.y, colAreaW, 26f), "允许区"); hx += colAreaW;
            Text.Font = GameFont.Tiny;
            for (int k = 0; k < PokemonWorkHelper.WorkLabels.Length; k++)
            {
                PKC_UI.Label(new Rect(hx + k * workCellW, headerR.y, workCellW, 26f), PokemonWorkHelper.WorkLabels[k]);
            }
            Text.Font = GameFont.Small;
            hx += colWorkTotalW;
            PKC_UI.Label(new Rect(hx, headerR.y, colTacticW, 26f), "AI战术/盾"); hx += colTacticW;
            PKC_UI.Label(new Rect(hx, headerR.y, colHeldW, 26f), "携带物"); hx += colHeldW;
            PKC_UI.Label(new Rect(hx, headerR.y, Math.Max(80f, headerR.xMax - hx), 26f), "管理 / 当前工单");
            Text.Anchor = TextAnchor.UpperLeft;
            y += 28f;

            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 42f);
            if (filtered.Count == 0)
            {
                Widgets.DrawBoxSolid(listRect, new Color(1f, 1f, 1f, 0.03f));
                Text.Anchor = TextAnchor.MiddleCenter;
                PKC_UI.Label(listRect, "当前没有符合筛选条件的在营宝可梦。");
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            float rowH = 48f;
            float viewW = listRect.width - 18f;
            Rect viewRect = new Rect(0f, 0f, viewW, Math.Max(listRect.height, filtered.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, viewRect, true);

            for (int i = 0; i < filtered.Count; i++)
            {
                Pawn p = filtered[i];
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                if (cp == null) continue;
                float ry = i * rowH;
                Rect r = new Rect(0f, ry, viewW, rowH - 2f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                // 1. 名字 + 等级 + 血量/饱食/劳损/共鸣
                string prefix = cp.isAlpha ? "[霸]" : (cp.isShiny ? "★" : "");
                string titleStr = string.Format("{0}{1} Lv.{2}", prefix, p.LabelShortCap, cp.EffectiveLevel);
                Color nameColor = cp.isAlpha ? new Color(1.0f, 0.72f, 0.35f)
                    : (cp.isShiny ? new Color(1.0f, 0.90f, 0.45f) : new Color(0.62f, 0.86f, 1.0f));
                PokemonUIHelpers.PawnNameLink(new Rect(r.x + 4f, r.y + 3f, colNameW - 8f, 20f), p, titleStr,
                    GameFont.Small, null, nameColor);

                float hpPct = (p.health != null && p.health.summaryHealth != null) ? p.health.summaryHealth.SummaryHealthPercent : 1.0f;
                float foodPct = (p.needs != null && p.needs.food != null) ? p.needs.food.CurLevelPercentage : 1.0f;
                bool hasStrain = RimPokeMechanics.HasAnyBattleStrain(p);
                string synBadge = RimPokeMechanics.FormatActiveSynergiesBadge(p, cp);
                string subLine = string.Format("HP{0:P0} 饱{1:P0}{2}", hpPct, foodPct,
                    hasStrain ? " [劳损]" : (!string.IsNullOrEmpty(synBadge) ? (" · " + synBadge) : ""));
                GUI.color = hasStrain || hpPct < 0.65f ? new Color(1.0f, 0.65f, 0.45f)
                    : (!string.IsNullOrEmpty(synBadge) ? new Color(0.62f, 0.96f, 0.76f) : new Color(0.75f, 0.86f, 0.96f));
                Text.Font = GameFont.Tiny;
                PKC_UI.Label(new Rect(r.x + 6f, r.y + 25f, colNameW - 10f, 18f), subLine);
                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                string typeBadge = string.IsNullOrEmpty(cp.Props.secondaryType)
                    ? (cp.Props.primaryType ?? "")
                    : (cp.Props.primaryType + "/" + cp.Props.secondaryType);
                string heldTip = PokemonHeldItemHelper.GetHeldItemLabel(cp.heldItemDefName);
                string tipDetail = string.Format("{0}（{1} | Lv.{2}）\n亲密度：{3}/255 | 携带：{4}\n环世界词条：{5}\n{6}",
                    p.LabelShortCap, typeBadge, cp.EffectiveLevel, cp.friendship, heldTip,
                    PokemonRimTraitHelper.FormatTraitsLine(cp.rimTraits),
                    PokemonWorkHelper.BuildWorkSummaryForInspect(cp));
                PKC_UI.TipRegion(new Rect(r.x + colNameW, r.y + 2f, r.width - colNameW, rowH - 4f), new TipSignal(tipDetail));

                float cx = r.x + colNameW;

                // 2. 总开关
                GUI.color = cp.autoWorkEnabled ? new Color(0.62f, 0.94f, 0.68f) : new Color(0.88f, 0.62f, 0.56f);
                if (PKC_UI.ButtonText(new Rect(cx + 2f, r.y + 10f, colAutoW - 4f, 26f),
                    cp.autoWorkEnabled ? "开" : "停", true, true, true, null))
                {
                    cp.autoWorkEnabled = !cp.autoWorkEnabled;
                }
                GUI.color = Color.white;
                cx += colAutoW;

                // 3. 允许区域按钮
                bool hasSettings = p.playerSettings != null;
                Area curArea = hasSettings ? p.playerSettings.AreaRestrictionInPawnCurrentMap : null;
                string areaLabel = !hasSettings ? "无" : (curArea != null ? curArea.Label : "无限制");
                if (PKC_UI.ButtonText(new Rect(cx + 2f, r.y + 10f, colAreaW - 4f, 26f), areaLabel, true, true, hasSettings, null) && hasSettings)
                {
                    Pawn areaTarget = p;
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    opts.Add(new FloatMenuOption("无限制（全图允许）", delegate
                    {
                        if (areaTarget.playerSettings != null) areaTarget.playerSettings.AreaRestrictionInPawnCurrentMap = null;
                    }));
                    List<Area> allAreas = this.map.areaManager.AllAreas;
                    for (int ai = 0; ai < allAreas.Count; ai++)
                    {
                        Area a = allAreas[ai];
                        if (a != null && a.AssignableAsAllowed())
                        {
                            Area picked = a;
                            opts.Add(new FloatMenuOption(picked.Label, delegate
                            {
                                if (areaTarget.playerSettings != null) areaTarget.playerSettings.AreaRestrictionInPawnCurrentMap = picked;
                            }));
                        }
                    }
                    Find.WindowStack.Add(PKC_UI.FloatMenu(opts));
                }
                cx += colAreaW;

                // 4. 13 项工种单元格
                Text.Font = GameFont.Tiny;
                for (int k = 0; k < PokemonWorkHelper.WorkKeys.Length; k++)
                {
                    string wk = PokemonWorkHelper.WorkKeys[k];
                    string wl = PokemonWorkHelper.WorkLabels[k];
                    int lv = PokemonWorkHelper.GetAptitudeLevel(cp, wk);
                    Rect cellR = new Rect(cx + k * workCellW + 2f, r.y + 10f, workCellW - 4f, 26f);
                    if (lv <= 0)
                    {
                        GUI.color = new Color(0.50f, 0.52f, 0.56f, 0.60f);
                        Text.Anchor = TextAnchor.MiddleCenter;
                        PKC_UI.Label(cellR, "—");
                        Text.Anchor = TextAnchor.UpperLeft;
                        GUI.color = Color.white;
                    }
                    else
                    {
                        bool dis = cp.IsWorkKeyDisabled(wk);
                        GUI.color = dis ? new Color(0.66f, 0.54f, 0.54f)
                            : (lv >= 4 ? new Color(1.0f, 0.88f, 0.48f)
                            : (lv == 3 ? new Color(0.62f, 0.94f, 0.72f) : new Color(0.72f, 0.86f, 1.0f)));
                        string bText = string.Format("{0}{1}", lv, dis ? "×" : "✓");
                        if (PKC_UI.ButtonText(cellR, bText, true, true, true, null))
                        {
                            cp.SetWorkKeyDisabled(wk, !dis);
                        }
                        GUI.color = Color.white;
                        PKC_UI.TipRegion(cellR, new TipSignal(
                            string.Format("{0} · {1}适性 Lv.{2}｜当前：{3}\n点击单独开启或关闭此工种。",
                                p.LabelShortCap, wl, lv, dis ? "已禁用" : "已启用")));
                    }
                }
                Text.Font = GameFont.Small;
                cx += colWorkTotalW;

                // 5. AI 战术模板 + 肉盾援护一键开关
                Rect tacR = new Rect(cx + 2f, r.y + 10f, 52f, 26f);
                if (PKC_UI.ButtonText(tacR, GetShortAiLabel(cp.aiTacticPreset), true, true, true, null))
                {
                    cp.aiTacticPreset = (cp.aiTacticPreset + 1) % 4;
                }
                PKC_UI.TipRegion(tacR, new TipSignal("当前AI战术：" + PokemonAiTacticHelper.GetLabel(cp.aiTacticPreset) + "\n点击循环切换（全力/强化/控场/辅助）"));

                Rect guardR = new Rect(cx + 56f, r.y + 10f, 34f, 26f);
                GUI.color = cp.tankGuardMode ? new Color(0.55f, 0.88f, 1.0f) : new Color(0.68f, 0.68f, 0.72f);
                if (PKC_UI.ButtonText(guardR, cp.tankGuardMode ? "盾✓" : "盾—", true, true, true, null))
                {
                    cp.tankGuardMode = !cp.tankGuardMode;
                }
                GUI.color = Color.white;
                PKC_UI.TipRegion(guardR, new TipSignal("肉盾铁壁援护姿态：开启后主动吸引 6 格仇恨并分担 35% 友军伤害。"));
                cx += colTacticW;

                // 6. 携带道具 + [补]
                string heldShort = string.IsNullOrEmpty(cp.heldItemDefName) ? "—" : PokemonHeldItemHelper.GetHeldItemLabel(cp.heldItemDefName);
                if (heldShort.Length > 5) heldShort = heldShort.Substring(0, 5);
                if (!string.IsNullOrEmpty(cp.preferredHeldItemDefName)) heldShort += "[补]";
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = !string.IsNullOrEmpty(cp.preferredHeldItemDefName) ? new Color(0.65f, 0.96f, 0.72f) : new Color(0.86f, 0.88f, 0.92f);
                PKC_UI.Label(new Rect(cx + 2f, r.y + 8f, colHeldW - 4f, 30f), heldShort);
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                cx += colHeldW;

                // 7. 管理面板按钮 + 当前执行任务
                if (PKC_UI.ButtonText(new Rect(cx + 2f, r.y + 10f, 46f, 26f), "面板", true, true, true, null))
                {
                    Find.WindowStack.Add(new Dialog_PokemonMoveManager(p));
                }
                string jobLabel = p.CurJob != null && p.CurJob.def != null ? p.CurJob.def.reportString : "自由活动";
                if (cp.assignedWatchPostId >= 0 && (string.IsNullOrEmpty(jobLabel) || jobLabel == "自由活动"))
                {
                    jobLabel = "驻守瞭望防线";
                }
                if (string.IsNullOrEmpty(jobLabel)) jobLabel = "执行任务";
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.82f, 0.88f, 0.94f);
                PKC_UI.Label(new Rect(cx + 52f, r.y + 8f, Math.Max(40f, viewW - cx - 54f), 30f), jobLabel);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            Widgets.EndScrollView();
        }
    }
}
