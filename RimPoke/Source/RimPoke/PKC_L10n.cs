using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Verse;

namespace RimPoke
{
    // Central runtime localization for hard-coded UI text.
    // Chinese stays the source and gameplay language. English text gets applied
    // only while drawing, so gameplay identifiers never change.
    public static class PKC_L10n
    {
        private static LoadedLanguage cachedLanguage;
        private static bool cachedEnglish;
        private static List<Template> templates;
        private static readonly Dictionary<string, string> resolvedCache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> matchCache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> phrases = BuildPhrases();
        private static readonly List<KeyValuePair<string, string>> phraseList = BuildPhraseList();
        private static FragmentNode fragmentRoot;

        private sealed class FragmentNode
        {
            public Dictionary<char, FragmentNode> Next;
            public string Key;
        }

        private sealed class Template
        {
            public Regex Pattern;
            public string Translation;
            public Dictionary<int, int> PlaceholderGroups;
        }

        public static bool IsEnglish
        {
            get
            {
                LoadedLanguage lang = LanguageDatabase.activeLanguage;
                if (!object.ReferenceEquals(lang, cachedLanguage))
                {
                    cachedLanguage = lang;
                    string folder = lang != null ? lang.folderName : null;
                    cachedEnglish = !string.IsNullOrEmpty(folder)
                        && folder.StartsWith("English", StringComparison.OrdinalIgnoreCase);
                    resolvedCache.Clear();
                    matchCache.Clear();
                    templates = null;
                    fragmentRoot = null;
                }
                return cachedEnglish;
            }
        }

        public static string Tr(string text)
        {
            if (!IsEnglish || string.IsNullOrEmpty(text))
            {
                return text;
            }
            string result = Resolve(text);
            return result != null ? result : text;
        }

        public static string Display(string text)
        {
            if (!IsEnglish || string.IsNullOrEmpty(text))
            {
                return text;
            }
            if (text.IndexOf('\r') >= 0)
            {
                text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            }
            string result = Resolve(text);
            if (result != null)
            {
                return result;
            }
            if (!ContainsHan(text))
            {
                return text;
            }
            if (matchCache.TryGetValue(text, out result))
            {
                return result;
            }
            if (text.IndexOf('\n') >= 0)
            {
                string[] lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    lines[i] = DisplayLine(lines[i]);
                }
                result = string.Join("\n", lines);
            }
            else
            {
                result = DisplayLine(text);
            }
            if (matchCache.Count < 8192)
            {
                matchCache[text] = result;
            }
            return result;
        }

        private static string Resolve(string source)
        {
            string key;
            if (!PKC_L10nData.Keys.TryGetValue(source, out key))
            {
                return null;
            }
            string english;
            if (resolvedCache.TryGetValue(source, out english))
            {
                return english;
            }
            english = Translator.Translate(key);
            if (string.IsNullOrEmpty(english) || english == key)
            {
                return null;
            }
            if (resolvedCache.Count < 16384)
            {
                resolvedCache[source] = english;
            }
            return english;
        }

        private static string MatchTemplate(string text)
        {
            EnsureTemplates();
            for (int i = 0; i < templates.Count; i++)
            {
                Template t = templates[i];
                Match m = t.Pattern.Match(text);
                if (!m.Success)
                {
                    continue;
                }
                StringBuilder sb = new StringBuilder(t.Translation.Length + 16);
                int pos = 0;
                HashSet<int> usedGroups = new HashSet<int>();
                foreach (Match ph in Regex.Matches(t.Translation, "\\{(\\d+)(?::[^}]*)?\\}"))
                {
                    sb.Append(t.Translation, pos, ph.Index - pos);
                    int idx = int.Parse(ph.Groups[1].Value);
                    int group;
                    if (t.PlaceholderGroups.TryGetValue(idx, out group) && group < m.Groups.Count)
                    {
                        if (usedGroups.Add(group))
                        {
                            string captured = m.Groups[group].Value;
                            string translated = Tr(captured);
                            if (ContainsHan(translated))
                            {
                                translated = TranslateFragments(translated);
                            }
                            sb.Append(translated);
                        }
                    }
                    else
                    {
                        sb.Append(ph.Value);
                    }
                    pos = ph.Index + ph.Length;
                }
                if (pos < t.Translation.Length)
                {
                    sb.Append(t.Translation, pos, t.Translation.Length - pos);
                }
                return sb.ToString();
            }
            return null;
        }

