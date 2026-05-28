namespace Battle.Core
{
    public interface ITickObserver
    {
        void OnAfterTick(int tick, IBattleQuery query);
    }
}
