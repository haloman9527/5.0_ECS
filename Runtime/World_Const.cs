namespace Atom.ECS
{
    public partial class World
    {
        public const int EntityIdBits = sizeof(uint) * 8;
        public const int ComponentIdBits = sizeof(uint) * 8;
        public const int MaxComponentTypes = TypeManager.MaxTypeCount - 1;
    }
}
