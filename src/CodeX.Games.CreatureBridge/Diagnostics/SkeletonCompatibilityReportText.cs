using CodeX.Games.CreatureBridge.Skeleton;
using System.Text;

namespace CodeX.Games.CreatureBridge.Diagnostics
{
    public static class SkeletonCompatibilityReportText
    {
        public static string Build(SkeletonCompatibilityReport report)
        {
            if (report == null) return "Skeleton compatibility report: null";
            var sb = new StringBuilder();
            sb.AppendLine($"Source: {report.Source?.Name} ({report.Source?.Bones.Count ?? 0} bones)");
            sb.AppendLine($"Target: {report.Target?.Name} ({report.Target?.Bones.Count ?? 0} bones)");
            sb.AppendLine($"Exact tag matches:         {report.ExactTagMatches}");
            sb.AppendLine($"Exact name matches:        {report.ExactNameMatches}");
            sb.AppendLine($"Normalized name matches:   {report.NormalizedNameMatches}");
            sb.AppendLine($"Topology/rest matches:     {report.TopologyRestPoseMatches}");
            sb.AppendLine($"Source coverage:           {report.SourceCoverage:P1}");
            sb.AppendLine($"Target coverage:           {report.TargetCoverage:P1}");
            sb.AppendLine($"Average confidence:        {report.AverageConfidence:F1}%");
            sb.AppendLine($"Unmatched source:          {report.UnmatchedSource.Count}");
            sb.AppendLine($"Unmatched target:          {report.UnmatchedTarget.Count}");
            sb.AppendLine($"Warnings:                  {report.Warnings.Count}");
            return sb.ToString();
        }
    }
}
