using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    // 8 条传说远征的轻量适配：在本地图边缘召唤对应传说宝可梦。
    public static class PokemonLegendQuestHelper
    {
        public class LegendaryRoute
        {
            public string label;
            public string kindDefName;
            public string weatherDefName;
            public string desc;
            public LegendaryRoute(string label, string kindDefName, string weatherDefName, string desc)
            {
                this.label = label;
                this.kindDefName = kindDefName;
                this.weatherDefName = weatherDefName;
                this.desc = desc;
            }
        }

        public static readonly LegendaryRoute[] Routes = new LegendaryRoute[]
        {
            new LegendaryRoute("急冻鸟·雪原寒鸣", "PKC_Articuno", "SnowHard", "极寒雪原传来冰晶振翅声，急冻鸟在暴雪中现身。"),
            new LegendaryRoute("闪电鸟·雷暴回响", "PKC_Zapdos", "RainyThunderstorm", "雷云翻涌，闪电鸟沿着落雷的轨迹俯冲而来。"),
            new LegendaryRoute("火焰鸟·熔岩余烬", "PKC_Moltres", "Clear", "天空被赤红羽翼照亮，火焰鸟在热浪中盘旋。"),
            new LegendaryRoute("超梦·基因回廊", "PKC_Mewtwo", "Clear", "实验室的警报再次响起，超梦以念力撕开了空间。"),
            new LegendaryRoute("洛奇亚·深海风暴", "PKC_Lugia", "RainyThunderstorm", "海面卷起巨大漩涡，洛奇亚从深海中升起。"),
            new LegendaryRoute("凤王·七色圣火", "PKC_HoOh", "Clear", "七色霞光穿透云层，凤王带着圣火降临。"),
            new LegendaryRoute("盖欧卡·始源之海", "PKC_Kyogre", "RainyThunderstorm", "暴雨倾盆，始源之海的力量让整片大地震颤。"),
            new LegendaryRoute("烈空坐·苍穹裂空", "PKC_Rayquaza", "Clear", "大气层裂开一道光痕，烈空坐自平流层俯冲而下。")
        };

        public static bool CanSummon(Map map)
        {
            if (map == null) return false;
            IntVec3 cell;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal, false, null);
        }

        public static bool Summon(Map map, LegendaryRoute route, out string reason)
        {
            reason = PKC_L10n.Display("");
            if (map == null || route == null) { reason = PKC_L10n.Display("没有有效地图。"); return false; }
            IntVec3 entry;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Animal, false, null))
            {
                reason = PKC_L10n.Display("地图边缘没有可用的进入点。");
                return false;
            }
            PawnKindDef kind = PawnKindDef.Named(route.kindDefName);
            if (kind == null)
            {
                reason = PKC_L10n.Display("找不到传说宝可梦定义：" + route.kindDefName);
                return false;
            }
            Pawn p = PawnGenerator.GeneratePawn(kind, null);
            if (p == null) { reason = PKC_L10n.Display("传说宝可梦生成失败。"); return false; }
            IntVec3 loc = CellFinder.RandomClosewalkCellNear(entry, map, 6, null);
            GenSpawn.Spawn(p, loc, map, WipeMode.Vanish);
            FleckMaker.ThrowLightningGlow(loc.ToVector3Shifted(), map, 2.8f);
            if (!string.IsNullOrEmpty(route.weatherDefName) && map.weatherManager != null)
            {
                WeatherDef wd = DefDatabase<WeatherDef>.GetNamed(route.weatherDefName, false);
                if (wd != null) map.weatherManager.TransitionTo(wd);
            }
            Find.LetterStack.ReceiveLetter(
                PKC_L10n.Display("传说远征：" + route.label),
                PKC_L10n.Display(route.desc + "\n\n目标已在本图边缘出现。击败或收服它，完成这次传说远征。"),
                LetterDefOf.PositiveEvent,
                new LookTargets(p)
            );
            return true;
        }
    }

    public class Dialog_PokemonLegendQuests : Window
    {
        private readonly Map map;
        private Vector2 scroll = Vector2.zero;

        public Dialog_PokemonLegendQuests(Map map)
        {
            this.map = map;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(760f, 560f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "传说远征（8 条路线）");
            Text.Font = GameFont.Small;
            PKC_UI.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 22f), "选择一条传说路线，目标会在地图边缘出现；击败或收服即可完成远征。");

            float y = inRect.y + 62f;
            float rowH = 56f;
            Rect listRect = new Rect(inRect.x, y, inRect.width, inRect.height - y - 42f);
            Rect view = new Rect(0f, 0f, listRect.width - 18f, Math.Max(listRect.height, PokemonLegendQuestHelper.Routes.Length * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);
            for (int i = 0; i < PokemonLegendQuestHelper.Routes.Length; i++)
            {
                PokemonLegendQuestHelper.LegendaryRoute r = PokemonLegendQuestHelper.Routes[i];
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));
                PKC_UI.Label(new Rect(row.x + 8f, row.y + 5f, row.width - 140f, 22f), r.label);
                GUI.color = new Color(0.74f, 0.86f, 0.96f);
                Text.Font = GameFont.Tiny;
                PKC_UI.Label(new Rect(row.x + 8f, row.y + 28f, row.width - 140f, 18f), r.desc);
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                if (PKC_UI.ButtonText(new Rect(row.xMax - 120f, row.y + 12f, 112f, 28f), "召唤目标", true, true, true, null))
                {
                    string reason;
                    if (PokemonLegendQuestHelper.Summon(this.map, r, out reason))
                    {
                        PKC_UI.Message("传说目标已出现：" + r.label, MessageTypeDefOf.PositiveEvent, false);
                    }
                    else
                    {
                        PKC_UI.Message("召唤失败：" + reason, MessageTypeDefOf.RejectInput, false);
                    }
                }
            }
            Widgets.EndScrollView();
        }
    }
}