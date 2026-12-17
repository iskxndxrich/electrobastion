using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>
    /// Статическая шина событий (паттерны Observer / Event-driven).
    /// Подписка типизирована: Subscribe&lt;ScoreChangedEvent&gt;(handler).
    /// Рассылка идёт по копии списка подписчиков (GetInvocationList), поэтому
    /// подписчик может отписаться прямо во время обработки события.
    /// Исключение в одном обработчике перехватывается и логируется — остальные
    /// подписчики всё равно получают событие.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>();
        private static readonly object Gate = new object();

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            lock (Gate)
            {
                Handlers.TryGetValue(typeof(T), out Delegate existing);
                Handlers[typeof(T)] = Delegate.Combine(existing, handler);
            }
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;

            lock (Gate)
            {
                if (!Handlers.TryGetValue(typeof(T), out Delegate existing)) return;

                Delegate remaining = Delegate.Remove(existing, handler);
                if (remaining == null) Handlers.Remove(typeof(T));
                else Handlers[typeof(T)] = remaining;
            }
        }

        public static void Publish<T>(T evt)
        {
            Action<T> snapshot;
            lock (Gate)
            {
                if (!Handlers.TryGetValue(typeof(T), out Delegate existing)) return;
                snapshot = existing as Action<T>;
            }

            if (snapshot == null) return;

            // Копия списка вызовов: безопасна при изменении подписок во время рассылки.
            Delegate[] invocationList = snapshot.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action<T>)invocationList[i]).Invoke(evt);
                }
                catch (Exception ex)
                {
                    // Сбойный подписчик не должен ломать цепочку остальных.
                    Debug.LogException(ex);
                }
            }
        }

        /// <summary>Число подписчиков события данного типа (для отладки и демонстрации утечек).</summary>
        public static int SubscriberCount<T>()
        {
            lock (Gate)
            {
                if (Handlers.TryGetValue(typeof(T), out Delegate existing) && existing != null)
                {
                    return existing.GetInvocationList().Length;
                }
                return 0;
            }
        }

        public static void Clear<T>()
        {
            lock (Gate) { Handlers.Remove(typeof(T)); }
        }

        public static void ClearAll()
        {
            lock (Gate) { Handlers.Clear(); }
        }
    }
}
