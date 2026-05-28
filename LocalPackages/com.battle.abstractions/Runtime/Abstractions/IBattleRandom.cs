namespace Battle.Core
{
    public interface IBattleRandom
    {
        void Initialize(ulong seed);
        int NextInt(int minInclusive, int maxExclusive);
        fp NextFp();
        ulong ExportState();
        void ImportState(ulong state);
    }
}
