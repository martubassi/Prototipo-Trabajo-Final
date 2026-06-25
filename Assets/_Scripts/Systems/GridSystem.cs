// ============================================================
//  GridSystem.cs  —  Systems/
//  Clase C# pura. Grilla 3D para colocacion de torretas.
//
//  En 3D isometrico el jugador hace click en el terreno y un
//  Raycast devuelve el punto de impacto en el plano XZ.
//  GridSystem convierte ese punto a celda y valida si esta libre.
//
//  El Raycast en si ocurre en TowerInputHandler (MonoBehaviour
//  o clase que use Camera.main), que luego dispara
//  TowerPlacementRequestEvent con la celda calculada.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Systems
{
    public sealed class GridSystem : TowerDefense.Services.IGridService
    {
        // ----------------------------------------------------------
        // Configuracion
        // ----------------------------------------------------------
        private readonly float _cellSize;

        // Celdas bloqueadas por el camino de los enemigos
        // (se inicializan desde GameBootstrapper con los waypoints)
        private readonly HashSet<Vector2Int> _pathCells
            = new HashSet<Vector2Int>();

        // Celdas ocupadas por torretas: celda → towerId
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
        // Inicializacion del camino — llamar desde GameBootstrapper
        // despues de conocer los waypoints
        // ----------------------------------------------------------

        /// <summary>
        /// Marca como no construibles las celdas que forman el camino
        /// entre waypoints consecutivos.
        /// </summary>
        public void RegisterPath(Vector3[] waypoints)
        {
            for (int i = 0; i < waypoints.Length - 1; i++)
                MarkLineCells(waypoints[i], waypoints[i + 1]);
        }

        // ----------------------------------------------------------
        // Conversion mundo <-> celda (plano XZ)
        // ----------------------------------------------------------

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / _cellSize);
            int z = Mathf.FloorToInt(worldPos.z / _cellSize);
            return new Vector2Int(x, z);
        }

        /// <summary>
        /// Devuelve el centro de la celda en el mundo (Y = 0).
        /// </summary>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            float x = cell.x * _cellSize + _cellSize * 0.5f;
            float z = cell.y * _cellSize + _cellSize * 0.5f;
            return new Vector3(x, 0f, z);
        }

        // ----------------------------------------------------------
        // Validacion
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
        // Preview visual — devuelve el centro de la celda apuntada
        // por el mouse (util para mostrar preview de torreta)
        // ----------------------------------------------------------

        /// <summary>
        /// Convierte un hit de Raycast a la posicion snapped a la grilla.
        /// Retorna false si la celda no esta disponible.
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
        // Interno — marcar celdas del camino
        // ----------------------------------------------------------

        private void MarkLineCells(Vector3 from, Vector3 to)
        {
            // Bresenham simplificado en XZ con paso fino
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