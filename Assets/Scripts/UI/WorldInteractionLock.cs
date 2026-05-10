using UnityEngine;

public class WorldInteractionLock : MonoBehaviour
{
    public static bool IsWorldInteractionBlocked { get; private set; }

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private void OnEnable()
    {
        SetBlocked(true);
    }

    private void OnDisable()
    {
        SetBlocked(false);
    }

    public static void SetBlocked(bool blocked)
    {
        IsWorldInteractionBlocked = blocked;

        Debug.Log(blocked
            ? "World interactions BLOCKED by modal UI."
            : "World interactions UNBLOCKED.");
    }
}