        private static void EnsureTemplates()
        {
            if (templates != null)
            {
                return;
            }
            List<Template> list = new List<Template>();
            foreach (KeyValuePair<string, string> kv in PKC_L10nData.Keys)
            {
                if (kv.Key.IndexOf('{') < 0)
                {
                    continue;
                }
                string english = Resolve(kv.Key);
                if (string.IsNullOrEmpty(english))
                {
                    continue;
                }
                Template t = BuildTemplate(kv.Key, english);
                if (t != null)
                {
                    list.Add(t);
                }
            }
            list.Sort(delegate(Template a, Template b)
            {
                return b.Pattern.ToString().Length.CompareTo(a.Pattern.ToString().Length);
            });
            templates = list;
        }

        private static Template BuildTemplate(string key, string translation)
        {
            StringBuilder pattern = new StringBuilder("^");
            Dictionary<int, int> groups = new Dictionary<int, int>();
            int pos = 0;
            int captureGroup = 0;
            int currentGroup = -1;
            int lastEnd = -1;
            bool any = false;
            foreach (Match ph in Regex.Matches(key, "\\{(\\d+)(?::[^}]*)?\\}"))
            {
                any = true;
                pattern.Append(Regex.Escape(key.Substring(pos, ph.Index - pos)));
                bool adjacent = ph.Index == lastEnd && currentGroup > 0;
                if (!adjacent)
                {
                    captureGroup++;
                    pattern.Append("(.+?)");
                    currentGroup = captureGroup;
                }
                int idx = int.Parse(ph.Groups[1].Value);
                groups[idx] = currentGroup;
                lastEnd = ph.Index + ph.Length;
                pos = ph.Index + ph.Length;
            }
            if (!any)
            {
                return null;
            }
            pattern.Append(Regex.Escape(key.Substring(pos)));
            pattern.Append('$');
            Template t = new Template();
            t.Pattern = new Regex(pattern.ToString(), RegexOptions.Compiled | RegexOptions.Singleline);
            t.Translation = translation;
            t.PlaceholderGroups = groups;
            return t;
        }

