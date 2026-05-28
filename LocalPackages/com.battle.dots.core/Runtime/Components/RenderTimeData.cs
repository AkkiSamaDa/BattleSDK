using Unity.Entities;

namespace Battle.Core
{
    // Singleton component. Written by LocalSyncModule before RenderInterpolationGroup.Update().
    // Alpha is the sub-tick interpolation factor in [0, 1].
    public struct RenderTimeData : IComponentData
    {
        public float Alpha;
    }
}
