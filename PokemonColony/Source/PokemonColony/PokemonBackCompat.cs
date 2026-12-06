using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using RimWorld;
using Verse;

namespace PokemonColony
{
    // 旧存档 defName 迁移（不使用 Harmony）。
    //
    // 生产别名只保留真实历史名：D-015 的 PKC_Porygon2 / Corpse_PKC_Porygon2。
    // 合成测试名 PKC_RotomOld / Corpse_PKC_RotomOld 仅在
    // alias_test_extras.txt 存在时注册（测试专用），生产环境不注册。
    public class PkcBackCompatConverter : BackCompatibilityConverter
    {
        internal static readonly Dictionary<string, string> LegacyDefNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "PKC_Porygon2", "PKC_PorygonTwo" },
            { "Corpse_PKC_Porygon2", "Corpse_PKC_PorygonTwo" },
        };

        private static readonly Dictionary<string, string> TestOnlyLegacyNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "PKC_RotomOld", "PKC_Rotom" },
            { "Corpse_PKC_RotomOld", "Corpse_PKC_Rotom" },
        };

        internal static bool TestExtrasEnabled
        {
            get { return System.IO.File.Exists(PokemonBackCompat.AliasExtrasFlag); }
        }

        internal static bool TryGetLegacyNewName(string oldName, out string newName)
        {
            newName = null;
            if (string.IsNullOrEmpty(oldName)) return false;
            if (LegacyDefNames.TryGetValue(oldName, out newName)) return true;
            return TestExtrasEnabled && TestOnlyLegacyNames.TryGetValue(oldName, out newName);
        }

        public override bool AppliesToVersion(int oldVersion, int newVersion)
        {
            return true;
        }

        public override string BackCompatibleDefName(Type defType, string defName, bool forDefInjections, XmlNode node)
        {
            string newName;
            if (!TryGetLegacyNewName(defName, out newName))
            {
                return null;
            }
            if (!DefExists(defType, newName))
            {
                Log.Error("[PokemonColony] Legacy defName '" + defName + "' has mapping to '" + newName
                    + "' but that Def does not exist; leaving unresolved.");
                return null;
            }
            Log.Message("[PokemonColony] Migrated legacy defName '" + defName + "' -> '" + newName
                + "' (" + (defType != null ? defType.Name : "null") + ").");
            return newName;
        }

        private static bool DefExists(Type defType, string defName)
        {
            if (defType == null) return false;
            try
            {
                if (defType == typeof(ThingDef)) return DefDatabase<ThingDef>.GetNamedSilentFail(defName) != null;
                if (defType == typeof(PawnKindDef)) return DefDatabase<PawnKindDef>.GetNamedSilentFail(defName) != null;
                if (defType == typeof(HediffDef)) return DefDatabase<HediffDef>.GetNamedSilentFail(defName) != null;
                if (defType == typeof(AbilityDef)) return DefDatabase<AbilityDef>.GetNamedSilentFail(defName) != null;
                if (defType == typeof(ResearchProjectDef)) return DefDatabase<ResearchProjectDef>.GetNamedSilentFail(defName) != null;
                if (defType == typeof(RecipeDef)) return DefDatabase<RecipeDef>.GetNamedSilentFail(defName) != null;
                MethodInfo m = typeof(DefDatabase<>).MakeGenericType(defType).GetMethod("GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static);
                if (m != null) return m.Invoke(null, new object[] { defName }) != null;
            }
            catch
            {
            }
            return false;
        }

        public override Type GetBackCompatibleType(Type baseType, string providedClassName, XmlNode node)
        {
            return null;
        }

        public override void PostExposeData(object obj)
        {
        }
    }

    [StaticConstructorOnStartup]
    public static class PokemonBackCompat
    {
        private const string AliasTestDisableFlag = @"C:\Users\TH\AppData\Local\Temp\opencode\pkc_live\backcompat_only.txt";
        public const string AliasExtrasFlag = @"C:\Users\TH\AppData\Local\Temp\opencode\pkc_live\alias_test_extras.txt";

        static PokemonBackCompat()
        {
            try
            {
                bool dummy = BackCompatibility.SaveCompatibleMinorVersions != null;
                if (!dummy) { }

                FieldInfo f = typeof(BackCompatibility).GetField("conversionChain", BindingFlags.NonPublic | BindingFlags.Static);
                List<BackCompatibilityConverter> chain = f != null ? f.GetValue(null) as List<BackCompatibilityConverter> : null;
                if (chain != null)
                {
                    bool present = false;
                    for (int i = 0; i < chain.Count; i++) if (chain[i] is PkcBackCompatConverter) present = true;
                    if (!present)
                    {
                        chain.Add(new PkcBackCompatConverter());
                        Log.Message("[PokemonColony] Legacy defName migration converter registered.");
                    }
                }
                else
                {
                    Log.Error("[PokemonColony] Could not access BackCompatibility.conversionChain; version-based migration disabled.");
                }

                if (!System.IO.File.Exists(AliasTestDisableFlag))
                {
                    RegisterAliases();
                }
                else
                {
                    Log.Message("[PokemonColony] Alias registration skipped by backcompat_only.txt (BackCompatibility main-path test).");
                }
            }
            catch (Exception e)
            {
                Log.Error("[PokemonColony] Legacy defName migration registration failed: " + e);
            }
        }

        public static void EnsureAliases()
        {
            try
            {
                if (System.IO.File.Exists(AliasTestDisableFlag)) return;
                RegisterAliases();
            }
            catch (Exception e)
            {
                Log.Error("[PokemonColony] EnsureAliases failed: " + e);
            }
        }

        private static void RegisterAliases()
        {
            RegisterAlias(typeof(ThingDef), "PKC_Porygon2", "PKC_PorygonTwo");
            RegisterAlias(typeof(PawnKindDef), "PKC_Porygon2", "PKC_PorygonTwo");
            RegisterAlias(typeof(ThingDef), "Corpse_PKC_Porygon2", "Corpse_PKC_PorygonTwo");

            if (PkcBackCompatConverter.TestExtrasEnabled)
            {
                RegisterAlias(typeof(ThingDef), "PKC_RotomOld", "PKC_Rotom");
                RegisterAlias(typeof(PawnKindDef), "PKC_RotomOld", "PKC_Rotom");
                RegisterAlias(typeof(ThingDef), "Corpse_PKC_RotomOld", "Corpse_PKC_Rotom");
            }
        }

        // 旧档里的图鉴/收服列表保存的是 defName 字符串，不是 Def 引用；
        // 加载成功后把它们归一化到当前 defName，避免图鉴里长期残留旧名。
        public static void NormalizeLegacyDefNames(List<string> names)
        {
            if (names == null) return;
            for (int i = 0; i < names.Count; i++)
            {
                string oldName = names[i];
                string newName;
                if (!PkcBackCompatConverter.TryGetLegacyNewName(oldName, out newName)) continue;
                if (string.Equals(oldName, newName, StringComparison.Ordinal)) continue;
                names[i] = newName;
                for (int j = names.Count - 1; j > i; j--)
                {
                    if (string.Equals(names[j], newName, StringComparison.Ordinal)) names.RemoveAt(j);
                }
                Log.Message("[PokemonColony] Normalized legacy species name '" + oldName + "' -> '" + newName + "'.");
            }
        }

        private static void RegisterAlias(Type defType, string oldName, string newName)
        {
            try
            {
                Type dbType = typeof(DefDatabase<>).MakeGenericType(defType);
                FieldInfo f = dbType.GetField("defsByName", BindingFlags.NonPublic | BindingFlags.Static);
                System.Collections.IDictionary dict = f != null ? f.GetValue(null) as System.Collections.IDictionary : null;
                if (dict == null)
                {
                    Log.Error("[PokemonColony] Could not access DefDatabase<" + defType.Name + ">.defsByName for alias " + oldName + ".");
                    return;
                }
                object newDef = dict.Contains(newName) ? dict[newName] : null;
                if (newDef == null)
                {
                    Log.Error("[PokemonColony] Alias target '" + newName + "' not found for old name '" + oldName + "' (" + defType.Name + "); alias not registered.");
                    return;
                }
                if (dict.Contains(oldName))
                {
                    object existing = dict[oldName];
                    if (!object.ReferenceEquals(existing, newDef))
                    {
                        Log.Warning("[PokemonColony] Alias conflict: old name '" + oldName + "' already resolves to a different Def ("
                            + (existing != null ? existing.GetType().Name : "null") + "); not overwriting.");
                    }
                    return;
                }
                dict[oldName] = newDef;
                Log.Message("[PokemonColony] Registered def alias '" + oldName + "' -> '" + newName + "' (" + defType.Name + ").");
            }
            catch (Exception e)
            {
                Log.Error("[PokemonColony] RegisterAlias failed for " + oldName + " -> " + newName + ": " + e);
            }
        }
    }
}