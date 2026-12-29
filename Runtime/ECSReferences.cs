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
    internal sealed class ECSReferences
    {
        private readonly Dictionary<Key, object> values = new Dictionary<Key, object>();

        private readonly struct Key : System.IEquatable<Key>
        {
            private readonly ulong identity;
            private readonly ulong location;

            internal Key(uint type, Entity owner)
            {
                identity = ((ulong)type << 32) | owner.Generation;
                location = ((ulong)(uint)owner.WorldId << 32) | (uint)owner.Index;
            }

            public bool Equals(Key other) => identity == other.identity && location == other.location;
            public override bool Equals(object obj) => obj is Key other && Equals(other);
            public override int GetHashCode() => unchecked(identity.GetHashCode() * 397 ^ location.GetHashCode());
        }

        internal void Set(uint type, Entity owner, object value) => values[new Key(type, owner)] = value;
        internal object Get(uint type, Entity owner) => values.TryGetValue(new Key(type, owner), out var value) ? value : null;
        internal void Release(uint type, Entity owner) => values.Remove(new Key(type, owner));
        internal void Clear() => values.Clear();
    }
}
