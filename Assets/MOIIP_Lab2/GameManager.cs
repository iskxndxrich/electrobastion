using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>
    /// Пример конкретного синглтона: хранит счёт и публикует события через EventBus.
    /// Persistent = false: в демо-сцене переживание смены сцен не нужно.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Awake раньше Lab2DemoBootstrap: синглтон уже готов к первому обращению
    public sealed class GameManager : Singleton<GameManager>
    {
        protected override bool Persistent => false;

        // Сброс статики Singleton<GameManager> при входе в Play Mode с отключённым Domain Reload.
        // RuntimeInitializeOnLoadMethod не может жить в generic-классе Singleton<T>, поэтому он здесь.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingletonStaticState()
        {
            ResetStaticState();
        }

        public int Score { get; private set; }
        public int ShotsFired { get; private set; }
        public int EventsPublished { get; private set; }

        protected override void Awake()
        {
            base.Awake(); // обязательно: инициализация Singleton<T>
            Score = 0;
            ShotsFired = 0;
            EventsPublished = 0;
        }

        public void RegisterShot()
        {
            ShotsFired++;
        }

        /// <summary>Начисляет очки и уведомляет подписчиков события ScoreChangedEvent.</summary>
        public void AddScore(int points, int sourceId, Vector3 position)
        {
            Score += points;
            EventsPublished++;
            EventBus.Publish(new ScoreChangedEvent
            {
                Score = Score,
                Delta = points,
                SourceId = sourceId,
                Position = position
            });
        }
    }
}
