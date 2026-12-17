using System;
using System.Globalization;
using UnityEngine;

namespace Moiip.Lab5
{
    /// <summary>Метрики одного замера «пул vs Instantiate/Destroy» в сцене Unity.</summary>
    [Serializable]
    public struct PoolMetrics
    {
        public string Scenario;
        public int Operations;
        public double ElapsedMs;
        public long ManagedBeforeBytes;
        public long ManagedAfterBytes;
        public long ManagedPeakBytes;
        public long ManagedDeltaBytes;
        public int Gc0;
        public int Gc1;
        public int Gc2;

        public double MsPerOp => Operations > 0 ? ElapsedMs / Operations : 0.0;
        public double BytesPerOp => Operations > 0 ? (double)ManagedDeltaBytes / Operations : 0.0;

        public static long CurrentManagedMemory => GC.GetTotalMemory(false);

        public const string CsvHeader =
            "timestamp_utc,scenario,operations,elapsed_ms,ms_per_op,managed_before_bytes,managed_after_bytes,managed_peak_bytes,delta_bytes,bytes_per_op,gc0,gc1,gc2";

        public static PoolMetrics Capture(string scenario, int operations, double elapsedMs,
            long before, long after, long peak, int gc0, int gc1, int gc2)
        {
            return new PoolMetrics
            {
                Scenario = scenario,
                Operations = operations,
                ElapsedMs = elapsedMs,
                ManagedBeforeBytes = before,
                ManagedAfterBytes = after,
                ManagedPeakBytes = peak,
                ManagedDeltaBytes = after - before,
                Gc0 = gc0,
                Gc1 = gc1,
                Gc2 = gc2
            };
        }

        public string ToCsvRow()
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Join(",",
                DateTime.UtcNow.ToString("o", inv),
                Escape(Scenario ?? ""),
                Operations.ToString(inv),
                ElapsedMs.ToString("F3", inv),
                MsPerOp.ToString("F5", inv),
                ManagedBeforeBytes.ToString(inv),
                ManagedAfterBytes.ToString(inv),
                ManagedPeakBytes.ToString(inv),
                ManagedDeltaBytes.ToString(inv),
                BytesPerOp.ToString("F2", inv),
                Gc0.ToString(inv),
                Gc1.ToString(inv),
                Gc2.ToString(inv));
        }

        public override string ToString()
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Format(inv,
                "{0}: {1} оп. за {2:F2} мс ({3:F4} мс/оп); managed {4:F1} КБ → {5:F1} КБ, пик {6:F1} КБ, Δ {7:+0.0;-0.0;0.0} КБ; GC {8}/{9}/{10}",
                Scenario, Operations, ElapsedMs, MsPerOp, ManagedBeforeBytes / 1024.0, ManagedAfterBytes / 1024.0,
                ManagedPeakBytes / 1024.0, ManagedDeltaBytes / 1024.0, Gc0, Gc1, Gc2);
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }
    }
}
