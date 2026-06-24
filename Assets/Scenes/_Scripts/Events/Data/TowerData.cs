// ============================================================
//  TowerData.cs  —  Data/
// ============================================================

using UnityEngine;

namespace TowerDefense.Data
{
    public struct TowerData
    {
        public int Id;
        public int Type;
        public Vector3 Position;
        public float Range;
        public float FireRate;
        public float FireCooldown;
        public int Damage;
        public float ProjectileSpeed;
    }
}