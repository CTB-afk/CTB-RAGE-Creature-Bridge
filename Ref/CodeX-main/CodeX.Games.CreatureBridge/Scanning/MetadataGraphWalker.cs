using CodeX.Core.Engine;
using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Scanning
{
    /// <summary>
    /// Cycle-safe breadth-first graph walker for typed game references.
    /// It deliberately does not guess references from names; game adapters provide
    /// ICreatureReferenceResolver implementations backed by actual RSC/meta structures.
    /// </summary>
    public class MetadataGraphWalker
    {
        public CreatureReferenceGraph Walk(
            GameArchiveFileInfo seed,
            ICreatureReferenceResolver resolver,
            int maxDepth = 8,
            int maxNodes = 4096)
        {
            if (seed == null) throw new ArgumentNullException(nameof(seed));
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            if (maxDepth < 0) throw new ArgumentOutOfRangeException(nameof(maxDepth));
            if (maxNodes < 1) throw new ArgumentOutOfRangeException(nameof(maxNodes));

            var graph = new CreatureReferenceGraph();
            var queue = new Queue<PendingNode>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            graph.AddNode(seed);
            queue.Enqueue(new PendingNode(seed, 0));

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var key = GetKey(current.File);
                if (key == null || !visited.Add(key)) continue;
                if (current.Depth >= maxDepth) continue;

                IEnumerable<CreatureReference> references;
                try
                {
                    references = resolver.Resolve(current.File) ?? Array.Empty<CreatureReference>();
                }
                catch (Exception ex)
                {
                    graph.Warnings.Add($"Reference resolver failed for '{current.File.Path}': {ex.Message}");
                    continue;
                }

                foreach (var reference in references)
                {
                    if (reference?.Target == null) continue;
                    reference.Source ??= current.File;
                    graph.AddEdge(reference);

                    if (graph.Nodes.Count >= maxNodes)
                    {
                        graph.Warnings.Add($"Metadata graph stopped at maxNodes={maxNodes}.");
                        return graph;
                    }

                    var targetKey = GetKey(reference.Target);
                    if (targetKey != null && !visited.Contains(targetKey))
                    {
                        queue.Enqueue(new PendingNode(reference.Target, current.Depth + 1));
                    }
                }
            }

            return graph;
        }

        private static string GetKey(GameArchiveFileInfo file)
        {
            return file?.PathLower ?? file?.Path?.ToLowerInvariant();
        }

        private readonly struct PendingNode
        {
            public PendingNode(GameArchiveFileInfo file, int depth)
            {
                File = file;
                Depth = depth;
            }

            public GameArchiveFileInfo File { get; }
            public int Depth { get; }
        }
    }
}
