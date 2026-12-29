using System;
using System.Collections.Generic;

namespace Atom.ECS
{
    public partial class World
    {
        /// <summary>
        /// 执行动态查询的回调版本。
        /// </summary>
        internal void ForEachDynamic(IReadOnlyList<IComponentPool> all, IReadOnlyList<IComponentPool> any, IReadOnlyList<IComponentPool> none, Action<Entity> action)
        {
            BeginQuery();
            try
            {
                IterateDynamic(all, any, none, action);
            }
            finally
            {
                EndQuery();
            }
        }

        /// <summary>
        /// 执行动态查询的结构体 Job 版本，并以最小 All 组件池作为遍历源。
        /// </summary>
        internal void ForEachDynamic<J>(J job, IReadOnlyList<IComponentPool> all, IReadOnlyList<IComponentPool> any, IReadOnlyList<IComponentPool> none)
            where J : struct, IEntityQueryJob
        {
            BeginQuery();
            try
            {
                if (all.Count == 0)
                {
                    foreach (var current in aliveEntities)
                    {
                        if (Matches(current, all, any, none))
                        {
                            job.Execute(current);
                        }
                    }
                    return;
                }

                var driver = Smallest(all);
                // All 条件中的最小池负责枚举，其他条件仅做存在性判断。
                for (var i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    if (Matches(entity, all, any, none, driver))
                    {
                        job.Execute(entity);
                    }
                }
            }
            finally
            {
                EndQuery();
            }
        }

        private void IterateDynamic(IReadOnlyList<IComponentPool> all, IReadOnlyList<IComponentPool> any, IReadOnlyList<IComponentPool> none, Action<Entity> action)
        {
            if (all.Count == 0)
            {
                foreach (var current in aliveEntities)
                {
                    if (Matches(current, all, any, none))
                    {
                        action(current);
                    }
                }
                return;
            }

            var driver = Smallest(all);
            for (var i = 0; i < driver.Count; i++)
            {
                var entity = driver.GetEntity(i);
                if (Matches(entity, all, any, none, driver))
                {
                    action(entity);
                }
            }
        }

        private static IComponentPool Smallest(IReadOnlyList<IComponentPool> pools)
        {
            var result = pools[0];
            for (var i = 1; i < pools.Count; i++)
            {
                if (pools[i].Count < result.Count)
                {
                    result = pools[i];
                }
            }
            return result;
        }

        /// <summary>
        /// 判断实体是否满足 All、Any、None 三类组件条件。
        /// </summary>
        private static bool Matches(Entity entity, IReadOnlyList<IComponentPool> all, IReadOnlyList<IComponentPool> any, IReadOnlyList<IComponentPool> none, IComponentPool driver = null)
        {
            // 顺序与 DOTS 的查询语义一致：必须满足 All、排除 None、命中任一 Any。
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i] != driver && !all[i].Has(entity))
                {
                    return false;
                }
            }
            for (var i = 0; i < none.Count; i++)
            {
                if (none[i].Has(entity))
                {
                    return false;
                }
            }
            if (any.Count == 0)
            {
                return true;
            }
            for (var i = 0; i < any.Count; i++)
            {
                if (any[i].Has(entity))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
