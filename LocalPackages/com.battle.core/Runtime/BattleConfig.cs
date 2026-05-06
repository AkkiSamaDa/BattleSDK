using System;

namespace Battle.Core
{
    // Passed to BattleBootstrap.Build to configure the session.
    public class BattleConfig
    {
        public string SessionId { get; set; } = System.Guid.NewGuid().ToString("N");

        // Called during Phase 0 so the project can register its own modules and services.
        public Action<BattleKernel> KernelConfigurator { get; set; }

        public BattleStartContext StartContext { get; set; }
    }
}
