// ============================================================
//  EconomySystem.cs  —  Systems/
//  Clase C# pura. Sin IUpdatable — solo reactivo a eventos.
//  Implementa IEconomyService.
// ============================================================

using TowerDefense.Core;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.Systems
{
    public sealed class EconomySystem : IEconomyService
    {
        private readonly EventBus _eventBus;

        private int _gold;

        // IEconomyService
        public int Gold => _gold;
        public bool CanAfford(int cost) => _gold >= cost;

        public EconomySystem(EventBus eventBus, int startingGold)
        {
            _eventBus = eventBus;
            _gold = startingGold;

            _eventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBus.Subscribe<TowerPlacedEvent>(OnTowerPlaced);
        }

        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            _gold += evt.Reward;
            _eventBus.Fire(new GoldChangedEvent { CurrentGold = _gold });
        }

        private void OnTowerPlaced(TowerPlacedEvent evt)
        {
            _gold -= evt.Cost;
            if (_gold < 0) _gold = 0;
            _eventBus.Fire(new GoldChangedEvent { CurrentGold = _gold });
        }
    }
}