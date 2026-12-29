namespace Atom.ECS
{
    public partial class World
    {
        public const int EntityIndexBits = sizeof(int) * 8;
        public const int EntityGenerationBits = sizeof(uint) * 8;
        public const int ComponentIdBits = sizeof(uint) * 8;
        public const int MaxComponentTypes = TypeManager.MaxTypeCount - 1;
    }
}
