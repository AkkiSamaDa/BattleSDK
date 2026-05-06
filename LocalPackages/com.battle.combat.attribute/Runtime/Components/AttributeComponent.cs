using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    public struct AttributeComponent : IComponentData
    {
        public fp MaxHP;
        public fp HP;
        public fp Shield;
        public fp BaseAtk;
        public fp BaseDef;
    }
}
