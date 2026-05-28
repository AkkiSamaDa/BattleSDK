using System.Collections.Generic;

namespace Battle.Oop.Core
{
    public sealed class OopSystemGroup
    {
        public string Name { get; }
        private readonly List<IOopSystem> _systems = new List<IOopSystem>();

        public OopSystemGroup(string name) { Name = name; }

        public void AddSystem(IOopSystem system) { _systems.Add(system); }

        public void OnCreate(OopSystemContext ctx)
        {
            for (int i = 0; i < _systems.Count; i++)
                _systems[i].OnCreate(ctx);
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            for (int i = 0; i < _systems.Count; i++)
                _systems[i].OnUpdate(ctx);
        }

        public void OnDestroy(OopSystemContext ctx)
        {
            for (int i = _systems.Count - 1; i >= 0; i--)
                _systems[i].OnDestroy(ctx);
        }
    }
}
