using System.Text;
using UnityEngine;

namespace Moiip.Lab1
{
    // Исправленные версии горячих точек из ProfilerHotspots.cs.
    // MonoBehaviour-части объявлены в одноимённых файлах (CachedReferencesDemo.cs и т.д.).

    /// <summary>
    /// Исправление FindHotspot: ссылки и компоненты кэшируются один раз в Awake,
    /// TryGetComponent не создаёт мусора, в Update — только обращения к полям.
    /// </summary>
    public partial class CachedReferencesDemo
    {
        [SerializeField] private GameObject target;

        private Rigidbody _selfRigidbody;
        private Rigidbody _targetRigidbody;
        private Transform _targetTransform;
        private int _ticks;

        private void Awake()
        {
            // Однократный поиск: TryGetComponent не аллоцирует и не ищет по имени.
            if (!TryGetComponent(out _selfRigidbody))
            {
                Debug.LogWarning("[CachedReferencesDemo] На объекте нет Rigidbody", this);
            }

            if (target == null)
            {
                // Однократный поиск по сцене (современный API Unity 6).
                FindHotspot other = FindFirstObjectByType<FindHotspot>();
                if (other != null) target = other.gameObject;
            }

            if (target != null)
            {
                target.TryGetComponent(out _targetRigidbody);
                _targetTransform = target.transform; // Transform тоже кэшируем
            }
        }

        private void Update()
        {
            // Никаких Find/GetComponent в кадре: только закэшированные ссылки.
            if (_targetTransform == null) return;

            Vector3 toTarget = _targetTransform.position - transform.position;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                _ticks++; // полезная работа «каждый кадр»
            }
        }

