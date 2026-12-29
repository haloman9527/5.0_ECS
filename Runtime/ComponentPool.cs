using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Atom.ECS
{
    /// <summary>
    /// 非泛型组件池抽象，用于按运行时组件类型执行查询、销毁和调试操作。
    /// </summary>
    internal interface IComponentPool : IDisposable
    {
        /// <summary>当前组件类型的运行时元信息。</summary>
        TypeInfo TypeInfo { get; }
        /// <summary>池中组件数量。</summary>
        int Count { get; }
        /// <summary>判断实体是否拥有该组件。</summary>
        bool Has(Entity entity);
        /// <summary>删除实体组件。</summary>
        bool Remove(Entity entity);
        /// <summary>按稠密索引获取实体。</summary>
        Entity GetEntity(int denseIndex);
        /// <summary>将组件数据装箱为调试器可读取的接口对象。</summary>
        IComponent GetBoxed(Entity entity);
        /// <summary>复制组件池实体到指定分配器创建的数组。</summary>
        NativeArray<Entity> GetEntities(Allocator allocator);
        /// <summary>复制实体到调用方提供的可复用缓冲区。</summary>
        void CopyEntities(NativeList<Entity> results);
    }

    internal sealed unsafe class ComponentPool<T> : IComponentPool where T : unmanaged, IComponent
    {
        private NativeList<T> components;
        private NativeList<Entity> entities;
        private NativeParallelHashMap<int, int> sparse;

        public TypeInfo TypeInfo { get; }
        public int Count
        {
            get
            {
                return components.Length;
            }
        }

        public ComponentPool(TypeInfo typeInfo, int capacity = 64)
        {
            TypeInfo = typeInfo;
            components = new NativeList<T>(capacity, Allocator.Persistent);
            entities = new NativeList<Entity>(capacity, Allocator.Persistent);
            sparse = new NativeParallelHashMap<int, int>(capacity, Allocator.Persistent);
        }

        public bool Has(Entity entity)
        {
            return TryGetIndex(entity, out _);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal bool TryGetIndex(in Entity entity, out int index)
        {
            if (!sparse.TryGetValue(entity.Index, out index))
            {
                return false;
            }
            return entities.ElementAt(index) == entity;
        }

        // 仅供同一 World 的查询使用。驱动池提供存活实体，查询结束前不能回收槽位。
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal bool TryGetLiveIndex(int entityIndex, out int index)
        {
            return sparse.TryGetValue(entityIndex, out index);
        }

        public ref T Ref(Entity entity)
        {
            if (!TryGetIndex(entity, out var index))
                throw new InvalidOperationException($"Entity {entity} does not contain {typeof(T).Name}.");
            return ref RefAt(index);
        }

        internal ref T RefAt(int denseIndex)
        {
            return ref components.ElementAt(denseIndex);
        }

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
            // 稠密数组尾部追加，实体到索引的映射只在组件新增时更新。
            EnsureCapacity(components.Length + 1);
            sparse[entity.Index] = components.Length;
            entities.Add(entity);
            components.Add(component);
        }

        /// <summary>
        /// 删除实体组件，并通过 swap-back 保持稠密数组连续。
        /// </summary>
        public bool Remove(Entity entity)
        {
            if (!TryGetIndex(entity, out var index))
                return false;

            // 使用 swap-back 删除，避免移动整段数组，删除复杂度保持 O(1)。
            var last = components.Length - 1;
            if (index != last)
            {
                var moved = entities[last];
                entities[index] = moved;
                components[index] = components[last];
                sparse[moved.Index] = index;
            }

            components.RemoveAt(last);
            entities.RemoveAt(last);
            sparse.Remove(entity.Index);
            return true;
        }

        public Entity GetEntity(int denseIndex)
        {
            return entities[denseIndex];
        }

        public IComponent GetBoxed(Entity entity)
        {
            if (!TryGet(entity, out var component))
            {
                return null;
            }

            return component;
        }

        public NativeArray<Entity> GetEntities(Allocator allocator)
        {
            return new NativeArray<Entity>(entities.AsArray(), allocator);
        }

        public void CopyEntities(NativeList<Entity> results)
        {
            for (var i = 0; i < entities.Length; i++)
            {
                results.Add(entities[i]);
            }
        }

        /// <summary>
        /// 同步扩展稀疏索引与两个稠密数组的容量。
        /// </summary>
        private void EnsureCapacity(int required)
        {
            if (required <= sparse.Capacity)
            {
                return;
            }
            // 三个容器容量必须同步增长，保证 sparse 索引和稠密数组一致。
            var capacity = Math.Max(required, sparse.Capacity * 2);
            sparse.Capacity = capacity;
            components.Capacity = capacity;
            entities.Capacity = capacity;
        }

        public void Dispose()
        {
            if (components.IsCreated) components.Dispose();
            if (entities.IsCreated) entities.Dispose();
            if (sparse.IsCreated) sparse.Dispose();
        }
    }
}
