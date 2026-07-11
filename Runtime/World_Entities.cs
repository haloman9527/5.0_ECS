using System;
using System.Collections.Generic;
using Unity.Collections;

namespace Atom.ECS
{
    public partial class World
    {
        private readonly IdGenerator entityIdGenerator = new IdGenerator();
        private NativeParallelHashMap<uint, Entity> entities = new NativeParallelHashMap<uint, Entity>(256, Allocator.Persistent);
        private readonly Dictionary<uint, IComponentPool> componentPools = new Dictionary<uint, IComponentPool>();
        private readonly List<Entity> pendingDestroy = new List<Entity>();
        private int queryDepth;

        /// <summary>
        /// 实体索引的只读视图。实体创建与销毁必须通过 World API 执行。
        /// </summary>
        public NativeParallelHashMap<uint, Entity>.ReadOnly Entities
        {
            get
            {
                return entities.AsReadOnly();
            }
        }

        /// <summary>
        /// 创建一个仅包含实体标识的新实体。
        /// </summary>
        public Entity CreateEntity()
        {
            ThrowIfDisposed();
            EnsureEntityCapacity(entities.Count() + 1);
            var entity = new Entity(Id, entityIdGenerator.Next());
            entities.Add(entity.id, entity);
            worldOperationListener?.OnCreateEntity(this, entity);
            return entity;
        }

        public bool Valid(Entity entity)
        {
            return !IsDisposed && entity.worldId == Id && entities.TryGetValue(entity.id, out var current) && current == entity;
        }

        public Entity GetEntity(uint entityId)
        {
            if (IsDisposed) return Entity.Empty;
            entities.TryGetValue(entityId, out var entity);
            return entity;
        }

        /// <summary>
        /// 销毁实体及其全部组件。查询执行中调用时会延迟到遍历结束。
        /// </summary>
        public void DestroyEntity(Entity entity)
        {
            if (!Valid(entity)) return;
            if (queryDepth > 0) { pendingDestroy.Add(entity); return; }
            DestroyEntityImmediate(entity);
        }

        public void DestroyEntity(uint entityId)
        {
            if (!IsDisposed && entities.TryGetValue(entityId, out var entity)) DestroyEntity(entity);
        }

        /// <summary>
        /// 立即从所有组件池移除实体；只能在未遍历组件池时调用。
        /// </summary>
        private void DestroyEntityImmediate(Entity entity)
        {
            if (!Valid(entity)) return;
            worldOperationListener?.OnDestroyEntity(this, entity);
            // 简化 ECS 不维护每个实体的组件类型表；销毁时遍历组件池数量。
            // 组件类型数量通常远小于实体数量，因此这个取舍更易维护。
            foreach (var pool in componentPools.Values)
            {
                if (!pool.Remove(entity)) continue;
                if (pool.TypeInfo.isManagedComponentType) references.Release(pool.TypeInfo.id, entity.id);
                worldOperationListener?.OnComponentOperate(this, entity, pool.TypeInfo, ComponentOpoeration.Remove);
            }
            entities.Remove(entity.id);
        }

        private void BeginQuery() => queryDepth++;
        /// <summary>
        /// 结束查询嵌套范围，并在最外层查询结束后提交延迟销毁。
        /// </summary>
        private void EndQuery()
        {
            if (--queryDepth != 0) return;

            // 查询遍历的是稠密数组。延后销毁可防止 swap-back 改变当前迭代位置。
            for (var i = 0; i < pendingDestroy.Count; i++) DestroyEntityImmediate(pendingDestroy[i]);
            pendingDestroy.Clear();
        }

        private void EnsureEntityCapacity(int required)
        {
            if (required > entities.Capacity) entities.Capacity = Math.Max(required, entities.Capacity * 2);
        }

        private void DisposeAllEntities()
        {
            pendingDestroy.Clear();
            foreach (var pool in componentPools.Values) pool.Dispose();
            componentPools.Clear();
            if (entities.IsCreated) entities.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(World));
        }
    }
}
