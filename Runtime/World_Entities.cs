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
        private int entityCount;
        private bool flushing;
        private readonly HashSet<Entity> destroying = new HashSet<Entity>();
        private readonly List<TypeInfo> removedTypes = new List<TypeInfo>();

        /// <summary>
        /// 实体索引的只读视图。实体创建与销毁必须通过 World API 执行。
        /// </summary>
        public NativeParallelHashMap<uint, Entity>.ReadOnly Entities
        {
            get
            {
                ThrowIfDisposed();
                return entities.AsReadOnly();
            }
        }

        /// <summary>
        /// 创建一个仅包含实体标识的新实体。
        /// </summary>
        public Entity CreateEntity()
        {
            RequireOutsideQuery(nameof(CreateEntity));
            EnsureEntityCapacity(entityCount + 1);
            var entity = new Entity(Id, entityIdGenerator.Next());
            entities.Add(entity.id, entity);
            entityCount++;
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
            if (!Valid(entity) || !destroying.Add(entity)) return;
            int start = removedTypes.Count;
            try
            {
                worldOperationListener?.OnDestroyEntity(this, entity);
                // 完成存储层移除后再通知，监听器可以安全地操作其他实体或组件池。
                var listener = worldOperationListener;
                foreach (var pool in componentPools.Values)
                {
                    if (!pool.Remove(entity)) continue;
                    if (pool.TypeInfo.isManagedComponentType) references.Release(pool.TypeInfo.id, entity.id);
                    if (listener != null) removedTypes.Add(pool.TypeInfo);
                }
                entities.Remove(entity.id);
                entityCount--;
                // 嵌套销毁仅使用自己追加的区间，避免每个实体分配通知列表。
                int end = removedTypes.Count;
                for (int i = start; i < end; i++)
                    listener.OnComponentOperation(this, entity, removedTypes[i], ComponentOperation.Removed);
            }
            finally
            {
                removedTypes.RemoveRange(start, removedTypes.Count - start);
                destroying.Remove(entity);
            }
        }

        internal void RequireOutsideQuery(string operation)
        {
            ThrowIfDisposed();
            if (queryDepth != 0)
                throw new InvalidOperationException($"[Atom.ECS] World={Id} 查询期间无法执行 {operation}。");
        }

        protected void EnsureCanDispose()
        {
            if (queryDepth != 0 || destroying.Count != 0)
                throw new InvalidOperationException($"[Atom.ECS] World={Id} 查询或销毁回调期间无法释放。");
        }

        private void BeginQuery()
        {
            ThrowIfDisposed();
            queryDepth++;
        }

        private void EndQuery()
        {
            if (--queryDepth != 0 || flushing || pendingDestroy.Count == 0) return;
            flushing = true;
            try
            {
                // 销毁回调里的新查询也可以追加待销毁实体。
                for (int i = 0; i < pendingDestroy.Count; i++) DestroyEntityImmediate(pendingDestroy[i]);
            }
            finally
            {
                pendingDestroy.Clear();
                flushing = false;
            }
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
