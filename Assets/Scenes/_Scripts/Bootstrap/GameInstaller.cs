// ============================================================
//  GameInstaller.cs  —  Bootstrap/
//  MONOBEHAVIOUR — uno de los 2 unicos MB del proyecto.
//  Solo campos serializados + Awake() + OnDestroy().
// ============================================================

using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Config;

namespace TowerDefense.Bootstrap
{
    public sealed class GameInstaller : MonoBehaviour
    {
        [SerializeField] private UpdateManager _updateManager;
        [SerializeField] private WaveConfigBank _waveConfigBank;
        [SerializeField] private TowerConfigBank _towerConfigBank;
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private GameObject _enemyPrefab;
        [SerializeField] private GameObject _projectilePrefab;
        [SerializeField] private GameObject _fxPrefab;
        [SerializeField] private Transform _poolContainer;
        [SerializeField] private Canvas _gameCanvas;
        [SerializeField] private Camera _gameCamera;
        [SerializeField] private LayerMask _terrainLayer;

        private GameBootstrapper _bootstrapper;

        private void Awake()
        {
            var waypointPositions = new Vector3[_waypoints.Length];
            for (int i = 0; i < _waypoints.Length; i++)
                waypointPositions[i] = _waypoints[i].position;

            _bootstrapper = new GameBootstrapper(
                _updateManager, _waveConfigBank, _towerConfigBank,
                waypointPositions, _enemyPrefab, _projectilePrefab,
                _fxPrefab, _poolContainer, _gameCanvas,
                _gameCamera, _terrainLayer
            );
        }

        private void OnDestroy() => _bootstrapper?.Dispose();
    }
}