using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimPoke
{
    public enum PokemonAnimState
    {
        Idle = 0,
        Walk = 1,
        Sleep = 2,
        Attack = 3,
        Shoot = 4,
        Charge = 5,
        Hurt = 6,
        Hop = 7
    }

    // 运行时按需懒加载 POT 动作图集（512x1024 = 128px 帧，1024x2048 = 256px 高清帧），
    // 主图集 4 态 + 扩展图集 Shoot/Charge/Hurt/Hop，内置 LRU 上限防止显存溢出。
    public static class PokemonAnimAtlasCache
    {
        private const int DefaultCellSize = 128;
        private const int MaxCachedSheets = 64;
        private const int MaxCachedExtSheets = 48;
        private const long PixelBudgetPerSheetClass = 64L * 32 * 128 * 128; // 64 张 128px 图集的像素预算

        private abstract class AtlasEntryBase
        {
            public string Key;
            public int Cell = DefaultCellSize;
            public readonly List<Texture2D> AllTextures = new List<Texture2D>();
            public readonly List<Material> AllMaterials = new List<Material>();
        }

        private sealed class SheetEntry : AtlasEntryBase
        {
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
        }

        private sealed class ExtSheetEntry : AtlasEntryBase
        {
            public Texture2D[] ShootSouth = new Texture2D[4];
            public Texture2D[] ShootNorth = new Texture2D[4];
            public Texture2D[] ShootEast = new Texture2D[4];
            public Texture2D[] ShootWest = new Texture2D[4];
            public Texture2D[] ChargeSouth = new Texture2D[4];
            public Texture2D[] ChargeNorth = new Texture2D[4];
            public Texture2D[] ChargeEast = new Texture2D[4];
            public Texture2D[] ChargeWest = new Texture2D[4];
            public Texture2D[] HurtSouth = new Texture2D[2];
            public Texture2D[] HurtNorth = new Texture2D[2];
            public Texture2D[] HurtEast = new Texture2D[2];
            public Texture2D[] HurtWest = new Texture2D[2];
            public Texture2D[] HopFrames = new Texture2D[2];

            public Material[] ShootSouthMat = new Material[4];
            public Material[] ShootNorthMat = new Material[4];
            public Material[] ShootEastMat = new Material[4];
            public Material[] ShootWestMat = new Material[4];
            public Material[] ChargeSouthMat = new Material[4];
            public Material[] ChargeNorthMat = new Material[4];
            public Material[] ChargeEastMat = new Material[4];
            public Material[] ChargeWestMat = new Material[4];
            public Material[] HurtSouthMat = new Material[2];
            public Material[] HurtNorthMat = new Material[2];
            public Material[] HurtEastMat = new Material[2];
            public Material[] HurtWestMat = new Material[2];
            public Material[] HopMat = new Material[2];
        }

        private sealed class RetiredEntry
        {
            public AtlasEntryBase Entry;
            public float RetireAtSeconds;
            public int RetireAtFrame;
        }

        private sealed class RefMaterialComparer : IEqualityComparer<Material>
        {
            public static readonly RefMaterialComparer Instance = new RefMaterialComparer();

            public bool Equals(Material x, Material y)
            {
                return object.ReferenceEquals(x, y);
            }

            public int GetHashCode(Material obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        private enum LoadPixelsStatus
        {
            Ok = 0,
            PermanentFail = 1,
            DeferToMainThread = 2
        }

        private delegate T AtlasEntryBuilder<T>(string relPath, Color32[] pixels, int cellSize) where T : AtlasEntryBase;

        private static readonly long ClockOriginUtcTicks = DateTime.UtcNow.Ticks;

        private static readonly object CacheLock = new object();
        private static readonly Dictionary<string, SheetEntry> Cache =
            new Dictionary<string, SheetEntry>(StringComparer.Ordinal);
        private static readonly List<string> LruOrder = new List<string>();
        private static readonly HashSet<string> MissingSheets =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> LoadingSheets =
            new HashSet<string>(StringComparer.Ordinal);

        private static readonly Dictionary<string, ExtSheetEntry> ExtCache =
            new Dictionary<string, ExtSheetEntry>(StringComparer.Ordinal);
        private static readonly List<string> ExtLruOrder = new List<string>();
        private static readonly HashSet<string> ExtMissingSheets =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> ExtLoadingSheets =
            new HashSet<string>(StringComparer.Ordinal);

        private static readonly HashSet<string> PendingMainSet =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> PendingMainQueue = new List<string>();
        private static readonly HashSet<string> PendingExtSet =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> PendingExtQueue = new List<string>();
        private static readonly List<RetiredEntry> RetiredEntries = new List<RetiredEntry>();
        private static readonly HashSet<Material> ActiveAnimMaterials =
            new HashSet<Material>(RefMaterialComparer.Instance);
        private static int LastObservedFrameCount = -1;
        private static int MainThreadFrameTicks = 0;

        private static readonly object ExistsLock = new object();
        private static readonly Dictionary<string, bool> ExistsProbeCache =
            new Dictionary<string, bool>(StringComparer.Ordinal);
        private static readonly Dictionary<string, bool> ExtExistsProbeCache =
            new Dictionary<string, bool>(StringComparer.Ordinal);

        static PokemonAnimAtlasCache()
        {
            Log.Message("[RimPoke] AnimAtlas v6.10.0 active (main-thread GPU upload + MPB tint + thread-safe LRU + 128px/256px dual-spec)");
        }

        public static bool IsAnimMaterial(Material mat)
        {
            if (object.ReferenceEquals(mat, null))
            {
                return false;
            }
            lock (CacheLock)
            {
                return ActiveAnimMaterials.Contains(mat);
            }
        }

        public static float AnimNowSeconds()
        {
            long elapsedTicks = DateTime.UtcNow.Ticks - ClockOriginUtcTicks;
            if (elapsedTicks < 0L)
            {
                elapsedTicks = 0L;
            }
            return (float)(elapsedTicks / 10000000.0);
        }

        public static void ClearCache()
        {
            float nowSec = AnimNowSeconds();
            lock (CacheLock)
            {
                int retireFrame = MainThreadFrameTicks + 8;
                foreach (KeyValuePair<string, SheetEntry> kv in Cache)
                {
                    if (kv.Value != null)
                    {
                        RetiredEntries.Add(new RetiredEntry
                        {
                            Entry = kv.Value,
                            RetireAtSeconds = nowSec + 0.5f,
                            RetireAtFrame = retireFrame
                        });
                    }
                }
                Cache.Clear();
                LruOrder.Clear();
                MissingSheets.Clear();
                LoadingSheets.Clear();
                PendingMainSet.Clear();
                PendingMainQueue.Clear();

                foreach (KeyValuePair<string, ExtSheetEntry> kv in ExtCache)
                {
                    if (kv.Value != null)
                    {
                        RetiredEntries.Add(new RetiredEntry
                        {
                            Entry = kv.Value,
                            RetireAtSeconds = nowSec + 0.5f,
                            RetireAtFrame = retireFrame
                        });
                    }
                }
                ExtCache.Clear();
                ExtLruOrder.Clear();
                ExtMissingSheets.Clear();
                ExtLoadingSheets.Clear();
                PendingExtSet.Clear();
                PendingExtQueue.Clear();
            }

            lock (ExistsLock)
            {
                ExistsProbeCache.Clear();
                ExtExistsProbeCache.Clear();
            }

            if (UnityData.IsInMainThread)
            {
                FlushRetiredOnMainThread(false);
            }
        }

        private static void DestroyEntry(AtlasEntryBase entry)
        {
            if (entry == null || !UnityData.IsInMainThread) return;
            lock (CacheLock)
            {
                for (int i = 0; i < entry.AllMaterials.Count; i++)
                {
                    Material m = entry.AllMaterials[i];
                    if (!object.ReferenceEquals(m, null))
                    {
                        ActiveAnimMaterials.Remove(m);
                    }
                }
            }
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

        private static bool FileExistsInFolder(string folderName, string relPath, Dictionary<string, bool> probeCache)
        {
            if (string.IsNullOrEmpty(relPath) || string.IsNullOrEmpty(RimPokeMod.ModRootDir))
            {
                return false;
            }
            bool exists;
            lock (ExistsLock)
            {
                if (probeCache.TryGetValue(relPath, out exists))
                {
                    return exists;
                }
            }
            string fullPath = Path.Combine(RimPokeMod.ModRootDir, folderName, relPath);
            exists = File.Exists(fullPath);
            lock (ExistsLock)
            {
                probeCache[relPath] = exists;
            }
            return exists;
        }

        private static bool SheetFileExists(string relPath)
        {
            return FileExistsInFolder("AnimSheets", relPath, ExistsProbeCache);
        }

        private static bool ExtSheetFileExists(string relPath)
        {
            return FileExistsInFolder("AnimSheetsExt", relPath, ExtExistsProbeCache);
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

            if (IsExtendedState(state))
            {
                if (ExtSheetFileExists(relPath))
                {
                    ExtSheetEntry extEntry = GetOrLoadExtEntry(relPath);
                    if (extEntry != null)
                    {
                        Texture2D[] extTex;
                        Material[] extMat;
                        SelectExtArrays(extEntry, state, facing, out extTex, out extMat);
                        if (PickArrayFrame(extTex, extMat, frameIndex, out sharedMat, out frameTex))
                        {
                            return true;
                        }
                    }
                }
                // 无扩展图集时优雅回退到主图集（Shoot/Charge -> Attack；Hurt/Hop -> Idle）
                state = (state == PokemonAnimState.Shoot || state == PokemonAnimState.Charge)
                    ? PokemonAnimState.Attack
                    : PokemonAnimState.Idle;
            }

            SheetEntry entry = GetOrLoadEntry(relPath);
            if (entry == null)
            {
                return false;
            }

            Texture2D[] texArr;
            Material[] matArr;
            SelectArrays(entry, state, facing, out texArr, out matArr);
            return PickArrayFrame(texArr, matArr, frameIndex, out sharedMat, out frameTex);
        }

        private static bool IsExtendedState(PokemonAnimState state)
        {
            return state == PokemonAnimState.Shoot
                || state == PokemonAnimState.Charge
                || state == PokemonAnimState.Hurt
                || state == PokemonAnimState.Hop;
        }

        private static bool PickArrayFrame(
            Texture2D[] texArr,
            Material[] matArr,
            int frameIndex,
            out Material sharedMat,
            out Texture2D frameTex)
        {
            sharedMat = null;
            frameTex = null;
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

        private static void SelectExtArrays(
            ExtSheetEntry entry,
            PokemonAnimState state,
            Rot4 facing,
            out Texture2D[] texArr,
            out Material[] matArr)
        {
            if (state == PokemonAnimState.Hop)
            {
                texArr = entry.HopFrames;
                matArr = entry.HopMat;
                return;
            }
            if (state == PokemonAnimState.Hurt)
            {
                if (facing == Rot4.North) { texArr = entry.HurtNorth; matArr = entry.HurtNorthMat; return; }
                if (facing == Rot4.East) { texArr = entry.HurtEast; matArr = entry.HurtEastMat; return; }
                if (facing == Rot4.West) { texArr = entry.HurtWest; matArr = entry.HurtWestMat; return; }
                texArr = entry.HurtSouth; matArr = entry.HurtSouthMat;
                return;
            }
            if (state == PokemonAnimState.Charge)
            {
                if (facing == Rot4.North) { texArr = entry.ChargeNorth; matArr = entry.ChargeNorthMat; return; }
                if (facing == Rot4.East) { texArr = entry.ChargeEast; matArr = entry.ChargeEastMat; return; }
                if (facing == Rot4.West) { texArr = entry.ChargeWest; matArr = entry.ChargeWestMat; return; }
                texArr = entry.ChargeSouth; matArr = entry.ChargeSouthMat;
                return;
            }
            // Shoot
            if (facing == Rot4.North) { texArr = entry.ShootNorth; matArr = entry.ShootNorthMat; return; }
            if (facing == Rot4.East) { texArr = entry.ShootEast; matArr = entry.ShootEastMat; return; }
            if (facing == Rot4.West) { texArr = entry.ShootWest; matArr = entry.ShootWestMat; return; }
            texArr = entry.ShootSouth; matArr = entry.ShootSouthMat;
        }

        private static LoadPixelsStatus TryLoadAtlasPixels(
            string folderName,
            string relPath,
            out Color32[] pixels,
            out int cellSize)
        {
            pixels = null;
            cellSize = 0;
            if (!UnityData.IsInMainThread)
            {
                return LoadPixelsStatus.DeferToMainThread;
            }
            if (string.IsNullOrEmpty(relPath) || string.IsNullOrEmpty(RimPokeMod.ModRootDir))
            {
                return LoadPixelsStatus.PermanentFail;
            }
            string fullPath = Path.Combine(RimPokeMod.ModRootDir, folderName, relPath);
            if (!File.Exists(fullPath))
            {
                return LoadPixelsStatus.PermanentFail;
            }
            Texture2D atlas = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!UnityEngine.ImageConversion.LoadImage(atlas, bytes)
                    || atlas.width % 4 != 0
                    || atlas.height != atlas.width * 2
                    || atlas.width < 256
                    || atlas.width > 2048)
                {
                    Log.Warning("[RimPoke] Anim atlas rejected: " + relPath + " " + atlas.width + "x" + atlas.height);
                    UnityEngine.Object.Destroy(atlas);
                    return LoadPixelsStatus.PermanentFail;
                }
                cellSize = atlas.width / 4;
                if (cellSize != DefaultCellSize)
                {
                    Log.Message("[RimPoke] HD anim atlas loaded: " + relPath + " " + atlas.width + "x" + atlas.height + " cell=" + cellSize);
                }
                pixels = atlas.GetPixels32();
                UnityEngine.Object.Destroy(atlas);
                return LoadPixelsStatus.Ok;
            }
            catch (Exception ex)
            {
                if (atlas != null)
                {
                    try { UnityEngine.Object.Destroy(atlas); } catch { }
                }
                if (!UnityData.IsInMainThread)
                {
                    return LoadPixelsStatus.DeferToMainThread;
                }
                Log.Warning("[RimPoke] Anim atlas load failed: " + relPath + " (" + ex.GetType().Name + ": " + ex.Message + ")");
                return LoadPixelsStatus.PermanentFail;
            }
        }

        private static T GetOrLoadEntryCore<T>(
            string folderName,
            string relPath,
            Dictionary<string, T> cache,
            List<string> lruOrder,
            HashSet<string> missingSet,
            HashSet<string> loadingSet,
            HashSet<string> pendingSet,
            List<string> pendingQueue,
            int maxCached,
            AtlasEntryBuilder<T> builder) where T : AtlasEntryBase
        {
            if (string.IsNullOrEmpty(relPath))
            {
                return null;
            }
            lock (CacheLock)
            {
                T cached;
                if (cache.TryGetValue(relPath, out cached))
                {
                    TouchLru(lruOrder, relPath);
                    return cached;
                }
                if (missingSet.Contains(relPath) || loadingSet.Contains(relPath))
                {
                    return null;
                }
                // RimWorld 1.7 Waylith 并行预渲染作业不会在工作线程调用 Texture2D/Material 时抛异常，
                // 必须显式限制所有 GPU 纹理与材质创建严格在主线程执行，工作线程仅登记待加载队列。
                if (!UnityData.IsInMainThread)
                {
                    if (pendingSet.Add(relPath))
                    {
                        pendingQueue.Add(relPath);
                    }
                    return null;
                }
                loadingSet.Add(relPath);
            }

            T built = null;
            LoadPixelsStatus status = LoadPixelsStatus.PermanentFail;
            bool finalized = false;
            try
            {
                Color32[] pixels;
                int cellSize;
                status = TryLoadAtlasPixels(folderName, relPath, out pixels, out cellSize);
                if (status == LoadPixelsStatus.Ok)
                {
                    try
                    {
                        built = builder(relPath, pixels, cellSize);
                    }
                    catch (Exception ex)
                    {
                        if (built != null)
                        {
                            try { DestroyEntry(built); } catch { }
                            built = null;
                        }
                        if (!UnityData.IsInMainThread)
                        {
                            status = LoadPixelsStatus.DeferToMainThread;
                        }
                        else
                        {
                            Log.Warning("[RimPoke] Anim atlas build failed: " + relPath + " (" + ex.GetType().Name + ": " + ex.Message + ")");
                            status = LoadPixelsStatus.PermanentFail;
                        }
                    }
                }

                float nowSec = AnimNowSeconds();
                lock (CacheLock)
                {
                    loadingSet.Remove(relPath);
                    finalized = true;
                    if (status == LoadPixelsStatus.Ok && built != null)
                    {
                        T existing;
                        if (cache.TryGetValue(relPath, out existing))
                        {
                            RetiredEntries.Add(new RetiredEntry
                            {
                                Entry = built,
                                RetireAtSeconds = nowSec + 0.5f,
                                RetireAtFrame = MainThreadFrameTicks + 8
                            });
                            TouchLru(lruOrder, relPath);
                            return existing;
                        }
                        missingSet.Remove(relPath);
                        EvictIfNeeded(cache, lruOrder, LruLimitForCell(built.Cell, maxCached), nowSec);
                        cache[relPath] = built;
                        lruOrder.Insert(0, relPath);
                        for (int mi = 0; mi < built.AllMaterials.Count; mi++)
                        {
                            Material bm = built.AllMaterials[mi];
                            if (!object.ReferenceEquals(bm, null))
                            {
                                ActiveAnimMaterials.Add(bm);
                            }
                        }
                        return built;
                    }
                    if (status == LoadPixelsStatus.DeferToMainThread)
                    {
                        if (pendingSet.Add(relPath))
                        {
                            pendingQueue.Add(relPath);
                        }
                        return null;
                    }
                    missingSet.Add(relPath);
                    return null;
                }
            }
            catch (Exception ex)
            {
                if (built != null)
                {
                    try { DestroyEntry(built); } catch { }
                }
                if (UnityData.IsInMainThread)
                {
                    Log.Warning("[RimPoke] Anim atlas load exception: " + relPath + " (" + ex.GetType().Name + ": " + ex.Message + ")");
                }
                return null;
            }
            finally
            {
                if (!finalized)
                {
                    lock (CacheLock)
                    {
                        loadingSet.Remove(relPath);
                    }
                }
            }
        }

        private static SheetEntry GetOrLoadEntry(string relPath)
        {
            return GetOrLoadEntryCore(
                "AnimSheets",
                relPath,
                Cache,
                LruOrder,
                MissingSheets,
                LoadingSheets,
                PendingMainSet,
                PendingMainQueue,
                MaxCachedSheets,
                BuildEntryFromPixels);
        }

        private static ExtSheetEntry GetOrLoadExtEntry(string relPath)
        {
            return GetOrLoadEntryCore(
                "AnimSheetsExt",
                relPath,
                ExtCache,
                ExtLruOrder,
                ExtMissingSheets,
                ExtLoadingSheets,
                PendingExtSet,
                PendingExtQueue,
                MaxCachedExtSheets,
                BuildExtEntryFromPixels);
        }

        private static void FlushRetiredOnMainThread(bool forceAll)
        {
            if (!UnityData.IsInMainThread)
            {
                return;
            }
            List<AtlasEntryBase> toDestroy = null;
            float now = AnimNowSeconds();
            int unityFrame = Time.frameCount;
            lock (CacheLock)
            {
                if (unityFrame != LastObservedFrameCount)
                {
                    LastObservedFrameCount = unityFrame;
                    MainThreadFrameTicks++;
                }
                int curTick = MainThreadFrameTicks;
                for (int i = RetiredEntries.Count - 1; i >= 0; i--)
                {
                    RetiredEntry re = RetiredEntries[i];
                    if (forceAll || re == null || (now >= re.RetireAtSeconds && curTick >= re.RetireAtFrame))
                    {
                        if (re != null && re.Entry != null)
                        {
                            if (toDestroy == null) toDestroy = new List<AtlasEntryBase>();
                            toDestroy.Add(re.Entry);
                        }
                        RetiredEntries.RemoveAt(i);
                    }
                }
            }
            if (toDestroy != null)
            {
                for (int i = 0; i < toDestroy.Count; i++)
                {
                    DestroyEntry(toDestroy[i]);
                }
            }
        }

        public static void FlushPendingOnMainThread(int maxLoadsPerCall)
        {
            if (!UnityData.IsInMainThread)
            {
                return;
            }
            FlushRetiredOnMainThread(false);
            if (maxLoadsPerCall <= 0)
            {
                return;
            }
            int loaded = 0;
            while (loaded < maxLoadsPerCall)
            {
                string nextMain = null;
                string nextExt = null;
                lock (CacheLock)
                {
                    if (PendingMainQueue.Count > 0)
                    {
                        nextMain = PendingMainQueue[0];
                        PendingMainQueue.RemoveAt(0);
                        PendingMainSet.Remove(nextMain);
                    }
                    else if (PendingExtQueue.Count > 0)
                    {
                        nextExt = PendingExtQueue[0];
                        PendingExtQueue.RemoveAt(0);
                        PendingExtSet.Remove(nextExt);
                    }
                }
                if (nextMain != null)
                {
                    GetOrLoadEntry(nextMain);
                    loaded++;
                }
                else if (nextExt != null)
                {
                    GetOrLoadExtEntry(nextExt);
                    loaded++;
                }
                else
                {
                    break;
                }
            }
        }

        // 高清 256px 帧占用的显存是 128px 帧的 4 倍，按像素预算折算缓存条数，避免 1024x2048 图集把显存打爆。
        private static int LruLimitForCell(int cellSize, int maxCount)
        {
            if (cellSize <= DefaultCellSize)
            {
                return maxCount;
            }
            long perSheet = 32L * cellSize * cellSize;
            int byBudget = (int)(PixelBudgetPerSheetClass / perSheet);
            return Math.Max(8, Math.Min(maxCount, byBudget));
        }

        private static SheetEntry BuildEntryFromPixels(string relPath, Color32[] atlasPixels, int cellSize)
        {
            SheetEntry entry = new SheetEntry();
            entry.Key = relPath;
            entry.Cell = cellSize;

            bool usePoint = RimPokeMod.Settings.usePixelPointFilter;
            FilterMode filterMode = usePoint ? FilterMode.Point : FilterMode.Bilinear;
            int aniso = usePoint ? 0 : 2;
            Shader shader = ShaderDatabase.Cutout;
            Color32[] scratch = new Color32[cellSize * cellSize];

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

        private static ExtSheetEntry BuildExtEntryFromPixels(string relPath, Color32[] atlasPixels, int cellSize)
        {
            ExtSheetEntry entry = new ExtSheetEntry();
            entry.Key = relPath;
            entry.Cell = cellSize;

            bool usePoint = RimPokeMod.Settings.usePixelPointFilter;
            FilterMode filterMode = usePoint ? FilterMode.Point : FilterMode.Bilinear;
            int aniso = usePoint ? 0 : 2;
            Shader shader = ShaderDatabase.Cutout;
            Color32[] scratch = new Color32[cellSize * cellSize];

            // Row 0: Shoot South (4), Row 1: Shoot North (4), Row 2: Shoot East (4)
            for (int c = 0; c < 4; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 0, false, filterMode, aniso, shader, out entry.ShootSouth[c], out entry.ShootSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 1, false, filterMode, aniso, shader, out entry.ShootNorth[c], out entry.ShootNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 2, false, filterMode, aniso, shader, out entry.ShootEast[c], out entry.ShootEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 2, true, filterMode, aniso, shader, out entry.ShootWest[c], out entry.ShootWestMat[c]);
            }

            // Row 3: Charge South (4), Row 4: Charge North (4), Row 5: Charge East (4)
            for (int c = 0; c < 4; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 3, false, filterMode, aniso, shader, out entry.ChargeSouth[c], out entry.ChargeSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 4, false, filterMode, aniso, shader, out entry.ChargeNorth[c], out entry.ChargeNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 5, false, filterMode, aniso, shader, out entry.ChargeEast[c], out entry.ChargeEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 5, true, filterMode, aniso, shader, out entry.ChargeWest[c], out entry.ChargeWestMat[c]);
            }

            // Row 6: Hurt South (Col 0-1) + Hurt East (Col 2-3)
            // Row 7: Hurt North (Col 0-1) + Hop South (Col 2-3)
            for (int c = 0; c < 2; c++)
            {
                SliceFrame(entry, atlasPixels, scratch, c, 6, false, filterMode, aniso, shader, out entry.HurtSouth[c], out entry.HurtSouthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 6, false, filterMode, aniso, shader, out entry.HurtEast[c], out entry.HurtEastMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 6, true, filterMode, aniso, shader, out entry.HurtWest[c], out entry.HurtWestMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c, 7, false, filterMode, aniso, shader, out entry.HurtNorth[c], out entry.HurtNorthMat[c]);
                SliceFrame(entry, atlasPixels, scratch, c + 2, 7, false, filterMode, aniso, shader, out entry.HopFrames[c], out entry.HopMat[c]);
            }

            return entry;
        }

        private static void SliceFrame(
            AtlasEntryBase entry,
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
            int cell = entry.Cell;
            int sheetWidth = cell * 4;
            int srcStartX = col * cell;
            // Unity GetPixels32 原点在左下角，而 PNG 顶部第 0 行位于 Unity 最高 Y 块 (7 - row) * cell
            int srcStartY = (7 - pngRowFromTop) * cell;

            for (int y = 0; y < cell; y++)
            {
                int srcRowBase = (srcStartY + y) * sheetWidth + srcStartX;
                int dstRowBase = y * cell;
                if (flipHorizontal)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        dstBuf[dstRowBase + (cell - 1 - x)] = atlasPixels[srcRowBase + x];
                    }
                }
                else
                {
                    for (int x = 0; x < cell; x++)
                    {
                        dstBuf[dstRowBase + x] = atlasPixels[srcRowBase + x];
                    }
                }
            }

            tex = new Texture2D(cell, cell, TextureFormat.RGBA32, false);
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

        private static void TouchLru(List<string> lru, string key)
        {
            int idx = lru.IndexOf(key);
            if (idx > 0)
            {
                lru.RemoveAt(idx);
                lru.Insert(0, key);
            }
            else if (idx < 0)
            {
                lru.Insert(0, key);
            }
        }

        private static void EvictIfNeeded<T>(Dictionary<string, T> dict, List<string> lru, int maxCount, float nowSeconds) where T : AtlasEntryBase
        {
            while (dict.Count >= maxCount && lru.Count > 0)
            {
                int last = lru.Count - 1;
                string victim = lru[last];
                lru.RemoveAt(last);
                T victimEntry;
                if (dict.TryGetValue(victim, out victimEntry))
                {
                    dict.Remove(victim);
                    if (victimEntry != null)
                    {
                        RetiredEntries.Add(new RetiredEntry
                        {
                            Entry = victimEntry,
                            RetireAtSeconds = nowSeconds + 3.0f,
                            RetireAtFrame = MainThreadFrameTicks + 30
                        });
                    }
                }
            }
        }
    }
}
