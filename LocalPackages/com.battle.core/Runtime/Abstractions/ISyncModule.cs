namespace Battle.Core
{
    // Drives the simulation tick loop. Exactly one ISyncModule per BattleSession.
    // Implementations: LocalSyncModule (local), StateSyncModule (networked, v1.5+).
    public interface ISyncModule : IBattleModule
    {
        // Called every render frame by BattleSession.Update.
        // The implementation decides when to advance the simulation tick.
        void Update(float deltaTime);
    }
}
