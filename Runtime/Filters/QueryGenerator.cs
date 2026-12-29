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
            string folder = Path.GetDirectoryName(Source());
            var world = new StringBuilder(Header + "    public partial class World\n    {\n");
            var jobs = new StringBuilder(Header);
            var api = new StringBuilder("    public partial struct Query\n    {\n");
            var wrappers = new[] { new StringBuilder(Header), new StringBuilder(Header) };
            var methods = new[] { new StringBuilder(api.ToString()), new StringBuilder(api.ToString()) };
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
                api.AppendLine($@"        public void ForeachWithJob{generic}(Job job){bounds}
            => world.Foreach{generic}(job);
");
                world.AppendLine($@"        internal void Foreach{generic}(Job job){bounds}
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
                if (n == 0) world.AppendLine("                foreach (var pair in entities) job.Execute(pair.Value);");
                else if (n == 1) world.AppendLine(@"                for (int i = 0; i < p0.Count; i++)
                    job.Execute(p0.GetEntity(i), ref p0.RefAt(i));");
                else
                {
                    world.AppendLine(@"                for (int i = 0; i < driver.Count; i++)
                {
                    var entity = driver.GetEntity(i);");
                    foreach (int i in ids)
                        world.AppendLine($@"                    int i{i} = i;
                    if (driver != p{i} && !p{i}.TryGetIndex(entity, out i{i})) continue;");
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
                    string job = withEntity ? "ForeachJob" : "ForeachWithoutEntityJob";
                    string method = withEntity ? "ForeachWithEntity" : "ForeachWithoutEntity";
                    string signature = $"{args}({job}{args}.JobAction action){native}";
                    string call = (withEntity ? "entity, " : "") + Join(i => $"ref c{i}");
                    wrappers[mode].AppendLine($@"    public struct {job}{args} : IJob{args}{constraints}
    {{
        public delegate void JobAction({(withEntity ? parameters : typed)});
        private readonly JobAction action;
        public {job}(JobAction action) => this.action = action;
        public void Execute({parameters}) => action({call});
    }}
");
                    methods[mode].AppendLine($@"        public void {method}{signature}
            => ForeachWithJob<{job}{args}, {types}>(new {job}{args}(action));
");
                    if (!withEntity && n > 1)
                        methods[mode].AppendLine($@"        [System.Obsolete(""无实体参数的回调请使用 ForeachWithoutEntity。"")]
        public void ForeachWithEntity{signature}
            => ForeachWithoutEntity{args}(action);
");
                }
            }
            world.AppendLine(@"        private bool TryGetPool<T>(out ComponentPool<T> pool) where T : unmanaged, IComponent
        {
            pool = GetPool(TypeInfo<T>.Id) as ComponentPool<T>;
            return pool != null;
        }");
            Save("../World_Query.cs", world);
            Save("Filter_ForeachWithJob.cs", jobs.Append(api));
            Save("Filter_ForeachWithEntity.cs", wrappers[0].Append(methods[0]));
            Save("Filter_ForeachWithoutEntity.cs", wrappers[1].Append(methods[1]));
            AssetDatabase.Refresh();

            void Save(string name, StringBuilder content)
            {
                string path = Path.Combine(folder, name);
                string source = content.ToString().TrimEnd().Replace("\r\n", "\n") + "\n    }\n}\n";
                if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n", "\n") != source)
                    File.WriteAllText(path, source, new UTF8Encoding(false));
            }
        }

        private static string Source([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
    }
}
#endif
