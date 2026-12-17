using UnityEngine;

namespace Moiip.Lab2
{
    /// <summary>Снаряд демо-сцены ЛР2: летит по баллистике и по таймеру возвращается в пул.</summary>
    public class Projectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float lifetime = 3f;
        [SerializeField] private float gravity = 9.81f;

        private ObjectPool<Projectile> _pool;
        private Vector3 _velocity;
        private float _timeLeft;
        private bool _flying;

        public int ShotId { get; private set; }

        public void Launch(Vector3 velocity, ObjectPool<Projectile> pool, int shotId)
        {
            _velocity = velocity;
            _pool = pool;
            ShotId = shotId;
            _timeLeft = lifetime;
            _flying = true;
        }

        private void Update()
        {
            if (!_flying) return;

            _velocity.y -= gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            _timeLeft -= Time.deltaTime;

            if (_timeLeft <= 0f || transform.position.y < -1f)
            {
                _flying = false;
                if (_pool != null) _pool.Release(this); // возврат в пул, а не Destroy
            }
        }

        public void OnSpawn()
        {
            _flying = false;
            _velocity = Vector3.zero;
        }

        public void OnDespawn()
        {
            _flying = false;
            _pool = null;
        }
    }
}
