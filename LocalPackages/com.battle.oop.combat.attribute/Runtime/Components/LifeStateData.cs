namespace Battle.Oop.Combat.Attribute
{
    public enum LifeState : byte
    {
        Alive      = 0,
        Dead       = 1,
        Respawning = 2,
    }

    public sealed class LifeStateData
    {
        public LifeState Value = LifeState.Alive;
    }
}
