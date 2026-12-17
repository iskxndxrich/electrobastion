#if UNITY_EDITOR
using System.IO;
using Moiip.Lab5;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Moiip.Lab5.EditorTools
{
    /// <summary>
    /// Собирает стенд ЛР5 «Память»: префаб-шаблон PooledCube, камера, свет, пол,
    /// корневой объект с PoolVsInstantiateDemo и LeakDemo.
    /// </summary>
    public static class Lab5SceneBuilder
    {
        private const string RootFolder = "Assets/MOIIP_Lab5";
        private const string TemplatePrefabPath = RootFolder + "/PooledCubeTemplate.prefab";
        private const string ScenePath = RootFolder + "/Lab5MemoryBench.unity";

        [MenuItem("МОИИП/ЛР5 — создать стенд памяти")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "MOIIP_Lab5");
            PooledCube template = CreateTemplatePrefab();
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Камера и свет ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 12f, -20f);
            camGo.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);

            var lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            Colorize(ground, new Color(0.2f, 0.22f, 0.26f), "Ground");

            // --- Корень стенда ---
            var root = new GameObject("Lab5 — Память (Pool vs Instantiate + LeakDemo)");
            var demo = root.AddComponent<PoolVsInstantiateDemo>();

            // Ссылка на компонент внутри prefab-ассета в сцене может не сохраниться — кладём неактивный клон в сцену.
            if (template == null) template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefabPath)?.GetComponent<PooledCube>();
            var templateGo = Object.Instantiate(template.gameObject, root.transform);
            templateGo.name = "PooledCubeTemplate (inactive)";
            templateGo.transform.localPosition = new Vector3(0f, -50f, 0f);
            templateGo.SetActive(false);
            PooledCube sceneTemplate = templateGo.GetComponent<PooledCube>();

            var so = new SerializedObject(demo);
            so.FindProperty("template").objectReferenceValue = sceneTemplate;
            so.FindProperty("operations").intValue = 20000;
            so.FindProperty("batchSize").intValue = 2000;
            so.FindProperty("spawnAreaCenter").vector3Value = new Vector3(0f, 1.5f, 0f);
            so.FindProperty("spawnAreaSize").vector3Value = new Vector3(16f, 2f, 16f);
            so.FindProperty("runOnStart").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            var leak = root.AddComponent<LeakDemo>();
            var leakSo = new SerializedObject(leak);
            leakSo.FindProperty("subscribersPerRound").intValue = 5000;
            leakSo.FindProperty("rounds").intValue = 5;
            leakSo.FindProperty("runOnStart").boolValue = false;
            leakSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;

            Debug.Log(saved
                ? $"[МОИИП ЛР5] Стенд памяти создан: {ScenePath}. Нажмите Play: кнопки «Запустить сравнение» и «Запустить сценарий» на экране. " +
                  "CSV пишутся в Application.persistentDataPath/MOIIP_Lab5 (путь виден в консоли и на экране)."
                : "[МОИИП ЛР5] Не удалось сохранить сцену стенда!");
        }

        // Сохраняем материал как ассет и назначаем через sharedMaterial (renderer.material в Edit Mode запрещён).
        private static void Colorize(GameObject go, Color color, string name)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "MOIIP_Lab5");
            string generated = RootFolder + "/Generated";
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

        private static PooledCube CreateTemplatePrefab()
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "PooledCubeTemplate";
            temp.transform.localScale = Vector3.one * 0.35f;
            Colorize(temp, new Color(0.35f, 0.75f, 0.95f), "PooledCube");
            PooledCube cube = temp.AddComponent<PooledCube>();

            PrefabUtility.SaveAsPrefabAsset(temp, TemplatePrefabPath);
            Object.DestroyImmediate(temp);
            // Сразу после сохранения новый префаб ещё не импортирован для LoadAssetAtPath — синхронно импортируем.
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(TemplatePrefabPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefabPath)?.GetComponent<PooledCube>();
        }
    }
}
#endif
