
namespace Atom.ECS
{
    public enum ComponentOpoeration
    {
        Added,
        Changed,
        Remove,
    }
    
    /// <summary>
    /// 监听 World 中实体与组件的结构变化。
    /// </summary>
    public interface IWorldOperationListener
    {
        /// <summary>实体创建后调用。</summary>
        void OnCreateEntity(World world, Entity entity);

        /// <summary>实体销毁前调用。</summary>
        void OnDestroyEntity(World world, Entity entity);
        
        /// <summary>组件添加、覆盖或移除时调用。</summary>
        void OnComponentOperate(World world, Entity entity, TypeInfo componentType, ComponentOpoeration componentOpoeration);

        /// <summary>World 释放时调用。</summary>
        void OnWorldDispose(World world);
    }
}
