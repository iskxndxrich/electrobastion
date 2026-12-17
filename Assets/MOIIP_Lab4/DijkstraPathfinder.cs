using System;

namespace Moiip.Lab4
{
    /// <summary>
    /// Алгоритм Дейкстры на сетке: без эвристики, волной по стоимости g.
    /// Поддерживает 4 соседей (цена шага 1000) и 8 соседей (диагональ 1414,
    /// без срезания углов) — режим задаётся в GridMap.
    ///
    /// Оптимизации:
    ///  • бинарная куча на массивах (MinHeap) + ленивые дубликаты вместо decrease-key;
    ///  • массивы dist/parent/closed переиспользуются между вызовами, а сброс
    ///    делается через «штампы» (generation stamp) — O(1) на вызов вместо O(N);
    ///  • никаких аллокаций в FindPath, пока includePath = false.
    /// </summary>
    public sealed class DijkstraPathfinder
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

        public DijkstraPathfinder(GridMap map)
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

        public PathResult FindPath(int start, int goal, bool recordExplored = false, bool includePath = false)
        {
            int width = _map.Width;
            int height = _map.Height;
            bool[] walkable = _map.WalkableRaw;
            bool diagonal = _map.AllowDiagonal;
            int dirCount = diagonal ? 8 : 4;

            int stamp = NextStamp();

            _heap.Clear();
            _dist[start] = 0;
            _parent[start] = -1;
            _seenStamp[start] = stamp;
            _heap.Push(start, 0);

            int pushed = 1;
            int visited = 0;
            int exploredCount = 0;
            bool found = false;

            while (_heap.Count > 0)
            {
                int node = _heap.Pop(out _);

                // Устаревшая запись (узел уже обработан) — пропускаем.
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
                        // Диагональ запрещена, если хотя бы одна ортогональная клетка — стена.
                        if (!walkable[y * width + nx] || !walkable[ny * width + x]) continue;
                        stepCost = GridMap.CostDiagonal;
                    }

                    int newG = g + stepCost;
                    if (_seenStamp[next] == stamp && newG >= _dist[next]) continue;

                    _seenStamp[next] = stamp;
                    _dist[next] = newG;
                    _parent[next] = node;
                    _heap.Push(next, newG);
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
                    if (length > _pathBuffer.Length) break; // защита от повреждённого parent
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

        private int NextStamp()
        {
            _stamp++;
            if (_stamp == int.MaxValue)
            {
                // Переполнение счётчика (через миллиарды вызовов) — сбрасываем штампы.
                Array.Clear(_seenStamp, 0, _seenStamp.Length);
                Array.Clear(_closedStamp, 0, _closedStamp.Length);
                _stamp = 1;
            }
            return _stamp;
        }
    }
}
