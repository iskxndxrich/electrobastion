using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Moiip.Lab3
{
    /// <summary>
    /// Логгер результатов бенчмарка ЛР3: пишет строки в CSV (для таблиц/графиков)
    /// и в текстовый журнал, дублируя сообщения в консоль Unity.
    /// </summary>
    public class BenchmarkLogger
    {
        private const string CsvHeader =
            "timestamp_utc,profile,scene,width,height,elapsed_s,frames,avg_fps,min_fps,max_fps,avg_frame_ms,p95_frame_ms,p99_frame_ms,min_frame_ms,max_frame_ms,notes";

        private readonly string _directory;
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public string Directory => _directory;
        public string SummaryCsvPath { get; }
        public string LogPath { get; }

        public BenchmarkLogger(string directory = null)
        {
            _directory = string.IsNullOrEmpty(directory)
                ? Path.Combine(Application.persistentDataPath, "MOIIP_Lab3")
                : directory;

            System.IO.Directory.CreateDirectory(_directory);
            SummaryCsvPath = Path.Combine(_directory, "lab3-lighting-benchmark.csv");
            LogPath = Path.Combine(_directory, "lab3-benchmark-log.txt");

            EnsureCsvHeader();
        }

        private void EnsureCsvHeader()
        {
            try
            {
                if (!File.Exists(SummaryCsvPath))
                {
                    File.WriteAllText(SummaryCsvPath, CsvHeader + "\n", Utf8NoBom);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BenchmarkLogger] Не удалось создать CSV «{SummaryCsvPath}»: {ex.Message}");
            }
        }

        public void LogLine(string message)
        {
            Debug.Log("[ЛР3] " + message);
            try
            {
                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n", Utf8NoBom);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BenchmarkLogger] Не удалось записать лог «{LogPath}»: {ex.Message}");
            }
        }

        /// <summary>Добавляет строку с результатами прогона в CSV и журнал.</summary>
        public void WriteRow(string profile, FpsStats stats, string notes)
        {
            var inv = CultureInfo.InvariantCulture;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            string row = string.Join(",",
                Escape(DateTime.UtcNow.ToString("o", inv)),
                Escape(profile),
                Escape(scene),
                Screen.width.ToString(inv),
                Screen.height.ToString(inv),
                stats.ElapsedSeconds.ToString("F2", inv),
                stats.Frames.ToString(inv),
                stats.AvgFps.ToString("F2", inv),
                stats.MinFps.ToString("F2", inv),
                stats.MaxFps.ToString("F1", inv),
                stats.AvgFrameMs.ToString("F3", inv),
                stats.P95FrameMs.ToString("F3", inv),
                stats.P99FrameMs.ToString("F3", inv),
                stats.MinFrameMs.ToString("F3", inv),
                stats.MaxFrameMs.ToString("F3", inv),
                Escape(notes ?? ""));

            try
            {
                File.AppendAllText(SummaryCsvPath, row + "\n", Utf8NoBom);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BenchmarkLogger] Не удалось дописать CSV «{SummaryCsvPath}»: {ex.Message}");
            }

            LogLine($"Профиль {profile}: {stats}; {notes}");
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.IndexOf(',') < 0 && value.IndexOf('"') < 0 && value.IndexOf('\n') < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
