using System.Collections.Generic;
using UnityEngine;

public sealed class ElectrobastionRoundController : MonoBehaviour
{
    private static ElectrobastionRoundController _active;

    [Header("References")]
    public Transform playerOrBastion;
    public ElectrobastionCanvasUIController uiController;

    [Header("Enemy Spawning")]
    public GameObject enemyPrefab;

    [Tooltip("Base duration for wave 1.")]
    public float roundDuration = 45f;

    [Tooltip("Base spawn interval for wave 1.")]
    public float spawnInterval = 2.5f;

    public float spawnDistanceFromPlayer = 18f;
    public float spawnHeightAboveGround = 0.5f;
    public LayerMask groundLayers = Physics.DefaultRaycastLayers;

    [Header("Wave Difficulty Scaling")]
    public float roundDurationIncreasePerWave = 5f;
    public float maxRoundDuration = 120f;
    public float spawnIntervalDecreasePerWave = 0.15f;
    public float minSpawnInterval = 0.6f;

    [Header("Round State")]
    public bool startRoundOnPlay = false;

    private readonly HashSet<ElectrobastionEnemyController> _aliveEnemies = new();

    private int _currentWave = 1;
    private float _currentRoundDuration;
    private float _currentSpawnInterval;

    private float _roundEndTime;
    private float _nextSpawnTime;
    private bool _roundActive;
    private bool _spawningFinished;

    private void Awake()
    {
        _active = this;
    }

    private void Start()
    {
        if (uiController == null)
        {
            uiController = FindAnyObjectByType<ElectrobastionCanvasUIController>(FindObjectsInactive.Include);
        }

        if (startRoundOnPlay)
        {
            StartRound(1);
        }
    }

    private void OnDestroy()
    {
        if (_active == this)
        {
            _active = null;
        }
    }

    private void Update()
    {
        if (!_roundActive)
        {
            return;
        }

        if (!_spawningFinished && Time.time < _roundEndTime && Time.time >= _nextSpawnTime)
        {
            SpawnEnemy();
            _nextSpawnTime = Time.time + Mathf.Max(0.05f, _currentSpawnInterval);
        }

        if (!_spawningFinished && Time.time >= _roundEndTime)
        {
            _spawningFinished = true;
        }

        if (_spawningFinished && _aliveEnemies.Count == 0)
        {
            WinRound();
        }
    }

    public void StartRound()
    {
        StartRound(_currentWave);
    }

    public void StartRound(int wave)
    {
        _currentWave = Mathf.Max(1, wave);
        ApplyWaveDifficulty();

        _aliveEnemies.Clear();
        _roundActive = true;
        _spawningFinished = false;

        _roundEndTime = Time.time + Mathf.Max(1f, _currentRoundDuration);
        _nextSpawnTime = Time.time;
    }

    private void ApplyWaveDifficulty()
    {
        int waveSteps = Mathf.Max(0, _currentWave - 1);

        _currentRoundDuration = Mathf.Min(
            maxRoundDuration,
            roundDuration + waveSteps * roundDurationIncreasePerWave
        );

        _currentSpawnInterval = Mathf.Max(
            minSpawnInterval,
            spawnInterval - waveSteps * spawnIntervalDecreasePerWave
        );
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null || playerOrBastion == null)
        {
            return;
        }

        Vector3 spawnPosition = GetSpawnPosition();
        GameObject enemyObject = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);

        ElectrobastionEnemyController enemy = enemyObject.GetComponent<ElectrobastionEnemyController>();
        if (enemy == null)
        {
            enemy = enemyObject.AddComponent<ElectrobastionEnemyController>();
        }

        enemy.Initialize(playerOrBastion);
        _aliveEnemies.Add(enemy);
    }

    private Vector3 GetSpawnPosition()
    {
        Vector2 direction2D = Random.insideUnitCircle.normalized;
        if (direction2D.sqrMagnitude <= 0.001f)
        {
            direction2D = Vector2.right;
        }

        Vector3 position =
            playerOrBastion.position +
            new Vector3(direction2D.x, 0f, direction2D.y) * spawnDistanceFromPlayer;

        Vector3 rayStart = position + Vector3.up * 40f;
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 100f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * spawnHeightAboveGround;
        }

        return position + Vector3.up * spawnHeightAboveGround;
    }

    private void WinRound()
    {
        _roundActive = false;
        _spawningFinished = true;

        if (uiController != null)
        {
            uiController.CompleteWave();
        }
        else
        {
            Debug.Log("Раунд окончен.");
        }
    }

    public static void StartActiveRoundForWave(int wave)
    {
        if (_active == null)
        {
            return;
        }

        _active.StartRound(wave);
    }

    public static void StopActiveRoundAndClearEnemies()
    {
        if (_active == null)
        {
            return;
        }

        _active._roundActive = false;
        _active._spawningFinished = true;

        ElectrobastionEnemyController[] enemies =
            FindObjectsByType<ElectrobastionEnemyController>(FindObjectsInactive.Exclude);

        foreach (ElectrobastionEnemyController enemy in enemies)
        {
            if (enemy != null)
            {
                Destroy(enemy.gameObject);
            }
        }

        _active._aliveEnemies.Clear();
    }

    public static void NotifyEnemyKilled(ElectrobastionEnemyController enemy)
    {
        if (_active != null && enemy != null)
        {
            _active._aliveEnemies.Remove(enemy);
        }
    }

    public static void NotifyEnemyRemoved(ElectrobastionEnemyController enemy)
    {
        if (_active != null && enemy != null)
        {
            _active._aliveEnemies.Remove(enemy);
        }
    }
}
