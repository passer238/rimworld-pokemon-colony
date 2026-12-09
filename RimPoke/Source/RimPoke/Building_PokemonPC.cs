using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimPoke
{
    public class Building_PokemonPC : Building, IThingHolder
    {
        public const int MaxCapacity = 1200;
        public ThingOwner<Pawn> storedPawns;

        public Building_PokemonPC()
        {
            this.storedPawns = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, this.GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return this.storedPawns;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look<ThingOwner<Pawn>>(ref this.storedPawns, "pkcPcStoredPawns", new object[] { this });
            if (Scribe.mode == LoadSaveMode.PostLoadInit && this.storedPawns == null)
            {
                this.storedPawns = new ThingOwner<Pawn>(this, false, LookMode.Deep);
            }
        }

        public bool DepositPawn(Pawn p)
        {
            if (p == null || p.Dead || p.Faction != Faction.OfPlayer || p.TryGetComp<CompPokemon>() == null)
            {
                return false;
            }
            if (this.storedPawns.Count >= MaxCapacity)
            {
                PKC_UI.Message(string.Format("宝可梦电脑箱已达到 {0} 只存储上限！", MaxCapacity), this, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (p.Spawned)
            {
                p.DeSpawn(DestroyMode.Vanish);
            }
            return this.storedPawns.TryAdd(p, false);
        }

        public bool WithdrawPawn(Pawn p)
        {
            if (p == null || this.Map == null || !this.storedPawns.Contains(p))
            {
                return false;
            }
            this.storedPawns.Remove(p);
            IntVec3 spot = CellFinder.RandomClosewalkCellNear(this.InteractionCell.IsValid ? this.InteractionCell : this.Position, this.Map, 3, null);
            GenSpawn.Spawn(p, spot, this.Map, WipeMode.Vanish);
            FleckMaker.ThrowLightningGlow(spot.ToVector3Shifted(), this.Map, 1.4f);
            return true;
        }

        public int HealAllStored()
        {
            int count = 0;
            for (int i = 0; i < this.storedPawns.Count; i++)
            {
                Pawn p = this.storedPawns[i];
                if (p != null && !p.Dead)
                {
                    CompPokemon.FullRestorePawn(p);
                    count++;
                }
            }
            return count;
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (this.storedPawns != null && this.storedPawns.Count > 0 && this.MapHeld != null)
            {
                Map m = this.MapHeld;
                IntVec3 pos = this.PositionHeld;
                List<Pawn> list = new List<Pawn>();
                for (int i = 0; i < this.storedPawns.Count; i++) list.Add(this.storedPawns[i]);
                for (int i = 0; i < list.Count; i++)
                {
                    this.storedPawns.Remove(list[i]);
                    GenSpawn.Spawn(list[i], pos, m, WipeMode.Vanish);
                }
            }
            base.Destroy(mode);
        }

        public override string GetInspectString()
        {
            string s = base.GetInspectString();
            string extra = string.Format("电脑箱已寄存宝可梦：{0} / {1} 只（寄存后零食耗、零帧率占用）",
                this.storedPawns != null ? this.storedPawns.Count : 0, MaxCapacity);
            return PKC_L10n.Display(string.IsNullOrEmpty(s) ? extra : s + "\n" + extra);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }
            if (!this.Spawned || this.Faction != Faction.OfPlayer)
            {
                yield break;
            }
            CompPowerTrader power = this.TryGetComp<CompPowerTrader>();
            bool powered = power == null || power.PowerOn;

            Command_Action openCmd = new Command_Action();
            openCmd.defaultLabel = PKC_L10n.Display("打开宝可梦电脑箱");
            openCmd.defaultDesc = PKC_L10n.Display("存取与管理营地所有己方宝可梦。寄存在电脑内的宝可梦不消耗口粮且随时可点击治愈！");
            openCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/PokedexIcon", false);
            if (!powered)
            {
                PKC_UI.Disable(openCmd, "电脑终端需要接通电力才能访问储存盒。");
            }
            openCmd.action = delegate
            {
                if (this.Map != null)
                {
                    PokemonAudio.PlaySfx("PcInteract", this.Map, this.Position);
                }
                Find.WindowStack.Add(new Dialog_PokemonPC(this));
            };
            yield return openCmd;

            Command_Action healCmd = new Command_Action();
            healCmd.defaultLabel = PKC_L10n.Display("一键治愈箱内宝可梦");
            healCmd.defaultDesc = PKC_L10n.Display("利用宝可梦电脑网络立刻满血恢复盒子里全部寄放伙伴的伤势、解除异常并刷新招式冷却。");
            healCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/HealMachineIcon", false);
            if (!powered)
            {
                PKC_UI.Disable(healCmd, "需要先接通电力。");
            }
            healCmd.action = delegate
            {
                int n = this.HealAllStored();
                if (this.Map != null)
                {
                    PokemonAudio.PlaySfx("HealJingle", this.Map, this.Position);
                    PokemonVfxHelper.SpawnShockwaveRing(this.Map, this.Position.ToVector3Shifted(), new Color(0.55f, 0.92f, 1.0f), 1.6f, 22);
                }
                PKC_UI.Message(string.Format("电脑箱休养完成：共治愈 {0} 只寄存宝可梦！", n), this, MessageTypeDefOf.PositiveEvent, false);
            };
            yield return healCmd;

            Command_Action workOverviewCmd = new Command_Action();
            workOverviewCmd.defaultLabel = PKC_L10n.Display("营地分工表");
            workOverviewCmd.defaultDesc = PKC_L10n.Display("打开全殖民地宝可梦 10 项原生分工总览表，批量调整每只宝可梦的工作开关、自动打工状态并查看活动区域限制与特性词条。");
            workOverviewCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/WorkTableIcon", false);
            workOverviewCmd.action = delegate
            {
                if (this.Map != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonWorkOverview(this.Map));
                }
            };
            yield return workOverviewCmd;

            Command_Action expeditionCmd = new Command_Action();
            expeditionCmd.defaultLabel = PKC_L10n.Display("跳转远征派遣");
            expeditionCmd.defaultDesc = PKC_L10n.Display("快速打开当前地图「宝可梦远征派遣所」的调度界面，可从电脑箱内直接派遣待命宝可梦前往远征。");
            expeditionCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/ExpeditionIcon", false);
            expeditionCmd.action = delegate
            {
                if (this.Map == null)
                {
                    return;
                }
                Building_ExpeditionBoard targetBoard = null;
                foreach (Building_ExpeditionBoard b in this.Map.listerBuildings.AllBuildingsColonistOfClass<Building_ExpeditionBoard>())
                {
                    if (b != null && b.Spawned)
                    {
                        targetBoard = b;
                        break;
                    }
                }
                if (targetBoard != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonExpedition(targetBoard));
                }
                else
                {
                    PKC_UI.Message("当前地图尚未建造「宝可梦远征派遣所」，请先在「宝可梦设施」建筑分类中建造。", this, MessageTypeDefOf.RejectInput, false);
                }
            };
            yield return expeditionCmd;

            Command_Action squadCmd = new Command_Action();
            squadCmd.defaultLabel = PKC_L10n.Display("宝可梦编队");
            squadCmd.defaultDesc = PKC_L10n.Display("打开宝可梦编队面板：可创建多个编队，可将电脑箱与地图中的成员一键调出、收球或切换战斗姿态。");
            squadCmd.icon = ContentFinder<Texture2D>.Get("UI/RimPoke/SquadIcon", false);
            squadCmd.action = delegate
            {
                if (this.Map != null)
                {
                    Find.WindowStack.Add(new Dialog_PokemonSquad(this.Map));
                }
            };
            yield return squadCmd;
        }
    }

    public class Dialog_PokemonPC : Window
    {
        private readonly Building_PokemonPC pc;
        private Vector2 leftScroll = Vector2.zero;
        private Vector2 rightScroll = Vector2.zero;
        private string searchFilter = "";

        public Dialog_PokemonPC(Building_PokemonPC pc)
        {
            this.pc = pc;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.closeOnClickedOutside = false;
            this.forcePause = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(960f, 650f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            PKC_UI.Label(new Rect(inRect.x, inRect.y, inRect.width - 140f, 36f),
                string.Format("正辉的宝可梦电脑终端（已存 {0} / {1}）", this.pc.storedPawns.Count, Building_PokemonPC.MaxCapacity));
            Text.Font = GameFont.Small;

            Rect searchRect = new Rect(inRect.x, inRect.y + 42f, 260f, 28f);
            this.searchFilter = Widgets.TextField(searchRect, this.searchFilter);
            PKC_UI.Label(new Rect(inRect.x + 272f, inRect.y + 45f, 400f, 24f), "输入宝可梦名/属性/特性关键词过滤");

            float topY = inRect.y + 80f;
            float panelH = inRect.height - 135f;
            float halfW = (inRect.width - 20f) * 0.5f;

            // 左侧：电脑盒内宝可梦
            Rect leftOuter = new Rect(inRect.x, topY, halfW, panelH);
            Widgets.DrawBoxSolid(leftOuter, new Color(0.11f, 0.13f, 0.18f, 0.92f));
            Widgets.DrawBox(leftOuter, 1);
            PKC_UI.Label(new Rect(leftOuter.x + 10f, leftOuter.y + 8f, leftOuter.width - 20f, 24f),
                "【箱内宝可梦】（点击取出至电脑旁）");

            List<Pawn> storedList = new List<Pawn>();
            for (int i = 0; i < this.pc.storedPawns.Count; i++)
            {
                Pawn sp = this.pc.storedPawns[i];
                if (this.MatchesFilter(sp)) storedList.Add(sp);
            }
            this.DrawPawnList(
                new Rect(leftOuter.x + 6f, leftOuter.y + 36f, leftOuter.width - 12f, leftOuter.height - 42f),
                ref this.leftScroll,
                storedList,
                "取出",
                delegate(Pawn p)
                {
                    this.pc.WithdrawPawn(p);
                }
            );

            // 右侧：当前地图上可存入的己方宝可梦
            Rect rightOuter = new Rect(inRect.x + halfW + 20f, topY, halfW, panelH);
            Widgets.DrawBoxSolid(rightOuter, new Color(0.11f, 0.15f, 0.14f, 0.92f));
            Widgets.DrawBox(rightOuter, 1);
            PKC_UI.Label(new Rect(rightOuter.x + 10f, rightOuter.y + 8f, rightOuter.width - 20f, 24f),
                "【地图己方伙伴】（点击传送入电脑箱）");

            List<Pawn> mapPawnsList = new List<Pawn>();
            if (this.pc.Map != null)
            {
                IReadOnlyList<Pawn> all = this.pc.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
                for (int i = 0; i < all.Count; i++)
                {
                    Pawn mp = all[i];
                    if (mp != null && !mp.Dead && mp.TryGetComp<CompPokemon>() != null && this.MatchesFilter(mp))
                    {
                        mapPawnsList.Add(mp);
                    }
                }
            }
            this.DrawPawnList(
                new Rect(rightOuter.x + 6f, rightOuter.y + 36f, rightOuter.width - 12f, rightOuter.height - 42f),
                ref this.rightScroll,
                mapPawnsList,
                "存入",
                delegate(Pawn p)
                {
                    this.pc.DepositPawn(p);
                }
            );
        }

        private bool MatchesFilter(Pawn p)
        {
            if (p == null) return false;
            if (string.IsNullOrEmpty(this.searchFilter)) return true;
            string q = this.searchFilter.Trim();
            if (p.LabelShortCap.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            CompPokemon cp = p.TryGetComp<CompPokemon>();
            if (cp != null)
            {
                if (!string.IsNullOrEmpty(cp.Props.primaryType) && cp.Props.primaryType.Contains(q)) return true;
                if (!string.IsNullOrEmpty(cp.Props.secondaryType) && cp.Props.secondaryType.Contains(q)) return true;
                if (!string.IsNullOrEmpty(cp.abilityName) && cp.abilityName.Contains(q)) return true;
                if (!string.IsNullOrEmpty(cp.natureName) && cp.natureName.Contains(q)) return true;
            }
            return false;
        }

        private void DrawPawnList(Rect area, ref Vector2 scroll, List<Pawn> list, string btnText, Action<Pawn> onClick)
        {
            float rowH = 54f;
            Rect view = new Rect(0f, 0f, area.width - 18f, Math.Max(area.height, list.Count * rowH));
            Widgets.BeginScrollView(area, ref scroll, view, true);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 4f);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                string shiny = (cp != null && cp.isShiny) ? "★" : "";
                string typeText = cp != null
                    ? (string.IsNullOrEmpty(cp.Props.secondaryType) ? cp.Props.primaryType : cp.Props.primaryType + "/" + cp.Props.secondaryType)
                    : "";
                string top = string.Format("{0}{1}  Lv.{2}  [{3}]  潜力:{4}",
                    shiny,
                    p.LabelShortCap,
                    cp != null ? cp.EffectiveLevel : 1,
                    typeText,
                    cp != null ? PokemonNatureHelper.GetPotentialGrade(cp.ivPotential) : "B");
                string sub = cp != null
                    ? string.Format("性格:{0} | 特性:{1} | 亲密:{2}",
                        PokemonNatureHelper.GetNatureTag(cp.natureName),
                        cp.abilityName,
                        cp.friendship)
                    : "";

                PokemonUIHelpers.PawnNameLink(new Rect(row.x + 8f, row.y + 4f, row.width - 88f, 22f), p, top,
                    GameFont.Small, null, null);
                GUI.color = new Color(0.8f, 0.86f, 0.94f);
                PKC_UI.Label(new Rect(row.x + 8f, row.y + 26f, row.width - 88f, 22f), sub);
                GUI.color = Color.white;

                if (PKC_UI.ButtonText(new Rect(row.xMax - 74f, row.y + 10f, 66f, 30f), btnText, true, true, true, null))
                {
                    onClick(p);
                    break;
                }
            }
            Widgets.EndScrollView();
        }
    }
}
