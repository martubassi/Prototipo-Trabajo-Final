// ============================================================
//  ObjectPool.cs  —  Pools/
//  Clase C# pura generica. Sin MonoBehaviour.
//
//  Pool generico que funciona con CUALQUIER tipo, no solo
//  SceneView. Se instancia con un factory delegate, lo que
//  permite usarlo con SceneView, ParticleSystem, AudioSource,
//  o cualquier clase propia.
//
//  USO con SceneView:
//    var enemyPool = new ObjectPool<SceneView>(
//        factory:    () => Object.Instantiate(prefab, container),
//        onGet:      v  => v.gameObject.SetActive(true),
//        onReturn:   v  => v.Release(),
//        initialSize: 40
//    );
//
//  USO con clase pura C#:
//    var dataPool = new ObjectPool<EnemyData>(
//        factory:    () => new EnemyData(),
//        onGet:      d  => d.Reset(),
//        onReturn:   d  => { },
//        initialSize: 40
//    );
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Pools
{
    public sealed class ObjectPool<T> where T : class
    {
        // ----------------------------------------------------------
        // Estado
        // ----------------------------------------------------------
        private readonly Stack<T> _available;
        private readonly List<T> _active;       // para busquedas y devolucion segura

        private readonly Func<T> _factory;      // crea una instancia nueva
        private readonly Action<T> _onGet;        // se llama al sacar del pool
        private readonly Action<T> _onReturn;     // se llama al devolver al pool
        private readonly Action<T> _onDispose;    // se llama al limpiar todo (opcional)

        private readonly string _debugName;

        // ----------------------------------------------------------
        // Constructor
        // ----------------------------------------------------------

        /// <param name="factory">Funcion que crea una instancia nueva de T.</param>
        /// <param name="onGet">Accion al sacar del pool (ej: SetActive(true)).</param>
        /// <param name="onReturn">Accion al devolver al pool (ej: SetActive(false)).</param>
        /// <param name="initialSize">Cantidad de instancias pre-creadas.</param>
        /// <param name="onDispose">Opcional: accion al destruir el pool completo.</param>
        /// <param name="debugName">Nombre para logs de warning.</param>
        public ObjectPool(
            Func<T> factory,
            Action<T> onGet,
            Action<T> onReturn,
            int initialSize,
            Action<T> onDispose = null,
            string debugName = "ObjectPool")
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _onGet = onGet ?? (_ => { });
            _onReturn = onReturn ?? (_ => { });
            _onDispose = onDispose;
            _debugName = debugName;

            _available = new Stack<T>(initialSize);
            _active = new List<T>(initialSize);

            // Pre-instanciar
            for (int i = 0; i < initialSize; i++)
                _available.Push(CreateNew());
        }

        // ----------------------------------------------------------
        // API
        // ----------------------------------------------------------

        /// <summary>
        /// Saca una instancia del pool lista para usar.
        /// Si el pool esta vacio, instancia una nueva (crece dinamicamente).
        /// </summary>
        public T Get()
        {
            T item = _available.Count > 0
                ? _available.Pop()
                : CreateNew();         // pool agotado: crece

            _active.Add(item);
            _onGet(item);
            return item;
        }

        /// <summary>
        /// Devuelve una instancia al pool.
        /// Ignorada si el item no pertenece a este pool.
        /// </summary>
        public void Return(T item)
        {
            if (item == null) return;

            if (!_active.Remove(item))
            {
                Debug.LogWarning($"[{_debugName}] Se intento devolver un item que no " +
                                 "pertenece a este pool o ya fue devuelto.");
                return;
            }

            _onReturn(item);
            _available.Push(item);
        }

        /// <summary>
        /// Devuelve TODOS los items activos al pool de una vez.
        /// Util al resetear una wave o reiniciar el juego.
        /// </summary>
        public void ReturnAll()
        {
            // Iteramos en reversa para no invalidar indices si Return modifica _active
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _onReturn(_active[i]);
                _available.Push(_active[i]);
            }
            _active.Clear();
        }

        /// <summary>
        /// Ejecuta onDispose en todas las instancias y limpia el pool.
        /// Llamar solo al destruir la escena.
        /// </summary>
        public void Dispose()
        {
            if (_onDispose == null) return;

            foreach (var item in _active) _onDispose(item);
            foreach (var item in _available) _onDispose(item);

            _active.Clear();
            _available.Clear();
        }

        // ----------------------------------------------------------
        // Consultas
        // ----------------------------------------------------------
        public int AvailableCount => _available.Count;
        public int ActiveCount => _active.Count;
        public int TotalCount => _available.Count + _active.Count;

        /// <summary>
        /// Busca un item activo por predicado.
        /// Util para que ProjectileSystem encuentre una view por EntityId.
        /// </summary>
        public T FindActive(Func<T, bool> predicate)
        {
            foreach (var item in _active)
                if (predicate(item)) return item;
            return null;
        }

        // ----------------------------------------------------------
        // Interno
        // ----------------------------------------------------------
        private int _totalCreated = 0;

        private T CreateNew()
        {
            var item = _factory();
            _totalCreated++;

            if (_totalCreated > TotalCount + 1)
                Debug.LogWarning($"[{_debugName}] Pool agotado. Instancia extra #{_totalCreated}. " +
                                 "Considera aumentar initialSize.");
            return item;
        }
    }
}