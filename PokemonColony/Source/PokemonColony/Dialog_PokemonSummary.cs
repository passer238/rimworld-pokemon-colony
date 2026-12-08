using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // 原版宝可梦风格的属性面板：名称/等级/属性/六维/IV/EV/特性/性格/携带物。
    public class Dialog_PokemonSummary : Window
    {
        private readonly Pawn pawn;
        private readonly CompPokemon comp;

        public Dialog_PokemonSummary(Pawn pawn)
        {
            this.pawn = pawn;
            this.comp = pawn != null ? pawn.TryGetComp<CompPokemon>() : null;
            this.doCloseButton = true;
            this.doCloseX = true;
            this.forcePause = false;
            this.absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(860f, 660f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (this.pawn == null || this.comp == null || this.pawn.Dead)
            {
                this.Close(true);
                return;
            }

            Widgets.DrawBoxSolid(inRect, new Color(0.065f, 0.08f, 0.115f, 0.98f));

            string t1;
            string t2;
            this.comp.GetActiveTypes(this.pawn, out t1, out t2);
            Color accent = TypeColor(t1);

            Rect header = new Rect(inRect.x, inRect.y, inRect.width, 98f);
            Widgets.DrawBoxSolid(header, new Color(accent.r * 0.42f, accent.g * 0.42f, accent.b * 0.42f, 0.96f));
            Widgets.DrawBoxSolid(new Rect(header.x, header.yMax - 5f, header.width, 5f), accent);

            Text.Font = GameFont.Medium;
            GUI.color = Color.white;
            Widgets.Label(new Rect(header.x + 16f, header.y + 8f, header.width - 230f, 32f),
                string.Format("#{0:000}  {1}", this.comp.Props.speciesId, this.pawn.def.label));

            string nick = this.pawn.LabelShortCap;
            if (!string.IsNullOrEmpty(nick) && nick != this.pawn.def.label)
            {
                Text.Font = GameFont.Small;
                GUI.color = new Color(1f, 1f, 1f, 0.78f);
                Widgets.Label(new Rect(header.x + 16f, header.y + 40f, header.width - 230f, 22f), "昵称：" + nick);
            }

            // 等级 + 性别 + 闪光/霸主
            Text.Font = GameFont.Medium;
            GUI.color = new Color(1f, 0.94f, 0.72f);
            Widgets.Label(new Rect(header.xMax - 208f, header.y + 8f, 96f, 30f),
                "Lv." + this.comp.EffectiveLevel);

            string gender = this.pawn.gender == Gender.Male ? "♂" : (this.pawn.gender == Gender.Female ? "♀" : "");
            if (!string.IsNullOrEmpty(gender))
            {
                GUI.color = this.pawn.gender == Gender.Male ? new Color(0.62f, 0.82f, 1f) : new Color(1f, 0.68f, 0.86f);
                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(header.xMax - 112f, header.y + 8f, 30f, 30f), gender);
            }

            Text.Font = GameFont.Tiny;
            float tagX = header.xMax - 74f;
            if (this.comp.isShiny)
            {
                GUI.color = new Color(1f, 0.86f, 0.32f);
                Widgets.Label(new Rect(tagX, header.y + 12f, 70f, 18f), "★闪光");
                tagX -= 0f;
            }
            if (this.comp.isAlpha)
            {
                GUI.color = new Color(1f, 0.62f, 0.30f);
                Widgets.Label(new Rect(tagX, header.y + 30f, 70f, 18f), "★霸主");
            }

            // 属性徽章
            float badgeY = header.y + 68f;
            float badgeX = header.x + 16f;
            badgeX = DrawTypeBadge(badgeX, badgeY, t1);
            if (!string.IsNullOrEmpty(t2))
            {
                DrawTypeBadge(badgeX + 8f, badgeY, t2);
            }

            if (this.comp.Props.isLegendary)
            {
                GUI.color = new Color(1f, 0.82f, 0.45f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(header.x + 246f, badgeY + 1f, 120f, 18f), "传说 / 幻之宝可梦");
            }
            else if (this.comp.Props.isRareSpecial)
            {
                GUI.color = new Color(0.78f, 0.72f, 1f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(header.x + 246f, badgeY + 1f, 140f, 18f), "究极异兽 / 悖谬宝可梦");
            }
            GUI.color = Color.white;

            // 左侧：立绘 + 基础信息
            float bodyY = inRect.y + 110f;
            Rect portraitBox = new Rect(inRect.x + 16f, bodyY, 222f, 222f);
            Widgets.DrawBoxSolid(portraitBox, new Color(0.10f, 0.12f, 0.17f, 0.95f));
            Widgets.DrawBox(portraitBox, 2, null);
            Texture2D portrait = ResolvePortrait();
            if (portrait != null)
            {
                GUI.DrawTexture(new Rect(portraitBox.x + 8f, portraitBox.y + 8f, portraitBox.width - 16f, portraitBox.height - 16f), portrait, ScaleMode.ScaleToFit);
            }
            else
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.62f, 0.66f, 0.74f);
                Widgets.Label(portraitBox, "无立绘");
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            float infoY = portraitBox.yMax + 10f;
            string ability = this.comp.GetEffectiveAbilityName(this.pawn);
            if (string.IsNullOrEmpty(ability)) ability = "同步";
            string abilitySlot = this.comp.abilitySlot == 2 ? "隐藏特性" : (this.comp.abilitySlot == 1 ? "普通特性 2" : "普通特性 1");
            string held = PokemonHeldItemHelper.GetHeldItemLabel(this.comp.heldItemDefName);
            string nature = PokemonNatureHelper.GetNatureTag(this.comp.natureName);

            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "性格", nature, new Color(0.82f, 0.90f, 1f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "特性", ability + "  [" + abilitySlot + "]", new Color(1f, 0.86f, 0.58f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "携带", held, new Color(0.72f, 0.94f, 0.78f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "亲密度", this.comp.friendship + " / 255", new Color(1f, 0.72f, 0.82f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "太晶", this.comp.GetTeraType() + " 系", new Color(0.76f, 0.90f, 1f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "个体", this.comp.GetIvTag(), new Color(1f, 0.88f, 0.42f));
            DrawInfoLine(inRect.x + 16f, ref infoY, 222f, "努力值", this.comp.GetTotalEv() + " / 510", new Color(0.78f, 0.82f, 0.90f));

            // 右侧：六维
            float rx = inRect.x + 256f;
            float rw = inRect.width - 272f;
            float ry = inRect.y + 112f;
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.82f, 0.88f, 0.96f);
            Widgets.Label(new Rect(rx, ry - 2f, rw, 20f), "六维能力（种族值 / 个体值 IV / 努力值 EV / 实战值）");
            ry += 22f;

            string[] labels = new string[] { "HP 生命", "物攻 Atk", "物防 Def", "特攻 SpA", "特防 SpD", "速度 Spe" };
            int[] bases = new int[] { this.comp.Props.baseHp, this.comp.Props.baseAtk, this.comp.Props.baseDef, this.comp.Props.baseSpA, this.comp.Props.baseSpD, this.comp.Props.baseSpe };
            int[] ivs = new int[] { this.comp.ivHp, this.comp.ivAtk, this.comp.ivDef, this.comp.ivSpA, this.comp.ivSpD, this.comp.ivSpe };
            int[] evs = new int[] { this.comp.evHp, this.comp.evAtk, this.comp.evDef, this.comp.evSpA, this.comp.evSpD, this.comp.evSpe };
            Color[] colors = new Color[]
            {
                new Color(0.42f, 0.86f, 0.48f), new Color(0.96f, 0.42f, 0.38f),
                new Color(0.94f, 0.70f, 0.32f), new Color(0.48f, 0.68f, 1.00f),
                new Color(0.52f, 0.86f, 0.78f), new Color(0.94f, 0.52f, 0.88f)
            };

            for (int i = 0; i < 6; i++)
            {
                float battle = this.comp.ComputeBattleStat(bases[i], ivs[i], evs[i]);
                Rect row = new Rect(rx, ry, rw, 52f);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.035f) : new Color(1f, 1f, 1f, 0.065f));

                GUI.color = colors[i];
                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(row.x + 8f, row.y + 2f, 62f, 26f), labels[i]);
                Widgets.Label(new Rect(row.x + 70f, row.y + 2f, 76f, 26f), Mathf.RoundToInt(battle).ToString());

                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.82f, 0.86f, 0.94f);
                string detail = string.Format("种族 {0}   IV {1}/31   EV {2}/252", bases[i], ivs[i], evs[i]);
                Widgets.Label(new Rect(row.x + 148f, row.y + 7f, row.width - 156f, 18f), detail);

                Rect barBg = new Rect(row.x + 8f, row.y + 32f, row.width - 16f, 11f);
                Widgets.DrawBoxSolid(barBg, new Color(0.08f, 0.09f, 0.12f, 0.95f));
                float pct = Mathf.Clamp01(battle / 250f);
                GUI.color = colors[i];
                Widgets.DrawBoxSolid(new Rect(barBg.x, barBg.y, barBg.width * pct, barBg.height), colors[i]);
                if (ivs[i] >= 31)
                {
                    GUI.color = new Color(1f, 0.88f, 0.36f);
                    Text.Font = GameFont.Tiny;
                    Widgets.Label(new Rect(row.xMax - 54f, row.y + 26f, 48f, 18f), "V!");
                }
                ry += 54f;
            }

            // 底部总评
            GUI.color = Color.white;
            Rect summary = new Rect(rx, ry + 2f, rw, 74f);
            Widgets.DrawBoxSolid(summary, new Color(1f, 1f, 1f, 0.05f));
            Widgets.DrawBox(summary, 1, null);

            int baseSum = 0;
            int ivSum = 0;
            for (int i = 0; i < 6; i++)
            {
                baseSum += bases[i];
                ivSum += ivs[i];
            }
            float hpPct = (this.pawn.health != null && this.pawn.health.summaryHealth != null)
                ? this.pawn.health.summaryHealth.SummaryHealthPercent : 0f;

            Text.Font = GameFont.Small;
            GUI.color = new Color(0.86f, 0.92f, 1f);
            Widgets.Label(new Rect(summary.x + 10f, summary.y + 6f, summary.width - 20f, 20f),
                string.Format("种族值总和 {0}    个体值总和 {1}/186    努力值 {2}/510",
                    baseSum, ivSum, this.comp.GetTotalEv()));
            GUI.color = new Color(1f, 0.84f, 0.62f);
            Widgets.Label(new Rect(summary.x + 10f, summary.y + 27f, summary.width - 20f, 20f),
                string.Format("实战物攻 {0:F1}    实战特攻 {1:F1}",
                    this.comp.GetEffectiveAttackPowerScore(true), this.comp.GetEffectiveAttackPowerScore(false)));
            GUI.color = new Color(0.70f, 0.94f, 0.78f);
            Widgets.Label(new Rect(summary.x + 10f, summary.y + 47f, summary.width - 20f, 20f),
                string.Format("当前生命 {0:F0}%    携带：{1}", hpPct * 100f, held));
            GUI.color = Color.white;

            // 底部按钮
            float btnY = inRect.yMax - 40f;
            if (Widgets.ButtonText(new Rect(inRect.x + 16f, btnY, 138f, 30f), "打开招式管理", true, true, true, null))
            {
                Find.WindowStack.Add(new Dialog_PokemonMoveManager(this.pawn));
            }
            if (Widgets.ButtonText(new Rect(inRect.x + 162f, btnY, 138f, 30f), "查看特性说明", true, true, true, null))
            {
                Messages.Message("特性：" + ability + " —— " + PokemonTraitCatalog.GetDescription(ability), this.pawn, MessageTypeDefOf.NeutralEvent, false);
            }
            if (Widgets.ButtonText(new Rect(inRect.xMax - 154f, btnY, 138f, 30f), "关闭", true, true, true, null))
            {
                this.Close(true);
            }
        }

        private float DrawTypeBadge(float x, float y, string type)
        {
            Color c = TypeColor(type);
            Rect badge = new Rect(x, y, 96f, 24f);
            Widgets.DrawBoxSolid(badge, new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, 0.95f));
            Widgets.DrawBox(badge, 1, null);
            GUI.color = Color.white;
            PokemonUIHelpers.DrawTypeIcon(new Rect(badge.x + 3f, badge.y + 2f, 20f, 20f), type);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(badge.x + 27f, badge.y + 4f, 66f, 18f), type);
            return badge.xMax;
        }

        private void DrawInfoLine(float x, ref float y, float width, string label, string value, Color valueColor)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.62f, 0.68f, 0.78f);
            Widgets.Label(new Rect(x, y, 52f, 18f), label);
            GUI.color = valueColor;
            Widgets.Label(new Rect(x + 52f, y, width - 52f, 18f), value);
            GUI.color = Color.white;
            y += 21f;
        }

        private Texture2D ResolvePortrait()
        {
            string form = this.comp.activeSpecialForm ?? "";
            string cap = CapKey(this.comp.Props.speciesKey);
            Texture2D tex = null;
            if (!string.IsNullOrEmpty(form) && form != "normal")
            {
                if (this.comp.isShiny)
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonFormsShiny/" + form + "/" + form + "_Shiny_south", false);
                }
                if (tex == null)
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonPortraitsForms/" + form + "/" + form, false);
                }
                if (tex == null)
                {
                    tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonForms/" + form + "/" + form + "_south", false);
                }
                if (tex != null)
                {
                    return tex;
                }
            }

            string variantPath;
            if (PokemonSpriteVariants.TryGetVariantPath(this.pawn, this.comp, out variantPath))
            {
                tex = ContentFinder<Texture2D>.Get(variantPath + "_south", false);
                if (tex != null)
                {
                    return tex;
                }
            }

            if (this.pawn.gender == Gender.Male || this.pawn.gender == Gender.Female)
            {
                string g = this.pawn.gender == Gender.Male ? "Male" : "Female";
                tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonGender/" + cap + "/" + cap + "_" + g + "_south", false);
                if (tex != null)
                {
                    return tex;
                }
            }

            if (this.comp.isShiny)
            {
                tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonShiny/" + cap + "/" + cap + "_Shiny_south", false);
                if (tex != null)
                {
                    return tex;
                }
            }
            tex = ContentFinder<Texture2D>.Get("Things/Pawn/PokemonPortraits/" + cap + "/" + cap, false);
            if (tex == null)
            {
                tex = ContentFinder<Texture2D>.Get("Things/Pawn/Pokemon/" + cap + "/" + cap + "_south", false);
            }
            return tex;
        }

        private static string CapKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return "Pikachu";
            string[] parts = key.Split(new char[] { '-', '_' });
            string result = "";
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i])) continue;
                result += char.ToUpper(parts[i][0]) + parts[i].Substring(1);
            }
            return string.IsNullOrEmpty(result) ? "Pikachu" : result;
        }

        private static Color TypeColor(string type)
        {
            if (type == "火") return new Color(0.94f, 0.38f, 0.28f);
            if (type == "水") return new Color(0.30f, 0.56f, 0.92f);
            if (type == "电") return new Color(0.96f, 0.82f, 0.22f);
            if (type == "草") return new Color(0.36f, 0.74f, 0.38f);
            if (type == "冰") return new Color(0.48f, 0.82f, 0.88f);
            if (type == "格斗") return new Color(0.82f, 0.32f, 0.26f);
            if (type == "毒") return new Color(0.62f, 0.32f, 0.72f);
            if (type == "地面") return new Color(0.76f, 0.60f, 0.32f);
            if (type == "飞行") return new Color(0.54f, 0.66f, 0.92f);
            if (type == "超能力") return new Color(0.90f, 0.38f, 0.62f);
            if (type == "虫") return new Color(0.64f, 0.72f, 0.24f);
            if (type == "岩石") return new Color(0.70f, 0.62f, 0.36f);
            if (type == "幽灵") return new Color(0.46f, 0.36f, 0.68f);
            if (type == "龙") return new Color(0.34f, 0.42f, 0.86f);
            if (type == "恶") return new Color(0.36f, 0.32f, 0.40f);
            if (type == "钢") return new Color(0.56f, 0.62f, 0.70f);
            if (type == "妖精") return new Color(0.92f, 0.54f, 0.74f);
            return new Color(0.62f, 0.64f, 0.62f);
        }
    }
}