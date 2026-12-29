// 由 QueryGenerator 自动生成，请修改模板后重新生成。
namespace Atom.ECS
{
    public interface IJob
    {
        void Execute(Entity entity);
    }

    public interface IJob<C0>
        where C0 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0);
    }

    public interface IJob<C0, C1>
        where C0 : struct, IComponent
        where C1 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0, ref C1 c1);
    }

    public interface IJob<C0, C1, C2>
        where C0 : struct, IComponent
        where C1 : struct, IComponent
        where C2 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2);
    }

    public interface IJob<C0, C1, C2, C3>
        where C0 : struct, IComponent
        where C1 : struct, IComponent
        where C2 : struct, IComponent
        where C3 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3);
    }

    public interface IJob<C0, C1, C2, C3, C4>
        where C0 : struct, IComponent
        where C1 : struct, IComponent
        where C2 : struct, IComponent
        where C3 : struct, IComponent
        where C4 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4);
    }

    public interface IJob<C0, C1, C2, C3, C4, C5>
        where C0 : struct, IComponent
        where C1 : struct, IComponent
        where C2 : struct, IComponent
        where C3 : struct, IComponent
        where C4 : struct, IComponent
        where C5 : struct, IComponent
    {
        void Execute(Entity entity, ref C0 c0, ref C1 c1, ref C2 c2, ref C3 c3, ref C4 c4, ref C5 c5);
    }
}
