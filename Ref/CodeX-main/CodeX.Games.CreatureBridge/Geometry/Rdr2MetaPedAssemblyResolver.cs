using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.CreatureBridge.Adapters;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2;
using CodeX.Games.RDR2.Prefabs;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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

            // IMPORTANT: this is part of CodeX's normal startup path. It populates ArchiveDict/EntryDict
            // and calls InitGameFiles(), which in turn fully initialises Rpf8DataFileMgr. Calling
            // DataFileMgr.Init() directly after InitArchives() skips state that PED_METADATA_FILE relies on.
            log?.Invoke("[METAPED] Running CodeX InitArchivesComplete() / InitGameFiles() startup sequence...");
            manager.InitArchivesComplete();

            var dataFileMgr = manager.DataFileMgr;
            var pedMetadataCount = 0;
            if (dataFileMgr?.EnabledDataFiles != null &&
                dataFileMgr.EnabledDataFiles.TryGetValue("PED_METADATA_FILE", out var pedMetadataFiles) &&
                pedMetadataFiles != null)
            {
                pedMetadataCount = pedMetadataFiles.Count;
            }

            log?.Invoke(
                $"[METAPED] DataFileMgr ready: enabled-types={dataFileMgr?.EnabledDataFiles?.Count ?? 0:N0}, " +
                $"PED_METADATA_FILE entries={pedMetadataCount:N0}, " +
                $"stream-types={dataFileMgr?.StreamEntries?.Length ?? 0:N0}");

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

            var seedStem = NormalizeAssetStem(seedFile.Name ?? seedFile.Path);
            if (string.IsNullOrWhiteSpace(seedStem))
                throw new InvalidOperationException("RDR2 seed file has no usable stem for MetaPed lookup.");

            log?.Invoke($"[METAPED] PED_METADATA_FILE logical peds loaded: {peds.InitDatas.Count:N0}");
            var init = ResolveInitData(peds, seedStem, creatureId, log);
            if (init == null)
                throw new InvalidOperationException(
                    $"PED_METADATA_FILE contains no usable logical ped for fragment '{seedStem}' / creature '{creatureId}'.");

            log?.Invoke(
                $"[METAPED] Selected logical ped metadata: Name={init.Name} | FragName={init.FragName ?? "(null)"} | " +
                $"Pedtype={init.Pedtype ?? "(null)"} | CreatureMetadataName={init.CreatureMetadataName ?? "(null)"}");
            var pedName = init.Name.ToLowerInvariant();
            var prefab = peds.GetPrefab(pedName);
            if (prefab == null)
                throw new InvalidOperationException($"CodeX could not create an RDR2PedPrefab for '{init.Name}'.");

            var ped = prefab.CreateInstance() as RDR2Ped;
            if (ped == null)
                throw new InvalidOperationException(
                    $"CodeX could not instantiate MetaPed '{init.Name}'. Its MetaPed YMT may be missing or unresolved.");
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

            CaptureAnimationMetadata(init, result, log);

            if (ped.Piece.Skeleton is Rsc8Skeleton compositeSkeleton)
            {
                result.CompositeSkeleton = Rdr2SkeletonAdapter.ToIR(
                    compositeSkeleton,
                    $"{init.Name} assembled MetaPed skeleton");

                log?.Invoke(
                    $"[METAPED] Runtime composite skeleton: runtimeBones={compositeSkeleton.Bones?.Length ?? 0:N0}, " +
                    $"serializedBoneData={compositeSkeleton.BoneData.Items?.Length ?? 0:N0}, " +
                    $"IR={result.CompositeSkeleton?.Bones.Count ?? 0:N0}, " +
                    $"composite={(result.CompositeSkeleton?.IsComposite == true ? "YES" : "NO")}");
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

        private static CPedModelInfo__InitData ResolveInitData(
            RDR2Peds peds,
            string seedStem,
            string creatureId,
            Action<string> log)
        {
            var all = peds.InitDatas.Values
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .ToArray();

            var exactFragment = all
                .Where(x => !string.IsNullOrWhiteSpace(x.FragName))
                .Where(x => string.Equals(
                    NormalizeAssetStem(x.FragName),
                    seedStem,
                    StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => ScoreLogicalPed(x, seedStem, creatureId))
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (exactFragment != null)
            {
                log?.Invoke($"[METAPED] Reverse FragName match: {exactFragment.Name} -> {exactFragment.FragName}");
                return exactFragment;
            }

            var ranked = all
                .Select(x => new InitCandidate
                {
                    Init = x,
                    Score = ScoreLogicalPed(x, seedStem, creatureId),
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Init.Name, StringComparer.OrdinalIgnoreCase)
                .Take(30)
                .ToArray();

            log?.Invoke(
                $"[METAPED] No exact FragName reverse edge for '{seedStem}'. " +
                $"Falling back to logical-ped metadata ranking ({ranked.Length:N0} candidate(s)).");

            foreach (var candidate in ranked.Take(20))
            {
                var x = candidate.Init;
                log?.Invoke(
                    $"[METAPED] candidate score={candidate.Score,3} Name={x.Name} | " +
                    $"FragName={x.FragName ?? "(null)"} | Pedtype={x.Pedtype ?? "(null)"} | " +
                    $"CreatureMetadataName={x.CreatureMetadataName ?? "(null)"}");
            }

            var best = ranked.FirstOrDefault();
            if (best == null || best.Score < 40)
                return null;

            log?.Invoke(
                $"[METAPED] Logical-ped fallback selected '{best.Init.Name}' (score {best.Score}) " +
                $"for seed '{seedStem}'.");
            return best.Init;
        }

        private static int ScoreLogicalPed(
            CPedModelInfo__InitData init,
            string seedStem,
            string creatureId)
        {
            var score = 0;
            var name = (init.Name ?? string.Empty).ToLowerInvariant();
            var frag = NormalizeAssetStem(init.FragName);
            var pedType = (init.Pedtype ?? string.Empty).ToLowerInvariant();
            var creatureMeta = (init.CreatureMetadataName ?? string.Empty).ToLowerInvariant();

            var tokens = BuildRelationshipTokens(seedStem, creatureId);
            foreach (var token in tokens)
            {
                if (TokenBoundaryMatch(name, token)) score += 55;
                else if (name.Contains(token, StringComparison.OrdinalIgnoreCase)) score += 25;

                if (TokenBoundaryMatch(frag, token)) score += 35;
                else if (frag.Contains(token, StringComparison.OrdinalIgnoreCase)) score += 15;

                if (creatureMeta.Contains(token, StringComparison.OrdinalIgnoreCase)) score += 12;
            }

            if (name.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase)) score += 12;
            if (pedType.Contains("animal", StringComparison.OrdinalIgnoreCase)) score += 8;

            if (!string.IsNullOrWhiteSpace(frag) &&
                string.Equals(frag, seedStem, StringComparison.OrdinalIgnoreCase))
                score += 100;

            if (name.Contains("dead", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("carcass", StringComparison.OrdinalIgnoreCase))
                score -= 80;

            return score;
        }

        private static string[] BuildRelationshipTokens(string seedStem, string creatureId)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(creatureId))
                set.Add(creatureId.Trim().ToLowerInvariant());

            foreach (var part in (seedStem ?? string.Empty)
                .Split(new[] { '_', '-', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.ToLowerInvariant();
                if (p == "meta" || p == "base" || p == "skel" || p == "a" || p == "c") continue;
                if (int.TryParse(p, out _)) continue;
                if (p.Length < 3) continue;
                set.Add(p);
            }
            return set.ToArray();
        }

        private static bool TokenBoundaryMatch(string value, string token)
        {
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(token)) return false;
            var index = value.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                var leftOk = index == 0 || !char.IsLetterOrDigit(value[index - 1]);
                var end = index + token.Length;
                var rightOk = end >= value.Length || !char.IsLetterOrDigit(value[end]);
                if (leftOk && rightOk) return true;
                index = value.IndexOf(token, index + 1, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        private static string NormalizeAssetStem(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var normalized = value.Trim().Trim('"').Replace('/', '\\');
            var file = Path.GetFileName(normalized);
            var stem = Path.GetFileNameWithoutExtension(file);
            return (stem ?? string.Empty).Trim().ToLowerInvariant();
        }

        private static void EnsureDataFileManager(Rpf8FileManager manager, Action<string> log)
        {
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null || dfm.StreamEntries == null || dfm.AssetOwnerMap == null)
                throw new InvalidOperationException(
                    "RDR2 DataFileMgr is not fully initialised. InitArchivesComplete() must run before MetaPed resolution.");

            dfm.EnabledDataFiles.TryGetValue("PED_METADATA_FILE", out var pedMetadataFiles);
            log?.Invoke(
                $"[METAPED] PED_METADATA_FILE enabled entries before RDR2Peds.Init: {pedMetadataFiles?.Count ?? 0:N0}");

            if (pedMetadataFiles == null || pedMetadataFiles.Count == 0)
            {
                var nearby = dfm.EnabledDataFiles.Keys
                    .Where(x => x.IndexOf("PED", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                x.IndexOf("META", StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .Take(30)
                    .ToArray();

                throw new InvalidOperationException(
                    "CodeX DataFileMgr completed startup but enabled no PED_METADATA_FILE entries. " +
                    $"Nearby enabled data-file types: {(nearby.Length == 0 ? "(none)" : string.Join(", ", nearby))}");
            }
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

        private static void CaptureAnimationMetadata(
            CPedModelInfo__InitData init,
            Rdr2MetaPedAssemblyResult result,
            Action<string> log)
        {
            if (init == null || result == null) return;

            var keywords = new[]
            {
                "clip", "anim", "loco", "motion", "movement", "gesture", "damage"
            };

            var flags = BindingFlags.Instance | BindingFlags.Public;
            foreach (var property in init.GetType().GetProperties(flags))
            {
                if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                if (!keywords.Any(x => property.Name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) continue;

                try
                {
                    var value = property.GetValue(init);
                    var text = FormatAnimationMetadataValue(value, 0);
                    if (!string.IsNullOrWhiteSpace(text))
                        result.AnimationMetadata[property.Name] = text;
                }
                catch
                {
                    // Metadata capture is diagnostic and must never break MetaPed assembly.
                }
            }

            foreach (var field in init.GetType().GetFields(flags))
            {
                if (!keywords.Any(x => field.Name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                if (result.AnimationMetadata.ContainsKey(field.Name)) continue;

                try
                {
                    var value = field.GetValue(init);
                    var text = FormatAnimationMetadataValue(value, 0);
                    if (!string.IsNullOrWhiteSpace(text))
                        result.AnimationMetadata[field.Name] = text;
                }
                catch
                {
                    // Diagnostic only.
                }
            }

            if (result.AnimationMetadata.Count > 0)
            {
                log?.Invoke("[METAPED] Animation metadata references:");
                foreach (var item in result.AnimationMetadata.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                    log?.Invoke($"[METAPED] anim-meta {item.Key}={item.Value}");
            }
        }

        private static string FormatAnimationMetadataValue(object value, int depth)
        {
            if (value == null || depth > 3) return null;
            if (value is string text) return string.IsNullOrWhiteSpace(text) ? null : text;

            var type = value.GetType();
            var itemsProperty = type.GetProperty("Items", BindingFlags.Instance | BindingFlags.Public);
            if (itemsProperty != null && itemsProperty.GetIndexParameters().Length == 0)
            {
                try
                {
                    var items = itemsProperty.GetValue(value);
                    if (items != null && !ReferenceEquals(items, value))
                    {
                        var nested = FormatAnimationMetadataValue(items, depth + 1);
                        if (!string.IsNullOrWhiteSpace(nested)) return nested;
                    }
                }
                catch
                {
                }
            }

            if (value is IEnumerable enumerable)
            {
                var values = new List<string>();
                foreach (var item in enumerable)
                {
                    var nested = FormatAnimationMetadataValue(item, depth + 1);
                    if (!string.IsNullOrWhiteSpace(nested)) values.Add(nested);
                    if (values.Count >= 32) break;
                }
                if (values.Count > 0) return string.Join(",", values.Distinct(StringComparer.OrdinalIgnoreCase));
            }

            var rendered = value.ToString();
            if (string.IsNullOrWhiteSpace(rendered) || rendered == type.FullName || rendered == type.Name)
                return null;
            return rendered;
        }

        private sealed class InitCandidate
        {
            public CPedModelInfo__InitData Init { get; set; }
            public int Score { get; set; }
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
        public Dictionary<string, string> AnimationMetadata { get; } = new(StringComparer.OrdinalIgnoreCase);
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
