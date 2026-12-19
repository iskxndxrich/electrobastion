using UnityEngine;

internal sealed class ElectrobastionMuzzleFlash : MonoBehaviour
{
    // The old FadeLight removed the entire flash before its longer Destroy timer.
    private const float Lifetime = 0.075f;
    private const float PeakIntensity = 10f;

    private ParticleSystem _particles;
    private Light _light;
    private float _age;

    internal void Initialize(ParticleSystem particles, Light pointLight)
    {
        _particles = particles;
        _light = pointLight;
    }

    internal void Play(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        _age = 0f;
        _light.intensity = PeakIntensity;
        gameObject.SetActive(true);
        _particles.Play();
    }

    private void Update()
    {
        _age += Time.deltaTime;
        float k = 1f - Mathf.Clamp01(_age / Lifetime);
        _light.intensity = PeakIntensity * k * k;
        if (_age >= Lifetime)
        {
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }
    }
}
