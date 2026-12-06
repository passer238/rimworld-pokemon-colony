using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public class Dialog_PokemonLeague : Window
    {
        private readonly Map map;
        private readonly IntVec3 gymPos;
        private readonly List<PokemonLeagueRegionDef> regions;
        private int selectedRegionIdx = 0;
        private int selectedStageIdx = 0;
        private Vector2 stageScroll = Vector2.zero;

        public override Vector2 InitialSize
        {
            get { return new Vector2(820f, 580f); }
        }

        public Dialog_PokemonLeague(Map map, IntVec3 gymPos)
        {
            this.map = map;
            this.gymPos = gymPos;
            this.doCloseX = true;
            this.forcePause = true;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = false;

            this.regions = new List<PokemonLeagueRegionDef>(DefDatabase<PokemonLeagueRegionDef>.AllDefsListForReading);
            this.regions.Sort(delegate(PokemonLeagueRegionDef a, PokemonLeagueRegionDef b)
            {
                return a.generation.CompareTo(b.generation);
            });
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_PokemonColony gc = GameComponent_PokemonColony.Instance;
            int clearedTotal = gc != null ? gc.clearedLeagueStages.Count : 0;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 180f, 34f), "九大地区道馆与联盟远征");
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(inRect.xMax - 220f, inRect.y, 200f, 34f), string.Format("总通关：{0} / 129 场", clearedTotal));
            Text.Anchor = TextAnchor.UpperLeft;

            if (this.regions.Count == 0)
            {
                Widgets.Label(new Rect(inRect.x, inRect.y + 50f, inRect.width, 30f), "未加载地区道馆数据。");
                return;
            }

            float tabY = inRect.y + 42f;
            float tabW = (inRect.width - 8f * (this.regions.Count - 1)) / this.regions.Count;
            for (int i = 0; i < this.regions.Count; i++)
            {
                Rect r = new Rect(inRect.x + i * (tabW + 8f), tabY, tabW, 30f);
                bool active = i == this.selectedRegionIdx;
                if (active)
                {
                    Widgets.DrawBoxSolid(r, new Color(0.24f, 0.42f, 0.30f, 0.9f));
                }
                string label = this.regions[i].label.Replace("地区", "");
                if (Widgets.ButtonText(r, label, !active, true, true, null))
                {
                    this.selectedRegionIdx = i;
                    this.selectedStageIdx = 0;
                    this.stageScroll = Vector2.zero;
                }
            }

            PokemonLeagueRegionDef region = this.regions[this.selectedRegionIdx];
            float contentY = tabY + 42f;
            float contentH = inRect.height - (contentY - inRect.y) - 10f;

            Rect leftOut = new Rect(inRect.x, contentY, 330f, contentH);
            Widgets.DrawBoxSolid(leftOut, new Color(0.12f, 0.14f, 0.15f, 0.7f));
            Rect leftView = new Rect(0f, 0f, leftOut.width - 18f, region.stages.Count * 36f);
            Widgets.BeginScrollView(leftOut, ref this.stageScroll, leftView, true);
            for (int i = 0; i < region.stages.Count; i++)
            {
                LeagueStageEntry st = region.stages[i];
                bool isSel = i == this.selectedStageIdx;
                bool cleared = gc != null && gc.IsStageCleared(st.stageId);
                Rect row = new Rect(4f, i * 36f + 2f, leftView.width - 6f, 32f);
                if (isSel)
                {
                    Widgets.DrawBoxSolid(row, new Color(0.26f, 0.44f, 0.32f, 0.85f));
                }
                string prefix = cleared ? "✓ " : "· ";
                string rowText = string.Format("{0}[{1}] {2}", prefix, st.stageTypeLabel, st.trainerName);
                if (Widgets.ButtonText(row, rowText, !isSel, true, true, TextAnchor.MiddleLeft))
                {
                    this.selectedStageIdx = i;
                }
            }
            Widgets.EndScrollView();

            Rect rightBox = new Rect(leftOut.xMax + 14f, contentY, inRect.width - leftOut.width - 14f, contentH);
            Widgets.DrawBoxSolid(rightBox, new Color(0.14f, 0.16f, 0.18f, 0.75f));
            Rect inner = rightBox.ContractedBy(14f);

            if (region.stages.Count > 0 && this.selectedStageIdx < region.stages.Count)
            {
                LeagueStageEntry st = region.stages[this.selectedStageIdx];
                bool cleared = gc != null && gc.IsStageCleared(st.stageId);

                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(inner.x, inner.y, inner.width, 32f),
                    string.Format("{0} · {1} {2}", region.label, st.stageTypeLabel, st.trainerName));
                Text.Font = GameFont.Small;

                Widgets.Label(new Rect(inner.x, inner.y + 38f, inner.width, 24f),
                    string.Format("通关状态：{0}    出战规模：{1} 只宝可梦",
                        cleared ? "已获胜通关" : "尚未征服", st.party.Count));

                Widgets.Label(new Rect(inner.x, inner.y + 72f, inner.width, 24f), "对手出战阵容：");
                float y = inner.y + 100f;
                for (int i = 0; i < st.party.Count; i++)
                {
                    LeaguePartyMember mem = st.party[i];
                    Widgets.Label(new Rect(inner.x + 12f, y, inner.width - 12f, 24f),
                        string.Format("{0}. {1}  （Lv.{2}）", i + 1, mem.speciesLabel, mem.level));
                    y += 26f;
                }

                string rewardHint = st.isLeague
                    ? "胜利奖励：道馆徽章 + 神奇糖果 ×3 + 高级球 ×5 + 随机进化石 + 首通必得大师球！"
                    : "胜利奖励：道馆徽章 + 神奇糖果 ×2 + 高级球 ×3 + 随机进化石（30%概率附带大师球）";
                Widgets.Label(new Rect(inner.x, inner.yMax - 95f, inner.width, 44f), rewardHint);

                Rect btn = new Rect(inner.x, inner.yMax - 42f, inner.width, 40f);
                bool busy = gc != null && !string.IsNullOrEmpty(gc.activeStageId);
                if (Widgets.ButtonText(btn, busy ? "当前已有试炼进行中..." : "发起道馆/联盟挑战", true, true, !busy, null))
                {
                    if (!busy && gc != null && gc.StartLeagueChallenge(this.map, this.gymPos, region, st))
                    {
                        this.Close(true);
                    }
                }
            }
        }
    }
}
