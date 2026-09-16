using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Scanning;
using CodeX.Games.RDR2.RPF8;
using System;

namespace CodeX.Games.CreatureBridge.Adapters
{
    /// <summary>
    /// RDR2-specific entry point. Keeps RSC8/RPF8 details out of the generic scanner.
    /// </summary>
    public class Rdr2CreatureScanner
    {
        private readonly CreatureDependencyScanner Scanner = new();

        public CreatureBundle Scan(Rpf8FileManager fileManager, CreatureScanRequest request)
        {
            if (fileManager == null) throw new ArgumentNullException(nameof(fileManager));
            request ??= new CreatureScanRequest();
            request.SourceGame = "RDR2";
            return Scanner.Scan(fileManager, request);
        }
    }
}
