using UnityEngine;

/// <summary>
/// Simple application-level startup script.
/// 
/// This is mainly used as a lightweight sanity check to confirm that the main
/// scene has loaded and the project has started correctly.
/// </summary>
public class AppManager : MonoBehaviour
{
    private void Awake()
    {
        // Awake runs before Start and confirms that the AppManager object exists
        // in the loaded scene.
        Debug.Log("AppManager loaded.");
    }

    private void Start()
    {
        // Confirms that the scene has reached the normal Start phase.
        Debug.Log("Project started successfully.");
    }
}