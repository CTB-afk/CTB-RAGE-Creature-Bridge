using CodeX.Core.Engine;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Scanning
{
    public class CreatureScanRequest
    {
        public string SourceGame { get; set; }
        public string CreatureId { get; set; }
        public GameArchiveFileInfo SeedFile { get; set; }
        public PiecePack SeedPiecePack { get; set; }
        public int MinimumConfidence { get; set; } = 45;
        public int MaxCandidates { get; set; } = 500;
        public List<string> AdditionalTokens { get; } = new();
    }
}
