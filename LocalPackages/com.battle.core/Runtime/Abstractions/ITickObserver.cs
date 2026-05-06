namespace Battle.Core
{
    // Receives a callback after each simulation tick completes.
    // Suitable for logging, replay recording, and determinism checks.
    public interface ITickObserver
    {
        // Called by ISyncModule after Step, DrainEvents, and DispatchAll.
        // query is valid only for the duration of this call.
        void OnAfterTick(int tick, IBattleQuery query);
    }
}
