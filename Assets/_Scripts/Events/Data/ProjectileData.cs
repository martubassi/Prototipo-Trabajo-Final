// ============================================================
//  ProjectileData.cs  —  Data/
// ============================================================

using UnityEngine;

namespace TowerDefense.Data
{
    public struct ProjectileData
    {
        public int Id;
        public Vector3 Position;
        public int TargetEnemyId;
        public Vector3 TargetPosition;
        public float Speed;
        public int Damage;
        public float Lifetime;
    }
}