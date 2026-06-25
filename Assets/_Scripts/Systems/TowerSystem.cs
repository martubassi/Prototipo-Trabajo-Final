using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Data;
using TowerDefense.Config;
using TowerDefense.Pools;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.Systems
{
    public sealed class TowerSystem : IUpdatable, ITowerService
    {
        private readonly EventBus _eventBus;
        private readonly EnemySystem _enemySystem;
        private readonly ObjectPool<SceneView> _projectilePool;
        private readonly TowerConfigBank _configBank;
        private readonly GridSystem _gridSystem;

        private readonly List<TowerData> _towers = new List<TowerData>(32);
        private readonly List<SceneView> _views = new List<SceneView>(32);

        private const float MUZZLE_HEIGHT = 1.8f;

        public int TowerCount => _towers.Count;

        public TowerSystem(EventBus eventBus, EnemySystem enemySystem,
                           ObjectPool<SceneView> projectilePool,
                           TowerConfigBank configBank, GridSystem gridSystem)
        {
            _eventBus = eventBus;
            _enemySystem = enemySystem;
            _projectilePool = projectilePool;
            _configBank = configBank;
            _gridSystem = gridSystem;

            // Escucha el click del jugador en el terreno (viene de InputSystem)
            _eventBus.Subscribe<PlacementClickedEvent>(OnPlacementClicked);

            // Tambien escucha el evento de UI directo (por si acaso)
            _eventBus.Subscribe<TowerPlacementRequestEvent>(OnPlacementRequest);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                var tower = _towers[i];

                if (tower.FireCooldown > 0f)
                {
                    tower.FireCooldown -= deltaTime;
                    _towers[i] = tower;
                    continue;
                }

                if (!_enemySystem.TryGetEnemyInRange(
                        tower.Position, tower.Range, out EnemyData target, out _))
                    continue;

                _views[i].LookAtFlat(target.Position);
                FireProjectile(tower, target);

                tower.FireCooldown = 1f / tower.FireRate;
                _towers[i] = tower;
            }
        }

        // ----------------------------------------------------------
        // Click del jugador en el terreno — viene de InputSystem
        // Convierte la posicion del mundo a celda y coloca la torreta
        // ----------------------------------------------------------
        private void OnPlacementClicked(PlacementClickedEvent evt)
        {
            Vector2Int cell = _gridSystem.WorldToCell(evt.HitPoint);

            Debug.Log($"[TowerSystem] Click en {evt.HitPoint} → celda {cell} | tipo={evt.TowerType}");

            // Reutilizar la logica de colocacion
            PlaceTower(cell, evt.TowerType);
        }

        // ----------------------------------------------------------
        // Colocacion directa por celda — puede venir de UI o de click
        // ----------------------------------------------------------
        private void OnPlacementRequest(TowerPlacementRequestEvent evt)
            => PlaceTower(evt.GridCell, evt.TowerType);

        private void PlaceTower(Vector2Int cell, int towerType)
        {
            if (!_gridSystem.IsCellAvailable(cell))
            {
                _eventBus.Fire(new TowerPlacementFailedEvent
                {
                    Reason = "Celda ocupada o en el camino"
                });
                Debug.Log($"[TowerSystem] Celda {cell} no disponible");
                return;
            }

            var config = _configBank.GetConfig(towerType);
            if (config == null)
            {
                _eventBus.Fire(new TowerPlacementFailedEvent
                {
                    Reason = $"Tipo de torreta {towerType} no encontrado"
                });
                return;
            }

            Vector3 worldPos = _gridSystem.CellToWorld(cell);

            var data = new TowerData
            {
                Id = GenerateId(),
                Type = towerType,
                Position = worldPos,
                Range = config.Range,
                FireRate = config.FireRate,
                FireCooldown = 0f,
                Damage = config.Damage,
                ProjectileSpeed = config.ProjectileSpeed
            };

            var pool = _configBank.GetPool(towerType);
            if (pool == null)
            {
                Debug.LogError($"[TowerSystem] Pool null para tipo {towerType}");
                return;
            }

            var view = pool.Get();
            view.Bind(data.Id, worldPos);

            _gridSystem.OccupyCell(cell, data.Id);
            _towers.Add(data);
            _views.Add(view);

            Debug.Log($"[TowerSystem] Torreta colocada en {worldPos} (celda {cell})");

            _eventBus.Fire(new TowerPlacedEvent
            {
                TowerId = data.Id,
                TowerType = towerType,
                Position = worldPos,
                Cost = config.Cost
            });
        }

        private void FireProjectile(TowerData tower, EnemyData target)
        {
            var view = _projectilePool.Get();
            int projId = GenerateProjectileId();
            Vector3 spawnPos = tower.Position + Vector3.up * MUZZLE_HEIGHT;
            view.Bind(projId, spawnPos);
            view.LookAtFlat(target.Position);

            _eventBus.Fire(new ProjectileSpawnedEvent
            {
                ProjectileId = projId,
                OriginPosition = spawnPos,
                TargetEnemyId = target.Id,
                TargetPosition = target.Position,
                Speed = tower.ProjectileSpeed,
                Damage = tower.Damage
            });
        }

        private static int _towerIdCounter = 0;
        private static int _projIdCounter = 0;
        private static int GenerateId() => ++_towerIdCounter;
        private static int GenerateProjectileId() => ++_projIdCounter;
    }
}