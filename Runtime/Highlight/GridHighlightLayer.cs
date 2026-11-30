
using System.Collections.Generic;
using UnityEngine;

namespace MUD.Modules.Grids
{
    public sealed class GridHighlightLayer
    {
        private readonly HashSet<Vector2Int> cells =
            new HashSet<Vector2Int>();

        public string Id { get; }

        public GridHighlightStyle Style { get; private set; }

        public bool Visible { get; private set; } = true;

        public int CellCount => cells.Count;

        public IEnumerable<Vector2Int> Cells => cells;

        public GridHighlightLayer(
            string id,
            GridHighlightStyle style)
        {
            Id = id;

            Style = style != null
                ? style.Clone()
                : new GridHighlightStyle();
        }

        public bool Contains(Vector2Int cell)
        {
            return cells.Contains(cell);
        }

        public bool AddCell(Vector2Int cell)
        {
            return cells.Add(cell);
        }

        public bool RemoveCell(Vector2Int cell)
        {
            return cells.Remove(cell);
        }

        public void SetCells(IEnumerable<Vector2Int> newCells)
        {
            cells.Clear();

            if (newCells == null)
                return;

            foreach (Vector2Int cell in newCells)
                cells.Add(cell);
        }

        public void Clear()
        {
            cells.Clear();
        }

        public void SetStyle(GridHighlightStyle style)
        {
            if (style == null)
                return;

            Style = style.Clone();
            Style.Validate();
        }

        public void SetVisible(bool visible)
        {
            Visible = visible;
        }
    }
}
