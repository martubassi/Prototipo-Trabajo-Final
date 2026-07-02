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

        private readonly Slider _masterSlider;
        private readonly Slider _musicSlider;
        private readonly Slider _sfxSlider;

        private float _runtimeMasterVol = 0.75f;
        private float _runtimeMusicVol = 0.75f;
        private float _runtimeSfxVol = 0.75f;

        public PauseUIView(
            GameObject pausePanel,
            Button resumeButton,
            Button mainMenuButton,
            Slider masterSlider,
            Slider musicSlider,
            Slider sfxSlider,
            EventBus eventBus)
        {
            _pausePanel = pausePanel;
            _resumeButton = resumeButton;
            _mainMenuButton = mainMenuButton;
            _masterSlider = masterSlider;
            _musicSlider = musicSlider;
            _sfxSlider = sfxSlider;
            _eventBus = eventBus;

            _resumeButton?.onClick.AddListener(OnResumeClicked);
            _mainMenuButton?.onClick.AddListener(OnMainMenuClicked);

            InitializeSlider(_masterSlider, AudioChannel.Master, _runtimeMasterVol);
            InitializeSlider(_musicSlider, AudioChannel.Music, _runtimeMusicVol);
            InitializeSlider(_sfxSlider, AudioChannel.SFX, _runtimeSfxVol);

            _eventBus.Subscribe<PauseStateChangedEvent>(OnPauseStateChanged);
            _pausePanel?.SetActive(false);
        }

        private void InitializeSlider(Slider slider, AudioChannel channel, float currentVolume)
        {
            if (slider == null) return;

            slider.minValue = 0.0001f;
            slider.maxValue = 1f;
            slider.value = currentVolume;

            _eventBus.Fire(new AudioVolumeChangedEvent { Channel = channel, Volume = currentVolume });

            slider.onValueChanged.AddListener((newValue) =>
            {
                switch (channel)
                {
                    case AudioChannel.Master: _runtimeMasterVol = newValue; break;
                    case AudioChannel.Music: _runtimeMusicVol = newValue; break;
                    case AudioChannel.SFX: _runtimeSfxVol = newValue; break;
                }
                _eventBus.Fire(new AudioVolumeChangedEvent { Channel = channel, Volume = newValue });
            });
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
            _masterSlider.onValueChanged.RemoveAllListeners();
            _musicSlider.onValueChanged.RemoveAllListeners();
            _sfxSlider.onValueChanged.RemoveAllListeners();
            PlayerPrefs.Save();
        }
    }
}