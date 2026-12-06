using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    // 统一的宝可梦列表 UI 工具：点击名字打开对应宝可梦的信息页面。
    public static class PokemonUIHelpers
    {
        public static void OpenPawnInfoCard(Pawn pawn)
        {
            if (pawn == null) return;
            Find.WindowStack.Add(new Dialog_InfoCard(pawn));
        }

        // 在指定矩形内绘制可点击的宝可梦名字链接。
        // 返回 true 表示本次点击已经打开信息页面。
        public static bool PawnNameLink(Rect rect, Pawn pawn, string text, GameFont font, string tooltip, Color? textColor)
        {
            if (pawn == null || string.IsNullOrEmpty(text)) return false;

            bool over = Mouse.IsOver(rect);
            if (over) Widgets.DrawHighlight(rect);

            GameFont oldFont = Text.Font;
            Color oldColor = GUI.color;
            Text.Font = font;
            GUI.color = textColor.HasValue ? textColor.Value : new Color(0.62f, 0.86f, 1.0f);
            Widgets.Label(rect, text);
            GUI.color = oldColor;
            Text.Font = oldFont;

            string tip = string.IsNullOrEmpty(tooltip)
                ? string.Format("点击查看【{0}】的宝可梦信息页面", pawn.LabelShortCap)
                : tooltip;
            TooltipHandler.TipRegion(rect, tip);

            if (Widgets.ButtonInvisible(rect, false))
            {
                OpenPawnInfoCard(pawn);
                return true;
            }
            return false;
        }

        public static bool PawnNameLink(Rect rect, Pawn pawn, string text)
        {
            return PawnNameLink(rect, pawn, text, GameFont.Small, null, null);
        }

        private static string TypeIconName(string type)
        {
            if (string.IsNullOrEmpty(type)) return "Normal";
            if (type == "一般") return "Normal";
            if (type == "火") return "Fire";
            if (type == "水") return "Water";
            if (type == "草") return "Grass";
            if (type == "电") return "Electric";
            if (type == "冰") return "Ice";
            if (type == "格斗") return "Fighting";
            if (type == "毒") return "Poison";
            if (type == "地面") return "Ground";
            if (type == "飞行") return "Flying";
            if (type == "超能力") return "Psychic";
            if (type == "虫") return "Bug";
            if (type == "岩石") return "Rock";
            if (type == "幽灵") return "Ghost";
            if (type == "龙") return "Dragon";
            if (type == "恶") return "Dark";
            if (type == "钢") return "Steel";
            if (type == "妖精") return "Fairy";
            return "Normal";
        }

        public static void DrawTypeIcon(Rect rect, string type)
        {
            Texture2D tex = ContentFinder<Texture2D>.Get("UI/PokeWorld/Gizmos/Types/" + TypeIconName(type) + "_icon", false);
            if (tex != null)
            {
                Widgets.DrawTextureFitted(rect, tex, 1f);
            }
        }
    }
}