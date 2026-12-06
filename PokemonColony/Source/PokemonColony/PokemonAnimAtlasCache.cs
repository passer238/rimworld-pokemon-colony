using System;
using System.Collections.Generic;
using System.IO;
using RimWorld;
using UnityEngine;
using Verse;

namespace PokemonColony
{
    public enum PokemonAnimState
    {
        Idle = 0,
        Walk = 1,
        Sleep = 2,
        Attack = 3
    }

    // 运行时按需懒加载 512x1024 POT 四态动作图集（4列x8行 @ 128x128），内置 LRU 上限防止多物种显存溢出。
    public static class PokemonAnimAtlasCache
    {
        private const int SheetWidth = 512;
        private const int SheetHeight = 1024;
        private const int CellSize = 128;
        private const int MaxCachedSheets = 64;

        private sealed class SheetEntry
        {
            public string Key;
            public Texture2D[] WalkSouth = new Texture2D[4];
            public Texture2D[] WalkNorth = new Texture2D[4];
            public Texture2D[] WalkEast = new Texture2D[4];
            public Texture2D[] WalkWest = new Texture2D[4];
            public Texture2D[] AttackSouth = new Texture2D[4];
            public Texture2D[] AttackNorth = new Texture2D[4];
            public Texture2D[] AttackEast = new Texture2D[4];
            public Texture2D[] AttackWest = new Texture2D[4];
            public Texture2D[] IdleSouth = new Texture2D[2];
            public Texture2D[] IdleNorth = new Texture2D[2];
            public Texture2D[] IdleEast = new Texture2D[2];
            public Texture2D[] IdleWest = new Texture2D[2];
            public Texture2D[] SleepFrames = new Texture2D[2];

            public Material[] WalkSouthMat = new Material[4];
            public Material[] WalkNorthMat = new Material[4];
            public Material[] WalkEastMat = new Material[4];
            public Material[] WalkWestMat = new Material[4];
            public Material[] AttackSouthMat = new Material[4];
            public Material[] AttackNorthMat = new Material[4];
            public Material[] AttackEastMat = new Material[4];
            public Material[] AttackWestMat = new Material[4];
            public Material[] IdleSouthMat = new Material[2];
            public Material[] IdleNorthMat = new Material[2];
            public Material[] IdleEastMat = new Material[2];
            public Material[] IdleWestMat = new Material[2];
            public Material[] SleepMat = new Material[2];

            public readonly List<Texture2D> AllTextures = new List<Texture2D>();
            public readonly List<Material> AllMaterials = new List<Material>();
        }

        private static readonly Dictionary<string, SheetEntry> Cache =
            new Dictionary<string, SheetEntry>(StringComparer.Ordinal);
        private static readonly List<string> LruOrder = new List<string>();
        private static readonly HashSet<string> MissingSheets =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly object ExistsLock = new object();
        private static readonly Dictionary<string, bool> ExistsProbeCache =
            new Dictionary<string, bool>(StringComparer.Ordinal);

        public static void ClearCache()
        {
            foreach (KeyValuePair<string, SheetEntry> kv in Cache)
            {
                DestroyEntry(kv.Value);
            }
            Cache.Clear();
            LruOrder.Clear();
            MissingSheets.Clear();
            lock (ExistsLock)
            {
                ExistsProbeCache.Clear();
            }
        }

        private static void DestroyEntry(SheetEntry entry)
        {
            if (entry == null) return;
            for (int i = 0; i < entry.AllMaterials.Count; i++)
            {
                if (entry.AllMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(entry.AllMaterials[i]);
                }
            }
            for (int i = 0; i < entry.AllTextures.Count; i++)
            {
                if (entry.AllTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(entry.AllTextures[i]);
                }
            }
            entry.AllMaterials.Clear();
            entry.AllTextures.Clear();
        }

