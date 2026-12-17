using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>Событие изменения счёта (типизированное событие для EventBus).</summary>
    public struct ScoreChangedEvent
    {
        public int Score;
        public int Delta;
        public int SourceId;
        public Vector3 Position;
    }

    /// <summary>Событие смены состояния паузы — второй пример типа события.</summary>
    public struct PauseChangedEvent
    {
        public bool IsPaused;
    }
}
