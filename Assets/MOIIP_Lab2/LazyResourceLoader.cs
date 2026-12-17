using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>
    /// Ленивая загрузка ресурсов (паттерн Lazy loading): ресурс читается с диска
    /// только при первом обращении и затем отдаётся из кэша.
    /// Использует Resources.Load / Resources.LoadAsync. Если в проекте подключены
    /// Addressables, методы Load/Unload можно заменить на Addressables.LoadAssetAsync
    /// и Addressables.Release — интерфейс класса при этом не меняется.
    /// </summary>
    public sealed class LazyResourceLoader : MonoBehaviour
    {
        private readonly Dictionary<string, UnityEngine.Object> _cache = new Dictionary<string, UnityEngine.Object>();

        public int CachedCount => _cache.Count;
        public int Hits { get; private set; }
        public int Misses { get; private set; }

        /// <summary>Синхронная ленивая загрузка: вычисляется только при первом обращении, потом — кэш.</summary>
        public T Load<T>(string key) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_cache.TryGetValue(key, out UnityEngine.Object cached))
            {
                Hits++;
                if (cached is T typed) return typed;
                Debug.LogWarning($"[LazyResourceLoader] Ресурс «{key}» уже загружен с другим типом ({cached.GetType().Name}).", this);
                return null;
            }

            Misses++;
            T asset = Resources.Load<T>(key);
            if (asset == null)
            {
                Debug.LogWarning($"[LazyResourceLoader] Ресурс «{key}» типа {typeof(T).Name} не найден в Resources.", this);
                return null;
            }

            _cache[key] = asset;
            return asset;
        }

        /// <summary>Асинхронная ленивая загрузка (корутина): Resources.LoadAsync не блокирует кадр.</summary>
        public Coroutine LoadAsync<T>(string key, Action<T> onLoaded) where T : UnityEngine.Object
        {
            return StartCoroutine(LoadAsyncRoutine(key, onLoaded));
        }

        private IEnumerator LoadAsyncRoutine<T>(string key, Action<T> onLoaded) where T : UnityEngine.Object
        {
            if (_cache.TryGetValue(key, out UnityEngine.Object cached))
            {
                Hits++;
                onLoaded?.Invoke(cached as T);
                yield break;
            }

            Misses++;
            ResourceRequest request = Resources.LoadAsync<T>(key);
            yield return request;

            T asset = request.asset as T;
            if (asset == null)
            {
                Debug.LogWarning($"[LazyResourceLoader] Ресурс «{key}» типа {typeof(T).Name} не найден (async).", this);
                onLoaded?.Invoke(null);
                yield break;
            }

            _cache[key] = asset;
            onLoaded?.Invoke(asset);
        }

        /// <summary>Проверяет, лежит ли ресурс в кэше, не вызывая загрузку.</summary>
        public bool TryGetCached<T>(string key, out T asset) where T : UnityEngine.Object
        {
            if (_cache.TryGetValue(key, out UnityEngine.Object cached) && cached is T typed)
            {
                asset = typed;
                return true;
            }
            asset = null;
            return false;
        }

        /// <summary>Убирает ресурс из кэша и выгружает его (если на него больше нет ссылок).</summary>
        public bool Unload(string key)
        {
            if (!_cache.TryGetValue(key, out UnityEngine.Object asset)) return false;

            _cache.Remove(key);
            if (asset != null) Resources.UnloadAsset(asset);
            return true;
        }

        /// <summary>Очищает кэш и просит Unity выгрузить неиспользуемые ресурсы.</summary>
        public void Clear()
        {
            _cache.Clear();
            Resources.UnloadUnusedAssets();
        }
    }
}
