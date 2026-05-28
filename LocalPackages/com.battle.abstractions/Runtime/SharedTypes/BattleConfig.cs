using System;

namespace Battle.Core
{
    public class BattleConfig
    {
        public string SessionId { get; set; } = Guid.NewGuid().ToString("N");
        public Action<BattleKernel> KernelConfigurator { get; set; }
        public BattleStartContext StartContext { get; set; }
    }
}
