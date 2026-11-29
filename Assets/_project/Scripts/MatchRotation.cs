using UnityEngine;

public class MatchRotation : MonoBehaviour
{

    [SerializeField] Transform _target; // Start is called once before the first execution of Update after the MonoBehaviour is created
    /// <summary>
    /// Copies the target's world rotation when the target is assigned.
    /// </summary>
    void LateUpdate()
    {
        if (_target != null)
        {
            transform.rotation = _target.rotation;
        }
        
    }
}
