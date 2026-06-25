// ============================================================
//  GameBootstrapper.cs  —  Bootstrap/
//  Clase C# pura. Sin MonoBehaviour.
//
//  La inicialización pesada ahora corre como corutina, dividida
//  en fases, reportando progreso de 0f a 1f via callback.
// ============================================================

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Config;
using TowerDefense.Systems;
using TowerDefense.Pools;
using TowerDefense.Services;
using TowerDefense.UI;

namespace TowerDefense.Bootstrap
{
    public sealed class GameBootstrapper
    {
        public PoolRegistry Pools { get; private set; }

        // Dependencias guardadas en el constructor — nada pesado todavia
        private readonly UpdateManager _updateManager;
        private readonly WaveConfigBank _waveConfigBank;
        private readonly TowerConfigBank _towerConfigBank;
        private readonly Vector3[] _waypointPositions;
        private readonly GameObject _enemyPrefab;
        private readonly GameObject _projectilePrefab;
        private readonly GameObject _fxPrefab;
        private readonly Transform _poolContainer;
        private readonly Canvas _gameCanvas;
        private readonly Camera _gameCamera;
        private readonly LayerMask _terrainLayer;

        // Infraestructura — se crea en la primera fase
        private EventBus _eventBus;
        private ServiceLocator _serviceLocator;

        // Sistemas — guardados para registrarlos y para Dispose si hiciera falta
        private GridSystem _gridSystem;
        private EnemySystem _enemySystem;
        private ProjectileSystem _projectileSystem;
        private TowerSystem _towerSystem;
        private WaveSystem _waveSystem;
        private BaseSystem _baseSystem;
        private EconomySystem _economySystem;
        private InputSystem _inputSystem;
        private PauseSystem _pauseSystem;

        // Vistas UI — guardadas para Dispose
        private HUDView _hud;
        private PauseUIView _pauseUI;
        private GameOverUIView _gameOverUI;
        private TowerSelectionUIView _towerSelectionUI;

        // ----------------------------------------------------------
        // Constructor — SOLO guarda referencias. Nada de Instantiate,
        // nada de new de sistemas. Esto es lo que lo hace seguro de
        // llamar desde Awake() sin trabar el frame.
        // ----------------------------------------------------------
        public GameBootstrapper(
            UpdateManager updateManager,
            WaveConfigBank waveConfigBank,
            TowerConfigBank towerConfigBank,
            Vector3[] waypointPositions,
            GameObject enemyPrefab,
            GameObject projectilePrefab,
            GameObject fxPrefab,
            Transform poolContainer,
            Canvas gameCanvas,
            Camera gameCamera,
            LayerMask terrainLayer)
        {
            _updateManager = updateManager;
            _waveConfigBank = waveConfigBank;
            _towerConfigBank = towerConfigBank;
            _waypointPositions = waypointPositions;
            _enemyPrefab = enemyPrefab;
            _projectilePrefab = projectilePrefab;
            _fxPrefab = fxPrefab;
            _poolContainer = poolContainer;
            _gameCanvas = gameCanvas;
            _gameCamera = gameCamera;
            _terrainLayer = terrainLayer;
        }

