using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // 训练家名单：汇总地图、精灵球、电脑箱中的己方宝可梦，点击名字打开信息页。
    public class Dialog_PokemonRoster : Window
    {
        private readonly Map map;
        private Vector2 scroll = Vector2.zero;
        private string search = "";

        public Dialog_PokemonRoster(Map map)
        {
            this.map = map;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(920f, 680f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (this.map == null)
            {
                this.Close(true);
                return;
            }

            List<KeyValuePair<Pawn, string>> list = new List<KeyValuePair<Pawn, string>>();
            IReadOnlyList<Pawn> spawned = this.map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn p = spawned[i];
                if (p != null && !p.Dead && p.TryGetComp<CompPokemon>() != null)
                    list.Add(new KeyValuePair<Pawn, string>(p, "地图"));
            }
            List<Thing> balls = PokemonDefOf.PKC_FilledPokeBall != null
                ? this.map.listerThings.ThingsOfDef(PokemonDefOf.PKC_FilledPokeBall)
                : new List<Thing>();
            for (int i = 0; i < balls.Count; i++)
            {
                Thing_FilledPokeBall fb = balls[i] as Thing_FilledPokeBall;
                if (fb != null && fb.ContainedPawn != null && !fb.ContainedPawn.Dead)
                    list.Add(new KeyValuePair<Pawn, string>(fb.ContainedPawn, "精灵球"));
            }
            foreach (Building_PokemonPC pc in this.map.listerBuildings.AllBuildingsColonistOfClass<Building_PokemonPC>())
            {
                if (pc == null) continue;
                for (int i = 0; i < pc.storedPawns.Count; i++)
                {
                    Pawn p = pc.storedPawns[i];
                    if (p != null && !p.Dead)
                        list.Add(new KeyValuePair<Pawn, string>(p, "电脑箱"));
                }
            }

            string q = (this.search ?? "").Trim();
            if (q.Length > 0)
            {
                list.RemoveAll(delegate(KeyValuePair<Pawn, string> kv)
                {
                    CompPokemon cp = kv.Key.TryGetComp<CompPokemon>();
                    string type = cp != null ? (cp.Props.primaryType + "/" + cp.Props.secondaryType) : "";
                    return kv.Key.LabelShortCap.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                        && type.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0;
                });
            }
            list.Sort(delegate(KeyValuePair<Pawn, string> a, KeyValuePair<Pawn, string> b)
            {
                CompPokemon ca = a.Key.TryGetComp<CompPokemon>();
                CompPokemon cb = b.Key.TryGetComp<CompPokemon>();
                int lv = (cb != null ? cb.EffectiveLevel : 0).CompareTo(ca != null ? ca.EffectiveLevel : 0);
                if (lv != 0) return lv;
                return string.Compare(a.Key.LabelShortCap, b.Key.LabelShortCap, StringComparison.Ordinal);
            });

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f),
                string.Format("宝可梦训练家名单（共 {0} 只）", list.Count));
            Text.Font = GameFont.Small;

            this.search = Widgets.TextField(new Rect(inRect.x, inRect.y + 40f, 260f, 28f), this.search ?? "");
            Widgets.Label(new Rect(inRect.x + 272f, inRect.y + 43f, 500f, 24f), "搜索名字 / 属性；点击宝可梦名字打开信息页面");

            Rect listRect = new Rect(inRect.x, inRect.y + 76f, inRect.width, inRect.height - 120f);
            float rowH = 48f;
            float viewW = listRect.width - 18f;
            Rect view = new Rect(0f, 0f, viewW, Math.Max(listRect.height, list.Count * rowH));
            Widgets.BeginScrollView(listRect, ref this.scroll, view, true);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i].Key;
                string loc = list[i].Value;
                CompPokemon cp = p.TryGetComp<CompPokemon>();
                Rect r = new Rect(0f, i * rowH, viewW, rowH - 3f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.08f));

                string prefix = cp != null && cp.isAlpha ? "[霸]" : (cp != null && cp.isShiny ? "★" : "");
                string type = cp != null ? (string.IsNullOrEmpty(cp.Props.secondaryType) ? cp.Props.primaryType : cp.Props.primaryType + "/" + cp.Props.secondaryType) : "";
                string line = string.Format("{0}{1}  Lv.{2}  [{3}]  来源：{4}",
                    prefix, p.LabelShortCap, cp != null ? cp.EffectiveLevel : 1, type, loc);
                PokemonUIHelpers.PawnNameLink(new Rect(r.x + 8f, r.y + 5f, r.width - 160f, 24f), p, line, GameFont.Small, null, null);

                GUI.color = new Color(0.76f, 0.86f, 0.96f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(r.x + 8f, r.y + 27f, r.width - 160f, 18f),
                    cp != null ? string.Format("性格:{0} | 特性:{1} | 亲密:{2} | 太晶:{3}",
                        PokemonNatureHelper.GetNatureTag(cp.natureName), cp.abilityName, cp.friendship, cp.GetTeraType()) : "");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                if (p.Spawned && Widgets.ButtonText(new Rect(r.xMax - 120f, r.y + 10f, 54f, 26f), "定位", true, true, true, null))
                {
                    CameraJumper.TryJumpAndSelect(p);
                }
                if (Widgets.ButtonText(new Rect(r.xMax - 62f, r.y + 10f, 54f, 26f), "资料", true, true, true, null))
                {
                    PokemonUIHelpers.OpenPawnInfoCard(p);
                }
            }
            Widgets.EndScrollView();
        }
    }
}