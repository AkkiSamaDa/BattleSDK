using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Dots;

namespace Battle.Sync.Local
{
    public sealed class LocalSyncModule : ISyncModule
    {
        public string ModuleId => "sync.local";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        private IBattleWorld    _world;
        private IBattleEventBus _eventBus;
        private ICommandSource  _commandSource;
        private ITickObserver[] _observers;
        private IBattleQuery    _query;
        private BattleQueryImpl _dotsQuery;

        private int   _currentTick;
        private float _tickInterval;
        private float _accumulator;

        private readonly List<BattleCommand> _cmdBuffer    = new List<BattleCommand>();
        private readonly List<ITickObserver> _observerList = new List<ITickObserver>();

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

            if (kernel.IsRegistered<IBattleQuery>())
            {
                _query = kernel.Resolve<IBattleQuery>();
            }
            else if (_world is IDotsBattleWorld dotsWorld)
            {
                _dotsQuery = new BattleQueryImpl(dotsWorld);
                _query = _dotsQuery;
                kernel.Register<IBattleQuery>(_query);
            }

            var obs = kernel.ResolveAll<ITickObserver>();
            foreach (var o in obs) _observerList.Add(o);
            _observers = _observerList.ToArray();
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { _dotsQuery?.Dispose(); }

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

        private void AdvanceTick()
        {
            _cmdBuffer.Clear();
            _commandSource.Dequeue(_cmdBuffer);

            _world.ApplyFrameInputs(_currentTick, _cmdBuffer);
            _world.Step(_currentTick);

            var events = _world.DrainEvents();
            _eventBus.DispatchAll(events);

            if (_observers.Length > 0 && _query != null)
            {
                _dotsQuery?.SetTick(_currentTick);
                for (int i = 0; i < _observers.Length; i++)
                    _observers[i].OnAfterTick(_currentTick, _query);
            }

            _currentTick++;
        }
    }
}
