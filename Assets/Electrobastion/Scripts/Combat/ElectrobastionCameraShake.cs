using System.Collections;
using UnityEngine;

public sealed class ElectrobastionCameraShake : MonoBehaviour
{
    public float defaultDuration = 0.16f;
    public float defaultPositionStrength = 0.14f;
    public float defaultRotationStrength = 1.2f;
    public float frequency = 34f;

    private Vector3 _baseLocalPosition;
    private Quaternion _baseLocalRotation;
    private Coroutine _shakeRoutine;
    private bool _isShaking;

    private void Awake()
    {
        CaptureBasePose();
    }

    private void OnEnable()
    {
        if (!_isShaking)
        {
            CaptureBasePose();
        }
    }

    private void OnDisable()
    {
        if (_shakeRoutine != null)
        {
            StopCoroutine(_shakeRoutine);
            _shakeRoutine = null;
        }

        RestoreBasePose();
        _isShaking = false;
    }

    public void Shake()
    {
        Shake(defaultDuration, defaultPositionStrength, defaultRotationStrength);
    }

    public void Shake(float duration, float positionStrength, float rotationStrength)
    {
        duration = Mathf.Max(0.01f, duration);
        positionStrength = Mathf.Max(0f, positionStrength);
        rotationStrength = Mathf.Max(0f, rotationStrength);

        if (!_isShaking)
        {
            CaptureBasePose();
        }

        if (_shakeRoutine != null)
        {
            StopCoroutine(_shakeRoutine);
        }

        _shakeRoutine = StartCoroutine(ShakeRoutine(duration, positionStrength, rotationStrength));
    }

    private IEnumerator ShakeRoutine(float duration, float positionStrength, float rotationStrength)
    {
        _isShaking = true;
        float elapsed = 0f;
        float seed = Random.value * 100f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float amplitude = 1f - normalizedTime;
            float sample = seed + elapsed * Mathf.Max(1f, frequency);

            Vector3 positionNoise = new(
                SampleNoise(sample, 0.17f),
                SampleNoise(0.41f, sample),
                SampleNoise(sample, 0.83f) * 0.35f);

            Vector3 rotationNoise = new(
                SampleNoise(0.29f, sample),
                SampleNoise(sample, 0.53f),
                SampleNoise(0.71f, sample) * 0.5f);

            transform.localPosition = _baseLocalPosition + positionNoise * positionStrength * amplitude;
            transform.localRotation = _baseLocalRotation * Quaternion.Euler(rotationNoise * rotationStrength * amplitude);

            yield return null;
        }

        RestoreBasePose();
        _shakeRoutine = null;
        _isShaking = false;
    }

    private static float SampleNoise(float x, float y)
    {
        return (Mathf.PerlinNoise(x, y) - 0.5f) * 2f;
    }

    private void CaptureBasePose()
    {
        _baseLocalPosition = transform.localPosition;
        _baseLocalRotation = transform.localRotation;
    }

    private void RestoreBasePose()
    {
        transform.localPosition = _baseLocalPosition;
        transform.localRotation = _baseLocalRotation;
    }
}
