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

    public class BattleStartContext
    {
        public int           MapId      { get; set; }
        public int           TickRate   { get; set; }
        public PlayerEntry[] Players    { get; set; }
        public ulong         RandomSeed { get; set; }
        public object        Extra      { get; set; }
    }
}
