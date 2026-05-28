using Battle.Core;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopSkillConfig
    {
        public fp CastDuration { get; set; } = fp.One / (fp)10;
        public fp CooldownDuration { get; set; } = fp.One;
    }
}
