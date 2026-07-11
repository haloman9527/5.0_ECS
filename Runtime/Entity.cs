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

namespace Atom.ECS
{
    public struct Entity : IEquatable<Entity>, IComparable<Entity>
    {
        public readonly int worldId;
        public readonly uint id;

        internal Entity(int worldId, uint id)
        {
            this.worldId = worldId;
            this.id = id;
        }

        public World World => World.GetWorld(worldId);

        public static Entity Empty => new Entity(0, 0);
        
        public static bool operator ==(in Entity lhs, in Entity rhs)
        {
            return lhs.worldId == rhs.worldId && lhs.id == rhs.id;
        }

        public static bool operator !=(in Entity lhs, in Entity rhs)
        {
            return !(lhs == rhs);
        }

        public int CompareTo(Entity other)
        {
            var worldCompare = this.worldId.CompareTo(other.worldId);
            if (worldCompare != 0) return worldCompare;
            return this.id.CompareTo(other.id);
        }

        public override bool Equals(object other)
        {
            return other is Entity entity && Equals(entity);
        }

        public override int GetHashCode()
        {
            unchecked { return (worldId * 397) ^ (int)id; }
        }

        public bool Equals(Entity other)
        {
            return this == other;
        }

        public override string ToString()
        {
            return $"(World:{worldId} Entity:{id})";
        }
    }
}
