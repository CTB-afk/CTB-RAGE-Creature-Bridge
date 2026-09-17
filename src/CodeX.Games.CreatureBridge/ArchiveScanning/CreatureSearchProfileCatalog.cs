using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    public sealed class CreatureSearchProfile
    {
        public string Id { get; init; }
        public string SuggestedGtaHost { get; init; }
        public string[] CommonTokens { get; init; } = Array.Empty<string>();
        public string[] Rdr2Tokens { get; init; } = Array.Empty<string>();
        public string[] Gta5Tokens { get; init; } = Array.Empty<string>();
        public string[] Rdr2PreferredSeedNames { get; init; } = Array.Empty<string>();
        public string[] Gta5PreferredSeedNames { get; init; } = Array.Empty<string>();
        public string[] InteractionTokens { get; init; } = Array.Empty<string>();
        public string[] SeedRejectTokens { get; init; } = Array.Empty<string>();

        public IEnumerable<string> GetSeedTokens(string sourceGame)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var gameTokens = sourceGame.Equals("RDR2", StringComparison.OrdinalIgnoreCase) ? Rdr2Tokens : Gta5Tokens;
            foreach (var token in CommonTokens.Concat(gameTokens))
                if (!string.IsNullOrWhiteSpace(token) && seen.Add(token)) yield return token;
        }

        public IEnumerable<string> GetPreferredSeedNames(string sourceGame)
        {
            return sourceGame.Equals("RDR2", StringComparison.OrdinalIgnoreCase)
                ? Rdr2PreferredSeedNames
                : Gta5PreferredSeedNames;
        }

        public IEnumerable<string> GetTokens(string sourceGame)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var token in GetSeedTokens(sourceGame).Concat(InteractionTokens))
                if (!string.IsNullOrWhiteSpace(token) && seen.Add(token)) yield return token;
        }
    }

    public static class CreatureSearchProfileCatalog
    {
        private static readonly Dictionary<string, CreatureSearchProfile> Profiles = new(StringComparer.OrdinalIgnoreCase)
        {
            ["deer"] = new CreatureSearchProfile
            {
                Id = "deer",
                SuggestedGtaHost = "a_c_deer",
                CommonTokens = new[] { "deer", "buck", "doe" },
                Rdr2Tokens = new[]
                {
                    "a_c_deer_01", "a_c_buck_01", "a_c_deer", "a_c_buck",
                    "a_c_whitetail", "whitetail", "deer_01", "buck_01"
                },
                Gta5Tokens = new[] { "a_c_deer_02", "a_c_deer" },
                Rdr2PreferredSeedNames = new[] { "a_c_deer_01", "a_c_buck_01" },
                Gta5PreferredSeedNames = new[] { "a_c_deer_02", "a_c_deer" },
                InteractionTokens = new[]
                {
                    "mech_skin", "skin@deer", "deer_skin", "carcass", "carcassgore",
                    "pelt", "field_dress", "pickup_body", "pickup", "carry", "carried",
                    "horse_satchel", "stow", "remove"
                },
                SeedRejectTokens = new[]
                {
                    "carcass", "dead", "pelt", "skin", "gore", "meat", "pickup", "carry",
                    "stow", "satchel", "field_dress", "butcher", "meta_base"
                }
            },
            ["wolf"] = new CreatureSearchProfile
            {
                Id = "wolf",
                SuggestedGtaHost = "a_c_coyote",
                CommonTokens = new[] { "wolf" },
                Rdr2Tokens = new[] { "a_c_wolf", "wolf_medium", "wolf_small" },
                Gta5Tokens = new[] { "a_c_coyote" },
                Rdr2PreferredSeedNames = new[] { "a_c_wolf" },
                Gta5PreferredSeedNames = new[] { "a_c_coyote" },
                InteractionTokens = new[] { "skin@wolf", "carcass", "pelt", "pickup", "carry", "horse_satchel" },
                SeedRejectTokens = new[] { "carcass", "dead", "pelt", "skin", "gore", "pickup", "carry", "satchel", "meta_base" }
            },
            ["cougar"] = new CreatureSearchProfile
            {
                Id = "cougar",
                SuggestedGtaHost = "a_c_mtlion",
                CommonTokens = new[] { "cougar", "mountainlion", "mountain_lion" },
                Rdr2Tokens = new[] { "a_c_cougar" },
                Gta5Tokens = new[] { "a_c_mtlion" },
                Rdr2PreferredSeedNames = new[] { "a_c_cougar" },
                Gta5PreferredSeedNames = new[] { "a_c_mtlion" },
                InteractionTokens = new[] { "skin@cougar", "carcass", "pelt", "pickup", "carry" },
                SeedRejectTokens = new[] { "carcass", "dead", "pelt", "skin", "gore", "pickup", "carry", "meta_base" }
            },
            ["dog"] = new CreatureSearchProfile
            {
                Id = "dog",
                SuggestedGtaHost = "a_c_shepherd",
                CommonTokens = new[] { "dog", "canine" },
                Rdr2Tokens = new[] { "a_c_dog" },
                Gta5Tokens = new[] { "a_c_shepherd", "a_c_rottweiler", "a_c_retriever" },
                Gta5PreferredSeedNames = new[] { "a_c_shepherd", "a_c_rottweiler", "a_c_retriever" },
                SeedRejectTokens = new[] { "carcass", "dead", "skin", "gore", "meta_base" }
            },
            ["horse"] = new CreatureSearchProfile
            {
                Id = "horse",
                SuggestedGtaHost = null,
                CommonTokens = new[] { "horse", "equine" },
                Rdr2Tokens = new[] { "a_c_horse", "horse_" },
                InteractionTokens = new[]
                {
                    "mount", "dismount", "saddle", "satchel", "horse_satchel", "stow", "remove",
                    "trot", "canter", "gallop", "rear", "buck", "jump"
                },
                SeedRejectTokens = new[] { "carcass", "dead", "skin", "gore", "meta_base" }
            }
        };

        public static CreatureSearchProfile Resolve(string creatureId)
        {
            if (string.IsNullOrWhiteSpace(creatureId)) return null;
            var normalized = creatureId.Trim().ToLowerInvariant();
            if (Profiles.TryGetValue(normalized, out var direct)) return direct;
            foreach (var profile in Profiles.Values)
            {
                if (profile.CommonTokens.Any(x => normalized.Contains(x, StringComparison.OrdinalIgnoreCase)) ||
                    profile.Rdr2Tokens.Any(x => normalized.Contains(x, StringComparison.OrdinalIgnoreCase)) ||
                    profile.Gta5Tokens.Any(x => normalized.Contains(x, StringComparison.OrdinalIgnoreCase))) return profile;
            }
            return null;
        }
    }
}
