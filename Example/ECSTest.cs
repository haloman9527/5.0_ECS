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
using System.Diagnostics;
using UnityEngine;

namespace Atom.ECS.Examples
{
    public class ECSTest : MonoBehaviour
    {
        private CustomWorld world;
        public int entityCount = 10000;

        private void Update()
        {
            world?.logicSystems.Execute();
        }

        private void OnDestroy()
        {
            world?.Dispose();
        }

        [ContextMenu("运行 ECS 示例")]
        public void A()
        {
            if (world != null)
            {
                this.world.Dispose();
            }
            world = new CustomWorld(new SampleLogger());
            world.logicSystems.Add(new CustomSystem(world));
            
            var ent = world.CreateEntity();
            var component = new CustomComponent() { num = 10 };
            var component2 = new CustomComponent2() ;
            world.SetComponent(ent, component);
            world.SetComponent(ent, component2, new B());

            var sw = new Stopwatch();
            sw.Start();
            for (int i = 0; i < 1000000; i++)
            {
                ref var a = ref world.RefComponent<CustomComponent>(ent);
            }

            sw.Stop();
            world.Logger.Info($"[Atom.ECS] RefComponent {sw.ElapsedMilliseconds} ms");

            Stopwatch sw1 = new Stopwatch();
            sw1.Start();
            for (int i = 0; i < 1000000; i++)
            {
                var a = world.GetComponent<CustomComponent>(ent);
            }

            sw1.Stop();
            world.Logger.Info($"[Atom.ECS] GetComponent {sw1.ElapsedMilliseconds} ms");

            Stopwatch sw2 = new Stopwatch();
            sw2.Start();
            for (int i = 0; i < 1000000; i++)
            {
                world.TryGetComponent<CustomComponent>(ent, out var a);
            }

            sw2.Stop();
            world.Logger.Info($"[Atom.ECS] TryGetComponent {sw2.ElapsedMilliseconds} ms");
        }
    }

    public class CustomWorld : World
    {
        public CustomWorld(Atom.ECS.IEcsLogger logger) : base(logger) { }

        public readonly Systems logicSystems = new Systems();
    }
}
