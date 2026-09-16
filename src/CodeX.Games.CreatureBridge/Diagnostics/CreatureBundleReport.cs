using CodeX.Games.CreatureBridge.IR;
using System.Linq;
using System.Text;

namespace CodeX.Games.CreatureBridge.Diagnostics
{
    public static class CreatureBundleReport
    {
        public static string Build(CreatureBundle bundle)
        {
            if (bundle == null) return "Creature bundle: null";
            var sb = new StringBuilder();
            sb.AppendLine($"Creature: {bundle.CreatureId}");
            sb.AppendLine($"Source:   {bundle.SourceGame}");
            sb.AppendLine($"Seed:     {bundle.SeedFile?.Path ?? "(none)"}");
            sb.AppendLine($"Assets:   {bundle.Dependencies.Count}");
            sb.AppendLine();

            foreach (var group in bundle.Dependencies.GroupBy(x => x.Kind).OrderBy(x => x.Key.ToString()))
            {
                sb.AppendLine($"[{group.Key}] {group.Count()}");
                foreach (var dep in group.OrderByDescending(x => x.Confidence).ThenBy(x => x.File?.Path))
                {
                    sb.AppendLine($"  {dep}");
                }
            }

            if (bundle.Warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Warnings:");
                foreach (var warning in bundle.Warnings) sb.AppendLine($"  - {warning}");
            }
            return sb.ToString();
        }
    }
}
