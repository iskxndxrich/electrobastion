#if UNITY_EDITOR
using System.IO;
using Moiip.Lab2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Moiip.Lab2.EditorTools
{
    /// <summary>
    /// Программно собирает 3D-прототип сцены ЛР2: пол, камера, свет, префаб
    /// снаряда, бутстрап с пулом/событиями/кэшем и текстовый ресурс для ленивой загрузки.
    /// </summary>
    public static class Lab2SceneBuilder
    {
        private const string RootFolder = "Assets/MOIIP_Lab2";
        private const string ResourcesFolder = RootFolder + "/Resources/Lab2";
        private const string PrefabPath = RootFolder + "/Projectile.prefab";
        private const string ScenePath = RootFolder + "/Lab2Architecture.unity";

        [MenuItem("МОИИП/ЛР2 — создать стенд архитектуры")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolders();
            Projectile projectilePrefab = CreateProjectilePrefab();
            CreateLazyTextAsset();
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Камера и свет ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 7f, -13f);
            camGo.transform.rotation = Quaternion.Euler(22f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);

            var lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            Colorize(ground, new Color(0.2f, 0.23f, 0.28f), "Ground");

            // --- Менеджер (Singleton) ---
            var managerGo = new GameObject("GameManager (Singleton)");
            managerGo.AddComponent<GameManager>();

            // --- Бутстрап демо-сцены ---
            var root = new GameObject("Lab2 — Архитектура (Bootstrap)");
            root.transform.position = Vector3.zero;
            var bootstrap = root.AddComponent<Lab2DemoBootstrap>();

            // Ссылки в сцене сохраняются надёжнее, чем ссылка на компонент внутри prefab-ассета:
            // делаем неактивный шаблон-клон в сцене и именно его отдаём пулу (Get() активирует клон).
            if (projectilePrefab == null) projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)?.GetComponent<Projectile>();
            var templateGo = Object.Instantiate(projectilePrefab.gameObject, root.transform);
            templateGo.name = "ProjectileTemplate (inactive)";
            templateGo.transform.localPosition = new Vector3(0f, -50f, 0f);
            templateGo.SetActive(false);
            Projectile template = templateGo.GetComponent<Projectile>();

            var spawnPoint = new GameObject("SpawnPoint");
            spawnPoint.transform.SetParent(root.transform, false);
            spawnPoint.transform.position = new Vector3(0f, 1.5f, -4f);

            var so = new SerializedObject(bootstrap);
            so.FindProperty("projectilePrefab").objectReferenceValue = template;
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint.transform;
            so.FindProperty("spawnInterval").floatValue = 0.15f;
            so.FindProperty("launchVelocity").vector3Value = new Vector3(0f, 5.5f, 4.5f);
            so.FindProperty("initialPoolSize").intValue = 24;
            so.FindProperty("maxPoolSize").intValue = 128;
            so.FindProperty("memoInterval").floatValue = 1f;
            so.FindProperty("memoKeys").intValue = 4;
            so.FindProperty("lazyResourceKey").stringValue = "Lab2/lazy_note";
            so.ApplyModifiedPropertiesWithoutUndo();

            // Компоненты загрузки сцен и ленивых ресурсов — на том же объекте.
            root.AddComponent<LazyResourceLoader>();
            root.AddComponent<AsyncSceneLoader>();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;

            Debug.Log(saved
                ? $"[МОИИП ЛР2] Стенд архитектуры создан: {ScenePath}. Нажмите Play: снаряды берутся из пула, счёт растёт по событиям EventBus."
                : "[МОИИП ЛР2] Не удалось сохранить сцену стенда!");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "MOIIP_Lab2");
            if (!AssetDatabase.IsValidFolder(RootFolder + "/Resources")) AssetDatabase.CreateFolder(RootFolder, "Resources");
            if (!AssetDatabase.IsValidFolder(ResourcesFolder)) AssetDatabase.CreateFolder(RootFolder + "/Resources", "Lab2");
        }

        private static Projectile CreateProjectilePrefab()
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            temp.name = "Projectile";
            temp.transform.localScale = Vector3.one * 0.3f;
            Colorize(temp, new Color(1f, 0.55f, 0.2f), "Projectile");

            Collider col = temp.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col); // снаряд летит по формуле, коллайдер не нужен

            Projectile projectile = temp.AddComponent<Projectile>();
            PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
            Object.DestroyImmediate(temp);
            // Сразу после сохранения новый префаб ещё не импортирован для LoadAssetAtPath — синхронно импортируем.
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)?.GetComponent<Projectile>();
        }

        // Сохраняем материал как ассет и назначаем через sharedMaterial (renderer.material в Edit Mode запрещён).
        private static void Colorize(GameObject go, Color color, string name)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            EnsureFolders();
            const string generated = RootFolder + "/Generated";
            if (!AssetDatabase.IsValidFolder(generated)) AssetDatabase.CreateFolder(RootFolder, "Generated");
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

        private static void CreateLazyTextAsset()
        {
            string fullDir = Path.Combine(Application.dataPath, "MOIIP_Lab2", "Resources", "Lab2");
            Directory.CreateDirectory(fullDir);
            string file = Path.Combine(fullDir, "lazy_note.txt");
            if (!File.Exists(file))
            {
                File.WriteAllText(file,
                    "ЛР2: этот текст загружен лениво через LazyResourceLoader (Resources.Load) только при первом обращении.",
                    new System.Text.UTF8Encoding(false));
            }
        }
    }
}
#endif
