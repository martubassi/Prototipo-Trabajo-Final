using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TowerDefense.Bootstrap
{
    public sealed class LoadingController : MonoBehaviour
    {
        [Header("ScenesConfig")]
        [SerializeField] private string _gameSceneName;
        [SerializeField] private string _previousSceneName;

        [Header("UI Components")]
        [SerializeField] private Slider _progressBar;
        [SerializeField] private TextMeshProUGUI _progressText;

        private void Start()
        {
            StartCoroutine(LoadGameSequence());
        }
        private IEnumerator LoadGameSequence()
        {
            //DownLoad previosu Scene
            if (SceneManager.GetSceneByName(_previousSceneName).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_previousSceneName);
            }

            // --- Paso 2 ---
            var asyncLoad = SceneManager.LoadSceneAsync(_gameSceneName, LoadSceneMode.Additive);
            asyncLoad.allowSceneActivation = false;

            while (asyncLoad.progress < 0.9f)
            {
                float normalizedProgress = asyncLoad.progress / 0.9f;
                SetProgress(normalizedProgress * 0.5f);
                yield return null;
            }

            SetProgress(0.5f);

            // --- Paso 3 ---
            asyncLoad.allowSceneActivation = true;

            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            // escena del juego activa 
            Scene gameScene = SceneManager.GetSceneByName(_gameSceneName);
            if (gameScene.IsValid())
            {
                SceneManager.SetActiveScene(gameScene);
            }

            // --- Paso 4 ---
            var installer = FindFirstObjectByType<GameInstaller>();
            if (installer != null)
            {
                yield return StartCoroutine(installer.InitializeAsync(progress => SetProgress(0.5f + progress * 0.5f)));
            }
            else
            {
                SetProgress(0.9f);
            }

            // --- Paso 5 ---

            SetProgress(1f);

            // --- Paso 6 ---
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }

        private void SetProgress(float value)
        {
            if (_progressBar != null) _progressBar.value = value;
            if (_progressText != null) _progressText.text = $"{(int)(value * 100)}%";
        }
    }
}