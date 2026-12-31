namespace Atom.ECS
{
    // 宿主提供日志实现，核心不依赖具体引擎或日志框架。
    public interface IEcsLogger
    {
        void Debug(string message);
        void Info(string message);
    }
}
