using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class ElectrobastionBastionShooter : MonoBehaviour
{
    [Header("References")]
    public Transform rotateRoot;
    public Transform shootPoint;
    public GameObject projectilePrefab;
    public Camera worldCamera;
    public ElectrobastionCanvasUIController uiController;

    [Header("Aiming")]
    public LayerMask aimLayers = Physics.DefaultRaycastLayers;
    public LayerMask lootLayers;
    public float maxAimDistance = 1000f;
    public float rotationSpeed = 720f;
    public bool instantRotation = true;

    [Header("Shooting")]
    public float fireCooldown = 0.25f;
    public float projectileSpeed = 18f;
    public float projectileLifetime = 4f;
    public int projectileDamage = 1;
    public int energyCostPerShot = 1;

    [Header("Muzzle Flash")]
    public bool showMuzzleFlash = true;
    public Transform visualMuzzle;
    public Color muzzleFlashInnerColor = new(0.933f, 0.565f, 1f, 1f);
    public Color muzzleFlashOuterColor = new(0.545f, 0.259f, 1f, 0.9f);
    public float muzzleFlashSize = 0.18f;
    public int muzzleFlashBurstCount = 7;
    public float muzzleFlashLifetime = 0.095f;

    private readonly List<ElectrobastionMuzzleFlash> _muzzleFlashes = new(1);
    private float _nextFireTime;
    private Material _muzzleFlashMaterial;

    private void Awake()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (rotateRoot == null)
        {
            rotateRoot = transform;
        }

        if (shootPoint == null)
        {
            shootPoint = transform;
        }

        ResolveUiController();
    }

    private void OnDestroy()
    {
        foreach (ElectrobastionMuzzleFlash flash in _muzzleFlashes)
        {
            if (flash != null) Destroy(flash.gameObject);
        }

        if (_muzzleFlashMaterial != null)
        {
            Destroy(_muzzleFlashMaterial);
        }
    }

    private void Update()
    {
        if (ShouldBlockShooting())
        {
            return;
        }

        if (!TryGetClickPosition(out Vector2 screenPosition, out int pointerId))
        {
            return;
        }

        if (IsPointerOverUi(pointerId))
        {
            return;
        }

        if (uiController != null && !uiController.AllowsBastionShooting)
        {
            return;
        }

        if (Time.time < _nextFireTime)
        {
            return;
        }

        if (IsClickOnLoot(screenPosition))
        {
            return;
        }

        if (!TryGetAimPoint(screenPosition, out Vector3 aimPoint))
        {
            return;
        }

        TryFireAt(aimPoint);
    }

    internal bool TryFireBenchmarkShot(Vector3 aimPoint)
    {
        // The benchmark supplies a world point, not fake pointer input.
        return isActiveAndEnabled && projectilePrefab != null && !ShouldBlockShooting() &&
               uiController != null && uiController.AllowsBastionShooting &&
               Time.time >= _nextFireTime && TryFireAt(aimPoint);
    }

    private bool TryFireAt(Vector3 aimPoint)
    {
        if (uiController != null && !uiController.TrySpendEnergy(energyCostPerShot))
        {
            return false;
        }

        RotateToward(aimPoint);
        ShootAt(aimPoint);

        _nextFireTime = Time.time + Mathf.Max(0.01f, fireCooldown);
        return true;
    }

    private void ResolveUiController()
    {
        if (uiController == null)
        {
            uiController = FindAnyObjectByType<ElectrobastionCanvasUIController>(FindObjectsInactive.Include);
        }
    }

    private bool ShouldBlockShooting()
    {
        ResolveUiController();

        return uiController != null && uiController.IsBlockingBastionShooting;
    }

    private bool TryGetClickPosition(out Vector2 screenPosition, out int pointerId)
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            screenPosition = Mouse.current.position.ReadValue();
            pointerId = -1;
            return true;
        }

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    screenPosition = touch.position.ReadValue();
                    pointerId = touch.touchId.ReadValue();
                    return true;
                }
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(0))
        {
            screenPosition = Input.mousePosition;
            pointerId = -1;
            return true;
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                screenPosition = touch.position;
                pointerId = touch.fingerId;
                return true;
            }
        }
