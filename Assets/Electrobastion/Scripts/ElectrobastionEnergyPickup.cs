using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider))]
public sealed class ElectrobastionEnergyPickup : MonoBehaviour
{
    public Camera worldCamera;
    public ElectrobastionCanvasUIController uiController;
    public LayerMask raycastLayers = Physics.DefaultRaycastLayers;
    public float maxRaycastDistance = 1000f;
    public int energyValue = 5;

    private Collider _collider;
    private bool _collected;

    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    private Vector3 _initialScale;

    private void Awake()
    {
        _collider = GetComponent<Collider>();

        _initialPosition = transform.position;
        _initialRotation = transform.rotation;
        _initialScale = transform.localScale;

        ResolveReferences();
    }

    private void Update()
    {
        if (_collected)
        {
            return;
        }

        if (TryGetPointerPressed(out Vector2 pointerPosition, out int pointerId) && IsPointerOnThisPickup(pointerPosition))
        {
            CollectFromScreen(pointerPosition, pointerId, true);
        }
    }

    public bool CollectFromWorld()
    {
        Camera camera = GetWorldCamera();
        if (camera == null)
        {
            return false;
        }

        Vector3 screenPosition = camera.WorldToScreenPoint(transform.position);
        return CollectFromScreen(screenPosition, -1, false);
    }

    public void RestoreAfterFailedEnergyDrag()
    {
        transform.position = _initialPosition;
        transform.rotation = _initialRotation;
        transform.localScale = _initialScale;

        _collected = false;
        gameObject.SetActive(true);
    }

    private bool CollectFromScreen(Vector2 pointerPosition, int pointerId, bool followPointer)
    {
        ResolveReferences();

        Camera camera = GetWorldCamera();
        if (uiController == null || camera == null)
        {
            return false;
        }

        int amount = energyValue > 0 ? energyValue : uiController.energyBottleValue;
        Vector3 pickupScreenPosition = camera.WorldToScreenPoint(transform.position);

        bool dragStarted = uiController.BeginEnergyBottleDrag(
            pickupScreenPosition,
            pointerPosition,
            pointerId,
            amount,
            this,
            followPointer);

        if (!dragStarted)
        {
            return false;
        }

        _collected = true;
        ElectrobastionVfx.PlayPickupBurst(transform.position, new Color(0.12f, 0.68f, 1f, 1f));
        gameObject.SetActive(false);

        return true;
    }

    private bool IsPointerOnThisPickup(Vector2 screenPosition)
    {
        Camera camera = GetWorldCamera();
        if (camera == null || _collider == null)
        {
            return false;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, raycastLayers, QueryTriggerInteraction.Collide))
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
}
