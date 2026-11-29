using UnityEngine;

public class FracturedAsteroid : MonoBehaviour
{
   [SerializeField] [Range(1f, 60f)] private float _duration = 30f;
   
    /// <summary>
    /// Schedules the fractured asteroid object for destruction after its configured lifetime.
    /// </summary>
    private void OnEnable()
    {
        Destroy(gameObject, _duration);
    }
}