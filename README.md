# Atom.ECS

核心面向 .NET Standard 2.1，使用 C# 9 和标准库，运行时无需 Unity、Atom.Lib 或第三方包。每个 World 自动创建一个 Singleton。系统按添加顺序执行，World.ForEach 在当前线程同步调用。

业务系统直接实现 `ISystem.Execute()`，按需在业务层判断是否运行。`Systems` 禁止继承，通过 `Add` 组合系统，按添加顺序执行，异常默认向上传播。`Clear()` 递归清空嵌套组，当前回调返回后停止已清空组的后续调度。其他增删操作请放在调度之外。

## 独立构建

在本仓库根目录执行以下命令。独立验证程序使用 .NET 10 SDK，核心库可以由支持 .NET Standard 2.1 的宿主引用。

~~~sh
dotnet build DotNet~/Atom.ECS.csproj -c Release
dotnet run --project DotNet~/Tests -c Release
dotnet pack DotNet~/Atom.ECS.csproj -c Release
~~~

业务项目可通过 ProjectReference 引用 DotNet~/Atom.ECS.csproj，或从 DotNet~/bin/Release 安装本地 NuGet 包。仅复制源码时保留 Runtime 和 DotNet~ 的相对路径，打包时同时保留 README.md 和 LICENSE。Unity 会忽略以波浪号结尾的目录。

- Runtime 中的 Atom.ECS.asmdef 禁用引擎引用，与 .NET 项目共用同一份核心源码。
- Atom.ECS.Unity 包含 Modules 中的 Unity 变换组件、预设转换和 Example 示例。使用这些组件的 Unity 自定义程序集需要同时引用 Atom.ECS 和 Atom.ECS.Unity。Editor 中的查询生成器仅供编辑器使用。
- 每个 World 由单一线程读写。不同线程可以分别创建、运行和释放各自的 World。注册表提供 AllWorlds 快照，不能据此跨线程读写其他线程的 World。统一释放前先停止所有工作线程，含 Unity API 的回调仍遵守 Unity 线程约束。
- 实体和组件保存在托管数组中。组件池按每页 256 个槽位分配稀疏索引，删除后保留容量供复用。首次创建、扩容或首次访问索引页会分配内存。

## 定义组件和查询

```csharp
using Atom.ECS;

public struct Health : IComponent { public int Value; }
public struct Dead : IComponent { }
public struct Name : IManagedComponent<string>
{
    public Entity Owner { get; set; }
}
```

组件必须是无托管字段的结构体。首次使用时按类型注册，支持封闭泛型，最多容纳 1022 种组件和 Entity。类型编号与首次访问顺序有关，仅在当前进程内有效，不可写入存档或网络协议。已移除原生容器的大小和对齐元数据。

```csharp
using var world = new World();
var actor = world.CreateEntity();
actor.SetComponent(new Health { Value = 1 });
actor.SetComponent(new Name(), "Luca");
string name = actor.GetRefValue<Name, string>();
var commands = world.CreateCommandBuffer();
world.ForEach((Entity e, ref Health health) =>
{
    if (--health.Value <= 0) commands.SetComponent(e, new Dead());
});
commands.Playback();
```

- 托管组件必须通过附带引用的重载写入。通过 SetRefValue 更新关联对象。移除组件、销毁实体或释放 World 会清除关联，调用方负责对象本身的资源释放。
- 泛型查询支持 1～6 种组件。回调可按需携带 Entity，也可以直接传入结构体 Job，例如 `world.ForEach<MoveJob, Position, Velocity>(job)`。动态查询用 world.Query().WithAll<Health>().Without<Dead>().ForEach(action)，WithAny 表示任意命中。建议缓存构建器，修改条件前调用 Reset()，不要在回调内重置正在执行的构建器。
- ref 直接指向组件池元素。同一类型的组件增删、交换删除或 World 释放后必须重新获取引用。不要跨帧缓存。调用事件、状态处理器或技能回调前，先取出需要的值。回调结束后重新检查实体和组件，写入前再取 ref。

## 实体身份与回收

Entity 由 WorldId、Index、Generation 组成，占 12 字节。默认值 Entity.Empty 无效。每个 World 的首个实体是 Singleton，槽位 0 有效，第一代从 1 开始。WorldId 在当前运行期不复用。

- 跨帧引用、命中去重和托管组件 Owner 都保存完整 Entity。Index 仅用于定位，不能代表创建顺序。收到外部标识时先匹配 WorldId，再用 `world.TryGetEntity(index, generation, out var entity)` 精确解析。
- 删除时将稠密数组末尾元素搬到空位，修正映射并递增代际。移除通知完成后才将槽位放回 FIFO 队列，代际达到 uint.MaxValue 后永久退役。过期句柄、延迟命令和托管组件副本均不能操作复用槽位的新实体。
- `World.Entities` 和 `world.GetEntities<T>()` 返回借用的 `ReadOnlySpan<Entity>`，结构变更后重新获取。需要独立快照时用 `CopyAllEntities` 或 `CopyEntities<T>` 写入可复用的 `List<Entity>`。遍历顺序不稳定。
- 调试器支持按 Index 或 Index:Generation 搜索。控制台销毁命令需要三个参数，例如 DestroyEntity 1 5 2。实体标识仅在当前运行期有效。

## 结构变更与生命周期

查询期间允许修改已有组件。直接创建实体、添加或移除组件、释放 World、回放命令会抛出异常。直接调用 DestroyEntity 会推迟到最外层查询退出，回调抛异常时也会执行。回调内需要创建实体时，先收集需要的数据，退出查询后再创建。

