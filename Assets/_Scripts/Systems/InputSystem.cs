// ============================================================
//  InputSystem.cs  —  Systems/
//  Clase C# pura. Implementa IUpdatable.
//
//  Lee input del jugador y dispara eventos al EventBus.
//  Ningun otro sistema lee Input directamente — todo pasa por aca.
//
//  Eventos que DISPARA:
//    PauseRequestedEvent   -> Escape presionado
//    PlaceTowerRequestEvent -> Click en terreno con torreta seleccionada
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

            // Escucha cuando la UI selecciona una torreta
            _eventBus.Subscribe<TowerTypeSelectedEvent>(OnTowerTypeSelected);
            _eventBus.Subscribe<TowerPlacedEvent>(OnTowerPlaced);
            _eventBus.Subscribe<TowerPlacementCancelledEvent>(OnPlacementCancelled);
        }

        // IUpdatable — alta frecuencia
        public void Tick(float deltaTime)
        {
            // --- Pausa ---
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _eventBus.Fire(new PauseRequestedEvent());
                return; // no procesar mas input este frame
            }

            if (!_isPlacing) return;
           
            

            // --- Preview y colocacion de torreta ---
            Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, _terrainLayer))
            {
                // Notifica la posicion del mouse para que la UI mueva el preview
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
            Debug.Log($"[Input] isPlacing=true | LayerMask={_terrainLayer.value} | RaycastHit={hit} | MousePos={Input.mousePosition}");

            // Click derecho cancela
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