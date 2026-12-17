using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class ElectrobastionProjectile : MonoBehaviour
{
    private Vector3 _direction;
    private float _speed = 18f;
    private float _destroyAt;
    private int _damage = 1;
    private bool _initialized;

    public void Initialize(Vector3 direction, float speed, float lifetime, int damage)
    {
        _direction = direction.sqrMagnitude <= 0.001f ? transform.forward : direction.normalized;
        _speed = speed;
        _damage = Mathf.Max(1, damage);
        _destroyAt = Time.time + Mathf.Max(0.05f, lifetime);
        _initialized = true;

        Collider ownCollider = GetComponent<Collider>();
        ownCollider.isTrigger = true;
    }

    private void Awake()
    {
        Collider ownCollider = GetComponent<Collider>();
        ownCollider.isTrigger = true;
    }

    private void Update()
    {
        if (!_initialized)
        {
            Initialize(transform.forward, _speed, 4f, _damage);
        }

        transform.position += _direction * _speed * Time.deltaTime;

        if (Time.time >= _destroyAt)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        ElectrobastionEnemyController enemy = other.GetComponentInParent<ElectrobastionEnemyController>();
        if (enemy == null || enemy.IsDead)
        {
            return;
        }

        enemy.TakeDamage(_damage);
        Destroy(gameObject);
    }
}
