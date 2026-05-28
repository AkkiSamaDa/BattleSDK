using System.Collections.Generic;

namespace Battle.Core
{
    public interface IBattleModule
    {
        string ModuleId { get; }
        IReadOnlyList<string> Dependencies { get; }
        void OnInstall(BattleKernel kernel);
        void OnInitialize(BattleKernel kernel, BattleStartContext ctx);
        void OnStart();
        void OnStop();
        void OnDispose();
    }
}
