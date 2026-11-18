using System;
using System.Collections.Generic;
using UnityEngine;

namespace DieDiceDie
{
    /// <summary>Scene-owned prefab pools. Rent returns inactive objects for configuration.</summary>
    public sealed class PoolManager
    {
        readonly Transform storage;
        readonly Dictionary<GameObject, Stack<GameObject>> pools = new();
        readonly Dictionary<GameObject, Stack<GameObject>> owners = new();
        readonly HashSet<GameObject> rented = new();

        public PoolManager(Transform storage)
        {
            if (storage == null || storage.gameObject.activeInHierarchy)
                throw new ArgumentException("Pool storage must be inactive.", nameof(storage));
            this.storage = storage;
        }

        public void Prewarm(GameObject source, int count)
        {
            Stack<GameObject> pool = GetPool(source);
            while (pool.Count < count)
                pool.Push(Create(source, pool));
        }

        public GameObject Rent(GameObject source, Transform parent)
        {
            Stack<GameObject> pool = GetPool(source);
            GameObject instance = null;
            while (pool.Count > 0 && instance == null)
                instance = pool.Pop();
            if (instance == null)
                instance = Create(source, pool);

            rented.Add(instance);
            instance.transform.SetParent(parent, false);
            instance.transform.localScale = source.transform.localScale;
            return instance;
        }

        public bool Return(GameObject instance)
        {
            if (instance == null || !rented.Remove(instance))
                return false;

            instance.SetActive(false);
            instance.transform.SetParent(storage, false);
            owners[instance].Push(instance);
            return true;
        }

        public bool Owns(GameObject instance) => instance != null && owners.ContainsKey(instance);

        Stack<GameObject> GetPool(GameObject source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (!pools.TryGetValue(source, out Stack<GameObject> pool))
            {
                pool = new Stack<GameObject>();
                pools.Add(source, pool);
            }
            return pool;
        }

        GameObject Create(GameObject source, Stack<GameObject> pool)
        {
            GameObject instance = UnityEngine.Object.Instantiate(source, storage);
            instance.SetActive(false);
            owners.Add(instance, pool);
            return instance;
        }
    }
}
