// ============================================================
//  TowerSelectionUIView.cs  —  UI/
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Config;
using TowerDefense.Events;
using TowerDefense.Services;

namespace TowerDefense.UI
{
    public sealed class TowerSelectionUIView
    {
        private readonly Transform _buttonContainer;
        private readonly GameObject _towerButtonPrefab;
        private readonly TextMeshProUGUI _feedbackText;
        private readonly GameObject _previewIndicator;
        private readonly EventBus _eventBus;
        private readonly ServiceLocator _locator;

        public TowerSelectionUIView(
            Transform buttonContainer,
            GameObject towerButtonPrefab,
            TextMeshProUGUI feedbackText,
            GameObject previewIndicator,
            EventBus eventBus,
            ServiceLocator locator)
        {
            _buttonContainer = buttonContainer;
            _towerButtonPrefab = towerButtonPrefab;
            _feedbackText = feedbackText;
            _previewIndicator = previewIndicator;
            _eventBus = eventBus;
            _locator = locator;

            _eventBus.Subscribe<PlacementPreviewEvent>(OnPlacementPreview);
            _eventBus.Subscribe<TowerPlacedEvent>(OnTowerPlaced);
            _eventBus.Subscribe<TowerPlacementFailedEvent>(OnPlacementFailed);
            _eventBus.Subscribe<TowerPlacementCancelledEvent>(OnPlacementCancelled);
            _eventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);

            BuildTowerButtons();

            _previewIndicator?.SetActive(false);
            if (_feedbackText != null) _feedbackText.gameObject.SetActive(false);
        }

        // ----------------------------------------------------------
        // Construir botones desde TowerConfigBank
        // ----------------------------------------------------------
        private void BuildTowerButtons()
        {
            var configBank = _locator.TryGet<ITowerConfigService>();
            if (configBank == null || _buttonContainer == null) return;

            foreach (var config in configBank.Towers)
            {
                var go = Object.Instantiate(_towerButtonPrefab, _buttonContainer);
                var btn = go.GetComponent<Button>();
                var lbl = go.GetComponentInChildren<TextMeshProUGUI>();

                if (lbl != null) lbl.SetText($"{config.TowerName}\n${config.Cost}");

                var captured = config;
                btn?.onClick.AddListener(() => OnTowerButtonClicked(captured));
            }
        }

        private void OnTowerButtonClicked(TowerConfig config)
        {
            var economy = _locator.TryGet<IEconomyService>();
            if (economy != null && !economy.CanAfford(config.Cost))
            {
                ShowFeedback("Oro insuficiente", Color.red);
                return;
            }

            _eventBus.Fire(new TowerTypeSelectedEvent { TowerType = config.TowerType });
            ShowFeedback($"Colocando: {config.TowerName}  |  clic derecho para cancelar",
                         Color.white);
        }

        // ----------------------------------------------------------
        // Preview desde InputSystem
        // ----------------------------------------------------------
        private void OnPlacementPreview(PlacementPreviewEvent evt)
        {
            var gridService = _locator.TryGet<IGridService>();
            if (gridService == null) return;

            bool available = gridService.TryGetPlacementPosition(
                evt.HitPoint, out Vector3 snapped, out _);

            if (_previewIndicator != null)
            {
                _previewIndicator.SetActive(true);
                _previewIndicator.transform.position = snapped;

                var rend = _previewIndicator.GetComponent<Renderer>();
                if (rend != null)
                    rend.material.color = available
                        ? new Color(0f, 1f, 0f, 0.4f)
                        : new Color(1f, 0f, 0f, 0.4f);
            }
        }

        // ----------------------------------------------------------
        // Handlers de resultado
        // ----------------------------------------------------------
        private void OnTowerPlaced(TowerPlacedEvent evt)
        {
            _previewIndicator?.SetActive(false);
            ShowFeedback("Torreta colocada!", Color.green, autoHide: true);
        }

        private void OnPlacementFailed(TowerPlacementFailedEvent evt)
            => ShowFeedback(evt.Reason, Color.red, autoHide: true);

        private void OnPlacementCancelled(TowerPlacementCancelledEvent evt)
        {
            _previewIndicator?.SetActive(false);
            if (_feedbackText != null) _feedbackText.gameObject.SetActive(false);
        }

        private void OnGoldChanged(GoldChangedEvent evt)
        {
            var configBank = _locator.TryGet<ITowerConfigService>();
            if (configBank == null || _buttonContainer == null) return;

            var buttons = _buttonContainer.GetComponentsInChildren<Button>();
            for (int i = 0; i < buttons.Length && i < configBank.Towers.Length; i++)
                buttons[i].interactable = evt.CurrentGold >= configBank.Towers[i].Cost;
        }

        // ----------------------------------------------------------
        // Feedback
        // ----------------------------------------------------------
        private void ShowFeedback(string msg, Color color, bool autoHide = false)
        {
            if (_feedbackText == null) return;
            _feedbackText.gameObject.SetActive(true);
            _feedbackText.SetText(msg);
            _feedbackText.color = color;

            // autoHide sin coroutine ni Invoke — usamos un timer en el EventBus
            if (autoHide)
                _eventBus.Fire(new UIFeedbackAutoHideEvent { DelaySeconds = 2f });
        }

        // ----------------------------------------------------------
        // Limpieza
        // ----------------------------------------------------------
        public void Dispose()
        {
            _eventBus.Unsubscribe<PlacementPreviewEvent>(OnPlacementPreview);
            _eventBus.Unsubscribe<TowerPlacedEvent>(OnTowerPlaced);
            _eventBus.Unsubscribe<TowerPlacementFailedEvent>(OnPlacementFailed);
            _eventBus.Unsubscribe<TowerPlacementCancelledEvent>(OnPlacementCancelled);
            _eventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
        }
    }
}