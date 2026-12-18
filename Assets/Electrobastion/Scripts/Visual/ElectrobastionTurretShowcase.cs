using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Visual-only showcase of the Tripo turret model on the main menu.
/// Builds an isolated stage at runtime (own layer, camera, lights and a turntable),
/// renders the turret into a transparent RenderTexture and shows it in a RawImage
/// with a slow idle spin. It never touches gameplay state, input or the layout of
/// existing UI elements.
/// </summary>
[DisallowMultipleComponent]
public sealed class ElectrobastionTurretShowcase : MonoBehaviour
{
    [Header("Display")]
    public RawImage display;
    public GameObject turretModelPrefab;
    public string showcaseLayerName = "ElectrobastionShowcase";

    [Header("Render Target")]
    public int renderWidth = 512;
    public int renderHeight = 512;
    public int msaa = 4;
    public Color clearColor = new Color(0f, 0f, 0f, 0f);

    [Header("Stage")]
    public Vector3 stagePosition = new Vector3(0f, -60f, 0f);
    public float modelScale = 1f;
    public Vector3 modelEuler = Vector3.zero;
    public Vector3 cameraOffset = new Vector3(0f, 0.52f, -2.35f);
    public Vector3 cameraLookAt = new Vector3(0f, 0.26f, 0f);
    public float fieldOfView = 30f;

    [Header("Idle Spin")]
    [Tooltip("Degrees per second around the vertical axis. Uses unscaled time, so it keeps spinning while paused.")]
    public float idleSpinSpeed = 16f;
    public float startYaw = -24f;

    [Header("Lights")]
    public Color keyLightColor = new Color(0.98f, 0.9f, 1f, 1f);
    public float keyLightIntensity = 1.9f;
    public Vector3 keyLightEuler = new Vector3(38f, -38f, 0f);
    public Color rimLightColor = new Color(0.55f, 0.36f, 1f, 1f);
    public float rimLightIntensity = 2.4f;
    public Vector3 rimLightEuler = new Vector3(22f, 152f, 0f);
    public Color fillLightColor = new Color(0.35f, 0.55f, 1f, 1f);
    public float fillLightIntensity = 1.1f;
    public Vector3 fillLightEuler = new Vector3(-8f, 58f, 0f);

    private readonly List<Light> _rigLights = new List<Light>();
    private RenderTexture _renderTexture;
    private Camera _showcaseCamera;
    private Transform _rigRoot;
    private Transform _spinRoot;
    private Camera _mainCamera;
    private int _mainCameraMaskBefore;
    private bool _initialized;

    private void Awake()
    {
        BuildStage();
    }

    private void OnDestroy()
    {
        if (_mainCamera != null)
        {
            _mainCamera.cullingMask = _mainCameraMaskBefore;
            _mainCamera = null;
        }

        if (_showcaseCamera != null)
        {
            _showcaseCamera.targetTexture = null;
        }

        if (display != null && _renderTexture != null && display.texture == _renderTexture)
        {
            display.texture = null;
        }

        if (_rigRoot != null)
        {
            Destroy(_rigRoot.gameObject);
            _rigRoot = null;
        }

        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }

