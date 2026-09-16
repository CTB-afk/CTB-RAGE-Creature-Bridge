using CodeX.Core.Engine;

namespace CodeX.Games.CreatureBridge.IR
{
    public class CreatureDependency
    {
        public GameArchiveFileInfo File { get; set; }
        public CreatureAssetKind Kind { get; set; }
        public int Confidence { get; set; }
        public string Evidence { get; set; }
        public bool IsDirectDependency { get; set; }

        public override string ToString()
        {
            var path = File?.Path ?? "(null)";
            return $"[{Confidence,3}] {Kind,-20} {path} ({Evidence})";
        }
    }
}
