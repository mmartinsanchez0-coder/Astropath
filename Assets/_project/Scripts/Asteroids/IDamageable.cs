using UnityEngine;

public interface IDamageable
{
    /// <summary>
    /// Handles a damage event at the specified world-space contact position.
    /// </summary>
    /// <param name="damage">The amount of damage applied by the caller.</param>
    /// <param name="hitPosition">The world-space point where the damage was applied.</param>
    public void TakeDamage(int damage, Vector3 hitPosition);
    
}