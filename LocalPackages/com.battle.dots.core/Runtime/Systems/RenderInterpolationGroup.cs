using Unity.Entities;

namespace Battle.Core
{
    // Driven manually by BattleSession.Update() every render frame (independent of tick rate).
    // Handles render interpolation between simulation ticks.
    // Never updated by Unity's PlayerLoop.
    [DisableAutoCreation]
    public partial class RenderInterpolationGroup : ComponentSystemGroup { }
}
