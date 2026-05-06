using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Tools.Debugger
{
    // IBattleModule that wires up the in-game debug panel and per-tick console sink.
    // Usage: kernel.AddModule(new DebuggerModule(debugPanelMonoBehaviour));
    // The BattleDebugPanel argument is optional; omit it for console-only logging.
    public sealed class DebuggerModule : IBattleModule
    {
        public string ModuleId => "tools.debugger";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        private readonly DebugLogSink _sink;
        private IBattleEventBus       _bus;

        public DebuggerModule(BattleDebugPanel panel = null)
        {
            _sink = new DebugLogSink(panel);
        }

        // ── IBattleModule ─────────────────────────────────────────────────────

        public void OnInstall(BattleKernel kernel)
        {
            kernel.RegisterMany<ITickObserver>(_sink);
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            _bus = kernel.Resolve<IBattleEventBus>();
            _sink.SetWorld(kernel.Resolve<IBattleWorld>());

            foreach (BattleEventType type in Enum.GetValues(typeof(BattleEventType)))
            {
                if (type == BattleEventType.None) continue;
                _bus.Subscribe(type, _sink.OnEvent);
            }
        }

        public void OnStart()   { }
        public void OnStop()    { }

        public void OnDispose()
        {
            if (_bus == null) return;
            foreach (BattleEventType type in Enum.GetValues(typeof(BattleEventType)))
            {
                if (type == BattleEventType.None) continue;
                _bus.Unsubscribe(type, _sink.OnEvent);
            }
        }
    }
}
