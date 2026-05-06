namespace Battle.Core
{
    // Deterministic random number generator for simulation use.
    // All simulation random calls must go through this interface; never use UnityEngine.Random.
    public interface IBattleRandom
    {
        void Initialize(ulong seed);

        int NextInt(int minInclusive, int maxExclusive);

        // Returns a value in [0, 1).
        fp NextFp();

        ulong ExportState();

        void ImportState(ulong state);
    }
}
