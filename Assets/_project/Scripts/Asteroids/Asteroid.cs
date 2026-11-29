using UnityEngine;

public class Asteroid : MonoBehaviour, IDamageable
{

    [SerializeField] private FracturedAsteroid _fracturedAsteroidPrefab;
    [SerializeField] private Detonator _explosionPrefab;
    
    private Transform _transform;

    /// <summary>
    /// Caches the asteroid transform for fracture effects.
    /// </summary>
    private void Awake()
    {
        _transform = transform;
    }

    /// <summary>
    /// Triggers the fracture and explosion at the supplied damage location.
    /// </summary>
    /// <param name="damage">The amount of damage supplied by the caller. The asteroid currently fractures on any hit.</param>
    /// <param name="hitPosition">The world-space location at which to play the damage effect.</param>
    public void TakeDamage(int damage, Vector3 hitPosition)
    {
        FractureAsteroid(hitPosition);
    }

    /// <summary>
    /// Spawns the configured fragments and explosion, then destroys the intact asteroid.
    /// </summary>
    private void FractureAsteroid(Vector3 hitPosition)
    {
        if (_fracturedAsteroidPrefab != null)
        {
            Instantiate(_fracturedAsteroidPrefab, _transform.position, _transform.rotation);
        }
        
        TryPlayExplosion(hitPosition);

        Destroy(gameObject);
    }

    /// <summary>
    /// Instantiates the configured Detonator effect and uses local particles and close-range audio for anchored impacts.
    /// </summary>
    /// <param name="hitPosition">The effect's world-space origin.</param>
    /// <param name="anchor">An optional parent that moves with the floating origin.</param>
    /// <returns>True if an explosion prefab was configured and instantiated.</returns>
    public bool TryPlayExplosion(Vector3 hitPosition, Transform anchor = null)
    {
        if (_explosionPrefab == null) return false;

        Detonator effect = Instantiate(_explosionPrefab, hitPosition, Quaternion.identity, anchor);
        if (anchor != null)
        {
            // Local particles stay with the impact when the floating origin moves.
            effect.useWorldSpace = false;
            effect.size *= 2.5f;
            if (effect.TryGetComponent(out DetonatorForce force)) force.on = false;
            if (effect.TryGetComponent(out DetonatorHeatwave heatwave)) heatwave.on = false;
            // Use the close-range clip even if Cinemachine has not applied the crash cut yet.
            if (effect.TryGetComponent(out DetonatorSound sound) && sound.nearSounds?.Length > 0)
                sound.distanceThreshold = float.PositiveInfinity;
        }
        return true;
    }
}
