using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.IR
{
    public class SkinVertexIR
    {
        public int VertexIndex { get; set; }
        public List<SkinInfluenceIR> Influences { get; } = new();
    }

    public class SkinInfluenceIR
    {
        public int BoneIndex { get; set; }
        public float Weight { get; set; }
    }
}
