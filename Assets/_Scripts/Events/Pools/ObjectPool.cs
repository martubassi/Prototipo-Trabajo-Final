// ============================================================
//  ObjectPool.cs  —  Pools/
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Pools
{
    public sealed class ObjectPool<T> where T : class
    {
        // ----------------------------------------------------------
        // State
        // ----------------------------------------------------------
        private readonly Stack<T> _available;
        private readonly List<T> _active;       

        private readonly Func<T> _factory;      
        private readonly Action<T> _onGet;        
        private readonly Action<T> _onReturn;     
        private readonly Action<T> _onDispose;    

        private readonly string _debugName;

        // ----------------------------------------------------------
        // Constructor
        // ----------------------------------------------------------

        /// <param name="factory">Function that creates a new instance of T.</param>
        /// <param name="onGet">Action upon withdrawal from the pool.</param>
        /// <param name="onReturn">Action upon return to the pool.</param>
        /// <param name="initialSize">Number of pre-created instances.</param>
        /// <param name="onDispose">Action taken when destroying the entire pool.</param>
        /// <param name="debugName">Name for warning logs.</param>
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
        /// Retrieve an instance from the pool that is ready for use.
        /// If the pool is empty, instantiate a new one (it grows dynamically).
        /// </summary>
        public T Get()
        {
            T item = _available.Count > 0
                ? _available.Pop()
                : CreateNew();         

            _active.Add(item);
            _onGet(item);
            return item;
        }

        /// <summary>
        /// Returns an instance to the pool.
        /// Ignored if the item does not belong to this pool.
        /// </summary>
        public void Return(T item)
        {
            if (item == null) return;

            if (!_active.Remove(item))
            {;
                return;
            }

            _onReturn(item);
            _available.Push(item);
        }

        /// <summary>
        /// Returns ALL active items to the pool at once.
        /// Useful when resetting a wave or restarting the game.
        /// </summary>
        public void ReturnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _onReturn(_active[i]);
                _available.Push(_active[i]);
            }
            _active.Clear();
        }

        /// <summary>
        /// Executes onDispose on all instances and clears the pool.
        /// Call only when destroying the scene.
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
        // Inquiries
        // ----------------------------------------------------------
        public int AvailableCount => _available.Count;
        public int ActiveCount => _active.Count;
        public int TotalCount => _available.Count + _active.Count;

        /// <summary>
        /// Search for an active item by predicate.
        /// </summary>
        public T FindActive(Func<T, bool> predicate)
        {
            foreach (var item in _active)
                if (predicate(item)) return item;
            return null;
        }

        // ----------------------------------------------------------
        // Internal
        // ----------------------------------------------------------
        private int _totalCreated = 0;

        private T CreateNew()
        {
            var item = _factory();
            _totalCreated++;

            if (_totalCreated > TotalCount + 1)
                Debug.LogWarning($"[{_debugName}] Pool exhausted. Extra instance. #{_totalCreated}. " +
                                 "Consider increasing initialSize.");
            return item;
        }
        public T GetActiveItem(int index)
        {
            if (index >= 0 && index < _active.Count)
                return _active[index];
            return null;
        }
    }
}