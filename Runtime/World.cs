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

namespace Atom.ECS
{
    public partial class World : IDisposable
    {
        #region Static

        private static readonly List<World> s_AllWorlds = new List<World>();

        public static World DefaultWorld
        {
            get
            {
                return s_AllWorlds.Find(world => world != null);
            }
        }

        public static IReadOnlyList<World> AllWorlds => s_AllWorlds;

        public static World GetWorld(int worldId)
        {
            if (worldId <= 0 || worldId > s_AllWorlds.Count)
            {
                return null;
            }

            return s_AllWorlds[worldId - 1];
        }

        public static void DisposeAllWorld()
        {
            var worlds = s_AllWorlds.FindAll(world => world != null);
            foreach (var world in worlds)
                world.Dispose();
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

        public World()
        {
            lock (s_AllWorlds)
            {
                s_AllWorlds.Add(this);
                this.Id = s_AllWorlds.Count;
                this.Singleton = this.CreateEntity();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Log.Debug($"[Atom.ECS] 创建 World={Id}");
#endif
            }
        }

        public virtual void Dispose()
        {
            EnsureCanDispose();
            int previousId;
            lock (s_AllWorlds)
            {
                if (IsDisposed)
                    return;
                previousId = Id;
                s_AllWorlds[previousId - 1] = null;
                Id = 0;
            }
            DisposeAllEntities();
            RemoveAllComponents();
            var listener = worldOperationListener;
            worldOperationListener = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Log.Debug($"[Atom.ECS] 释放 World={previousId}");
#endif
            listener?.OnWorldDispose(this);
        }
    }
}
