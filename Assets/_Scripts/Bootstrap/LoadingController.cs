using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TowerDefense.Bootstrap
{
    public sealed class LoadingController : MonoBehaviour
    {
        [Header("Configuración de Escenas")]
        [SerializeField] private string _gameSceneName;
        [SerializeField] private string _previousSceneName;

        [Header("Componentes de UI")]
        [SerializeField] private Slider _progressBar;
        [SerializeField] private TextMeshProUGUI _progressText;

        private void Start()
        {
            StartCoroutine(LoadGameSequence());
        }

        private IEnumerator LoadGameSequence()
        {
            Debug.Log("Iniciando secuencia de carga...");
            float minDisplayTime = 1.5f;
            float startTime = Time.time;

            //DownLoad previosu Scene
            if (SceneManager.GetSceneByName(_previousSceneName).isLoaded)
            {
                Debug.Log($"Descargando escena previa: {_previousSceneName}");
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
            Debug.Log("Fase 1 terminada (Assets en memoria). Activando escena...");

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

            Debug.Log("Escena nueva activa. Inicializando GameInstaller...");

            // --- Paso 4 ---
            var installer = FindFirstObjectByType<GameInstaller>();
            if (installer != null)
            {
                yield return StartCoroutine(installer.InitializeAsync(progress => SetProgress(0.5f + progress * 0.5f)));
            }
            else
            {
                Debug.LogWarning("No se encontró GameInstaller en la nueva escena.");
                SetProgress(0.9f);
            }

            // --- Paso 5 ---
            float elapsed = Time.time - startTime;
            if (elapsed < minDisplayTime)
            {
                yield return new WaitForSeconds(minDisplayTime - elapsed);
            }

            SetProgress(1f);
            yield return new WaitForSeconds(0.2f);

            // --- Paso 6 ---
            Debug.Log("Carga completa. Descargando pantalla de carga...");
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }

        private void SetProgress(float value)
        {
            if (_progressBar != null) _progressBar.value = value;
            if (_progressText != null) _progressText.text = $"{(int)(value * 100)}%";
        }
    }
}