namespace Atom.ECS.Examples
{
    // 独立示例直接适配 Unity 控制台，不修改宿主日志配置。
    internal sealed class SampleLogger : Atom.ILogger
    {
        public void Trace(string msg) => UnityEngine.Debug.Log(msg);
        public void Debug(string msg) => UnityEngine.Debug.Log(msg);
        public void Info(string msg) => UnityEngine.Debug.Log(msg);
        public void Warning(string msg) => UnityEngine.Debug.LogWarning(msg);
        public void Error(string msg) => UnityEngine.Debug.LogError(msg);
        public void Error(System.Exception e) => UnityEngine.Debug.LogException(e);
    }
}
