using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.Combat.Attribute;

namespace Battle.Tools.Debugger
{
    // MonoBehaviour that renders a read-only simulation debug overlay via IMGUI.
    // Add to any GameObject in the scene and pass the reference to DebuggerModule.
    public sealed class BattleDebugPanel : MonoBehaviour
    {
        private const int MaxEvents = 12;

        private int              _tick;
        private readonly List<string> _entityLines   = new List<string>();
        private readonly List<string> _recentEvents  = new List<string>();
        private EntityQuery      _debugQuery;
        private bool             _queryInitialized;

        // ── Called by DebugLogSink after each simulation tick ─────────────────

        internal void Refresh(int tick, List<BattleEvent> events, IBattleWorld world)
        {
            _tick = tick;

            foreach (var ev in events)
            {
                _recentEvents.Add($"[T{tick}] {ev.Type} src={ev.SourceId} tgt={ev.TargetId}");
                if (_recentEvents.Count > MaxEvents)
                    _recentEvents.RemoveAt(0);
            }

            RefreshEntityLines(world);
        }

        // ── OnGUI ─────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 360, 10, 350, Screen.height - 20));

            GUILayout.Label($"── BattleDebug  Tick {_tick} ──");

            GUILayout.Space(6);
            GUILayout.Label("── Entities ──");
            if (_entityLines.Count == 0)
                GUILayout.Label("  (none)");
            else
                foreach (var line in _entityLines)
                    GUILayout.Label(line);

            GUILayout.Space(6);
            GUILayout.Label("── Recent Events ──");
            for (int i = _recentEvents.Count - 1; i >= 0; i--)
                GUILayout.Label(_recentEvents[i]);

            GUILayout.EndArea();
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void OnDestroy()
        {
            if (!_queryInitialized) return;
            try { _debugQuery.Dispose(); }
            catch (System.NullReferenceException) { }
        }

        private void RefreshEntityLines(IBattleWorld world)
        {
            _entityLines.Clear();
            if (world == null) return;

            var em = world.GetEntityManager();

            if (!_queryInitialized)
            {
                _debugQuery = em.CreateEntityQuery(
                    ComponentType.ReadOnly<EntityIdentityComponent>(),
                    ComponentType.ReadOnly<AttributeComponent>(),
                    ComponentType.ReadOnly<LifeStateComponent>());
                _queryInitialized = true;
            }

            using var entities = _debugQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var id   = em.GetComponentData<EntityIdentityComponent>(entity);
                var attr = em.GetComponentData<AttributeComponent>(entity);
                var life = em.GetComponentData<LifeStateComponent>(entity);
                _entityLines.Add(
                    $"  id={id.EntityId} camp={id.CampId}" +
                    $"  HP={(float)attr.HP:F0}/{(float)attr.MaxHP:F0}" +
                    $"  [{life.Value}]");
            }
        }
    }
}
