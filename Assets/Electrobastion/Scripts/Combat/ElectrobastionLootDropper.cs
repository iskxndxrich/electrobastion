using UnityEngine;

public sealed class ElectrobastionLootDropper : MonoBehaviour
{
    [Header("Loot Prefabs")]
    public GameObject energyBottlePrefab;
    public GameObject perk1Prefab;
    public GameObject perk2Prefab;

    [Header("Drop Chances")]
    [Range(0f, 1f)] public float energyBottleChance = 1f;
    [Range(0f, 1f)] public float perkDropChance = 0.2f;

    [Header("Drop Position")]
    public LayerMask groundLayers = Physics.DefaultRaycastLayers;
    public float groundRaycastHeight = 10f;
    public float groundRaycastDistance = 30f;

    public float energyBottleGroundOffset = 0.5f;
    public float perkGroundOffset = 0.324f;

    public float randomHorizontalOffset = 0.75f;

    [Header("Layers")]
    public string lootLayerName = "Loot";

    public void DropLoot(Vector3 enemyPosition)
    {
        if (energyBottlePrefab != null && Random.value <= energyBottleChance)
        {
            Vector3 energyPosition = GetGroundDropPosition(
                enemyPosition + RandomHorizontalOffset(),
                energyBottleGroundOffset);
            SpawnEnergyBottle(energyBottlePrefab, energyPosition);
        }

        if (Random.value <= perkDropChance)
        {
            GameObject perkPrefab = Random.value < 0.5f ? perk1Prefab : perk2Prefab;

            if (perkPrefab != null)
            {
                Vector3 perkPosition = GetGroundDropPosition(
                    enemyPosition + RandomHorizontalOffset(),
                    perkGroundOffset);
                SpawnPerk(perkPrefab, perkPosition);
            }
        }
    }

    private Vector3 RandomHorizontalOffset()
    {
        Vector2 random = Random.insideUnitCircle * randomHorizontalOffset;
        return new Vector3(random.x, 0f, random.y);
    }

    private Vector3 GetGroundDropPosition(Vector3 approximatePosition, float yOffset)
    {
        // Loot always rests on the arena floor. Do not let a turret, an existing pickup,
        // or the dying enemy's collider become the surface that a cube or canister lands on.
        Transform ground = GameObject.Find("Ground")?.transform;
        if (ground != null)
        {
            Vector3 floorOrigin = ground.position;
            Vector3 flat = approximatePosition - floorOrigin;
            flat.y = 0f;
            const float arenaDropRadius = 18f;
            if (flat.sqrMagnitude > arenaDropRadius * arenaDropRadius)
            {
                flat = flat.normalized * arenaDropRadius;
            }

            return floorOrigin + flat + Vector3.up * yOffset;
        }

        Vector3 rayStart = approximatePosition + Vector3.up * groundRaycastHeight;

        if (Physics.Raycast(
            rayStart,
            Vector3.down,
            out RaycastHit hit,
            groundRaycastDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * yOffset;
        }

        return approximatePosition + Vector3.up * yOffset;
    }
    private void SpawnEnergyBottle(GameObject prefab, Vector3 position)
    {
        GameObject spawned = Instantiate(prefab, position, prefab.transform.rotation);
        ApplyLootLayer(spawned);

        Collider spawnedCollider = spawned.GetComponent<Collider>();
        if (spawnedCollider == null)
        {
            spawned.AddComponent<BoxCollider>();
        }

        Rigidbody rb = spawned.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Destroy(rb);
        }
    }

    private void ConfigureSpawnedPerkPickup(GameObject spawned)
    {
        ElectrobastionPerkPickup pickup = spawned.GetComponent<ElectrobastionPerkPickup>();
        if (pickup == null)
        {
            pickup = spawned.AddComponent<ElectrobastionPerkPickup>();
        }

        ElectrobastionCanvasUIController uiController =
            FindAnyObjectByType<ElectrobastionCanvasUIController>(FindObjectsInactive.Include);

        if (uiController == null)
        {
            return;
        }

        pickup.uiController = uiController;
        pickup.worldCamera = Camera.main;

        if (pickup.perkId == "perk1")
        {
            pickup.uiDragTemplate = uiController.perk1DragTemplate;
        }
        else if (pickup.perkId == "perk2")
        {
            pickup.uiDragTemplate = uiController.perk2DragTemplate;
        }
    }

    private void SpawnPerk(GameObject prefab, Vector3 position)
    {
        GameObject spawned = Instantiate(prefab, position, prefab.transform.rotation);
        ConfigureSpawnedPerkPickup(spawned);

        ApplyLootLayer(spawned);

        Collider spawnedCollider = spawned.GetComponent<Collider>();
        if (spawnedCollider == null)
        {
            spawned.AddComponent<BoxCollider>();
        }

        // Perks are grounded pickup cubes, not simulated bodies. Their visual bottom rests
        // on the raycast ground point; adding gravity or spin made them clip and tumble.
        Rigidbody rb = spawned.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Destroy(rb);
        }
    }

    private void ApplyLootLayer(GameObject root)
    {
        int lootLayer = LayerMask.NameToLayer(lootLayerName);

        if (lootLayer < 0)
        {
            return;
        }

        SetLayerRecursively(root, lootLayer);
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        if (target == null)
        {
            return;
        }

        target.layer = layer;

        for (int i = 0; i < target.transform.childCount; i++)
        {
            SetLayerRecursively(target.transform.GetChild(i).gameObject, layer);
        }
    }

    public static void ClearGroundLoot()
    {
        ElectrobastionEnergyPickup[] energyPickups =
            FindObjectsByType<ElectrobastionEnergyPickup>(FindObjectsInactive.Exclude);

        foreach (ElectrobastionEnergyPickup pickup in energyPickups)
        {
            if (pickup != null)
            {
                Destroy(pickup.gameObject);
            }
        }

        ElectrobastionPerkPickup[] perkPickups =
            FindObjectsByType<ElectrobastionPerkPickup>(FindObjectsInactive.Exclude);

        foreach (ElectrobastionPerkPickup pickup in perkPickups)
        {
            if (pickup != null)
            {
                Destroy(pickup.gameObject);
            }
        }
    }
}
