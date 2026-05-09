using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Collider))]
public class PlacedSensorObject : MonoBehaviour
{
    [Header("Binding Data")]
    [SerializeField] private string placementId;
    [SerializeField] private string sensorId;

    private AxisDragHandle[] dragHandles;
    private Vector3 originalPosition;
    private bool isMoveModeActive;

    private XRSimpleInteractable xrInteractable;

    public string PlacementId => placementId;
    public string SensorId => sensorId;
    public bool IsMoveModeActive => isMoveModeActive;

    private void Awake()
    {
        dragHandles = GetComponentsInChildren<AxisDragHandle>(true);

        foreach (AxisDragHandle handle in dragHandles)
        {
            handle.SetTarget(transform);
            handle.SetVisible(false);
        }

        xrInteractable = GetComponent<XRSimpleInteractable>();

        if (xrInteractable == null)
        {
            xrInteractable = gameObject.AddComponent<XRSimpleInteractable>();
        }

        xrInteractable.selectEntered.AddListener(OnXRSelected);
    }

    private void OnDestroy()
    {
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnXRSelected);
        }
    }

    public void Initialise(PlacedSensorBinding binding)
    {
        if (binding == null)
        {
            Debug.LogWarning("Tried to initialise placed sensor object with a null binding.");
            return;
        }

        placementId = binding.placementId;
        sensorId = binding.sensorId;

        transform.position = new Vector3(binding.posX, binding.posY, binding.posZ);

        SensorData sensor = GetLinkedSensor();

        if (sensor != null)
        {
            gameObject.name = $"Placed_{sensor.sensorName}";
        }
        else
        {
            gameObject.name = $"Placed_UnlinkedSensor_{sensorId}";
        }
    }

    private void OnMouseDown()
    {
        OpenSensorPanel();
    }

    private void OnXRSelected(SelectEnterEventArgs args)
    {
        OpenSensorPanel();
    }

    private void OpenSensorPanel()
    {
        if (isMoveModeActive)
            return;

        SensorData sensor = GetLinkedSensor();

        if (sensor == null)
        {
            Debug.LogWarning($"No sensor found for placed marker with sensor id: {sensorId}");
            return;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowSensorPanel(sensor, this);
        }
        else
        {
            Debug.LogWarning("UIManager instance not found.");
        }
    }

    private SensorData GetLinkedSensor()
    {
        if (SensorManager.Instance == null)
            return null;

        return SensorManager.Instance.GetSensorById(sensorId);
    }

    public void BeginMoveMode()
    {
        originalPosition = transform.position;
        isMoveModeActive = true;

        foreach (AxisDragHandle handle in dragHandles)
        {
            handle.SetTarget(transform);
            handle.SetVisible(true);
        }
    }

    public void SaveMove()
    {
        isMoveModeActive = false;

        foreach (AxisDragHandle handle in dragHandles)
        {
            handle.SetVisible(false);
        }

        SavePositionToBindingManager();
    }

    public void CancelMove()
    {
        transform.position = originalPosition;
        isMoveModeActive = false;

        foreach (AxisDragHandle handle in dragHandles)
        {
            handle.SetVisible(false);
        }
    }

    public void DeleteMarker()
    {
        RemoveBindingFromManager();
        Destroy(gameObject);
    }

    private void SavePositionToBindingManager()
    {
        if (PlacedSensorBindingManager.Instance == null)
        {
            Debug.LogWarning("PlacedSensorBindingManager instance not found. Position was not saved.");
            return;
        }

        object manager = PlacedSensorBindingManager.Instance;
        Vector3 position = transform.position;

        if (TryCallSaveMethod(manager, position))
            return;

        if (TryUpdateBindingList(manager, position))
        {
            TryCallGeneralSaveMethod(manager);
            return;
        }

        Debug.LogWarning("Could not find a compatible method/list to save moved marker position.");
    }

    private bool TryCallSaveMethod(object manager, Vector3 position)
    {
        string[] methodNames =
        {
            "UpdateBindingPosition",
            "UpdateBindingWorldPosition",
            "UpdatePlacedSensorPosition",
            "SaveBindingPosition"
        };

        foreach (string methodName in methodNames)
        {
            MethodInfo method = manager.GetType().GetMethod(methodName);

            if (method == null)
                continue;

            ParameterInfo[] parameters = method.GetParameters();

            if (parameters.Length == 2 &&
                parameters[0].ParameterType == typeof(string) &&
                parameters[1].ParameterType == typeof(Vector3))
            {
                method.Invoke(manager, new object[] { placementId, position });
                return true;
            }

            if (parameters.Length == 4 &&
                parameters[0].ParameterType == typeof(string) &&
                parameters[1].ParameterType == typeof(float) &&
                parameters[2].ParameterType == typeof(float) &&
                parameters[3].ParameterType == typeof(float))
            {
                method.Invoke(manager, new object[] { placementId, position.x, position.y, position.z });
                return true;
            }
        }

        return false;
    }

    private bool TryUpdateBindingList(object manager, Vector3 position)
    {
        object bindingsObject = GetMemberValue(manager, "Bindings") ??
                                GetMemberValue(manager, "bindings");

        if (bindingsObject is not IList bindings)
            return false;

        foreach (object binding in bindings)
        {
            string foundPlacementId = GetStringMemberValue(binding, "placementId");

            if (foundPlacementId != placementId)
                continue;

            SetFloatMemberValue(binding, "posX", position.x);
            SetFloatMemberValue(binding, "posY", position.y);
            SetFloatMemberValue(binding, "posZ", position.z);

            return true;
        }

        return false;
    }

    private void RemoveBindingFromManager()
    {
        if (PlacedSensorBindingManager.Instance == null)
        {
            Debug.LogWarning("PlacedSensorBindingManager instance not found. Marker object will still be deleted.");
            return;
        }

        object manager = PlacedSensorBindingManager.Instance;

        if (TryCallRemoveMethod(manager))
            return;

        if (TryRemoveFromBindingList(manager))
        {
            TryCallGeneralSaveMethod(manager);
            return;
        }

        Debug.LogWarning("Could not find a compatible method/list to remove marker binding.");
    }

    private bool TryCallRemoveMethod(object manager)
    {
        string[] methodNames =
        {
            "RemoveBinding",
            "DeleteBinding",
            "RemovePlacedSensorBinding",
            "DeletePlacedSensorBinding"
        };

        foreach (string methodName in methodNames)
        {
            MethodInfo method = manager.GetType().GetMethod(methodName);

            if (method == null)
                continue;

            ParameterInfo[] parameters = method.GetParameters();

            if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
            {
                method.Invoke(manager, new object[] { placementId });
                return true;
            }
        }

        return false;
    }

    private bool TryRemoveFromBindingList(object manager)
    {
        object bindingsObject = GetMemberValue(manager, "Bindings") ??
                                GetMemberValue(manager, "bindings");

        if (bindingsObject is not IList bindings)
            return false;

        for (int i = bindings.Count - 1; i >= 0; i--)
        {
            object binding = bindings[i];
            string foundPlacementId = GetStringMemberValue(binding, "placementId");

            if (foundPlacementId == placementId)
            {
                bindings.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    private void TryCallGeneralSaveMethod(object manager)
    {
        string[] methodNames =
        {
            "SaveBindings",
            "Save",
            "SaveToFile",
            "SavePlacedSensorBindings"
        };

        foreach (string methodName in methodNames)
        {
            MethodInfo method = manager.GetType().GetMethod(methodName);

            if (method == null)
                continue;

            if (method.GetParameters().Length == 0)
            {
                method.Invoke(manager, null);
                return;
            }
        }
    }

    private object GetMemberValue(object source, string memberName)
    {
        if (source == null)
            return null;

        FieldInfo field = source.GetType().GetField(
            memberName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (field != null)
            return field.GetValue(source);

        PropertyInfo property = source.GetType().GetProperty(
            memberName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        return property?.GetValue(source);
    }

    private string GetStringMemberValue(object source, string memberName)
    {
        object value = GetMemberValue(source, memberName);
        return value as string;
    }

    private void SetFloatMemberValue(object source, string memberName, float value)
    {
        FieldInfo field = source.GetType().GetField(
            memberName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (field != null)
        {
            field.SetValue(source, value);
            return;
        }

        PropertyInfo property = source.GetType().GetProperty(
            memberName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (property != null && property.CanWrite)
        {
            property.SetValue(source, value);
        }
    }
}