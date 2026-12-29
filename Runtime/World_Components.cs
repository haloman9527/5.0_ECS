using System;
using System.Collections.Generic;
using Unity.Collections;

namespace Atom.ECS
{
    public partial class World
    {
        public readonly ECSReferences references = new ECSReferences();
        private IWorldOperationListener worldOperationListener;

        public void SetWorldOperationListener(IWorldOperationListener listener)
        {
            worldOperationListener = listener;
        }

        public bool ExistsComponentContainer<T>() where T : unmanaged, IComponent
        {
            return componentPools.ContainsKey(TypeInfo<T>.Id);
        }

        public bool ExistsComponentContainer(Type type)
        {
            return componentPools.ContainsKey(TypeManager.GetTypeId(type));
        }

        public int Count<T>() where T : unmanaged, IComponent
        {
            return CountComponent(TypeInfo<T>.Id);
        }

        public void CopyEntities<T>(NativeList<Entity> results) where T : unmanaged, IComponent
        {
            results.Clear();
            GetPool(TypeInfo<T>.Id)?.CopyEntities(results);
        }

        public void CopyAllEntities(NativeList<Entity> results)
        {
            results.Clear();
            foreach (var pair in entities) results.Add(pair.Value);
        }

        public IComponent GetComponentBoxed(Entity entity, Type type)
        {
            if (!Valid(entity)) return null;
            var typeId = TypeManager.GetTypeId(type);
            return GetPool(typeId)?.GetBoxed(entity);
        }

        public NativeArray<Entity> GetEntities<T>(Allocator allocator) where T : unmanaged, IComponent
        {
            return GetEntitiesWith(TypeInfo<T>.Id, allocator);
        }

        public bool HasComponent(Entity entity, uint typeId)
        {
            return Valid(entity) && componentPools.TryGetValue(typeId, out var pool) && pool.Has(entity);
        }

        public bool HasComponent(Entity entity, Type type)
        {
            return HasComponent(entity, TypeManager.GetTypeId(type));
        }

        public bool HasComponent<T>(Entity entity) where T : unmanaged, IComponent
        {
            return HasComponent(entity, TypeInfo<T>.Id);
        }

        public T GetComponent<T>(Entity entity) where T : unmanaged, IComponent
        {
            return TryGetComponent(entity, out T value) ? value : default;
        }
        public ref T RefComponent<T>(Entity entity) where T : unmanaged, IComponent
        {
            ThrowIfDisposed();
            return ref GetPool<T>(false).Ref(entity);
        }
        public bool TryGetComponent<T>(Entity entity, out T value) where T : unmanaged, IComponent
        {
            if (!Valid(entity) || !componentPools.TryGetValue(TypeInfo<T>.Id, out var pool)) { value = default; return false; }
            return ((ComponentPool<T>)pool).TryGet(entity, out value);
        }

        public V GetRefValue<C, V>(Entity entity) where C : unmanaged, IManagedComponent<V> where V : class => Valid(entity) ? references.Get(TypeInfo<C>.Id, entity.id) as V : null;
        public object GetRefValue<C>(Entity entity) where C : unmanaged, IManagedComponent => Valid(entity) ? references.Get(TypeInfo<C>.Id, entity.id) : null;
        public V GetRefValue<C, V>(C component) where C : unmanaged, IManagedComponent<V> where V : class => component.WorldId == Id ? GetRefValue<C, V>(GetEntity(component.EntityId)) : null;
        public object GetRefValue<C>(C component) where C : unmanaged, IManagedComponent => component.WorldId == Id ? GetRefValue<C>(GetEntity(component.EntityId)) : null;

        /// <summary>
        /// 添加或覆盖非托管组件。查询期间只允许覆盖已存在的组件。
        /// </summary>
        public void SetComponent<C>(Entity entity, C component) where C : unmanaged, IComponent
        {
            RequireValueComponent<C>();
            SetComponentInternal(entity, ref component, null);
        }

        internal static void RequireValueComponent<C>() where C : unmanaged, IComponent
        {
            if (TypeInfo<C>.IsManagedType)
                throw new ArgumentException($"[Atom.ECS] {typeof(C).Name} 必须使用 SetComponent(entity, component, refValue)。");
        }

        public void SetComponent<C, V>(Entity entity, C component, V refValue) where C : unmanaged, IManagedComponent<V> where V : class
        {
            component.WorldId = Id;
            component.EntityId = entity.id;
            SetComponentInternal(entity, ref component, refValue);
        }

