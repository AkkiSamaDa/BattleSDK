namespace Battle.Oop.Core
{
    public interface IOopSystem
    {
        void OnCreate(OopSystemContext ctx);
        void OnUpdate(OopSystemContext ctx);
        void OnDestroy(OopSystemContext ctx);
    }
}
