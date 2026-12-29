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

using System.Collections.Generic;

namespace Atom.ECS
{
    public class ECSReferences
    {
        private Dictionary<ulong, object> values = new Dictionary<ulong, object>();

        private ulong GetReferenceId(uint componentId, uint entityId)
        {
            return (ulong)componentId << 32 | entityId;
        }
        
        public void Set(uint componentId, uint entityId, object data)
        {
            var referenceId = GetReferenceId(componentId, entityId);
            values[referenceId] = data;
        }

        public object Get(uint componentId, uint entityId)
        {
            var referenceId = GetReferenceId(componentId, entityId);
            if (values.TryGetValue(referenceId, out var value))
            {
                return value;
            }

            return null;
        }

        public void Release(uint componentId, uint entityId)
        {
            var referenceId = GetReferenceId(componentId, entityId);
            values.Remove(referenceId);
        }

        public void Clear()
        {
            values.Clear();
        }
    }
}
