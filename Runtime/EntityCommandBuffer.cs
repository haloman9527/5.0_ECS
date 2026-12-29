using System;
using System.Collections.Generic;

namespace Atom.ECS
{
    public partial class World
    {
        public EntityCommandBuffer CreateCommandBuffer()
        {
            ThrowIfDisposed();
            return new EntityCommandBuffer(this);
        }
    }

    // 命令序列只保存目标和下标，组件按类型存放，回放时无需装箱。
    public sealed class EntityCommandBuffer
    {
        private interface IBatch
        {
            void Apply(World world, Entity entity, int index);
            void Clear();
        }

        private sealed class Values<T> : IBatch where T : unmanaged, IComponent
        {
            public readonly List<T> Items = new List<T>();
            public void Apply(World world, Entity entity, int index) => world.SetComponent(entity, Items[index]);
            public void Clear() => Items.Clear();
        }

        private sealed class Managed<T, V> : IBatch where T : unmanaged, IManagedComponent<V> where V : class
        {
            public readonly List<(T component, V value)> Items = new List<(T, V)>();
            public void Apply(World world, Entity entity, int index)
            {
                var item = Items[index];
                world.SetComponent(entity, item.component, item.value);
            }
            public void Clear() => Items.Clear();
        }

        private sealed class Remove<T> : IBatch where T : unmanaged, IComponent
        {
            public static readonly Remove<T> Instance = new Remove<T>();
            public void Apply(World world, Entity entity, int index) => world.RemoveComponent<T>(entity);
            public void Clear() { }
        }

        private readonly World world;
        private readonly Dictionary<Type, IBatch> batches = new Dictionary<Type, IBatch>();
        private readonly List<(Entity entity, IBatch batch, int index)> commands = new List<(Entity, IBatch, int)>();
        private bool playing;

        internal EntityCommandBuffer(World world) => this.world = world;

        private T Batch<T>() where T : class, IBatch, new()
        {
            if (!batches.TryGetValue(typeof(T), out var batch))
                batches.Add(typeof(T), batch = new T());
            return (T)batch;
        }

        private void CheckIdle()
        {
            if (playing) throw new InvalidOperationException("[Atom.ECS] 回放期间不能修改或重复回放同一缓冲区。");
        }

        private void Validate(Entity entity)
        {
            CheckIdle();
            if (world.IsDisposed) throw new ObjectDisposedException(nameof(World));
            if (entity.worldId != world.Id) throw new ArgumentException($"[Atom.ECS] {entity} 不属于 World={world.Id}。");
        }

        public void SetComponent<T>(Entity entity, T component) where T : unmanaged, IComponent
        {
            Validate(entity);
            World.RequireValueComponent<T>();
            var batch = Batch<Values<T>>();
            commands.Add((entity, batch, batch.Items.Count));
            batch.Items.Add(component);
        }

        public void SetComponent<T, V>(Entity entity, T component, V refValue)
            where T : unmanaged, IManagedComponent<V> where V : class
        {
            Validate(entity);
            var batch = Batch<Managed<T, V>>();
            commands.Add((entity, batch, batch.Items.Count));
            batch.Items.Add((component, refValue));
        }

        public void RemoveComponent<T>(Entity entity) where T : unmanaged, IComponent
        {
            Validate(entity);
            commands.Add((entity, Remove<T>.Instance, 0));
        }

        public void DestroyEntity(Entity entity)
        {
            Validate(entity);
            commands.Add((entity, null, 0));
        }

        public void Playback()
        {
            CheckIdle();
            world.RequireOutsideQuery(nameof(Playback));
            playing = true;
            try
            {
                foreach (var command in commands)
                {
                    if (!world.Valid(command.entity)) continue;
                    if (command.batch == null) world.DestroyEntity(command.entity);
                    else command.batch.Apply(world, command.entity, command.index);
                }
            }
            finally
            {
                playing = false;
                Clear();
            }
        }

        public void Clear()
        {
            CheckIdle();
            commands.Clear();
            foreach (var batch in batches.Values) batch.Clear();
        }
    }
}
