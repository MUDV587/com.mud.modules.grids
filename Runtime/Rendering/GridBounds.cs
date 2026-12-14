using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Optional cell range for a grid. Without this component the grid is infinite.
    /// The range is a half-open rectangle in cell coordinates: [MinCell, MaxCellExclusive).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GridBounds : MonoBehaviour
    {
        [SerializeField] private Vector2Int minCell = Vector2Int.zero;
        [SerializeField] private Vector2Int sizeInCells = new Vector2Int(32, 32);

        public Vector2Int MinCell
        {
            get => minCell;
            set => minCell = value;
        }

        public Vector2Int SizeInCells
        {
            get => sizeInCells;
            set => sizeInCells = new Vector2Int(Mathf.Max(1, value.x), Mathf.Max(1, value.y));
        }

        public Vector2Int MaxCellExclusive => minCell + sizeInCells;

        public bool Contains(Vector2Int cell)
        {
            return cell.x >= minCell.x && cell.y >= minCell.y
                && cell.x < MaxCellExclusive.x && cell.y < MaxCellExclusive.y;
        }

        public Vector2Int Clamp(Vector2Int cell)
        {
            Vector2Int maxInclusive = MaxCellExclusive - Vector2Int.one;
            return new Vector2Int(
                Mathf.Clamp(cell.x, minCell.x, maxInclusive.x),
                Mathf.Clamp(cell.y, minCell.y, maxInclusive.y));
        }

        private void OnValidate()
        {
            sizeInCells = new Vector2Int(Mathf.Max(1, sizeInCells.x), Mathf.Max(1, sizeInCells.y));
        }

        // Unity only shows the enabled toggle for behaviours with enabled-dependent callbacks.
        private void OnEnable() { }

        private void OnDisable() { }
    }
}