        private static bool SheetFileExists(string relPath)
        {
            if (string.IsNullOrEmpty(relPath) || string.IsNullOrEmpty(PokemonColonyMod.ModRootDir))
            {
                return false;
            }
            bool exists;
            lock (ExistsLock)
            {
                if (ExistsProbeCache.TryGetValue(relPath, out exists))
                {
                    return exists;
                }
            }
            string fullPath = Path.Combine(PokemonColonyMod.ModRootDir, "AnimSheets", relPath);
            exists = File.Exists(fullPath);
            lock (ExistsLock)
            {
                ExistsProbeCache[relPath] = exists;
            }
            return exists;
        }

        public static bool TryResolveSheetRelPath(Pawn pawn, CompPokemon comp, out string relPath)
        {
            relPath = null;
            if (pawn == null || comp == null || comp.Props == null)
            {
                return false;
            }

            string formKey = PawnRenderNode_PokemonBody.ResolveActiveFormTexKey(pawn, comp);
            if (!string.IsNullOrEmpty(formKey) && PawnRenderNode_PokemonBody.HasDedicatedFormTexture(formKey))
            {
                if (comp.isShiny)
                {
                    string fShiny = Path.Combine("FormsShiny", formKey + "_Shiny.png");
                    if (SheetFileExists(fShiny))
                    {
                        relPath = fShiny;
                        return true;
                    }
                    // 该形态虽有独立贴图，但若无闪光图集则返回 false 走静态 PokemonFormsShiny，禁止误用普色或基础种图集
                    return false;
                }
                string fNorm = Path.Combine("Forms", formKey + ".png");
                if (SheetFileExists(fNorm))
                {
                    relPath = fNorm;
                    return true;
                }
                return false;
            }

            string folder = PokemonSpriteVariants.SpeciesFolder(pawn);
            if (string.IsNullOrEmpty(folder))
            {
                return false;
            }

            if (comp.isShiny)
            {
                if (pawn.gender == Gender.Female)
                {
                    string femShiny = Path.Combine("GenderShiny", folder + "_Shiny_Female.png");
                    if (SheetFileExists(femShiny)) { relPath = femShiny; return true; }
                }
                else if (pawn.gender == Gender.Male)
                {
                    string maleShiny = Path.Combine("GenderShiny", folder + "_Shiny_Male.png");
                    if (SheetFileExists(maleShiny)) { relPath = maleShiny; return true; }
                }
                string baseShiny = Path.Combine("BaseShiny", folder + "_Shiny.png");
                if (SheetFileExists(baseShiny)) { relPath = baseShiny; return true; }
                return false;
            }

            if (pawn.gender == Gender.Female)
            {
                string fem = Path.Combine("Gender", folder + "_Female.png");
                if (SheetFileExists(fem)) { relPath = fem; return true; }
            }
            else if (pawn.gender == Gender.Male)
            {
                string male = Path.Combine("Gender", folder + "_Male.png");
                if (SheetFileExists(male)) { relPath = male; return true; }
            }

            string baseNorm = Path.Combine("Base", folder + ".png");
            if (SheetFileExists(baseNorm)) { relPath = baseNorm; return true; }
            return false;
        }

        public static bool HasSheetFor(Pawn pawn, CompPokemon comp)
        {
            string relPath;
            return TryResolveSheetRelPath(pawn, comp, out relPath);
        }

        public static bool TryGetAnimFrame(
            Pawn pawn,
            CompPokemon comp,
            PokemonAnimState state,
            Rot4 facing,
            int frameIndex,
            out Material sharedMat,
            out Texture2D frameTex)
        {
            sharedMat = null;
            frameTex = null;
            string relPath;
            if (!TryResolveSheetRelPath(pawn, comp, out relPath))
            {
                return false;
            }

            SheetEntry entry = GetOrLoadEntry(relPath);
            if (entry == null)
            {
                return false;
            }

            Texture2D[] texArr;
            Material[] matArr;
            SelectArrays(entry, state, facing, out texArr, out matArr);
            if (texArr == null || texArr.Length == 0 || matArr == null || matArr.Length == 0)
            {
                return false;
            }

            int idx = frameIndex % texArr.Length;
            if (idx < 0) idx += texArr.Length;
            frameTex = texArr[idx];
            sharedMat = matArr[idx];
            return frameTex != null && sharedMat != null;
        }

