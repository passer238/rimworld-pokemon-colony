using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    // Display-bound translation helpers. Translate only text about to be drawn.
    // Internal identifiers keep the original Chinese values.
    public static class PKC_UI
    {
        public static void Label(Rect rect, string text)
        {
            string display = PKC_L10n.Display(text);
            GameFont oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            if (rect.height <= 24f && display.IndexOf('\n') < 0)
            {
                Text.WordWrap = false;
                FitFont(display, rect.width - 4f);
            }
            Widgets.Label(rect, display);
            Text.WordWrap = oldWrap;
            Text.Font = oldFont;
        }

        public static void Label(Rect rect, TaggedString text)
        {
            string display = PKC_L10n.Display(text.RawText);
            GameFont oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            if (rect.height <= 24f && display.IndexOf('\n') < 0)
            {
                Text.WordWrap = false;
                FitFont(display, rect.width - 4f);
            }
            Widgets.Label(rect, display);
            Text.WordWrap = oldWrap;
            Text.Font = oldFont;
        }

        public static bool ButtonText(Rect rect, string label, bool drawBackground = true, bool doMouseoverSound = true, bool active = true, TextAnchor? textAlignment = null)
        {
            string text = PKC_L10n.Display(label);
            GameFont oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            Text.WordWrap = false;
            FitFont(text, rect.width - 10f);
            bool result = Widgets.ButtonText(rect, text, drawBackground, doMouseoverSound, active, textAlignment);
            Text.WordWrap = oldWrap;
            Text.Font = oldFont;
            return result;
        }

        // Shrink one or two font steps so long English labels stay inside the button.
        private static void FitFont(string text, float width)
        {
            if (string.IsNullOrEmpty(text) || width <= 0f)
            {
                return;
            }
            if (Text.CalcSize(text).x <= width)
            {
                return;
            }
            if (Text.Font == GameFont.Medium)
            {
                Text.Font = GameFont.Small;
                if (Text.CalcSize(text).x <= width)
                {
                    return;
                }
            }
            if (Text.Font == GameFont.Small)
            {
                Text.Font = GameFont.Tiny;
            }
        }

        public static void Message(string text, MessageTypeDef def, bool historical = true)
        {
            Messages.Message(PKC_L10n.Display(text), def, historical);
        }

        public static void Message(TaggedString text, MessageTypeDef def, bool historical = true)
        {
            Messages.Message(new TaggedString(PKC_L10n.Display(text.RawText)), def, historical);
        }

        public static void Message(string text, LookTargets targets, MessageTypeDef def, bool historical = true)
        {
            Messages.Message(PKC_L10n.Display(text), targets, def, historical);
        }

        public static void Message(TaggedString text, LookTargets targets, MessageTypeDef def, bool historical = true)
        {
            Messages.Message(new TaggedString(PKC_L10n.Display(text.RawText)), targets, def, historical);
        }

        public static void TipRegion(Rect rect, string text)
        {
            TooltipHandler.TipRegion(rect, new TipSignal(PKC_L10n.Display(text)));
        }

        public static void TipRegion(Rect rect, TipSignal tip)
        {
            TooltipHandler.TipRegion(rect, new TipSignal(PKC_L10n.Display(tip.text)));
        }

        public static void ThrowText(Vector3 loc, Map map, string text, Color color, float scale = 1.5f)
        {
            MoteMaker.ThrowText(loc, map, PKC_L10n.Display(text), color, scale);
        }

        public static void ThrowText(Vector3 loc, Map map, string text, float scale = 1.5f)
        {
            MoteMaker.ThrowText(loc, map, PKC_L10n.Display(text), scale);
        }

        public static FloatMenu FloatMenu(List<FloatMenuOption> options)
        {
            if (options != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    FloatMenuOption opt = options[i];
                    if (opt != null)
                    {
                        opt.Label = PKC_L10n.Display(opt.Label);
                    }
                }
            }
            return new FloatMenu(options);
        }

        public static void Disable(Command command, string reason)
        {
            if (command != null)
            {
                command.Disable(PKC_L10n.Display(reason));
            }
        }

        public static Gizmo Gizmo(Gizmo gizmo)
        {
            Command_Action action = gizmo as Command_Action;
            if (action != null)
            {
                action.defaultLabel = PKC_L10n.Display(action.defaultLabel);
                action.defaultDesc = PKC_L10n.Display(action.defaultDesc);
                return action;
            }
            Command_Toggle toggle = gizmo as Command_Toggle;
            if (toggle != null)
            {
                toggle.defaultLabel = PKC_L10n.Display(toggle.defaultLabel);
                toggle.defaultDesc = PKC_L10n.Display(toggle.defaultDesc);
            }
            return gizmo;
        }
    }
}