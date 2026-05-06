using System;
using System.Collections.Generic;

namespace Battle.Core
{
    // Service locator / dependency injection container for a single BattleSession.
    // Governance rules (must be enforced at code review):
    //   1. Declarative: modules declare dependencies in OnInitialize, not lazily.
    //   2. Phase-limited: Resolve<T> is forbidden during KernelConfigurator (Bootstrap Phase 0).
    //      It is valid from OnInstall (Phase 2) onwards, after SDK defaults are registered.
    //   3. Partition: SDK-internal services → RegisterIfAbsent; project services → Register (fail-fast).
    //   4. Fail-fast: Resolve<T> throws if no registration; never returns null.
    //   5. Interface-only: Register accepts interface types only; no concrete class registration.
    public sealed class BattleKernel
    {
        private readonly Dictionary<Type, object> _services  = new Dictionary<Type, object>();
        private readonly List<IBattleModule>      _modules   = new List<IBattleModule>();
        private readonly List<object>             _manyItems = new List<object>();

        // Register a service. Throws if T is already registered (fail-fast).
        public void Register<T>(T impl) where T : class
        {
            var key = typeof(T);
            if (_services.ContainsKey(key))
                throw new InvalidOperationException($"[BattleKernel] Service '{key.Name}' is already registered. Use RegisterIfAbsent for SDK defaults.");
            _services[key] = impl ?? throw new ArgumentNullException(nameof(impl));
        }

        // Register only if no existing registration exists (SDK-internal only).
        internal void RegisterIfAbsent<T>(T impl) where T : class
        {
            if (impl == null) throw new ArgumentNullException(nameof(impl));
            if (!_services.ContainsKey(typeof(T)))
                _services[typeof(T)] = impl;
        }

        // Resolve a service. Throws if not registered.
        public T Resolve<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var obj))
                return (T)obj;
            throw new InvalidOperationException($"[BattleKernel] No service registered for '{typeof(T).Name}'.");
        }

        // Resolve all services that implement T (e.g. ISnapshotContributor, ITickObserver).
        // Scans _modules and _manyItems only; use RegisterMany<T> for multi-instance registrations.
        // Deliberately excludes _services to avoid accidental double-discovery.
        public IReadOnlyList<T> ResolveAll<T>() where T : class
        {
            var result = new List<T>();
            foreach (var m in _modules)
                if (m is T typed) result.Add(typed);
            foreach (var v in _manyItems)
                if (v is T typed && !result.Contains(typed)) result.Add(typed);
            return result;
        }

        // Register one of potentially many implementations of T (e.g. ISnapshotContributor).
        // Unlike Register<T>, multiple calls with different T are allowed.
        public void RegisterMany<T>(T impl) where T : class
        {
            if (impl == null) throw new ArgumentNullException(nameof(impl));
            _manyItems.Add(impl);
        }

        public bool IsRegistered<T>() => _services.ContainsKey(typeof(T));

        // Called by KernelConfigurator (project code) and BattleBootstrap to register modules.
        public void AddModule(IBattleModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            _modules.Add(module);
        }

        internal IReadOnlyList<IBattleModule> Modules => _modules;

        // Validates duplicate ModuleIds and missing dependencies. Called before OnInstall.
        internal void ValidateModuleDependencies()
        {
            var ids = new HashSet<string>();
            foreach (var m in _modules)
            {
                if (!ids.Add(m.ModuleId))
                    throw new InvalidOperationException(
                        $"[BattleKernel] Duplicate ModuleId '{m.ModuleId}'.");
            }

            foreach (var m in _modules)
                foreach (var dep in m.Dependencies)
                    if (!ids.Contains(dep))
                        throw new InvalidOperationException(
                            $"[BattleKernel] Module '{m.ModuleId}' depends on '{dep}' which is not registered.");
        }

        // Stable topological sort for OnInitialize phase. Preserves registration order
        // for modules without dependency relationships.
        internal void SortModulesByDependency()
        {

            var sorted = new List<IBattleModule>(_modules.Count);
            var processed = new HashSet<string>();

            while (sorted.Count < _modules.Count)
            {
                bool progress = false;
                foreach (var m in _modules)
                {
                    if (processed.Contains(m.ModuleId)) continue;

                    bool allDepsMet = true;
                    for (int i = 0; i < m.Dependencies.Count; i++)
                    {
                        if (!processed.Contains(m.Dependencies[i]))
                        {
                            allDepsMet = false;
                            break;
                        }
                    }

                    if (allDepsMet)
                    {
                        sorted.Add(m);
                        processed.Add(m.ModuleId);
                        progress = true;
                    }
                }

                if (!progress)
                    throw new InvalidOperationException(
                        "[BattleKernel] Circular dependency detected among modules.");
            }

            _modules.Clear();
            _modules.AddRange(sorted);
        }
    }
}
