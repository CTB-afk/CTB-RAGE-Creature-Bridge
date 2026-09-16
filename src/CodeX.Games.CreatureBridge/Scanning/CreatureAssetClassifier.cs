using CodeX.Games.CreatureBridge.IR;
using System;
using System.IO;

namespace CodeX.Games.CreatureBridge.Scanning
{
    public static class CreatureAssetClassifier
    {
        public static CreatureAssetKind FromPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return CreatureAssetKind.Unknown;
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return ext switch
            {
                ".yft" => CreatureAssetKind.Fragment,
                ".ydd" => CreatureAssetKind.DrawableDictionary,
                ".ydr" => CreatureAssetKind.Drawable,
                ".ytd" => CreatureAssetKind.TextureDictionary,
                ".ycd" => CreatureAssetKind.ClipDictionary,
                ".yed" => CreatureAssetKind.ExpressionDictionary,
                ".yld" => CreatureAssetKind.ClothDictionary,
                ".ybn" => CreatureAssetKind.Collision,
                ".ypt" => CreatureAssetKind.Particle,
                ".ymt" => CreatureAssetKind.Metadata,
                ".meta" => CreatureAssetKind.Metadata,
                ".xml" => CreatureAssetKind.Metadata,
                ".ysc" => CreatureAssetKind.Script,
                ".awc" => CreatureAssetKind.Audio,
                _ => GuessByName(path),
            };
        }

        private static CreatureAssetKind GuessByName(string path)
        {
            var p = path.ToLowerInvariant();
            if (p.Contains("skin") || p.Contains("carcass") || p.Contains("pelt") ||
                p.Contains("pickup") || p.Contains("carry") || p.Contains("stow") ||
                p.Contains("butcher") || p.Contains("field_dress"))
            {
                return CreatureAssetKind.Interaction;
            }
            if (p.Contains("audio") || p.Contains("sound")) return CreatureAssetKind.Audio;
            return CreatureAssetKind.Unknown;
        }
    }
}
