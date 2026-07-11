namespace Atom.ECS
{
    public partial class World
    {
        internal void Foreach<J>(J job) where J : struct, IJob
        {
            BeginQuery(); try { foreach (var pair in entities) job.Execute(pair.Value); } finally { EndQuery(); }
        }

        internal void Foreach<J, C0>(J job) where J : struct, IJob<C0> where C0 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0)) return;
            BeginQuery(); try { for (var i = 0; i < p0.Count; i++) job.Execute(p0.GetEntity(i), ref p0.RefAt(i)); } finally { EndQuery(); }
        }

        internal void Foreach<J, C0, C1>(J job) where J : struct, IJob<C0, C1> where C0 : unmanaged, IComponent where C1 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) || !TryGetPool<C1>(out var p1)) return;
            // 从更小的池开始枚举，降低稀疏组件组合产生的无效检查次数。
            IComponentPool driver = p0.Count <= p1.Count ? p0 : p1;
            BeginQuery(); try { for (var i = 0; i < driver.Count; i++) { var e = driver.GetEntity(i); if (p0.TryGetIndex(e, out var i0) && p1.TryGetIndex(e, out var i1)) job.Execute(e, ref p0.RefAt(i0), ref p1.RefAt(i1)); } } finally { EndQuery(); }
        }

        internal void Foreach<J, C0, C1, C2>(J job) where J : struct, IJob<C0, C1, C2> where C0 : unmanaged, IComponent where C1 : unmanaged, IComponent where C2 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) || !TryGetPool<C1>(out var p1) || !TryGetPool<C2>(out var p2)) return;
            IComponentPool driver = Smallest(p0, p1, p2);
            BeginQuery(); try { for (var i = 0; i < driver.Count; i++) { var e = driver.GetEntity(i); if (p0.TryGetIndex(e, out var i0) && p1.TryGetIndex(e, out var i1) && p2.TryGetIndex(e, out var i2)) job.Execute(e, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2)); } } finally { EndQuery(); }
        }

        internal void Foreach<J, C0, C1, C2, C3>(J job) where J : struct, IJob<C0, C1, C2, C3> where C0 : unmanaged, IComponent where C1 : unmanaged, IComponent where C2 : unmanaged, IComponent where C3 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) || !TryGetPool<C1>(out var p1) || !TryGetPool<C2>(out var p2) || !TryGetPool<C3>(out var p3)) return;
            IComponentPool driver = Smallest(p0, p1, p2, p3);
            BeginQuery(); try { for (var i = 0; i < driver.Count; i++) { var e = driver.GetEntity(i); if (p0.TryGetIndex(e, out var i0) && p1.TryGetIndex(e, out var i1) && p2.TryGetIndex(e, out var i2) && p3.TryGetIndex(e, out var i3)) job.Execute(e, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3)); } } finally { EndQuery(); }
        }

        internal void Foreach<J, C0, C1, C2, C3, C4>(J job) where J : struct, IJob<C0, C1, C2, C3, C4> where C0 : unmanaged, IComponent where C1 : unmanaged, IComponent where C2 : unmanaged, IComponent where C3 : unmanaged, IComponent where C4 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) || !TryGetPool<C1>(out var p1) || !TryGetPool<C2>(out var p2) || !TryGetPool<C3>(out var p3) || !TryGetPool<C4>(out var p4)) return;
            IComponentPool driver = Smallest(p0, p1, p2, p3, p4);
            BeginQuery(); try { for (var i = 0; i < driver.Count; i++) { var e = driver.GetEntity(i); if (p0.TryGetIndex(e, out var i0) && p1.TryGetIndex(e, out var i1) && p2.TryGetIndex(e, out var i2) && p3.TryGetIndex(e, out var i3) && p4.TryGetIndex(e, out var i4)) job.Execute(e, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3), ref p4.RefAt(i4)); } } finally { EndQuery(); }
        }

        internal void Foreach<J, C0, C1, C2, C3, C4, C5>(J job) where J : struct, IJob<C0, C1, C2, C3, C4, C5> where C0 : unmanaged, IComponent where C1 : unmanaged, IComponent where C2 : unmanaged, IComponent where C3 : unmanaged, IComponent where C4 : unmanaged, IComponent where C5 : unmanaged, IComponent
        {
            if (!TryGetPool<C0>(out var p0) || !TryGetPool<C1>(out var p1) || !TryGetPool<C2>(out var p2) || !TryGetPool<C3>(out var p3) || !TryGetPool<C4>(out var p4) || !TryGetPool<C5>(out var p5)) return;
            IComponentPool driver = Smallest(p0, p1, p2, p3, p4, p5);
            BeginQuery(); try { for (var i = 0; i < driver.Count; i++) { var e = driver.GetEntity(i); if (p0.TryGetIndex(e, out var i0) && p1.TryGetIndex(e, out var i1) && p2.TryGetIndex(e, out var i2) && p3.TryGetIndex(e, out var i3) && p4.TryGetIndex(e, out var i4) && p5.TryGetIndex(e, out var i5)) job.Execute(e, ref p0.RefAt(i0), ref p1.RefAt(i1), ref p2.RefAt(i2), ref p3.RefAt(i3), ref p4.RefAt(i4), ref p5.RefAt(i5)); } } finally { EndQuery(); }
        }

        private static IComponentPool Smallest(IComponentPool a, IComponentPool b, IComponentPool c)
        {
            var result = a; if (b.Count < result.Count) result = b; if (c.Count < result.Count) result = c; return result;
        }
        private static IComponentPool Smallest(IComponentPool a, IComponentPool b, IComponentPool c, IComponentPool d)
        {
            var result = Smallest(a, b, c); if (d.Count < result.Count) result = d; return result;
        }
        private static IComponentPool Smallest(IComponentPool a, IComponentPool b, IComponentPool c, IComponentPool d, IComponentPool e)
        {
            var result = Smallest(a, b, c, d); if (e.Count < result.Count) result = e; return result;
        }
        private static IComponentPool Smallest(IComponentPool a, IComponentPool b, IComponentPool c, IComponentPool d, IComponentPool e, IComponentPool f)
        {
            var result = Smallest(a, b, c, d, e); if (f.Count < result.Count) result = f; return result;
        }

        private bool TryGetPool<T>(out ComponentPool<T> pool) where T : unmanaged, IComponent
        {
            if (componentPools.TryGetValue(TypeInfo<T>.Id, out var value)) { pool = (ComponentPool<T>)value; return true; }
            pool = null; return false;
        }
    }
}