        private static List<KeyValuePair<string, string>> BuildPhraseList()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>(phrases);
            list.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                return b.Key.Length.CompareTo(a.Key.Length);
            });
            return list;
        }

        private static string DisplayLine(string line)
        {
            if (string.IsNullOrEmpty(line) || !ContainsHan(line))
            {
                return line;
            }
            string result = Resolve(line);
            if (result != null)
            {
                return result;
            }
            result = MatchTemplate(line);
            if (result != null)
            {
                return result;
            }
            return TranslateFragments(line);
        }

        private static void EnsureFragments()
        {
            if (fragmentRoot != null)
            {
                return;
            }
            fragmentRoot = new FragmentNode();
            foreach (string key in PKC_L10nData.Keys.Keys)
            {
                if (key.Length < 2 || key.Length > 16 || key.IndexOf('{') >= 0
                    || key.IndexOf('}') >= 0 || key.IndexOf('\n') >= 0 || key.IndexOf('\\') >= 0)
                {
                    continue;
                }
                bool hasHan = false;
                for (int i = 0; i < key.Length; i++)
                {
                    if (key[i] >= '\u3400' && key[i] <= '\u9fff')
                    {
                        hasHan = true;
                        break;
                    }
                }
                if (!hasHan)
                {
                    continue;
                }
                FragmentNode node = fragmentRoot;
                for (int i = 0; i < key.Length; i++)
                {
                    if (node.Next == null)
                    {
                        node.Next = new Dictionary<char, FragmentNode>();
                    }
                    FragmentNode child;
                    if (!node.Next.TryGetValue(key[i], out child))
                    {
                        child = new FragmentNode();
                        node.Next[key[i]] = child;
                    }
                    node = child;
                }
                node.Key = key;
            }
        }

        // Translate short dictionary terms inside concatenated UI strings. This
        // catches labels such as "姿态：" + stance or "AI战术：" + preset.
        private static string TranslateFragments(string text)
        {
            EnsureFragments();
            StringBuilder sb = new StringBuilder(text.Length + 16);
            int i = 0;
            while (i < text.Length)
            {
                FragmentNode node = fragmentRoot;
                string bestKey = null;
                int bestEnd = -1;
                int j = i;
                while (j < text.Length && node.Next != null)
                {
                    FragmentNode child;
                    if (!node.Next.TryGetValue(text[j], out child))
                    {
                        break;
                    }
                    node = child;
                    j++;
                    if (node.Key != null)
                    {
                        bestKey = node.Key;
                        bestEnd = j;
                    }
                }
                if (bestKey != null)
                {
                    string english = Resolve(bestKey);
                    if (english != null)
                    {
                        sb.Append(english);
                        i = bestEnd;
                        continue;
                    }
                }
                sb.Append(text[i]);
                i++;
            }
            return TranslatePhrases(sb.ToString());
        }

        private static string TranslatePhrases(string text)
        {
            string result = text;
            for (int i = 0; i < phraseList.Count; i++)
            {
                KeyValuePair<string, string> kv = phraseList[i];
                if (result.IndexOf(kv.Key, StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace(kv.Key, kv.Value);
                }
            }
            return result;
        }

        private static bool ContainsHan(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\u3400' && c <= '\u9fff')
                {
                    return true;
                }
            }
            return false;
        }

        private static Dictionary<string, string> BuildPhrases()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            d["一般"] = "Normal";
            d["火"] = "Fire";
            d["水"] = "Water";
            d["草"] = "Grass";
            d["电"] = "Electric";
            d["冰"] = "Ice";
            d["格斗"] = "Fighting";
            d["毒"] = "Poison";
            d["地面"] = "Ground";
            d["飞行"] = "Flying";
            d["超能力"] = "Psychic";
            d["虫"] = "Bug";
            d["岩石"] = "Rock";
            d["幽灵"] = "Ghost";
            d["龙"] = "Dragon";
            d["恶"] = "Dark";
            d["钢"] = "Steel";
            d["妖精"] = "Fairy";
            d["物理"] = "Physical";
            d["特殊"] = "Special";
            d["变化"] = "Status";
            d["宝可梦"] = "Pokémon";
            d["精灵球"] = "Poké Ball";
            d["特性"] = "Ability";
            d["招式"] = "move";
            d["属性"] = "type";
            d["营地"] = "camp";
            d["宝可梦中心"] = "Pokémon Center";
            d["进化"] = "Evolution";
            d["太晶化"] = "Terastallization";
            d["极巨化"] = "Dynamax";
            d["亲密"] = "affection";
            d["物攻"] = "Attack";
            d["物防"] = "Defense";
            d["特攻"] = "Sp. Atk";
            d["特防"] = "Sp. Def";
            d["速度"] = "Speed";
            d["命中"] = "accuracy";
            d["闪避"] = "evasion";
            d["变化类招式"] = "status moves";
            d["己方"] = "ally";
            d["敌方"] = "enemy";
            d["目标"] = "target";
            d["道馆"] = "Gym";
            d["联盟"] = "League";
            d["训练家"] = "Trainer";
            d["护林员"] = "Ranger";
            d["个体值"] = "IVs";
            d["努力值"] = "EVs";
            d["种族值"] = "Base Stat Total";
            d["树果"] = "Berry";
            d["伤药"] = "Potion";
            d["全复药"] = "Full Restore";
            d["通常"] = "Usually";
            d["物理攻击"] = "Attack";
            d["物理防御"] = "Defense";
            d["特殊攻击"] = "Sp. Atk";
            d["特殊防御"] = "Sp. Def";
            d["体力"] = "HP";
            d["血量"] = "HP";
            d["技能"] = "move";
            d["专属技能"] = "signature move";
            d["变化技"] = "status move";
            d["图鉴"] = "Pokédex";
            d["收服"] = "capture";
            d["捕捉"] = "capture";
            d["高级球"] = "Ultra Ball";
            d["大师球"] = "Master Ball";
            d["超级球"] = "Great Ball";
            d["神奇糖果"] = "Rare Candy";
            d["进化石"] = "Evolution Stone";
            d["文柚果"] = "Sitrus Berry";
            d["橙橙果"] = "Oran Berry";
            d["苹野果"] = "Leppa Berry";
            d["太晶"] = "Tera";
            d["太晶属性"] = "Tera Type";
            d["太晶爆发"] = "Tera Blast";
            d["极巨"] = "Dynamax";
            d["超极巨化"] = "Gigantamax";
            d["闪光"] = "shiny";
            d["异兽"] = "Ultra Beast";
            d["幻兽"] = "Mythical Pokémon";
            d["神兽"] = "Legendary Pokémon";
            d["御三家"] = "starter Pokémon";
            d["超级进化"] = "Mega Evolution";
            d["原始回归"] = "Primal Reversion";
            d["羁绊变身"] = "Battle Bond";
            d["Z手环"] = "Z-Ring";
            d["特性胶囊"] = "Ability Capsule";
            d["特性膏药"] = "Ability Patch";
            d["闪避"] = "evasion";
            d["命中"] = "accuracy";
            d["冷却"] = "cooldown";
            d["一次性"] = "one-time";
            d["效果绝佳"] = "super effective";
            d["克制"] = "super effective";
            d["抵抗"] = "resisted";
            d["守住"] = "Protect";
            d["必中"] = "never misses";
            d["穿透"] = "bypass";
            d["能力"] = "stat";
            d["战力"] = "power";
            d["招式学习器"] = "TM";
            d["心之鳞片"] = "Heart Scale";
            d["回忆技"] = "reminder move";
            d["进化技"] = "evolution move";
            d["蛋招式"] = "Egg Move";
            d["前形态"] = "pre-evolution";
            d["地区"] = "region";
            d["通关"] = "clear";
            d["徽章"] = "Badge";
            d["委托"] = "commission";
            d["赏金"] = "bounty";
            d["偷猎"] = "poaching";
            d["反派"] = "villain";
            d["战俘"] = "prisoner";
            d["巢穴"] = "den";
            d["头目"] = "boss";
            d["霸主"] = "Alpha";
            d["等级："] = "Level: ";
            d["性格："] = "Nature: ";
            d["个体："] = "IVs: ";
            d["亲密度："] = "Affection: ";
            d["携带道具："] = "Held item: ";
            d["专属形态："] = "Special form: ";
            d["当前工作："] = "Current work: ";
            d["学习路线："] = "Learnset: ";
            d["太晶："] = "Tera: ";
            d["实战值"] = "Combat stat";
            d["个体"] = "IV";
            d["性格"] = "Nature";
            d["专属形态"] = "Special form";
            d["当前工作"] = "Current work";
            d["学习路线"] = "Learnset";
            d["等级"] = "Level";
            d["姿态："] = "Stance: ";
            d["AI战术："] = "AI Tactic: ";
            d["属性："] = "Type: ";
            d["Z招式:"] = "Z-Move: ";
            d["栏位显示"] = "Show in bar";
            d["已隐藏"] = "Hidden";
            return d;
        }
    }
}