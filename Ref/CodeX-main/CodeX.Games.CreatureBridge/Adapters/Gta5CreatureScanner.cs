using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Scanning;
using CodeX.Games.GTA5.RPF7;
using System;

namespace CodeX.Games.CreatureBridge.Adapters
{
    /// <summary>
    /// GTA V host-creature scanner used later by the automatic host matcher.
    /// </summary>
    public class Gta5CreatureScanner
    {
        private readonly CreatureDependencyScanner Scanner = new();

        public CreatureBundle Scan(Rpf7FileManager fileManager, CreatureScanRequest request)
        {
            if (fileManager == null) throw new ArgumentNullException(nameof(fileManager));
            request ??= new CreatureScanRequest();
            request.SourceGame = "GTA5";
            return Scanner.Scan(fileManager, request);
        }
    }
}
