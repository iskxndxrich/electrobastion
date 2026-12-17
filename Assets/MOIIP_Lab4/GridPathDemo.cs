using System.Diagnostics;
using UnityEngine;

namespace Moiip.Lab4
{
    /// <summary>
    /// Визуализация сравнения A* и Дейкстры на одной сетке: Gizmos в окне Scene
    /// (стены, посещённые узлы, путь) и панель результатов в Game (OnGUI).
    /// Компонент вешается на любой объект сцены; размер карты до 160×160.
    /// </summary>
    public class GridPathDemo : MonoBehaviour
    {
        [Header("Карта")]
        [Range(8, 160)] public int width = 64;
        [Range(8, 160)] public int height = 64;
        public int seed = 20261217;
        [Range(0.05f, 0.45f)] public float obstacleRatio = 0.28f;
        public bool allowDiagonal = false;

        [Header("Визуализация")]
        public bool drawWalkable = true;
        public bool drawExplored = true;
        public bool drawPaths = true;

        private GridMap _map;
        private PathResult _dijkstra;
        private PathResult _astar;
        private double _dijkstraMs;
        private double _astarMs;
        private int[] _dijkstraPath;
        private int[] _astarPath;
        private int[] _astarExplored;
        private int _astarExploredCount;
        private bool _mismatch;
        private int _runs;

        private void Start()
        {
            Regenerate();
        }

        [ContextMenu("Перегенерировать карту")]
        public void Regenerate()
        {
            width = Mathf.Clamp(width, 8, 160);
            height = Mathf.Clamp(height, 8, 160);

            _map = new GridMap(width, height, seed, obstacleRatio, allowDiagonal, ensureSolvable: true);
            var dijkstra = new DijkstraPathfinder(_map);
            var astar = new AStarPathfinder(_map);

            // Прогрев JIT перед замером.
            dijkstra.FindPath(_map.StartIndex, _map.GoalIndex);
            astar.FindPath(_map.StartIndex, _map.GoalIndex);

            var sw = Stopwatch.StartNew();
            _dijkstra = dijkstra.FindPath(_map.StartIndex, _map.GoalIndex, recordExplored: true, includePath: true);
            sw.Stop();
            _dijkstraMs = sw.Elapsed.TotalMilliseconds;

            sw.Restart();
            _astar = astar.FindPath(_map.StartIndex, _map.GoalIndex, recordExplored: true, includePath: true);
            sw.Stop();
            _astarMs = sw.Elapsed.TotalMilliseconds;

            // Буферы поисковиков переиспользуются, поэтому копируем для отрисовки.
            _dijkstraPath = _dijkstra.Path;
            _astarPath = _astar.Path;
            _astarExploredCount = _astar.ExploredCount;
            _astarExplored = _astarExploredCount > 0 ? new int[_astarExploredCount] : new int[0];
            if (_astarExploredCount > 0) System.Array.Copy(_astar.ExploredNodes, _astarExplored, _astarExploredCount);

            _mismatch = _dijkstra.Found != _astar.Found || _dijkstra.Cost != _astar.Cost || _dijkstra.PathLength != _astar.PathLength;
            _runs++;

            if (_mismatch)
            {
                UnityEngine.Debug.LogError($"[ЛР4] РАСХОЖДЕНИЕ: Dijkstra(cost={_dijkstra.Cost}, len={_dijkstra.PathLength}) vs A*(cost={_astar.Cost}, len={_astar.PathLength})");
            }
            else
            {
                UnityEngine.Debug.Log($"[ЛР4] Карта {width}×{height}, препятствий {_map.ObstacleRatio:P1}, режим {(allowDiagonal ? "8 соседей (октиль)" : "4 соседа (манхэттен)")}: " +
                                      $"Dijkstra {_dijkstraMs:F2} мс / {_dijkstra.VisitedNodes} узлов; A* {_astarMs:F2} мс / {_astar.VisitedNodes} узлов; " +
                                      $"стоимость {_astar.Cost}, длина {_astar.PathLength} клеток — результаты совпали.");
            }
        }

        private void OnDrawGizmos()
        {
            if (_map == null || !Application.isPlaying) return;
            if (width * height > 120 * 120) return; // слишком большая карта — Gizmos будут тормозить

            float halfW = _map.Width * 0.5f;
            float halfH = _map.Height * 0.5f;
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    int idx = y * _map.Width + x;
                    Vector3 pos = new Vector3(x - halfW + 0.5f, 0f, y - halfH + 0.5f);

                    if (!_map.IsWalkable(idx))
                    {
                        Gizmos.color = new Color(0.10f, 0.10f, 0.12f, 1f);
                        Gizmos.DrawCube(pos, new Vector3(0.92f, 0.15f, 0.92f));
                    }
                    else if (drawWalkable)
                    {
                        Gizmos.color = new Color(0.85f, 0.87f, 0.90f, 1f);
                        Gizmos.DrawCube(pos + Vector3.up * -0.05f, new Vector3(0.86f, 0.02f, 0.86f));
                    }
                }
            }

