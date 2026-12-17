using UnityEngine;

namespace Moiip.Lab5
{
    /// <summary>Простой объект-«кубик» для замера пула и Instantiate/Destroy.</summary>
    public class PooledCube : MonoBehaviour, IPoolable
    {
        public int SpawnCount { get; private set; }

        public void OnSpawn()
        {
            SpawnCount++;
        }

        public void OnDespawn()
        {
            // Сброс состояния объекта перед возвратом в пул.
        }
    }
}
