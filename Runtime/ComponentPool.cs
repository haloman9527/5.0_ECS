using System;
using System.Runtime.CompilerServices;

namespace Atom.ECS
{
    internal interface IComponentPool
    {
        TypeInfo TypeInfo { get; }
        int Count { get; }
        bool Has(Entity entity);
        bool Remove(Entity entity);
        Entity GetEntity(int denseIndex);
        IComponent GetBoxed(Entity entity);
    }

    internal sealed class ComponentPool<T> : IComponentPool where T : unmanaged, IComponent
    {
        private const int PageShift = 8;
        private const int PageSize = 1 << PageShift;
        private const int PageMask = PageSize - 1;
        // 按需分配索引页。零表示缺失，其余值是稠密下标加一。
        private int[][] pages = Array.Empty<int[]>();
        private T[] components = new T[64];
        private Entity[] entities = new Entity[64];
        public TypeInfo TypeInfo { get; }
        public int Count { get; private set; }
        public ReadOnlySpan<Entity> Entities => entities.AsSpan(0, Count);

        public ComponentPool(TypeInfo typeInfo) => TypeInfo = typeInfo;
        public bool Has(Entity entity) => TryGetIndex(entity, out _);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool TryGetIndex(in Entity entity, out int index)
            => TryGetLiveIndex(entity.Index, out index) && entities[index] == entity;

        // 只在同一 World 的受保护查询中允许单独按槽位匹配。
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool TryGetLiveIndex(int entityIndex, out int index)
        {
            int page = entityIndex >> PageShift;
            if ((uint)page >= (uint)pages.Length || pages[page] == null)
            {
                index = -1;
                return false;
            }
            index = pages[page][entityIndex & PageMask] - 1;
            return index >= 0;
        }

        public ref T Ref(Entity entity)
        {
            if (!TryGetIndex(entity, out var index))
                throw new InvalidOperationException($"实体 {entity} 没有组件 {typeof(T).Name}。");
            return ref components[index];
        }

        internal ref T RefAt(int denseIndex) => ref components[denseIndex];
        public Entity GetEntity(int denseIndex) => entities[denseIndex];
        public IComponent GetBoxed(Entity entity) => TryGet(entity, out var value) ? (IComponent)value : null;

        public bool TryGet(Entity entity, out T component)
        {
            if (TryGetIndex(entity, out var index))
            {
                component = components[index];
                return true;
            }
            component = default;
            return false;
        }

        internal void Add(Entity entity, ref T component)
        {
            if (Count == components.Length)
            {
                int capacity = checked(Count * 2);
                Array.Resize(ref components, capacity);
                Array.Resize(ref entities, capacity);
            }
            int page = entity.Index >> PageShift;
            if (page >= pages.Length) Array.Resize(ref pages, Math.Max(page + 1, pages.Length * 2));
            var offsets = pages[page] ??= new int[PageSize];
            offsets[entity.Index & PageMask] = Count + 1;
            entities[Count] = entity;
            components[Count] = component;
            Count++;
        }

        public bool Remove(Entity entity)
        {
            if (!TryGetIndex(entity, out var index)) return false;
            int last = --Count;
            if (index != last)
            {
                var moved = entities[last];
                entities[index] = moved;
                components[index] = components[last];
                pages[moved.Index >> PageShift][moved.Index & PageMask] = index + 1;
            }
            pages[entity.Index >> PageShift][entity.Index & PageMask] = 0;
            return true;
        }
    }
}
