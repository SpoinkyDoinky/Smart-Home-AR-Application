using UnityEngine;

/// <summary>
/// Enables Meta Quest passthrough at runtime using the Meta/Oculus SDK components.
/// 
/// This allows the Unity scene to render virtual UI and sensor markers over the
/// real-world camera feed, which is essential for the mixed reality version of
/// the application.
/// </summary>
public class MetaPassthroughBootstrap : MonoBehaviour
{
    [Header("Meta Components")]
    [SerializeField] private OVRManager ovrManager;
    [SerializeField] private OVRPassthroughLayer passthroughLayer;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private void Awake()
    {
        // Run early so passthrough is configured before the scene fully starts.
        FindRequiredComponents();
        EnablePassthrough();
    }

    private void Start()
    {
        // Run again in Start as a safety check, because Meta SDK components can
        // sometimes initialise after Awake depending on scene/component order.
        FindRequiredComponents();
        EnablePassthrough();
    }

    /// <summary>
    /// Finds the required Meta SDK components in the scene if they have not
    /// been manually assigned in the Inspector.
    /// </summary>
    private void FindRequiredComponents()
    {
        if (ovrManager == null)
        {
            ovrManager = FindAnyObjectByType<OVRManager>();
        }

        if (passthroughLayer == null)
        {
            passthroughLayer = FindAnyObjectByType<OVRPassthroughLayer>();
        }
    }

    /// <summary>
    /// Enables the Quest passthrough feed and configures the passthrough layer
    /// so the real-world view appears behind the application's virtual objects.
    /// </summary>
    private void EnablePassthrough()
    {
        if (ovrManager == null)
        {
            Debug.LogWarning("No OVRManager found. Passthrough cannot be enabled.");
            return;
        }

        if (passthroughLayer == null)
        {
            Debug.LogWarning("No OVRPassthroughLayer found. Passthrough cannot be displayed.");
            return;
        }

        // In this Meta SDK version, isInsightPassthroughEnabled is an instance
        // field/property on OVRManager rather than a static property.
        ovrManager.isInsightPassthroughEnabled = true;

        // Enable the passthrough layer and make it fully visible.
        passthroughLayer.enabled = true;
        passthroughLayer.textureOpacity = 1f;

        // Edge rendering is disabled to keep the view closer to the real room
        // rather than adding artificial outlines.
        passthroughLayer.edgeRenderingEnabled = false;

        if (showDebugLogs)
        {
            Debug.Log("Meta passthrough enabled using OVRManager and OVRPassthroughLayer.");
        }
    }
}