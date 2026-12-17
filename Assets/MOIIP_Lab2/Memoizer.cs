using System;
using System.Collections.Generic;

namespace Moiip.Lab2
{
    /// <summary>
    /// Кэширование результатов тяжёлых вычислений (memoization).
    /// Первый вызов ключа выполняет фабрику, последующие — отдают значение из словаря.
    /// Считает попадания (Hits) и промахи (Misses), чтобы оценить эффективность кэша.
    /// Не потокобезопасен: предназначен для главного потока Unity.
    /// </summary>
    public sealed class Memoizer<TKey, TValue>
    {
        private readonly Func<TKey, TValue> _factory;
        private readonly Dictionary<TKey, TValue> _cache;
        private readonly object _gate = new object();

        public Memoizer(Func<TKey, TValue> factory, int initialCapacity = 16)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _cache = new Dictionary<TKey, TValue>(Math.Max(4, initialCapacity));
        }

        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public int Count
        {
            get { lock (_gate) { return _cache.Count; } }
        }

        public double HitRate
        {
            get
            {
                int total = Hits + Misses;
                return total == 0 ? 0.0 : (double)Hits / total;
            }
        }

        /// <summary>Возвращает закэшированное значение или вычисляет его ровно один раз для данного ключа.</summary>
        public TValue Get(TKey key)
        {
            lock (_gate)
            {
                if (_cache.TryGetValue(key, out TValue value))
                {
                    Hits++;
                    return value;
                }
            }

            // Тяжёлое вычисление выполняем вне блокировки.
            TValue computed = _factory(key);

            lock (_gate)
            {
                Misses++;
                if (!_cache.ContainsKey(key)) _cache[key] = computed;
            }
            return computed;
        }

        /// <summary>Принудительно пересчитывает значение ключа (инвалидация кэша).</summary>
        public TValue Refresh(TKey key)
        {
            TValue computed = _factory(key);
            lock (_gate)
            {
                _cache[key] = computed;
            }
            return computed;
        }

        public bool Contains(TKey key)
        {
            lock (_gate) { return _cache.ContainsKey(key); }
        }

        public void Clear()
        {
            lock (_gate)
            {
                _cache.Clear();
                Hits = 0;
                Misses = 0;
            }
        }
    }

    public static class MemoizerExtensions
    {
        /// <summary>
        /// Оборачивает функцию в потокобезопасный мемоизатор:
        /// <c>Func&lt;int,long&gt; heavy = MemoizerExtensions.Memoize(Compute);</c>
        /// </summary>
        public static Func<TKey, TValue> Memoize<TKey, TValue>(this Func<TKey, TValue> factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            var cache = new System.Collections.Concurrent.ConcurrentDictionary<TKey, TValue>();
            return key => cache.GetOrAdd(key, factory);
        }
    }
}
