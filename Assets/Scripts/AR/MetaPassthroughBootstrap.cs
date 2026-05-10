using UnityEngine;

public class MetaPassthroughBootstrap : MonoBehaviour
{
    [Header("Meta Components")]
    [SerializeField] private OVRManager ovrManager;
    [SerializeField] private OVRPassthroughLayer passthroughLayer;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private void Awake()
    {
        FindRequiredComponents();
        EnablePassthrough();
    }

    private void Start()
    {
        FindRequiredComponents();
        EnablePassthrough();
    }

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

        // In this Meta SDK version, isInsightPassthroughEnabled is an instance field/property.
        ovrManager.isInsightPassthroughEnabled = true;

        passthroughLayer.enabled = true;
        passthroughLayer.textureOpacity = 1f;
        passthroughLayer.edgeRenderingEnabled = false;

        if (showDebugLogs)
        {
            Debug.Log("Meta passthrough enabled using OVRManager and OVRPassthroughLayer.");
        }
    }
}