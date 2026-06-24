// ============================================================
//  TowerSystem.cs  —  Systems/
//  Clase C# pura. Implementa IUpdatable e ITowerService.
//
//  Cambios 3D:
//    - Usa LookAtFlat() en vez de UpdateRotationToward()
//      para rotar solo en el plano XZ (Y up)
//    - FireRate se expresa como disparos/segundo
//    - SpawnPos del proyectil sale del canon de la torreta
//      usando un offset 3D correcto (Vector3.up * altura)
// ============================================================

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

        // Offset vertical desde donde sale el proyectil (boca del canon)
        private const float MUZZLE_HEIGHT = 1.8f;

        // ITowerService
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

            _eventBus.Subscribe<TowerPlacementRequestEvent>(OnPlacementRequest);
        }

        // IUpdatable — alta frecuencia
        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                var tower = _towers[i];

                // Bajar cooldown
                if (tower.FireCooldown > 0f)
                {
                    tower.FireCooldown -= deltaTime;
                    _towers[i] = tower;
                    continue;
                }

                // Buscar enemigo mas avanzado en rango
                if (!_enemySystem.TryGetEnemyInRange(
                        tower.Position, tower.Range, out EnemyData target, out _))
                    continue;

                // Rotar torreta hacia el objetivo en el plano XZ
                _views[i].LookAtFlat(target.Position);

                // Disparar
                FireProjectile(tower, target);

                // Resetear cooldown segun fire rate (disparos/seg)
                tower.FireCooldown = 1f / tower.FireRate;
                _towers[i] = tower;
            }
        }

        // ----------------------------------------------------------
        // Colocacion de torreta — responde a TowerPlacementRequestEvent
        // ----------------------------------------------------------
        private void OnPlacementRequest(TowerPlacementRequestEvent evt)
        {
            if (!_gridSystem.IsCellAvailable(evt.GridCell))
            {
                _eventBus.Fire(new TowerPlacementFailedEvent
                {
                    Reason = "Celda ocupada o en el camino"
                });
                return;
            }

            var config = _configBank.GetConfig(evt.TowerType);
            if (config == null)
            {
                _eventBus.Fire(new TowerPlacementFailedEvent
                {
                    Reason = $"Tipo de torreta {evt.TowerType} no encontrado"
                });
                return;
            }

            Vector3 worldPos = _gridSystem.CellToWorld(evt.GridCell);

            var data = new TowerData
            {
                Id = GenerateId(),
                Type = evt.TowerType,
                Position = worldPos,
                Range = config.Range,
                FireRate = config.FireRate,
                FireCooldown = 0f,
                Damage = config.Damage,
                ProjectileSpeed = config.ProjectileSpeed
            };

            // Obtener view del pool especifico del tipo de torreta
            var view = _configBank.GetPool(evt.TowerType).Get();
            view.Bind(data.Id, worldPos);

            _gridSystem.OccupyCell(evt.GridCell, data.Id);
            _towers.Add(data);
            _views.Add(view);

            _eventBus.Fire(new TowerPlacedEvent
            {
                TowerId = data.Id,
                TowerType = evt.TowerType,
                Position = worldPos,
                Cost = config.Cost
            });
        }

        // ----------------------------------------------------------
        // Disparo de proyectil
        // ----------------------------------------------------------
        private void FireProjectile(TowerData tower, EnemyData target)
        {
            var view = _projectilePool.Get();
            int projId = GenerateProjectileId();

            // Posicion inicial: boca del canon (offset vertical sobre la torreta)
            Vector3 muzzlePos = tower.Position + Vector3.up * MUZZLE_HEIGHT;
            view.Bind(projId, muzzlePos);

            // Orientar proyectil hacia el objetivo desde el principio
            view.LookAtFlat(target.Position);

            _eventBus.Fire(new ProjectileSpawnedEvent
            {
                ProjectileId = projId,
                OriginPosition = muzzlePos,
                TargetEnemyId = target.Id,
                TargetPosition = target.Position,
                Speed = tower.ProjectileSpeed,
                Damage = tower.Damage
            });
        }

        // ----------------------------------------------------------
        // Generadores de ID
        // ----------------------------------------------------------
        private static int _towerIdCounter = 0;
        private static int _projIdCounter = 0;
        private static int GenerateId() => ++_towerIdCounter;
        private static int GenerateProjectileId() => ++_projIdCounter;
    }
}