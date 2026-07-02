// ============================================================
//  PauseSystem.cs  —  Systems/
// ============================================================

using TowerDefense.Core;
using TowerDefense.Events;

namespace TowerDefense.Systems
{
    public sealed class PauseSystem
    {
        private readonly UpdateManager _updateManager;
        private readonly EventBus _eventBus;

        public bool IsPaused => _updateManager.IsPaused;

        public PauseSystem(UpdateManager updateManager, EventBus eventBus)
        {
            _updateManager = updateManager;
            _eventBus = eventBus;

            _eventBus.Subscribe<PauseRequestedEvent>(OnPauseRequested);
        }

        private void OnPauseRequested(PauseRequestedEvent evt)
        {
            bool paused = !_updateManager.IsPaused;
            _updateManager.SetPaused(paused);

            // Struct initializer — requires that PauseStateChangedEvent
            // have exactly: public bool IsPaused;
            _eventBus.Fire(new PauseStateChangedEvent { IsPaused = paused });
        }
    }
}