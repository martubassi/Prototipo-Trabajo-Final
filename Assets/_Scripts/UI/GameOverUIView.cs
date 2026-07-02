// ============================================================
//  GameOverUIView.cs  —  UI/
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using TowerDefense.Core;
using TowerDefense.Events;

namespace TowerDefense.UI
{
    public sealed class GameOverUIView
    {
        private readonly GameObject _panel;
        private readonly TextMeshProUGUI _titleText;
        private readonly TextMeshProUGUI _subtitleText;
        private readonly Button _restartButton;
        private readonly Button _mainMenuButton;
        private readonly EventBus _eventBus;

        public GameOverUIView(
            GameObject panel,
            TextMeshProUGUI titleText,
            TextMeshProUGUI subtitleText,
            Button restartButton,
            Button mainMenuButton,
            EventBus eventBus)
        {
            _panel = panel;
            _titleText = titleText;
            _subtitleText = subtitleText;
            _restartButton = restartButton;
            _mainMenuButton = mainMenuButton;
            _eventBus = eventBus;

            _eventBus.Subscribe<GameVictoryEvent>(OnVictory);
            _eventBus.Subscribe<PlayerDiedEvent>(OnDefeat);

            _restartButton?.onClick.AddListener(Restart);
            _mainMenuButton?.onClick.AddListener(GoToMainMenu);

            _panel?.SetActive(false);
        }

        private void OnVictory(GameVictoryEvent evt)
        {
            _panel?.SetActive(true);
            _titleText?.SetText("VICTORY");
            _subtitleText?.SetText("You eliminated all the enemies.");
        }

        private void OnDefeat(PlayerDiedEvent evt)
        {
            _panel?.SetActive(true);
            _titleText?.SetText("DEFEAT");
            _subtitleText?.SetText("The base was destroyed.");
        }

        private void Restart()
            => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        private void GoToMainMenu()
            => SceneManager.LoadScene("MainMenu");

        public void Dispose()
        {
            _eventBus.Unsubscribe<GameVictoryEvent>(OnVictory);
            _eventBus.Unsubscribe<PlayerDiedEvent>(OnDefeat);
            _restartButton?.onClick.RemoveListener(Restart);
            _mainMenuButton?.onClick.RemoveListener(GoToMainMenu);
        }
    }
}