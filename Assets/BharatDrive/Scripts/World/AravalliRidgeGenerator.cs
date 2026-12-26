using UnityEngine;

namespace BharatDrive.World
{
    /// <summary>
    /// Procedural eroded Aravalli mountain ridge & boulder sculptor:
    /// uses multi-octave domain-warped FBM, hydraulic gully carving, stepped quartzite strata,
    /// and thermal talus slopes anchored cleanly at Y = -32m.
    /// </summary>
    public static class AravalliRidgeGenerator
    {
        public static void BuildHorizonRidges(Transform parent)
        {
            var mat = ProceduralTextureLibrary.AravalliRockScrub();
            CreateErodedRidgeLayer(parent, "AravalliInnerRidge", 1840f, 148f, 260f, 160, mat, 11f, -32f);
            CreateErodedRidgeLayer(parent, "AravalliMidRidge", 2100f, 225f, 320f, 160, mat, 27f, -32f);
            CreateErodedRidgeLayer(parent, "AravalliOuterRidge", 2380f, 295f, 360f, 160, mat, 53f, -32f);
        }

        private static void CreateErodedRidgeLayer(
            Transform parent, string name, float radius, float maxHeight, float radialWidth,
            int segments, Material mat, float seedOffset, float baseAnchorY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 9 cross-section profile points: inner talus apron -> eroded gully -> cliff ledge -> jagged crest -> back slope -> outer foot
            const int cols = 9;
            int vertCount = segments * cols;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var colors = new Color[vertCount];
            var tris = new int[segments * (cols - 1) * 6];

            float[] fracR = { -0.72f, -0.52f, -0.34f, -0.18f, 0.0f, 0.20f, 0.40f, 0.58f, 0.78f };
            float[] fracH = { 0.00f, 0.16f, 0.42f, 0.72f, 1.00f, 0.74f, 0.45f, 0.18f, 0.00f };

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 radial = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float u = i / (float)segments;

                // Domain-warped ridged FBM + hydraulic gully erosion channels
                float nx = Mathf.Cos(a) * 2.5f + seedOffset;
                float nz = Mathf.Sin(a) * 2.5f + seedOffset * 0.7f;
                float warp = Mathf.PerlinNoise(nx * 1.4f, nz * 1.4f) * 0.55f;
                float r1 = 1f - Mathf.Abs(Mathf.PerlinNoise(nx + warp, nz - warp) * 2f - 1f);
                float r2 = 1f - Mathf.Abs(Mathf.PerlinNoise(nx * 2.6f, nz * 2.6f) * 2f - 1f);
                float gully = Mathf.Abs(Mathf.Sin(a * 28f + warp * 4f)) * 0.14f;
                float peakH = maxHeight * (0.30f + 0.44f * (r1 * r1) + 0.24f * r2 - gully);
                float crestJitter = (Mathf.PerlinNoise(nx * 3.1f, nz * 3.1f) - 0.5f) * radialWidth * 0.36f;

                int vi = i * cols;
                for (int c = 0; c < cols; c++)
                {
                    float rOff = fracR[c] * radialWidth + (c == 4 ? crestJitter : crestJitter * 0.35f);
                    float yVal;
                    if (c == 0 || c == cols - 1)
                    {
                        yVal = baseAnchorY;
                    }
                    else
                    {
                        // Stepped sedimentary strata shelf + hydraulic erosion indentation
                        float strata = Mathf.Sin(fracH[c] * 14f + r1 * 2f) * (maxHeight * 0.025f);
                        float erode = Mathf.PerlinNoise(nx * 6.2f + c * 0.7f, nz * 6.2f) * (maxHeight * 0.08f) * (1f - fracH[c]);
                        yVal = Mathf.Max(baseAnchorY + 2f, peakH * fracH[c] + strata - erode);
                    }
                    verts[vi + c] = radial * (radius + rOff) + Vector3.up * yVal;
                    uvs[vi + c] = new Vector2(u * 14f, c / (float)(cols - 1));
                    // Darken eroded gullies/base, warm quartzite highlights at ridges
                    float shade = Mathf.Lerp(0.76f, 1.04f, fracH[c]);
                    colors[vi + c] = new Color(shade, shade, shade, 1f);
                }
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                for (int c = 0; c < cols - 1; c++)
                {
                    int a0 = i * cols + c;
                    int a1 = i * cols + c + 1;
                    int b0 = next * cols + c;
                    int b1 = next * cols + c + 1;

                    tris[ti++] = a0; tris[ti++] = a1; tris[ti++] = b1;
                    tris[ti++] = a0; tris[ti++] = b1; tris[ti++] = b0;
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }

        /// <summary>
        /// Generates a procedural chipped/eroded Aravalli quartzite boulder mesh for the mountain ghat pass.
        /// </summary>
        public static GameObject CreateErodedBoulder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int seed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, (seed * 47) % 360, 0);

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = tmp.GetComponent<MeshFilter>().sharedMesh;
            var verts = src.vertices;
            float ox = (seed % 97) * 0.37f;
            float oz = (seed % 53) * 0.51f;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                float n = Mathf.PerlinNoise(v.x * 2.1f + ox, v.z * 2.1f + v.y * 1.9f + oz);
                float strata = Mathf.Abs(Mathf.Sin(v.y * 4.5f)) * 0.14f;
                float disp = 0.72f + n * 0.45f - strata;
                verts[i] = new Vector3(v.x * disp * scale.x, Mathf.Max(-0.4f, v.y) * disp * scale.y, v.z * disp * scale.z);
            }
            Object.DestroyImmediate(tmp);

            var m = new Mesh { name = name };
            m.vertices = verts;
            m.triangles = src.triangles;
            m.uv = src.uv;
            m.RecalculateNormals();
            m.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
