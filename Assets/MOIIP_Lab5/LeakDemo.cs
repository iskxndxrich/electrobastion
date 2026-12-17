using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace Moiip.Lab5
{
    /// <summary>
    /// Шина событий для демонстрации утечки подписок: статическое событие OnPulse
    /// держит делегаты подписчиков до тех пор, пока они не отпишутся.
    /// </summary>
    public static class Lab5EventBus
    {
        public static event Action<int> OnPulse;

        public static int SubscriberCount
        {
            get
            {
                Delegate d = OnPulse;
                return d != null ? d.GetInvocationList().Length : 0;
            }
        }

        public static void Subscribe(Action<int> handler)
        {
            if (handler != null) OnPulse += handler;
        }

        public static void Unsubscribe(Action<int> handler)
        {
            if (handler != null) OnPulse -= handler;
        }

        /// <summary>Публикует сигнал; возвращает число реально вызванных обработчиков.</summary>
        public static int Publish(int value)
        {
            Delegate d = OnPulse;
            if (d == null) return 0;
            Delegate[] list = d.GetInvocationList();
            for (int i = 0; i < list.Length; i++) ((Action<int>)list[i]).Invoke(value);
            return list.Length;
        }

        /// <summary>Полный сброс подписок (аварийное «лечение» статического события).</summary>
        public static void Clear()
        {
            OnPulse = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnPulse = null;
        }
    }

    /// <summary>
    /// «Утечка»: подписчик подписывается на событие в конструкторе и НЕ отписывается.
    /// Не реализует IDisposable. Пока живёт событие, сборщик мусора не может
    /// освободить объект, даже если все внешние ссылки на него потеряны.
    /// </summary>
    public sealed class LeakySubscriber
    {
        private readonly byte[] _payload = new byte[256]; // полезная нагрузка подписчика
        public int PulsesHandled { get; private set; }

        public LeakySubscriber()
        {
            Lab5EventBus.Subscribe(HandlePulse);
        }

        private void HandlePulse(int value)
        {
            PulsesHandled++;
            _payload[0] = (byte)(value & 0xFF);
        }
    }

    /// <summary>
    /// Исправление: подписчик реализует IDisposable и отписывается в Dispose.
    /// После Dispose событие больше не держит ссылку — объект можно собрать GC.
    /// </summary>
    public sealed class FixedSubscriber : IDisposable
    {
        private readonly byte[] _payload = new byte[256];
        private bool _disposed;

        public int PulsesHandled { get; private set; }
        public bool IsDisposed => _disposed;

        public FixedSubscriber()
        {
            Lab5EventBus.Subscribe(HandlePulse);
        }

        private void HandlePulse(int value)
        {
            if (_disposed) return;
            PulsesHandled++;
            _payload[0] = (byte)(value & 0xFF);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Lab5EventBus.Unsubscribe(HandlePulse);
            _payload[0] = 0;
        }
    }

    /// <summary>
    /// Демонстрация утечки памяти из-за забытой отписки и её исправления.
    /// Сценарий: (1) создаём LeakySubscriber и теряем ссылки — память растёт,
    /// подписчиков всё больше; (2) создаём FixedSubscriber, держим список,
    /// затем вызываем Dispose у всех — счётчик подписчиков падает до нуля,
    /// память после GC возвращается к базовой. Пишет CSV и лог в OnGUI.
    /// </summary>
    public class LeakDemo : MonoBehaviour
    {
        [Tooltip("Сколько подписчиков создавать за один раунд.")]
        [SerializeField] private int subscribersPerRound = 5000;

        [Tooltip("Число раундов.")]
        [SerializeField] private int rounds = 5;

        [SerializeField] private bool runOnStart = false;

        private readonly List<FixedSubscriber> _fixedSubscribers = new List<FixedSubscriber>();
        private readonly List<string> _logLines = new List<string>();
        private bool _running;
        private string _csvPath;
        private long _baselineBytes;

        public bool IsRunning => _running;

        private const string CsvHeader = "phase,round,subscribers,managed_bytes,delta_from_baseline_bytes,note";

        private void Start()
        {
            _csvPath = Path.Combine(Application.persistentDataPath, "MOIIP_Lab5", "lab5-leak-demo.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(_csvPath));
            if (!File.Exists(_csvPath)) File.WriteAllText(_csvPath, CsvHeader + "\n", new UTF8Encoding(false));
            if (runOnStart) Run();
        }

        public void Run()
        {
            if (_running || !isActiveAndEnabled) return;
            StartCoroutine(RunScenario());
        }

        private IEnumerator RunScenario()
        {
            _running = true;
            _logLines.Clear();

            // Чистое состояние: сбрасываем возможные старые подписки.
            Lab5EventBus.Clear();
            _fixedSubscribers.Clear();
            yield return null;

            _baselineBytes = GC.GetTotalMemory(true);
            Row("baseline", 0, 0, "стартовое состояние после полной сборки мусора");
            Debug.Log($"[ЛР5 Leak] baseline: {_baselineBytes / 1024.0:F1} КБ, подписчиков {Lab5EventBus.SubscriberCount}");

            // ---------------- ФАЗА 1. УТЕЧКА: подписка без отписки ----------------
            for (int r = 1; r <= rounds; r++)
            {
                CreateLeakySubscribers(subscribersPerRound); // ссылки на созданных теряются
                if (r == 1) Lab5EventBus.Publish(1);
                yield return null;

                long mem = GC.GetTotalMemory(true);
                int count = Lab5EventBus.SubscriberCount;
                string note = $"LeakySubscriber: ссылки потеряны, отписки нет — событие держит {count} объектов";
                Row("leak", r, count, note);
                Debug.Log($"[ЛР5 Leak] раунд {r}: {mem / 1024.0:F1} КБ (+{(mem - _baselineBytes) / 1024.0:F1} КБ), подписчиков {count}");
            }

            // ---------------- ФАЗА 2. ИСПРАВЛЕНИЕ: подписчик с Dispose ----------------
            for (int r = 1; r <= rounds; r++)
            {
                for (int i = 0; i < subscribersPerRound; i++) _fixedSubscribers.Add(new FixedSubscriber());
                yield return null;

                long mem = GC.GetTotalMemory(true);
                int count = Lab5EventBus.SubscriberCount;
                Row("fixed-subscribed", r, count, "FixedSubscriber: подписан, ссылки удерживаются списком _fixedSubscribers");
                Debug.Log($"[ЛР5 Leak] fixed раунд {r}: {mem / 1024.0:F1} КБ, подписчиков {count}");
            }

            int invoked = Lab5EventBus.Publish(7);
            Debug.Log($"[ЛР5 Leak] Publish(7) вызвал {invoked} обработчиков (leaky + fixed).");

            // Dispose всех fixed-подписчиков: отписка от события.
            for (int i = 0; i < _fixedSubscribers.Count; i++) _fixedSubscribers[i].Dispose();
            int afterDisposeHandlers = Lab5EventBus.SubscriberCount;
            _fixedSubscribers.Clear();
            yield return null;

            long memAfterDispose = GC.GetTotalMemory(true);
            int leakyRemaining = Lab5EventBus.SubscriberCount;
            Row("fixed-disposed (leaky ещё висят)", 0, leakyRemaining,
                $"Dispose всех FixedSubscriber: обработчиков осталось {afterDisposeHandlers} (только leaky)");
            Debug.Log($"[ЛР5 Leak] после Dispose fixed: {memAfterDispose / 1024.0:F1} КБ, подписчиков {leakyRemaining}");

            // ---------------- ФАЗА 3. Сброс оставшихся (leaky) подписок ----------------
            Lab5EventBus.Clear();
            yield return null;
            long memAfterClear = GC.GetTotalMemory(true);
            Row("after Clear (leaky сброшены)", 0, Lab5EventBus.SubscriberCount,
                "Lab5EventBus.Clear(): статическое событие очищено, память вернулась к базовой");
            Debug.Log($"[ЛР5 Leak] после Clear: {memAfterClear / 1024.0:F1} КБ (baseline {_baselineBytes / 1024.0:F1} КБ), подписчиков {Lab5EventBus.SubscriberCount}");

            _running = false;
            Debug.Log("[ЛР5 Leak] Сценарий завершён. CSV: " + _csvPath);
        }

        /// <summary>
        /// Создаёт подписчиков во вложенном методе: после возврата из него внешних
        /// ссылок на объекты нет, их удерживает только делегат события.
        /// NoInlining — чтобы JIT не продлил время жизни локальных ссылок.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CreateLeakySubscribers(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var subscriber = new LeakySubscriber();
                // ссылка не сохраняется — «забыли» и не отписались
            }
        }

        private void Row(string phase, int round, int subscribers, string note)
        {
            long bytes = GC.GetTotalMemory(false);
            long delta = bytes - _baselineBytes;
            _logLines.Add($"{phase} | раунд {round} | подписчиков {subscribers} | {bytes / 1024.0:F1} КБ (Δ {delta / 1024.0:+0.0;-0.0;0.0} КБ)");

            try
            {
                string line = string.Join(",",
                    Escape(phase), round.ToString(), subscribers.ToString(),
                    bytes.ToString(), delta.ToString(), Escape(note));
                File.AppendAllText(_csvPath, line + "\n", new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LeakDemo] Не удалось записать CSV: {ex.Message}", this);
            }
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(670f, 12f, 620f, 300f), GUI.skin.box);
            GUILayout.Label("<b>ЛР5 — утечка подписок и исправление (LeakDemo)</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (_running)
            {
                GUILayout.Label("Идёт сценарий...");
            }
            else if (GUILayout.Button($"Запустить сценарий ({subscribersPerRound} × {rounds} раундов)"))
            {
                Run();
            }

            GUILayout.Label($"Сейчас подписчиков в Lab5EventBus: {Lab5EventBus.SubscriberCount}");
            foreach (string line in _logLines) GUILayout.Label(line);
            GUILayout.EndArea();
        }
    }
}
