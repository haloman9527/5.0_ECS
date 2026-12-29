using System;
using System.Collections.Generic;

namespace Atom.ECS
{
    /// <summary>
    /// 动态查询的无托管分配执行接口。
    /// </summary>
    public interface IEntityQueryJob
    {
        /// <summary>处理一个满足动态查询条件的实体。</summary>
        void Execute(Entity entity);
    }

    /// <summary>Dynamic component query. Reuse an instance to avoid setup allocations.</summary>
    public sealed class QueryBuilder
    {
        private readonly World world;
        private readonly List<uint> all = new List<uint>();
        private readonly List<uint> any = new List<uint>();
        private readonly List<uint> none = new List<uint>();
        private readonly List<IComponentPool> allPools = new List<IComponentPool>();
        private readonly List<IComponentPool> anyPools = new List<IComponentPool>();
        private readonly List<IComponentPool> nonePools = new List<IComponentPool>();

        internal QueryBuilder(World world)
        {
            this.world = world;
        }

        public QueryBuilder WithAll<T>() where T : unmanaged, IComponent
        {
            return Add(all, TypeInfo<T>.Id);
        }

        public QueryBuilder WithAny<T>() where T : unmanaged, IComponent
        {
            return Add(any, TypeInfo<T>.Id);
        }

        public QueryBuilder Without<T>() where T : unmanaged, IComponent
        {
            return Add(none, TypeInfo<T>.Id);
        }

        public QueryBuilder WithAll(Type type)
        {
            return Add(all, TypeManager.GetTypeId(type));
        }

        public QueryBuilder WithAny(Type type)
        {
            return Add(any, TypeManager.GetTypeId(type));
        }

        public QueryBuilder Without(Type type)
        {
            return Add(none, TypeManager.GetTypeId(type));
        }

        public QueryBuilder Reset()
        {
            all.Clear();
            any.Clear();
            none.Clear();
            return this;
        }

        /// <summary>
        /// 执行动态查询。回调版本适合低频工具逻辑，调用方应避免捕获闭包。
        /// </summary>
        public void ForEach(Action<Entity> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (ResolvePools())
            {
                world.ForEachDynamic(allPools, anyPools, nonePools, action);
            }
        }

        /// <summary>
        /// 执行动态查询的无托管分配 Job 版本。
        /// </summary>
        public void ForEach<J>(J job) where J : struct, IEntityQueryJob
        {
            if (ResolvePools())
            {
                world.ForEachDynamic(job, allPools, anyPools, nonePools);
            }
        }

        private QueryBuilder Add(List<uint> target, uint typeId)
        {
            if (typeId == 0) throw new ArgumentException("Type is not a registered ECS component.");
            if (!target.Contains(typeId))
            {
                target.Add(typeId);
            }
            return this;
        }

        /// <summary>
        /// 根据本次查询条件解析组件池，并处理未创建组件池的条件。
        /// </summary>
        private bool ResolvePools()
        {
            if (world.IsDisposed)
            {
                return false;
            }
            // 每次执行时重新解析池：组件池可能在 Builder 创建后才首次出现。
            return Resolve(all, allPools, true)
                && Resolve(any, anyPools, false)
                && Resolve(none, nonePools, false)
                && (any.Count == 0 || anyPools.Count > 0);
        }

        private bool Resolve(List<uint> types, List<IComponentPool> pools, bool required)
        {
            pools.Clear();
            for (var i = 0; i < types.Count; i++)
            {
                var pool = world.GetPool(types[i]);
                if (pool == null)
                {
                    if (required)
                    {
                        return false;
                    }
                    continue;
                }
                pools.Add(pool);
            }
            return true;
        }
    }
}
