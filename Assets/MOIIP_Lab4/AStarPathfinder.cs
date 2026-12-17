using System;

namespace Moiip.Lab4
{
    /// <summary>
    /// Алгоритм A* на сетке с допустимой эвристикой:
    ///  • 4 соседа — манхэттенское расстояние: h = (dx + dy) * 1000;
    ///  • 8 соседей — октильная эвристика: h = max(dx,dy) * 1000 + min(dx,dy) * 414
    ///    (шаг по диагонали 1414 — стоимость не завышается, A* остаётся оптимальным).
    ///
    /// Ключ кучи 64-битный: старшие 32 бита — f = g + h, младшие — обратный g
    /// (при равных f раньше обрабатывается узел, более близкий к цели). Это
    /// сохраняет оптимальность при согласованной эвристике и резко сокращает
    /// число раскрытых узлов на пустых и редко застроенных участках.
    /// Все структуры данных переиспользуются между вызовами (штампы, буферы).
    /// </summary>
    public sealed class AStarPathfinder
    {
        private readonly GridMap _map;
        private readonly int[] _dist;
        private readonly int[] _parent;
        private readonly int[] _seenStamp;
        private readonly int[] _closedStamp;
        private readonly int[] _explored;
        private readonly int[] _pathBuffer;
        private readonly MinHeap _heap;

        private int _stamp;

        public int LastPushed { get; private set; }

        public AStarPathfinder(GridMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            int n = map.CellCount;
            _dist = new int[n];
            _parent = new int[n];
            _seenStamp = new int[n];
            _closedStamp = new int[n];
            _explored = new int[n];
            _pathBuffer = new int[n];
            _heap = new MinHeap(256);
        }

        /// <summary>Эвристика от клетки (x,y) до цели (gx,gy).</summary>
        public static int Heuristic(int x, int y, int gx, int gy, bool diagonal)
        {
            int dx = x > gx ? x - gx : gx - x;
            int dy = y > gy ? y - gy : gy - y;

            if (!diagonal)
            {
                // Манхэттен: минимальное число ортогональных шагов.
                return (dx + dy) * GridMap.CostStraight;
            }

            // Октиль: min(dx,dy) диагоналей + разница прямыми шагами.
            int min = dx < dy ? dx : dy;
            int max = dx < dy ? dy : dx;
            return max * GridMap.CostStraight + min * (GridMap.CostDiagonal - GridMap.CostStraight);
        }

        public PathResult FindPath(int start, int goal, bool recordExplored = false, bool includePath = false)
        {
            int width = _map.Width;
            int height = _map.Height;
            bool[] walkable = _map.WalkableRaw;
            bool diagonal = _map.AllowDiagonal;
            int dirCount = diagonal ? 8 : 4;

            int goalX = goal % width;
            int goalY = goal / width;

            int stamp = NextStamp();

            _heap.Clear();
            _dist[start] = 0;
            _parent[start] = -1;
            _seenStamp[start] = stamp;

            int h0 = Heuristic(start % width, start / width, goalX, goalY, diagonal);
            _heap.Push(start, MakeKey(h0, 0));

            int pushed = 1;
            int visited = 0;
            int exploredCount = 0;
            bool found = false;

            while (_heap.Count > 0)
            {
                int node = _heap.Pop(out _);

                // Устаревшая запись (узел уже окончательно обработан) — пропускаем.
                if (_closedStamp[node] == stamp) continue;
                _closedStamp[node] = stamp;
                visited++;
                if (recordExplored) _explored[exploredCount++] = node;

                if (node == goal)
                {
                    found = true;
                    break;
                }

                int g = _dist[node];
                int x = node % width;
                int y = node / width;

                for (int k = 0; k < dirCount; k++)
                {
                    int nx = x + GridMap.Dx[k];
                    int ny = y + GridMap.Dy[k];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;

                    int next = ny * width + nx;
                    if (!walkable[next]) continue;

                    int stepCost = GridMap.CostStraight;
                    if (k >= 4)
                    {
                        if (!walkable[y * width + nx] || !walkable[ny * width + x]) continue;
                        stepCost = GridMap.CostDiagonal;
                    }

                    int newG = g + stepCost;
                    if (_seenStamp[next] == stamp && newG >= _dist[next]) continue;

                    _seenStamp[next] = stamp;
                    _dist[next] = newG;
                    _parent[next] = node;

                    int h = Heuristic(nx, ny, goalX, goalY, diagonal);
                    _heap.Push(next, MakeKey(newG + h, newG));
                    pushed++;
                }
            }

            var result = new PathResult
            {
                Found = found,
                VisitedNodes = visited,
                PushedNodes = pushed,
                ExploredCount = recordExplored ? exploredCount : 0,
                ExploredNodes = recordExplored ? _explored : null
            };

            if (found)
            {
                result.Cost = _dist[goal];
                int length = 0;
                for (int cur = goal; cur != -1; cur = _parent[cur])
                {
                    _pathBuffer[length++] = cur;
                    if (length > _pathBuffer.Length) break;
                    if (cur == start) break;
                }
                Array.Reverse(_pathBuffer, 0, length);
                result.PathLength = length;

                if (includePath)
                {
                    var path = new int[length];
                    Array.Copy(_pathBuffer, path, length);
                    result.Path = path;
                }
            }

            LastPushed = pushed;
            return result;
        }

        /// <summary>f — в старших 32 битах, «обратный g» — в младших: при равных f выгоднее больший g.</summary>
        private static long MakeKey(int f, int g)
        {
            return ((long)f << 32) | (uint)(int.MaxValue - g);
        }

        private int NextStamp()
        {
            _stamp++;
            if (_stamp == int.MaxValue)
            {
                Array.Clear(_seenStamp, 0, _seenStamp.Length);
                Array.Clear(_closedStamp, 0, _closedStamp.Length);
                _stamp = 1;
            }
            return _stamp;
        }
    }
}
