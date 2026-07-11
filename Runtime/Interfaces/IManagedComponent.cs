#region 注 释

/***
 *
 *  Title:
 *
 *  Description:
 *
 *  Date:
 *  Version:
 *  Writer: 半只龙虾人
 *  Github: https://github.com/haloman9527
 *  Blog: https://www.haloman.net/
 *
 */

#endregion

namespace Atom.ECS
{
    
    /// <summary>
    /// 带托管引用的组件标记接口。组件本体只保存所属 World 与 Entity 标识，引用值存于 ECSReferences。
    /// </summary>
    public interface IManagedComponent : IComponent
    {
        /// <summary>所属 World 的标识。</summary>
        int WorldId { get; set; }

        /// <summary>所属 Entity 的标识。</summary>
        uint EntityId { get; set; }
    }

    /// <summary>
    /// 声明组件关联的托管引用类型。
    /// </summary>
    public interface IManagedComponent<V> : IManagedComponent where V : class
    {
    }
}
