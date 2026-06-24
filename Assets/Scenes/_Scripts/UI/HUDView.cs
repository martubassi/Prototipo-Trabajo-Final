// ============================================================
//  HUDView.cs  —  UI/
//
//  Recibe referencias a componentes UI por constructor.
//  GameBootstrapper las busca en el Canvas con GetComponent
//  y se las pasa al instanciar esta clase.
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.UI
{
    public sealed class HUDView
    {
        // ----------------------------------------------------------
        // Referencias UI — asignadas por constructor
        // ----------------------------------------------------------
        private readonly TextMeshProUGUI _waveText;
        private readonly TextMeshProUGUI _enemiesText;
        private readonly TextMeshProUGUI _goldText;
        private readonly Slider _baseHealthSlider;
        private readonly TextMeshProUGUI _baseHealthText;

        private readonly EventBus _eventBus;
        private readonly ServiceLocator _locator;

        // ----------------------------------------------------------
        // Constructor
        // ----------------------------------------------------------
        public HUDView(
            TextMeshProUGUI waveText,
            TextMeshProUGUI enemiesText,
            TextMeshProUGUI goldText,
            Slider baseHealthSlider,
            TextMeshProUGUI baseHealthText,
            EventBus eventBus,
            ServiceLocator locator)
        {
            _waveText = waveText;
            _enemiesText = enemiesText;
            _goldText = goldText;
            _baseHealthSlider = baseHealthSlider;
            _baseHealthText = baseHealthText;
            _eventBus = eventBus;
            _locator = locator;

            _eventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            _eventBus.Subscribe<WaveClearedEvent>(OnWaveCleared);
            _eventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            _eventBus.Subscribe<BaseDamagedEvent>(OnBaseDamaged);
            _eventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);

            RefreshAll();
        }

        // ----------------------------------------------------------
        // Handlers
        // ----------------------------------------------------------
        private void OnWaveStarted(WaveStartedEvent evt)
        {
            _waveText?.SetText($"Wave {evt.WaveIndex + 1}");
            _enemiesText?.SetText($"Enemigos: {evt.EnemyCount}");
        }

        private void OnWaveCleared(WaveClearedEvent evt)
        {
            _waveText?.SetText($"Wave {evt.WaveIndex + 1} completada!");
            _enemiesText?.SetText("Enemigos: 0");
        }

        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            var s = _locator.TryGet<IEnemyService>();
            if (s != null) _enemiesText?.SetText($"Enemigos: {s.ActiveCount}");
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent evt)
        {
            var s = _locator.TryGet<IEnemyService>();
            if (s != null) _enemiesText?.SetText($"Enemigos: {s.ActiveCount}");
        }

        private void OnBaseDamaged(BaseDamagedEvent evt)
        {
            if (_baseHealthSlider != null)
            {
                _baseHealthSlider.maxValue = evt.MaxHealth;
                _baseHealthSlider.value = evt.CurrentHealth;
            }
            _baseHealthText?.SetText($"{evt.CurrentHealth} / {evt.MaxHealth}");
        }

        private void OnGoldChanged(GoldChangedEvent evt)
            => _goldText?.SetText($"Oro: {evt.CurrentGold}");

        private void RefreshAll()
        {
            var wave = _locator.TryGet<IWaveService>();
            var enemies = _locator.TryGet<IEnemyService>();
            var base_ = _locator.TryGet<IBaseService>();
            var economy = _locator.TryGet<IEconomyService>();

            if (wave != null) _waveText?.SetText($"Wave {wave.CurrentWave}");
            if (enemies != null) _enemiesText?.SetText($"Enemigos: {enemies.ActiveCount}");
            if (economy != null) _goldText?.SetText($"Oro: {economy.Gold}");
            if (base_ != null)
            {
                if (_baseHealthSlider != null)
                {
                    _baseHealthSlider.maxValue = base_.MaxHealth;
                    _baseHealthSlider.value = base_.CurrentHealth;
                }
                _baseHealthText?.SetText($"{base_.CurrentHealth} / {base_.MaxHealth}");
            }
        }

        // ----------------------------------------------------------
        // Limpieza — llamar desde GameBootstrapper si se destruye la escena
        // ----------------------------------------------------------
        public void Dispose()
        {
            _eventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            _eventBus.Unsubscribe<WaveClearedEvent>(OnWaveCleared);
            _eventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            _eventBus.Unsubscribe<BaseDamagedEvent>(OnBaseDamaged);
            _eventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
        }
    }
}