using UnityEngine;

namespace Moiip.Lab1
{
    /// <summary>Снаряд для PooledSpawnerDemo: движется сам и возвращается в пул по таймеру.</summary>
    public class PooledBullet : MonoBehaviour, IPoolable
    {
        [SerializeField] private float lifetime = 2f;

        private Vector3 _velocity;
        private float _despawnAt;
        private ObjectPool<PooledBullet> _ownerPool;
        private bool _launched;

        public void Launch(Vector3 velocity, ObjectPool<PooledBullet> pool)
        {
            _velocity = velocity;
            _ownerPool = pool;
            _despawnAt = Time.time + lifetime;
            _launched = true;
        }

        private void Update()
        {
            if (!_launched) return;

            transform.position += _velocity * Time.deltaTime;

            if (Time.time >= _despawnAt && _ownerPool != null)
            {
                _launched = false;
                _ownerPool.Release(this); // возврат в пул вместо Destroy
            }
        }

        public void OnSpawn()
        {
            _launched = false;
            _velocity = Vector3.zero;
        }

        public void OnDespawn()
        {
            _launched = false;
            _ownerPool = null;
        }
    }
}
