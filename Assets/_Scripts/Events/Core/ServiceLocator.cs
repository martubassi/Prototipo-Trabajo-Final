// ============================================================
//  ServiceLocator.cs
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    public sealed class ServiceLocator
    {
        // Typed dictionary: Type -> instance
        private readonly Dictionary<Type, object> _services
            = new Dictionary<Type, object>(16);

        // ----------------------------------------------------------
        // Register
        // ----------------------------------------------------------

        /// <summary>
        /// Registers an instance under the T interface.
        /// If an entry for T already exists, it replaces it and issues a warning.
        /// </summary>
        public void Register<T>(T service) where T : class
        {
            var type = typeof(T);
            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceLocator] Reemplazando servicio: {type.Name}");
            }
            _services[type] = service;
        }

        // ----------------------------------------------------------
        // Resolution
        // ----------------------------------------------------------

        /// <summary>
        /// Safe version: returns null if not registered.
        /// </summary>
        public T TryGet<T>() where T : class
        {
            var type = typeof(T);
            return _services.TryGetValue(type, out var service) ? (T)service : null;
        }

        // ----------------------------------------------------------
        // Cleaning
        // ----------------------------------------------------------

        public void Clear() => _services.Clear();
    }
}