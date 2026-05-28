using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Combat.Skill
{
    public enum SkillPhase : byte
    {
        Idle = 0,
        Casting = 1,
    }

    public sealed class SkillStateData
    {
        public int ActiveSkillId;
        public SkillPhase Phase;
        public fp PhaseTimer;
        public List<CooldownEntry> Cooldowns = new List<CooldownEntry>();

        public bool IsOnCooldown(int skillId)
        {
            for (int i = 0; i < Cooldowns.Count; i++)
            {
                if (Cooldowns[i].SkillId == skillId)
                    return true;
            }
            return false;
        }
    }
}
