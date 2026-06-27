// ============================================================
//  TowerConfigBank.cs  —  Config/
//  Groups all available turret types.
// ============================================================

using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Pools;
using TowerDefense.Services;

namespace TowerDefense.Config
{
    [CreateAssetMenu(menuName = "TowerDefense/TowerConfigBank")]
    public sealed class TowerConfigBank : ScriptableObject, ITowerConfigService
    {
        [SerializeField] private TowerConfig[] _towers;
        public TowerConfig[] Towers => _towers;

        // Pools the towers
        private ObjectPool<SceneView>[] _towerPools;

        // ----------------------------------------------------------
        // ITowerConfigService
        // ----------------------------------------------------------
        public TowerConfig GetConfig(int towerType)
        {
            foreach (var t in _towers)
                if (t.TowerType == towerType) return t;
            return null;
        }

        public void InitPools(Transform container)
        {
            _towerPools = new ObjectPool<SceneView>[_towers.Length];
            for (int i = 0; i < _towers.Length; i++)
            {
                var prefab = _towers[i].Prefab;
                var debugName = $"TowerPool_{_towers[i].TowerName}";

                // Capture of the index for the factory closure.
                _towerPools[i] = new ObjectPool<SceneView>(
                    factory: () => new SceneView(Object.Instantiate(prefab, container)),
                    onGet: v => v.GameObject.SetActive(true),
                    onReturn: v => v.Release(),
                    onDispose: v => Object.Destroy(v.GameObject),
                    initialSize: 10,
                    debugName: debugName
                );
            }
        }

        public ObjectPool<SceneView> GetPool(int towerType)
        {
            for (int i = 0; i < _towers.Length; i++)
                if (_towers[i].TowerType == towerType)
                    return _towerPools[i];
            return null;
        }
    }
}