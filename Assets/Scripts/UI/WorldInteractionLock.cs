using UnityEngine;

/// <summary>
/// Global lock used to prevent world-space interactions while modal UI is open.
/// 
/// For example, when the sensor selection panel is open, the user should not
/// accidentally select placed sensors or movement handles behind the UI.
/// 
/// Other scripts can check WorldInteractionLock.IsWorldInteractionBlocked before
/// responding to XR ray interactions.
/// </summary>
public class WorldInteractionLock : MonoBehaviour
{
    /// <summary>
    /// True when world interactions should be ignored.
    /// </summary>
    public static bool IsWorldInteractionBlocked { get; private set; }

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private void OnEnable()
    {
        // When this object/panel becomes active, block world interactions.
        SetBlocked(true, showDebugLogs);
    }

    private void OnDisable()
    {
        // When this object/panel becomes inactive, allow world interactions again.
        SetBlocked(false, showDebugLogs);
    }

    /// <summary>
    /// Allows other scripts to manually enable or disable the world interaction lock.
    /// </summary>
    public static void SetBlocked(bool blocked)
    {
        SetBlocked(blocked, true);
    }

    /// <summary>
    /// Internal helper that optionally logs when the interaction lock changes.
    /// </summary>
    private static void SetBlocked(bool blocked, bool logMessage)
    {
        IsWorldInteractionBlocked = blocked;

        if (!logMessage)
        {
            return;
        }

        Debug.Log(blocked
            ? "World interactions BLOCKED by modal UI."
            : "World interactions UNBLOCKED.");
    }
}