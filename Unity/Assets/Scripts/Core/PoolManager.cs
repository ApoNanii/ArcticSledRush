using System.Collections.Generic;
using UnityEngine;

namespace ArcticSledRush.Core
{
    /// <summary>Zero-GC-in-Update generic GameObject pool.</summary>
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>(64);
        private readonly Dictionary<GameObject, GameObject> _instanceToPrefab = new Dictionary<GameObject, GameObject>(512);
        private Transform _poolRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _poolRoot = new GameObject("PoolContainer").transform;
            _poolRoot.SetParent(transform, false);
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null) return;
            if (!_pools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>(count);
                _pools[prefab] = q;
            }
            for (int i = 0; i < count; i++)
            {
                var go = Instantiate(prefab, _poolRoot);
                ApplyUrpMaterial(go);
                go.SetActive(false);
                _instanceToPrefab[go] = prefab;
                q.Enqueue(go);
            }
        }

        public Material fallbackUrpMaterial;

        public GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            if (prefab == null) return null;
            if (!_pools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>(16);
                _pools[prefab] = q;
            }

            GameObject go = null;
            while (q.Count > 0 && go == null)
                go = q.Dequeue();

            if (go == null)
            {
                go = Instantiate(prefab);
                _instanceToPrefab[go] = prefab;
                ApplyUrpMaterial(go);
            }

            var t = go.transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos, rot);
            t.localScale = prefab.transform.localScale;
            go.SetActive(true);
            return go;
        }

        private void ApplyUrpMaterial(GameObject go)
        {
            if (fallbackUrpMaterial == null || go == null) return;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
                if (rends[i] != null) rends[i].sharedMaterial = fallbackUrpMaterial;
        }

        public void Despawn(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            go.SetActive(false);
            go.transform.SetParent(_poolRoot, false);
            if (_instanceToPrefab.TryGetValue(go, out var prefab) && _pools.TryGetValue(prefab, out var q))
            {
                q.Enqueue(go);
            }
        }
    }
}
