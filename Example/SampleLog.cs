namespace Atom.ECS.Examples
{
    internal static class SampleLog
    {
        internal static void Write(object value, bool info = false)
        {
            var message = $"[Atom.ECS] {value}";
            if (!Log.IsConfigured) UnityEngine.Debug.unityLogger.Log(message);
            else if (info) Log.Info(message);
            else Log.Debug(message);
        }
    }
}
