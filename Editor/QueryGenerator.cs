#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;

namespace Atom.ECS
{
    // 仅编辑器编译。根据当前脚本的位置定位输出目录，支持移动整个模块。
    public static class QueryGenerator
    {
        private const string Header = "// 由 QueryGenerator 自动生成，请修改模板后重新生成。\nnamespace Atom.ECS\n{\n";

        [MenuItem("Tools/Atom/ECS/生成查询代码")]
        public static void Generate()
        {
            string folder = Path.Combine(Path.GetDirectoryName(Source()), "..", "Runtime", "Filters");
            var world = new StringBuilder(Header + "    public partial class World\n    {\n");
            var jobs = new StringBuilder(Header);
            var callbacks = new[] { new StringBuilder(Header), new StringBuilder(Header) };
            for (int n = 0; n <= 6; n++)
            {
                int[] ids = Enumerable.Range(0, n).ToArray();
                string Join(Func<int, string> format, string separator = ", ") => string.Join(separator, ids.Select(format));
                string types = Join(i => $"C{i}");
                string args = n == 0 ? "" : $"<{types}>";
                string typed = Join(i => $"ref C{i} c{i}");
                string parameters = "Entity entity" + (n == 0 ? "" : ", " + typed);
                string constraints = Join(i => $"\n        where C{i} : struct, IComponent", "");
                string native = Join(i => $"\n            where C{i} : unmanaged, IComponent", "");
                string generic = n == 0 ? "<Job>" : $"<Job, {types}>";
                string bounds = $"\n            where Job : struct, IJob{args}{native}";
                jobs.AppendLine($@"    public interface IJob{args}{constraints}
    {{
        void Execute({parameters});
    }}
");
                world.AppendLine($@"        public void ForEach{generic}(Job job){bounds}
        {{");
                if (n > 0)
                {
                    world.AppendLine("            if (" + Join(i => $"!TryGetPool<C{i}>(out var p{i})", " ||\n                ") + ") return;");
                    if (n > 1)
                    {
                        world.AppendLine("            IComponentPool driver = p0;");
                        foreach (int i in ids.Skip(1))
                            world.AppendLine($"            if (p{i}.Count < driver.Count) driver = p{i};");
                    }
                }
                world.AppendLine(@"            BeginQuery();
            try
            {");
                if (n == 0) world.AppendLine("                foreach (var current in Entities) job.Execute(current);");
                else if (n == 1) world.AppendLine(@"                for (int i = 0; i < p0.Count; i++)
                    job.Execute(p0.GetEntity(i), ref p0.RefAt(i));");
                else
                {
                    world.AppendLine(@"                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);");
                    foreach (int i in ids)
                        world.AppendLine($@"                    int i{i} = i;
                    if (driver != p{i} && !p{i}.TryGetLiveIndex(entity.Index, out i{i})) continue;");
                    world.AppendLine("                    job.Execute(entity, " + Join(i => $"ref p{i}.RefAt(i{i})") + ");");
                    world.AppendLine("                }");
                }
                world.AppendLine(@"            }
            finally
            {
                EndQuery();
            }
        }
");
                if (n == 0) continue;
                for (int mode = 0; mode < 2; mode++)
                {
                    bool withEntity = mode == 0;
                    string job = withEntity ? "EntityCallbackJob" : "ComponentCallbackJob";
                    string action = withEntity ? "EntityAction" : "ComponentAction";
                    string call = (withEntity ? "entity, " : "") + Join(i => $"ref c{i}");
                    callbacks[mode].AppendLine($@"    public delegate void {action}{args}({(withEntity ? parameters : typed)}){native};

    internal readonly struct {job}{args} : IJob{args}{native}
    {{
        private readonly {action}{args} action;
        public {job}({action}{args} action) => this.action = action;
        public void Execute({parameters}) => action({call});
    }}
");
                    world.AppendLine($@"        public void ForEach{args}({action}{args} action){native}
        {{
            if (action == null) throw new System.ArgumentNullException(nameof(action));
            ForEach<{job}{args}, {types}>(new {job}{args}(action));
        }}
");
                }
            }
            world.AppendLine(@"        private bool TryGetPool<T>(out ComponentPool<T> pool) where T : unmanaged, IComponent
        {
            pool = GetPool(TypeInfo<T>.Id) as ComponentPool<T>;
            return pool != null;
        }");
            Save("../World_Query.cs", world.AppendLine("    }"));
            Save("IJob.cs", jobs);
            Save("EntityAction.cs", callbacks[0]);
            Save("ComponentAction.cs", callbacks[1]);
            AssetDatabase.Refresh();

            void Save(string name, StringBuilder content)
            {
                string path = Path.Combine(folder, name);
                string source = content.ToString().TrimEnd().Replace("\r\n", "\n") + "\n}\n";
                if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n", "\n") != source)
                    File.WriteAllText(path, source, new UTF8Encoding(false));
            }
        }

        private static string Source([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
    }
}
#endif
