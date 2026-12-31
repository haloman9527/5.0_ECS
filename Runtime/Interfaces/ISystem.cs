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
    /// ECS 系统执行接口。
    /// </summary>
    public interface ISystem
    {
        /// <summary>执行一次系统逻辑。</summary>
        void Execute();
    }
}
