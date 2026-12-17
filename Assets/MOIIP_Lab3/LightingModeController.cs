using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Moiip.Lab3
{
    public enum LightingProfile
    {
        Baked = 0,
        Realtime = 1
    }

    /// <summary>
    /// Переключатель двух профилей освещения (Baked / Realtime).
    /// Меняет у источников света lightmapBakeType и renderMode, а также
    /// QualitySettings.pixelLightCount. В Edit Mode дополнительно помечает
    /// сцену изменённой; запекание и сброс GI выполняются методами Lightmapping
    /// (меню «МОИИП/ЛР3 — ...»).
    ///
    /// ВАЖНО: в Play Mode смена lightmapBakeType не перезапекает GI. Чтобы честно
    /// сравнить режимы, переключите профиль в Edit Mode, для Baked запеките
    /// освещение (Lightmapping.Bake), затем запустите Play Mode и прогон.
    /// </summary>
    public class LightingModeController : MonoBehaviour
    {
        [SerializeField] private Light[] targetLights;
        [SerializeField] private LightingProfile currentProfile = LightingProfile.Realtime;

        [Tooltip("Сколько пиксельных источников света рендерить в режиме Realtime.")]
        [SerializeField] private int realtimePixelLightCount = 4;

        [Tooltip("Сколько пиксельных источников оставить в режиме Baked (остальное — из лайтмапы).")]
        [SerializeField] private int bakedPixelLightCount = 1;

        [SerializeField] private bool realtimeShadows = true;

        public LightingProfile CurrentProfile => currentProfile;
        public Light[] TargetLights => targetLights;

        /// <summary>Событие смены профиля (для UI/логгеров).</summary>
        public event Action<LightingProfile> ProfileChanged;

        private void Awake()
        {
            RefreshLightsIfNeeded();
        }

        private void RefreshLightsIfNeeded()
        {
            if (targetLights != null && targetLights.Length > 0) return;
            targetLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        }

        /// <summary>Применяет профиль освещения ко всем целевым источникам света.</summary>
        public void ApplyProfile(LightingProfile profile)
        {
            RefreshLightsIfNeeded();
            currentProfile = profile;

            bool baked = profile == LightingProfile.Baked;

            // В baked-режиме почти всё освещение приходит из лайтмапы — пиксельных источников меньше.
            QualitySettings.pixelLightCount = Mathf.Max(1, baked ? bakedPixelLightCount : realtimePixelLightCount);

            if (targetLights != null)
            {
                for (int i = 0; i < targetLights.Length; i++)
                {
                    Light light = targetLights[i];
                    if (light == null) continue;

                    if (baked)
                    {
                        // Источник запекается в лайтмапу и не считается в реальном времени.
                        light.lightmapBakeType = LightmapBakeType.Baked;
                        light.renderMode = LightRenderMode.Auto;
                        light.shadows = LightShadows.Soft; // мягкие тени попадут в лайтмапу
                    }
                    else
                    {
                        // Источник работает в реальном времени как пиксельный.
                        light.lightmapBakeType = LightmapBakeType.Realtime;
                        light.renderMode = LightRenderMode.ForcePixel;
                        light.shadows = realtimeShadows ? LightShadows.Soft : LightShadows.None;
                    }

#if UNITY_EDITOR
                    if (!Application.isPlaying) EditorUtility.SetDirty(light);
#endif
                }
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                // «Обновление lighting data»: помечаем сцену изменённой, чтобы
                // Unity пересчитала/сбросила привязанные данные освещения при
                // следующем запекании или сохранении сцены.
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
                if (baked) Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            }
#endif

            ProfileChanged?.Invoke(profile);
            Debug.Log($"[LightingModeController] Профиль: {profile}; pixelLightCount = {QualitySettings.pixelLightCount}; " +
                      $"источников: {(targetLights != null ? targetLights.Length : 0)}" +
                      (Application.isPlaying ? " (Play Mode: lightmapBakeType не перезапекает GI)" : " (Edit Mode)"), this);
        }

#if UNITY_EDITOR
        /// <summary>ЗАПЕКАЕТ освещение для текущей сцены в профиле Baked (блокирующий вызов).</summary>
        [MenuItem("МОИИП/ЛР3 — запечь освещение (Baked)")]
        public static void BakeBakedProfileMenu()
        {
            LightingModeController controller = FindFirstObjectByType<LightingModeController>();
            if (controller == null)
            {
                Debug.LogWarning("[МОИИП ЛР3] В сцене нет LightingModeController. Создайте стенд: «МОИИП/ЛР3 — создать стенд освещения и LOD».");
                return;
            }

            controller.ApplyProfile(LightingProfile.Baked);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool ok = false;
            try
            {
                // Синхронное запекание: обновляет лайтмапы и LightingDataAsset сцены.
                ok = Lightmapping.Bake();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            sw.Stop();

            AssetDatabase.SaveAssets();
            string lda = Lightmapping.lightingDataAsset != null ? Lightmapping.lightingDataAsset.name : "нет";
            Debug.Log($"[МОИИП ЛР3] Lightmapping.Bake(): {(ok ? "успешно" : "НЕ удалось")} за {sw.Elapsed.TotalSeconds:F1} с; lightingDataAsset = {lda}. " +
                      "Теперь нажмите Play и запустите прогон кнопкой на экране.");
        }

        /// <summary>Переключает сцену в Realtime и очищает запечённые данные GI.</summary>
        [MenuItem("МОИИП/ЛР3 — переключить на Realtime (сбросить лайтмапы)")]
        public static void SwitchToRealtimeMenu()
        {
            LightingModeController controller = FindFirstObjectByType<LightingModeController>();
            if (controller == null)
            {
                Debug.LogWarning("[МОИИП ЛР3] В сцене нет LightingModeController.");
                return;
            }

            controller.ApplyProfile(LightingProfile.Realtime);
            Lightmapping.Clear();
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);

            Debug.Log("[МОИИП ЛР3] Профиль Realtime применён, запечённые данные очищены (Lightmapping.Clear). " +
                      "Нажмите Play и запустите прогон кнопкой на экране.");
        }
#endif
    }
}
