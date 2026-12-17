using System.Collections.Generic;
using UnityEngine;

namespace Moiip.Lab5
{
    /// <summary>Объект пула, получающий уведомления о взятии и возврате.</summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    /// <summary>
    /// Пул компонентов для ЛР5 (локальная копия, чтобы лаборатория была
    /// самодостаточной; полная версия — Moiip.Lab2.ObjectPool).
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Stack<T> _inactive;
        private readonly HashSet<T> _active;
        private readonly int _maxSize;

        public ObjectPool(T prefab, Transform parent = null, int prewarm = 0, int maxSize = 1024)
        {
            if (prefab == null) throw new System.ArgumentNullException(nameof(prefab));

            _prefab = prefab;
            _maxSize = Mathf.Max(1, maxSize);

            var rootGo = new GameObject($"[Pool] {prefab.name}");
            if (parent != null) rootGo.transform.SetParent(parent, false);
            _root = rootGo.transform;

            _inactive = new Stack<T>(Mathf.Max(prewarm, 8));
            _active = new HashSet<T>();
            Prewarm(prewarm);
        }

        public int Created { get; private set; }
        public int CountInactive => _inactive.Count;
        public int CountActive => _active.Count;
        public int CountAll => _inactive.Count + _active.Count;

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = Object.Instantiate(_prefab, _root);
                item.name = $"{_prefab.name}_{Created:000}";
                Created++;
                item.gameObject.SetActive(false);
                _inactive.Push(item);
            }
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = _inactive.Count > 0 ? _inactive.Pop() : CreateInstance();

            Transform tr = item.transform;
            tr.SetParent(_root, false);
            tr.SetPositionAndRotation(position, rotation);

            if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
            _active.Add(item);
            (item as IPoolable)?.OnSpawn();
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            if (!_active.Remove(item)) return; // защита от двойного возврата

            (item as IPoolable)?.OnDespawn();

            if (_inactive.Count < _maxSize)
            {
                item.gameObject.SetActive(false);
                item.transform.SetParent(_root, false);
                _inactive.Push(item);
            }
            else
            {
                DestroyObject(item.gameObject);
                Created--;
            }
        }

        private T CreateInstance()
        {
            T instance = Object.Instantiate(_prefab, _root);
            instance.name = $"{_prefab.name}_{Created:000}";
            Created++;
            return instance;
        }

        private static void DestroyObject(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
