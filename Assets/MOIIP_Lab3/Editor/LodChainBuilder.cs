#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Moiip.Lab3.EditorTools
{
    /// <summary>
    /// Строит LODGroup с тремя уровнями детализации (LOD0 / LOD1 / LOD2) на
    /// процедурных сферах разной плотности. Меши и материалы сохраняются как
    /// ассеты в Assets/MOIIP_Lab3/Generated, чтобы сцена корректно открывалась.
    /// Пороги (доля высоты объекта на экране): LOD0 — 60 %, LOD1 — 15 %, LOD2 — 5 %;
    /// ниже 5 % объект отбрасывается (culled).
    /// </summary>
    public static class LodChainBuilder
    {
        public const string RootFolder = "Assets/MOIIP_Lab3";
        public const string GeneratedFolder = RootFolder + "/Generated";

        /// <summary>Пороги переключения LOD (screen-relative height), от крупного к мелкому.</summary>
        public static readonly float[] DefaultThresholds = { 0.60f, 0.15f, 0.05f };

        /// <summary>Число сегментов по долготе для LOD0/LOD1/LOD2.</summary>
        public static readonly int[] DefaultSegments = { 32, 16, 8 };

        /// <summary>Число колец по широте для LOD0/LOD1/LOD2.</summary>
        public static readonly int[] DefaultRings = { 24, 12, 6 };

        [MenuItem("МОИИП/ЛР3 — построить LODGroup с 3 уровнями")]
        public static void CreateLodGroupMenu()
        {
            LODGroup group = BuildLodGroup("LOD_Model", null, Vector3.zero, true);
            Selection.activeGameObject = group.gameObject;
            EditorSceneManager.MarkSceneDirty(group.gameObject.scene);

            string info = Describe(group);
            Debug.Log($"[МОИИП ЛР3] {info}");
        }

        /// <summary>Создаёт LODGroup с тремя дочерними LOD-уровнями. Возвращает компонент LODGroup.</summary>
        public static LODGroup BuildLodGroup(string name, Transform parent, Vector3 localPosition, bool saveAssets = true)
        {
            EnsureFolders();

            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;

            var lods = new LOD[3];

            for (int level = 0; level < 3; level++)
            {
                Mesh mesh = GetOrCreateSphereMesh(DefaultSegments[level], DefaultRings[level]);
                Material material = GetOrCreateMaterial(level);

                var levelGo = new GameObject($"LOD{level} ({DefaultSegments[level]}×{DefaultRings[level]}, {mesh.triangles.Length / 3} треуг.)");
                levelGo.transform.SetParent(root.transform, false);
                levelGo.transform.localPosition = Vector3.zero;

                var filter = levelGo.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;

                var renderer = levelGo.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;

                lods[level] = new LOD(DefaultThresholds[level], new Renderer[] { renderer });
            }

            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            group.fadeMode = LODFadeMode.None;
            group.animateCrossFading = false;

            if (saveAssets)
            {
                EditorUtility.SetDirty(root);
                AssetDatabase.SaveAssets();
            }

            return group;
        }

        public static string Describe(LODGroup group)
        {
            if (group == null) return "LODGroup = null";
            LOD[] lods = group.GetLODs();
            var sb = new System.Text.StringBuilder();
            sb.Append($"LODGroup «{group.name}», уровней {lods.Length}: ");
            for (int i = 0; i < lods.Length; i++)
            {
                Renderer r = lods[i].renderers != null && lods[i].renderers.Length > 0 ? lods[i].renderers[0] : null;
                MeshFilter mf = r != null ? r.GetComponent<MeshFilter>() : null;
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                int verts = mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0;
                if (i > 0) sb.Append(" | ");
                sb.Append($"LOD{i}: порог {lods[i].screenRelativeTransitionHeight:P0}, {verts} вершин, {tris} треуг.");
            }
            return sb.ToString();
        }

        public static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "MOIIP_Lab3");
            if (!AssetDatabase.IsValidFolder(GeneratedFolder)) AssetDatabase.CreateFolder(RootFolder, "Generated");
        }

        private static Mesh GetOrCreateSphereMesh(int segments, int rings)
        {
            string assetPath = $"{GeneratedFolder}/LOD_Sphere_{segments}x{rings}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            Mesh mesh = BuildSphereMesh(segments, rings);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        /// <summary>Процедурная UV-сфера: vertices = (segments+1)*(rings+1).</summary>
        private static Mesh BuildSphereMesh(int segments, int rings)
        {
            var vertices = new List<Vector3>((segments + 1) * (rings + 1));
            var normals = new List<Vector3>(vertices.Capacity);
            var uvs = new List<Vector2>(vertices.Capacity);
            var triangles = new List<int>(segments * rings * 6);

            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings;
                float phi = v * Mathf.PI; // от верхнего полюса (0) до нижнего (pi)
                float y = Mathf.Cos(phi);
                float ringRadius = Mathf.Sin(phi);

                for (int s = 0; s <= segments; s++)
                {
                    float u = (float)s / segments;
                    float theta = u * Mathf.PI * 2f;
                    float x = Mathf.Cos(theta) * ringRadius;
                    float z = Mathf.Sin(theta) * ringRadius;

                    var pos = new Vector3(x, y, z);
                    vertices.Add(pos);
                    normals.Add(pos.normalized);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }

            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * stride + s;       // верхнее кольцо
                    int aNext = a + 1;            // верхнее кольцо, следующая долгота
                    int b = a + stride;           // нижнее кольцо
                    int bNext = b + 1;

                    // Порядок обхода даёт внешнюю нормаль (Unity: front face — по часовой).
                    triangles.Add(a); triangles.Add(aNext); triangles.Add(b);
                    triangles.Add(aNext); triangles.Add(bNext); triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = $"LOD_Sphere_{segments}x{rings}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, uvs); // UV1 используем как простые lightmap-UV (для запекания)
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static Material GetOrCreateMaterial(int level)
        {
            string assetPath = $"{GeneratedFolder}/LOD{level}_Material.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null) return existing;

            // URP, если проект на URP; иначе встроенный Standard; запасной вариант — Sprites/Default.
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("[МОИИП ЛР3] Не найден ни один шейдер для материала LOD — используется материал по умолчанию.");
                return null;
            }

            var material = new Material(shader) { name = $"LOD{level}_Material" };
            Color color = level == 0
                ? new Color(0.30f, 0.62f, 0.95f)
                : level == 1 ? new Color(0.38f, 0.72f, 0.50f) : new Color(0.95f, 0.60f, 0.28f);

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);

            AssetDatabase.CreateAsset(material, assetPath);
            return material;
        }
    }
}
#endif
