using System.Diagnostics;
using UnityEngine;

namespace Atom.ECS.Examples
{
    /// <summary>
    /// 可直接在 Example.unity 中运行的 ECS 示例。
    /// </summary>
    public sealed class EcsRuntimeSample : MonoBehaviour
    {
        [SerializeField] private int entityCount = 10000;
        [SerializeField] private int testFrameCount = 120;

        private World world;
        private Query query;
        private Entity sampleEntity;
        private int executedFrameCount;
        private float elapsedTime;
        private long totalElapsedTicks;

        private void Start()
        {
            world = new World();
            query = new Query(world);
            CreateTestEntities();
            UnityEngine.Debug.Log($"[Atom.ECS Sample] Created {entityCount} entities.");
        }

        private void Update()
        {
            if (world == null || executedFrameCount >= testFrameCount)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            var stopwatch = Stopwatch.StartNew();
            query.ForeachWithJob<MoveJob, PositionComponent, VelocityComponent>(new MoveJob(deltaTime));
            stopwatch.Stop();

            elapsedTime += deltaTime;
            totalElapsedTicks += stopwatch.ElapsedTicks;
            executedFrameCount++;

            if (executedFrameCount == testFrameCount)
            {
                ReportResult();
            }
        }

        private void OnDestroy()
        {
            if (world != null)
            {
                world.Dispose();
                world = null;
            }
        }

        /// <summary>
        /// 批量创建 Position 与 Velocity 组件，并保存一个实体用于验证。
        /// </summary>
        private void CreateTestEntities()
        {
            for (var i = 0; i < entityCount; i++)
            {
                var entity = world.CreateEntity();
                entity.SetComponent(new PositionComponent());
                entity.SetComponent(new VelocityComponent
                {
                    value = Vector3.right
                });

                if (i == 0)
                {
                    sampleEntity = entity;
                }
            }
        }

        /// <summary>
        /// 校验组件池数量与位置更新结果，并输出平均查询耗时。
        /// </summary>
        private void ReportResult()
        {
            var positionPoolCount = world.Count<PositionComponent>();
            var position = sampleEntity.GetComponent<PositionComponent>();
            var expectedX = elapsedTime;
            var isPositionValid = Mathf.Abs(position.value.x - expectedX) < 0.001f;
            var averageMilliseconds = totalElapsedTicks * 1000.0 / Stopwatch.Frequency / testFrameCount;

            UnityEngine.Debug.Log(
                $"[Atom.ECS Sample] Completed. Entities={positionPoolCount}, " +
                $"PositionValid={isPositionValid}, AverageQuery={averageMilliseconds:F4} ms/frame.");
        }

        /// <summary>
        /// 使用 struct Job 与 ref 组件访问的无托管分配移动系统。
        /// </summary>
        private struct MoveJob : IJob<PositionComponent, VelocityComponent>
        {
            private readonly float deltaTime;

            public MoveJob(float deltaTime)
            {
                this.deltaTime = deltaTime;
            }

            public void Execute(Entity entity, ref PositionComponent position, ref VelocityComponent velocity)
            {
                position.value += velocity.value * deltaTime;
            }
        }

        private struct VelocityComponent : IComponent
        {
            public Vector3 value;
        }
    }
}