        private static void SelectArrays(
            SheetEntry entry,
            PokemonAnimState state,
            Rot4 facing,
            out Texture2D[] texArr,
            out Material[] matArr)
        {
            if (state == PokemonAnimState.Sleep)
            {
                texArr = entry.SleepFrames;
                matArr = entry.SleepMat;
                return;
            }
            if (state == PokemonAnimState.Attack)
            {
                if (facing == Rot4.North) { texArr = entry.AttackNorth; matArr = entry.AttackNorthMat; return; }
                if (facing == Rot4.East) { texArr = entry.AttackEast; matArr = entry.AttackEastMat; return; }
                if (facing == Rot4.West) { texArr = entry.AttackWest; matArr = entry.AttackWestMat; return; }
                texArr = entry.AttackSouth; matArr = entry.AttackSouthMat;
                return;
            }
            if (state == PokemonAnimState.Walk)
            {
                if (facing == Rot4.North) { texArr = entry.WalkNorth; matArr = entry.WalkNorthMat; return; }
                if (facing == Rot4.East) { texArr = entry.WalkEast; matArr = entry.WalkEastMat; return; }
                if (facing == Rot4.West) { texArr = entry.WalkWest; matArr = entry.WalkWestMat; return; }
                texArr = entry.WalkSouth; matArr = entry.WalkSouthMat;
                return;
            }
            // Idle
            if (facing == Rot4.North) { texArr = entry.IdleNorth; matArr = entry.IdleNorthMat; return; }
            if (facing == Rot4.East) { texArr = entry.IdleEast; matArr = entry.IdleEastMat; return; }
            if (facing == Rot4.West) { texArr = entry.IdleWest; matArr = entry.IdleWestMat; return; }
            texArr = entry.IdleSouth; matArr = entry.IdleSouthMat;
        }

        private static SheetEntry GetOrLoadEntry(string relPath)
        {
            SheetEntry cached;
            if (Cache.TryGetValue(relPath, out cached))
            {
                TouchLru(relPath);
                return cached;
            }
            if (MissingSheets.Contains(relPath) || string.IsNullOrEmpty(PokemonColonyMod.ModRootDir))
            {
                return null;
            }

            string fullPath = Path.Combine(PokemonColonyMod.ModRootDir, "AnimSheets", relPath);
            if (!File.Exists(fullPath))
            {
                MissingSheets.Add(relPath);
                return null;
            }

            Texture2D atlas = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!UnityEngine.ImageConversion.LoadImage(atlas, bytes)
                    || atlas.width != SheetWidth
                    || atlas.height != SheetHeight)
                {
                    UnityEngine.Object.Destroy(atlas);
                    MissingSheets.Add(relPath);
                    return null;
                }

                Color32[] pixels = atlas.GetPixels32();
                UnityEngine.Object.Destroy(atlas);
                atlas = null;

