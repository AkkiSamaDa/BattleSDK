using Battle.Core;

namespace Battle.Oop.Movement
{
    public sealed class TransformData
    {
        public fp3 Position;
        public fp3 PrevPosition;

        public void Reset()
        {
            Position = fp3.Zero;
            PrevPosition = fp3.Zero;
        }
    }
}
