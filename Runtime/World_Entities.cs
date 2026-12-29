using System;
using System.Collections.Generic;
using Unity.Collections;

namespace Atom.ECS
{
    public partial class World
    {
        private struct EntitySlot
        {
            public uint Generation;
            public int DenseIndex;
        }

        private NativeList<EntitySlot> slots = new NativeList<EntitySlot>(256, Allocator.Persistent);
        private NativeList<Entity> aliveEntities = new NativeList<Entity>(256, Allocator.Persistent);
        private NativeQueue<int> freeIndices = new NativeQueue<int>(Allocator.Persistent);
        private readonly Dictionary<uint, IComponentPool> componentPools = new Dictionary<uint, IComponentPool>();
        private readonly List<Entity> pendingDestroy = new List<Entity>();
        private int queryDepth;
        private bool flushing;
        private readonly List<Entity> destroying = new List<Entity>();
        private readonly List<TypeInfo> removedTypes = new List<TypeInfo>();

        // 借用只读视图，创建或销毁实体后必须重新获取。
        public NativeArray<Entity>.ReadOnly Entities
        {
            get
            {
                ThrowIfDisposed();
                return aliveEntities.AsArray().AsReadOnly();
            }
        }

        public Entity CreateEntity()
        {
            RequireOutsideQuery(nameof(CreateEntity));
            if (!freeIndices.TryDequeue(out int index))
            {
                index = slots.Length;
                slots.Add(new EntitySlot { Generation = 1, DenseIndex = -1 });
            }
            ref var slot = ref slots.ElementAt(index);
            var entity = new Entity(Id, index, slot.Generation);
            slot.DenseIndex = aliveEntities.Length;
            aliveEntities.Add(entity);
            worldOperationListener?.OnCreateEntity(this, entity);
            return entity;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool Valid(Entity entity)
        {
            if (IsDisposed || entity.WorldId != Id || (uint)entity.Index >= (uint)slots.Length) return false;
            var slot = slots[entity.Index];
            return slot.DenseIndex >= 0 && slot.Generation == entity.Generation;
        }

        public bool TryGetEntity(int index, uint generation, out Entity entity)
        {
            entity = new Entity(Id, index, generation);
            if (Valid(entity)) return true;
            entity = default;
            return false;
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

        // 交换删除只改变稠密列表位置，外部句柄的槽位保持不变。
        private bool ReleaseSlot(Entity entity)
        {
            ref var slot = ref slots.ElementAt(entity.Index);
            int dense = slot.DenseIndex;
            aliveEntities.RemoveAtSwapBack(dense);
            if (dense < aliveEntities.Length)
                slots.ElementAt(aliveEntities[dense].Index).DenseIndex = dense;
            slot.DenseIndex = -1;
            // 永久退役耗尽的槽位，避免旧句柄因代际回绕重新有效。
            if (slot.Generation == uint.MaxValue) return false;
            slot.Generation++;
            return true;
        }

        /// <summary>
        /// 立即从所有组件池移除实体；只能在未遍历组件池时调用。
        /// </summary>
        private void DestroyEntityImmediate(Entity entity)
        {
            if (!Valid(entity)) return;
            // 只有销毁回调重入时才需要检查正在销毁的句柄。
            if (destroying.Count > 0 && destroying.Contains(entity)) return;
            destroying.Add(entity);
            int start = removedTypes.Count;
            bool recycle = false;
            try
            {
                worldOperationListener?.OnDestroyEntity(this, entity);
                // 完成存储层移除后再通知，监听器可以安全地操作其他实体或组件池。
                var listener = worldOperationListener;
                foreach (var pool in componentPools.Values)
                {
                    if (!pool.Remove(entity)) continue;
                    if (pool.TypeInfo.isManagedComponentType) references.Release(pool.TypeInfo.id, entity);
                    if (listener != null) removedTypes.Add(pool.TypeInfo);
                }
                recycle = ReleaseSlot(entity);
                // 嵌套销毁仅使用自己追加的区间，避免每个实体分配通知列表。
                int end = removedTypes.Count;
                for (int i = start; i < end; i++)
                    listener.OnComponentOperation(this, entity, removedTypes[i], ComponentOperation.Removed);
            }
            finally
            {
                removedTypes.RemoveRange(start, removedTypes.Count - start);
                destroying.RemoveAt(destroying.Count - 1);
                if (recycle) freeIndices.Enqueue(entity.Index);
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

        private void DisposeAllEntities()
        {
            pendingDestroy.Clear();
            foreach (var pool in componentPools.Values) pool.Dispose();
            componentPools.Clear();
            if (freeIndices.IsCreated) freeIndices.Dispose();
            if (aliveEntities.IsCreated) aliveEntities.Dispose();
            if (slots.IsCreated) slots.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(World));
        }
    }
}