        // ----------------------------------------------------------
        // Inicialización real, como corutina por fases.
        // onProgress reporta un valor 0f -> 1f.
        // ----------------------------------------------------------
        public IEnumerator InitializeAsync(Action<float> onProgress)
        {
            // --- Fase 0: validar dependencias críticas ANTES de tocar nada ---
            // Esto evita el error "Object is null" en Instantiate: si algo
            // crítico falta, fallamos rápido y con un mensaje claro.
            if (!ValidateDependencies())
            {
                Debug.LogError("[GameBootstrapper] Faltan dependencias criticas. Abortando inicializacion.");
                yield break;
            }
            onProgress?.Invoke(0.05f);
            yield return null;

            // --- Fase 1: Infraestructura ---
            _eventBus = new EventBus();
            _serviceLocator = new ServiceLocator();
            onProgress?.Invoke(0.10f);
            yield return null;

            // --- Fase 2: Pools (lo más pesado, instancia GameObjects) ---
            Pools = PoolFactory.CreateAll(
                _enemyPrefab, _projectilePrefab, _fxPrefab, _poolContainer);
            onProgress?.Invoke(0.35f);
            Debug.Log("Progress 35%");
            yield return null;

            _towerConfigBank.InitPools(_poolContainer);
            onProgress?.Invoke(0.45f);
            Debug.Log("Progress 45%");
            yield return null;

            // --- Fase 3: Sistemas ---
            _gridSystem = new GridSystem(cellSize: 2f);
            _gridSystem.RegisterPath(_waypointPositions);

            _enemySystem = new EnemySystem(_eventBus, Pools.Enemies, Pools.FX, _waypointPositions);
            _projectileSystem = new ProjectileSystem(_eventBus, Pools.Projectiles, Pools.FX, _enemySystem);
            _towerSystem = new TowerSystem(_eventBus, _enemySystem, Pools.Projectiles, _towerConfigBank, _gridSystem);
            _waveSystem = new WaveSystem(_waveConfigBank, _eventBus, Pools.Enemies, _enemySystem);
            _baseSystem = new BaseSystem(_eventBus, maxHealth: 20);
            _economySystem = new EconomySystem(_eventBus, startingGold: 150);
            _inputSystem = new InputSystem(_eventBus, _gameCamera, _terrainLayer);
            _pauseSystem = new PauseSystem(_updateManager, _eventBus);

            onProgress?.Invoke(0.60f);
            Debug.Log("Progress 60%");
            yield return null;

            // --- Fase 4: UpdateManager ---
            _updateManager.Register(_inputSystem);
            _updateManager.Register(_enemySystem);
            _updateManager.Register(_projectileSystem);
            _updateManager.Register(_towerSystem);
            _updateManager.RegisterLowFrequency(_waveSystem);
            _updateManager.SetLowFrequencyInterval(0.1f);

            onProgress?.Invoke(0.65f);
            Debug.Log("Progress 65%");
            yield return null;

            // --- Fase 5: ServiceLocator ---
            _serviceLocator.Register<IWaveService>(_waveSystem);
            _serviceLocator.Register<IEnemyService>(_enemySystem);
            _serviceLocator.Register<ITowerService>(_towerSystem);
            _serviceLocator.Register<IBaseService>(_baseSystem);
            _serviceLocator.Register<IEconomyService>(_economySystem);
            _serviceLocator.Register<IGridService>(_gridSystem);
            _serviceLocator.Register<ITowerConfigService>(_towerConfigBank);

            onProgress?.Invoke(0.70f);
            yield return null;

            // --- Fase 6: UI ---
            yield return InitUIAsync(_gameCanvas, _eventBus, _serviceLocator, p =>
                onProgress?.Invoke(0.70f + p * 0.25f) // 0.70 -> 0.95
            );

            // --- Fase 7: Arrancar el juego ---
            _waveSystem.StartGame();
            onProgress?.Invoke(1f);
        }

        // ----------------------------------------------------------
        // Validación temprana — esto te hubiera atajado el bug del
        // prefab null mucho antes, con un mensaje claro en consola.
        // ----------------------------------------------------------
        private bool ValidateDependencies()
        {
            bool ok = true;
            if (_updateManager == null) { Debug.LogError("[GameBootstrapper] UpdateManager null"); ok = false; }
            if (_waveConfigBank == null) { Debug.LogError("[GameBootstrapper] WaveConfigBank null"); ok = false; }
            if (_towerConfigBank == null) { Debug.LogError("[GameBootstrapper] TowerConfigBank null"); ok = false; }
            if (_enemyPrefab == null) { Debug.LogError("[GameBootstrapper] EnemyPrefab null"); ok = false; }
            if (_projectilePrefab == null) { Debug.LogError("[GameBootstrapper] ProjectilePrefab null"); ok = false; }
            if (_fxPrefab == null) { Debug.LogError("[GameBootstrapper] FxPrefab null"); ok = false; }
            if (_poolContainer == null) { Debug.LogError("[GameBootstrapper] PoolContainer null"); ok = false; }
            if (_gameCanvas == null) { Debug.LogError("[GameBootstrapper] GameCanvas null"); ok = false; }
            if (_gameCamera == null) { Debug.LogError("[GameBootstrapper] GameCamera null"); ok = false; }
            return ok;
        }

