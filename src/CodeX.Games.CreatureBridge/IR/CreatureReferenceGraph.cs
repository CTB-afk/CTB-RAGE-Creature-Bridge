using CodeX.Core.Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.IR
{
    public class CreatureReferenceGraph
    {
        public List<GameArchiveFileInfo> Nodes { get; } = new();
        public List<CreatureReference> Edges { get; } = new();
        public List<string> Warnings { get; } = new();

        private readonly Dictionary<string, GameArchiveFileInfo> NodeByPath =
            new(StringComparer.OrdinalIgnoreCase);

        public bool AddNode(GameArchiveFileInfo file)
        {
            var path = GetKey(file);
            if (path == null || NodeByPath.ContainsKey(path)) return false;
            NodeByPath[path] = file;
            Nodes.Add(file);
            return true;
        }

        public void AddEdge(CreatureReference reference)
        {
            if (reference?.Source == null || reference.Target == null) return;
            AddNode(reference.Source);
            AddNode(reference.Target);

            var sourceKey = GetKey(reference.Source);
            var targetKey = GetKey(reference.Target);
            if (Edges.Any(x =>
                string.Equals(GetKey(x.Source), sourceKey, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(GetKey(x.Target), targetKey, StringComparison.OrdinalIgnoreCase) &&
                x.Kind == reference.Kind))
            {
                return;
            }
            Edges.Add(reference);
        }

        public bool Contains(GameArchiveFileInfo file)
        {
            var key = GetKey(file);
            return key != null && NodeByPath.ContainsKey(key);
        }

        private static string GetKey(GameArchiveFileInfo file)
        {
            return file?.PathLower ?? file?.Path?.ToLowerInvariant();
        }
    }

    public enum CreatureReferenceKind
    {
        Unknown = 0,
        DirectAsset,
        Metadata,
        Animation,
        Texture,
        Skeleton,
        Interaction,
        Audio,
        Vfx,
    }

    public class CreatureReference
    {
        public GameArchiveFileInfo Source { get; set; }
        public GameArchiveFileInfo Target { get; set; }
        public CreatureReferenceKind Kind { get; set; }
        public int Confidence { get; set; } = 100;
        public string Evidence { get; set; }
        public bool IsHardReference { get; set; } = true;
    }
}
