using System;
using System.Collections.Generic;
using UnityEngine;

namespace Multitask.Pooling
{
    [DisallowMultipleComponent]
    public sealed class PoolService : MonoBehaviour
    {
        private readonly Dictionary<GameObject, Stack<GameObject>> available = new();
        private readonly Dictionary<GameObject, GameObject> origins = new();
        private readonly HashSet<GameObject> rented = new();
        private Transform poolRoot;

        private void Awake()
        {
            EnsurePoolRoot();
        }

        public GameObject Rent(GameObject prefab, Transform parent = null)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            EnsurePoolRoot();
            if (!available.TryGetValue(prefab, out Stack<GameObject> stack))
            {
                stack = new Stack<GameObject>();
                available[prefab] = stack;
            }

            GameObject instance = null;
            while (stack.Count > 0 && instance == null)
            {
                instance = stack.Pop();
            }
            if (instance == null)
            {
                instance = Instantiate(prefab);
                instance.name = $"{prefab.name} (Pooled)";
                origins[instance] = prefab;
            }

            instance.transform.SetParent(parent, false);
            instance.SetActive(true);
            rented.Add(instance);
            return instance;
        }

        public bool Return(GameObject instance)
        {
            if (instance == null || !rented.Remove(instance) || !origins.TryGetValue(instance, out GameObject prefab))
            {
                return false;
            }

            EnsurePoolRoot();
            instance.SetActive(false);
            instance.transform.SetParent(poolRoot, false);
            if (!available.TryGetValue(prefab, out Stack<GameObject> stack))
            {
                stack = new Stack<GameObject>();
                available[prefab] = stack;
            }
            stack.Push(instance);
            return true;
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (count <= 0)
            {
                return;
            }

            var instances = new List<GameObject>(count);
            for (int index = 0; index < count; index++)
            {
                instances.Add(Rent(prefab));
            }
            foreach (GameObject instance in instances)
            {
                Return(instance);
            }
        }

        private void EnsurePoolRoot()
        {
            if (poolRoot != null)
            {
                return;
            }

            var root = new GameObject("PoolRoot");
            root.transform.SetParent(transform, false);
            poolRoot = root.transform;
        }
    }
}
