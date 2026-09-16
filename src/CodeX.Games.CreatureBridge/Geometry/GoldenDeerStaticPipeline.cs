using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using CodeX.Games.CreatureBridge.Validation;
using CodeX.Games.GTA5.RSC7;
using CodeX.Games.RDR2.RSC8;
using System;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Orchestrates the first Golden Deer vertical slice at geometry/skin level.
    /// It deliberately stops before shader/material and animation conversion.
    /// </summary>
    public class GoldenDeerStaticPipeline
    {
        public GoldenDeerStaticResult ConvertGeometry(
            Rsc8DrawableModel sourceModel,
            Rsc8DrawableGeometry sourceGeometry,
            SkeletonIR sourceSkeleton,
            SkeletonIR targetSkeleton,
            SkeletonCompatibilityReport compatibility,
            WeightRemapSettings settings = null)
        {
            if (sourceModel == null) throw new ArgumentNullException(nameof(sourceModel));
            if (sourceGeometry == null) throw new ArgumentNullException(nameof(sourceGeometry));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (targetSkeleton == null) throw new ArgumentNullException(nameof(targetSkeleton));
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));

            var sourceWeights = new Rdr2SkinWeightExtractor().Extract(sourceModel, sourceGeometry, sourceSkeleton);
            var plan = new WeightRemapper().BuildPlan(compatibility);
            var remap = new SkinWeightApplier().Apply(sourceWeights, plan, settings);
            if (remap.Errors.Count > 0)
                throw new InvalidOperationException("Weight remap failed: " + string.Join(" | ", remap.Errors));

            var targetGeometry = new Rdr2ToGtaGeometryConverter().Convert(sourceGeometry);
            var write = new Gta5SkinWeightWriter().Write(targetGeometry, remap.Vertices, targetSkeleton.Bones.Count);
            var decoded = new Gta5SkinWeightReader().Extract(targetGeometry);
            var roundTrip = SkinRoundTripValidator.Compare(remap.Vertices, decoded);
            if (!roundTrip.Success)
                throw new InvalidOperationException("GTA skin round-trip validation failed: " + string.Join(" | ", roundTrip.Errors));

            return new GoldenDeerStaticResult
            {
                Geometry = targetGeometry,
                WeightPlan = plan,
                WeightRemap = remap,
                SkinWrite = write,
                RoundTrip = roundTrip,
            };
        }
    }

    public class GoldenDeerStaticResult
    {
        public Rsc7DrawableGeometry Geometry { get; set; }
        public WeightRemapPlan WeightPlan { get; set; }
        public WeightRemapResult WeightRemap { get; set; }
        public Gta5SkinWriteReport SkinWrite { get; set; }
        public SkinRoundTripReport RoundTrip { get; set; }
    }
}
