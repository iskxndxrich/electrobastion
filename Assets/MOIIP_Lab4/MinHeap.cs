using System;

namespace Moiip.Lab4
{
    /// <summary>
    /// Бинарная min-куча на двух параллельных массивах: элемент (узел сетки) и
    /// 64-битный ключ-приоритет. Операции Push/Pop — O(log n), без аллокаций
    /// после прогрева; массив растёт вдвое при переполнении.
    /// Ключ 64 бит позволяет A* кодировать вторичный порядок (f, затем больший g).
    /// </summary>
    public sealed class MinHeap
    {
        private int[] _items;
        private long[] _keys;
        private int _count;

        public MinHeap(int capacity = 256)
        {
            if (capacity < 4) capacity = 4;
            _items = new int[capacity];
            _keys = new long[capacity];
        }

        public int Count => _count;
        public bool IsEmpty => _count == 0;
        public int Capacity => _items.Length;

        public void Clear()
        {
            _count = 0; // содержимое не очищаем — оно перезаписывается при Push
        }

        public void Push(int item, long key)
        {
            if (_count == _items.Length) Grow();
            int index = _count++;
            _items[index] = item;
            _keys[index] = key;
            SiftUp(index);
        }

        public int Pop(out long key)
        {
            if (_count == 0) throw new InvalidOperationException("MinHeap пуст: Pop невозможен.");

            int item = _items[0];
            key = _keys[0];

            _count--;
            if (_count > 0)
            {
                _items[0] = _items[_count];
                _keys[0] = _keys[_count];
                SiftDown(0);
            }
            return item;
        }

        public int Peek(out long key)
        {
            if (_count == 0) throw new InvalidOperationException("MinHeap пуст: Peek невозможен.");
            key = _keys[0];
            return _items[0];
        }

        private void SiftUp(int index)
        {
            int item = _items[index];
            long key = _keys[index];
            while (index > 0)
            {
                int parent = (index - 1) >> 1;
                if (_keys[parent] <= key) break;
                _items[index] = _items[parent];
                _keys[index] = _keys[parent];
                index = parent;
            }
            _items[index] = item;
            _keys[index] = key;
        }

        private void SiftDown(int index)
        {
            int item = _items[index];
            long key = _keys[index];
            int half = _count >> 1;

            while (index < half)
            {
                int left = (index << 1) + 1;
                int right = left + 1;
                int smallest = left;
                if (right < _count && _keys[right] < _keys[left]) smallest = right;
                if (key <= _keys[smallest]) break;

                _items[index] = _items[smallest];
                _keys[index] = _keys[smallest];
                index = smallest;
            }
            _items[index] = item;
            _keys[index] = key;
        }

        private void Grow()
        {
            int newCapacity = _items.Length * 2;
            Array.Resize(ref _items, newCapacity);
            Array.Resize(ref _keys, newCapacity);
        }
    }
}
