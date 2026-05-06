namespace Battle.Core
{
    public struct PlayerEntry
    {
        public int  EntityId       { get; set; }
        public int  CampId         { get; set; }
        public int  CharacterId    { get; set; }
        public bool IsAI           { get; set; }
        public bool IsLocalPlayer  { get; set; }
    }

    // Immutable context passed to BattleBootstrap.Build and IBattleModule.OnInitialize.
    public class BattleStartContext
    {
        public int           MapId      { get; set; }
        public int           TickRate   { get; set; }   // ticks per second, e.g. 20
        public PlayerEntry[] Players    { get; set; }
        public ulong         RandomSeed { get; set; }
        public object        Extra      { get; set; }   // project-specific data bag
    }
}
