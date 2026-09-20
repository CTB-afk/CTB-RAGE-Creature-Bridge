using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Validation
{
    public class CreatureBundleValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
    }

    public static class CreatureBundleValidator
    {
        public static CreatureBundleValidationResult ValidateForDiscovery(CreatureBundle bundle)
        {
            var result = new CreatureBundleValidationResult();
            if (bundle == null)
            {
                result.Errors.Add("Creature bundle is null.");
                return result;
            }

            if (string.IsNullOrWhiteSpace(bundle.CreatureId)) result.Errors.Add("Creature ID is missing.");
            if (bundle.Dependencies.Count == 0) result.Errors.Add("No dependencies were discovered.");

            if (!bundle.Dependencies.Any(x =>
                x.Kind == CreatureAssetKind.Fragment ||
                x.Kind == CreatureAssetKind.DrawableDictionary ||
                x.Kind == CreatureAssetKind.Drawable))
            {
                result.Warnings.Add("No visual model candidate is present.");
            }

            if (!bundle.Dependencies.Any(x => x.Kind == CreatureAssetKind.ClipDictionary))
                result.Warnings.Add("No YCD/clip dictionary candidate is present.");

            result.Warnings.AddRange(bundle.Warnings);
            return result;
        }
    }
}
