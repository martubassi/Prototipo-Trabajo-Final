// ============================================================
//  EventBus.cs  —  Core/
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers
            = new Dictionary<Type, List<Delegate>>(16);

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (!_handlers.ContainsKey(type))
                _handlers[type] = new List<Delegate>(4);
            _handlers[type].Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (_handlers.TryGetValue(type, out var list))
                list.Remove(handler);
        }

        public void Fire<T>(T evt) where T : struct
        {
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var list)) return;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] is Action<T> action) action(evt);
        }

        public void Clear() => _handlers.Clear();
    }
}

// ============================================================
//  All game events
// ============================================================

namespace TowerDefense.Events
{
    // --- Enemies ---
    public struct EnemyDiedEvent
    {
        public int EnemyId;
        public Vector3 Position;
        public int Reward;
    }

    public struct EnemyReachedBaseEvent
    {
        public int EnemyId;
        public int Damage;
    }

    // --- Waves ---
    public struct WaveStartedEvent
    {
        public int WaveIndex;
        public int EnemyCount;
    }

    public struct WaveClearedEvent
    {
        public int WaveIndex;
        public int TotalWaves;
    }

    public struct GameVictoryEvent { }

    // --- Base ---
    public struct BaseDamagedEvent
    {
        public int CurrentHealth;
        public int MaxHealth;
        public int DamageTaken;
    }

    public struct PlayerDiedEvent { }

    // --- Proyectiles ---
    public struct ProjectileSpawnedEvent
    {
        public int ProjectileId;
        public Vector3 OriginPosition;
        public int TargetEnemyId;
        public Vector3 TargetPosition;
        public float Speed;
        public int Damage;
    }

    public struct ProjectileHitEvent
    {
        public int ProjectileId;
        public int TargetEnemyId;
        public Vector3 HitPosition;
        public int Damage;
    }

    // --- Towers ---
    public struct TowerPlacementRequestEvent
    {
        public Vector2Int GridCell;
        public int TowerType;
    }

    public struct TowerPlacedEvent
    {
        public int TowerId;
        public int TowerType;
        public Vector3 Position;
        public int Cost;
    }

    public struct TowerPlacementFailedEvent
    {
        public string Reason;
    }

    // --- Economy ---
    public struct GoldChangedEvent
    {
        public int CurrentGold;
    }
    // --- Input / Pause ---

    /// <summary>The player pressed Escape.</summary>
    public struct PauseRequestedEvent
    {

    }

    /// <summary>The pause state changed.</summary>
    public struct PauseStateChangedEvent
    {
        public bool IsPaused;
    }

    /// <summary>The UI selected a type of turret to place.</summary>
    public struct TowerTypeSelectedEvent
    {
        public int TowerType;
    }

    /// <summary>The player cancelled the placement (right-click).</summary>
    public struct TowerPlacementCancelledEvent
    {

    }

    /// <summary>The InputSystem detected a hover over the terrain with the turret selected.</summary>
    public struct PlacementPreviewEvent
    {
        public UnityEngine.Vector3 HitPoint;
    }

    /// <summary>The InputSystem detected a left-click on the terrain.</summary>
    public struct PlacementClickedEvent
    {
        public UnityEngine.Vector3 HitPoint;
        public int TowerType;
    }

    /// <summary>Request to hide UI feedback after N seconds.</summary>
    public struct UIFeedbackAutoHideEvent
    {
        public float DelaySeconds;
    }
}

