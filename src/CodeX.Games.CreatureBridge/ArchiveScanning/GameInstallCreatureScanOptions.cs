using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    public sealed class GameInstallCreatureScanOptions
    {
        public string CreatureId { get; set; }
        public int MinimumConfidence { get; set; } = 45;
        public int MaxCandidates { get; set; } = 2000;
        public bool LoadSeedPieceDependencies { get; set; } = true;
        public List<string> AdditionalTokens { get; } = new();
    }
}
