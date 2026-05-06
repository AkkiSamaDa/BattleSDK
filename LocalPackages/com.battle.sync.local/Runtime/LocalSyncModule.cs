using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Sync.Local
{
    // Drives the deterministic tick loop for local (single-machine) battles.
    // Accumulates render-frame delta times and fires a Step() whenever
    // enough time has elapsed to advance one simulation tick.
    public sealed class LocalSyncModule : ISyncModule
    {
        public string ModuleId => "sync.local";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        private IBattleWorld    _world;
        private IBattleEventBus _eventBus;
        private ICommandSource  _commandSource;
        private ITickObserver[] _observers;
        private BattleQueryImpl _query;

        private int   _currentTick;
        private float _tickInterval;    // seconds per tick = 1 / TickRate
        private float _accumulator;

        private readonly List<BattleCommand>   _cmdBuffer   = new List<BattleCommand>();
        private readonly List<ITickObserver>   _observerList = new List<ITickObserver>();

        // ── IBattleModule ─────────────────────────────────────────────────────

        public void OnInstall(BattleKernel kernel)
        {
            kernel.Register<ISyncModule>(this);
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            _world         = kernel.Resolve<IBattleWorld>();
            _eventBus      = kernel.Resolve<IBattleEventBus>();
            _commandSource = kernel.Resolve<ICommandSource>();
            _tickInterval  = 1f / ctx.TickRate;
            _currentTick   = 0;
            _accumulator   = 0f;

            _query = new BattleQueryImpl(_world);

            var obs = kernel.ResolveAll<ITickObserver>();
            foreach (var o in obs) _observerList.Add(o);
            _observers = _observerList.ToArray();
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { _query?.Dispose(); }

        // ── ISyncModule ────────────────────────────────────────────────────────

        public void Update(float deltaTime)
        {
            _accumulator += deltaTime;

            const int maxTicksPerFrame = 10;
            int ticksFired = 0;
            while (_accumulator >= _tickInterval && ticksFired < maxTicksPerFrame)
            {
                _accumulator -= _tickInterval;
                AdvanceTick();
                ticksFired++;
            }

            if (ticksFired >= maxTicksPerFrame)
                _accumulator = 0f;

            float alpha = _tickInterval > 0f ? _accumulator / _tickInterval : 0f;
            _world.UpdateRenderInterpolation(alpha);
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void AdvanceTick()
        {
            // 1. Collect commands for this tick.
            _cmdBuffer.Clear();
            _commandSource.Dequeue(_cmdBuffer);

            // 2. Inject commands and step simulation.
            _world.ApplyFrameInputs(_currentTick, _cmdBuffer);
            _world.Step(_currentTick);

            // 3. Drain events and dispatch to subscribers.
            var events = _world.DrainEvents();
            _eventBus.DispatchAll(events);

            // 4. Notify tick observers (e.g. replay recorder, debugger).
            if (_observers.Length > 0)
            {
                _query.SetTick(_currentTick);
                for (int i = 0; i < _observers.Length; i++)
                    _observers[i].OnAfterTick(_currentTick, _query);
            }

            _currentTick++;
        }
    }
}
