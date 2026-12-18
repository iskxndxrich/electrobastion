using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class ElectrobastionEnemyController : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 3;
    public float moveSpeed = 1.5f;
    public float stopDistance = 2.2f;

    [Header("Turret Damage")]
    public float damageAmount = 10f;
    public float damageInterval = 1f;

    [Header("Optional")]
    public Rigidbody rb;
    public ElectrobastionLootDropper lootDropper;

    private Transform _target;
    private ElectrobastionCanvasUIController _uiController;
    private ElectrobastionEnemyFeedback _feedback;
    private int _health;
    private bool _isDead;
    private float _nextDamageTime;

    public bool IsDead => _isDead;

    private void Awake()
    {
        _health = Mathf.Max(1, maxHealth);

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (lootDropper == null)
        {
            lootDropper = GetComponent<ElectrobastionLootDropper>();
        }

        _feedback = GetComponent<ElectrobastionEnemyFeedback>();
        if (_feedback == null)
        {
            _feedback = gameObject.AddComponent<ElectrobastionEnemyFeedback>();
        }
    }

    public void Initialize(Transform target)
    {
        _target = target;
        _health = Mathf.Max(1, maxHealth);
        _isDead = false;

        ResolveUiController();
    }

    private void Update()
    {
        if (_isDead || _target == null)
        {
            return;
        }

        Vector3 toTarget = _target.position - transform.position;
        toTarget.y = 0f;

        float distanceToTarget = toTarget.magnitude;

        if (distanceToTarget <= stopDistance)
        {
            DamageTurretOverTime();
            return;
        }

        Vector3 direction = toTarget.normalized;
        Vector3 movement = direction * moveSpeed * Time.deltaTime;

        if (rb != null && !rb.isKinematic)
        {
            rb.MovePosition(rb.position + movement);
        }
        else
        {
            transform.position += movement;
        }

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }

    private void DamageTurretOverTime()
    {
        ResolveUiController();

        if (_uiController == null)
        {
            return;
        }

        if (Time.time < _nextDamageTime)
        {
            return;
        }

        _uiController.DamageTower(damageAmount);
        _nextDamageTime = Time.time + Mathf.Max(0.05f, damageInterval);
    }

    private void ResolveUiController()
    {
        if (_uiController != null)
        {
            return;
        }

        _uiController = FindAnyObjectByType<ElectrobastionCanvasUIController>(FindObjectsInactive.Include);
    }

    public void TakeDamage(int amount)
    {
        if (_isDead)
        {
            return;
        }

        _health -= Mathf.Max(1, amount);

        if (_health <= 0)
        {
            Die();
            return;
        }

        _feedback?.Flash(1f);
        ElectrobastionVfx.PlayHit(transform.position + Vector3.up * 0.72f);
    }

    private void Die()
    {
        if (_isDead)
        {
            return;
        }

        _isDead = true;

        _feedback?.Flash(1f);
        ElectrobastionVfx.PlayEnemyDeath(transform.position + Vector3.up * 0.6f);

        if (lootDropper != null)
        {
            lootDropper.DropLoot(transform.position);
        }

        ElectrobastionRoundController.NotifyEnemyKilled(this);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (!_isDead)
        {
            ElectrobastionRoundController.NotifyEnemyRemoved(this);
        }
    }
}