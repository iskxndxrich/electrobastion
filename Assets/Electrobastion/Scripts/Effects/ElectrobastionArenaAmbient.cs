using UnityEngine;

/// <summary>
/// Subtle floating energy motes around the arena (visual-only ambience).
/// Uses the shared soft-dot particle material from ElectrobastionVfx; no gameplay hooks.
/// </summary>
[DisallowMultipleComponent]
public sealed class ElectrobastionArenaAmbient : MonoBehaviour
{
    [SerializeField] private int maxParticles = 44;
    [SerializeField] private float emissionRate = 4.2f;
    [SerializeField] private float arenaRadius = 10.5f;

    private ParticleSystem _system;

    private void Start()
    {
        if (_system != null)
        {
            return;
        }

        Material material = ElectrobastionVfx.SharedSparkMaterial;
        if (material == null)
        {
            return;
        }

        GameObject go = new GameObject("Arena Ambient Motes");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.18f, 0f);

        _system = go.AddComponent<ParticleSystem>();
        _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 8f;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(8, maxParticles);
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.34f, 1f, 0.44f),
            new Color(0.20f, 0.68f, 1f, 0.36f));
        main.gravityModifier = new ParticleSystem.MinMaxCurve(-0.012f, 0.004f);

        ParticleSystem.EmissionModule emission = _system.emission;
        emission.enabled = true;
        emission.rateOverTime = Mathf.Max(0f, emissionRate);

        ParticleSystem.ShapeModule shape = _system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(2f, arenaRadius);
        shape.radiusThickness = 1f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        ParticleSystem.VelocityOverLifetimeModule velocity = _system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.NoiseModule noise = _system.noise;
        noise.enabled = true;
        noise.strength = 0.18f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.08f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        ParticleSystem.ColorOverLifetimeModule color = _system.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.22f),
                new GradientAlphaKey(0.8f, 0.68f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = material;
        renderer.maxParticleSize = 0.35f;
        renderer.sortingFudge = 2f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        _system.Play();
    }
}
