using CodeX.Core.Engine;
using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    public sealed class GameInstallCreatureScanResult
    {
        public string Game { get; set; }
        public string GameFolder { get; set; }
        public int RootArchiveCount { get; set; }
        public int ArchiveCount { get; set; }
        public int IndexedEntryCount { get; set; }
        public GameArchiveFileInfo SeedFile { get; set; }
        public CreatureBundle Bundle { get; set; }
        public SkeletonIR Skeleton { get; set; }
        public List<string> Diagnostics { get; } = new();
    }
}
