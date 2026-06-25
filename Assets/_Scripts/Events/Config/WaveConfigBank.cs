// ============================================================
//  WaveConfigBank.cs  —  Config/
//  ScriptableObject que agrupa todas las waves en orden.
//  Se crea desde Assets > Create > TowerDefense > WaveConfigBank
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