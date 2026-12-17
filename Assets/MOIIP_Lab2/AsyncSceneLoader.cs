using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Moiip.Lab2
{
    /// <summary>
    /// Асинхронная загрузка сцен на корутинах (паттерн Async loading).
    /// Возможности: прогресс 0..1, отложенная активация (allowSceneActivation),
    /// кэш уже загруженных сцен (повторный запрос не перезагружает сцену),
    /// выгрузка сцены, защита от параллельной загрузки одной и той же сцены.
    /// Сцены должны быть добавлены в Build Profiles / Build Settings.
    /// </summary>
    public sealed class AsyncSceneLoader : MonoBehaviour
    {
        private readonly HashSet<string> _loadedScenes = new HashSet<string>();
        private readonly HashSet<string> _loadingScenes = new HashSet<string>();
        private readonly Dictionary<string, AsyncOperation> _pendingOperations = new Dictionary<string, AsyncOperation>();
        private readonly Dictionary<string, Action> _pendingCallbacks = new Dictionary<string, Action>();

        public int LoadedCount => _loadedScenes.Count;
        public int PendingCount => _pendingOperations.Count;

        private void Awake()
        {
            // Уже открытые сцены попадают в кэш, чтобы не грузить их повторно.
            int count = SceneManager.sceneCount;
            for (int i = 0; i < count; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !string.IsNullOrEmpty(scene.name)) _loadedScenes.Add(scene.name);
            }
        }

        public bool IsLoaded(string sceneName) => _loadedScenes.Contains(sceneName);
        public bool IsLoading(string sceneName) => _loadingScenes.Contains(sceneName);

        /// <summary>
        /// Запускает асинхронную загрузку сцены в режиме Additive.
        /// Если сцена уже загружена — сразу сообщает прогресс 1 и вызывает onLoaded (кэш).
        /// Если activateWhenReady = false — сцена останавливается на 0.9 и ждёт ActivatePending.
        /// </summary>
        public Coroutine LoadSceneAsync(string sceneName, Action<float> onProgress = null, Action onLoaded = null,
            bool activateWhenReady = true)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[AsyncSceneLoader] Пустое имя сцены.", this);
                return null;
            }

            if (_loadedScenes.Contains(sceneName))
            {
                // Кэш: сцена уже загружена — мгновенный «прогресс» без реальной загрузки.
                onProgress?.Invoke(1f);
                onLoaded?.Invoke();
                return null;
            }

            if (_loadingScenes.Contains(sceneName))
            {
                Debug.LogWarning($"[AsyncSceneLoader] Сцена «{sceneName}» уже загружается — повторный запрос проигнорирован.", this);
                return null;
            }

            return StartCoroutine(LoadRoutine(sceneName, onProgress, onLoaded, activateWhenReady));
        }

        private IEnumerator LoadRoutine(string sceneName, Action<float> onProgress, Action onLoaded, bool activateWhenReady)
        {
            _loadingScenes.Add(sceneName);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                Debug.LogError($"[AsyncSceneLoader] Не удалось начать загрузку сцены «{sceneName}». " +
                               "Добавьте её в Build Settings (Build Profiles).", this);
                _loadingScenes.Remove(sceneName);
                yield break;
            }

            // Не активируем сцену, пока не дочитаем до 0.9 — так можно показать экран загрузки.
            operation.allowSceneActivation = false;

            while (operation.progress < 0.9f)
            {
                onProgress?.Invoke(Mathf.Clamp01(operation.progress / 0.9f));
                yield return null;
            }

            if (!activateWhenReady)
            {
                onProgress?.Invoke(0.9f);
                _pendingOperations[sceneName] = operation;
                if (onLoaded != null) _pendingCallbacks[sceneName] = onLoaded;
                _loadingScenes.Remove(sceneName);
                Debug.Log($"[AsyncSceneLoader] Сцена «{sceneName}» готова (0.9), ожидает активации.", this);
                yield break;
            }

            onProgress?.Invoke(1f);
            operation.allowSceneActivation = true;

            while (!operation.isDone) yield return null;

            _loadedScenes.Add(sceneName);
            _loadingScenes.Remove(sceneName);
            Debug.Log($"[AsyncSceneLoader] Сцена «{sceneName}» загружена (кэш обновлён).", this);
            onLoaded?.Invoke();
        }

        /// <summary>Активирует сцену, ранее загруженную с activateWhenReady = false.</summary>
        public bool ActivatePending(string sceneName)
        {
            if (!_pendingOperations.TryGetValue(sceneName, out AsyncOperation operation)) return false;

            _pendingOperations.Remove(sceneName);
            operation.allowSceneActivation = true;
            _loadedScenes.Add(sceneName);
            _loadingScenes.Remove(sceneName);

            if (_pendingCallbacks.TryGetValue(sceneName, out Action callback))
            {
                _pendingCallbacks.Remove(sceneName);
                callback?.Invoke();
            }
            return true;
        }

        /// <summary>Выгружает ранее загруженную сцену и убирает её из кэша.</summary>
        public Coroutine UnloadSceneAsync(string sceneName, Action onUnloaded = null)
        {
            return StartCoroutine(UnloadRoutine(sceneName, onUnloaded));
        }

        private IEnumerator UnloadRoutine(string sceneName, Action onUnloaded)
        {
            if (!_loadedScenes.Contains(sceneName))
            {
                onUnloaded?.Invoke();
                yield break;
            }

            AsyncOperation operation = SceneManager.UnloadSceneAsync(sceneName);
            if (operation != null) yield return operation;

            _loadedScenes.Remove(sceneName);
            Debug.Log($"[AsyncSceneLoader] Сцена «{sceneName}» выгружена и удалена из кэша.", this);
            onUnloaded?.Invoke();
        }
    }
}
