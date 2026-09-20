using CodeX.Core.Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.IR
{
    /// <summary>
    /// Game-neutral manifest for all assets discovered for one creature.
    /// This is intentionally independent from RSC7/RSC8 so later conversion
    /// stages can consume the same representation in either direction.
    /// </summary>
    public class CreatureBundle
    {
        public string SourceGame { get; set; }
        public string CreatureId { get; set; }
        public GameArchiveFileInfo SeedFile { get; set; }
        public PiecePack SeedPiecePack { get; set; }
        public List<CreatureDependency> Dependencies { get; } = new();
        public CreatureReferenceGraph ReferenceGraph { get; set; }
        public List<string> Warnings { get; } = new();

        public IEnumerable<CreatureDependency> GetAssets(CreatureAssetKind kind)
        {
            return Dependencies.Where(x => x.Kind == kind);
        }

        public void AddOrUpgrade(CreatureDependency dependency)
        {
            if (dependency?.File == null) return;
            var path = dependency.File.PathLower ?? dependency.File.Path?.ToLowerInvariant();
            if (string.IsNullOrEmpty(path)) return;

            var existing = Dependencies.FirstOrDefault(x =>
                string.Equals(x.File?.PathLower, path, StringComparison.OrdinalIgnoreCase));

            if (existing == null)
            {
                Dependencies.Add(dependency);
                return;
            }

            if (dependency.Confidence > existing.Confidence)
            {
                existing.Confidence = dependency.Confidence;
                existing.Evidence = dependency.Evidence;
                existing.Kind = dependency.Kind;
            }
            existing.IsDirectDependency |= dependency.IsDirectDependency;
        }
    }
}
