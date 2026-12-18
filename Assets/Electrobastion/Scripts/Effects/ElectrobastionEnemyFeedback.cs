using UnityEngine;

/// <summary>
/// Drives the enemy's emission flash when it takes a hit, without creating per-enemy material instances.
/// Attached automatically by ElectrobastionEnemyController for every spawned enemy.
/// </summary>
[DisallowMultipleComponent]
public sealed class ElectrobastionEnemyFeedback : MonoBehaviour
{
    [SerializeField] private Color baseEmissionColor = new Color(4.2f, 0.45f, 0.25f, 1f);
    [SerializeField] private Color hitEmissionColor = new Color(9f, 2.6f, 0.75f, 1f);
    [SerializeField] private float flashDecay = 9f;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _block;
    private float _flash;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        _block = new MaterialPropertyBlock();
    }

    public void Flash(float strength = 1f)
    {
        _flash = Mathf.Max(_flash, Mathf.Clamp01(strength));
        Apply();
    }

    private void Update()
    {
        if (_flash <= 0f)
        {
            return;
        }

        _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * Mathf.Max(0.1f, flashDecay));
        Apply();
    }

    private void Apply()
    {
        if (_renderers == null || _block == null)
        {
            return;
        }

        _block.SetColor("_EmissionColor", Color.Lerp(baseEmissionColor, hitEmissionColor, _flash));
        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_EmissionColor"))
            {
                continue;
            }

            r.SetPropertyBlock(_block);
        }
    }
}
