// ============================================================
//  ProjectileSystem.cs  —  Systems/
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Data;
using TowerDefense.Pools;
using TowerDefense.Events;

namespace TowerDefense.Systems
{
    public sealed class ProjectileSystem : IUpdatable
    {
        private readonly EventBus _eventBus;
        private readonly ObjectPool<SceneView> _projectilePool;
        private readonly ObjectPool<SceneView> _fxPool;
        private readonly EnemySystem _enemySystem;

        private readonly List<ProjectileData> _projectiles = new List<ProjectileData>(64);
        private readonly List<SceneView> _views = new List<SceneView>(64);
        private readonly List<FXEntry> _activeFX = new List<FXEntry>(32);

        private const float HIT_DISTANCE = 0.4f;
        private const float MAX_LIFETIME = 6f;
        private const float FX_DURATION = 0.5f;

        private struct FXEntry
        {
            public SceneView View;
            public float TimeLeft;
        }

        public ProjectileSystem(EventBus eventBus, ObjectPool<SceneView> projectilePool,
                                ObjectPool<SceneView> fxPool, EnemySystem enemySystem)
        {
            _eventBus = eventBus;
            _projectilePool = projectilePool;
            _fxPool = fxPool;
            _enemySystem = enemySystem;

            _eventBus.Subscribe<ProjectileSpawnedEvent>(OnProjectileSpawned);
        }

        // IUpdatable — high frequency
        public void Tick(float deltaTime)
        {
            // --- Move projectiles ---
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var proj = _projectiles[i];
                proj.Lifetime += deltaTime;

                // Update target position
                if (_enemySystem.TryGetPositionById(proj.TargetEnemyId, out Vector3 enemyPos))
                    proj.TargetPosition = enemyPos;

                // Direction as Vector3
                Vector3 dir = (proj.TargetPosition - proj.Position).normalized;
                proj.Position += dir * proj.Speed * deltaTime;
                _projectiles[i] = proj;

                // UpdateTransform receives (position, moveDirection) — dir is the correct Vector3.
                _views[i].UpdateTransform(proj.Position, dir);

                bool hit = Vector3.Distance(proj.Position, proj.TargetPosition) < HIT_DISTANCE;
                bool expired = proj.Lifetime >= MAX_LIFETIME;

                if (hit || expired)
                {
                    if (hit) RegisterHit(proj);
                    ReturnProjectile(i);
                }
            }

            // --- Tick the FX ---
            for (int i = _activeFX.Count - 1; i >= 0; i--)
            {
                var fx = _activeFX[i];
                fx.TimeLeft -= deltaTime;
                _activeFX[i] = fx;

                if (fx.TimeLeft <= 0f)
                {
                    _fxPool.Return(fx.View);
                    _activeFX.RemoveAt(i);
                }
            }
        }

        private void OnProjectileSpawned(ProjectileSpawnedEvent evt)
        {
            SceneView view = null;
            int activeCount = _projectilePool.ActiveCount;

            for (int i = 0; i < activeCount; i++)
            {
                var currentView = _projectilePool.GetActiveItem(i);
                if (currentView != null && currentView.EntityId == evt.ProjectileId)
                {
                    view = currentView;
                    break;
                }
            }

            if (view == null)
            {
                Debug.LogWarning($"[ProjectileSystem] View no encontrada para ID {evt.ProjectileId}");
                return;
            }

            _projectiles.Add(new ProjectileData
            {
                Id = evt.ProjectileId,
                Position = evt.OriginPosition,
                TargetEnemyId = evt.TargetEnemyId,
                TargetPosition = evt.TargetPosition,
                Speed = evt.Speed,
                Damage = evt.Damage,
                Lifetime = 0f
            });
            _views.Add(view);
        }

        private void RegisterHit(ProjectileData proj)
        {
            _eventBus.Fire(new ProjectileHitEvent
            {
                ProjectileId = proj.Id,
                TargetEnemyId = proj.TargetEnemyId,
                HitPosition = proj.Position,
                Damage = proj.Damage
            });

            var fx = _fxPool.Get();
            fx.Bind(-1, proj.Position);
            _activeFX.Add(new FXEntry { View = fx, TimeLeft = FX_DURATION });
        }

        private void ReturnProjectile(int index)
        {
            _projectilePool.Return(_views[index]);
            _projectiles.RemoveAt(index);
            _views.RemoveAt(index);
        }
    }
}