#endif

        screenPosition = default;
        pointerId = -1;
        return false;
    }

    private static bool IsPointerOverUi(int pointerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        if (pointerId < 0)
        {
            return EventSystem.current.IsPointerOverGameObject();
        }

        return EventSystem.current.IsPointerOverGameObject(pointerId);
    }

    private bool IsClickOnLoot(Vector2 screenPosition)
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (worldCamera == null)
        {
            return false;
        }

        Ray ray = worldCamera.ScreenPointToRay(screenPosition);

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxAimDistance,
            lootLayers,
            QueryTriggerInteraction.Collide))
        {
            return false;
        }

        return hit.collider.GetComponentInParent<ElectrobastionEnergyPickup>() != null ||
               hit.collider.GetComponentInParent<ElectrobastionPerkPickup>() != null;
    }

    private bool TryGetAimPoint(Vector2 screenPosition, out Vector3 aimPoint)
    {
        aimPoint = default;

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (worldCamera == null)
        {
            return false;
        }

        Ray ray = worldCamera.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxAimDistance,
            aimLayers,
            QueryTriggerInteraction.Ignore))
        {
            aimPoint = hit.point;
            return true;
        }

        Plane groundPlane = new Plane(Vector3.up, transform.position);

        if (groundPlane.Raycast(ray, out float distance))
        {
            aimPoint = ray.GetPoint(distance);
            return true;
        }

        return false;
    }

    private void RotateToward(Vector3 aimPoint)
    {
        Transform root = rotateRoot == null ? transform : rotateRoot;

        Vector3 direction = aimPoint - root.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        if (instantRotation)
        {
            root.rotation = targetRotation;
        }
        else
        {
            root.rotation = Quaternion.RotateTowards(
                root.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }

    private void ShootAt(Vector3 aimPoint)
    {
        if (projectilePrefab == null)
        {
            return;
        }

        Transform origin = shootPoint == null ? transform : shootPoint;

        Vector3 direction = aimPoint - origin.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            direction = origin.forward;
            direction.y = 0f;
        }

        direction.Normalize();

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            origin.position,
            Quaternion.LookRotation(direction, Vector3.up));

        ElectrobastionProjectile projectile = projectileObject.GetComponent<ElectrobastionProjectile>();
        if (projectile == null)
        {
            projectile = projectileObject.AddComponent<ElectrobastionProjectile>();
        }

        projectile.Initialize(direction, projectileSpeed, projectileLifetime, projectileDamage);
        PlayMuzzleFlash(visualMuzzle != null ? visualMuzzle : origin, direction);
    }

    private void PlayMuzzleFlash(Transform origin, Vector3 direction)
    {
        if (!showMuzzleFlash || origin == null)
        {
            return;
        }

        Quaternion rotation = Quaternion.LookRotation(
            direction.sqrMagnitude <= 0.001f ? origin.forward : direction, Vector3.up);
        for (int i = 0; i < _muzzleFlashes.Count; i++)
        {
            ElectrobastionMuzzleFlash available = _muzzleFlashes[i];
            if (available != null && available.gameObject.activeSelf) continue;

            if (available == null)
            {
                available = CreateMuzzleFlash();
                _muzzleFlashes[i] = available;
            }
            available.Play(origin.position, rotation);
            return;
        }

        ElectrobastionMuzzleFlash flash = CreateMuzzleFlash();
        _muzzleFlashes.Add(flash);
        flash.Play(origin.position, rotation);
    }

    private ElectrobastionMuzzleFlash CreateMuzzleFlash()
    {
        // Leave it unparented so its light does not follow later turret rotations.
        GameObject flashObject = new("Bastion Muzzle Flash");
        flashObject.SetActive(false);

        ParticleSystem particles = flashObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.08f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        float size = Mathf.Max(0.06f, muzzleFlashSize);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        main.startColor = Color.white;
        main.maxParticles = 24;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(muzzleFlashBurstCount, 1, 24))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.035f;
        shape.length = 0.35f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient gradient = new();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(muzzleFlashInnerColor, 0.22f),
                new GradientColorKey(muzzleFlashOuterColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.25f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.lengthScale = 1.1f;
        particleRenderer.velocityScale = 0.07f;
        particleRenderer.maxParticleSize = 1f;
        particleRenderer.sortingFudge = 1f;
        particleRenderer.sharedMaterial = ElectrobastionVfx.SharedSparkMaterial ?? GetMuzzleFlashMaterial();

        Light flashLight = flashObject.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = Color.Lerp(muzzleFlashInnerColor, muzzleFlashOuterColor, 0.35f);
        flashLight.range = 3.6f;
        flashLight.shadows = LightShadows.None;
        flashLight.renderMode = LightRenderMode.ForcePixel;

        ElectrobastionMuzzleFlash flash = flashObject.AddComponent<ElectrobastionMuzzleFlash>();
        flash.Initialize(particles, flashLight);
        return flash;
    }

    private Material GetMuzzleFlashMaterial()
    {
        if (_muzzleFlashMaterial != null)
        {
            return _muzzleFlashMaterial;
        }

        Shader shader =
            Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
            Shader.Find("Particles/Standard Unlit") ??
            Shader.Find("Sprites/Default");

        _muzzleFlashMaterial = new Material(shader)
        {
            name = "Runtime Bastion Muzzle Flash",
            hideFlags = HideFlags.DontSave
        };

        if (_muzzleFlashMaterial.HasProperty("_BaseColor"))
        {
            _muzzleFlashMaterial.SetColor("_BaseColor", muzzleFlashInnerColor);
        }

        if (_muzzleFlashMaterial.HasProperty("_Color"))
        {
            _muzzleFlashMaterial.SetColor("_Color", muzzleFlashInnerColor);
        }

        if (_muzzleFlashMaterial.HasProperty("_EmissionColor"))
        {
            _muzzleFlashMaterial.EnableKeyword("_EMISSION");
            _muzzleFlashMaterial.SetColor("_EmissionColor", muzzleFlashInnerColor * 3f);
        }

        return _muzzleFlashMaterial;
    }
}