                SheetEntry entry = BuildEntryFromPixels(relPath, pixels);
                EvictIfNeeded();
                Cache[relPath] = entry;
                LruOrder.Insert(0, relPath);
                return entry;
            }
            catch
            {
                if (atlas != null) UnityEngine.Object.Destroy(atlas);
                MissingSheets.Add(relPath);
                return null;
            }
        }

        private static SheetEntry BuildEntryFromPixels(string relPath, Color32[] atlasPixels)
        {
            SheetEntry entry = new SheetEntry();
            entry.Key = relPath;

            bool usePoint = PokemonColonyMod.Settings.usePixelPointFilter;
            FilterMode filterMode = usePoint ? FilterMode.Point : FilterMode.Bilinear;
            int aniso = usePoint ? 0 : 2;
            Shader shader = ShaderDatabase.Cutout;
            Color32[] scratch = new Color32[CellSize * CellSize];

            // Row 0: Walk South (4), Row 1: Walk North (4), Row 2: Walk East (4)
            for (int c = 0; c < 4; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 0, false, filterMode, aniso, shader, out entry.WalkSouth[c], out entry.WalkSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 1, false, filterMode, aniso, shader, out entry.WalkNorth[c], out entry.WalkNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 2, false, filterMode, aniso, shader, out entry.WalkEast[c], out entry.WalkEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 2, true, filterMode, aniso, shader, out entry.WalkWest[c], out entry.WalkWestMat[c]);
            }

            // Row 3: Attack South (4), Row 4: Attack North (4), Row 5: Attack East (4)
            for (int c = 0; c < 4; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 3, false, filterMode, aniso, shader, out entry.AttackSouth[c], out entry.AttackSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 4, false, filterMode, aniso, shader, out entry.AttackNorth[c], out entry.AttackNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 5, false, filterMode, aniso, shader, out entry.AttackEast[c], out entry.AttackEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 5, true, filterMode, aniso, shader, out entry.AttackWest[c], out entry.AttackWestMat[c]);
            }

            // Row 6: Idle South (Col 0-1) + Idle East (Col 2-3)
            // Row 7: Idle North (Col 0-1) + Sleep (Col 2-3)
            for (int c = 0; c < 2; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 6, false, filterMode, aniso, shader, out entry.IdleSouth[c], out entry.IdleSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 6, false, filterMode, aniso, shader, out entry.IdleEast[c], out entry.IdleEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 6, true, filterMode, aniso, shader, out entry.IdleWest[c], out entry.IdleWestMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 7, false, filterMode, aniso, shader, out entry.IdleNorth[c], out entry.IdleNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 7, false, filterMode, aniso, shader, out entry.SleepFrames[c], out entry.SleepMat[c]);
            }

            return entry;
        }

        private static void SliceFrame(
            SheetEntry entry,
            Color32[] atlasPixels,
            Color32[] dstBuf,
            int col,
            int pngRowFromTop,
            bool flipHorizontal,
            FilterMode filterMode,
            int aniso,
            Shader shader,
            out Texture2D tex,
            out Material mat)
        {
            int srcStartX = col * CellSize;
            // Unity GetPixels32 原点在左下角，而 PNG 顶部第 0 行位于 Unity 最高 Y 块 (7 - row) * 128
            int srcStartY = (7 - pngRowFromTop) * CellSize;

            for (int y = 0; y < CellSize; y++)
            {
                int srcRowBase = (srcStartY + y) * SheetWidth + srcStartX;
                int dstRowBase = y * CellSize;
                if (flipHorizontal)
                {
                    for (int x = 0; x < CellSize; x++)
                    {
                        dstBuf[dstRowBase + (CellSize - 1 - x)] = atlasPixels[srcRowBase + x];
                    }
                }
                else
                {
                    for (int x = 0; x < CellSize; x++)
                    {
                        dstBuf[dstRowBase + x] = atlasPixels[srcRowBase + x];
                    }
                }
            }

            tex = new Texture2D(CellSize, CellSize, TextureFormat.RGBA32, false);
            tex.filterMode = filterMode;
            tex.anisoLevel = aniso;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(dstBuf);
            tex.Apply(false);

            mat = new Material(shader);
            mat.mainTexture = tex;
            mat.color = Color.white;

            entry.AllTextures.Add(tex);
            entry.AllMaterials.Add(mat);
        }

        private static void TouchLru(string key)
        {
            int idx = LruOrder.IndexOf(key);
            if (idx > 0)
            {
                LruOrder.RemoveAt(idx);
                LruOrder.Insert(0, key);
            }
            else if (idx < 0)
            {
                LruOrder.Insert(0, key);
            }
        }

        private static void EvictIfNeeded()
        {
            while (Cache.Count >= MaxCachedSheets && LruOrder.Count > 0)
            {
                int last = LruOrder.Count - 1;
                string victim = LruOrder[last];
                LruOrder.RemoveAt(last);
                SheetEntry victimEntry;
                if (Cache.TryGetValue(victim, out victimEntry))
                {
                    DestroyEntry(victimEntry);
                    Cache.Remove(victim);
                }
            }
        }
    }
}
