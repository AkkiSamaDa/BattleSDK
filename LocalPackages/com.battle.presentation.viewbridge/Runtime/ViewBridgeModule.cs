using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Presentation.ViewBridge
{
    // Registers ViewBridgeImpl into the kernel (as IBattleViewBridge + ITickObserver)
    // and subscribes it to all BattleEventTypes so it receives every simulation event.
    public sealed class ViewBridgeModule : IBattleModule
    {
        public string ModuleId => "presentation.viewbridge";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public ViewBridgeImpl Impl { get; } = new ViewBridgeImpl();

        private IBattleEventBus _bus;

        // ── IBattleModule ─────────────────────────────────────────────────────

        public void OnInstall(BattleKernel kernel)
        {
            kernel.Register<IBattleViewBridge>(Impl);
            // Register as ITickObserver so LocalSyncModule calls OnAfterTick each tick.
            kernel.RegisterMany<ITickObserver>(Impl);
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            _bus = kernel.Resolve<IBattleEventBus>();

            // Subscribe to every event type so no event is missed.
            foreach (BattleEventType type in Enum.GetValues(typeof(BattleEventType)))
            {
                if (type == BattleEventType.None) continue;
                _bus.Subscribe(type, Impl.AccumulateEvent);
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
                _bus.Unsubscribe(type, Impl.AccumulateEvent);
            }
        }
    }
}
