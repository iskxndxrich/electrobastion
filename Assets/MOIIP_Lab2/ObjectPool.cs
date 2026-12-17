using System.Collections.Generic;
using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>Объект пула, которому нужно знать о взятии и возврате.</summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    /// <summary>
    /// Обобщённый пул компонентов (паттерн Object Pool).
    /// Возможности: прогрев (Prewarm), повторное использование, расширение при
    /// нехватке свободных экземпляров, ограничение maxSize, защита от двойного
    /// возврата, освобождение всех объектов (ReleaseAll).
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Queue<T> _inactive;
        private readonly HashSet<T> _active;
        private readonly int _maxSize;

        /// <param name="prefab">Шаблон (компонент на неактивном объекте сцены или префабе).</param>
        /// <param name="parent">Родитель для создаваемых экземпляров (необязательно).</param>
        /// <param name="prewarm">Сколько экземпляров создать заранее.</param>
        /// <param name="maxSize">Максимум свободных экземпляров, которые хранит пул.</param>
        public ObjectPool(T prefab, Transform parent = null, int prewarm = 0, int maxSize = 256)
        {
            if (prefab == null) throw new System.ArgumentNullException(nameof(prefab));

            _prefab = prefab;
            _maxSize = Mathf.Max(1, maxSize);

            var rootGo = new GameObject($"[Pool] {prefab.name}");
            if (parent != null) rootGo.transform.SetParent(parent, false);
            _root = rootGo.transform;

            _inactive = new Queue<T>(Mathf.Max(prewarm, 8));
            _active = new HashSet<T>();

            Prewarm(prewarm);
        }

        /// <summary>Сколько экземпляров реально создано (Instantiate) за всё время.</summary>
        public int Created { get; private set; }
        /// <summary>Сколько экземпляров уничтожено из-за переполнения пула.</summary>
        public int Destroyed { get; private set; }

        public int CountInactive => _inactive.Count;
        public int CountActive => _active.Count;
        public int CountAll => _inactive.Count + _active.Count;
        public int MaxSize => _maxSize;

        /// <summary>Создаёт count экземпляров заранее, чтобы не платить за Instantiate в игровом кадре.</summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = CreateInstance();
                PrepareForPool(item);
                _inactive.Enqueue(item);
            }
        }

        /// <summary>Берёт объект из пула; если свободных нет — пул расширяется (создаёт новый экземпляр).</summary>
        public T Get()
        {
            return Get(_prefab.transform.position, _prefab.transform.rotation);
        }

        /// <summary>Берёт объект из пула и размещает его в заданной точке.</summary>
        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = _inactive.Count > 0 ? _inactive.Dequeue() : CreateInstance();

            _active.Add(item);
            Transform tr = item.transform;
            tr.SetParent(_root, false);
            tr.SetPositionAndRotation(position, rotation);

            if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
            (item as IPoolable)?.OnSpawn();
            return item;
        }

        /// <summary>Возвращает объект в пул. Повторный возврат игнорируется.</summary>
        public void Release(T item)
        {
            if (item == null) return;
            if (!_active.Remove(item)) return; // не наш объект или уже возвращён

            (item as IPoolable)?.OnDespawn();
            PrepareForPool(item);

            if (_inactive.Count < _maxSize)
            {
                _inactive.Enqueue(item);
            }
            else
            {
                // Свободных мест в пуле нет — лишний экземпляр реально уничтожаем.
                DestroyObject(item.gameObject);
                Destroyed++;
                Created--;
            }
        }

        /// <summary>Возвращает в пул все активные объекты (например, при перезапуске уровня).</summary>
        public void ReleaseAll()
        {
            if (_active.Count == 0) return;

            var copy = new List<T>(_active); // копия, т.к. Release меняет _active
            for (int i = 0; i < copy.Count; i++) Release(copy[i]);
        }

        private T CreateInstance()
        {
            T instance = Object.Instantiate(_prefab, _root);
            instance.name = $"{_prefab.name}_{Created:000}";
            Created++;
            return instance;
        }

        private void PrepareForPool(T item)
        {
            item.transform.SetParent(_root, false);
            if (item.gameObject.activeSelf) item.gameObject.SetActive(false);
        }

        private static void DestroyObject(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
