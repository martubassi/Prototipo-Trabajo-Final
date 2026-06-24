// ============================================================
//  TowerConfig.cs  —  Config/
//  ScriptableObject con los stats de un tipo de torreta.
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
        public float FireRate = 1f;    // disparos por segundo
        public int Damage = 25;
        public float ProjectileSpeed = 12f;

        [Header("Economia")]
        public int Cost = 50;

        [Header("Prefab")]
        public GameObject Prefab;
    }
}