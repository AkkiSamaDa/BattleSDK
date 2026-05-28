using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopBattleBootstrap
    {
        private readonly BattleKernel _kernel;
        private readonly OopSimulationConfig _config;
        private readonly List<Action<BattleWorldOop>> _worldConfigurators = new List<Action<BattleWorldOop>>();

        public OopBattleBootstrap(BattleKernel kernel, OopSimulationConfig config)
        {
            _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public OopBattleBootstrap AddWorldConfigurator(Action<BattleWorldOop> configurator)
        {
            if (configurator == null) throw new ArgumentNullException(nameof(configurator));
            _worldConfigurators.Add(configurator);
            return this;
        }

        public BattleWorldOop Build()
        {
            var world = new BattleWorldOop(_config);

            for (int i = 0; i < _worldConfigurators.Count; i++)
                _worldConfigurators[i](world);

            _kernel.Register<IBattleWorld>(world);
            _kernel.Register<IEntityStore>(world.Store);
            _kernel.RegisterIfAbsent<IBattleQuery>(new OopBattleQueryImpl(world.Context));

            return world;
        }
    }
}
