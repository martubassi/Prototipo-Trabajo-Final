// ============================================================
//  UpdateManager.cs
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Core
{
    public sealed class UpdateManager : MonoBehaviour
    {
        // ----------------------------------------------------------
        // Internal fields (not exposed to the Inspector)
        // ----------------------------------------------------------

        // Systems that update every frame
        private readonly List<IUpdatable> _highFrequency = new List<IUpdatable>(16);

        // Systems that update every N seconds
        private readonly List<IUpdatable> _lowFrequency = new List<IUpdatable>(8);

        // Temporary copy to iterate without breaking the list if something happens
        // unregisters during the Tick (avoids InvalidOperationException)
        private readonly List<IUpdatable> _tickBuffer = new List<IUpdatable>(16);

        private bool _isPaused = false;
        private float _lowFrequencyTimer = 0f;
        private float _lowFrequencyInterval = 0.1f; // 10 times per second

        // ----------------------------------------------------------
        // API public
        // ----------------------------------------------------------

        /// <summary>
        /// Registers a system to receive Tick() every frame.
        /// Call from GameBootstrapper.Awake() .
        /// </summary>
        public void Register(IUpdatable system)
        {
            if (!_highFrequency.Contains(system))
                _highFrequency.Add(system);
        }

        /// <summary>
        /// Register a system to receive Tick() every
        /// lowFrequencyInterval seconds.
        /// </summary>
        public void RegisterLowFrequency(IUpdatable system)
        {
            if (!_lowFrequency.Contains(system))
                _lowFrequency.Add(system);
        }

        /// <summary>
        /// Unregister a system. Safe to call at any time.
        /// </summary>
        public void Unregister(IUpdatable system)
        {
            _highFrequency.Remove(system);
            _lowFrequency.Remove(system);
        }

        /// <summary>
        /// Pause or resume all systems.
        /// The pause UI calls this—not Time.timeScale.
        /// </summary>
        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        public bool IsPaused => _isPaused;

        // ----------------------------------------------------------
        // Game Loop
        // ----------------------------------------------------------

        private void Update()
        {
            if (_isPaused) return;

            float dt = Time.deltaTime;

            // --- High frequency: all systems active ---
            _tickBuffer.Clear();
            int highCount = _highFrequency.Count;
            for (int i = 0; i < highCount; i++)
            {
                _tickBuffer.Add(_highFrequency[i]);
            }

            for (int i = 0; i < _tickBuffer.Count; i++)
                _tickBuffer[i].Tick(dt);

            // --- Low frequency: only every N seconds ---
            _lowFrequencyTimer += dt;
            if (_lowFrequencyTimer >= _lowFrequencyInterval)
            {
                _lowFrequencyTimer = 0f;

                _tickBuffer.Clear();
                int lowCount = _lowFrequency.Count;
                for (int i = 0; i < lowCount; i++)
                {
                    _tickBuffer.Add(_lowFrequency[i]);
                }

                for (int i = 0; i < _tickBuffer.Count; i++)
                    _tickBuffer[i].Tick(_lowFrequencyInterval);
            }
        }

        // ----------------------------------------------------------
        // Configuration
        // ----------------------------------------------------------

        /// <summary>
        /// Adjust the low-frequency interval.
        /// Default 0.1s (10 ticks/sec).
        /// </summary>
        public void SetLowFrequencyInterval(float seconds)
        {
            _lowFrequencyInterval = Mathf.Max(0.016f, seconds);
        }
    }
}