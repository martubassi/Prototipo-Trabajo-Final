// ============================================================
//  WaveConfig.cs  —  Config/
//  ScriptableObject containing the configuration for a wave.
// ============================================================

using UnityEngine;

namespace TowerDefense.Config
{
    [CreateAssetMenu(menuName = "TowerDefense/WaveConfig")]
    public sealed class WaveConfig : ScriptableObject
    {
        [Header("Enemigos")]
        public int EnemyCount = 10;
        public float SpawnInterval = 1f;

        [Header("Stats base")]
        public int BaseHealth = 100;
        public float BaseSpeed = 3f;
        public int BaseDamage = 1;
        public int GoldReward = 10;

        [Header("Multiplicadores de dificultad")]
        public float HealthMultiplier = 1f;
        public float SpeedMultiplier = 1f;

        [Header("Puntos de spawn (posiciones en el mapa)")]
        public Vector3[] SpawnPoints = { Vector3.zero };
    }
}