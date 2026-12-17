using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Moiip.Lab3
{
    [Serializable]
    public struct FpsStats
    {
        public int Frames;
        public float ElapsedSeconds;
        public float AvgFps;
        public float MinFps;        // по худшему (самому долгому) кадру
        public float MaxFps;        // по лучшему (самому быстрому) кадру
        public float AvgFrameMs;
        public float MinFrameMs;
        public float MaxFrameMs;
        public float P95FrameMs;
        public float P99FrameMs;

        public override string ToString()
        {
            return $"кадров {Frames} за {ElapsedSeconds:F1} с | avg {AvgFps:F1} FPS (min {MinFps:F1}, max {MaxFps:F1}) | " +
                   $"кадр avg {AvgFrameMs:F2} мс, p95 {P95FrameMs:F2} мс, p99 {P99FrameMs:F2} мс, max {MaxFrameMs:F2} мс";
        }
    }

    /// <summary>
    /// Измеритель FPS и времени кадра: среднее, min/max, p95/p99 по времени кадра,
    /// опциональная запись каждого кадра в CSV. Работает на Time.unscaledDeltaTime.
    /// </summary>
    public class FpsMeter : MonoBehaviour
    {
        private readonly List<float> _frameMs = new List<float>(8192);
        private bool _measuring;
        private float _lastFrameTime;

        public bool IsMeasuring => _measuring;
        public int SampleCount => _frameMs.Count;

        private void Update()
        {
            if (!_measuring) return;

            float now = Time.unscaledTime;
            if (_lastFrameTime > 0f)
            {
                float ms = (now - _lastFrameTime) * 1000f;
                // Отбрасываем паузы редактора/загрузки (> 60 c) — это не производительность сцены.
                if (ms > 0f && ms < 60000f) _frameMs.Add(ms);
            }
            _lastFrameTime = now;
        }

        /// <summary>Начинает (или перезапускает) окно измерения — старые сэмплы очищаются.</summary>
        public void Begin()
        {
            _frameMs.Clear();
            _lastFrameTime = 0f;
            _measuring = true;
        }

        public void StartMeasuring() => Begin();

        public void End()
        {
            _measuring = false;
        }

        /// <summary>Считает статистику по накопленным кадрам, не останавливая измерение.</summary>
        public FpsStats GetStats()
        {
            var stats = new FpsStats();
            int n = _frameMs.Count;
            stats.Frames = n;
            if (n == 0) return stats;

            double sum = 0.0;
            float min = float.MaxValue;
            float max = 0f;

            for (int i = 0; i < n; i++)
            {
                float ms = _frameMs[i];
                sum += ms;
                if (ms < min) min = ms;
                if (ms > max) max = ms;
            }

            float avgMs = (float)(sum / n);
            stats.ElapsedSeconds = (float)(sum / 1000.0);
            stats.AvgFrameMs = avgMs;
            stats.MinFrameMs = min;
            stats.MaxFrameMs = max;
            stats.AvgFps = avgMs > 0f ? 1000f / avgMs : 0f;
            stats.MinFps = max > 0f ? 1000f / max : 0f;   // худший кадр = минимальный FPS
            stats.MaxFps = min > 0f ? 1000f / min : 0f;   // лучший кадр = максимальный FPS

            var sorted = new List<float>(_frameMs);
            sorted.Sort();
            stats.P95FrameMs = Percentile(sorted, 0.95f);
            stats.P99FrameMs = Percentile(sorted, 0.99f);
            return stats;
        }

        /// <summary>Останавливает измерение и возвращает статистику.</summary>
        public FpsStats EndAndGetStats()
        {
            _measuring = false;
            return GetStats();
        }

        public FpsStats StopAndGetStats() => EndAndGetStats();

        private static float Percentile(List<float> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            // Ближайший ранг (nearest-rank): ceil(p * N) - 1.
            int index = Mathf.Clamp(Mathf.CeilToInt(p * sorted.Count) - 1, 0, sorted.Count - 1);
            return sorted[index];
        }

        /// <summary>Пишет сырые сэмплы кадров в CSV: tag,frame_index,frame_ms,fps.</summary>
        public void WriteFramesCsv(string path, string tag = "")
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            sb.AppendLine("tag,frame_index,frame_ms,fps");
            var inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < _frameMs.Count; i++)
            {
                float ms = _frameMs[i];
                sb.Append(Escape(tag)).Append(',')
                  .Append(i).Append(',')
                  .Append(ms.ToString("F4", inv)).Append(',')
                  .Append((ms > 0f ? 1000f / ms : 0f).ToString("F2", inv))
                  .AppendLine();
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
    }
}
