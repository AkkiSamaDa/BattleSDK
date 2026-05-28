using System;
using System.Collections.Generic;

namespace Battle.Core
{
    public sealed class BattleKernel
    {
        private readonly Dictionary<Type, object> _services  = new Dictionary<Type, object>();
        private readonly List<IBattleModule>      _modules   = new List<IBattleModule>();
        private readonly List<object>             _manyItems = new List<object>();

        public void Register<T>(T impl) where T : class
        {
            var key = typeof(T);
            if (_services.ContainsKey(key))
                throw new InvalidOperationException($"[BattleKernel] Service '{key.Name}' is already registered.");
            _services[key] = impl ?? throw new ArgumentNullException(nameof(impl));
        }

        public void RegisterIfAbsent<T>(T impl) where T : class
        {
            if (impl == null) throw new ArgumentNullException(nameof(impl));
            if (!_services.ContainsKey(typeof(T)))
                _services[typeof(T)] = impl;
        }

        public T Resolve<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var obj))
                return (T)obj;
            throw new InvalidOperationException($"[BattleKernel] No service registered for '{typeof(T).Name}'.");
        }

        public IReadOnlyList<T> ResolveAll<T>() where T : class
        {
            var result = new List<T>();
            foreach (var m in _modules)
                if (m is T typed) result.Add(typed);
            foreach (var v in _manyItems)
                if (v is T typed && !result.Contains(typed)) result.Add(typed);
            return result;
        }

        public void RegisterMany<T>(T impl) where T : class
        {
            if (impl == null) throw new ArgumentNullException(nameof(impl));
            _manyItems.Add(impl);
        }

        public bool IsRegistered<T>() => _services.ContainsKey(typeof(T));

        public void AddModule(IBattleModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            _modules.Add(module);
        }

        public IReadOnlyList<IBattleModule> Modules => _modules;

        public void ValidateModuleDependencies()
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

        public void SortModulesByDependency()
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
