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

using System;
using System.Collections.Generic;
using System.Threading;

namespace Atom.ECS
{
    public partial class World : IDisposable
    {
        #region Static

        private static readonly object registryLock = new object();
        private static World[] worlds = new World[16];
        private static int lastId;

        // 每个 World 由一个线程驱动。注册表允许不同线程分别使用各自的 World。
        public static World GetWorld(int worldId)
        {
            var table = Volatile.Read(ref worlds);
            return worldId > 0 && worldId <= table.Length ? Volatile.Read(ref table[worldId - 1]) : null;
        }

        public static World DefaultWorld
        {
            get
            {
                lock (registryLock) return Array.Find(worlds, world => world != null);
            }
        }

        public static IReadOnlyList<World> AllWorlds
        {
            get
            {
                lock (registryLock) return Array.FindAll(worlds, world => world != null);
            }
        }

        public static void DisposeAllWorld()
        {
            foreach (var world in AllWorlds) world.Dispose();
        }

        #endregion

        public int Id { get; private set; }
        public Entity Singleton { get; private set; }

        public bool IsDisposed
        {
            get
            {
                return Id <= 0;
            }
        }

        public QueryBuilder Query()
        {
            return new QueryBuilder(this);
        }

        public IEcsLogger Logger { get; }

        public World(IEcsLogger logger = null)
        {
            Logger = logger;
            lock (registryLock)
            {
                if (lastId == worlds.Length)
                {
                    var expanded = new World[checked(lastId * 2)];
                    Array.Copy(worlds, expanded, lastId);
                    Volatile.Write(ref worlds, expanded);
                }
                Id = ++lastId;
                Singleton = CreateEntity();
                Volatile.Write(ref worlds[Id - 1], this);
            }
#if DEBUG || DEVELOPMENT_BUILD
            if (Logger == null) return;
            try
            {
                Logger.Debug($"[Atom.ECS] 创建 World={Id}，当前已注册 {TypeManager.GetTypeCount() - 1} 种组件。");
            }
            catch
            {
                // 构造失败时不能调用派生类的 Dispose，直接回收已分配的容器。
                lock (registryLock) Volatile.Write(ref worlds[Id - 1], null);
                Id = 0;
                DisposeAllEntities();
                throw;
            }
#endif
        }

        public virtual void Dispose()
        {
            EnsureCanDispose();
            int previousId;
            lock (registryLock)
            {
                if (IsDisposed)
                    return;
                previousId = Id;
                Volatile.Write(ref worlds[previousId - 1], null);
                Id = 0;
            }
            DisposeAllEntities();
            RemoveAllComponents();
            var listener = worldOperationListener;
            worldOperationListener = null;
#if DEBUG || DEVELOPMENT_BUILD
            try { Logger?.Debug($"[Atom.ECS] 释放 World={previousId}"); }
            finally { listener?.OnWorldDispose(this); }
#else
            listener?.OnWorldDispose(this);
#endif
        }
    }
}
