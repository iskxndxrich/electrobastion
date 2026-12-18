using UnityEngine;

/// <summary>
/// Visual-only polish for collectible pickups. The gameplay root and collider stay still.
/// The energy canister uses spin, bob and wobble so it levitates; perk cubes zero those
/// fields and stay planted on the arena floor with only their emissive glow pulsing.
/// </summary>
[DisallowMultipleComponent]
public sealed class ElectrobastionPickupVisual : MonoBehaviour
{
    [Header("References")]
    public Transform visualRoot;
    public Light glowLight;

    [Header("Idle motion")]
    public float spinSpeed = 22f;
    public float bobAmplitude = 0.07f;
    public float bobFrequency = 1.6f;
    public float wobbleDegrees = 4.5f;
    public float scalePulse = 0.04f;
    public float lightPulse = 0.28f;

    [Header("Spawn pop")]
    public float spawnPopDuration = 0.28f;

    private Vector3 _restPosition;
    private Quaternion _restRotation;
    private Vector3 _restScale;
    private float _baseLightIntensity;
    private float _phase;
    private float _enabledAt;
    private bool _cached;

    private void Awake()
    {
        ResolveReferences();
        CacheRestState();
    }

    private void OnEnable()
    {
        ResolveReferences();
        CacheRestState();
        _enabledAt = Time.time;
        _phase = Mathf.Abs(GetInstanceID() % 628) * 0.01f;
    }

    private void ResolveReferences()
    {
        if (visualRoot == null)
        {
            visualRoot = transform.Find("Visual");
            if (visualRoot == null && transform.childCount > 0)
            {
                visualRoot = transform.GetChild(0);
            }
        }

        if (glowLight == null)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Light candidate = transform.GetChild(i).GetComponent<Light>();
                if (candidate != null)
                {
                    glowLight = candidate;
                    break;
                }
            }
        }
    }

    private void CacheRestState()
    {
        if (_cached || visualRoot == null)
        {
            return;
        }

        _restPosition = visualRoot.localPosition;
        _restRotation = visualRoot.localRotation;
        _restScale = visualRoot.localScale;
        if (glowLight != null)
        {
            _baseLightIntensity = glowLight.intensity;
        }

        _cached = true;
    }

    private void Update()
    {
        if (visualRoot == null)
        {
            return;
        }

        float age = Time.time - _enabledAt;
        float pop = spawnPopDuration > 0.01f ? Mathf.Clamp01(age / spawnPopDuration) : 1f;
        float popScale = Mathf.SmoothStep(0.25f, 1f, pop) + Mathf.Sin(pop * Mathf.PI) * 0.14f;

        float t = Time.time * bobFrequency + _phase;
        float bob = (Mathf.Sin(t) * 0.5f + 0.5f) * bobAmplitude;
        visualRoot.localPosition = _restPosition + Vector3.up * bob;

        float yaw = Mathf.Repeat((Time.time * spinSpeed + _phase * 20f), 360f);
        visualRoot.localRotation = _restRotation * Quaternion.Euler(
            Mathf.Sin(t * 0.7f) * wobbleDegrees,
            yaw,
            Mathf.Cos(t * 0.85f) * wobbleDegrees * 0.7f);

        float pulse01 = 0.5f + 0.5f * Mathf.Sin(t * 1.35f);
        visualRoot.localScale = _restScale * (popScale * (1f + (pulse01 - 0.5f) * scalePulse));

        if (glowLight != null)
        {
            glowLight.intensity = _baseLightIntensity * (1f + (pulse01 - 0.5f) * lightPulse);
        }
    }
}
