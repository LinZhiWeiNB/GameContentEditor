using System;

namespace GameContentEditor
{
    /// <summary>
    /// 由模组 ID 和模组内部编号组成的弹道标识。布局与 Buff、Tag 相同。
    /// </summary>
    public readonly struct ProjectileId : IEquatable<ProjectileId>
    {
        public readonly ulong Value;

        public ProjectileId(ulong value)
        {
            Value = value;
        }

        public static ProjectileId Combine(uint authorId, uint localId)
        {
            return new ProjectileId(((ulong)authorId << 32) | localId);
        }

        public uint AuthorId => (uint)(Value >> 32);

        public uint LocalId => (uint)Value;

        public bool Equals(ProjectileId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is ProjectileId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override string ToString()
        {
            return AuthorId + ":" + LocalId;
        }

        public static bool operator ==(ProjectileId left, ProjectileId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ProjectileId left, ProjectileId right)
        {
            return !left.Equals(right);
        }
    }
}
