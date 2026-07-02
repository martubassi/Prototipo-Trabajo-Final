// ============================================================
//  TowerSelectionUIView.cs  —  UI/
// ============================================================

using System.Collections.Generic;
using TMPro;
using TowerDefense.Config;
using TowerDefense.Core;
using TowerDefense.Events;
using TowerDefense.Services;
using UnityEngine;
using UnityEngine.UI;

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

        private readonly List<Button> _cachedButtons = new List<Button>();
        private Renderer _previewRenderer;  

        private readonly Color greenColor = new Color(0f, 1f, 0f, 0.4f);
        private readonly Color redColor = new Color(1f, 0f, 0f, 0.4f);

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

            _previewRenderer = _previewIndicator.GetComponent<Renderer>();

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
        // Build buttons from TowerConfigBank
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

                _cachedButtons.Add(btn);

                var captured = config;
                btn?.onClick.AddListener(() => OnTowerButtonClicked(captured));
            }
        }

        private void OnTowerButtonClicked(TowerConfig config)
        {
            var economy = _locator.TryGet<IEconomyService>();
            if (economy != null && !economy.CanAfford(config.Cost))
            {
                ShowFeedback("Insufficient gold", Color.red);
                return;
            }

            _eventBus.Fire(new TowerTypeSelectedEvent { TowerType = config.TowerType });
            ShowFeedback($"Placing: {config.TowerName}  |  Right-click to cancel",
                         Color.white);
        }

        // ----------------------------------------------------------
        // Preview from InputSystem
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
                    rend.sharedMaterial.color = available ? greenColor : redColor;
            }
        }

        // ----------------------------------------------------------
        // Handlers of result
        // ----------------------------------------------------------
        private void OnTowerPlaced(TowerPlacedEvent evt)
        {
            _previewIndicator?.SetActive(false);
            ShowFeedback("Tower positioned!", Color.green, autoHide: true);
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

            for (int i = 0; i < _cachedButtons.Count && i < configBank.Towers.Length; i++)
            {
                _cachedButtons[i].interactable = evt.CurrentGold >= configBank.Towers[i].Cost;
            }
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

            // autoHide without coroutines or Invoke — we use a timer on the EventBus
            if (autoHide)
                _eventBus.Fire(new UIFeedbackAutoHideEvent { DelaySeconds = 2f });
        }

        // ----------------------------------------------------------
        // Cleaning
        // ----------------------------------------------------------
        public void Dispose()
        {
            _eventBus.Unsubscribe<PlacementPreviewEvent>(OnPlacementPreview);
            _eventBus.Unsubscribe<TowerPlacedEvent>(OnTowerPlaced);
            _eventBus.Unsubscribe<TowerPlacementFailedEvent>(OnPlacementFailed);
            _eventBus.Unsubscribe<TowerPlacementCancelledEvent>(OnPlacementCancelled);
            _eventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);

            foreach (var btn in _cachedButtons)
            {
                btn?.onClick.RemoveAllListeners();
            }
            _cachedButtons.Clear();
        }
    }
}