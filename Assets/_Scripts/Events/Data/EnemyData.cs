// ============================================================
//  EnemyData.cs  —  Data/
//  Struct de datos de un enemigo activo.
//  Sin MonoBehaviour, sin Unity (excepto Vector3).
// ============================================================

using UnityEngine;

namespace TowerDefense.Data
{
    public struct EnemyData
    {
        public int Id;
        public Vector3 Position;
        public int Health;
        public int MaxHealth;
        public float Speed;
        public int Reward;       // oro que da al morir
        public int BaseDamage;   // daño a la base al llegar
        public int WaypointIndex;
    }
}