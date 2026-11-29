using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
Camera _cam;

    /// <summary>
    /// Matches the object's world rotation to the main camera at the end of the frame.
    /// </summary>
    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;
        transform.rotation = _cam.transform.rotation;
    }
}
