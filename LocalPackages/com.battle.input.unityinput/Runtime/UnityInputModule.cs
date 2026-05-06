using System;
using System.Collections.Generic;
using UnityEngine;
using Battle.Core;

namespace Battle.Input.UnityInput
{
    // IBattleModule that wires up Unity's legacy Input API.
    // SandboxBootstrap must call PollInput() every MonoBehaviour.Update before session.Update().
    public sealed class UnityInputModule : IBattleModule
    {
        public string ModuleId => "input.unityinput";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        private readonly UnityCommandSource _source;
        private readonly int                _localEntityId;

        // Key bindings (configurable by caller).
        public KeyCode SkillKey1 = KeyCode.Q;
        public KeyCode SkillKey2 = KeyCode.E;
        public KeyCode SkillKey3 = KeyCode.R;

        public UnityInputModule(UnityCommandSource source, int localEntityId)
        {
            _source        = source;
            _localEntityId = localEntityId;
        }

        // ── IBattleModule ─────────────────────────────────────────────────────

        public void OnInstall(BattleKernel kernel)
        {
            kernel.Register<ICommandSource>(_source);
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx) { }
        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }

        // ── Call from MonoBehaviour.Update ────────────────────────────────────

        public void PollInput()
        {
            PollMove();
            PollSkills();
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void PollMove()
        {
            float h = UnityEngine.Input.GetAxisRaw("Horizontal");
            float v = UnityEngine.Input.GetAxisRaw("Vertical");
            if (h == 0f && v == 0f) return;

            var dir = new fp2((fp)h, (fp)v);
            if (dir.Magnitude > fp.One) dir = dir.Normalized;

            _source.Enqueue(new BattleCommand
            {
                EntityId  = _localEntityId,
                Type      = BattleCommandType.Move,
                Direction = dir,
            });
        }

        private void PollSkills()
        {
            if (UnityEngine.Input.GetKeyDown(SkillKey1))
                EnqueueSkill(1);
            if (UnityEngine.Input.GetKeyDown(SkillKey2))
                EnqueueSkill(2);
            if (UnityEngine.Input.GetKeyDown(SkillKey3))
                EnqueueSkill(3);
        }

        private void EnqueueSkill(int skillId) =>
            _source.Enqueue(new BattleCommand
            {
                EntityId = _localEntityId,
                Type     = BattleCommandType.SkillCast,
                SkillId  = skillId,
            });
    }
}
