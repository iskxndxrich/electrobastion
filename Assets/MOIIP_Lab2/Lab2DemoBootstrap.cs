using System.Collections;
using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>
    /// Демо-сцена ЛР2 «Архитектура». В одном месте показывает все паттерны:
    ///  • Singleton     — GameManager (счёт, Unique Instance);
    ///  • ObjectPool    — пул снарядов Projectile с прогревом;
    ///  • EventBus      — публикация ScoreChangedEvent и подписка на неё (Observer / Event-driven);
    ///  • Memoizer      — кэширование тяжёлого вычисления (хиты/промахи);
    ///  • LazyResourceLoader — ленивая загрузка TextAsset из Resources по требованию;
    ///  • AsyncSceneLoader   — компонент на том же объекте (пример вызова — в меню компонента).
    /// </summary>
    public class Lab2DemoBootstrap : MonoBehaviour
    {
        [Header("Пул снарядов (ObjectPool)")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float spawnInterval = 0.15f;
        [SerializeField] private Vector3 launchVelocity = new Vector3(0f, 5.5f, 4.5f);
        [SerializeField] private int initialPoolSize = 24;
        [SerializeField] private int maxPoolSize = 128;

        [Header("Кэш вычислений (Memoizer)")]
        [SerializeField] private float memoInterval = 1f;
        [SerializeField] private int memoKeys = 4;

        [Header("Ленивая загрузка (LazyResourceLoader)")]
        [SerializeField] private string lazyResourceKey = "Lab2/lazy_note";

        private ObjectPool<Projectile> _pool;
        private Memoizer<int, long> _memo;
        private LazyResourceLoader _lazy;
        private AsyncSceneLoader _sceneLoader;

        private float _nextSpawnTime;
        private float _nextMemoTime;
        private int _shotCounter;
        private int _memoRequests;
        private bool _lazyNoteLoaded;
        private long _lastMemoValue;

        // Статистика для HUD (OnGUI)
        private int _eventsReceived;
        private int _lastScore;
        private int _lastDelta;
        private string _guiMessage = "";

        private void Awake()
        {
            if (projectilePrefab == null)
            {
                Debug.LogError("[Lab2DemoBootstrap] Не назначен projectilePrefab", this);
                enabled = false;
                return;
            }

            // ObjectPool: создаём пул и прогреваем 24 снаряда заранее.
            _pool = new ObjectPool<Projectile>(projectilePrefab, transform, prewarm: initialPoolSize, maxSize: maxPoolSize);

            // Memoizer: фабрика тяжёлого вычисления вызывается только при промахе кэша.
            _memo = new Memoizer<int, long>(ComputeHeavyValue, initialCapacity: memoKeys);

            // Lazy loading: компонент ничего не грузит до первого обращения.
            _lazy = GetComponent<LazyResourceLoader>() ?? gameObject.AddComponent<LazyResourceLoader>();
            _sceneLoader = GetComponent<AsyncSceneLoader>();

            // Observer / Event-driven: подписываемся на событие изменения счёта.
            EventBus.Subscribe<ScoreChangedEvent>(OnScoreChanged);

            // Singleton: обращаемся к единственному экземпляру менеджера.
            if (GameManager.Instance != null)
            {
                Debug.Log($"[Lab2DemoBootstrap] GameManager.Instance найден: {GameManager.Instance.name}", this);
            }
            else
            {
                Debug.LogWarning("[Lab2DemoBootstrap] GameManager в сцене не найден.", this);
            }

            _nextSpawnTime = Time.time;
            _nextMemoTime = Time.time + memoInterval;
        }

        private void Start()
        {
            // Демонстрация ленивой загрузки по требованию (синхронно, один раз).
            TextAsset note = _lazy.Load<TextAsset>(lazyResourceKey);
            _lazyNoteLoaded = note != null;
            if (note != null)
            {
                Debug.Log($"[Lab2DemoBootstrap] LazyResourceLoader загрузил «{lazyResourceKey}»: «{note.text.Trim()}»", this);
            }
            StartCoroutine(LoadLazyAsyncDemo());
        }

        private IEnumerator LoadLazyAsyncDemo()
        {
            // Асинхронный вариант ленивой загрузки: второй запрос того же ключа придёт из кэша.
            yield return null;
            TextAsset second = null;
            yield return _lazy.LoadAsync<TextAsset>(lazyResourceKey, asset => second = asset);
            Debug.Log(second != null
                ? $"[Lab2DemoBootstrap] Повторный LoadAsync «{lazyResourceKey}» обслужен кэшем (hits={_lazy.Hits}, misses={_lazy.Misses})."
                : "[Lab2DemoBootstrap] Асинхронный ленивый ресурс не найден — проверьте Assets/MOIIP_Lab2/Resources/Lab2/lazy_note.txt", this);
        }

        private void Update()
        {
            // --- Пул снарядов: берём объект из пула вместо Instantiate ---
            if (Time.time >= _nextSpawnTime)
            {
                _nextSpawnTime = Time.time + Mathf.Max(0.02f, spawnInterval);
                SpawnProjectile();
            }

            // --- Memoizer: раз в memoInterval запрашиваем «тяжёлое» значение ---
            if (Time.time >= _nextMemoTime)
            {
                _nextMemoTime = Time.time + Mathf.Max(0.1f, memoInterval);
                int key = _memoRequests % Mathf.Max(1, memoKeys);
                _lastMemoValue = _memo.Get(key); // первый раз для ключа — вычисление, далее — кэш
                _memoRequests++;
            }
        }

        private void SpawnProjectile()
        {
            Vector3 origin = spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up * 1.5f;
            Quaternion rotation = Quaternion.LookRotation(launchVelocity);
            Projectile projectile = _pool.Get(origin, rotation);

            _shotCounter++;
            Vector3 velocity = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-10f, 10f), 0f) * launchVelocity;
            projectile.Launch(velocity, _pool, _shotCounter);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterShot();

                // Каждый третий выстрел «попадает» — менеджер публикует событие в EventBus.
                if (_shotCounter % 3 == 0)
                {
                    GameManager.Instance.AddScore(10, _shotCounter, projectile.transform.position);
                }
            }
        }

        // Обработчик события ScoreChangedEvent (Observer).
        private void OnScoreChanged(ScoreChangedEvent evt)
        {
            _eventsReceived++;
            _lastScore = evt.Score;
            _lastDelta = evt.Delta;
        }

        /// <summary>Тяжёлое детерминированное вычисление (xorshift, 2 млн итераций) — имитация тяжёлой функции.</summary>
        private static long ComputeHeavyValue(int seed)
        {
            ulong x = (ulong)(seed + 1) * 0x9E3779B97F4A7C15UL;
            for (int i = 0; i < 2_000_000; i++)
            {
                x ^= x << 13;
                x ^= x >> 7;
                x ^= x << 17;
            }
            return (long)(x & 0x7FFFFFFFFFFFFFFFUL);
        }

        private void OnDestroy()
        {
            // Обязательная отписка от событий при уничтожении объекта.
            EventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12f, 12f, 520f, 330f), GUI.skin.box);
            GUILayout.Label("<b>ЛР2 — Архитектура (прототип на базе ПИИ4 / Electrobastion)</b>", new GUIStyle(GUI.skin.label) { richText = true });

            GUILayout.Label($"Singleton GameManager: {(GameManager.Instance != null ? "есть" : "нет")} | счёт = {(GameManager.Instance != null ? GameManager.Instance.Score : 0)} | выстрелов = {(GameManager.Instance != null ? GameManager.Instance.ShotsFired : 0)}");
            GUILayout.Label($"ObjectPool: всего {_pool.CountAll}, активно {_pool.CountActive}, в резерве {_pool.CountInactive}, создано {_pool.Created}, уничтожено {_pool.Destroyed}");
            GUILayout.Label($"EventBus: получено событий {_eventsReceived} | последнее: +{_lastDelta} (счёт {_lastScore}), подписчиков {EventBus.SubscriberCount<ScoreChangedEvent>()}");
            GUILayout.Label($"Memoizer: запросов {_memoRequests}, попаданий {_memo.Hits}, промахов {_memo.Misses}, hit rate {_memo.HitRate:P0}, значение {_lastMemoValue}");
            GUILayout.Label($"LazyResourceLoader: в кэше {_lazy.CachedCount}, hits {_lazy.Hits}, misses {_lazy.Misses}, ресурс «{lazyResourceKey}»: {(_lazyNoteLoaded ? "загружен" : "не найден")}");
            GUILayout.Label($"AsyncSceneLoader: {( _sceneLoader != null ? $"компонент есть, загружено сцен: {_sceneLoader.LoadedCount}" : "компонент не добавлен")}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Опубликовать событие вручную"))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddScore(5, 0, transform.position);
                    _guiMessage = "Опубликовано ScoreChangedEvent (AddScore +5).";
                }
            }
            if (GUILayout.Button("Сбросить кэш Memoizer"))
            {
                _memo.Clear();
                _memoRequests = 0;
                _guiMessage = "Кэш Memoizer очищен — следующие вызовы снова промахнутся.";
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_guiMessage)) GUILayout.Label(_guiMessage);
            GUILayout.EndArea();
        }
    }
}
