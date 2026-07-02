// ============================================================
//  EnemyData.cs  —  Data/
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
        public int Reward;       
        public int BaseDamage;   
        public int WaypointIndex;
    }
}