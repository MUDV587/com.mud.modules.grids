using System;
using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Defines an optional finite grid boundary using a half-open interval [Min, MaxExclusive).
    /// </summary>
    [Serializable]
    public struct GridBounds : IEquatable<GridBounds>
    {
        public Vector2Int Min;
        public Vector2Int MaxExclusive;

        public GridBounds(Vector2Int min, Vector2Int maxExclusive)
        {
            Min = min;
            MaxExclusive = maxExclusive;
        }

        public static GridBounds FromMinSize(Vector2Int min, Vector2Int size)
        {
            size.x = Mathf.Max(0, size.x);
            size.y = Mathf.Max(0, size.y);
            return new GridBounds(min, min + size);
        }

        public Vector2Int Size => MaxExclusive - Min;

        public bool Contains(Vector2Int cell)
        {
            return cell.x >= Min.x && cell.x < MaxExclusive.x
                && cell.y >= Min.y && cell.y < MaxExclusive.y;
        }

        public Vector2Int Clamp(Vector2Int cell)
        {
            if (Size.x <= 0 || Size.y <= 0)
                return Min;

            Vector2Int maxInclusive = MaxExclusive - Vector2Int.one;
            return new Vector2Int(
                Mathf.Clamp(cell.x, Min.x, maxInclusive.x),
                Mathf.Clamp(cell.y, Min.y, maxInclusive.y));
        }

        public bool Equals(GridBounds other)
        {
            return Min.Equals(other.Min) && MaxExclusive.Equals(other.MaxExclusive);
        }

        public override bool Equals(object obj)
        {
            return obj is GridBounds other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Min.GetHashCode() * 397) ^ MaxExclusive.GetHashCode();
            }
        }

        public static bool operator ==(GridBounds left, GridBounds right) => left.Equals(right);
        public static bool operator !=(GridBounds left, GridBounds right) => !left.Equals(right);

        public override string ToString()
        {
            return $"GridBounds(Min={Min}, MaxExclusive={MaxExclusive})";
        }
    }
}