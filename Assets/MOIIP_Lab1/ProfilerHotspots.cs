using System.Collections.Generic;
using UnityEngine;

namespace Moiip.Lab1
{
    // ВНИМАНИЕ: это намеренно «плохие» компоненты-горячие точки для стенда Profiler.
    // Каждый класс лежит в partial-файле, а его MonoBehaviour-часть объявлена в
    // одноимённом файле (FindHotspot.cs и т.д.) — так Unity корректно сериализует
    // компоненты в сцене (MonoScript ищет класс по имени файла).

    /// <summary>
    /// Горячая точка №1 — FindObjectOfType / GetComponent в Update.
    /// Полный обход сцены и поиск компонента выполняются каждый кадр.
    /// </summary>
    public partial class FindHotspot
    {
        [Tooltip("Сколько раз в кадре выполнять поиск (усиление эффекта в стенде).")]
        public int searchesPerFrame = 1;

        [Tooltip("Объект, у которого каждый кадр заново запрашивается Rigidbody.")]
        public GameObject target;

        private int _foundCounter;

        private void Update()
        {
            for (int i = 0; i < searchesPerFrame; i++)
            {
                // ПЛОХО: FindObjectOfType обходит всю сцену каждый кадр.
                FindHotspot found = FindObjectOfType<FindHotspot>();

                // ПЛОХО: GetComponent каждый кадр, хотя компонент уже есть на этом объекте.
                Rigidbody selfBody = GetComponent<Rigidbody>();

                if (target != null)
                {
                    // ПЛОХО: GetComponent по чужому объекту каждый кадр.
                    Rigidbody targetBody = target.GetComponent<Rigidbody>();
                    if (targetBody != null) _foundCounter++;
                }

                if (found != null && selfBody != null) _foundCounter++;
            }
        }

        public int FoundCounter => _foundCounter;
    }

    /// <summary>
    /// Горячая точка №2 — аллокации в Update: конкатенация строк, упаковка int/enum
    /// в object, вызов ToString у Vector3.
    /// </summary>
    public partial class AllocationHotspot
    {
        private enum Phase { Idle, Warmup, Active }

        [Tooltip("Сколько строк собирается за один кадр.")]
        public int iterationsPerFrame = 200;

        [TextArea] public string lastMessage;

        private int _counter;

        private void Update()
        {
            for (int i = 0; i < iterationsPerFrame; i++)
            {
                _counter++;

                // ПЛОХО: каждая конкатенация порождает новую строку в куче.
                string message =
                    "Frame " + Time.frameCount +
                    " iter " + _counter +
                    " pos " + transform.position.ToString() +
                    " phase " + Phase.Active;

                // ПЛОХО: упаковка значимых типов (int, enum) в object — аллокация в куче.
                object boxedInt = _counter;
                object boxedEnum = Phase.Active;

                // ПЛОХО: ещё одна конкатенация + вызов ToString у boxed-объектов.
                lastMessage = message + " | " + boxedInt + " | " + boxedEnum;
            }
        }
    }

    /// <summary>
    /// Горячая точка №3 — физика каждый кадр без LayerMask и без NonAlloc-буферов:
    /// OverlapSphere возвращает новый массив, Raycast идёт по всем слоям.
    /// </summary>
    public partial class PhysicsHotspot
    {
        public float radius = 3f;
        public float range = 25f;

        [Tooltip("Сколько overlap-проверок и лучей за кадр.")]
        public int castsPerFrame = 8;

        private int _hitsSeen;

        private void Update()
        {
            for (int i = 0; i < castsPerFrame; i++)
            {
                // ПЛОХО: OverlapSphere каждый кадр выделяет новый массив Collider[].
                Collider[] hits = Physics.OverlapSphere(transform.position, radius);
                if (hits.Length == 0) continue;

                Collider c = hits[i % hits.Length];
                if (c == null) continue;

                Vector3 origin = transform.position + Vector3.up * 0.5f;
                Vector3 dir = c.transform.position - origin;
                if (dir.sqrMagnitude < 0.0001f) continue;

                // ПЛОХО: луч без LayerMask (проверяет все слои) и каждый кадр.
                if (Physics.Raycast(origin, dir.normalized, out RaycastHit hit, range))
                {
                    if (hit.collider != null) _hitsSeen++;
                }
            }
        }

        public int HitsSeen => _hitsSeen;
    }

    /// <summary>
    /// Горячая точка №4 — Instantiate и Destroy каждый кадр (без пула).
    /// </summary>
    public partial class InstantiateHotspot
    {
        [Tooltip("Шаблон, который клонируется каждый кадр (назначается сборщиком стенда).")]
        public GameObject prefab;

        public float lifetime = 2f;
        public int spawnPerFrame = 4;

        private int _spawnedTotal;

        private void Update()
        {
            if (prefab == null) return;

            for (int i = 0; i < spawnPerFrame; i++)
            {
                Vector3 pos = transform.position + Random.insideUnitSphere * 2f;
                pos.y = Mathf.Abs(pos.y) + 0.5f;

                // ПЛОХО: Instantiate каждый кадр — аллокация и создание объекта сцены.
                GameObject go = Instantiate(prefab, pos, Random.rotation);
                go.SetActive(true); // шаблон в сцене хранится выключенным

                // ПЛОХО: Destroy с задержкой — объект уничтожается позже, мусор копится.
                Destroy(go, lifetime);

                _spawnedTotal++;
            }
        }

        public int SpawnedTotal => _spawnedTotal;
    }
}