命令缓冲区绑定单个 World。记录 SetComponent、RemoveComponent 或 DestroyEntity，查询结束后显式 Playback()。命令按顺序执行，跳过已销毁实体。回放中断时保留已生效的改动，清空剩余命令并向上传递异常。Clear() 放弃未回放命令。可跨帧复用缓冲区，World 释放前应回放或清空。

组件监听器实现 OnComponentOperation，操作类型为 ComponentOperation.Added、Changed 和 Removed。销毁通知 OnDestroyEntity 发生在移除前。销毁触发的组件移除通知在实体失效后发出。World 释放后 IsValid、HasComponent、TryGetComponent 返回 false。派生类应在释放业务资源前调用 EnsureCanDispose()。

## 日志与验证

通过构造函数注入 Atom.ECS.IEcsLogger，例如 `new World(logger)`。每个 World 保留自己的只读 Logger，未传入时静默运行，日志对象由调用方管理。项目入口 GameNode 从启动模块取得 IEcsLogger 并传给 GameWorld，独立示例注入 SampleLogger。Debug 和开发构建记录组件数量和 World 生命周期，日志前缀统一为 [Atom.ECS]。组件访问和查询循环不写日志。

修改 QueryGenerator 后执行 Unity 菜单 Tools/Atom/ECS/生成查询代码，提交生成的四个源码文件。生成器按组件数量生成通用重载，运行时由 QueryBuilder 解析条件并匹配实体。Player 不依赖生成器。项目 EditMode 测试选择 AtomEcsTests，性能测试选择 AtomEcsBenchmarks。后者记录 1 万和 10 万实体的计时及当前线程托管分配。

## 纯 .NET 存储重构的验证

Unity 6000.3.22f1，Windows 编辑器 EditMode，启用图形设备。10 万实体全部命中时的查询耗时中位数如下，单位为毫秒。两组基准均使用代际句柄。

| 操作 | Unity Native 容器 | 托管数组与分页索引 |
|---|---:|---:|
| 单组件 | 0.7274 | 0.1352 |
| 双组件 | 2.1738 | 0.7157 |
| 六组件 | 7.9271 | 2.3018 |
| 随机增删 | 22.1195 | 10.6705 |
| 命令记录与回放 | 8.2640 | 6.7852 |

当前 Unity 编辑器的线程分配计数器在首次扩容时也返回零，因此下方历史记录中的 0 B 无法证明零分配。独立 .NET 测试单独验证 10 万实体预热后创建和销毁的当前线程分配。以上编辑器耗时不代表 IL2CPP 或服务器性能。

## 代际重构前的历史性能基线

Unity 6000.3.22f1，Windows 编辑器 EditMode，批处理关闭图形设备。查询预热一次后取 7 次中位数，随机增删取 3 次中位数。重建只计销毁完成后的创建循环，每组单次采样。单位为毫秒。

| 操作 | 1 万优化前 | 1 万优化后 | 10 万优化前 | 10 万优化后 |
|---|---:|---:|---:|---:|
| 批量销毁后重建 | 75.5032 | 0.2363 | 7477.4618 | 2.4252 |
| 单组件 | 0.0708 | 0.0699 | 0.7074 | 0.7089 |
| 双组件，10% 命中 | 0.0372 | 0.0258 | 0.3707 | 0.2609 |
| 双组件，全部命中 | 0.3694 | 0.2513 | 3.7469 | 2.5518 |
| 六组件，10% 命中 | 0.1101 | 0.0964 | 1.1514 | 0.9798 |
| 六组件，全部命中 | 1.1355 | 1.0024 | 12.1864 | 10.4054 |
| 随机移除并添加组件 | 2.3354 | 2.2468 | 34.4423 | 34.0767 |
| 命令记录与回放 | — | 1.1742 | — | 11.7439 |

以上来自同机两次无图形基准，后续复用销毁通知列表和补充日志诊断后另行运行了带图形的回归测试。预热后各查询和命令记录与回放的当前线程托管分配均为 0 B。计数使用 GC.GetAllocatedBytesForCurrentThread，未计入原生内存、其他线程和首次初始化。实际 Player 性能需要在目标设备复测。

## 历史基线 · Index + Generation 性能对比

Unity 6000.3.22f1，Windows 编辑器 EditMode，启用图形设备。同机对比重构前后 10 万次操作的耗时中位数，单位为毫秒。组件查询按 10 万实体全部命中计。上节历史基线的图形配置不同，请在本表内比较。

| 操作 | 重构前 | 重构后 |
|---|---:|---:|
| 复用创建 | 2.3478 | 1.7768 |
| 销毁 | 7.8598 | 5.6809 |
| 有效性检查 | 1.3670 | 0.6218 |
| 托管引用读取 | 3.4432 | 3.5670 |
| 单组件查询 | 0.7490 | 0.7274 |
| 双组件查询 | 2.5822 | 2.1738 |
| 六组件查询 | 10.1307 | 7.9271 |
| 添加组件 | 6.8736 | 5.8958 |
| 覆盖组件 | 4.7652 | 3.7810 |
| 命令回放 | 9.5593 | 8.2640 |

本轮托管引用读取耗时增加约 3.6%。表中操作预热后当前线程的托管分配均为 0 B。回收测试累计创建并销毁 100 万个实体，同时存活的普通实体最多 1000 个，含 Singleton 的最高槽位索引为 1000。

Entity 从 8 字节增至 12 字节，组件池中每个实体句柄增加 4 字节。10 万实体时，用 NativeParallelHashMap<uint, ulong> 模拟旧映射表测得约 3,212,576 B，新 World 存活时约 2,688,520 B，回收后含空闲队列约 3,109,928 B。数据取自 Profiler.GetTotalAllocatedMemoryLong 的全局分配增量，采样对象和范围不同，不能据此推断整个游戏的内存变化。Player 性能需在目标设备复测。
