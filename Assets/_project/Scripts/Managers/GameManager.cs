using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    /// <summary>
    /// Checks whether the Escape key was released this frame.
    /// </summary>
    bool ShouldQuitGame()
    {
        return Keyboard.current != null && Keyboard.current.escapeKey.wasReleasedThisFrame;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    /// <summary>
    /// Keeps the Android screen awake and confines and hides the cursor when the scene starts.
    /// </summary>
    void Start()
    {
        if (Application.platform == RuntimePlatform.Android)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
    }

    // Update is called once per frame
    /// <summary>
    /// Checks the quit shortcut each frame.
    /// </summary>
    void Update()
    {
        if (ShouldQuitGame())
        {
            QuitGame();
        }
    }

    /// <summary>
    /// Stops Play Mode in the Unity Editor or quits the built application.
    /// </summary>
    void QuitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            //todo handle WebGL
            Application.Quit();
        #endif
    }
}
