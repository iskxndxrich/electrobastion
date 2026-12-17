using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace Moiip.Lab5
{
    /// <summary>
    /// Сравнение в сцене: «в лоб» (Instantiate + Destroy на каждую операцию) против
    /// пула (ObjectPool.Get + Release). Считает время операций (Stopwatch),
    /// число сборок мусора (GC.CollectionCount), размер управляемой кучи
    /// (GC.GetTotalMemory) до/после и пик во время прогона. Результаты — в CSV
    /// и в таблицу OnGUI. Точные цифры по аллокациям в Unity даёт Memory Profiler;
    /// здесь — оценка через GC.GetTotalMemory, без привязки к внутренним счётчикам.
    /// </summary>
    public class PoolVsInstantiateDemo : MonoBehaviour
    {
        [Header("Сценарий")]
        [Tooltip("Шаблон объекта (префаб или неактивный объект сцены) с компонентом PooledCube.")]
        [SerializeField] private PooledCube template;

        [Tooltip("Сколько операций «взять/освободить» выполнить в каждом режиме.")]
        [SerializeField] private int operations = 20000;

        [Tooltip("Сколько операций выполнять за один кадр (остальное — в следующих кадрах).")]
        [SerializeField] private int batchSize = 2000;

        [SerializeField] private Vector3 spawnAreaCenter = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private Vector3 spawnAreaSize = new Vector3(16f, 2f, 16f);
        [SerializeField] private bool runOnStart = false;

        private ObjectPool<PooledCube> _pool;
        private readonly List<PoolMetrics> _results = new List<PoolMetrics>();
        private bool _running;
        private string _csvPath;
        private GUIStyle _richLabel;
        private double _sink;

        public bool IsRunning => _running;
        public string CsvPath => _csvPath;
        public IReadOnlyList<PoolMetrics> Results => _results;

        private void Start()
        {
            if (template == null)
            {
                UnityEngine.Debug.LogError("[PoolVsInstantiateDemo] Не назначен template (PooledCube).", this);
                enabled = false;
                return;
            }

            _pool = new ObjectPool<PooledCube>(template, transform, prewarm: 32, maxSize: 1024);

            _csvPath = Path.Combine(Application.persistentDataPath, "MOIIP_Lab5", "lab5-pool-vs-instantiate.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(_csvPath));
            if (!File.Exists(_csvPath))
            {
                File.WriteAllText(_csvPath, PoolMetrics.CsvHeader + "\n", new UTF8Encoding(false));
            }

            if (runOnStart) Run();
        }

        public void Run()
        {
            if (_running || !isActiveAndEnabled) return;
            StartCoroutine(RunComparison());
        }

        private IEnumerator RunComparison()
        {
            if (_running || template == null) yield break;
            _running = true;
            _results.Clear();

            int ops = Mathf.Max(1, operations);

            // Прогрев обоих путей (JIT, буферы Unity), результаты не пишем.
            yield return RunMode("warmup", usePool: true, opCount: Mathf.Min(200, ops), record: false);
            yield return RunMode("warmup", usePool: false, opCount: Mathf.Min(200, ops), record: false);

            // Порядок фиксирован: сначала «в лоб», затем пул.
            yield return RunMode("Instantiate+Destroy (в лоб)", usePool: false, opCount: ops, record: true);
            yield return RunMode("ObjectPool Get+Release", usePool: true, opCount: ops, record: true);

            _running = false;
            UnityEngine.Debug.Log("[ЛР5] Сравнение завершено. CSV: " + _csvPath);
        }

        private IEnumerator RunMode(string scenario, bool usePool, int opCount, bool record)
        {
            // Стабилизируем память перед замером.
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();
            yield return null;
            yield return null;

            long before = PoolMetrics.CurrentManagedMemory;
            long peak = before;
            int g0 = System.GC.CollectionCount(0);
            int g1 = System.GC.CollectionCount(1);
            int g2 = System.GC.CollectionCount(2);

            double elapsedMs = 0.0;
            int done = 0;
            int step = Mathf.Max(1, batchSize);

            while (done < opCount)
            {
                int n = Mathf.Min(step, opCount - done);

                // Таймер измеряет только вызовы операций, без ожидания кадра.
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < n; i++)
                {
                    Vector3 pos = RandomPosition();
                    Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                    if (usePool)
                    {
                        PooledCube cube = _pool.Get(pos, rot);
                        _sink += cube.transform.position.sqrMagnitude; // имитация полезного использования
                        _pool.Release(cube);
                    }
                    else
                    {
                        // «В лоб»: каждый раз новый объект и Destroy (отложенный до конца кадра).
                        PooledCube cube = Instantiate(template, pos, rot);
                        cube.gameObject.SetActive(true);
                        _sink += cube.transform.position.sqrMagnitude;
                        Destroy(cube.gameObject);
                    }
                }
                sw.Stop();
                elapsedMs += sw.Elapsed.TotalMilliseconds;
                done += n;

                long memNow = PoolMetrics.CurrentManagedMemory;
                if (memNow > peak) peak = memNow;

                // Конец кадра: Unity обрабатывает отложенные Destroy, освобождая объекты.
                yield return null;
            }

            if (!usePool) yield return null; // даём последнему кадру уничтожить объекты

            long after = PoolMetrics.CurrentManagedMemory;
            int d0 = System.GC.CollectionCount(0) - g0;
            int d1 = System.GC.CollectionCount(1) - g1;
            int d2 = System.GC.CollectionCount(2) - g2;

            var metrics = PoolMetrics.Capture(scenario, opCount, elapsedMs, before, after, peak, d0, d1, d2);
            if (record)
            {
                _results.Add(metrics);
                WriteCsvRow(metrics);
                UnityEngine.Debug.Log("[ЛР5] " + metrics);
            }
        }

        private Vector3 RandomPosition()
        {
            return spawnAreaCenter + new Vector3(
                (Random.value - 0.5f) * spawnAreaSize.x,
                (Random.value - 0.5f) * spawnAreaSize.y,
                (Random.value - 0.5f) * spawnAreaSize.z);
        }

        private void WriteCsvRow(PoolMetrics metrics)
        {
            try
            {
                File.AppendAllText(_csvPath, metrics.ToCsvRow() + "\n", new UTF8Encoding(false));
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PoolVsInstantiateDemo] Не удалось записать CSV «{_csvPath}»: {ex.Message}", this);
            }
        }

        private void OnGUI()
        {
            if (_richLabel == null) _richLabel = new GUIStyle(GUI.skin.label) { richText = true };

            GUILayout.BeginArea(new Rect(12f, 12f, 640f, 300f), GUI.skin.box);
            GUILayout.Label("<b>ЛР5 — пул против Instantiate/Destroy в сцене</b>", _richLabel);

            if (_running)
            {
                GUILayout.Label("Идёт прогон (2 режима × операции, батчами по кадрам)...");
            }
            else if (GUILayout.Button($"Запустить сравнение ({operations} операций × 2 режима)"))
            {
                Run();
            }

            foreach (PoolMetrics m in _results)
            {
                GUILayout.Label($"<b>{m.Scenario}</b>: {m.ElapsedMs:F2} мс ({m.MsPerOp:F4} мс/оп) | " +
                                $"managed Δ {m.ManagedDeltaBytes / 1024.0:+0.0;-0.0;0.0} КБ, пик {m.ManagedPeakBytes / 1024.0:F1} КБ | GC {m.Gc0}/{m.Gc1}/{m.Gc2}");
            }

            if (_results.Count >= 2 && _results[1].ElapsedMs > 0.0001)
            {
                double timeSpeedup = _results[0].ElapsedMs / _results[1].ElapsedMs;
                GUILayout.Label($"Пул быстрее по времени операций в {timeSpeedup:F1} раз. " +
                                "Помните: Destroy отложен до конца кадра — его полную стоимость смотрите в Profiler (Instantiate/Destroy), а пик памяти — в Memory Profiler.");
            }
            GUILayout.Label($"CSV: {_csvPath}");
            GUILayout.EndArea();
        }
    }
}
