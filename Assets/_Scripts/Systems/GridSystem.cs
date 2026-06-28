// ============================================================
//  GridSystem.cs  —  Systems/
// ============================================================

using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Systems
{
    public sealed class GridSystem : TowerDefense.Services.IGridService
    {
        // ----------------------------------------------------------
        // Configuration
        // ----------------------------------------------------------
        private readonly float _cellSize;

        // Cells blocked by the enemies' path
        private readonly HashSet<Vector2Int> _pathCells
            = new HashSet<Vector2Int>();

        // Cells occupied by towers
        private readonly Dictionary<Vector2Int, int> _towerCells
            = new Dictionary<Vector2Int, int>(32);

        // ----------------------------------------------------------
        // Constructor
        // ----------------------------------------------------------
        public GridSystem(float cellSize = 2f)
        {
            _cellSize = cellSize;
        }

        // ----------------------------------------------------------
        // Path initialization after identifying the waypoints
        // ----------------------------------------------------------

        /// <summary>
        /// Mark the cells that form the path as non-buildable.
        /// between consecutive waypoints.
        /// </summary>
        public void RegisterPath(Vector3[] waypoints)
        {
            for (int i = 0; i < waypoints.Length - 1; i++)
                MarkLineCells(waypoints[i], waypoints[i + 1]);
        }

        // ----------------------------------------------------------
        // World <-> cell conversion (XZ plane)
        // ----------------------------------------------------------

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / _cellSize);
            int z = Mathf.FloorToInt(worldPos.z / _cellSize);
            return new Vector2Int(x, z);
        }

        /// <summary>
        /// Returns the center of the cell in the world (Y = 0).
        /// </summary>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            float x = cell.x * _cellSize + _cellSize * 0.5f;
            float z = cell.y * _cellSize + _cellSize * 0.5f;
            return new Vector3(x, 0f, z);
        }

        // ----------------------------------------------------------
        // Validation
        // ----------------------------------------------------------

        public bool IsCellAvailable(Vector2Int cell)
            => !_towerCells.ContainsKey(cell) && !_pathCells.Contains(cell);

        public void OccupyCell(Vector2Int cell, int towerId)
            => _towerCells[cell] = towerId;

        public void FreeCell(Vector2Int cell)
            => _towerCells.Remove(cell);

        public bool TryGetTowerAt(Vector2Int cell, out int towerId)
            => _towerCells.TryGetValue(cell, out towerId);

        public bool IsPathCell(Vector2Int cell)
            => _pathCells.Contains(cell);

        // ----------------------------------------------------------
        // Visual preview
        // ----------------------------------------------------------

        /// <summary>
        /// Converts a Raycast hit to the position snapped to the grid.
        /// Returns false if the cell is not available.
        /// </summary>
        public bool TryGetPlacementPosition(Vector3 hitPoint,
                                            out Vector3 snappedPos,
                                            out Vector2Int cell)
        {
            cell = WorldToCell(hitPoint);
            snappedPos = CellToWorld(cell);
            return IsCellAvailable(cell);
        }

        // ----------------------------------------------------------
        // Internal — mark path cells
        // ----------------------------------------------------------

        private void MarkLineCells(Vector3 from, Vector3 to)
        {
            float dist = Vector3.Distance(from, to);
            int steps = Mathf.CeilToInt(dist / (_cellSize * 0.5f));

            for (int i = 0; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps);
                Vector2Int cell = WorldToCell(point);
                _pathCells.Add(cell);
            }
        }
    }
}