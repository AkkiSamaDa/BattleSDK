using System;
using System.Collections.Generic;

namespace Battle.Core
{
    // Drives the module lifecycle: Start / Update (via ISyncModule) / Dispose.
    // Created by BattleBootstrap.Build; project code holds this reference.
    public sealed class BattleSession : IDisposable
    {
        private readonly BattleKernel    _kernel;
        private readonly ISyncModule     _sync;
        private readonly BattleWorldImpl _worldImpl;  // owns DOTS World lifetime
        private bool _started;
        private bool _disposed;

        internal BattleSession(BattleKernel kernel, BattleWorldImpl worldImpl)
        {
            _kernel    = kernel;
            _sync      = kernel.Resolve<ISyncModule>();
            _worldImpl = worldImpl;
        }

        // Exposed for sandbox and integration tests. Do not use in production game code.
        public IBattleWorld World => _kernel.Resolve<IBattleWorld>();

        public void Start()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BattleSession));
            if (_started)  return;
            _started = true;
            foreach (var module in _kernel.Modules)
                module.OnStart();
        }

        // Called every render frame from MonoBehaviour.Update.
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

            // Dispose in reverse registration order to respect dependency ordering.
            var modules = new List<IBattleModule>(_kernel.Modules);
            for (int i = modules.Count - 1; i >= 0; i--)
            {
                try { modules[i].OnDispose(); }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }

            // Release DOTS World and NativeContainers after modules are disposed.
            try { _worldImpl?.Dispose(); }
            catch (Exception e) { UnityEngine.Debug.LogException(e); }
        }
    }
}
