// ============================================================
//  InputSystem.cs  —  Systems/
// ============================================================

using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Events;

namespace TowerDefense.Systems
{
    public sealed class InputSystem : IUpdatable
    {
        private readonly EventBus _eventBus;
        private readonly Camera _camera;
        private readonly LayerMask _terrainLayer;

        private int _selectedTowerType = -1;
        private bool _isPlacing = false;

        public InputSystem(EventBus eventBus, Camera camera, LayerMask terrainLayer)
        {
            _eventBus = eventBus;
            _camera = camera;
            _terrainLayer = terrainLayer;

            // Listens for when the UI selects a tower.
            _eventBus.Subscribe<TowerTypeSelectedEvent>(OnTowerTypeSelected);
            _eventBus.Subscribe<TowerPlacedEvent>(OnTowerPlaced);
            _eventBus.Subscribe<TowerPlacementCancelledEvent>(OnPlacementCancelled);
        }

        // IUpdatable — high frecuency
        public void Tick(float deltaTime)
        {
            // --- Pause ---
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _eventBus.Fire(new PauseRequestedEvent());
                return; 
            }

            if (!_isPlacing) return;



            // --- Tower preview and placement ---
            Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, _terrainLayer))
            {
                // Notifies the mouse position so the UI moves the preview.
                _eventBus.Fire(new PlacementPreviewEvent { HitPoint = hit.point });

                if (Input.GetMouseButtonDown(0))
                {
                    _eventBus.Fire(new PlacementClickedEvent
                    {
                        HitPoint = hit.point,
                        TowerType = _selectedTowerType
                    });
                }
            }


            // Right-click to cancel.
            if (Input.GetMouseButtonDown(1))
                _eventBus.Fire(new TowerPlacementCancelledEvent());
        }

        private void OnTowerTypeSelected(TowerTypeSelectedEvent evt)
        {
            _selectedTowerType = evt.TowerType;
            _isPlacing = true;
        }

        private void OnTowerPlaced(TowerPlacedEvent evt)
        {
            _isPlacing = false;
            _selectedTowerType = -1;
        }

        private void OnPlacementCancelled(TowerPlacementCancelledEvent evt)
        {
            _isPlacing = false;
            _selectedTowerType = -1;
        }
    }
}