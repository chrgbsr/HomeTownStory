using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.Core
{
    public interface IPoolable
    {
        void OnSpawnedFromPool();
        void OnReturnedToPool();
    }

    /// <summary>
    /// Null-safe generic component pool with explicit reset callbacks
    /// to keep GC allocations near zero on 4 GB Android devices.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Queue<T> _available = new Queue<T>();

        public ObjectPool(T prefab, int initialCount, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            if (_prefab == null) return;

            for (int i = 0; i < initialCount; i++)
            {
                var inst = Object.Instantiate(_prefab, _parent);
                inst.gameObject.SetActive(false);
                _available.Enqueue(inst);
            }
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = null;
            while (_available.Count > 0 && item == null)
                item = _available.Dequeue();

            if (item == null && _prefab != null)
                item = Object.Instantiate(_prefab, _parent);

            if (item == null) return null;

            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            if (item is IPoolable poolable) poolable.OnSpawnedFromPool();
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            if (item is IPoolable poolable) poolable.OnReturnedToPool();
            item.gameObject.SetActive(false);
            if (_parent != null) item.transform.SetParent(_parent, false);
            _available.Enqueue(item);
        }
    }
}
