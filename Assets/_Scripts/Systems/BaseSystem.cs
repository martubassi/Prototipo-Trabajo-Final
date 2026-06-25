// ============================================================
//  BaseSystem.cs  —  Systems/
//  Clase C# pura. Sin IUpdatable — solo reactivo a eventos.
//  Implementa IBaseService.
// ============================================================

using TowerDefense.Core;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.Systems
{
    public sealed class BaseSystem : IBaseService
    {
        private readonly EventBus _eventBus;

        private int _currentHealth;
        private bool _defeated = false;

        // IBaseService
        public int CurrentHealth => _currentHealth;
        public int MaxHealth { get; }

        public BaseSystem(EventBus eventBus, int maxHealth)
        {
            _eventBus = eventBus;
            MaxHealth = maxHealth;
            _currentHealth = maxHealth;

            _eventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent evt)
        {
            if (_defeated) return;

            _currentHealth -= evt.Damage;
            if (_currentHealth < 0) _currentHealth = 0;

            _eventBus.Fire(new BaseDamagedEvent
            {
                CurrentHealth = _currentHealth,
                MaxHealth = MaxHealth,
                DamageTaken = evt.Damage
            });

            if (_currentHealth <= 0)
            {
                _defeated = true;
                _eventBus.Fire(new PlayerDiedEvent());
            }
        }
    }
}