        // ----------------------------------------------------------
        // Busca componentes en el Canvas e instancia cada vista UI.
        // Ahora es corutina para poder ceder el frame entre paneles
        // y reportar progreso parcial.
        // ----------------------------------------------------------
        private IEnumerator InitUIAsync(Canvas canvas, EventBus eventBus, ServiceLocator locator, Action<float> onProgress)
        {
            if (canvas == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // --- HUD ---
            var hudRoot = canvas.transform.Find("HUD");
            if (hudRoot != null)
            {
                _hud = new HUDView(
                    waveText: hudRoot.Find("WaveText")?.GetComponent<TextMeshProUGUI>(),
                    enemiesText: hudRoot.Find("EnemiesText")?.GetComponent<TextMeshProUGUI>(),
                    goldText: hudRoot.Find("GoldText")?.GetComponent<TextMeshProUGUI>(),
                    baseHealthSlider: hudRoot.Find("BaseHealthSlider")?.GetComponent<Slider>(),
                    baseHealthText: hudRoot.Find("BaseHealthText")?.GetComponent<TextMeshProUGUI>(),
                    eventBus: eventBus,
                    locator: locator
                );
            }
            onProgress?.Invoke(0.25f);
            yield return null;

            // --- Pausa ---
            var pauseRoot = canvas.transform.Find("PausePanel");
            if (pauseRoot != null)
            {
                _pauseUI = new PauseUIView(
                    pausePanel: pauseRoot.gameObject,
                    resumeButton: pauseRoot.Find("ResumeButton")?.GetComponent<Button>(),
                    mainMenuButton: pauseRoot.Find("MainMenuButton")?.GetComponent<Button>(),
                    eventBus: eventBus
                );
            }
            onProgress?.Invoke(0.5f);
            yield return null;

            // --- Game Over ---
            var gameOverRoot = canvas.transform.Find("GameOverPanel");
            if (gameOverRoot != null)
            {
                _gameOverUI = new GameOverUIView(
                    panel: gameOverRoot.gameObject,
                    titleText: gameOverRoot.Find("TitleText")?.GetComponent<TextMeshProUGUI>(),
                    subtitleText: gameOverRoot.Find("SubtitleText")?.GetComponent<TextMeshProUGUI>(),
                    restartButton: gameOverRoot.Find("RestartButton")?.GetComponent<Button>(),
                    mainMenuButton: gameOverRoot.Find("MainMenuButton")?.GetComponent<Button>(),
                    eventBus: eventBus
                );
            }
            onProgress?.Invoke(0.75f);
            yield return null;

            // --- Tower Selection ---
            var towerSelRoot = canvas.transform.Find("TowerSelection");
            if (towerSelRoot != null)
            {
                var towerButtonPrefab = Resources.Load<GameObject>("_UI/ButtonPrefab");
                if (towerButtonPrefab == null)
                {
                    Debug.LogError("[GameBootstrapper] No se encontro 'Resources/_UI/ButtonPrefab'. " +
                                    "Verifica que el prefab exista en esa ruta exacta dentro de una carpeta Resources.");
                }
                else
                {
                    _towerSelectionUI = new TowerSelectionUIView(
                        buttonContainer: towerSelRoot.Find("ButtonContainer"),
                        towerButtonPrefab: towerButtonPrefab,
                        feedbackText: towerSelRoot.Find("FeedbackText")?.GetComponent<TextMeshProUGUI>(),
                        previewIndicator: GameObject.Find("PlacementPreview"),
                        eventBus: eventBus,
                        locator: locator
                    );
                }
            }
            onProgress?.Invoke(1f);
        }

        // ----------------------------------------------------------
        // Limpieza — llamado desde GameInstaller.OnDestroy()
        // ----------------------------------------------------------
        public void Dispose()
        {
            _hud?.Dispose();
            _pauseUI?.Dispose();
            _gameOverUI?.Dispose();
            _towerSelectionUI?.Dispose();
            Pools?.Dispose();
        }
    }
}