// ============================================================
//  TowerConfig.cs  —  Config/
//  ScriptableObject with the stats of a turret type.
// ============================================================

using UnityEngine;

namespace TowerDefense.Config
{
    [CreateAssetMenu(menuName = "TowerDefense/TowerConfig")]
    public sealed class TowerConfig : ScriptableObject
    {
        [Header("Identificacion")]
        public int TowerType = 0;
        public string TowerName = "Torreta basica";

        [Header("Combate")]
        public float Range = 8f;
        public float FireRate = 1f;
        public int Damage = 25;
        public float ProjectileSpeed = 12f;

        [Header("Economia")]
        public int Cost = 50;

        [Header("Prefab")]
        public GameObject Prefab;
    }
}