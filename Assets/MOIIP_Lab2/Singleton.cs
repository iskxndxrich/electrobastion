using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>
    /// Потокобезопасный обобщённый синглтон-компонент (паттерн Singleton).
    /// Наследник: <c>public sealed class GameManager : Singleton&lt;GameManager&gt;</c>.
    /// При переопределении Awake обязательно вызывайте base.Awake().
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static readonly object Gate = new object();
        private static bool _applicationQuitting;

        /// <summary>Единственный экземпляр или null, если его нет в сцене / приложение завершается.</summary>
        public static T Instance
        {
            get
            {
                if (_applicationQuitting) return null;
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        /// <summary>Если true — объект переносится в DontDestroyOnLoad (переживает смену сцен).</summary>
        protected virtual bool Persistent => false;

        protected virtual void Awake()
        {
            InitializeSingleton();
        }

        private void InitializeSingleton()
        {
            lock (Gate)
            {
                if (_instance != null && !ReferenceEquals(_instance, this))
                {
                    // Защита от дубля: второй экземпляр уничтожается, первый остаётся главным.
                    Debug.LogWarning($"[Singleton] Дубликат {typeof(T).Name} на объекте «{name}» уничтожен.", this);
                    Destroy(gameObject);
                    return;
                }

                if (_instance == null)
                {
                    // Приведение через object: Singleton<T> не обязан быть T на этапе компиляции,
                    // но фактически это всегда наследник T (например, GameManager).
                    _instance = (T)(object)this;
                    if (Persistent) DontDestroyOnLoad(gameObject);
                }
            }
        }

        protected virtual void OnDestroy()
        {
            lock (Gate)
            {
                if (ReferenceEquals(_instance, this)) _instance = null;
            }
        }

        protected virtual void OnApplicationQuit()
        {
            _applicationQuitting = true;
        }

        // Сброс статики при входе в Play Mode, если отключён Domain Reload.
        // Unity запрещает [RuntimeInitializeOnLoadMethod] внутри generic-класса, поэтому атрибут
        // ставится в конкретном наследнике (GameManager), который вызывает этот метод.
        public static void ResetStaticState()
        {
            lock (Gate)
            {
                _instance = null;
                _applicationQuitting = false;
            }
        }
    }
}
