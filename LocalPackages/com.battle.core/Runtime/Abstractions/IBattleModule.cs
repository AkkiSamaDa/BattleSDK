using System.Collections.Generic;

namespace Battle.Core
{
    // Lifecycle contract for all Battle SDK modules.
    // Phases are driven by BattleBootstrap.Build (phases 0-3) and BattleSession (Start/Stop/Dispose).
    // See BattleBootstrap for the full phase sequence.
    public interface IBattleModule
    {
        // Unique string identifier for dependency declaration and error messages.
        string ModuleId { get; }

        // ModuleIds this module depends on. BattleBootstrap validates all exist and topo-sorts.
        IReadOnlyList<string> Dependencies { get; }

        // Bootstrap Phase 2: module registers its own services into the kernel.
        void OnInstall(BattleKernel kernel);

        // Bootstrap Phase 3: all modules installed; resolve cross-module dependencies here.
        void OnInitialize(BattleKernel kernel, BattleStartContext ctx);

        // BattleSession.Start(): battle is starting; begin processing.
        void OnStart();

        // BattleSession.Stop(): battle ending (win/lose/disconnect); cease processing.
        void OnStop();

        // BattleSession.Dispose(): release all resources (NativeContainers, subscriptions).
        void OnDispose();
    }
}
