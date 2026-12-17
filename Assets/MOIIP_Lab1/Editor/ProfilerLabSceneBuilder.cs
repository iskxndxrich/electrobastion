#if UNITY_EDITOR
using Moiip.Lab1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Moiip.Lab1.EditorTools
{
    /// <summary>
    /// Программно собирает тестовый стенд для ЛР1: две группы объектов —
    /// «HOT» (намеренно неоптимизированные компоненты) и «OPTIMIZED»
    /// (исправленные версии). Переключение групп — пунктами меню).
    /// </summary>
    public static class ProfilerLabSceneBuilder
    {
        public const string SceneFolder = "Assets/MOIIP_Lab1";
        public const string ScenePath = SceneFolder + "/ProfilerLab.unity";

        private const string HotRootName = "HOT — профилируем (неоптимизировано)";
        private const string OptRootName = "OPTIMIZED — сравнение (выключено)";
        private const int TargetCount = 200;

        [MenuItem("МОИИП/ЛР1 — создать стенд Profiler")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Камера и свет -------------------------------------------------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 26f, -30f);
            camGo.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);

            var lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            Colorize(ground, new Color(0.22f, 0.24f, 0.28f), "Ground");

            // --- Шаблоны (выключены, лежат под сценой) --------------------------
            GameObject hotTemplate = CreateTemplate("Template_Bullet_HOT (inactive)", PrimitiveType.Sphere,
                new Vector3(0f, -50f, 0f), new Color(0.95f, 0.45f, 0.25f));
            GameObject pooledTemplate = CreateTemplate("Template_Bullet_POOLED (inactive)", PrimitiveType.Sphere,
                new Vector3(3f, -50f, 0f), new Color(0.25f, 0.75f, 0.95f));
            pooledTemplate.AddComponent<PooledBullet>();

            // --- Группа HOT -----------------------------------------------------
            var hotRoot = new GameObject(HotRootName);
            var targetsRoot = new GameObject("Targets (FindHotspot) — 200 шт.");
            targetsRoot.transform.SetParent(hotRoot.transform, false);

            GameObject firstTarget = null;
            for (int i = 0; i < TargetCount; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Target_" + i.ToString("000");
                go.transform.SetParent(targetsRoot.transform, false);
                go.transform.position = new Vector3((i % 20) * 2.2f - 20.9f, 0.5f, (i / 20) * 2.2f - 9.9f);
                go.transform.localScale = Vector3.one * 0.9f;
                Colorize(go, new Color(0.35f, 0.55f, 0.85f), "Target");

                Rigidbody rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;

                FindHotspot hotspot = go.AddComponent<FindHotspot>();
                hotspot.searchesPerFrame = 1;
                hotspot.target = ground;

                if (firstTarget == null) firstTarget = go;
            }

            var hudHot = new GameObject("HUD (AllocationHotspot)");
            hudHot.transform.SetParent(hotRoot.transform, false);
            hudHot.transform.position = new Vector3(0f, 2f, 0f);
            AllocationHotspot alloc = hudHot.AddComponent<AllocationHotspot>();
            alloc.iterationsPerFrame = 200;

            var physicsHot = new GameObject("Physics (PhysicsHotspot)");
            physicsHot.transform.SetParent(hotRoot.transform, false);
            physicsHot.transform.position = new Vector3(0f, 1.2f, 0f);
            PhysicsHotspot phys = physicsHot.AddComponent<PhysicsHotspot>();
            phys.radius = 3f;
            phys.range = 25f;
            phys.castsPerFrame = 8;

            var spawnHot = new GameObject("Spawner (InstantiateHotspot)");
            spawnHot.transform.SetParent(hotRoot.transform, false);
            spawnHot.transform.position = new Vector3(0f, 5f, 0f);
            InstantiateHotspot inst = spawnHot.AddComponent<InstantiateHotspot>();
            inst.prefab = hotTemplate;
            inst.spawnPerFrame = 4;
            inst.lifetime = 2f;

            // --- Группа OPTIMIZED ----------------------------------------------
            var optRoot = new GameObject(OptRootName);
            optRoot.transform.SetParent(null);

            var cachedGo = new GameObject("Cache demo (CachedReferencesDemo)");
            cachedGo.transform.SetParent(optRoot.transform, false);
            cachedGo.transform.position = new Vector3(5f, 1f, 5f);
            cachedGo.AddComponent<Rigidbody>().isKinematic = true;
            CachedReferencesDemo cached = cachedGo.AddComponent<CachedReferencesDemo>();
            // Публичного сеттера у поля нет — назначаем через SerializedObject.
            var cachedSo = new SerializedObject(cached);
            cachedSo.FindProperty("target").objectReferenceValue = firstTarget;
            cachedSo.ApplyModifiedPropertiesWithoutUndo();

            var hudOptGo = new GameObject("HUD (StringBuilderHud)");
            hudOptGo.transform.SetParent(optRoot.transform, false);
            hudOptGo.transform.position = new Vector3(0f, 2f, 0f);
            StringBuilderHud hud = hudOptGo.AddComponent<StringBuilderHud>();
            hud.refreshInterval = 0.2f;

            var physicsOptGo = new GameObject("Physics (PhysicsOptimizedDemo)");
            physicsOptGo.transform.SetParent(optRoot.transform, false);
            physicsOptGo.transform.position = new Vector3(0f, 1.2f, 0f);
            PhysicsOptimizedDemo physOpt = physicsOptGo.AddComponent<PhysicsOptimizedDemo>();
            var physSo = new SerializedObject(physOpt);
            physSo.FindProperty("radius").floatValue = 3f;
            physSo.FindProperty("range").floatValue = 25f;
            physSo.FindProperty("interval").floatValue = 0.2f;
            physSo.ApplyModifiedPropertiesWithoutUndo();

            var spawnOptGo = new GameObject("Spawner (PooledSpawnerDemo)");
            spawnOptGo.transform.SetParent(optRoot.transform, false);
            spawnOptGo.transform.position = new Vector3(0f, 5f, 0f);
            PooledSpawnerDemo spawnOpt = spawnOptGo.AddComponent<PooledSpawnerDemo>();
            spawnOpt.bulletPrefab = pooledTemplate.GetComponent<PooledBullet>();

            // По умолчанию профилируем HOT, оптимизированная группа выключена.
            optRoot.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = hotRoot;

            Debug.Log(saved
                ? $"[МОИИП ЛР1] Стенд Profiler создан: {ScenePath}. Группа HOT включена, OPTIMIZED выключена."
                : "[МОИИП ЛР1] Не удалось сохранить сцену стенда!");
        }

        [MenuItem("МОИИП/ЛР1 — переключить на HOT (неоптимизировано)")]
        public static void SwitchToHot()
        {
            SetGroupActive(hot: true);
        }

        [MenuItem("МОИИП/ЛР1 — переключить на OPTIMIZED")]
        public static void SwitchToOptimized()
        {
            SetGroupActive(hot: false);
        }

        private static void SetGroupActive(bool hot)
        {
            GameObject hotRoot = GameObject.Find(HotRootName);
            GameObject optRoot = GameObject.Find(OptRootName);
            if (hotRoot == null || optRoot == null)
            {
                Debug.LogWarning("[МОИИП ЛР1] Стенд не найден. Сначала выполните «МОИИП/ЛР1 — создать стенд Profiler».");
                return;
            }

            hotRoot.SetActive(hot);
            optRoot.SetActive(!hot);
            Debug.Log($"[МОИИП ЛР1] Активна группа: {(hot ? "HOT" : "OPTIMIZED")}. Запустите Play Mode и снимите профиль.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(SceneFolder))
            {
                AssetDatabase.CreateFolder("Assets", "MOIIP_Lab1");
            }
        }

        private static GameObject CreateTemplate(string name, PrimitiveType type, Vector3 position, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.35f;
            Colorize(go, color, name.StartsWith("Template_Bullet_HOT") ? "TemplateBulletHot" : "TemplateBulletPooled");
            go.SetActive(false);
            return go;
        }

        // Сохраняем материал как ассет и назначаем через sharedMaterial (в Edit Mode renderer.material запрещён — Unity пишет ошибку и «утекает» материал).
        private static void Colorize(GameObject go, Color color, string name)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            EnsureFolder();
            const string generated = SceneFolder + "/Generated";
            if (!AssetDatabase.IsValidFolder(generated)) AssetDatabase.CreateFolder(SceneFolder, "Generated");
            string path = generated + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(renderer.sharedMaterial.shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            renderer.sharedMaterial = mat;
        }
    }
}
#endif
