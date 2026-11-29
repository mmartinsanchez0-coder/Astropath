using UnityEngine;

public class Managers : MonoBehaviour
{
    static Managers _instance;
    /// <summary>
    /// Keeps the first manager object alive across scenes and destroys duplicate instances.
    /// </summary>
    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(this.gameObject);
    }
}
