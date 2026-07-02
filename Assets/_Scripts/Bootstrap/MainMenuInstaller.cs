// ============================================================
//  MainMenuInstaller.cs  —  Bootstrap/
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TowerDefense.UI;

namespace TowerDefense.Bootstrap
{
    public sealed class MainMenuInstaller : MonoBehaviour
    {
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private string _gameSceneName = "GameScene";

        private MainMenuView _view;

        private void Awake()
            => _view = new MainMenuView(_startButton, _quitButton, _gameSceneName);

        private void OnDestroy() => _view?.Dispose();
    }
}