#if UNITY_EDITOR
using Moiip.Lab3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Moiip.Lab3.EditorTools
{
    /// <summary>
    /// Собирает стенд ЛР3: 16 экземпляров с LODGroup (3 уровня), пол, направленный
    /// и точечные источники света, камера с FpsMeter и Lab3BenchmarkRunner.
    /// Плюс меню «МОИИП/ЛР3 — поставить камеру близко/далеко» для визуальной
    /// проверки переключения LOD.
    /// </summary>
    public static class Lab3SceneBuilder
    {
        private const string ScenePath = LodChainBuilder.RootFolder + "/Lab3LightingBench.unity";

        [MenuItem("МОИИП/ЛР3 — создать стенд освещения и LOD")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            LodChainBuilder.EnsureFolders();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Камера ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 7f, -22f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            cam.fieldOfView = 60f;
            camGo.AddComponent<FpsMeter>();

            // --- Пол ---
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            Colorize(ground, new Color(0.24f, 0.25f, 0.27f), "Ground");
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.ContributeGI);

            // --- 16 моделей с LODGroup (шаг 6–7 м, масштаб 3.5) ---
            var modelsRoot = new GameObject("LOD Models (16 шт., LOD0/LOD1/LOD2)");
            const int cols = 4;
            const int rows = 4;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Vector3 pos = new Vector3((c - (cols - 1) * 0.5f) * 7f, 3.2f, (r - (rows - 1) * 0.5f) * 6f);
                    LODGroup group = LodChainBuilder.BuildLodGroup($"LOD_Model_{r * cols + c:00}", modelsRoot.transform, pos, saveAssets: false);
                    group.transform.localScale = Vector3.one * 3.5f;

                    // Все уровни участвуют в GI, чтобы лайтмапа запекалась для модели.
                    foreach (Transform child in group.GetComponentsInChildren<Transform>(true))
                    {
                        GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.ContributeGI);
                    }
                }
            }

            // --- Освещение: 1 направленный + 3 точечных источника ---
            var lightsRoot = new GameObject("Lights (Baked/Realtime)");
            var lights = new System.Collections.Generic.List<Light>();

            var dirGo = new GameObject("Directional Light");
            dirGo.transform.SetParent(lightsRoot.transform, false);
            dirGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            Light dirLight = dirGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.2f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.lightmapBakeType = LightmapBakeType.Realtime;
            lights.Add(dirLight);

            Vector3[] pointPositions =
            {
                new Vector3(-10f, 7f, -4f),
                new Vector3(10f, 7f, -4f),
                new Vector3(0f, 8f, 9f)
            };
            for (int i = 0; i < pointPositions.Length; i++)
            {
                var pointGo = new GameObject($"Point Light {i + 1}");
                pointGo.transform.SetParent(lightsRoot.transform, false);
                pointGo.transform.position = pointPositions[i];
                Light point = pointGo.AddComponent<Light>();
                point.type = LightType.Point;
                point.range = 18f;
                point.intensity = 9f;
                point.color = new Color(1f, 0.82f, 0.62f);
                point.shadows = LightShadows.Soft;
                point.lightmapBakeType = LightmapBakeType.Realtime;
                lights.Add(point);
            }

            // --- Корень стенда: контроллер освещения + запуск бенчмарка ---
            var benchRoot = new GameObject("Lab3 Bench (освещение + LOD)");
            LightingModeController controller = benchRoot.AddComponent<LightingModeController>();
            var controllerSo = new SerializedObject(controller);
            var lightsProp = controllerSo.FindProperty("targetLights");
            lightsProp.arraySize = lights.Count;
            for (int i = 0; i < lights.Count; i++)
            {
                lightsProp.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
            }
            controllerSo.FindProperty("currentProfile").enumValueIndex = (int)LightingProfile.Realtime;
            controllerSo.FindProperty("realtimePixelLightCount").intValue = 4;
            controllerSo.FindProperty("bakedPixelLightCount").intValue = 1;
            controllerSo.FindProperty("realtimeShadows").boolValue = true;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();
            controller.ApplyProfile(LightingProfile.Realtime); // стартовый профиль — Realtime

            Lab3BenchmarkRunner runner = benchRoot.AddComponent<Lab3BenchmarkRunner>();
            var runnerSo = new SerializedObject(runner);
            runnerSo.FindProperty("lightingController").objectReferenceValue = controller;
            runnerSo.FindProperty("fpsMeter").objectReferenceValue = camGo.GetComponent<FpsMeter>();
            runnerSo.FindProperty("warmupSeconds").floatValue = 3f;
            runnerSo.FindProperty("measureSeconds").floatValue = 30f;
            runnerSo.FindProperty("runOnStart").boolValue = false;
            runnerSo.FindProperty("outputDirectory").stringValue = "";
            runnerSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = benchRoot;

            Debug.Log(saved
                ? $"[МОИИП ЛР3] Стенд создан: {ScenePath}. Порядок: (1) «МОИИП/ЛР3 — запечь освещение (Baked)», (2) Play, (3) кнопка «Запустить прогон». " +
                  "Затем «МОИИП/ЛР3 — переключить на Realtime (сбросить лайтмапы)», снова Play и прогон."
                : "[МОИИП ЛР3] Не удалось сохранить сцену стенда!");
        }

        [MenuItem("МОИИП/ЛР3 — камера близко (проверка LOD0)")]
        public static void MoveCameraClose()
        {
            MoveCamera(new Vector3(0f, 3.5f, -8f), Quaternion.Euler(5f, 0f, 0f));
        }

        [MenuItem("МОИИП/ЛР3 — камера далеко (проверка LOD2)")]
        public static void MoveCameraFar()
        {
            MoveCamera(new Vector3(0f, 18f, -62f), Quaternion.Euler(15f, 0f, 0f));
        }

        private static void MoveCamera(Vector3 position, Quaternion rotation)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[МОИИП ЛР3] В сцене нет камеры с тегом MainCamera.");
                return;
            }
            Undo.RecordObject(cam.transform, "Move LР3 camera");
            cam.transform.SetPositionAndRotation(position, rotation);
            EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
            Debug.Log("[МОИИП ЛР3] Камера перемещена — в окне Scene/Game видно, какой LOD-уровень активен (LOD0/1/2).");
        }

        // Сохраняем материал как ассет и назначаем через sharedMaterial (renderer.material в Edit Mode запрещён).
        private static void Colorize(GameObject go, Color color, string name)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            string root = LodChainBuilder.RootFolder;
            string generated = root + "/Generated";
            if (!AssetDatabase.IsValidFolder(generated))
            {
                if (!AssetDatabase.IsValidFolder(root)) AssetDatabase.CreateFolder("Assets", "MOIIP_Lab3");
                AssetDatabase.CreateFolder(root, "Generated");
            }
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
