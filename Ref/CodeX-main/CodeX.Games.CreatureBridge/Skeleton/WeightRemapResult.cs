using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    public class WeightRemapResult
    {
        public List<SkinVertexIR> Vertices { get; } = new();
        public List<string> Errors { get; } = new();
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int UnresolvedInfluences { get; set; }
        public float UnresolvedWeight { get; set; }
    }
}
