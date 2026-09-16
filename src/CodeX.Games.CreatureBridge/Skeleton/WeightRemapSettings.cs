namespace CodeX.Games.CreatureBridge.Skeleton
{
    public class WeightRemapSettings
    {
        public int MaxInfluencesPerVertex { get; set; } = 4;
        public float MinimumWeight { get; set; } = 1.0f / 255.0f;
        public bool Renormalize { get; set; } = true;
        public bool KeepUnresolvedAsError { get; set; } = true;
    }
}
