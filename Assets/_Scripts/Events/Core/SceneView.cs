// ============================================================
//  SceneView.cs  —  Core/
//  Clase C# pura. Sin MonoBehaviour.
//
//  Wrapper de un GameObject 3D instanciado por PoolFactory.
//  Soporta dos tipos de renderer:
//    - MeshRenderer  → torretas, proyectiles, FX (estaticos)
//    - SkinnedMeshRenderer + Animator → enemigos animados
//
//  Toda rotacion ocurre en el plano XZ (Y up), correcto para
//  una escena 3D isometrica.
// ============================================================

using UnityEngine;

namespace TowerDefense.Core
{
    public sealed class SceneView
    {
        // ----------------------------------------------------------
        // Componentes cacheados — obtenidos una vez en el constructor
        // ----------------------------------------------------------
        public GameObject GameObject { get; }
        public Transform Transform { get; }

        // Renderer — solo uno de los dos estara presente
        public MeshRenderer MeshRenderer { get; }
        public SkinnedMeshRenderer SkinnedRenderer { get; }

        // Fisica 3D
        public Collider Collider { get; }

        // Animaciones — solo en enemigos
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
        // API para sistemas
        // ----------------------------------------------------------

        /// <summary>
        /// Activa y posiciona el view para una entidad.
        /// Llamado por el sistema al sacar del pool.
        /// </summary>
        public void Bind(int entityId, Vector3 position)
        {
            EntityId = entityId;
            Transform.position = position;
            RestoreColor();
            GameObject.SetActive(true);
        }

        /// <summary>
        /// Mueve el view a la posicion nueva.
        /// Para enemigos: calcula la rotacion de movimiento en XZ.
        /// </summary>
        public void UpdateTransform(Vector3 position, Vector3 moveDirection = default)
        {
            Transform.position = position;

            // Rotar en direccion de movimiento solo si hay direccion valida
            if (moveDirection != default && moveDirection.sqrMagnitude > 0.001f)
            {
                // Forzar Y=0 para que solo rote en el plano horizontal
                moveDirection.y = 0f;
                Transform.rotation = Quaternion.LookRotation(moveDirection);
            }
        }

        /// <summary>
        /// Rota el view para apuntar hacia un objetivo en XZ.
        /// Usado por torretas: ignora diferencia de altura.
        /// </summary>
        public void LookAtFlat(Vector3 targetPosition)
        {
            Vector3 dir = targetPosition - Transform.position;
            dir.y = 0f;                          // ignorar diferencia de altura
            if (dir.sqrMagnitude < 0.001f) return;
            Transform.rotation = Quaternion.LookRotation(dir);
        }

        /// <summary>
        /// Dispara un trigger en el Animator del enemigo.
        /// No hace nada si el view no tiene Animator (torretas, FX).
        /// </summary>
        public void SetAnimatorTrigger(string triggerName)
            => Animator?.SetTrigger(triggerName);

        /// <summary>
        /// Ajusta un float del Animator (ej: "Speed" para blend tree de movimiento).
        /// </summary>
        public void SetAnimatorFloat(string paramName, float value)
            => Animator?.SetFloat(paramName, value);

        /// <summary>
        /// Ajusta un bool del Animator (ej: "IsDead").
        /// </summary>
        public void SetAnimatorBool(string paramName, bool value)
            => Animator?.SetBool(paramName, value);

        /// <summary>
        /// Cambia el color del material principal.
        /// Funciona tanto con MeshRenderer como SkinnedMeshRenderer.
        /// </summary>
        public void SetColor(Color color)
        {
            if (MeshRenderer != null) MeshRenderer.material.color = color;
            if (SkinnedRenderer != null) SkinnedRenderer.material.color = color;
        }

        private void RestoreColor() => SetColor(_originalColor);


        /// <summary>
        /// Devuelve el view al pool. Desactiva, limpia ID y resetea color.
        /// </summary>
        public void Release()
        {
            SetAnimatorBool("IsDead", false);
            EntityId = -1;
            GameObject.SetActive(false);

        }
    }
}