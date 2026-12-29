namespace Atom.ECS
{
    public static class EntityEx
    {
        private static World RequireWorld(Entity entity) => entity.World ??
            throw new System.ObjectDisposedException(nameof(World), $"[Atom.ECS] {entity} 对应的 World 不存在。");

        public static bool IsValid(this Entity entity)
        {
            var world = entity.World;
            return world != null && world.Valid(entity);
        }

        public static bool HasComponent<T>(this Entity entity) where T : unmanaged, IComponent
        {
            return entity.World?.HasComponent<T>(entity) ?? false;
        }

        public static T GetComponent<T>(this Entity entity) where T : unmanaged, IComponent
        {
            return RequireWorld(entity).GetComponent<T>(entity);
        }

        public static bool TryGetComponent<T>(this Entity entity, out T component) where T : unmanaged, IComponent
        {
            component = default;
            return entity.World?.TryGetComponent<T>(entity, out component) ?? false;
        }

        public static ref T RefComponent<T>(this Entity entity) where T : unmanaged, IComponent
        {
            return ref RequireWorld(entity).RefComponent<T>(entity);
        }

        public static void SetComponent<T>(this Entity entity, T component) where T : unmanaged, IComponent
        {
            RequireWorld(entity).SetComponent(entity, component);
        }

        public static void SetComponent<C, V>(this Entity entity, C component, V refValue) where C : unmanaged, IManagedComponent<V> where V : class
        {
            RequireWorld(entity).SetComponent(entity, component, refValue);
        }

        public static void RemoveComponent<T>(this Entity entity) where T : unmanaged, IComponent
        {
            RequireWorld(entity).RemoveComponent(entity, TypeCache<T>.TYPE);
        }

        public static void SetRefValue<C, V>(this Entity entity, V value) where C : unmanaged, IManagedComponent<V> where V : class
        {
            RequireWorld(entity).SetRefValue<C, V>(entity, value);
        }

        public static void SetRefValue<C, V>(this C component, V value) where C : unmanaged, IManagedComponent<V> where V : class
        {
            var world = World.GetWorld(component.WorldId);
            if (world == null) throw new System.ObjectDisposedException(nameof(World));

            world.SetRefValue(component, value);
        }

        public static V GetRefValue<C, V>(this Entity entity) where C : unmanaged, IManagedComponent<V> where V : class
        {
            return entity.World?.GetRefValue<C, V>(entity);
        }

        public static V GetRefValue<C, V>(this C component) where C : unmanaged, IManagedComponent<V> where V : class
        {
            var world = World.GetWorld(component.WorldId);
            if (world == null)
            {
                return null;
            }

            return world.GetRefValue<C, V>(component);
        }
    }
}
