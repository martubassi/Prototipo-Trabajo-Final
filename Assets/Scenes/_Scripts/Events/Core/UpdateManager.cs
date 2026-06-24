// ============================================================
//  UpdateManager.cs
//  MONOBEHAVIOUR 2 de 3.
//
//  Es el ÚNICO script del proyecto que usa Update() de Unity.
//  Todas las demás clases reciben Tick(deltaTime) desde aquí.
//
//  Responsabilidades:
//    - Registrar / desregistrar sistemas (IUpdatable)
//    - Controlar pausa del juego completo
//    - Separar sistemas de alta frecuencia y baja frecuencia
//    - Ordenar la ejecución de sistemas
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Core
{
    public sealed class UpdateManager : MonoBehaviour
    {
        // ----------------------------------------------------------
        // Campos internos (no expuestos al Inspector)
        // ----------------------------------------------------------

        // Sistemas que se actualizan cada frame
        private readonly List<IUpdatable> _highFrequency = new List<IUpdatable>(16);

        // Sistemas que se actualizan cada N segundos (ej: WaveSystem)
        private readonly List<IUpdatable> _lowFrequency = new List<IUpdatable>(8);

        // Copia temporal para iterar sin romper la lista si algo
        // se desregistra durante el Tick (evita InvalidOperationException)
        private readonly List<IUpdatable> _tickBuffer = new List<IUpdatable>(16);

        private bool _isPaused = false;
        private float _lowFrequencyTimer = 0f;
        private float _lowFrequencyInterval = 0.1f; // 10 veces por segundo

        // ----------------------------------------------------------
        // API pública
        // ----------------------------------------------------------

        /// <summary>
        /// Registra un sistema para recibir Tick() cada frame.
        /// Llamar desde GameBootstrapper.Awake().
        /// </summary>
        public void Register(IUpdatable system)
        {
            if (!_highFrequency.Contains(system))
                _highFrequency.Add(system);
        }

        /// <summary>
        /// Registra un sistema para recibir Tick() cada
        /// lowFrequencyInterval segundos (menos presión de CPU).
        /// Útil para WaveSystem, UISystem, etc.
        /// </summary>
        public void RegisterLowFrequency(IUpdatable system)
        {
            if (!_lowFrequency.Contains(system))
                _lowFrequency.Add(system);
        }

        /// <summary>
        /// Desregistra un sistema. Seguro llamarlo en cualquier momento.
        /// </summary>
        public void Unregister(IUpdatable system)
        {
            _highFrequency.Remove(system);
            _lowFrequency.Remove(system);
        }

        /// <summary>
        /// Pausa o reanuda todos los sistemas.
        /// La UI de pausa llama a esto — no a Time.timeScale.
        /// </summary>
        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        public bool IsPaused => _isPaused;

        // ----------------------------------------------------------
        // Game Loop — ÚNICO Update() del proyecto
        // ----------------------------------------------------------

        private void Update()
        {
            if (_isPaused) return;

            float dt = Time.deltaTime;

            // --- Alta frecuencia: todos los sistemas activos ---
            _tickBuffer.Clear();
            _tickBuffer.AddRange(_highFrequency);

            for (int i = 0; i < _tickBuffer.Count; i++)
                _tickBuffer[i].Tick(dt);

            // --- Baja frecuencia: solo cada N segundos ---
            _lowFrequencyTimer += dt;
            if (_lowFrequencyTimer >= _lowFrequencyInterval)
            {
                _lowFrequencyTimer = 0f;

                _tickBuffer.Clear();
                _tickBuffer.AddRange(_lowFrequency);

                for (int i = 0; i < _tickBuffer.Count; i++)
                    _tickBuffer[i].Tick(_lowFrequencyInterval);
            }
        }

        // ----------------------------------------------------------
        // Configuración (llamada desde GameBootstrapper)
        // ----------------------------------------------------------

        /// <summary>
        /// Ajusta el intervalo de baja frecuencia.
        /// Por defecto 0.1s (10 ticks/seg).
        /// </summary>
        public void SetLowFrequencyInterval(float seconds)
        {
            _lowFrequencyInterval = Mathf.Max(0.016f, seconds);
        }
    }
}