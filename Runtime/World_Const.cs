namespace Atom.ECS
{
    public partial class World
    {
        public const int EntityIdBits = sizeof(uint) * 8;
        public const int ComponentIdBits = sizeof(uint) * 8;
        public const int MaxComponentTypes = TypeManager.MaxTypeCount - 1;

        [System.Obsolete("请使用 EntityIdBits。")]
        public const int ENTITY_ID_LENGTH = EntityIdBits;
        [System.Obsolete("请使用 ComponentIdBits，最高两位为组件标记。")]
        public const int COMPONENT_ID_LENGTH = ComponentIdBits;
        [System.Obsolete("实体编号为 uint，实际容量受容器限制。")]
        public const ulong MAX_ENTITIES = uint.MaxValue;
        [System.Obsolete("请使用 MaxComponentTypes。")]
        public const ulong MAX_COMPONENTS = MaxComponentTypes;
    }
}
