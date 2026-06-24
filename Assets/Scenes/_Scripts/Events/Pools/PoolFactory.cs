// ============================================================
//  PoolFactory.cs  —  Pools/
//  Clase estatica. Unico lugar donde se llama Object.Instantiate.
//
//  Crea instancias y las envuelve en SceneView (clase pura).
// ============================================================

using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Pools
{
    public sealed class PoolRegistry
    {
        public ObjectPool<SceneView> Enemies { get; }
        public ObjectPool<SceneView> Projectiles { get; }
        public ObjectPool<SceneView> FX { get; }

        public PoolRegistry(
            ObjectPool<SceneView> enemies,
            ObjectPool<SceneView> projectiles,
            ObjectPool<SceneView> fx)
        {
            Enemies = enemies;
            Projectiles = projectiles;
            FX = fx;
        }

        public void ReturnAll()
        {
            Enemies.ReturnAll();
            Projectiles.ReturnAll();
            FX.ReturnAll();
        }

        public void Dispose()
        {
            Enemies.Dispose();
            Projectiles.Dispose();
            FX.Dispose();
        }
    }

    public static class PoolFactory
    {
        public static PoolRegistry CreateAll(
            GameObject enemyPrefab,
            GameObject projectilePrefab,
            GameObject fxPrefab,
            Transform container)
        {
            var enemies = new ObjectPool<SceneView>(
                factory: () => CreateView(enemyPrefab, container),
                onGet: v => v.GameObject.SetActive(true),
                onReturn: v => v.Release(),
                onDispose: v => Object.Destroy(v.GameObject),
                initialSize: 40,
                debugName: "EnemyPool"
            );

            var projectiles = new ObjectPool<SceneView>(
                factory: () => CreateView(projectilePrefab, container),
                onGet: v => v.GameObject.SetActive(true),
                onReturn: v => v.Release(),
                onDispose: v => Object.Destroy(v.GameObject),
                initialSize: 80,
                debugName: "ProjectilePool"
            );

            var fx = new ObjectPool<SceneView>(
                factory: () => CreateView(fxPrefab, container),
                onGet: v => v.GameObject.SetActive(true),
                onReturn: v => v.Release(),
                onDispose: v => Object.Destroy(v.GameObject),
                initialSize: 30,
                debugName: "FXPool"
            );

            return new PoolRegistry(enemies, projectiles, fx);
        }

        // Crea un GameObject nuevo y lo envuelve en SceneView (clase pura).
        private static SceneView CreateView(GameObject prefab, Transform container)
        {
            var instance = Object.Instantiate(prefab, container);
            return new SceneView(instance);
        }
    }
}