using System;
using Battle.Dots;

namespace Battle.Core
{
    // Entry point for assembling a BattleSession.
    // Phase 0: project KernelConfigurator runs — registers project modules and services.
    // Phase 1: SDK defaults registered via RegisterIfAbsent (Random, World, EventBus, Mapper).
    // Phase 2: IBattleModule.OnInstall for all modules.
    // Phase 3: IBattleModule.OnInitialize for all modules (cross-module wiring).
    // Phase 4: BattleSession created and returned; caller calls session.Start().
    public static class BattleBootstrap
    {
        public static BattleSession Build(BattleConfig config)
        {
            if (config == null)             throw new ArgumentNullException(nameof(config));
            if (config.StartContext == null) throw new ArgumentException("StartContext is required.", nameof(config));

            var kernel = new BattleKernel();
            var ctx    = config.StartContext;

            // Phase 0: project registers its own modules and services.
            config.KernelConfigurator?.Invoke(kernel);

            // Phase 1: register SDK-internal defaults (project may override with Register before this).
            var worldImpl = RegisterSdkDefaults(kernel, ctx);

            // Validate all declared dependencies exist (fast-fail before any OnInstall).
            kernel.ValidateModuleDependencies();

            // Phase 2: OnInstall — in user registration order.
            // Registration order determines system execution order within each SystemGroup.
            foreach (var module in kernel.Modules)
                module.OnInstall(kernel);

            // Topo-sort for Phase 3 — ensures cross-module Resolve calls succeed.
            kernel.SortModulesByDependency();

            // Phase 3: OnInitialize — in dependency-resolved order.
            foreach (var module in kernel.Modules)
                module.OnInitialize(kernel, ctx);

            // Phase 4: wrap in session; caller drives Start/Update/Dispose.
            return new BattleSession(kernel);
        }

        private static BattleWorldImpl RegisterSdkDefaults(BattleKernel kernel, BattleStartContext ctx)
        {
            // IBattleRandom default — project can override with Register<IBattleRandom> in Phase 0.
            var rand = new BattleRandomImpl();
            rand.Initialize(ctx.RandomSeed);
            kernel.RegisterIfAbsent<IBattleRandom>(rand);

            // IEntityMapper default.
            kernel.RegisterIfAbsent<Battle.Dots.IEntityMapper>(new EntityRegistry());

            // IBattleWorld default (drives DOTS simulation).
            // Skip creation if the project already registered a custom IBattleWorld in Phase 0.
            BattleWorldImpl worldImpl = null;
            if (!kernel.IsRegistered<IBattleWorld>())
            {
                worldImpl = new BattleWorldImpl(kernel, ctx);
                worldImpl.Initialize();
                kernel.Register<IBattleWorld>(worldImpl);
                kernel.Register<IDotsBattleWorld>(worldImpl);
            }

            // IBattleEventBus default.
            kernel.RegisterIfAbsent<IBattleEventBus>(new BattleEventBusImpl());

            return worldImpl;
        }
    }
}
