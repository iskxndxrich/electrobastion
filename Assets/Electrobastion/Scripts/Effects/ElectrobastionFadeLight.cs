using UnityEngine;

/// <summary>Short-lived point light flash with smooth quadratic decay.</summary>
public sealed class ElectrobastionFadeLight : MonoBehaviour
{
    public float peakIntensity = 10f;
    public float lifetime = 0.1f;

    private Light _light;
    private float _age;

    private void Awake()
    {
        _light = GetComponent<Light>();
    }

    private void Update()
    {
        _age += Time.deltaTime;
        float k = 1f - Mathf.Clamp01(_age / Mathf.Max(0.01f, lifetime));
        if (_light != null)
        {
            _light.intensity = peakIntensity * k * k;
        }

        if (_age >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
