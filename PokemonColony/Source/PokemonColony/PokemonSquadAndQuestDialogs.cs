using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace PokemonColony
{
    public class Dialog_PokemonSquad : Window
    {
        private readonly Map map;
        private Vector2 memberScroll = Vector2.zero;
        private Vector2 candidateScroll = Vector2.zero;
        private int selectedSquadIndex = 0;
        private bool renaming = false;
        private string renameBuffer = "";

        public Dialog_PokemonSquad(Map map)
        {
            this.map = map;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(1040f, 780f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            if (this.map == null || gc == null)
            {
                this.Close(true);
                return;
            }
            gc.GetOrCreateDefaultSquad();
            if (this.selectedSquadIndex < 0) this.selectedSquadIndex = 0;
            if (this.selectedSquadIndex >= gc.squads.Count) this.selectedSquadIndex = gc.squads.Count - 1;
            PokemonSquad cur = gc.squads[this.selectedSquadIndex];

            List<Pawn> mapPokemon = new List<Pawn>();
            List<Pawn> spawned = this.map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn p = spawned[i];
                if (p != null && !p.Dead && p.TryGetComp<CompPokemon>() != null)
                {
                    mapPokemon.Add(p);
                }
            }

            List<Thing_FilledPokeBall> mapBalls = new List<Thing_FilledPokeBall>();
            List<Thing> ballThings = PokemonDefOf.PKC_FilledPokeBall != null
                ? this.map.listerThings.ThingsOfDef(PokemonDefOf.PKC_FilledPokeBall)
                : new List<Thing>();
            for (int i = 0; i < ballThings.Count; i++)
            {
                Thing_FilledPokeBall fb = ballThings[i] as Thing_FilledPokeBall;
                if (fb != null && !fb.Destroyed && fb.Spawned && fb.ContainedPawn != null)
                {
                    mapBalls.Add(fb);
                }
            }

            List<Building_PokemonPC> pcs = new List<Building_PokemonPC>();
            foreach (Building_PokemonPC pc in this.map.listerBuildings.AllBuildingsColonistOfClass<Building_PokemonPC>())
            {
                if (pc != null && pc.Spawned) pcs.Add(pc);
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 120f, 32f), "宝可梦编队管理");
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.76f, 0.88f, 0.97f);
            Widgets.Label(new Rect(inRect.x, inRect.y + 30f, inRect.width, 20f),
                string.Format("当前编队：{0}（{1} 只）｜共 {2} 个编队",
                    cur.name, cur.memberIds.Count, gc.squads.Count));
            GUI.color = Color.white;

            float y = inRect.y + 54f;

            // ==================== 编队选择标签 ====================
            float tabW = 148f;
            float tabH = 28f;
            int perRow = Math.Max(1, Mathf.FloorToInt((inRect.width + 4f) / (tabW + 4f)));
            for (int i = 0; i < gc.squads.Count; i++)
            {
                int col = i % perRow;
                int row = i / perRow;
                Rect tabR = new Rect(inRect.x + col * (tabW + 4f), y + row * (tabH + 4f), tabW, tabH);
                PokemonSquad squad = gc.squads[i];
                bool selected = i == this.selectedSquadIndex;
                Color oldColor = GUI.color;
                GUI.color = selected ? new Color(1f, 0.88f, 0.48f) : Color.white;
                string tabLabel = string.Format("{0} ({1})", squad.name, squad.memberIds.Count);
                if (Widgets.ButtonText(tabR, tabLabel, true, true, true, null))
                {
                    this.selectedSquadIndex = i;
                    this.renaming = false;
                }
                GUI.color = oldColor;
            }
            int tabRows = Mathf.Max(1, Mathf.CeilToInt(gc.squads.Count / (float)perRow));
            y += tabRows * (tabH + 4f) + 2f;

            // ==================== 新建 / 重命名 / 删除 ====================
            if (this.renaming)
            {
                this.renameBuffer = Widgets.TextField(new Rect(inRect.x, y, 260f, 28f), this.renameBuffer ?? "");
                if (Widgets.ButtonText(new Rect(inRect.x + 266f, y, 58f, 28f), "确定", true, true, true, null))
                {
                    string trimmed = (this.renameBuffer ?? "").Trim();
                    if (trimmed.Length > 0)
                    {
                        cur.name = trimmed.Length > 24 ? trimmed.Substring(0, 24) : trimmed;
                    }
                    this.renaming = false;
                }
                if (Widgets.ButtonText(new Rect(inRect.x + 330f, y, 58f, 28f), "取消", true, true, true, null))
                {
                    this.renaming = false;
                }
            }
            else
            {
                if (Widgets.ButtonText(new Rect(inRect.x, y, 112f, 28f), "+ 新建编队", true, true, true, null))
                {
                    gc.CreateSquad(gc.NextSquadName());
                    this.selectedSquadIndex = gc.squads.Count - 1;
                }
                if (Widgets.ButtonText(new Rect(inRect.x + 118f, y, 112f, 28f), "重命名当前", true, true, true, null))
                {
                    this.renaming = true;
                    this.renameBuffer = cur.name;
                }
                if (Widgets.ButtonText(new Rect(inRect.x + 236f, y, 112f, 28f), "删除当前编队", true, true, true, null))
                {
                    if (gc.squads.Count <= 1)
                    {
                        Messages.Message("至少需要保留 1 个编队。", MessageTypeDefOf.RejectInput, false);
                    }
                    else
                    {
                        PokemonSquad toDelete = cur;
                        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                            string.Format("确定删除编队【{0}】？该编队内的宝可梦会回到未编队状态，不会被伤害或删除。", toDelete.name),
                            delegate
                            {
                                gc.DeleteSquad(toDelete);
                                this.selectedSquadIndex = Mathf.Clamp(this.selectedSquadIndex, 0, Mathf.Max(0, gc.squads.Count - 1));
                            },
                            true, null));
                    }
                }
            }
            y += 36f;

            // ==================== 编队快捷指令 ====================
            float btnW = (inRect.width - 28f) / 5f;
            if (Widgets.ButtonText(new Rect(inRect.x, y, btnW, 28f), "框选本编队", true, true, true, null))
            {
                Find.Selector.ClearSelection();
                int selCount = 0;
                for (int i = 0; i < mapPokemon.Count; i++)
                {
                    if (cur.Contains(mapPokemon[i].thingIDNumber))
                    {
                        Find.Selector.Select(mapPokemon[i], true, true);
                        selCount++;
                    }
                }
                if (selCount == 0)
                {
                    Messages.Message("当前地图没有处于释放状态的本编队成员。", MessageTypeDefOf.RejectInput, false);
                }
            }
            if (Widgets.ButtonText(new Rect(inRect.x + (btnW + 7f), y, btnW, 28f), "本队：主动迎敌", true, true, true, null))
            {
                this.SetSquadStance(cur, mapPokemon, 0, "主动迎敌");
            }
            if (Widgets.ButtonText(new Rect(inRect.x + (btnW + 7f) * 2f, y, btnW, 28f), "本队：跟随主人", true, true, true, null))
            {
                this.SetSquadStance(cur, mapPokemon, 1, "跟随主人");
            }
            if (Widgets.ButtonText(new Rect(inRect.x + (btnW + 7f) * 3f, y, btnW, 28f), "本队：原地坚守", true, true, true, null))
            {
                this.SetSquadStance(cur, mapPokemon, 2, "原地坚守");
            }
            if (Widgets.ButtonText(new Rect(inRect.x + (btnW + 7f) * 4f, y, btnW, 28f), "本队太晶/停工", true, true, true, null))
            {
                List<FloatMenuOption> qOpts = new List<FloatMenuOption>();
                qOpts.Add(new FloatMenuOption("本编队暂停营地打工（专注战斗待命）", delegate
                {
                    this.SetSquadAutoWork(cur, mapPokemon, false);
                }));
                qOpts.Add(new FloatMenuOption("本编队开启营地打工", delegate
                {
                    this.SetSquadAutoWork(cur, mapPokemon, true);
                }));
                qOpts.Add(new FloatMenuOption("本编队就绪成员同步触发太晶化", delegate
                {
                    int act = 0;
                    for (int i = 0; i < mapPokemon.Count; i++)
                    {
                        Pawn mp = mapPokemon[i];
                        CompPokemon cp = mp.TryGetComp<CompPokemon>();
                        if (cp != null && cur.Contains(mp.thingIDNumber) && Find.TickManager.TicksGame >= cp.nextTeraTick)
                        {
                            cp.ActivateTerastallize(mp);
                            act++;
                        }
                    }
                    Messages.Message(string.Format("已为本编队 {0} 只成员同步展开太晶化！", act), MessageTypeDefOf.PositiveEvent, false);
                }));
                for (int ti = 0; ti < PokemonAiTacticHelper.TacticCount; ti++)
                {
                    int pickTactic = ti;
                    qOpts.Add(new FloatMenuOption("本编队切换 AI 战术：" + PokemonAiTacticHelper.GetLabel(pickTactic), delegate
                    {
                        int tc = 0;
                        for (int i = 0; i < mapPokemon.Count; i++)
                        {
                            Pawn mp = mapPokemon[i];
                            CompPokemon cp = mp.TryGetComp<CompPokemon>();
                            if (cp != null && cur.Contains(mp.thingIDNumber))
                            {
                                cp.aiTacticPreset = pickTactic;
                                tc++;
                            }
                        }
                        Messages.Message(string.Format("已将本编队 {0} 名成员 AI 战术切换为【{1}】！", tc, PokemonAiTacticHelper.GetLabel(pickTactic)),
                            MessageTypeDefOf.PositiveEvent, false);
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(qOpts));
            }
            y += 34f;

            float halfBtnW = (inRect.width - 10f) * 0.5f;
            if (Widgets.ButtonText(new Rect(inRect.x, y, halfBtnW, 28f), "一键收回本编队地图成员进精灵球", true, true, true, null))
            {
                int recalled = 0;
                for (int i = 0; i < mapPokemon.Count; i++)
                {
                    Pawn mp = mapPokemon[i];
                    if (cur.Contains(mp.thingIDNumber) && !mp.Dead)
                    {
                        if (Thing_FilledPokeBall.CreateFromPawn(mp, this.map, mp.Position) != null)
                        {
                            recalled++;
                        }
                    }
                }
                Messages.Message(string.Format("已将 {0} 只本编队成员收回随身精灵球。", recalled), MessageTypeDefOf.PositiveEvent, false);
            }
            if (Widgets.ButtonText(new Rect(inRect.x + halfBtnW + 10f, y, halfBtnW, 28f), "一键放出本编队全部成员（含地面球与电脑箱）", true, true, true, null))
            {
                int released = 0;
                for (int i = 0; i < mapBalls.Count; i++)
                {
                    Thing_FilledPokeBall fb = mapBalls[i];
                    if (fb.ContainedPawn != null && cur.Contains(fb.ContainedPawn.thingIDNumber))
                    {
                        if (fb.ReleasePawn(this.map, fb.Position)) released++;
                    }
                }
                for (int pi = 0; pi < pcs.Count; pi++)
                {
                    Building_PokemonPC pc = pcs[pi];
                    List<Pawn> pull = new List<Pawn>();
                    for (int k = 0; k < pc.storedPawns.Count; k++)
                    {
                        Pawn sp = pc.storedPawns[k];
                        if (sp != null && cur.Contains(sp.thingIDNumber)) pull.Add(sp);
                    }
                    for (int k = 0; k < pull.Count; k++)
                    {
                        if (pc.WithdrawPawn(pull[k])) released++;
                    }
                }
                Messages.Message(string.Format("已从精灵球/电脑箱召唤 {0} 只本编队成员上线出战！", released), MessageTypeDefOf.PositiveEvent, false);
            }
            y += 36f;

            // ==================== 当前编队阵型共鸣 ====================
            List<SquadSynergyInfo> synergies = PokemonSquadSynergyHelper.GetActiveSynergies(this.map, cur);
            Widgets.Label(new Rect(inRect.x, y, 168f, 22f), "【本编队阵型共鸣】");
            if (synergies.Count > 0)
            {
                string synText = "";
                for (int si = 0; si < synergies.Count; si++)
                {
                    if (si > 0) synText += "  ";
                    synText += synergies[si].title + synergies[si].desc;
                }
                GUI.color = new Color(1.0f, 0.88f, 0.42f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(inRect.x + 170f, y + 3f, inRect.width - 170f, 20f), synText);
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
            else
            {
                GUI.color = new Color(0.62f, 0.66f, 0.72f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(inRect.x + 170f, y + 3f, inRect.width - 170f, 20f),
                    "阵型未激活：本编队至少需要 2 只在线成员，并搭配 火+草 / 水+电 / 岩地钢 / 冰水 / 超能暗影 / 龙妖 等组合");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
            y += 26f;

            // ==================== 当前编队成员（滚动显示） ====================
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 22f),
                string.Format("【当前编队成员（{0} 只）】", cur.memberIds.Count));
            y += 24f;
            float memberAreaH = Mathf.Clamp(cur.memberIds.Count * 50f + 4f, 92f, 220f);
            Rect memberArea = new Rect(inRect.x, y, inRect.width, memberAreaH);
            Widgets.DrawBoxSolid(memberArea, new Color(1f, 1f, 1f, 0.035f));
            float memberViewW = memberArea.width - 18f;
            Rect memberView = new Rect(0f, 0f, memberViewW, Math.Max(memberArea.height, cur.memberIds.Count * 50f));
            Widgets.BeginScrollView(memberArea, ref this.memberScroll, memberView, true);
            List<int> memberIds = new List<int>(cur.memberIds);
            for (int i = 0; i < memberIds.Count; i++)
            {
                int pid = memberIds[i];
                string locTag;
                Pawn member = this.LocateSquadMember(pid, mapPokemon, mapBalls, pcs, out locTag);
                Rect r = new Rect(0f, i * 50f, memberViewW, 48f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                if (member != null)
                {
                    CompPokemon cp = member.TryGetComp<CompPokemon>();
                    int lv = cp != null ? cp.EffectiveLevel : 1;
                    string tera = cp != null ? cp.GetTeraType() : "一般";
                    string heldName = "无";
                    if (cp != null && !string.IsNullOrEmpty(cp.heldItemDefName))
                    {
                        ThingDef htd = DefDatabase<ThingDef>.GetNamed(cp.heldItemDefName, false);
                        heldName = htd != null ? htd.label : cp.heldItemDefName;
                    }
                    string prefix = cp != null && cp.isAlpha ? "[霸]" : (cp != null && cp.isShiny ? "★" : "");
                    string line1 = string.Format("{0}. {1}{2} Lv.{3}", i + 1, prefix, member.LabelShortCap, lv);
                    PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 4f, r.width - 176f, 22f), member, line1,
                        GameFont.Small, null, null);

                    GUI.color = new Color(0.74f, 0.86f, 0.96f);
                    Text.Font = GameFont.Tiny;
                    Widgets.Label(new Rect(r.x + 8f, r.y + 26f, r.width - 176f, 18f),
                        string.Format("位置:{0}｜太晶:{1}｜携带:{2}｜{3}", locTag, tera, heldName,
                            cp != null ? PokemonRimTraitHelper.FormatTraitsLine(cp.rimTraits) : ""));
                    Text.Font = GameFont.Small;
                    GUI.color = Color.white;

                    if (member.Spawned && Widgets.ButtonText(new Rect(r.xMax - 158f, r.y + 10f, 48f, 26f), "定位", true, true, true, null))
                    {
                        CameraJumper.TryJumpAndSelect(member);
                    }
                    if (member.Spawned && cp != null && Widgets.ButtonText(new Rect(r.xMax - 106f, r.y + 10f, 48f, 26f), "换装", true, true, true, null))
                    {
                        this.OpenQuickEquipMenu(member, cp);
                    }
                    if (Widgets.ButtonText(new Rect(r.xMax - 54f, r.y + 10f, 48f, 26f), "移出", true, true, true, null))
                    {
                        gc.RemoveFromSquad(pid, cur);
                        break;
                    }
                }
                else
                {
                    Widgets.Label(new Rect(r.x + 8f, r.y + 6f, r.width - 176f, 36f), "队员不在当前地图 / 精灵球 / 电脑箱中");
                    if (Widgets.ButtonText(new Rect(r.xMax - 54f, r.y + 10f, 48f, 26f), "清理", true, true, true, null))
                    {
                        gc.RemoveFromSquad(pid, cur);
                        break;
                    }
                }
            }
            if (cur.memberIds.Count == 0)
            {
                GUI.color = new Color(0.62f, 0.66f, 0.72f);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(memberArea, "本编队还没有成员，可从下方列表编入宝可梦。");
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            Widgets.EndScrollView();
            y += memberAreaH + 8f;

            // ==================== 候补成员 ====================
            List<KeyValuePair<Pawn, string>> candidates = new List<KeyValuePair<Pawn, string>>();
            for (int i = 0; i < mapPokemon.Count; i++)
            {
                if (!cur.Contains(mapPokemon[i].thingIDNumber))
                {
                    candidates.Add(new KeyValuePair<Pawn, string>(mapPokemon[i], "地图在营"));
                }
            }
            for (int i = 0; i < mapBalls.Count; i++)
            {
                Pawn bp = mapBalls[i].ContainedPawn;
                if (bp != null && !cur.Contains(bp.thingIDNumber))
                {
                    candidates.Add(new KeyValuePair<Pawn, string>(bp, "精灵球中"));
                }
            }
            for (int pi = 0; pi < pcs.Count; pi++)
            {
                Building_PokemonPC pc = pcs[pi];
                for (int k = 0; k < pc.storedPawns.Count; k++)
                {
                    Pawn sp = pc.storedPawns[k];
                    if (sp != null && !sp.Dead && !cur.Contains(sp.thingIDNumber))
                    {
                        candidates.Add(new KeyValuePair<Pawn, string>(sp, "电脑箱"));
                    }
                }
            }

            Widgets.Label(new Rect(inRect.x, y, inRect.width, 22f),
                string.Format("【可编入当前编队（地图 / 精灵球 / 电脑箱 共 {0} 只）】", candidates.Count));
            y += 24f;

            Rect listR = new Rect(inRect.x, y, inRect.width, Math.Max(60f, inRect.height - y - 42f));
            float rowH = 44f;
            float viewW = listR.width - 18f;
            Rect viewR = new Rect(0f, 0f, viewW, Math.Max(listR.height, candidates.Count * rowH));
            Widgets.BeginScrollView(listR, ref this.candidateScroll, viewR, true);
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn cpawn = candidates[i].Key;
                string loc = candidates[i].Value;
                CompPokemon cp = cpawn.TryGetComp<CompPokemon>();
                Rect r = new Rect(0f, i * rowH, viewW, rowH - 3f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                string prefix = cp != null && cp.isAlpha ? "[霸]" : (cp != null && cp.isShiny ? "★" : "");
                string typeStr = cp != null ? (string.IsNullOrEmpty(cp.Props.secondaryType) ? cp.Props.primaryType : (cp.Props.primaryType + "/" + cp.Props.secondaryType)) : "";
                string line = string.Format("{0}{1}（Lv.{2}｜{3}｜来源：{4}｜太晶：{5}）",
                    prefix, cpawn.LabelShortCap, cp != null ? cp.EffectiveLevel : 1, typeStr, loc,
                    cp != null ? cp.GetTeraType() : "一般");
                PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 10f, viewW - 142f, 24f), cpawn, line,
                    GameFont.Small, null, null);
                if (Widgets.ButtonText(new Rect(r.xMax - 122f, r.y + 7f, 114f, 28f), "编入当前编队", true, true, true, null))
                {
                    gc.AddToSquad(cpawn.thingIDNumber, cur);
                    break;
                }
            }
            if (candidates.Count == 0)
            {
                GUI.color = new Color(0.62f, 0.66f, 0.72f);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(listR, "当前没有可编入的宝可梦（地图 / 精灵球 / 电脑箱均已编入编队）。");
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            Widgets.EndScrollView();
        }

        private Pawn LocateSquadMember(int pawnId, List<Pawn> mapPokemon, List<Thing_FilledPokeBall> mapBalls, List<Building_PokemonPC> pcs, out string locTag)
        {
            for (int i = 0; i < mapPokemon.Count; i++)
            {
                if (mapPokemon[i].thingIDNumber == pawnId)
                {
                    locTag = "在营中";
                    return mapPokemon[i];
                }
            }
            for (int i = 0; i < mapBalls.Count; i++)
            {
                if (mapBalls[i].ContainedPawn != null && mapBalls[i].ContainedPawn.thingIDNumber == pawnId)
                {
                    locTag = "精灵球";
                    return mapBalls[i].ContainedPawn;
                }
            }
            for (int pi = 0; pi < pcs.Count; pi++)
            {
                for (int k = 0; k < pcs[pi].storedPawns.Count; k++)
                {
                    Pawn sp = pcs[pi].storedPawns[k];
                    if (sp != null && sp.thingIDNumber == pawnId)
                    {
                        locTag = "电脑箱";
                        return sp;
                    }
                }
            }
            locTag = "离线";
            return null;
        }

        private void SetSquadStance(PokemonSquad squad, List<Pawn> mapPokemon, int stance, string label)
        {
            int cnt = 0;
            for (int i = 0; i < mapPokemon.Count; i++)
            {
                Pawn mp = mapPokemon[i];
                if (squad == null || !squad.Contains(mp.thingIDNumber)) continue;
                CompPokemon cp = mp.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    cp.combatStance = stance;
                    if (stance == 2) cp.holdPosition = mp.Position;
                    cnt++;
                }
            }
            Messages.Message(string.Format("已将本编队地图上 {0} 名成员切换为【{1}】姿态！", cnt, label), MessageTypeDefOf.PositiveEvent, false);
        }

        private void SetSquadAutoWork(PokemonSquad squad, List<Pawn> mapPokemon, bool enableWork)
        {
            int cnt = 0;
            for (int i = 0; i < mapPokemon.Count; i++)
            {
                Pawn mp = mapPokemon[i];
                if (squad == null || !squad.Contains(mp.thingIDNumber)) continue;
                CompPokemon cp = mp.TryGetComp<CompPokemon>();
                if (cp != null)
                {
                    cp.autoWorkEnabled = enableWork;
                    cnt++;
                }
            }
            Messages.Message(string.Format("已将本编队 {0} 名成员设定为：{1}。", cnt, enableWork ? "恢复营地打工" : "暂停打工专心战斗"),
                MessageTypeDefOf.PositiveEvent, false);
        }

        private void OpenQuickEquipMenu(Pawn member, CompPokemon cp)
        {
            if (member == null || cp == null || this.map == null || this.map.listerThings == null) return;
            List<FloatMenuOption> opts = new List<FloatMenuOption>();

            if (!string.IsNullOrEmpty(cp.heldItemDefName))
            {
                ThingDef curTd = DefDatabase<ThingDef>.GetNamed(cp.heldItemDefName, false);
                string curLbl = curTd != null ? curTd.label : cp.heldItemDefName;
                string equipDef = cp.heldItemDefName;
                opts.Add(new FloatMenuOption(string.Format("卸下当前【{0}】到地面", curLbl), delegate
                {
                    if (PokemonHeldItemHelper.UnequipHeldItem(member, cp))
                    {
                        Messages.Message(string.Format("已卸下 {0} 携带的【{1}】。", member.LabelShortCap, curLbl),
                            member, MessageTypeDefOf.NeutralEvent, false);
                    }
                }));
                bool isLocked = string.Equals(cp.preferredHeldItemDefName, equipDef, StringComparison.Ordinal);
                opts.Add(new FloatMenuOption(
                    isLocked ? string.Format("取消自动补货锁定（当前：【{0}】）", curLbl) : string.Format("锁定【{0}】为战后自动补货", curLbl),
                    delegate
                    {
                        cp.preferredHeldItemDefName = isLocked ? "" : equipDef;
                        Messages.Message(
                            isLocked
                                ? string.Format("已取消 {0} 的携带道具自动补货。", member.LabelShortCap)
                                : string.Format("已锁定 {0} 自动补货【{1}】（消耗后脱战自动补装）。", member.LabelShortCap, curLbl),
                            member, MessageTypeDefOf.PositiveEvent, false
                        );
                    }
                ));
            }
            else if (!string.IsNullOrEmpty(cp.preferredHeldItemDefName))
            {
                ThingDef prefTd = DefDatabase<ThingDef>.GetNamed(cp.preferredHeldItemDefName, false);
                string prefLbl = prefTd != null ? prefTd.label : cp.preferredHeldItemDefName;
                opts.Add(new FloatMenuOption(string.Format("取消自动补货锁定（当前：【{0}】）", prefLbl), delegate
                {
                    cp.preferredHeldItemDefName = "";
                    Messages.Message(string.Format("已取消 {0} 的携带道具自动补货。", member.LabelShortCap),
                        member, MessageTypeDefOf.NeutralEvent, false);
                }));
            }

            Dictionary<string, Thing> samples = new Dictionary<string, Thing>();
            Dictionary<string, int> counts = new Dictionary<string, int>();
            List<Thing> allThings = this.map.listerThings.AllThings;
            for (int i = 0; i < allThings.Count; i++)
            {
                Thing t = allThings[i];
                if (t == null || t.Destroyed || !t.Spawned || t.def == null || t.stackCount <= 0) continue;
                if (t.IsForbidden(Faction.OfPlayer)) continue;
                if (!PokemonHeldItemHelper.IsEquipableHeldItem(t.def.defName)) continue;
                string dn = t.def.defName;
                if (!samples.ContainsKey(dn))
                {
                    samples[dn] = t;
                    counts[dn] = t.stackCount;
                }
                else
                {
                    counts[dn] = counts[dn] + t.stackCount;
                }
            }

            foreach (KeyValuePair<string, Thing> kv in samples)
            {
                Thing sample = kv.Value;
                int totalCnt = counts[kv.Key];
                ThingDef itemTd = sample.def;
                opts.Add(new FloatMenuOption(string.Format("装备【{0}】（营地库存 {1}）", itemTd.LabelCap, totalCnt), delegate
                {
                    if (sample.Destroyed || !sample.Spawned || sample.stackCount <= 0)
                    {
                        Messages.Message(string.Format("【{0}】已被取走或消耗。", itemTd.LabelCap), MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    sample.SplitOff(1).Destroy(DestroyMode.Vanish);
                    PokemonHeldItemHelper.EquipHeldItem(member, cp, itemTd.defName, true);
                    Messages.Message(string.Format("已为 {0} 快速换装【{1}】！", member.LabelShortCap, itemTd.LabelCap),
                        member, MessageTypeDefOf.PositiveEvent, false);
                }));
            }

            if (opts.Count == 0)
            {
                Messages.Message("当前地图中没有处于可用状态的宝可梦携带道具。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new FloatMenu(opts));
        }
    }

    public class Dialog_PokemonQuests : Window
    {
        private readonly Map map;

        public Dialog_PokemonQuests(Map map)
        {
            this.map = map;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(780f, 520f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            if (this.map == null || gc == null)
            {
                this.Close(true);
                return;
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "宝可梦联盟委托板（原版派系外交 & 赏金行动）");
            Text.Font = GameFont.Small;
            if (Widgets.ButtonText(new Rect(inRect.xMax - 144f, inRect.y, 136f, 30f), "传说远征", true, true, true, null))
            {
                Find.WindowStack.Add(new Dialog_PokemonLegendQuests(this.map));
            }

            float y = inRect.y + 40f;
            Faction leagueFac = gc.GetLeagueFaction();
            Faction rocketFac = gc.GetRocketFaction();
            Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 64f), new Color(1f, 1f, 1f, 0.05f));
            string leagueStr = leagueFac != null
                ? string.Format("联盟友好派系：【{0}】   当前好感度：{1}（{2}）", leagueFac.Name, leagueFac.PlayerGoodwill, leagueFac.PlayerRelationKind.GetLabel())
                : "联盟友好派系：当前存档未初始化原版联盟派系（完成委托仍可获得全额空投赏金）。";
            string rocketStr = rocketFac != null
                ? string.Format("敌对盗猎派系：【{0}】   外交关系：{1}", rocketFac.Name, rocketFac.PlayerRelationKind.GetLabel())
                : "敌对盗猎派系：由地图外盗猎团与远古敌对武装代表。";
            Widgets.Label(new Rect(inRect.x + 12f, y + 6f, inRect.width - 24f, 24f), leagueStr);
            GUI.color = new Color(0.95f, 0.68f, 0.65f);
            Widgets.Label(new Rect(inRect.x + 12f, y + 32f, inRect.width - 24f, 24f), rocketStr);
            GUI.color = Color.white;
            y += 76f;

            if (!gc.hasAvailableCommission)
            {
                Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 220f), new Color(1f, 1f, 1f, 0.04f));
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(new Rect(inRect.x + 20f, y + 30f, inRect.width - 40f, 80f),
                    "当前委托板暂无悬赏单。\n你可以等待联盟不定期推送新委托，也可以立刻连线联盟护林员刷新一条最新委托！");
                Text.Anchor = TextAnchor.UpperLeft;
                if (Widgets.ButtonText(new Rect(inRect.x + (inRect.width - 240f) * 0.5f, y + 130f, 240f, 38f), "立刻接收一条联盟委托", true, true, true, null))
                {
                    gc.GenerateRandomCommission(this.map);
                }
                return;
            }

            Widgets.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 270f), new Color(0.14f, 0.18f, 0.24f, 0.85f));
            Text.Font = GameFont.Medium;
            GUI.color = gc.commissionAccepted ? new Color(0.55f, 0.96f, 0.72f) : new Color(1.0f, 0.88f, 0.45f);
            Widgets.Label(new Rect(inRect.x + 14f, y + 10f, inRect.width - 28f, 30f),
                string.Format("{0}  {1}", gc.commissionAccepted ? "[进行中]" : "[可接取]", gc.commissionTitle));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(inRect.x + 14f, y + 48f, inRect.width - 28f, 88f), gc.commissionDesc);

            string rewardHint = gc.commissionKind == 0
                ? "委托奖励：成功营救宝可梦归队 + 联盟好感 +22 + 神奇糖果/银色王冠/高级球空投"
                : (gc.commissionKind == 1
                    ? "委托奖励：白银 ×350 + 银色/金色王冠 + 太晶调和珠/大师球概率 + 联盟好感 +25"
                    : "委托奖励：白银 ×280 + 神奇糖果 ×3 + 太晶调和珠/特性膏药/招式学习器 + 联盟好感 +18");
            GUI.color = new Color(0.75f, 0.90f, 1.0f);
            Widgets.Label(new Rect(inRect.x + 14f, y + 144f, inRect.width - 28f, 36f), rewardHint);
            GUI.color = Color.white;

            if (!gc.commissionAccepted)
            {
                if (Widgets.ButtonText(new Rect(inRect.x + 14f, y + 204f, 220f, 38f), "接取并立即执行委托", true, true, true, null))
                {
                    gc.TryAcceptCommission(this.map);
                }
                if (Widgets.ButtonText(new Rect(inRect.x + 246f, y + 204f, 180f, 38f), "刷新更换其它委托", true, true, true, null))
                {
                    gc.GenerateRandomCommission(this.map);
                }
            }
            else
            {
                if (gc.commissionKind == 2)
                {
                    ThingDef td = DefDatabase<ThingDef>.GetNamed(gc.commissionTargetDefName, false);
                    int have = 0;
                    if (td != null)
                    {
                        List<Thing> things = this.map.listerThings.ThingsOfDef(td);
                        for (int ti = 0; ti < things.Count; ti++)
                        {
                            Thing t = things[ti];
                            if (t != null && !t.IsForbidden(Faction.OfPlayer)) have += t.stackCount;
                        }
                    }
                    string itemLbl = td != null ? td.label : gc.commissionTargetDefName;
                    Widgets.Label(new Rect(inRect.x + 14f, y + 180f, inRect.width - 28f, 24f),
                        string.Format("当前营地可用【{0}】库存：{1} / {2}", itemLbl, have, gc.commissionTargetCount));
                    if (Widgets.ButtonText(new Rect(inRect.x + 14f, y + 210f, 230f, 38f), "交付采样物资并领取赏金", true, true, have >= gc.commissionTargetCount, null))
                    {
                        gc.TryDeliverSupplyCommission(this.map);
                    }
                }
                else
                {
                    int aliveEnemies = gc.CountRemainingCommissionEnemies(this.map);
                    Widgets.Label(new Rect(inRect.x + 14f, y + 180f, inRect.width - 28f, 24f),
                        string.Format("战斗进展：当前地图仍剩余 {0} 名盗猎团/火箭队敌对单位。", aliveEnemies));
                    if (Widgets.ButtonText(new Rect(inRect.x + 14f, y + 210f, 180f, 38f), "放弃此战斗委托", true, true, true, null))
                    {
                        gc.CancelCommission();
                    }
                }
            }
        }
    }

    public class IncidentWorker_LeagueCommission : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)) return false;
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            return gc != null && !gc.commissionAccepted;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            if (map == null || gc == null) return false;

            gc.GenerateRandomCommission(map);
            base.SendStandardLetter(
                "联盟新委托：" + gc.commissionTitle,
                string.Format("宝可梦联盟护林员通讯站向你的殖民地发来了一项新委托：\n\n【{0}】\n{1}\n\n请打开「图鉴 -> 联盟委托板」或点击孤岛道馆上的「联盟委托板」接取执行！",
                    gc.commissionTitle, gc.commissionDesc),
                LetterDefOf.PositiveEvent,
                parms,
                LookTargets.Invalid
            );
            return true;
        }
    }
}