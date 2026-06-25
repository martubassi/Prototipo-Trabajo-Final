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

            // --- Paso 2: Fase 1 de Carga de la nueva escena (0% -> 50%) ---
            // La cargamos de forma ADITIVA para que esta pantalla de carga no se destruya
            var asyncLoad = SceneManager.LoadSceneAsync(_gameSceneName, LoadSceneMode.Additive);
            asyncLoad.allowSceneActivation = false;

            while (asyncLoad.progress < 0.9f)
            {
                // Mapeamos el progreso (0 a 0.9) al rango de nuestra barra (0 a 0.5)
                float normalizedProgress = asyncLoad.progress / 0.9f;
                SetProgress(normalizedProgress * 0.5f);
                yield return null;
            }

            SetProgress(0.5f);
            Debug.Log("Fase 1 terminada (Assets en memoria). Activando escena...");

            // --- Paso 3: Activar la escena del juego ---
            asyncLoad.allowSceneActivation = true;

            // Esperamos a que Unity termine de activar la escena por completo
            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            // Establecemos la escena del juego como la activa para que las luces/skybox cambien a esa
            Scene gameScene = SceneManager.GetSceneByName(_gameSceneName);
            if (gameScene.IsValid())
            {
                SceneManager.SetActiveScene(gameScene);
            }

            Debug.Log("Escena nueva activa. Inicializando GameInstaller...");

            // --- Paso 4: Fase 2 - GameInstaller (50% -> 100%) ---
            var installer = FindFirstObjectByType<GameInstaller>();
            if (installer != null)
            {
                // El instalador maneja el progreso del 0 al 1, lo mapeamos para que vaya del 0.5 al 1.0
                yield return StartCoroutine(installer.InitializeAsync(progress => SetProgress(0.5f + progress * 0.5f)));
            }
            else
            {
                Debug.LogWarning("No se encontró GameInstaller en la nueva escena.");
                SetProgress(0.9f); // Si no hay instalador, saltamos al 90%
            }

            // --- Paso 5: Tiempo mínimo de espera ---
            float elapsed = Time.time - startTime;
            if (elapsed < minDisplayTime)
            {
                yield return new WaitForSeconds(minDisplayTime - elapsed);
            }

            SetProgress(1f);
            yield return new WaitForSeconds(0.2f); // Pequeño delay para que el jugador vea el 100%

            // --- Paso 6: Auto-destrucción de la pantalla de carga ---
            Debug.Log("Carga completa. Descargando pantalla de carga...");
            // Esto descarga la escena actual en la que estamos parados, dejando solo el juego limpio
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }

        private void SetProgress(float value)
        {
            if (_progressBar != null) _progressBar.value = value;
            if (_progressText != null) _progressText.text = $"{(int)(value * 100)}%";
        }
    }
}