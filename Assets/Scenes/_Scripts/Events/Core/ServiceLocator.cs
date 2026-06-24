// ============================================================
//  ServiceLocator.cs
//  Clase C# pura (sin MonoBehaviour).
//
//  Reemplaza todos los Singletons del proyecto.
//  GameBootstrapper crea UNA instancia y la pasa a quien la
//  necesite (inyección de dependencias simple).
//
//  USO:
//    // Registro (en GameBootstrapper):
//    _locator.Register<IEnemyService>(enemySystem);
//
//    // Resolución (en cualquier sistema):
//    var enemies = _locator.Get<IEnemyService>();
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    public sealed class ServiceLocator
    {
        // Diccionario tipado: Type -> instancia
        private readonly Dictionary<Type, object> _services
            = new Dictionary<Type, object>(16);

        // ----------------------------------------------------------
        // Registro
        // ----------------------------------------------------------

        /// <summary>
        /// Registra una instancia bajo la interfaz T.
        /// Si ya existe una entrada para T, la reemplaza con warning.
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
        // Resolución
        // ----------------------------------------------------------

        /// <summary>
        /// Obtiene el servicio registrado bajo la interfaz T.
        /// Lanza excepción si no está registrado (falla rápido y claro).
        /// </summary>
        public T Get<T>() where T : class
        {
            var type = typeof(T);
            if (_services.TryGetValue(type, out var service))
                return (T)service;

            throw new InvalidOperationException(
                $"[ServiceLocator] Servicio no registrado: {type.Name}. " +
                "¿Olvidaste registrarlo en GameBootstrapper?");
        }

        /// <summary>
        /// Versión segura: retorna null si no está registrado.
        /// Útil para servicios opcionales.
        /// </summary>
        public T TryGet<T>() where T : class
        {
            var type = typeof(T);
            return _services.TryGetValue(type, out var service) ? (T)service : null;
        }

        // ----------------------------------------------------------
        // Limpieza
        // ----------------------------------------------------------

        public void Clear() => _services.Clear();
    }
}