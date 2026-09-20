using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    public sealed class GameInstallCreatureManifest
    {
        public string Schema { get; set; } = "ctb-game-install-creature-manifest-v0.3";
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;
        public string Game { get; set; }
        public string GameFolder { get; set; }
        public string CreatureId { get; set; }
        public string SuggestedGtaHost { get; set; }
        public int RootArchiveCount { get; set; }
        public int ArchiveCount { get; set; }
        public int IndexedEntryCount { get; set; }
        public string SeedPath { get; set; }
        public List<GameInstallCreatureManifestAsset> Assets { get; set; } = new();
        public List<string> Diagnostics { get; set; } = new();

        public static GameInstallCreatureManifest FromResult(
            GameInstallCreatureScanResult result,
            string creatureId)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            var profile = CreatureSearchProfileCatalog.Resolve(creatureId);
            var manifest = new GameInstallCreatureManifest
            {
                Game = result.Game,
                GameFolder = result.GameFolder,
                CreatureId = creatureId,
                SuggestedGtaHost = profile?.SuggestedGtaHost,
                RootArchiveCount = result.RootArchiveCount,
                ArchiveCount = result.ArchiveCount,
                IndexedEntryCount = result.IndexedEntryCount,
                SeedPath = result.SeedFile?.Path,
                Diagnostics = result.Diagnostics?.ToList() ?? new List<string>(),
            };

            if (result.Bundle?.Dependencies != null)
            {
                manifest.Assets = result.Bundle.Dependencies
                    .Where(x => x.File != null)
                    .OrderByDescending(x => x.Confidence)
                    .ThenBy(x => x.Kind)
                    .ThenBy(x => x.File.Path, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new GameInstallCreatureManifestAsset
                    {
                        Kind = x.Kind.ToString(),
                        Name = x.File.Name,
                        Path = x.File.Path,
                        Extension = System.IO.Path.GetExtension(x.File.Name)?.ToLowerInvariant(),
                        Confidence = x.Confidence,
                        Evidence = x.Evidence,
                        IsDirectDependency = x.IsDirectDependency,
                    })
                    .ToList();
            }

            return manifest;
        }

        public string ToJson(bool indented = true)
        {
            return JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = indented,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            });
        }
    }

    public sealed class GameInstallCreatureManifestAsset
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public string Extension { get; set; }
        public int Confidence { get; set; }
        public string Evidence { get; set; }
        public bool IsDirectDependency { get; set; }
    }
}