        public int Ticks => _ticks;
    }

    /// <summary>
    /// Исправление AllocationHotspot: один переиспользуемый StringBuilder,
    /// ручное форматирование float/int без боксинга и без промежуточных строк,
    /// HUD обновляется не каждый кадр, а раз в refreshInterval секунд.
    /// </summary>
    public partial class StringBuilderHud
    {
        [Tooltip("Интервал обновления текста HUD, сек.")]
        public float refreshInterval = 0.2f;

        private readonly StringBuilder _sb = new StringBuilder(128);
        private string _cachedText = "HUD: ожидание данных...";
        private GUIStyle _style;
        private float _nextRefresh;
        private int _framesInWindow;
        private float _frameTimeAccum;

        private void Update()
        {
            _framesInWindow++;
            _frameTimeAccum += Time.unscaledDeltaTime;

            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + Mathf.Max(0.05f, refreshInterval);

            float fps = _frameTimeAccum > 0.0001f ? _framesInWindow / _frameTimeAccum : 0f;
            SetText(fps, Time.frameCount, transform.position);

            _framesInWindow = 0;
            _frameTimeAccum = 0f;
        }

        /// <summary>
        /// Пересобирает текст в переиспользуемом StringBuilder.
        /// Append(int) и Append(char) не упаковывают значения; дробные числа
        /// пишутся поразрядно, поэтому промежуточных строк не возникает.
        /// Единственная аллокация — итоговая строка для GUI.Label, и только
        /// на одно обновление HUD (5 раз в секунду при refreshInterval = 0.2).
        /// </summary>
        public void SetText(float fps, int frame, Vector3 pos)
        {
            _sb.Clear(); // ёмкость буфера сохраняется между вызовами

            _sb.Append("FPS: ");
            AppendFixed(fps, 1);
            _sb.Append(" | кадр: ").Append(frame);
            _sb.Append(" | pos: (");
            AppendFixed(pos.x, 1);
            _sb.Append("; ");
            AppendFixed(pos.y, 1);
            _sb.Append("; ");
            AppendFixed(pos.z, 1);
            _sb.Append(')');

            _cachedText = _sb.ToString();
        }

        private void AppendFixed(float value, int decimals)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                _sb.Append("n/a");
                return;
            }

            bool negative = value < 0f;
            if (negative) value = -value;

            long scale = 1;
            for (int i = 0; i < decimals; i++) scale *= 10;

            long rounded = (long)Mathf.Round(value * scale);
            long whole = rounded / scale;
            long frac = rounded % scale;

            if (negative && rounded != 0) _sb.Append('-');
            _sb.Append(whole);

            if (decimals > 0)
            {
                _sb.Append('.');
                long div = scale / 10;
                for (int i = 0; i < decimals; i++)
                {
                    _sb.Append((char)('0' + (int)((frac / div) % 10)));
                    div /= 10;
                }
            }
        }

        private void OnGUI()
        {
            if (_style == null)
            {
                // GUIStyle создаётся один раз, а не каждый кадр.
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    richText = false,
                    normal = { textColor = Color.white }
                };
            }

            var rect = new Rect(12f, 12f, 560f, 28f);
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(rect, _cachedText, _style);
        }

        public string CachedText => _cachedText;
    }

    /// <summary>
    /// Исправление PhysicsHotspot: NonAlloc-буферы (один массив на компонент),
    /// LayerMask, QueryTriggerInteraction.Ignore и разумный интервал опроса.
    /// </summary>
    public partial class PhysicsOptimizedDemo
    {
        [SerializeField] private float radius = 3f;
        [SerializeField] private float range = 25f;

        [Tooltip("Интервал опроса физики, сек. (вместо каждого кадра).")]
        [SerializeField] private float interval = 0.2f;

        [Tooltip("Маска слоёв, которые реально интересуют (в стенде — слой Obstacles).")]
        [SerializeField] private LayerMask obstacleMask = ~0;

        // Буферы выделяются один раз при создании компонента.
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private readonly RaycastHit[] _rayBuffer = new RaycastHit[16];

        private float _nextCastTime;
        private int _overlapFound;
        private int _rayHits;

        private void Update()
        {
            if (Time.time < _nextCastTime) return; // разумный интервал вместо каждого кадра
            _nextCastTime = Time.time + Mathf.Max(0.05f, interval);

            int count = Physics.OverlapSphereNonAlloc(
                transform.position, radius, _overlapBuffer, obstacleMask, QueryTriggerInteraction.Ignore);
            _overlapFound = count;
            if (count == 0) return;

            Vector3 origin = transform.position + Vector3.up * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Collider c = _overlapBuffer[i];
                if (c == null) continue;

                Vector3 dir = c.transform.position - origin;
                if (dir.sqrMagnitude < 0.0001f) continue;

                int hits = Physics.RaycastNonAlloc(
                    origin, dir.normalized, _rayBuffer, range, obstacleMask, QueryTriggerInteraction.Ignore);
                _rayHits += hits;
            }
        }

        public int OverlapFound => _overlapFound;
        public int RayHits => _rayHits;
    }

    /// <summary>
    /// Исправление InstantiateHotspot: объекты берутся из ObjectPool и возвращаются
    /// в него, а не создаются/уничтожаются каждый кадр.
    /// </summary>
    public partial class PooledSpawnerDemo
    {
        [Tooltip("Префаб/шаблон снаряда с компонентом PooledBullet (назначается сборщиком стенда).")]
        public PooledBullet bulletPrefab;

        [Tooltip("Интервал спавна, сек.")]
        [SerializeField] private float spawnInterval = 0.05f;

        [Tooltip("Скорость снаряда, м/с.")]
        [SerializeField] private float speed = 12f;

        private ObjectPool<PooledBullet> _pool;
        private float _nextSpawnTime;
        private int _spawnedTotal;

        private void Awake()
        {
            if (bulletPrefab == null)
            {
                Debug.LogError("[PooledSpawnerDemo] Не назначен bulletPrefab", this);
                enabled = false;
                return;
            }

            // Пул создаётся один раз, 32 объекта прогреваются заранее.
            _pool = new ObjectPool<PooledBullet>(bulletPrefab, transform, prewarm: 32, maxSize: 256);
        }

        private void Update()
        {
            if (Time.time < _nextSpawnTime) return;
            _nextSpawnTime = Time.time + Mathf.Max(0.01f, spawnInterval);

            Quaternion aim = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
            Vector3 velocity = aim * Vector3.forward * speed;

            // Вместо Instantiate — Get из пула.
            PooledBullet bullet = _pool.Get(transform.position + Vector3.up * 0.5f, aim);
            bullet.Launch(velocity, _pool);
            _spawnedTotal++;
        }

        public int SpawnedTotal => _spawnedTotal;
        public int PoolActive => _pool != null ? _pool.CountActive : 0;
        public int PoolInactive => _pool != null ? _pool.CountInactive : 0;
        public int PoolCreated => _pool != null ? _pool.Created : 0;
    }
}
