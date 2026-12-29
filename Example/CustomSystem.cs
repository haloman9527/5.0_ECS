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

using UnityEngine;

namespace Atom.ECS.Examples
{
    public class CustomSystem : ComponentSystem
    {
        private World world;

        public CustomSystem(World world)
        {
            this.world = world;
        }

        public override void Execute()
        {
            world.ForEach((Entity e, ref CustomComponent c) => { world.Logger?.Debug($"[Atom.ECS] {c.num}"); });
            
            world.ForEach((Entity e, ref CustomComponent2 c) =>
            {
                world.Logger?.Debug($"[Atom.ECS] {c.GetRefValue<CustomComponent2, B>()?.num}");
            });
            
            if (Input.GetButtonDown("Jump"))
            {
                world.ForEach((Entity e, ref CustomComponent c) => { c.num += 1; });
                world.ForEach((Entity e, ref CustomComponent2 c) => { c.GetRefValue<CustomComponent2, B>().num += 1; });
            }
        }
    }
}
