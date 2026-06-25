// ============================================================
//  MainMenuView.cs  —  UI/
//  IMPORTANTE: esta clase va en la escena "MainMenu" que es
//  independiente. Necesita su propio instalador minimo.
//  MainMenuInstaller (MB) la instancia pasandole los botones.
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace TowerDefense.UI
{
    public sealed class MainMenuView
    {
        private readonly Button _startButton;
        private readonly Button _quitButton;
        private readonly string _gameSceneName;

        public MainMenuView(Button startButton, Button quitButton,
                            string gameSceneName = "GameScene")
        {
            _startButton = startButton;
            _quitButton = quitButton;
            _gameSceneName = gameSceneName;

            _startButton?.onClick.AddListener(StartGame);
            _quitButton?.onClick.AddListener(QuitGame);
        }

        private void StartGame() => SceneManager.LoadScene(_gameSceneName);

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Dispose()
        {
            _startButton?.onClick.RemoveListener(StartGame);
            _quitButton?.onClick.RemoveListener(QuitGame);
        }
    }
}