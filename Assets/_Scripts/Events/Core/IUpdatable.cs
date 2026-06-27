// ============================================================
//  IUpdatable.cs
// ============================================================

namespace TowerDefense.Core
{
    public interface IUpdatable
    {
        /// <summary>
        /// Called by UpdateManager every frame (or at the frequency
        /// configured). It's equivalent to Unity's Update() but
        /// centralized and controllable.
        /// </summary>
        void Tick(float deltaTime);
    }
}