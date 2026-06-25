// ============================================================
//  EnemySystem.cs  —  Systems/
//  Clase C# pura. Implementa IUpdatable e IEnemyService.
//
//  Cambios 3D:
//    - Movimiento en XZ (Y fijo en 0 o terreno)
//    - Pasa direccion de movimiento a UpdateTransform()
//      para que el Animator y la rotacion funcionen bien
//    - Flash de daño via SetColor() que soporta SkinnedRenderer
//    - Trigger de animacion "Die" al morir
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Data;
using TowerDefense.Pools;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.Systems
{
    public sealed class EnemySystem : IUpdatable, IEnemyService
    {
        private readonly EventBus _eventBus;
        private readonly ObjectPool<SceneView> _enemyPool;
        private readonly ObjectPool<SceneView> _fxPool;
        private readonly Vector3[] _waypoints;

        private readonly List<EnemyData> _enemies = new List<EnemyData>(64);
        private readonly List<SceneView> _views = new List<SceneView>(64);

        // Acumula el tiempo del flash rojo por enemigo
        private readonly List<float> _damageFlashTimers = new List<float>(64);

        private const float WAYPOINT_REACH_DIST = 0.5f;
        private const float DAMAGE_FLASH_DURATION = 0.15f;
        private const string ANIM_SPEED = "Speed";
        private const string ANIM_DIE = "Die";

        // IEnemyService
        public int ActiveCount => _enemies.Count;

        public EnemySystem(EventBus eventBus, ObjectPool<SceneView> enemyPool,
                           ObjectPool<SceneView> fxPool, Vector3[] waypoints)
        {
            _eventBus = eventBus;
            _enemyPool = enemyPool;
            _fxPool = fxPool;
            _waypoints = waypoints;

            _eventBus.Subscribe<ProjectileHitEvent>(OnProjectileHit);
        }

        // ----------------------------------------------------------
        // API publica — llamada por WaveSystem
        // ----------------------------------------------------------
        public void SpawnEnemy(EnemyData data)
        {
            var view = _enemyPool.Get();
            view.Bind(data.Id, data.Position);
            view.SetAnimatorFloat(ANIM_SPEED, data.Speed);

            _enemies.Add(data);
            _views.Add(view);
            _damageFlashTimers.Add(0f);
        }

        // IEnemyService
        public bool TryGetEnemyInRange(Vector3 origin, float range,
                                       out EnemyData target, out int index)
        {
            target = default;
            index = -1;
            float bestProgress = -1f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                // Comparar distancia en XZ ignorando altura
                Vector3 flat = _enemies[i].Position;
                flat.y = origin.y;
                if (Vector3.Distance(origin, flat) > range) continue;

                float progress = _enemies[i].WaypointIndex + WaypointProgress(_enemies[i]);
                if (progress > bestProgress)
                {
                    bestProgress = progress;
                    target = _enemies[i];
                    index = i;
                }
            }
            return index >= 0;
        }

        // IEnemyService
        public bool TryGetPositionById(int id, out Vector3 pos)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Id != id) continue;
                pos = _enemies[i].Position;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }

        // IUpdatable — alta frecuencia
        public void Tick(float deltaTime)
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var data = _enemies[i];

                // --- Flash de daño ---
                if (_damageFlashTimers[i] > 0f)
                {
                    _damageFlashTimers[i] -= deltaTime;
                    if (_damageFlashTimers[i] <= 0f)
                        _views[i].SetColor(Color.white); // restaurar color
                }

                // --- Movimiento hacia waypoint en XZ ---
                if (data.WaypointIndex < _waypoints.Length)
                {
                    Vector3 target = _waypoints[data.WaypointIndex];
                    target.y = data.Position.y;   // mantener altura
                    Vector3 direction = (target - data.Position).normalized;

                    data.Position += direction * data.Speed * deltaTime;

                    // Pasar la direccion para que la view rote correctamente
                    _views[i].UpdateTransform(data.Position, direction);

                    // Actualizar blend tree de animacion con la velocidad actual
                    _views[i].SetAnimatorFloat(ANIM_SPEED, data.Speed);

                    if (Vector3.Distance(data.Position, target) < WAYPOINT_REACH_DIST)
                        data.WaypointIndex++;
                }
                else
                {
                    RemoveEnemy(i, reachedBase: true);
                    continue;
                }

                _enemies[i] = data;
            }
        }

        // ----------------------------------------------------------
        // Recibir impacto de proyectil
        // ----------------------------------------------------------
        private void OnProjectileHit(ProjectileHitEvent evt)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Id != evt.TargetEnemyId) continue;

                var data = _enemies[i];
                data.Health -= evt.Damage;
                _enemies[i] = data;

                // Flash rojo de daño
                _views[i].SetColor(Color.red);
                _damageFlashTimers[i] = DAMAGE_FLASH_DURATION;

                if (data.Health <= 0)
                    RemoveEnemy(i, reachedBase: false);

                return;
            }
        }

        // ----------------------------------------------------------
        // Eliminar enemigo
        // ----------------------------------------------------------
        private void RemoveEnemy(int index, bool reachedBase)
        {
            var data = _enemies[index];
            var view = _views[index];

            if (!reachedBase)
            {
                // Disparar animacion de muerte antes de devolver al pool
                view.SetAnimatorTrigger(ANIM_DIE);

                // FX de muerte en posicion del enemigo
                var fx = _fxPool.Get();
                fx.Bind(-1, data.Position);

                _eventBus.Fire(new EnemyDiedEvent
                {
                    EnemyId = data.Id,
                    Position = data.Position,
                    Reward = data.Reward
                });
            }
            else
            {
                _eventBus.Fire(new EnemyReachedBaseEvent
                {
                    EnemyId = data.Id,
                    Damage = data.BaseDamage
                });
            }

            _enemyPool.Return(view);
            _enemies.RemoveAt(index);
            _views.RemoveAt(index);
            _damageFlashTimers.RemoveAt(index);
        }

        // ----------------------------------------------------------
        // Progreso del enemigo en el segmento actual
        // ----------------------------------------------------------
        private float WaypointProgress(EnemyData data)
        {
            if (data.WaypointIndex == 0 || data.WaypointIndex >= _waypoints.Length) return 0f;
            Vector3 prev = _waypoints[data.WaypointIndex - 1];
            Vector3 next = _waypoints[data.WaypointIndex];
            float seg = Vector3.Distance(prev, next);
            return seg < 0.001f ? 0f : 1f - Vector3.Distance(data.Position, next) / seg;
        }
    }
}