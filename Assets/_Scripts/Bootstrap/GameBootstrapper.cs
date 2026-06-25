// ============================================================
//  GameBootstrapper.cs  —  Bootstrap/
//  Clase C# pura. Sin MonoBehaviour.
//  Instancia las vistas UI como clases C# puras pasandoles
//  referencias a componentes Unity buscadas en el Canvas.
// ============================================================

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
        public PoolRegistry Pools { get; }

        // Vistas UI — guardadas para Dispose
        private HUDView _hud;
        private PauseUIView _pauseUI;
        private GameOverUIView _gameOverUI;
        private TowerSelectionUIView _towerSelectionUI;
        private AudioManager _audioManager;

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
            // 1. Infraestructura
            var eventBus = new EventBus();
            var serviceLocator = new ServiceLocator();

            // 2. Pools
            Pools = PoolFactory.CreateAll(
                enemyPrefab, projectilePrefab, fxPrefab, poolContainer);
            towerConfigBank.InitPools(poolContainer);

            // 3. Sistemas
            var gridSystem = new GridSystem(cellSize: 2f);
            gridSystem.RegisterPath(waypointPositions);

            var enemySystem = new EnemySystem(eventBus, Pools.Enemies,
                                                   Pools.FX, waypointPositions);
            var projectileSystem = new ProjectileSystem(eventBus, Pools.Projectiles,
                                                        Pools.FX, enemySystem);
            var towerSystem = new TowerSystem(eventBus, enemySystem, Pools.Projectiles,
                                                   towerConfigBank, gridSystem);
            var waveSystem = new WaveSystem(waveConfigBank, eventBus,
                                                  Pools.Enemies, enemySystem);
            var baseSystem = new BaseSystem(eventBus, maxHealth: 20);
            var economySystem = new EconomySystem(eventBus, startingGold: 150);
            var inputSystem = new InputSystem(eventBus, gameCamera, terrainLayer);
            var pauseSystem = new PauseSystem(updateManager, eventBus);
            _audioManager = new AudioManager(eventBus);

            // 4. UpdateManager
            updateManager.Register(inputSystem);
            updateManager.Register(enemySystem);
            updateManager.Register(projectileSystem);
            updateManager.Register(towerSystem);
            updateManager.RegisterLowFrequency(waveSystem);
            updateManager.SetLowFrequencyInterval(0.1f);

            // 5. ServiceLocator
            serviceLocator.Register<IWaveService>(waveSystem);
            serviceLocator.Register<IEnemyService>(enemySystem);
            serviceLocator.Register<ITowerService>(towerSystem);
            serviceLocator.Register<IBaseService>(baseSystem);
            serviceLocator.Register<IEconomyService>(economySystem);
            serviceLocator.Register<IGridService>(gridSystem);
            serviceLocator.Register<ITowerConfigService>(towerConfigBank);

            // 6. UI — clases C# puras, reciben referencias del Canvas
            InitUI(gameCanvas, eventBus, serviceLocator);

            // 7. Arrancar
            waveSystem.StartGame();
        }

        // ----------------------------------------------------------
        // Busca componentes en el Canvas y los pasa por constructor
        // a cada vista UI (clase C# pura, sin MB)
        // ----------------------------------------------------------
        private void InitUI(Canvas canvas, EventBus eventBus, ServiceLocator locator)
        {
            if (canvas == null) return;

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

            // --- Tower Selection ---
            var towerSelRoot = canvas.transform.Find("TowerSelection");
            if (towerSelRoot != null)
            {
                _towerSelectionUI = new TowerSelectionUIView(
                    buttonContainer: towerSelRoot.Find("ButtonContainer"),
                    towerButtonPrefab: Resources.Load<GameObject>("_UI/ButtonPrefab"),
                    feedbackText: towerSelRoot.Find("FeedbackText")?.GetComponent<TextMeshProUGUI>(),
                    previewIndicator: GameObject.Find("PlacementPreview"),
                    eventBus: eventBus,
                    locator: locator
                );
            }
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
            _audioManager?.Dispose();
            Pools.Dispose();
        }
    }
}