using System;
using System.Collections.Generic;

namespace Battle.Core
{
    public sealed class BattleSession : IDisposable
    {
        private readonly BattleKernel _kernel;
        private readonly ISyncModule  _sync;
        private readonly IBattleWorld _world;
        private bool _started;
        private bool _disposed;

        public BattleSession(BattleKernel kernel)
        {
            _kernel = kernel;
            _sync   = kernel.Resolve<ISyncModule>();
            _world  = kernel.Resolve<IBattleWorld>();
        }

        public IBattleWorld World => _world;

        public void Start()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BattleSession));
            if (_started)  return;
            _started = true;
            foreach (var module in _kernel.Modules)
                module.OnStart();
        }

        public void Update(float deltaTime)
        {
            if (!_started || _disposed) return;
            _sync.Update(deltaTime);
        }

        public void Stop()
        {
            if (!_started || _disposed) return;
            foreach (var module in _kernel.Modules)
                module.OnStop();
        }

        public void Dispose()
        {
            if (_disposed) return;
            Stop();
            _disposed = true;

            var modules = new List<IBattleModule>(_kernel.Modules);
            for (int i = modules.Count - 1; i >= 0; i--)
            {
                try { modules[i].OnDispose(); }
                catch (Exception) { }
            }

            try { _world?.Dispose(); }
            catch (Exception) { }
        }
    }
}
