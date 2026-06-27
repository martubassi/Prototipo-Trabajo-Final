// ============================================================
//  SceneView.cs  —  Core/
// ============================================================

using UnityEngine;

namespace TowerDefense.Core
{
    public sealed class SceneView
    {
        // ----------------------------------------------------------
        // Cached components — obtained once in the constructor
        // ----------------------------------------------------------
        public GameObject GameObject { get; }
        public Transform Transform { get; }

        public MeshRenderer MeshRenderer { get; }
        public SkinnedMeshRenderer SkinnedRenderer { get; }

        public Collider Collider { get; }

        public Animator Animator { get; }

        private readonly Color _originalColor;

        public int EntityId { get; private set; } = -1;

        // ----------------------------------------------------------
        // Constructor
        // ----------------------------------------------------------
        public SceneView(GameObject instance)
        {
            GameObject = instance;
            Transform = instance.transform;
            MeshRenderer = instance.GetComponent<MeshRenderer>();
            SkinnedRenderer = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            Collider = instance.GetComponent<Collider>();
            Animator = instance.GetComponentInChildren<Animator>();

            if (MeshRenderer != null && MeshRenderer.material != null)
                _originalColor = MeshRenderer.material.color;
            else if (SkinnedRenderer != null && SkinnedRenderer.material != null)
                _originalColor = SkinnedRenderer.material.color;
            else
                _originalColor = Color.white;



            GameObject.SetActive(false);
        }

        // ----------------------------------------------------------
        // API for systems
        // ----------------------------------------------------------

        /// <summary>
        /// Activates and positions the view for an entity.
        /// Called by the system upon removal from the pool.
        /// </summary>
        public void Bind(int entityId, Vector3 position)
        {
            EntityId = entityId;
            Transform.position = position;
            RestoreColor();
            GameObject.SetActive(true);
        }

        /// <summary>
        /// Move the view to the new position.
        /// For enemies: calculates the movement rotation on the XZ plane.
        /// </summary>
        public void UpdateTransform(Vector3 position, Vector3 moveDirection = default)
        {
            Transform.position = position;

            // Rotate in the direction of movement only if there is a valid direction.
            if (moveDirection != default && moveDirection.sqrMagnitude > 0.001f)
            {
                moveDirection.y = 0f;
                Transform.rotation = Quaternion.LookRotation(moveDirection);
            }
        }

        /// <summary>
        /// Rotate the view to point toward a target in the XZ plane.
        /// Used by turrets: ignores height difference.
        /// </summary>
        public void LookAtFlat(Vector3 targetPosition)
        {
            Vector3 dir = targetPosition - Transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Transform.rotation = Quaternion.LookRotation(dir);
        }

        /// <summary>
        /// Fires a trigger in the enemy's Animator.
        /// It does nothing if the view does not have an Animator.
        /// </summary>
        public void SetAnimatorTrigger(string triggerName)
            => Animator?.SetTrigger(triggerName);

        /// <summary>
        /// Adjusts an Animator float.
        /// </summary>
        public void SetAnimatorFloat(string paramName, float value)
            => Animator?.SetFloat(paramName, value);

        /// <summary>
        /// Sets an Animator bool.
        /// </summary>
        public void SetAnimatorBool(string paramName, bool value)
            => Animator?.SetBool(paramName, value);

        /// <summary>
        /// Change the color of the main material.
        /// </summary>
        public void SetColor(Color color)
        {
            if (MeshRenderer != null) MeshRenderer.material.color = color;
            if (SkinnedRenderer != null) SkinnedRenderer.material.color = color;
        }

        private void RestoreColor() => SetColor(_originalColor);


        /// <summary>
        /// Returns the view to the pool. Deactivates it, clears the ID, and resets the color.
        /// </summary>
        public void Release()
        {
            SetAnimatorBool("IsDead", false);
            EntityId = -1;
            GameObject.SetActive(false);

        }
    }
}