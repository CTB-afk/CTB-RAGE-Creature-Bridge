using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.CreatureBridge.Adapters;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2;
using CodeX.Games.RDR2.Prefabs;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Resolves the real RDR2 MetaPed assembly:
    /// PED_METADATA_FILE -> logical ped -> FragName -> MetaPed YMT -> outfit explicitAssets
    /// -> AssetOwnerMap -> YDD/YTD/YLD -> assembled visible Piece.
    /// </summary>
    public sealed class Rdr2MetaPedAssemblyResolver
    {
        public Rdr2MetaPedAssemblyResult ResolveFromGameFolder(
            string gameFolder,
            string seedPath,
            string creatureId,
            Action<string> log = null)
        {
            var game = new RDR2Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder))
                throw new DirectoryNotFoundException($"RDR2 installation was not valid: {game.GameFolder}");

            var manager = (Rpf8FileManager)game.CreateFileManager();
            if (!manager.Init())
                throw new InvalidOperationException("CodeX could not initialise RDR2 archive support for MetaPed assembly.");

            var rootArchives = Directory
                .EnumerateFiles(manager.Folder, "*.rpf", SearchOption.AllDirectories)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            log?.Invoke($"[METAPED] Re-indexing {rootArchives.Length:N0} RDR2 archives for metadata relationship graph...");
            manager.Clear();
            manager.InitArchives(rootArchives);
            BuildEntryIndex(manager);

            var seed = manager.EntryDict.Values
                .OfType<GameArchiveFileInfo>()
                .FirstOrDefault(x => string.Equals(
                    NormalizeArchivePath(x.Path),
                    NormalizeArchivePath(seedPath),
                    StringComparison.OrdinalIgnoreCase));

            if (seed == null)
            {
                var seedName = Path.GetFileName(seedPath);
                seed = manager.EntryDict.Values
                    .OfType<GameArchiveFileInfo>()
                    .FirstOrDefault(x => string.Equals(x.Name, seedName, StringComparison.OrdinalIgnoreCase));
            }

            if (seed == null)
                throw new InvalidOperationException($"Could not re-locate seed '{seedPath}' in the RDR2 archive index.");

            return Resolve(manager, seed, creatureId, log);
        }

        public Rdr2MetaPedAssemblyResult Resolve(
            Rpf8FileManager manager,
            GameArchiveFileInfo seedFile,
            string creatureId,
            Action<string> log = null)
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            if (seedFile == null) throw new ArgumentNullException(nameof(seedFile));

            EnsureDataFileManager(manager, log);

            var peds = new RDR2Peds();
            peds.Init(manager);

            var seedStem = Path.GetFileNameWithoutExtension(seedFile.Name ?? seedFile.Path ?? string.Empty)
                ?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(seedStem))
                throw new InvalidOperationException("RDR2 seed file has no usable stem for MetaPed lookup.");

            var candidates = peds.InitDatas.Values
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name) && !string.IsNullOrWhiteSpace(x.FragName))
                .Where(x => string.Equals(
                    Path.GetFileNameWithoutExtension(x.FragName)?.ToLowerInvariant(),
                    seedStem,
                    StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => ContainsCreatureToken(x.Name, creatureId))
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (candidates.Length == 0)
                throw new InvalidOperationException(
                    $"PED_METADATA_FILE contains no CPedModelInfo entry whose FragName resolves to '{seedStem}'.");

            var init = candidates[0];
            var pedName = init.Name.ToLowerInvariant();
            var prefab = peds.GetPrefab(pedName);
            if (prefab == null)
                throw new InvalidOperationException($"CodeX could not create an RDR2PedPrefab for '{init.Name}'.");

            var ped = prefab.CreateInstance() as RDR2Ped;
            if (ped == null)
                throw new InvalidOperationException($"CodeX could not instantiate MetaPed '{init.Name}'.");
            if (ped.Piece == null)
                throw new InvalidOperationException($"MetaPed '{init.Name}' did not assemble a Piece.");

            var result = new Rdr2MetaPedAssemblyResult
            {
                PedName = init.Name,
                FragName = init.FragName,
                ClipDictionaryName = init.ClipDictionaryName,
                ExpressionSetName = init.ExpressionSetName,
                MetaPedType = prefab.MetaPed?.type.ToString(),
                OutfitCount = prefab.MetaPed?.outfits?.Length ?? 0,
                Piece = ped.Piece,
            };

            if (ped.Piece.Skeleton is Rsc8Skeleton compositeSkeleton)
            {
                result.CompositeSkeleton = Rdr2SkeletonAdapter.ToIR(
                    compositeSkeleton,
                    $"{init.Name} assembled MetaPed skeleton");
            }

            CollectAssetGraph(manager, prefab.MetaPed, result);
            CountPiece(result);

            log?.Invoke(
                $"[METAPED] Logical ped: {result.PedName} | FragName={result.FragName} | " +
                $"type={result.MetaPedType ?? "unknown"} | outfits={result.OutfitCount:N0}");
            log?.Invoke(
                $"[METAPED] Assembled visible Piece: lods={result.LodsPresent:N0}, models={result.Models:N0}, " +
                $"meshes={result.Meshes:N0}, vertices={result.Vertices:N0}, bones={result.CompositeSkeleton?.Bones.Count ?? 0:N0}");
            log?.Invoke(
                $"[METAPED] Asset graph: explicit drawables={result.ExplicitDrawableAssets:N0}, " +
                $"resolved YDD owners={result.ResolvedYddOwners:N0}, textures={result.TextureReferences:N0}, cloth={result.ClothReferences:N0}");

            foreach (var asset in result.Assets.Take(40))
            {
                log?.Invoke(
                    $"[METAPED] outfit={asset.OutfitIndex} drawable={asset.Drawable ?? "(null)"} " +
                    $"ownerYDD={asset.DrawableOwnerPath ?? "(unresolved)"} " +
                    $"albedoYTD={asset.AlbedoOwnerPath ?? "-"} normalYTD={asset.NormalOwnerPath ?? "-"} " +
                    $"materialYTD={asset.MaterialOwnerPath ?? "-"} paletteYTD={asset.PaletteOwnerPath ?? "-"} " +
                    $"clothYLD={asset.ClothPath ?? "-"}");
            }

            return result;
        }

        private static void EnsureDataFileManager(Rpf8FileManager manager, Action<string> log)
        {
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles != null && dfm.StreamEntries != null && dfm.AssetOwnerMap != null)
                return;

            log?.Invoke("[METAPED] Initialising RDR2 DataFileMgr (YMT/YTYP/stream/asset-owner indexes)...");
            dfm = new Rpf8DataFileMgr(manager);
            manager.DataFileMgr = dfm;
            dfm.Init();

            if (dfm.EnabledDataFiles == null || dfm.StreamEntries == null)
                throw new InvalidOperationException("RDR2 DataFileMgr did not initialise metadata/stream indexes.");
        }

        private static void BuildEntryIndex(FileManager manager)
        {
            manager.EntryDict.Clear();
            if (manager.AllArchives == null) return;
            foreach (var archive in manager.AllArchives)
            {
                if (archive?.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is not GameArchiveFileInfo file) continue;
                    if (string.IsNullOrWhiteSpace(file.PathLower)) continue;
                    manager.EntryDict[file.PathLower] = file;
                }
            }
        }

        private static string NormalizeFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;
            return Path.GetFullPath(path.Trim().Trim('"')).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static string NormalizeArchivePath(string path)
        {
            return (path ?? string.Empty).Replace('/', '\\').TrimStart('\\').ToLowerInvariant();
        }

        private static bool ContainsCreatureToken(string value, string creatureId)
        {
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(creatureId)) return false;
            return value.IndexOf(creatureId, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void CountPiece(Rdr2MetaPedAssemblyResult result)
        {
            var piece = result.Piece;
            if (piece?.Lods == null) return;

            foreach (var lod in piece.Lods)
            {
                if (lod == null) continue;
                result.LodsPresent++;
                var models = lod.Models;
                if (models == null) continue;
                foreach (var model in models)
                {
                    if (model == null) continue;
                    result.Models++;
                    if (model.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        result.Meshes++;
                        result.Vertices += mesh.VertexCount;
                    }
                }
            }
        }

        private static void CollectAssetGraph(
            Rpf8FileManager manager,
            MetaPed metaPed,
            Rdr2MetaPedAssemblyResult result)
        {
            var outfits = metaPed?.outfits;
            if (outfits == null) return;

            for (var outfitIndex = 0; outfitIndex < outfits.Length; outfitIndex++)
            {
                var outfit = outfits[outfitIndex];
                if (outfit == null) continue;
                AddExplicitAssets(manager, outfit.explicitAssets, outfitIndex, result);

                if (outfit.subOutfits == null) continue;
                foreach (var subOutfit in outfit.subOutfits)
                    AddExplicitAssets(manager, subOutfit?.explicitAssets, outfitIndex, result);
            }
        }

        private static void AddExplicitAssets(
            Rpf8FileManager manager,
            MetaPedDefExplicitAsset[] assets,
            int outfitIndex,
            Rdr2MetaPedAssemblyResult result)
        {
            if (assets == null) return;
            foreach (var asset in assets)
            {
                if (asset == null) continue;
                var item = new Rdr2MetaPedAssetRef
                {
                    OutfitIndex = outfitIndex,
                    Drawable = asset.drawable,
                    Albedo = asset.albedo,
                    Normal = asset.normal,
                    Material = asset.material,
                    Palette = asset.palette,
                };

                result.ExplicitDrawableAssets++;
                item.DrawableOwnerPath = ResolveOwnerPath(manager, asset.drawable, Rpf8FileExt.ydd);
                if (!string.IsNullOrWhiteSpace(item.DrawableOwnerPath)) result.ResolvedYddOwners++;

                item.AlbedoOwnerPath = ResolveOwnerPath(manager, asset.albedo, Rpf8FileExt.ytd);
                item.NormalOwnerPath = ResolveOwnerPath(manager, asset.normal, Rpf8FileExt.ytd);
                item.MaterialOwnerPath = ResolveOwnerPath(manager, asset.material, Rpf8FileExt.ytd);
                item.PaletteOwnerPath = ResolveOwnerPath(manager, asset.palette, Rpf8FileExt.ytd);
                result.TextureReferences += CountNonEmpty(asset.albedo, asset.normal, asset.material, asset.palette);

                item.ClothPath = ResolveDirectPath(manager, asset.drawable, Rpf8FileExt.yld);
                if (!string.IsNullOrWhiteSpace(item.ClothPath)) result.ClothReferences++;

                result.Assets.Add(item);
            }
        }

        private static int CountNonEmpty(params string[] values)
        {
            var count = 0;
            foreach (var value in values)
                if (!string.IsNullOrWhiteSpace(value)) count++;
            return count;
        }

        private static string ResolveOwnerPath(Rpf8FileManager manager, string assetName, Rpf8FileExt extension)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return null;
            var dfm = manager.DataFileMgr;
            if (dfm == null) return null;

            var hash = new JenkHash(assetName);
            if (!dfm.AssetOwnerMap.TryGetValue(hash, out var ownerEntry))
                return ResolveDirectPath(manager, assetName, extension);

            var owner = ownerEntry.owner;
            if (owner.Hash == 0) owner = hash;
            var entry = dfm.TryGetStreamEntry(owner, extension);
            return entry?.Path;
        }

        private static string ResolveDirectPath(Rpf8FileManager manager, string assetName, Rpf8FileExt extension)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return null;
            var entry = manager.DataFileMgr?.TryGetStreamEntry(new JenkHash(assetName), extension);
            return entry?.Path;
        }
    }

    public sealed class Rdr2MetaPedAssemblyResult
    {
        public string PedName { get; set; }
        public string FragName { get; set; }
        public string ClipDictionaryName { get; set; }
        public string ExpressionSetName { get; set; }
        public string MetaPedType { get; set; }
        public int OutfitCount { get; set; }
        public int LodsPresent { get; set; }
        public int Models { get; set; }
        public int Meshes { get; set; }
        public long Vertices { get; set; }
        public int ExplicitDrawableAssets { get; set; }
        public int ResolvedYddOwners { get; set; }
        public int TextureReferences { get; set; }
        public int ClothReferences { get; set; }
        public Piece Piece { get; set; }
        public SkeletonIR CompositeSkeleton { get; set; }
        public List<Rdr2MetaPedAssetRef> Assets { get; } = new();
    }

    public sealed class Rdr2MetaPedAssetRef
    {
        public int OutfitIndex { get; set; }
        public string Drawable { get; set; }
        public string Albedo { get; set; }
        public string Normal { get; set; }
        public string Material { get; set; }
        public string Palette { get; set; }
        public string DrawableOwnerPath { get; set; }
        public string AlbedoOwnerPath { get; set; }
        public string NormalOwnerPath { get; set; }
        public string MaterialOwnerPath { get; set; }
        public string PaletteOwnerPath { get; set; }
        public string ClothPath { get; set; }
    }
}
