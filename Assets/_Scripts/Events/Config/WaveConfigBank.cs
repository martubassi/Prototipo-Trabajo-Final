// ============================================================
//  WaveConfigBank.cs  —  Config/
//  ScriptableObject that groups all the waves in order.
// ============================================================

using UnityEngine;

namespace TowerDefense.Config
{
    [CreateAssetMenu(menuName = "TowerDefense/WaveConfigBank")]
    public sealed class WaveConfigBank : ScriptableObject
    {
        public WaveConfig[] Waves;
    }
}