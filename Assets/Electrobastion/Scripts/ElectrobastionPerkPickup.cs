using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider))]
public sealed class ElectrobastionPerkPickup : MonoBehaviour
{
    [Header("References")]
    public Camera worldCamera;
    public ElectrobastionCanvasUIController uiController;
    public RectTransform uiDragTemplate;

    [Header("Raycast")]
    public LayerMask raycastLayers = Physics.DefaultRaycastLayers;
    public float maxRaycastDistance = 1000f;

    [Header("Perk Identity")]
    public string perkId = "perk1";
    public string perkDisplayName = "Perk 1";
    public int perkTier = 1;

    private Collider _collider;
    private bool _collected;
    private bool _hovering;

    private Vector3 _returnPosition;
    private Quaternion _returnRotation;
    private Vector3 _returnScale;

    private void Awake()
    {
        _collider = GetComponent<Collider>();

        CacheReturnTransform();
        ResolveReferences();
    }

    private void Update()
    {
        if (_collected)
        {
            ClearHover();
            return;
        }

        UpdateHover();

        if (TryGetPointerPressed(out Vector2 pointerPosition, out int pointerId))
        {
            if (IsPointerOnThisPickup(pointerPosition))
            {
                TryStartDrag(pointerPosition, pointerId);
            }
        }
    }

    private void TryStartDrag(Vector2 pointerPosition, int pointerId)
    {
        ResolveReferences();

        Camera camera = GetWorldCamera();
        if (uiController == null || camera == null || uiDragTemplate == null)
        {
            Debug.LogWarning($"{nameof(ElectrobastionPerkPickup)} on {name}: missing UI Controller, World Camera, or UI Drag Template.");
            return;
        }

        // IMPORTANT:
        // Cache the position at the exact moment the player picks it up.
        // This prevents spawned perks from snapping back to their old above-ground spawn point.
        CacheReturnTransform();

        Vector2 perkScreenPosition = camera.WorldToScreenPoint(transform.position);

        bool dragStarted = TryBeginScenePerkDrag(
            perkScreenPosition,
            pointerPosition,
            pointerId,
            true);

        if (!dragStarted)
        {
            return;
        }

        _collected = true;
        ClearHover();
        Color burstColor = perkId == "perk2"
            ? new Color(0.12f, 0.75f, 1f, 1f)
            : new Color(1f, 0.42f, 0.12f, 1f);
        ElectrobastionVfx.PlayPickupBurst(transform.position, burstColor);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        ClearHover();
    }

    private void OnDestroy()
    {
        ClearHover();
    }

    private void UpdateHover()
    {
        ResolveReferences();

        if (uiController != null && !uiController.AllowsBastionShooting)
        {
            ClearHover();
            return;
        }

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            ClearHover();
            return;
        }

        if (!TryGetPointerPosition(out Vector2 pointerPosition))
        {
            ClearHover();
            return;
        }

        bool hovering = IsPointerOnThisPickup(pointerPosition);
        if (!hovering)
        {
            ClearHover();
            return;
        }

        if (uiController != null)
        {
            uiController.ShowWorldPerkTooltip(
                this,
                perkId,
                perkDisplayName,
                perkTier,
                GetTooltipScreenPosition());
        }

        _hovering = true;
    }

    private void ClearHover()
    {
        if (!_hovering)
        {
            return;
        }

        if (uiController != null)
        {
            uiController.HideWorldPerkTooltip(this);
        }

        _hovering = false;
    }

    private void CacheReturnTransform()
    {
        _returnPosition = transform.position;
        _returnRotation = transform.rotation;
        _returnScale = transform.localScale;
    }

    private bool TryBeginScenePerkDrag(
        Vector2 perkScreenPosition,
        Vector2 pointerScreenPosition,
        int pointerId,
        bool followPointer)
    {
        return uiController.BeginScenePerkDrag(
            perkScreenPosition,
            pointerScreenPosition,
            pointerId,
            uiDragTemplate,
            this,
            perkId,
            perkDisplayName,
            perkTier,
            followPointer);
    }

    public void RestoreAfterFailedPerkDrag()
    {
        transform.position = _returnPosition;
        transform.rotation = _returnRotation;
        transform.localScale = _returnScale;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        _collected = false;
        gameObject.SetActive(true);
    }

    private bool IsPointerOnThisPickup(Vector2 screenPosition)
    {
        Camera camera = GetWorldCamera();
        if (camera == null || _collider == null)
        {
            return false;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxRaycastDistance,
            raycastLayers,
            QueryTriggerInteraction.Collide))
        {
            return false;
        }

        return hit.collider == _collider || hit.collider.transform.IsChildOf(transform);
    }

    private Camera GetWorldCamera()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        return worldCamera;
    }

    private Vector2 GetTooltipScreenPosition()
    {
        Camera camera = GetWorldCamera();
        if (camera == null)
        {
            return Vector2.zero;
        }

        Bounds bounds = _collider == null ? new Bounds(transform.position, Vector3.one) : _collider.bounds;
        Vector3 worldPosition = bounds.center + Vector3.up * (bounds.extents.y + 0.35f);
        return camera.WorldToScreenPoint(worldPosition);
    }

    private void ResolveReferences()
    {
        if (uiController == null)
        {
            uiController = FindAnyObjectByType<ElectrobastionCanvasUIController>(FindObjectsInactive.Include);
        }

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (uiDragTemplate == null && uiController != null)
        {
            if (perkId == "perk1")
            {
                uiDragTemplate = uiController.perk1DragTemplate;
            }
            else if (perkId == "perk2")
            {
                uiDragTemplate = uiController.perk2DragTemplate;
            }
        }
    }

    private static bool TryGetPointerPressed(out Vector2 screenPosition, out int pointerId)
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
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
        if (Input.GetMouseButtonDown(0))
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

    private static bool TryGetPointerPosition(out Vector2 screenPosition)
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        screenPosition = Input.mousePosition;
        return true;
#else
        screenPosition = default;
        return false;
#endif
    }
}
