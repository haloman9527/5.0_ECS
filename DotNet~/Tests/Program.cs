using Atom.ECS;

Run(nameof(AssemblyBoundary), AssemblyBoundary);
Run(nameof(SystemGroups), SystemGroups);
Run(nameof(SparsePages), SparsePages);
Run(nameof(RecycledHandles), RecycledHandles);
Run(nameof(QueryGuard), QueryGuard);
Run(nameof(ComponentTypes), ComponentTypes);
Run(nameof(IndependentWorlds), IndependentWorlds);
Run(nameof(ReuseAllocations), ReuseAllocations);

static void Run(string name, Action test)
{
    test();
    Console.WriteLine($"通过 {name}");
}

static void SystemGroups()
{
    Check(typeof(Systems).IsSealed, "系统组必须禁止继承");
    Check(typeof(ISystem).GetMethods().Length == 1, "系统接口仅保留 Execute");
    var root = new Systems();
    var calls = new List<int>();
    var child = new Systems()
        .Add(new CallbackSystem(() => calls.Add(1)))
        .Add(new CallbackSystem(root.Clear))
        .Add(new CallbackSystem(() => calls.Add(2)));
    root.Add(child).Add(new CallbackSystem(() => calls.Add(3)));
    root.Execute();
    root.Execute();
    child.Execute();
    Check(calls.SequenceEqual(new[] { 1 }), "清空嵌套组后不应执行剩余系统");
    root.Add(new CallbackSystem(() => calls.Add(4))).Execute();
    Check(calls.SequenceEqual(new[] { 1, 4 }), "清空后应允许重新构建系统组");
}

static void ReuseAllocations()
{
    using var world = new World();
    var entities = new Entity[100000];
    void Cycle()
    {
        for (int i = 0; i < entities.Length; i++) entities[i] = world.CreateEntity();
        foreach (var entity in entities) world.DestroyEntity(entity);
    }
    long start = GC.GetAllocatedBytesForCurrentThread();
    Cycle();
    long growth = GC.GetAllocatedBytesForCurrentThread() - start;
    Cycle();
    start = GC.GetAllocatedBytesForCurrentThread();
    Cycle();
    long reuse = GC.GetAllocatedBytesForCurrentThread() - start;
    Console.WriteLine($"100000 个实体首次创建并销毁分配 {growth} B，预热后复用分配 {reuse} B");
    Check(growth > 0 && reuse == 0, "复用时发生额外分配或计数器不可用");
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void AssemblyBoundary()
{
    var references = typeof(World).Assembly.GetReferencedAssemblies();
    foreach (var reference in references)
        Check(reference.Name == "netstandard" || reference.Name?.StartsWith("System.", StringComparison.Ordinal) == true, reference.FullName);
}

static void SparsePages()
{
    using var world = new World();
    var all = new List<Entity>();
    var selected = new List<Entity>();
    Check(world.GetEntities<Health>().IsEmpty, "未建池应返回空视图");
    for (int i = 1; i <= 65537; i++)
    {
        var entity = world.CreateEntity();
        if (i > 260 && i < 65535) continue;
        entity.SetComponent(new Health { Value = i });
        selected.Add(entity);
    }
    world.CopyAllEntities(all);
    Check(all.Count == 65538 && !all[32768].HasComponent<Health>(), "空白页错误命中");
    var snapshot = new List<Entity> { world.Singleton };
    world.CopyEntities<Health>(snapshot);
    Check(snapshot.SequenceEqual(selected), "组件快照不完整");
    all[255].RemoveComponent<Health>();
    world.DestroyEntity(all[256]);
    Check(world.GetEntities<Health>().Length == snapshot.Count - 2, "跨页删除数量错误");
    foreach (var e in world.GetEntities<Health>())
        Check(e.GetComponent<Health>().Value == e.Index, "交换删除后索引错位");
    Check(snapshot.Count == selected.Count && all.Count == 65538, "快照受到结构变更影响");
}

static void RecycledHandles()
{
    using var world = new World();
    var old = world.CreateEntity();
    old.SetComponent(new Name(), "old");
    var copy = old.GetComponent<Name>();
    var commands = world.CreateCommandBuffer();
    commands.SetComponent(old, new Health());
    commands.DestroyEntity(old);
    world.DestroyEntity(old);
    var current = world.CreateEntity();
    current.SetComponent(new Name(), "new");
    commands.Playback();
    Check(current.Index == old.Index && current.Generation != old.Generation, "回收代际错误");
    Check(current.IsValid() && !old.IsValid() && !current.HasComponent<Health>(), "过期命令污染新实体");
    Check(copy.GetRefValue<Name, string>() == null && current.GetRefValue<Name, string>() == "new", "托管副本跨代可见");
}

static void QueryGuard()
{
    using var world = new World();
    var e = world.CreateEntity();
    e.SetComponent(new Health());
    e.SetComponent(new Tag());
    int visits = 0;
    world.ForEach((Entity target, ref Health hp, ref Tag tag) =>
    {
        hp.Value++;
        bool rejected = false;
        try { world.CreateEntity(); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "查询期间允许了结构变更");
        world.Query().WithAll(typeof(Health)).ForEach(entity => { visits++; world.DestroyEntity(entity); });
        Check(target.IsValid() && target.RefComponent<Health>().Value == 1, "嵌套查询提前销毁");
    });
    Check(visits == 1 && !e.IsValid(), "查询退出未执行销毁");
}

static void ComponentTypes()
{
    Check(TypeManager.GetTypeId(typeof(Invalid)) == 0, "含托管字段的结构体不能注册");
    Check(TypeManager.GetTypeId(typeof(Generic<>)) == 0, "开放泛型不能注册");
    using var world = new World();
    world.Singleton.SetComponent(new Generic<int> { Value = 42 });
    Check(world.Singleton.GetComponent<Generic<int>>().Value == 42, "封闭泛型注册失败");
}

static void IndependentWorlds()
{
    var ids = new int[256];
    Parallel.For(0, ids.Length, i =>
    {
        using var world = new World();
        ids[i] = world.Id;
        for (int j = 0; j < 128; j++)
        {
            var e = world.CreateEntity();
            e.SetComponent(new Generic<long> { Value = i });
            Check(e.World == world && e.GetComponent<Generic<long>>().Value == i, "并行 World 数据串扰");
            world.DestroyEntity(e);
        }
    });
    Check(ids.Distinct().Count() == ids.Length && ids.All(id => World.GetWorld(id) == null), "World 注册表未隔离或未清理");
}

struct Health : IComponent { public int Value; }
struct Tag : IComponent { }
struct Name : IManagedComponent<string> { public Entity Owner { get; set; } }
struct Generic<T> : IComponent where T : unmanaged { public T Value; }
struct Invalid : IComponent { public string Value { get; set; } }

sealed class CallbackSystem : ISystem
{
    private readonly Action callback;
    public CallbackSystem(Action callback) => this.callback = callback;
    public void Execute() => callback();
}
