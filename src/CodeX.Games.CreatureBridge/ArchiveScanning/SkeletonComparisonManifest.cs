using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    public sealed class SkeletonComparisonManifest
    {
        public string Schema { get; set; } = "ctb-skeleton-comparison-v0.3";
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;
        public string CreatureId { get; set; }
        public string Rdr2SeedPath { get; set; }
        public string Gta5SeedPath { get; set; }
        public int Rdr2BoneCount { get; set; }
        public int Gta5BoneCount { get; set; }
        public int ExactTagMatches { get; set; }
        public int ExactNameMatches { get; set; }
        public int NormalizedNameMatches { get; set; }
        public int TopologyRestPoseMatches { get; set; }
        public float SourceCoverage { get; set; }
        public float TargetCoverage { get; set; }
        public float AverageConfidence { get; set; }
        public List<SkeletonBoneMapEntry> Matches { get; set; } = new();
        public List<SkeletonBoneSummary> UnmatchedSource { get; set; } = new();
        public List<SkeletonBoneSummary> UnmatchedTarget { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public List<string> Rdr2Diagnostics { get; set; } = new();
        public List<string> Gta5Diagnostics { get; set; } = new();

        public static SkeletonComparisonManifest FromReport(
            string creatureId,
            GameInstallCreatureScanResult rdr2,
            GameInstallCreatureScanResult gta5,
            SkeletonCompatibilityReport report)
        {
            if (rdr2 == null) throw new ArgumentNullException(nameof(rdr2));
            if (gta5 == null) throw new ArgumentNullException(nameof(gta5));
            if (report == null) throw new ArgumentNullException(nameof(report));

            return new SkeletonComparisonManifest
            {
                CreatureId = creatureId,
                Rdr2SeedPath = rdr2.SeedFile?.Path,
                Gta5SeedPath = gta5.SeedFile?.Path,
                Rdr2BoneCount = report.Source?.Bones.Count ?? 0,
                Gta5BoneCount = report.Target?.Bones.Count ?? 0,
                ExactTagMatches = report.ExactTagMatches,
                ExactNameMatches = report.ExactNameMatches,
                NormalizedNameMatches = report.NormalizedNameMatches,
                TopologyRestPoseMatches = report.TopologyRestPoseMatches,
                SourceCoverage = report.SourceCoverage,
                TargetCoverage = report.TargetCoverage,
                AverageConfidence = report.AverageConfidence,
                Matches = report.Matches.Select(SkeletonBoneMapEntry.FromMatch).ToList(),
                UnmatchedSource = report.UnmatchedSource.Select(SkeletonBoneSummary.FromBone).ToList(),
                UnmatchedTarget = report.UnmatchedTarget.Select(SkeletonBoneSummary.FromBone).ToList(),
                Warnings = report.Warnings.ToList(),
                Rdr2Diagnostics = rdr2.Diagnostics.ToList(),
                Gta5Diagnostics = gta5.Diagnostics.ToList(),
            };
        }

        public string ToJson(bool indented = true)
        {
            return JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = indented,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            });
        }
    }

    public sealed class SkeletonBoneMapEntry
    {
        public SkeletonBoneSummary Source { get; set; }
        public SkeletonBoneSummary Target { get; set; }
        public string Method { get; set; }
        public int Confidence { get; set; }
        public string Evidence { get; set; }
        public float RestPositionError { get; set; }

        public static SkeletonBoneMapEntry FromMatch(BoneMatch match)
        {
            return new SkeletonBoneMapEntry
            {
                Source = SkeletonBoneSummary.FromBone(match.Source),
                Target = SkeletonBoneSummary.FromBone(match.Target),
                Method = match.Method.ToString(),
                Confidence = match.Confidence,
                Evidence = match.Evidence,
                RestPositionError = match.RestPositionError,
            };
        }
    }

    public sealed class SkeletonBoneSummary
    {
        public int Index { get; set; }
        public int ParentIndex { get; set; }
        public ushort Tag { get; set; }
        public string TagHex { get; set; }
        public string Name { get; set; }
        public int Depth { get; set; }
        public int ChildCount { get; set; }

        public static SkeletonBoneSummary FromBone(BoneIR bone)
        {
            if (bone == null) return null;
            return new SkeletonBoneSummary
            {
                Index = bone.Index,
                ParentIndex = bone.ParentIndex,
                Tag = bone.Tag,
                TagHex = $"0x{bone.Tag:X4}",
                Name = bone.Name,
                Depth = bone.Depth,
                ChildCount = bone.ChildCount,
            };
        }
    }
}
