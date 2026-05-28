using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopSimulationConfig
    {
        public int TickRate { get; set; } = 20;
        public fp TickInterval => fp.One / (fp)TickRate;

        private readonly Dictionary<System.Type, object> _extensions = new Dictionary<System.Type, object>();

        public T GetExtension<T>() where T : class
        {
            if (_extensions.TryGetValue(typeof(T), out var obj))
                return (T)obj;
            return null;
        }

        public void SetExtension<T>(T value) where T : class
        {
            _extensions[typeof(T)] = value;
        }
    }
}