        _initialized = false;
    }

    private bool BuildStage()
    {
        if (_initialized)
        {
            return true;
        }

        if (display == null || turretModelPrefab == null)
        {
            Debug.LogWarning("[ElectrobastionTurretShowcase] display or turretModelPrefab is not assigned; showcase is skipped.");
            return false;
        }

        int layer = LayerMask.NameToLayer(showcaseLayerName);
        if (layer < 0)
        {
            Debug.LogWarning($"[ElectrobastionTurretShowcase] layer '{showcaseLayerName}' is missing; showcase is skipped.");
            return false;
        }

        _renderTexture = new RenderTexture(Mathf.Max(64, renderWidth), Mathf.Max(64, renderHeight), 24, RenderTextureFormat.ARGB32)
        {
            name = "ElectrobastionTurretShowcase",
            antiAliasing = Mathf.Clamp(msaa, 1, 8),
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = false,
            autoGenerateMips = false
        };
        _renderTexture.Create();

        // The stage lives far below the arena; the main camera also drops the showcase layer from its mask.
        _mainCamera = Camera.main;
        if (_mainCamera != null)
        {
            _mainCameraMaskBefore = _mainCamera.cullingMask;
            _mainCamera.cullingMask &= ~(1 << layer);
        }

        var rigObject = new GameObject("Turret Showcase Rig");
        rigObject.layer = layer;
        _rigRoot = rigObject.transform;
        _rigRoot.position = stagePosition;

        var cameraObject = new GameObject("Showcase Camera");
        cameraObject.layer = layer;
        cameraObject.transform.SetParent(_rigRoot, false);
        cameraObject.transform.localPosition = cameraOffset;
        cameraObject.transform.localRotation = Quaternion.LookRotation((cameraLookAt - cameraOffset).normalized, Vector3.up);

        _showcaseCamera = cameraObject.AddComponent<Camera>();
        _showcaseCamera.clearFlags = CameraClearFlags.SolidColor;
        _showcaseCamera.backgroundColor = clearColor;
        _showcaseCamera.cullingMask = 1 << layer;
        _showcaseCamera.orthographic = false;
        _showcaseCamera.fieldOfView = fieldOfView;
        _showcaseCamera.nearClipPlane = 0.05f;
        _showcaseCamera.farClipPlane = 30f;
        _showcaseCamera.depth = -10;
        _showcaseCamera.allowHDR = false;
        _showcaseCamera.allowMSAA = true;
        _showcaseCamera.targetTexture = _renderTexture;
        _showcaseCamera.enabled = false;

        UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderType = CameraRenderType.Base;
        cameraData.renderPostProcessing = false;
        cameraData.renderShadows = false;
        cameraData.requiresDepthTexture = false;
        cameraData.requiresColorTexture = false;
        cameraData.antialiasing = AntialiasingMode.None;
        cameraData.stopNaN = false;
        cameraData.dithering = false;
        cameraData.volumeLayerMask = 0;

        var spinObject = new GameObject("Turntable");
        spinObject.layer = layer;
        _spinRoot = spinObject.transform;
        _spinRoot.SetParent(_rigRoot, false);
        _spinRoot.localPosition = Vector3.zero;
        _spinRoot.localRotation = Quaternion.Euler(0f, startYaw, 0f);

        GameObject instance = Instantiate(turretModelPrefab, _spinRoot, false);
        instance.name = "Showcase Turret";
        instance.transform.localScale = Vector3.one * modelScale;
        instance.transform.localRotation = Quaternion.Euler(modelEuler);
        instance.transform.localPosition = Vector3.zero;
        SetLayerRecursive(instance, layer);

        // Park the model on the stage floor and pivot the turntable around its footprint center.
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds(instance.transform.position, Vector3.zero);
        foreach (Renderer renderer in renderers)
        {
            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }

            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        if (hasBounds)
        {
            Vector3 center = bounds.center - _rigRoot.position;
            Vector3 min = bounds.min - _rigRoot.position;
            instance.transform.localPosition = new Vector3(-center.x, -min.y, -center.z);
        }

        CreateDirectionalLight("Showcase Key Light", keyLightColor, keyLightIntensity, keyLightEuler, layer);
        CreateDirectionalLight("Showcase Rim Light", rimLightColor, rimLightIntensity, rimLightEuler, layer);
        CreateDirectionalLight("Showcase Fill Light", fillLightColor, fillLightIntensity, fillLightEuler, layer);

        display.texture = _renderTexture;
        display.color = Color.white;

        _initialized = true;
        return true;
    }

    private void CreateDirectionalLight(string objectName, Color color, float intensity, Vector3 euler, int layer)
    {
        var lightObject = new GameObject(objectName);
        lightObject.layer = layer;
        lightObject.transform.SetParent(_rigRoot, false);
        lightObject.transform.localEulerAngles = euler;

        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << layer;
        light.renderMode = LightRenderMode.ForcePixel;
        _rigLights.Add(light);
    }

    private void LateUpdate()
    {
        if (!_initialized)
        {
            return;
        }

        bool visible = display != null && display.isActiveAndEnabled;
        if (_showcaseCamera != null && _showcaseCamera.enabled != visible)
        {
            _showcaseCamera.enabled = visible;
        }

        // Rig lights live only while the showcase is on screen; otherwise they are switched off
        // so they cost nothing and cannot touch anything outside the showcase layer.
        for (int i = 0; i < _rigLights.Count; i++)
        {
            Light rigLight = _rigLights[i];
            if (rigLight != null && rigLight.enabled != visible)
            {
                rigLight.enabled = visible;
            }
        }

        if (visible && _spinRoot != null)
        {
            _spinRoot.Rotate(0f, idleSpinSpeed * Time.unscaledDeltaTime, 0f, Space.Self);
        }
    }

    private static void SetLayerRecursive(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }
}
