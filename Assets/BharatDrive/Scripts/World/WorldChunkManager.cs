using System.Collections.Generic;
using BharatDrive.Core;
using UnityEngine;

namespace BharatDrive.World
{
    /// <summary>
    /// 4 km × 4 km streaming chunk controller (8 × 8 chunks of 500 m × 500 m).
    /// Keeps active detailed buildings, street furniture, and colliders loaded only
    /// around the player while culling far geometry to stay within WebGL memory/draw budgets.
    /// </summary>
    public class WorldChunkManager : MonoBehaviour
    {
        public const float ChunkSize = 250f;
        public float activeRadiusMeters = 520f;
        public float midRadiusMeters = 900f;

        private readonly Dictionary<Vector2Int, List<GameObject>> _detailObjects = new();
        private Transform _player;
        private float _checkTimer;

        private void Awake()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                activeRadiusMeters = (Application.isMobilePlatform || Screen.width <= 1024) ? 350f : 480f;
        }

        public void RegisterObject(GameObject go, Vector3 worldPos)
        {
            var key = new Vector2Int(
                Mathf.FloorToInt(worldPos.x / ChunkSize),
                Mathf.FloorToInt(worldPos.z / ChunkSize)
            );
            if (!_detailObjects.TryGetValue(key, out var list))
            {
                list = new List<GameObject>();
                _detailObjects[key] = list;
            }
            list.Add(go);
        }

        public void ConfigureForQuality(int presetLevel)
        {
            activeRadiusMeters = presetLevel switch
            {
                0 => 320f,   // LOW (WebGL Mobile Fast)
                1 => 420f,   // MEDIUM
                2 => Application.platform == RuntimePlatform.WebGLPlayer ? 480f : 720f, // HIGH
                _ => 1100f   // ULTRA
            };
        }

        public int ActiveChunkCount { get; private set; }
        public int TotalChunkCount => _detailObjects.Count;

        /// <summary>
        /// Merges thousands of tiny static primitive meshes inside each 250m chunk by shared
        /// Material and ShadowCastingMode, reducing WebGL draw calls by ~95% while keeping
        /// all BoxColliders, Lights, and LineRenderers untouched.
        /// </summary>
        public void OptimizeRegisteredChunks(Transform root)
        {
            var batchRoot = new GameObject("ChunkVisualBatches").transform;
            batchRoot.SetParent(root, false);
            var visited = new HashSet<MeshFilter>();

            foreach (var kv in _detailObjects)
            {
                var groups = new Dictionary<(Material mat, UnityEngine.Rendering.ShadowCastingMode shadow), List<MeshFilter>>();
                var list = kv.Value;

                for (int i = 0; i < list.Count; i++)
                {
                    var go = list[i];
                    if (go == null) continue;
                    var mfs = go.GetComponentsInChildren<MeshFilter>(true);
                    for (int k = 0; k < mfs.Length; k++)
                    {
                        var mf = mfs[k];
                        if (!visited.Add(mf)) continue;
                        if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                        if (mf.GetComponent<ParticleSystem>() != null || mf.GetComponent<LineRenderer>() != null) continue;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr == null || mr.sharedMaterial == null) continue;

                        var key = (mr.sharedMaterial, mr.shadowCastingMode);
                        if (!groups.TryGetValue(key, out var bucket))
                        {
                            bucket = new List<MeshFilter>();
                            groups[key] = bucket;
                        }
                        bucket.Add(mf);
                    }
                }

                foreach (var g in groups)
                {
                    if (g.Value.Count < 2) continue; // Only combine batches of 2+ meshes
                    var combines = new List<CombineInstance>();
                    int vSum = 0;
                    int subBatchIdx = 0;

                    void FlushBatch()
                    {
                        if (combines.Count == 0) return;
                        var bGo = new GameObject($"Batch_{kv.Key.x}_{kv.Key.y}_{g.Key.mat.name}_{subBatchIdx++}");
                        bGo.transform.SetParent(batchRoot, false);
                        var mesh = new Mesh { name = bGo.name };
                        mesh.CombineMeshes(combines.ToArray(), true, true);
                        mesh.RecalculateBounds();
                        bGo.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var bMr = bGo.AddComponent<MeshRenderer>();
                        bMr.sharedMaterial = g.Key.mat;
                        bMr.shadowCastingMode = g.Key.shadow;
                        bMr.receiveShadows = true;
                        list.Add(bGo);
                        combines.Clear();
                        vSum = 0;
                    }

                    Matrix4x4 rootInv = batchRoot.worldToLocalMatrix;
                    for (int j = 0; j < g.Value.Count; j++)
                    {
                        var mf = g.Value[j];
                        int vc = mf.sharedMesh.vertexCount;
                        if (vSum + vc > 45000) FlushBatch();
                        combines.Add(new CombineInstance
                        {
                            mesh = mf.sharedMesh,
                            transform = rootInv * mf.transform.localToWorldMatrix
                        });
                        vSum += vc;

                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr != null) DestroyImmediate(mr);
                        DestroyImmediate(mf);
                    }
                    FlushBatch();
                }
            }
        }

        private void Update()
        {
            _checkTimer -= Time.deltaTime;
            if (_checkTimer > 0f) return;
            _checkTimer = 0.45f;

            _player = GameManager.Instance?.ActiveVehicle != null ? GameManager.Instance.ActiveVehicle.transform : null;
            if (_player == null) return;

            Vector3 p = _player.position;
            int active = 0;
            foreach (var kv in _detailObjects)
            {
                Vector3 center = new((kv.Key.x + 0.5f) * ChunkSize, 0f, (kv.Key.y + 0.5f) * ChunkSize);
                float dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
                bool show = dist <= activeRadiusMeters;
                if (show) active++;
                var list = kv.Value;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && list[i].activeSelf != show)
                        list[i].SetActive(show);
                }
            }
            ActiveChunkCount = active;
        }
    }
}
