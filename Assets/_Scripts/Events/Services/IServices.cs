// ============================================================
//  IServices.cs  —  Services/
// ============================================================

using UnityEngine;
using TowerDefense.Data;

namespace TowerDefense.Services
{
    public interface IWaveService
    {
        int CurrentWave { get; }
        int TotalWaves { get; }
        int EnemiesAlive { get; }
        void StartGame();
    }

    public interface IEnemyService
    {
        int ActiveCount { get; }
        bool TryGetEnemyInRange(Vector3 origin, float range,
                                out EnemyData target, out int index);
        bool TryGetPositionById(int id, out Vector3 pos);
    }

    public interface ITowerService
    {
        int TowerCount { get; }
    }

    public interface IBaseService
    {
        int CurrentHealth { get; }
        int MaxHealth { get; }
    }

    public interface IEconomyService
    {
        int Gold { get; }
        bool CanAfford(int cost);
    }

    public interface IGridService
    {
        bool TryGetPlacementPosition(Vector3 hitPoint,
                                     out Vector3 snappedPos,
                                     out Vector2Int cell);
        bool IsCellAvailable(Vector2Int cell);
    }

    public interface ITowerConfigService
    {
        TowerDefense.Config.TowerConfig[] Towers { get; }
    }
}

