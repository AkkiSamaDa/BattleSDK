using System.Collections.Generic;
using UnityEngine;
using Battle.Core;

namespace BattleSandbox
{
    // Displays simulation state via Unity's immediate-mode GUI.
    // Receives data from SandboxBootstrap (entity state) and ViewBridgeImpl (events).
    public sealed class SandboxViewBridge : MonoBehaviour
    {
        // ── Data structures ───────────────────────────────────────────────────

        public struct EntityState
        {
            public int    EntityId;
            public float  Hp;
            public float  MaxHp;
            public string LifeState;
            public string SkillPhase;
            public float  PosX;
            public float  PosZ;
        }

        // ── State ─────────────────────────────────────────────────────────────

        private EntityState               _player;
        private EntityState               _enemy;
        private readonly List<string>     _recentEvents = new List<string>();
        private const int                 MaxRecentEvents = 8;

        // ── Called by SandboxBootstrap ────────────────────────────────────────

        public void SetPlayerState(EntityState state) => _player = state;
        public void SetEnemyState(EntityState state)  => _enemy  = state;

        // ── Called by ViewBridgeImpl.OnEventsReceived ─────────────────────────

        public void OnBattleEvents(IReadOnlyList<BattleEvent> events)
        {
            foreach (var ev in events)
            {
                _recentEvents.Add($"[T{ev.Tick}] {ev.Type}  src={ev.SourceId} tgt={ev.TargetId}");
                if (_recentEvents.Count > MaxRecentEvents)
                    _recentEvents.RemoveAt(0);
            }
        }

        // ── OnGUI ─────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 320, Screen.height - 20));

            // ── Player panel ─────────────────────────────────────────────────
            GUILayout.Label("── Player (id=1) ──");
            GUILayout.Label($"State: {_player.LifeState}");
            GUILayout.Label($"HP: {_player.Hp:F0} / {_player.MaxHp:F0}");
            GUILayout.Label($"Pos: ({_player.PosX:F2}, {_player.PosZ:F2})");
            GUILayout.Label($"Skill: {_player.SkillPhase}");

            GUILayout.Space(12);

            // ── Enemy panel ──────────────────────────────────────────────────
            GUILayout.Label("── Enemy (id=2) ──");
            GUILayout.Label($"State: {_enemy.LifeState}");
            GUILayout.Label($"HP: {_enemy.Hp:F0} / {_enemy.MaxHp:F0}");
            GUILayout.Label($"Pos: ({_enemy.PosX:F2}, {_enemy.PosZ:F2})");

            GUILayout.Space(12);

            // ── Controls hint ────────────────────────────────────────────────
            GUILayout.Label("── Controls ──");
            GUILayout.Label("WASD = Move   Q/E/R = Skill 1/2/3");

            GUILayout.Space(12);

            // ── Recent events ─────────────────────────────────────────────────
            GUILayout.Label("── Recent Events ──");
            for (int i = _recentEvents.Count - 1; i >= 0; i--)
                GUILayout.Label(_recentEvents[i]);

            GUILayout.EndArea();
        }
    }
}
