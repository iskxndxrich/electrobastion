using System;
using System.Collections.Generic;

namespace Moiip.Lab4
{
    /// <summary>
    /// Сетка проходимости для ЛР4. Чистый C# без зависимостей от UnityEngine —
    /// один и тот же файл компилируется и в Unity, и в консольном бенчмарке.
    ///
    /// Индексация: idx = y * Width + x (y растёт вниз, x вправо).
    /// Старт — левый верхний угол (0,0), цель — правый нижний (Width-1, Height-1).
    /// Карта генерируется детерминированно (свой LCG от seed), доля препятствий
    /// obstacleRatio; если карта оказалась нерешаемой, прорубается тонкий
    /// коридор от старта к цели (и только тогда), поэтому карта всегда решаема.
    /// Оба алгоритма работают с одним и тем же экземпляром GridMap.
    /// </summary>
    public sealed class GridMap
    {
        public const int CostStraight = 1000; // стоимость шага по ортогонали (масштаб ×1000)
        public const int CostDiagonal = 1414; // sqrt(2) * 1000, округлено вниз (допустимая эвристика)

        public readonly int Width;
        public readonly int Height;
        public readonly int Seed;
        public readonly bool AllowDiagonal;

        private readonly bool[] _walkable;

        public int StartIndex { get; }
        public int GoalIndex { get; }
        public int CellCount => Width * Height;
        public int WalkableCount { get; private set; }
        public int ObstacleCount => CellCount - WalkableCount;
        public double ObstacleRatio => CellCount > 0 ? (double)ObstacleCount / CellCount : 0.0;

        /// <summary>Прямой доступ к массиву проходимости (только чтение) — для алгоритмов.</summary>
        public bool[] WalkableRaw => _walkable;

        public GridMap(int width, int height, int seed = 20261217, float obstacleRatio = 0.28f,
            bool allowDiagonal = false, bool ensureSolvable = true)
        {
            if (width < 2 || height < 2) throw new ArgumentException("Размер карты должен быть не меньше 2×2.");
            if (obstacleRatio < 0f || obstacleRatio > 0.9f) throw new ArgumentOutOfRangeException(nameof(obstacleRatio));

            Width = width;
            Height = height;
            Seed = seed;
            AllowDiagonal = allowDiagonal;

            int n = width * height;
            _walkable = new bool[n];
            StartIndex = 0;
            GoalIndex = n - 1;

            Generate(obstacleRatio);

            if (ensureSolvable && !IsReachable(StartIndex, GoalIndex))
            {
                CarveGuaranteedPath();
            }

            RecountWalkable();
        }

        public bool IsWalkable(int index) => _walkable[index];

        public bool IsWalkable(int x, int y) => _walkable[y * Width + x];

        public int IndexOf(int x, int y) => y * Width + x;

        public int XOf(int index) => index % Width;

        public int YOf(int index) => index / Width;

        public IEnumerable<int> GetPathNeighbors(int index)
        {
            // Удобно для проверки пути; алгоритмы используют собственные быстрые циклы.
            int x = XOf(index);
            int y = YOf(index);
            for (int k = 0; k < (AllowDiagonal ? 8 : 4); k++)
            {
                int dx = Dx[k];
                int dy = Dy[k];
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                if (!_walkable[ny * Width + nx]) continue;
                if (k >= 4 && (!_walkable[y * Width + nx] || !_walkable[ny * Width + x])) continue; // без срезания углов
                yield return ny * Width + nx;
            }
        }

        internal static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        internal static readonly int[] Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>Детерминированный xorshift32 — одинаков на .NET и Unity Mono.</summary>
        private static uint NextUInt(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        private void Generate(float obstacleRatio)
        {
            uint state = unchecked((uint)Seed * 747796405u + 2891336453u);
            if (state == 0) state = 0x9E3779B9u;

            int threshold = (int)(obstacleRatio * 10000f);
            for (int i = 0; i < _walkable.Length; i++)
            {
                _walkable[i] = true; // все клетки открыты, затем часть помечается препятствиями
            }

            for (int i = 0; i < _walkable.Length; i++)
            {
                if (i == StartIndex || i == GoalIndex) continue; // старт и цель всегда проходимы
                uint r = NextUInt(ref state);
                if ((int)(r % 10000u) < threshold) _walkable[i] = false;
            }
        }

        private void CarveGuaranteedPath()
        {
            // Лестница от (0,0) к (W-1,H-1): на каждом шаге x увеличивается на 1,
            // y плавно подтягивается к диагонали; все промежуточные клетки открываются.
            int x = 0;
            int y = 0;
            _walkable[StartIndex] = true;
            while (x < Width - 1)
            {
                x++;
                _walkable[y * Width + x] = true;

                int targetY = (int)Math.Round((double)x * (Height - 1) / (Width - 1));
                while (y < targetY)
                {
                    y++;
                    _walkable[y * Width + x] = true;
                }
            }
            _walkable[GoalIndex] = true;
        }

        private void RecountWalkable()
        {
            int count = 0;
            for (int i = 0; i < _walkable.Length; i++) if (_walkable[i]) count++;
            WalkableCount = count;
        }

        private bool IsReachable(int start, int goal)
        {
            // BFS по тем же правилам соседства, что и алгоритмы поиска пути.
            var visited = new bool[_walkable.Length];
            var queue = new Queue<int>();
            visited[start] = true;
            queue.Enqueue(start);
            int dirCount = AllowDiagonal ? 8 : 4;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == goal) return true;

                int x = cur % Width;
                int y = cur / Width;
                for (int k = 0; k < dirCount; k++)
                {
                    int nx = x + Dx[k];
                    int ny = y + Dy[k];
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;

                    int next = ny * Width + nx;
                    if (visited[next] || !_walkable[next]) continue;
                    if (k >= 4 && (!_walkable[y * Width + nx] || !_walkable[ny * Width + x])) continue;
                    visited[next] = true;
                    queue.Enqueue(next);
                }
            }
            return false;
        }
    }

    /// <summary>Результат поиска пути. Для бенчмарка не содержит обязательных аллокаций.</summary>
    public struct PathResult
    {
        public bool Found;
        /// <summary>Стоимость пути в тысячных долях шага (ортогональный шаг = 1000).</summary>
        public int Cost;
        /// <summary>Число клеток в пути, включая старт и цель (0, если путь не найден).</summary>
        public int PathLength;
        /// <summary>Число переходов между клетками (PathLength - 1).</summary>
        public int PathSteps => PathLength > 0 ? PathLength - 1 : 0;
        /// <summary>Сколько узлов окончательно обработано (извлечено из кучи без повторов).</summary>
        public int VisitedNodes;
        /// <summary>Сколько записей помещено в кучу (с учётом повторных улучшений).</summary>
        public int PushedNodes;
        /// <summary>Путь от старта к цели (только при includePath = true), иначе null.</summary>
        public int[] Path;
        /// <summary>Посещённые узлы в порядке обработки (только при recordExplored = true); буфер переиспользуется.</summary>
        public int[] ExploredNodes;
        public int ExploredCount;
    }
}
