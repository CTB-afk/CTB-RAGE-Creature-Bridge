using CodeX.Core.Engine;
using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Scanning
{
    /// <summary>
    /// Adapter point for game-specific typed metadata/resource readers.
    /// Implementations should return only references actually observed in the source asset.
    /// </summary>
    public interface ICreatureReferenceResolver
    {
        IEnumerable<CreatureReference> Resolve(GameArchiveFileInfo source);
    }
}
