// 由 QueryGenerator 自动生成，请修改模板后重新生成。
namespace Atom.ECS
{
    public partial class World
    {
        public void ForEach<Job>(Job job)
            where Job : struct, IJob
        {
            BeginQuery();
            try
            {
                foreach (var current in aliveEntities) job.Execute(current);
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<Job, C0>(Job job)
            where Job : struct, IJob<C0>
            where C0 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0)) return;
            BeginQuery();
            try
            {
                for (int i = 0; i < p0.Count; i++)
                    job.Execute(p0.GetEntity(i), ref p0.RefAt(i));
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0>(EntityAction<C0> action)
            where C0 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0>, C0>(new EntityCallbackJob<C0>(action));
        }

        public void ForEach<C0>(ComponentAction<C0> action)
            where C0 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0>, C0>(new ComponentCallbackJob<C0>(action));
        }

        public void ForEach<Job, C0, C1>(Job job)
            where Job : struct, IJob<C0, C1>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) ||
                !TryGetPool<C1>(out var p1)) return;
            IComponentPool driver = p0;
            if (p1.Count < driver.Count) driver = p1;
            BeginQuery();
            try
            {
                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    int i0 = i;
                    if (driver != p0 && !p0.TryGetLiveIndex(entity.Index, out i0)) continue;
                    int i1 = i;
                    if (driver != p1 && !p1.TryGetLiveIndex(entity.Index, out i1)) continue;
                    job.Execute(entity, ref p0.RefAt(i0), ref p1.RefAt(i1));
                }
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0, C1>(EntityAction<C0, C1> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0, C1>, C0, C1>(new EntityCallbackJob<C0, C1>(action));
        }

        public void ForEach<C0, C1>(ComponentAction<C0, C1> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0, C1>, C0, C1>(new ComponentCallbackJob<C0, C1>(action));
        }

        public void ForEach<Job, C0, C1, C2>(Job job)
            where Job : struct, IJob<C0, C1, C2>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) ||
                !TryGetPool<C1>(out var p1) ||
                !TryGetPool<C2>(out var p2)) return;
            IComponentPool driver = p0;
            if (p1.Count < driver.Count) driver = p1;
            if (p2.Count < driver.Count) driver = p2;
            BeginQuery();
            try
            {
                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    int i0 = i;
                    if (driver != p0 && !p0.TryGetLiveIndex(entity.Index, out i0)) continue;
                    int i1 = i;
                    if (driver != p1 && !p1.TryGetLiveIndex(entity.Index, out i1)) continue;
                    int i2 = i;
                    if (driver != p2 && !p2.TryGetLiveIndex(entity.Index, out i2)) continue;
                    job.Execute(entity, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2));
                }
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0, C1, C2>(EntityAction<C0, C1, C2> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0, C1, C2>, C0, C1, C2>(new EntityCallbackJob<C0, C1, C2>(action));
        }

        public void ForEach<C0, C1, C2>(ComponentAction<C0, C1, C2> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0, C1, C2>, C0, C1, C2>(new ComponentCallbackJob<C0, C1, C2>(action));
        }

        public void ForEach<Job, C0, C1, C2, C3>(Job job)
            where Job : struct, IJob<C0, C1, C2, C3>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) ||
                !TryGetPool<C1>(out var p1) ||
                !TryGetPool<C2>(out var p2) ||
                !TryGetPool<C3>(out var p3)) return;
            IComponentPool driver = p0;
            if (p1.Count < driver.Count) driver = p1;
            if (p2.Count < driver.Count) driver = p2;
            if (p3.Count < driver.Count) driver = p3;
            BeginQuery();
            try
            {
                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    int i0 = i;
                    if (driver != p0 && !p0.TryGetLiveIndex(entity.Index, out i0)) continue;
                    int i1 = i;
                    if (driver != p1 && !p1.TryGetLiveIndex(entity.Index, out i1)) continue;
                    int i2 = i;
                    if (driver != p2 && !p2.TryGetLiveIndex(entity.Index, out i2)) continue;
                    int i3 = i;
                    if (driver != p3 && !p3.TryGetLiveIndex(entity.Index, out i3)) continue;
                    job.Execute(entity, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3));
                }
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0, C1, C2, C3>(EntityAction<C0, C1, C2, C3> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0, C1, C2, C3>, C0, C1, C2, C3>(new EntityCallbackJob<C0, C1, C2, C3>(action));
        }

        public void ForEach<C0, C1, C2, C3>(ComponentAction<C0, C1, C2, C3> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0, C1, C2, C3>, C0, C1, C2, C3>(new ComponentCallbackJob<C0, C1, C2, C3>(action));
        }

        public void ForEach<Job, C0, C1, C2, C3, C4>(Job job)
            where Job : struct, IJob<C0, C1, C2, C3, C4>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) ||
                !TryGetPool<C1>(out var p1) ||
                !TryGetPool<C2>(out var p2) ||
                !TryGetPool<C3>(out var p3) ||
                !TryGetPool<C4>(out var p4)) return;
            IComponentPool driver = p0;
            if (p1.Count < driver.Count) driver = p1;
            if (p2.Count < driver.Count) driver = p2;
            if (p3.Count < driver.Count) driver = p3;
            if (p4.Count < driver.Count) driver = p4;
            BeginQuery();
            try
            {
                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    int i0 = i;
                    if (driver != p0 && !p0.TryGetLiveIndex(entity.Index, out i0)) continue;
                    int i1 = i;
                    if (driver != p1 && !p1.TryGetLiveIndex(entity.Index, out i1)) continue;
                    int i2 = i;
                    if (driver != p2 && !p2.TryGetLiveIndex(entity.Index, out i2)) continue;
                    int i3 = i;
                    if (driver != p3 && !p3.TryGetLiveIndex(entity.Index, out i3)) continue;
                    int i4 = i;
                    if (driver != p4 && !p4.TryGetLiveIndex(entity.Index, out i4)) continue;
                    job.Execute(entity, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3), ref p4.RefAt(i4));
                }
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0, C1, C2, C3, C4>(EntityAction<C0, C1, C2, C3, C4> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0, C1, C2, C3, C4>, C0, C1, C2, C3, C4>(new EntityCallbackJob<C0, C1, C2, C3, C4>(action));
        }

        public void ForEach<C0, C1, C2, C3, C4>(ComponentAction<C0, C1, C2, C3, C4> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0, C1, C2, C3, C4>, C0, C1, C2, C3, C4>(new ComponentCallbackJob<C0, C1, C2, C3, C4>(action));
        }

        public void ForEach<Job, C0, C1, C2, C3, C4, C5>(Job job)
            where Job : struct, IJob<C0, C1, C2, C3, C4, C5>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
            where C5 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) ||
                !TryGetPool<C1>(out var p1) ||
                !TryGetPool<C2>(out var p2) ||
                !TryGetPool<C3>(out var p3) ||
                !TryGetPool<C4>(out var p4) ||
                !TryGetPool<C5>(out var p5)) return;
            IComponentPool driver = p0;
            if (p1.Count < driver.Count) driver = p1;
            if (p2.Count < driver.Count) driver = p2;
            if (p3.Count < driver.Count) driver = p3;
            if (p4.Count < driver.Count) driver = p4;
            if (p5.Count < driver.Count) driver = p5;
            BeginQuery();
            try
            {
                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);
                    int i0 = i;
                    if (driver != p0 && !p0.TryGetLiveIndex(entity.Index, out i0)) continue;
                    int i1 = i;
                    if (driver != p1 && !p1.TryGetLiveIndex(entity.Index, out i1)) continue;
                    int i2 = i;
                    if (driver != p2 && !p2.TryGetLiveIndex(entity.Index, out i2)) continue;
                    int i3 = i;
                    if (driver != p3 && !p3.TryGetLiveIndex(entity.Index, out i3)) continue;
                    int i4 = i;
                    if (driver != p4 && !p4.TryGetLiveIndex(entity.Index, out i4)) continue;
                    int i5 = i;
                    if (driver != p5 && !p5.TryGetLiveIndex(entity.Index, out i5)) continue;
                    job.Execute(entity, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3), ref p4.RefAt(i4), ref p5.RefAt(i5));
                }
            }
            finally
            {
                EndQuery();
            }
        }

        public void ForEach<C0, C1, C2, C3, C4, C5>(EntityAction<C0, C1, C2, C3, C4, C5> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
            where C5 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<EntityCallbackJob<C0, C1, C2, C3, C4, C5>, C0, C1, C2, C3, C4, C5>(new EntityCallbackJob<C0, C1, C2, C3, C4, C5>(action));
        }

        public void ForEach<C0, C1, C2, C3, C4, C5>(ComponentAction<C0, C1, C2, C3, C4, C5> action)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
            where C5 : unmanaged, IComponent
        {
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<ComponentCallbackJob<C0, C1, C2, C3, C4, C5>, C0, C1, C2, C3, C4, C5>(new ComponentCallbackJob<C0, C1, C2, C3, C4, C5>(action));
        }

        private bool TryGetPool<T>(out ComponentPool<T> pool) where T : unmanaged, IComponent
        {
            pool = GetPool(TypeInfo<T>.Id) as ComponentPool<T>;
            return pool != null;
        }
    }
}
