using System.Collections;
using UnityEngine;

namespace Moiip.Lab3
{
    /// <summary>
    /// Прогоняет бенчмарк освещения: для каждого профиля (Baked, Realtime)
    /// выдерживает прогрев warmupSeconds, затем measureSeconds измеряет FpsMeter
    /// и пишет строку в CSV через BenchmarkLogger. Управление — кнопками в OnGUI
    /// (не зависит от Input System) или галочкой runOnStart.
    /// </summary>
    public class Lab3BenchmarkRunner : MonoBehaviour
    {
        [SerializeField] private LightingModeController lightingController;
        [SerializeField] private FpsMeter fpsMeter;
        [SerializeField] private float warmupSeconds = 3f;
        [SerializeField] private float measureSeconds = 30f;
        [SerializeField] private bool runOnStart = false;
        [SerializeField] private string outputDirectory = ""; // пусто => Application.persistentDataPath/MOIIP_Lab3

        private BenchmarkLogger _logger;
        private bool _running;
        private bool _hasResults;
        private FpsStats _bakedStats;
        private FpsStats _realtimeStats;
        private GUIStyle _richLabel;

        public bool IsRunning => _running;
        public string SummaryCsvPath => _logger != null ? _logger.SummaryCsvPath : "";

        private void Start()
        {
            if (lightingController == null) lightingController = FindFirstObjectByType<LightingModeController>();
            if (fpsMeter == null)
            {
                fpsMeter = FindFirstObjectByType<FpsMeter>();
                if (fpsMeter == null) fpsMeter = gameObject.AddComponent<FpsMeter>();
            }

            _logger = new BenchmarkLogger(outputDirectory);
            _logger.LogLine($"Стенд ЛР3 готов. CSV: {_logger.SummaryCsvPath}. Прогрев {warmupSeconds:F1} с, замер {measureSeconds:F1} с на профиль.");

            if (runOnStart) StartBenchmark();
        }

        /// <summary>Запускает полный прогон (Baked → Realtime), если он ещё не идёт.</summary>
        public void StartBenchmark()
        {
            if (_running) return;
            StartCoroutine(RunAllCoroutine());
        }

        private IEnumerator RunAllCoroutine()
        {
            if (lightingController == null)
            {
                Debug.LogError("[ЛР3] LightingModeController не найден — прогон невозможен.", this);
                yield break;
            }
            if (fpsMeter == null)
            {
                Debug.LogError("[ЛР3] FpsMeter не найден — прогон невозможен.", this);
                yield break;
            }

            _running = true;
            _hasResults = false;

            for (int p = 0; p < 2; p++)
            {
                LightingProfile profile = p == 0 ? LightingProfile.Baked : LightingProfile.Realtime;
                lightingController.ApplyProfile(profile);

                // Даём настройкам примениться и прогрев GPU/шейдеров.
                _logger.LogLine($"Профиль {profile}: прогрев {warmupSeconds:F1} с...");
                yield return null;
                yield return null;
                fpsMeter.Begin();
                yield return new WaitForSecondsRealtime(Mathf.Max(0f, warmupSeconds));

                // Сбрасываем окно после прогрева и меряем «чистый» интервал.
                fpsMeter.Begin();
                yield return new WaitForSecondsRealtime(Mathf.Max(1f, measureSeconds));

                FpsStats stats = fpsMeter.EndAndGetStats();
                string notes = profile == LightingProfile.Baked
                    ? "Baked: лайтмапы (если запечены в Edit Mode), pixelLightCount снижен"
                    : "Realtime: ForcePixel + мягкие тени, больше пиксельных источников";
                _logger.WriteRow(profile.ToString(), stats, notes);

                if (profile == LightingProfile.Baked) _bakedStats = stats;
                else _realtimeStats = stats;
            }

            _hasResults = true;
            _running = false;
            _logger.LogLine("Прогон завершён: два профиля записаны в CSV. Сравните avg_fps и p95_frame_ms.");
        }

        private void OnGUI()
        {
            if (_richLabel == null)
            {
                _richLabel = new GUIStyle(GUI.skin.label) { richText = true };
            }

            GUILayout.BeginArea(new Rect(Screen.width - 380f, 12f, 368f, 300f), GUI.skin.box);
            GUILayout.Label("<b>ЛР3 — бенчмарк освещения (Baked vs Realtime)</b>", _richLabel);

            if (_logger != null)
            {
                GUILayout.Label($"CSV: {_logger.SummaryCsvPath}");
            }

            if (_running)
            {
                GUILayout.Label("Идёт прогон: прогрев + замер каждого профиля...");
            }
            else
            {
                if (GUILayout.Button($"Запустить прогон (Baked → Realtime, {warmupSeconds:F0}+{measureSeconds:F0} с × 2)"))
                {
                    StartBenchmark();
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Профиль Baked")) lightingController?.ApplyProfile(LightingProfile.Baked);
            if (GUILayout.Button("Профиль Realtime")) lightingController?.ApplyProfile(LightingProfile.Realtime);
            GUILayout.EndHorizontal();

            GUILayout.Label($"Текущий профиль: {(lightingController != null ? lightingController.CurrentProfile.ToString() : "—")}");

            if (_hasResults)
            {
                GUILayout.Label($"Baked:    avg {_bakedStats.AvgFps:F1} FPS, p95 кадра {_bakedStats.P95FrameMs:F2} мс");
                GUILayout.Label($"Realtime: avg {_realtimeStats.AvgFps:F1} FPS, p95 кадра {_realtimeStats.P95FrameMs:F2} мс");
            }
            GUILayout.EndArea();
        }
    }
}
