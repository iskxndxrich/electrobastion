using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Lightweight runtime VFX for combat and pickups. Every effect is a self-destroying one-shot
/// ParticleSystem (plus a short-lived point-light flash), so no scene wiring is required.
/// </summary>
public static class ElectrobastionVfx
{
    private static Material _sparkMaterial;
    private static Texture2D _softDot;
    private static bool _initialized;

    public static Material SharedSparkMaterial
    {
        get
        {
            EnsureInitialized();
            return _sparkMaterial;
        }
    }

    private static void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _softDot = CreateSoftDotTexture(32);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Particles/Standard Unlit")
                        ?? Shader.Find("Sprites/Default");
        if (shader == null)
        {
            return;
        }

        _sparkMaterial = new Material(shader)
        {
            name = "Runtime Electrobastion VFX",
            hideFlags = HideFlags.HideAndDontSave
        };

        if (_sparkMaterial.HasProperty("_BaseMap")) _sparkMaterial.SetTexture("_BaseMap", _softDot);
        if (_sparkMaterial.HasProperty("_MainTex")) _sparkMaterial.SetTexture("_MainTex", _softDot);
        if (_sparkMaterial.HasProperty("_BaseColor")) _sparkMaterial.SetColor("_BaseColor", Color.white);
        if (_sparkMaterial.HasProperty("_Color")) _sparkMaterial.SetColor("_Color", Color.white);
        if (_sparkMaterial.HasProperty("_Surface")) _sparkMaterial.SetFloat("_Surface", 1f);
        if (_sparkMaterial.HasProperty("_Blend")) _sparkMaterial.SetFloat("_Blend", 2f);
        if (_sparkMaterial.HasProperty("_SrcBlend")) _sparkMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (_sparkMaterial.HasProperty("_DstBlend")) _sparkMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
        if (_sparkMaterial.HasProperty("_ZWrite")) _sparkMaterial.SetFloat("_ZWrite", 0f);
        _sparkMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _sparkMaterial.renderQueue = 3100;
    }

    private static Texture2D CreateSoftDotTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Runtime Soft Dot",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                float a = d * d * (3f - 2f * d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    public static void PlayHit(Vector3 position)
    {
        EnsureInitialized();
        SpawnBurst("Hit Sparks", position, 9, new Color(1f, 0.58f, 0.28f, 1f),
            2.2f, 4.2f, 0.045f, 0.085f, 0.10f, 0.20f, 0.45f, 0.08f, true, 0.75f, 0.055f);
        SpawnBurst("Hit Core", position, 2, new Color(1f, 0.86f, 0.62f, 1f),
            0.05f, 0.3f, 0.16f, 0.22f, 0.06f, 0.10f, 0f, 0.03f, false, 0.5f, 0.15f);
        SpawnFlashLight("Hit Flash", position, new Color(1f, 0.52f, 0.25f, 1f), 4f, 2.3f, 0.06f);
    }

    public static void PlayEnemyDeath(Vector3 position)
    {
        EnsureInitialized();
        // short controlled shard fan; additive material cannot render dark smoke, so keep it to hot sparks + embers
        SpawnBurst("Death Sparks", position, 20, new Color(1f, 0.38f, 0.18f, 1f),
            2.7f, 5.6f, 0.06f, 0.13f, 0.19f, 0.39f, 0.85f, 0.20f, true, 0.9f, 0.075f);
        SpawnBurst("Death Embers", position, 10, new Color(1f, 0.66f, 0.32f, 1f),
            0.8f, 2.2f, 0.045f, 0.09f, 0.35f, 0.68f, 0.22f, 0.26f, false, 0.25f, 0.35f);
        SpawnBurst("Death Core", position, 3, new Color(1f, 0.82f, 0.58f, 1f),
            0.1f, 0.35f, 0.42f, 0.58f, 0.07f, 0.12f, 0f, 0.05f, false, 0.5f, 0.2f);
        SpawnFlashLight("Death Flash", position + Vector3.up * 0.2f, new Color(1f, 0.38f, 0.2f, 1f), 14f, 4.5f, 0.13f);
    }

    public static void PlayPickupBurst(Vector3 position, Color color)
    {
        EnsureInitialized();
        Color bright = Color.Lerp(color, Color.white, 0.4f);
        bright.a = 1f;
        // soft collectible sparkles: no stretch, no point-light explosion; readable as a pickup, not a kill
        SpawnBurst("Pickup Shimmer", position + Vector3.up * 0.18f, 10, bright,
            0.8f, 2.1f, 0.045f, 0.10f, 0.18f, 0.34f, -0.03f, 0.22f, false, 0.25f, 0.2f);
        SpawnBurst("Pickup Core", position + Vector3.up * 0.18f, 2, color,
            0.05f, 0.2f, 0.28f, 0.4f, 0.14f, 0.22f, 0f, 0.04f, false, 0.5f, 0.1f);
    }

    private static void SpawnBurst(
        string name, Vector3 position, int count, Color color,
        float minSpeed, float maxSpeed, float minSize, float maxSize,
        float minLife, float maxLife, float gravity, float radius,
        bool stretched, float stretchLength, float stretchVelocity)
    {
        if (_sparkMaterial == null || count <= 0)
        {
            return;
        }

        GameObject go = new GameObject(name);
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.08f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = Mathf.Max(4, count * 2);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = Mathf.Max(0.01f, radius);
        shape.radiusThickness = 1f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 0.55f),
                new GradientColorKey(new Color(0.8f, 0.8f, 0.8f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.75f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0.15f)));

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        renderer.lengthScale = Mathf.Max(0.2f, stretchLength);
        renderer.velocityScale = Mathf.Clamp01(stretchVelocity);
        renderer.maxParticleSize = 1f;
        renderer.sortingFudge = 0f;
        renderer.sharedMaterial = _sparkMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        Object.Destroy(go, maxLife + 0.4f);
    }

    private static void SpawnFlashLight(string name, Vector3 position, Color color, float intensity, float range, float lifetime)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
        var fade = go.AddComponent<ElectrobastionFadeLight>();
        fade.peakIntensity = intensity;
        fade.lifetime = Mathf.Max(0.03f, lifetime);
    }
}
