using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Infrastructure
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> s_services = new Dictionary<Type, object>();
        private static bool s_initialized;

        public static void InitializeIfNeeded()
        {
            if (s_initialized) return;
            s_services.Clear();
            s_initialized = true;
        }

        public static T LocateOrCreate<T>() where T : Component
        {
            if (TryGet(out T existing)) return existing;
            var go = new GameObject(typeof(T).Name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var instance = go.AddComponent<T>();
            Register(instance);
            return instance;
        }

        public static void Register<T>(T instance)
        {
            s_services[typeof(T)] = instance;
        }

        public static bool TryGet<T>(out T instance)
        {
            if (s_services.TryGetValue(typeof(T), out var obj) && obj is T ok)
            {
                instance = ok;
                return true;
            }
            instance = default;
            return false;
        }

        public static T Get<T>()
        {
            if (TryGet(out T instance)) return instance;
            throw new InvalidOperationException($"Service not found: {typeof(T).Name}");
        }
    }
}



