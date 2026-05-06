using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Battle.Core;

namespace Battle.Tools.Debugger
{
    // ITickObserver that logs each tick's event summary to the Unity Console.
    // Also forwards tick data to BattleDebugPanel for in-game display.
    internal sealed class DebugLogSink : ITickObserver
    {
        private readonly BattleDebugPanel    _panel;
        private IBattleWorld                 _world;

        private readonly List<BattleEvent>   _tickEvents = new List<BattleEvent>();
        private readonly StringBuilder       _sb         = new StringBuilder(256);

        internal DebugLogSink(BattleDebugPanel panel) { _panel = panel; }

        internal void SetWorld(IBattleWorld world) { _world = world; }

        // Called by IBattleEventBus.DispatchAll for every event type.
        internal void OnEvent(BattleEvent ev) => _tickEvents.Add(ev);

        // ── ITickObserver ─────────────────────────────────────────────────────

        public void OnAfterTick(int tick, IBattleQuery query)
        {
            if (_tickEvents.Count > 0)
            {
                _sb.Clear();
                _sb.Append($"[BattleDebug] Tick {tick}: {_tickEvents.Count} event(s)");
                foreach (var ev in _tickEvents)
                    _sb.Append($"\n  {ev.Type,-18} src={ev.SourceId} tgt={ev.TargetId}");
                Debug.Log(_sb.ToString());
            }

            _panel?.Refresh(tick, _tickEvents, _world);
            _tickEvents.Clear();
        }
    }
}
