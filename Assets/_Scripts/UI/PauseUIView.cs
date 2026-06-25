// ============================================================
//  PauseUIView.cs  —  UI/
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TowerDefense.Core;
using TowerDefense.Events;

namespace TowerDefense.UI
{
    public sealed class PauseUIView
    {
        private readonly GameObject _pausePanel;
        private readonly Button _resumeButton;
        private readonly Button _mainMenuButton;
        private readonly EventBus _eventBus;

        public PauseUIView(
            GameObject pausePanel,
            Button resumeButton,
            Button mainMenuButton,
            EventBus eventBus)
        {
            _pausePanel = pausePanel;
            _resumeButton = resumeButton;
            _mainMenuButton = mainMenuButton;
            _eventBus = eventBus;

            _eventBus.Subscribe<PauseStateChangedEvent>(OnPauseStateChanged);

            _resumeButton?.onClick.AddListener(OnResumeClicked);
            _mainMenuButton?.onClick.AddListener(OnMainMenuClicked);

            _pausePanel?.SetActive(false);
            Debug.Log($"PausePanel = {_pausePanel == null}");
        }

        private void OnPauseStateChanged(PauseStateChangedEvent evt)
            => _pausePanel?.SetActive(evt.IsPaused);

        private void OnResumeClicked()
            => _eventBus.Fire(new PauseRequestedEvent());

        private void OnMainMenuClicked()
            => SceneManager.LoadScene("MainMenu");

        public void Dispose()
        {
            _eventBus.Unsubscribe<PauseStateChangedEvent>(OnPauseStateChanged);
            _resumeButton?.onClick.RemoveListener(OnResumeClicked);
            _mainMenuButton?.onClick.RemoveListener(OnMainMenuClicked);
        }
    }
}