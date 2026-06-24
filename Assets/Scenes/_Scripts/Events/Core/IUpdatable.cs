// ============================================================
//  IUpdatable.cs
//  Contrato central del Custom Update Manager.
//  Todo sistema que necesite lógica recurrente implementa esta
//  interfaz. NUNCA usa Update(), FixedUpdate() ni LateUpdate().
// ============================================================

namespace TowerDefense.Core
{
    public interface IUpdatable
    {
        /// <summary>
        /// Llamado por UpdateManager cada frame (o a la frecuencia
        /// configurada). Equivale al Update() de Unity pero
        /// centralizado y controlable.
        /// </summary>
        void Tick(float deltaTime);
    }
}