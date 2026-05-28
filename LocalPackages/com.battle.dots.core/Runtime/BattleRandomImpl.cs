namespace Battle.Core
{
    // XorShift64 deterministic PRNG. State is a single 64-bit value; never zero.
    internal sealed class BattleRandomImpl : IBattleRandom
    {
        private ulong _state;

        public void Initialize(ulong seed)
        {
            _state = seed == 0 ? 1UL : seed;
        }

        private ulong Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 7;
            _state ^= _state << 17;
            return _state;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint range = (uint)(maxExclusive - minInclusive);
            return (int)(Next() % range) + minInclusive;
        }

        public fp NextFp()
        {
            // Map to [0, ONE) by masking to 32 bits and treating as fractional part.
            ulong raw = Next() & 0xFFFFFFFFFUL;  // 36-bit to avoid overflow after shift
            return new fp((long)(raw >> 4));       // 32-bit fractional, i.e. 0 ≤ v < ONE
        }

        public ulong ExportState() => _state;

        public void ImportState(ulong state) => _state = state == 0 ? 1UL : state;
    }
}
