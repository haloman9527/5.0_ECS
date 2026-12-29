// 由 QueryGenerator 自动生成，请修改模板后重新生成。
namespace Atom.ECS
{
    public delegate void ComponentAction<C0>(ref C0 c0)
            where C0 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0> : IJob<C0>
            where C0 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0> action;
        public ComponentCallbackJob(ComponentAction<C0> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0) => action(ref c0);
    }

    public delegate void ComponentAction<C0, C1>(ref C0 c0, ref C1 c1)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0, C1> : IJob<C0, C1>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0, C1> action;
        public ComponentCallbackJob(ComponentAction<C0, C1> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0, ref C1 c1) => action(ref c0, ref c1);
    }

    public delegate void ComponentAction<C0, C1, C2>(ref C0 c0, ref C1 c1, ref C2 c2)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0, C1, C2> : IJob<C0, C1, C2>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0, C1, C2> action;
        public ComponentCallbackJob(ComponentAction<C0, C1, C2> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2) => action(ref c0, ref c1, ref c2);
    }

    public delegate void ComponentAction<C0, C1, C2, C3>(ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0, C1, C2, C3> : IJob<C0, C1, C2, C3>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0, C1, C2, C3> action;
        public ComponentCallbackJob(ComponentAction<C0, C1, C2, C3> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3) => action(ref c0, ref c1, ref c2, ref c3);
    }

    public delegate void ComponentAction<C0, C1, C2, C3, C4>(ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0, C1, C2, C3, C4> : IJob<C0, C1, C2, C3, C4>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0, C1, C2, C3, C4> action;
        public ComponentCallbackJob(ComponentAction<C0, C1, C2, C3, C4> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4) => action(ref c0, ref c1, ref c2, ref c3, ref c4);
    }

    public delegate void ComponentAction<C0, C1, C2, C3, C4, C5>(ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4, ref C5 c5)
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
            where C5 : unmanaged, IComponent;

    internal readonly struct ComponentCallbackJob<C0, C1, C2, C3, C4, C5> : IJob<C0, C1, C2, C3, C4, C5>
            where C0 : unmanaged, IComponent
            where C1 : unmanaged, IComponent
            where C2 : unmanaged, IComponent
            where C3 : unmanaged, IComponent
            where C4 : unmanaged, IComponent
            where C5 : unmanaged, IComponent
    {
        private readonly ComponentAction<C0, C1, C2, C3, C4, C5> action;
        public ComponentCallbackJob(ComponentAction<C0, C1, C2, C3, C4, C5> action) => this.action = action;
        public void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4, ref C5 c5) => action(ref c0, ref c1, ref c2, ref c3, ref c4, ref c5);
    }
}