            if (drawExplored && _astarExplored != null)
            {
                Gizmos.color = new Color(0.20f, 0.75f, 0.90f, 1f); // посещённые A* узлы
                for (int i = 0; i < _astarExploredCount; i++)
                {
                    int idx = _astarExplored[i];
                    Vector3 pos = new Vector3(idx % _map.Width - halfW + 0.5f, 0.05f, idx / _map.Width - halfH + 0.5f);
                    Gizmos.DrawCube(pos, new Vector3(0.70f, 0.06f, 0.70f));
                }
            }

            if (drawPaths)
            {
                if (_dijkstraPath != null)
                {
                    Gizmos.color = new Color(0.85f, 0.25f, 0.75f, 1f); // путь Дейкстры (смещён влево)
                    for (int i = 0; i < _dijkstraPath.Length; i++)
                    {
                        int idx = _dijkstraPath[i];
                        Vector3 pos = new Vector3(idx % _map.Width - halfW + 0.35f, 0.22f, idx / _map.Width - halfH + 0.5f);
                        Gizmos.DrawCube(pos, new Vector3(0.30f, 0.12f, 0.40f));
                    }
                }
                if (_astarPath != null)
                {
                    Gizmos.color = new Color(1.0f, 0.85f, 0.10f, 1f); // путь A* (смещён вправо)
                    for (int i = 0; i < _astarPath.Length; i++)
                    {
                        int idx = _astarPath[i];
                        Vector3 pos = new Vector3(idx % _map.Width - halfW + 0.65f, 0.24f, idx / _map.Width - halfH + 0.5f);
                        Gizmos.DrawCube(pos, new Vector3(0.30f, 0.14f, 0.40f));
                    }
                }
            }

            // Старт (зелёный) и цель (красный).
            Gizmos.color = new Color(0.20f, 0.85f, 0.25f, 1f);
            Gizmos.DrawCube(new Vector3(0 - halfW + 0.5f, 0.35f, 0 - halfH + 0.5f), new Vector3(0.8f, 0.3f, 0.8f));
            Gizmos.color = new Color(0.95f, 0.20f, 0.20f, 1f);
            Gizmos.DrawCube(new Vector3(_map.Width - 1 - halfW + 0.5f, 0.35f, _map.Height - 1 - halfH + 0.5f), new Vector3(0.8f, 0.3f, 0.8f));

            Gizmos.matrix = old;
        }

        private void OnGUI()
        {
            if (_map == null) return;

            GUILayout.BeginArea(new Rect(12f, 12f, 560f, 262f), GUI.skin.box);
            GUILayout.Label("<b>ЛР4 — A* vs Дейкстра (одна и та же карта)</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"Карта {_map.Width}×{_map.Height}, seed {_map.Seed}, препятствий {_map.ObstacleRatio:P1} ({_map.ObstacleCount} из {_map.CellCount}), " +
                            $"режим: {(_map.AllowDiagonal ? "8 соседей, октильная эвристика" : "4 соседа, манхэттенская эвристика")}");
            GUILayout.Label($"Дейкстра: {_dijkstraMs:F2} мс | посещено {_dijkstra.VisitedNodes} узлов ({100.0 * _dijkstra.VisitedNodes / _map.WalkableCount:F1}% проходимых) | в куче {_dijkstra.PushedNodes}");
            GUILayout.Label($"A*:          {_astarMs:F2} мс | посещено {_astar.VisitedNodes} узлов ({100.0 * _astar.VisitedNodes / _map.WalkableCount:F1}% проходимых) | в куче {_astar.PushedNodes}");
            GUILayout.Label($"Стоимость пути: Дейкстра {_dijkstra.Cost}, A* {_astar.Cost}; клеток в пути: {_dijkstra.PathLength} / {_astar.PathLength}");
            GUILayout.Label(_mismatch
                ? "<color=#c00000><b>РАСХОЖДЕНИЕ результатов!</b></color>"
                : $"<b>Результаты совпали.</b> A* быстрее в {(_astarMs > 0.0001 ? _dijkstraMs / _astarMs : 0):F1} раз, посещено узлов в {(_astar.VisitedNodes > 0 ? (double)_dijkstra.VisitedNodes / _astar.VisitedNodes : 0):F1} раз меньше.");
            GUILayout.Label("Стены — тёмные, посещённые A* узлы — голубые, путь Дейкстры — пурпурный (слева), путь A* — жёлтый (справа).");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Перегенерировать (тот же seed)")) Regenerate();
            if (GUILayout.Button("Новый seed (+1)")) { seed++; Regenerate(); }
            if (GUILayout.Button(allowDiagonal ? "Режим: 8 соседей → 4" : "Режим: 4 соседа → 8")) { allowDiagonal = !allowDiagonal; Regenerate(); }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
