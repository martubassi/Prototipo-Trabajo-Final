// ============================================================
//  GameInstaller.cs  —  Bootstrap/
//  MONOBEHAVIOUR — uno de los 2 unicos MB del proyecto.
//  Solo campos serializados + Awake() + OnDestroy().
// ============================================================

using System;
using TowerDefense.Config;
using TowerDefense.Core;
using UnityEngine;
using System.Collections;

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
            _bootstrapper = new GameBootstrapper(
                _updateManager, _waveConfigBank, _towerConfigBank,
                GetWaypointPositions(), _enemyPrefab, _projectilePrefab,
                _fxPrefab, _poolContainer, _gameCanvas,
                _gameCamera, _terrainLayer
            );
        }
        public IEnumerator InitializeAsync(Action<float> onProgress) => _bootstrapper.InitializeAsync(onProgress);

        public Vector3[] GetWaypointPositions() 
        {
            var waypointPositions = new Vector3[_waypoints.Length];
            for (int i = 0; i < _waypoints.Length; i++)
                waypointPositions[i] = _waypoints[i].position;
            return waypointPositions;
        }

        private void OnDestroy() => _bootstrapper?.Dispose();
    }
}