        /// <summary>
        /// 执行组件写入，并同步维护托管引用及世界操作通知。
        /// </summary>
        private void SetComponentInternal<C>(Entity entity, ref C component, object refValue) where C : unmanaged, IComponent
        {
            ThrowIfDisposed();
            if (!Valid(entity)) throw new ArgumentException($"[Atom.ECS] {entity} 不属于 World={Id} 或已失效。", nameof(entity));
            var pool = GetPool(TypeInfo<C>.Id) as ComponentPool<C>;
            ComponentOperation operation;
            if (pool != null && pool.TryGetIndex(entity, out int index))
            {
                pool.RefAt(index) = component;
                operation = ComponentOperation.Changed;
            }
            else
            {
                // 在创建组件池前拒绝结构变更，查询失败不会遗留空池。
                if (queryDepth > 0)
                    throw new InvalidOperationException($"[Atom.ECS] 查询期间不能为 {entity} 添加 {typeof(C).Name}，请使用命令缓冲区。");
                pool ??= GetPool<C>(true);
                pool.Add(entity, ref component);
                operation = ComponentOperation.Added;
            }
            var type = TypeInfo<C>.CachedTypeInfo;
            if (type.isManagedComponentType) references.Set(type.id, entity.id, refValue);
            worldOperationListener?.OnComponentOperation(this, entity, type, operation);
        }

        public void SetRefValue<C>(Entity entity, object value) where C : unmanaged, IManagedComponent
        {
            ThrowIfDisposed();
            if (!HasComponent<C>(entity)) throw new ArgumentException("Managed component is not attached to this entity.");
            if (value != null && TypeManager.GetManagedType(TypeInfo<C>.Id) is Type expected && !expected.IsInstanceOfType(value))
                throw new ArgumentException($"[Atom.ECS] {typeof(C).Name} 需要 {expected.Name}。", nameof(value));
            references.Set(TypeInfo<C>.Id, entity.id, value);
        }
        public void SetRefValue<C, V>(Entity entity, V value) where C : unmanaged, IManagedComponent<V> where V : class => SetRefValue<C>(entity, value);
        public void SetRefValue<C>(C component, object value) where C : unmanaged, IManagedComponent
        {
            if (component.WorldId != Id) throw new ArgumentException("Managed component belongs to another world.", nameof(component));
            SetRefValue<C>(GetEntity(component.EntityId), value);
        }
        public void SetRefValue<C, V>(C component, V value) where C : unmanaged, IManagedComponent<V> where V : class => SetRefValue<C>(component, value);

        public void RemoveComponent(Entity entity, Type type) => RemoveComponent(entity, TypeManager.GetTypeId(type));
        public void RemoveComponent<T>(Entity entity) where T : unmanaged, IComponent => RemoveComponent(entity, TypeInfo<T>.Id);
        /// <summary>
        /// 从指定组件池删除实体组件，并释放关联的托管引用。
        /// </summary>
        private void RemoveComponent(Entity entity, uint typeId)
        {
            ThrowIfDisposed();
            if (!Valid(entity) || !componentPools.TryGetValue(typeId, out var pool) || !pool.Has(entity)) return;
            // 删除同样会执行 swap-back，因此不能在遍历组件池时立即进行。
            if (queryDepth > 0)
                throw new InvalidOperationException($"[Atom.ECS] 查询期间不能从 {entity} 移除 {pool.TypeInfo.Type.Name}，请使用命令缓冲区。");
            pool.Remove(entity);
            if (pool.TypeInfo.isManagedComponentType) references.Release(typeId, entity.id);
            worldOperationListener?.OnComponentOperation(this, entity, pool.TypeInfo, ComponentOperation.Removed);
        }

        private ComponentPool<T> GetPool<T>(bool create) where T : unmanaged, IComponent
        {
            var id = TypeInfo<T>.Id;
            if (componentPools.TryGetValue(id, out var pool)) return (ComponentPool<T>)pool;
            if (!create) throw new InvalidOperationException($"Component pool {typeof(T).Name} does not exist.");
            var typedPool = new ComponentPool<T>(TypeInfo<T>.CachedTypeInfo);
            componentPools.Add(id, typedPool);
            return typedPool;
        }

        internal IComponentPool GetPool(uint typeId)
        {
            return componentPools.TryGetValue(typeId, out var pool) ? pool : null;
        }

        internal int CountComponent(uint typeId)
        {
            return GetPool(typeId)?.Count ?? 0;
        }

        internal NativeArray<Entity> GetEntitiesWith(uint typeId, Allocator allocator)
        {
            var pool = GetPool(typeId);
            return pool != null ? pool.GetEntities(allocator) : default;
        }


        public IReadOnlyList<Type> GetComponentTypes(Entity entity)
        {
            var result = new List<Type>();
            GetComponentTypes(entity, result);
            return result;
        }

        /// <summary>Writes component types into a caller-owned reusable list without allocating.</summary>
        /// <summary>
        /// 将实体拥有的组件类型写入调用方提供的可复用列表，避免创建列表或数组。
        /// </summary>
        public void GetComponentTypes(Entity entity, List<Type> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            if (!Valid(entity)) return;
            foreach (var pool in componentPools.Values)
            {
                if (pool.Has(entity)) result.Add(pool.TypeInfo.Type);
            }
        }

        private void RemoveAllComponents()
        {
            references.Clear();
        }
    }
}
