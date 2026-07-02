using UnityEngine;
using UnityEngine.Audio;
using TowerDefense.Core;
using TowerDefense.Events;

namespace TowerDefense.Systems
{
    public sealed class AudioManager : System.IDisposable
    {
        private readonly EventBus _eventBus;
        private GameObject _audioContainer;
        private AudioSource _musicSource;
        private AudioSource[] _sfxSources;

        private AudioClip _musicGameplay;
        private AudioClip _musicVictory;
        private AudioClip _musicDefeat;
        private AudioClip _sfxEnemyDie;
        private AudioClip _sfxEnemySpawn;
        private AudioClip _sfxTowerShoot;
        private AudioClip _sfxProjectileHit;
        private AudioClip _sfxBaseHit;

        private AudioMixer _mixer;
        private const string MASTER_PARAM = "MasterVolume";
        private const string MUSIC_PARAM = "MusicVolume";
        private const string SFX_PARAM = "SFXVolume";

        private int _sfxIndex = 0;
        private float _basePitch = 1f;
        private bool _paused = false;

        public AudioManager(EventBus eventBus)
        {
            _eventBus = eventBus;
            LoadResources();
            CreateAudioSources();
            SubscribeEvents();
            PlayMusic(_musicGameplay);
        }

        private void LoadResources()
        {
            _mixer = Resources.Load<AudioMixer>("Audio/MainAudioMixer");
            _musicGameplay = Resources.Load<AudioClip>("Audio/mus_gameplay");
            _musicVictory = Resources.Load<AudioClip>("Audio/mus_victory");
            _musicDefeat = Resources.Load<AudioClip>("Audio/mus_defeat");
            _sfxEnemyDie = Resources.Load<AudioClip>("Audio/sfx_enemy_die");
            _sfxEnemySpawn = Resources.Load<AudioClip>("Audio/sfx_enemy_spawn");
            _sfxTowerShoot = Resources.Load<AudioClip>("Audio/sfx_tower_shoot");
            _sfxProjectileHit = Resources.Load<AudioClip>("Audio/sfx_projectile_hit");
            _sfxBaseHit = Resources.Load<AudioClip>("Audio/sfx_base_hit");
        }

        private void CreateAudioSources()
        {
            _audioContainer = new GameObject("[AudioSystem]");
            Object.DontDestroyOnLoad(_audioContainer);

            AudioMixerGroup[] musicGroups = _mixer != null ? _mixer.FindMatchingGroups("Music") : null;
            AudioMixerGroup[] sfxGroups = _mixer != null ? _mixer.FindMatchingGroups("SFX") : null;

            // We configure the music source.
            _musicSource = _audioContainer.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;

            if (musicGroups != null && musicGroups.Length > 0)
            {
                _musicSource.outputAudioMixerGroup = musicGroups[0];
            }   

            // We configured the SFX pool (4 simultaneous sources).
            _sfxSources = new AudioSource[4];
            for (int i = 0; i < _sfxSources.Length; i++)
            {
                _sfxSources[i] = _audioContainer.AddComponent<AudioSource>();
                _sfxSources[i].playOnAwake = false;
                if (sfxGroups != null && sfxGroups.Length > 0)
                {
                    _sfxSources[i].outputAudioMixerGroup = sfxGroups[0];
                }
            }
        }

        private void SubscribeEvents()
        {
            _eventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            _eventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            _eventBus.Subscribe<ProjectileSpawnedEvent>(OnProjectileSpawned);
            _eventBus.Subscribe<ProjectileHitEvent>(OnProjectileHit);
            _eventBus.Subscribe<GameVictoryEvent>(OnVictory);
            _eventBus.Subscribe<PlayerDiedEvent>(OnDefeat);
            _eventBus.Subscribe<PauseStateChangedEvent>(OnPauseChanged);
            _eventBus.Subscribe<AudioVolumeChangedEvent>(OnVolumeChanged);
        }
        private void OnVolumeChanged(AudioVolumeChangedEvent evt)
        {
            if (_mixer == null) return;

            string parameterName = evt.Channel switch
            {
                AudioChannel.Master => MASTER_PARAM, AudioChannel.Music => MUSIC_PARAM, AudioChannel.SFX => SFX_PARAM, _ => string.Empty
            };

            if (string.IsNullOrEmpty(parameterName)) return;

            float targetValue = evt.Volume > 0.0001f ? Mathf.Log10(evt.Volume) * 20f : -80f;
            _mixer.SetFloat(parameterName, targetValue);
        }
        private void OnWaveStarted(WaveStartedEvent evt)
        {
            _basePitch = Mathf.Clamp(1f + evt.WaveIndex * 0.05f, 1f, 1.3f);
            if (_musicSource != null) _musicSource.pitch = _basePitch;
        }
        private void OnEnemyDied(EnemyDiedEvent evt) => PlaySFX(_sfxEnemyDie);
        private void OnEnemyReachedBase(EnemyReachedBaseEvent evt) => PlaySFX(_sfxBaseHit);
        private void OnProjectileSpawned(ProjectileSpawnedEvent evt) => PlaySFX(_sfxTowerShoot);
        private void OnProjectileHit(ProjectileHitEvent evt) => PlaySFX(_sfxProjectileHit);
        private void OnVictory(GameVictoryEvent evt) => PlayMusic(_musicVictory, loop: false);
        private void OnDefeat(PlayerDiedEvent evt) => PlayMusic(_musicDefeat, loop: false);

        private void OnPauseChanged(PauseStateChangedEvent evt)
        {
            _paused = evt.IsPaused;
            if (_musicSource == null) return;

            if (_paused) _musicSource.Pause();
            else _musicSource.UnPause();
        }

        private void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (_musicSource == null || clip == null) return;
            _musicSource.clip = clip;
            _musicSource.loop = loop;
            _musicSource.pitch = loop ? _basePitch : 1f;
            _musicSource.Play();
        }

        private void PlaySFX(AudioClip clip)
        {
            if (clip == null || _sfxSources == null || _sfxSources.Length == 0 || _paused) return;

            int attempts = 0;
            while (_sfxSources[_sfxIndex].isPlaying && attempts < _sfxSources.Length)
            {
                _sfxIndex = (_sfxIndex + 1) % _sfxSources.Length;
                attempts++;
            }

            _sfxSources[_sfxIndex].PlayOneShot(clip);
            _sfxIndex = (_sfxIndex + 1) % _sfxSources.Length;
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            _eventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            _eventBus.Unsubscribe<ProjectileSpawnedEvent>(OnProjectileSpawned);
            _eventBus.Unsubscribe<ProjectileHitEvent>(OnProjectileHit);
            _eventBus.Unsubscribe<GameVictoryEvent>(OnVictory);
            _eventBus.Unsubscribe<PlayerDiedEvent>(OnDefeat);
            _eventBus.Unsubscribe<PauseStateChangedEvent>(OnPauseChanged);

            
            if (_audioContainer != null)
            {
                Object.Destroy(_audioContainer);
            }
        }
    }
}