using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Data;
using TowerDefense.Config;
using TowerDefense.Pools;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.Systems
{
    public sealed class WaveSystem : IUpdatable, IWaveService
    {
        private readonly WaveConfigBank _configBank;
        private readonly EventBus _eventBus;
        private readonly ObjectPool<SceneView> _enemyPool;
        private readonly EnemySystem _enemySystem;

        private int _currentWaveIndex = 0;
        private int _enemiesAlive = 0;
        private int _enemiesLeftToSpawn = 0;
        private float _spawnTimer = 0f;
        private float _waveEndTimer = 0f;
        private bool _spawning = false;
        private bool _waitingNextWave = false;
        private bool _gameStarted = false;
        private bool _gameOver = false;

        private const float BETWEEN_WAVE_DELAY = 3f;

        public int CurrentWave => _currentWaveIndex + 1;
        public int TotalWaves => _configBank.Waves.Length;
        public int EnemiesAlive => _enemiesAlive;

        public WaveSystem(WaveConfigBank configBank, EventBus eventBus,
                          ObjectPool<SceneView> enemyPool, EnemySystem enemySystem)
        {
            _configBank = configBank;
            _eventBus = eventBus;
            _enemyPool = enemyPool;
            _enemySystem = enemySystem;

            // Escuchar AMBOS eventos — muerto por torreta o llegó a la base
            _eventBus.Subscribe<EnemyDiedEvent>(OnEnemyRemoved);
            _eventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        public void StartGame()
        {
            _gameStarted = true;
            _currentWaveIndex = 0;
            BeginWave(0);
        }

        public void Tick(float deltaTime)
        {
            if (!_gameStarted || _gameOver) return;

            if (_spawning)
            {
                _spawnTimer -= deltaTime;
                if (_spawnTimer <= 0f && _enemiesLeftToSpawn > 0)
                {
                    SpawnNextEnemy();
                    _spawnTimer = CurrentConfig().SpawnInterval;
                }
                if (_enemiesLeftToSpawn == 0) _spawning = false;
                return;
            }

            if (_enemiesAlive > 0) return;

            if (!_waitingNextWave)
            {
                _waitingNextWave = true;
                _waveEndTimer = BETWEEN_WAVE_DELAY;
                _eventBus.Fire(new WaveClearedEvent
                {
                    WaveIndex = _currentWaveIndex,
                    TotalWaves = TotalWaves
                });
                Debug.Log($"[WaveSystem] Wave {_currentWaveIndex + 1} completada. Siguiente en {BETWEEN_WAVE_DELAY}s");
            }

            _waveEndTimer -= deltaTime;
            if (_waveEndTimer > 0f) return;

            _currentWaveIndex++;
            if (_currentWaveIndex >= TotalWaves)
            {
                _gameOver = true;
                _eventBus.Fire(new GameVictoryEvent());
                Debug.Log("[WaveSystem] ¡Victoria!");
                return;
            }

            _waitingNextWave = false;
            BeginWave(_currentWaveIndex);
        }

        private void BeginWave(int index)
        {
            var config = _configBank.Waves[index];
            _enemiesLeftToSpawn = config.EnemyCount;
            _enemiesAlive = 0;
            _spawnTimer = 0f;
            _spawning = true;

            _eventBus.Fire(new WaveStartedEvent
            {
                WaveIndex = index,
                EnemyCount = config.EnemyCount
            });
            Debug.Log($"[WaveSystem] Iniciando Wave {index + 1} con {config.EnemyCount} enemigos");
        }

        private void SpawnNextEnemy()
        {
            var config = CurrentConfig();
            var spawnPos = config.SpawnPoints[Random.Range(0, config.SpawnPoints.Length)];

            var data = new EnemyData
            {
                Id = GenerateId(),
                Position = spawnPos,
                Health = Mathf.RoundToInt(config.BaseHealth * config.HealthMultiplier),
                MaxHealth = Mathf.RoundToInt(config.BaseHealth * config.HealthMultiplier),
                Speed = config.BaseSpeed * config.SpeedMultiplier,
                BaseDamage = config.BaseDamage,
                Reward = config.GoldReward,
                WaypointIndex = 0
            };

            _enemySystem.SpawnEnemy(data);
            _enemiesAlive++;
            _enemiesLeftToSpawn--;
        }

        // Un enemigo fue eliminado por una torreta
        private void OnEnemyRemoved(EnemyDiedEvent evt)
            => _enemiesAlive = Mathf.Max(0, _enemiesAlive - 1);

        // Un enemigo llegó a la base — también cuenta como "fuera de juego"
        private void OnEnemyReachedBase(EnemyReachedBaseEvent evt)
            => _enemiesAlive = Mathf.Max(0, _enemiesAlive - 1);

        private WaveConfig CurrentConfig() => _configBank.Waves[_currentWaveIndex];

        private static int _idCounter = 0;
        private static int GenerateId() => ++_idCounter;
    }
}