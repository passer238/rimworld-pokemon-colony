using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // 宝可梦专用「道具栏」标签页：显示当前携带道具，并可直接装备/丢下。
    public class ITab_PokemonHeldItem : ITab
    {
        private const float SlotSize = 76f;
        private const float CellSize = 46f;
        private const float CellGap = 8f;

        private Vector2 scrollPos = Vector2.zero;
        private Thing heldIcon;
        private string heldIconKey = "";

        public ITab_PokemonHeldItem()
        {
            this.size = new Vector2(500f, 440f);
            this.labelKey = "PokemonColonyHeldItemTab";
        }

        public override bool IsVisible
        {
            get
            {
                Pawn p = this.SelPawn;
                return p != null && !p.Dead && p.TryGetComp<CompPokemon>() != null;
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = this.SelPawn;
            CompPokemon comp = pawn != null ? pawn.TryGetComp<CompPokemon>() : null;
            if (pawn == null || comp == null)
            {
                return;
            }

            Rect rect = new Rect(0f, 0f, this.size.x, this.size.y).ContractedBy(10f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 30f), "携带道具");
            Text.Font = GameFont.Small;

            float y = rect.y + 32f;
            string heldDefName = comp.heldItemDefName ?? "";
            ThingDef heldDef = string.IsNullOrEmpty(heldDefName) ? null : DefDatabase<ThingDef>.GetNamed(heldDefName, false);

            Rect slot = new Rect(rect.x, y, SlotSize, SlotSize);
            Widgets.DrawBoxSolid(slot, new Color(0.10f, 0.12f, 0.16f));
            Widgets.DrawBox(slot, 2, null);

            if (heldDef != null)
            {
                if (this.heldIcon == null || this.heldIconKey != heldDef.defName)
                {
                    this.heldIcon = ThingMaker.MakeThing(heldDef, null);
                    this.heldIconKey = heldDef.defName;
                }
                Rect iconRect = new Rect(slot.x + 8f, slot.y + 8f, SlotSize - 16f, SlotSize - 16f);
                Widgets.ThingIcon(iconRect, this.heldIcon, 1f, null, false, 1f, false);
                TooltipHandler.TipRegion(slot, heldDef.LabelCap + "\n" + PokemonHeldItemHelper.GetHeldItemEffectSummary(heldDefName));
            }
            else
            {
                this.heldIcon = null;
                this.heldIconKey = "";
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(slot, "空");
                Text.Anchor = TextAnchor.UpperLeft;
            }

            float infoX = slot.xMax + 14f;
            float infoW = rect.xMax - infoX;
            Text.Font = GameFont.Medium;
            string heldLabel = heldDef != null ? heldDef.LabelCap.ToString() : "未携带道具";
            Widgets.Label(new Rect(infoX, y, infoW, 26f), heldLabel);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(infoX, y + 28f, infoW, 46f), PokemonHeldItemHelper.GetHeldItemEffectSummary(heldDefName));

            float btnY = y + SlotSize + 10f;
            float btnW = 126f;
            bool hasHeld = heldDef != null;
            bool canAct = pawn.Spawned && pawn.Map != null;

            if (Widgets.ButtonText(new Rect(rect.x, btnY, btnW, 32f), "丢下当前道具", true, true, canAct && hasHeld, null))
            {
                string oldLabel = PokemonHeldItemHelper.GetHeldItemLabel(heldDefName);
                if (PokemonHeldItemHelper.UnequipHeldItem(pawn, comp))
                {
                    Messages.Message(string.Format("已丢下 {0} 携带的【{1}】。", pawn.LabelShortCap, oldLabel), pawn, MessageTypeDefOf.NeutralEvent, false);
                }
            }

            bool locked = !string.IsNullOrEmpty(comp.preferredHeldItemDefName);
            string lockLabel = locked ? "取消自动补货锁定" : (hasHeld ? "锁定自动补货" : "无自动补货");
            if (Widgets.ButtonText(new Rect(rect.x + btnW + 10f, btnY, btnW + 26f, 32f), lockLabel, true, true, hasHeld || locked, null))
            {
                if (locked)
                {
                    comp.preferredHeldItemDefName = "";
                    Messages.Message(string.Format("已取消 {0} 的携带道具自动补货。", pawn.LabelShortCap), pawn, MessageTypeDefOf.NeutralEvent, false);
                }
                else if (hasHeld)
                {
                    comp.preferredHeldItemDefName = heldDefName;
                    Messages.Message(string.Format("已锁定 {0} 自动补货【{1}】。", pawn.LabelShortCap, heldDef.LabelCap), pawn, MessageTypeDefOf.PositiveEvent, false);
                }
            }

            float listY = btnY + 42f;
            Widgets.Label(new Rect(rect.x, listY, rect.width, 24f), "营地可用携带道具（点击装备）：");
            listY += 26f;

            if (!canAct)
            {
                Widgets.Label(new Rect(rect.x, listY, rect.width, 24f), "宝可梦不在当前地图上，无法装备或丢下道具。");
                return;
            }

            Dictionary<string, Thing> samples = new Dictionary<string, Thing>();
            Dictionary<string, int> counts = new Dictionary<string, int>();
            List<string> order = new List<string>();
            List<Thing> allThings = pawn.Map.listerThings.AllThings;
            for (int i = 0; i < allThings.Count; i++)
            {
                Thing t = allThings[i];
                if (t == null || t.Destroyed || !t.Spawned || t.def == null || t.stackCount <= 0) continue;
                if (t.IsForbidden(Faction.OfPlayer)) continue;
                if (!PokemonHeldItemHelper.IsEquipableHeldItem(t.def.defName)) continue;
                if (string.Equals(t.def.defName, heldDefName, StringComparison.Ordinal)) continue;
                string dn = t.def.defName;
                if (!samples.ContainsKey(dn))
                {
                    samples[dn] = t;
                    counts[dn] = t.stackCount;
                    order.Add(dn);
                }
                else
                {
                    counts[dn] = counts[dn] + t.stackCount;
                }
            }

            order.Sort(delegate(string a, string b)
            {
                ThingDef da = DefDatabase<ThingDef>.GetNamed(a, false);
                ThingDef db = DefDatabase<ThingDef>.GetNamed(b, false);
                string la = da != null ? da.label : a;
                string lb = db != null ? db.label : b;
                return string.Compare(la, lb, StringComparison.Ordinal);
            });

            if (order.Count == 0)
            {
                Widgets.Label(new Rect(rect.x, listY, rect.width, 24f), "地图上没有可装备的携带道具。");
                return;
            }

            Rect outRect = new Rect(rect.x, listY, rect.width, rect.yMax - listY);
            int cols = Mathf.Max(1, Mathf.FloorToInt((outRect.width - 20f) / (CellSize + CellGap)));
            int rows = Mathf.CeilToInt((float)order.Count / (float)cols);
            float viewH = rows * (CellSize + CellGap) + 4f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 20f, viewH);
            Widgets.BeginScrollView(outRect, ref this.scrollPos, viewRect, true);

            for (int i = 0; i < order.Count; i++)
            {
                string dn = order[i];
                Thing sample = samples[dn];
                ThingDef td = sample != null ? sample.def : DefDatabase<ThingDef>.GetNamed(dn, false);
                if (td == null) continue;

                int col = i % cols;
                int row = i / cols;
                Rect cell = new Rect(viewRect.x + col * (CellSize + CellGap), viewRect.y + row * (CellSize + CellGap), CellSize, CellSize);
                Widgets.DrawBoxSolid(cell, new Color(0.13f, 0.16f, 0.21f));
                Widgets.DrawBox(cell, 1, null);
                Rect iconRect = new Rect(cell.x + 5f, cell.y + 5f, cell.width - 10f, cell.height - 10f);
                Widgets.ThingIcon(iconRect, sample, 1f, null, false, 1f, false);

                Text.Anchor = TextAnchor.LowerRight;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(cell.x, cell.y, cell.width - 3f, cell.height - 1f), "x" + counts[dn]);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;

                TooltipHandler.TipRegion(cell, td.LabelCap + "\n" + PokemonHeldItemHelper.GetHeldItemEffectSummary(dn)
                    + "\n营地库存：" + counts[dn] + "\n点击装备");
                if (Widgets.ButtonInvisible(cell, true))
                {
                    if (sample == null || sample.Destroyed || !sample.Spawned || sample.stackCount <= 0)
                    {
                        Messages.Message(string.Format("【{0}】已被取走或消耗。", td.LabelCap), MessageTypeDefOf.RejectInput, false);
                    }
                    else
                    {
                        sample.SplitOff(1).Destroy(DestroyMode.Vanish);
                        PokemonHeldItemHelper.EquipHeldItem(pawn, comp, dn, true);
                        Messages.Message(string.Format("已为 {0} 装备【{1}】！", pawn.LabelShortCap, td.LabelCap), pawn, MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            }

            Widgets.EndScrollView();
        }
    }

    // 只在拥有 CompProperties_Pokemon 的种族上追加道具栏，保留原版健康/需求/装备等所有标签页。
    [StaticConstructorOnStartup]
    public static class PokemonHeldItemTabInjector
    {
        static PokemonHeldItemTabInjector()
        {
            List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef def = allDefs[i];
                if (def == null || def.comps == null || def.inspectorTabsResolved == null)
                {
                    continue;
                }
                bool isPokemon = false;
                for (int c = 0; c < def.comps.Count; c++)
                {
                    if (def.comps[c] is CompProperties_Pokemon)
                    {
                        isPokemon = true;
                        break;
                    }
                }
                if (!isPokemon)
                {
                    continue;
                }
                bool exists = false;
                for (int t = 0; t < def.inspectorTabsResolved.Count; t++)
                {
                    if (def.inspectorTabsResolved[t] is ITab_PokemonHeldItem)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    def.inspectorTabsResolved.Add(new ITab_PokemonHeldItem());
                }
            }
        }
    }
}