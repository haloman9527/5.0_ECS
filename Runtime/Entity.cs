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
using System.Runtime.CompilerServices;

namespace Atom.ECS
{
    public readonly struct Entity : IEquatable<Entity>, IComparable<Entity>
    {
        public readonly int WorldId;
        public readonly int Index;
        public readonly uint Generation;

        internal Entity(int worldId, int index, uint generation)
        {
            WorldId = worldId;
            Index = index;
            Generation = generation;
        }

        public World World => World.GetWorld(WorldId);
        public static Entity Empty => default;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(in Entity lhs, in Entity rhs) => lhs.Equals(rhs);
        public static bool operator !=(in Entity lhs, in Entity rhs) => !lhs.Equals(rhs);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Entity other) => Index == other.Index && Generation == other.Generation && WorldId == other.WorldId;
        public override bool Equals(object obj) => obj is Entity other && Equals(other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            unchecked { return (WorldId * 397) ^ ((int)Generation * 486187739) ^ Index; }
        }

        public int CompareTo(Entity other)
        {
            int result = WorldId.CompareTo(other.WorldId);
            if (result != 0) return result;
            result = Index.CompareTo(other.Index);
            return result != 0 ? result : Generation.CompareTo(other.Generation);
        }

        public override string ToString() => $"{WorldId}:{Index}:{Generation}";
    }
}
