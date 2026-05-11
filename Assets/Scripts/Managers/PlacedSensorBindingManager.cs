using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Manages saved placed sensor bindings.
/// 
/// This class is responsible for:
/// - loading saved marker-to-sensor bindings
/// - saving binding changes to persistent storage
/// - spawning placed sensor objects into the scene
/// - updating or removing saved placed sensor records
/// 
/// This keeps spatial placement data separate from SensorData. SensorData stores
/// the sensor values, while PlacedSensorBinding stores where that sensor has been
/// positioned in the mixed reality scene.
/// </summary>
public class PlacedSensorBindingManager : MonoBehaviour
{
    public static PlacedSensorBindingManager Instance { get; private set; }

    [Header("Saved Bindings")]
    [SerializeField] private List<PlacedSensorBinding> bindings = new List<PlacedSensorBinding>();

    [Header("Spawning")]
    [SerializeField] private GameObject placedSensorPrefab;
    [SerializeField] private Transform placedSensorParent;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    /// <summary>
    /// Read-only access to the saved bindings.
    /// Other classes can read the list, but changes should go through this manager.
    /// </summary>
    public IReadOnlyList<PlacedSensorBinding> Bindings => bindings;

    /// <summary>
    /// Main save location used at runtime.
    /// 
    /// persistentDataPath is used because it works for saved user data on builds,
    /// including Android/Quest.
    /// </summary>
    private string FilePath =>
        Path.Combine(Application.persistentDataPath, "placedBindings.json");

    /// <summary>
    /// Optional fallback path for older/default binding data.
    /// 
    /// This allows a starter placedBindings.json file to be included in
    /// StreamingAssets if required.
    /// </summary>
    private string LegacyStreamingAssetsFilePath =>
        Path.Combine(Application.streamingAssetsPath, "placedBindings.json");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        LoadBindings();
    }

    private void Start()
    {
        // Spawn any bindings that were loaded from disk when the scene starts.
        SpawnSavedBindings();
    }

    /// <summary>
    /// Loads saved placed sensor bindings from persistent storage.
    /// 
    /// If no persistent save exists, the manager checks for a legacy/default file
    /// in StreamingAssets. If neither exists, it creates an empty save file.
    /// </summary>
    private void LoadBindings()
    {
        bindings = new List<PlacedSensorBinding>();

        string pathToLoad = FilePath;

        if (!File.Exists(pathToLoad) && File.Exists(LegacyStreamingAssetsFilePath))
        {
            pathToLoad = LegacyStreamingAssetsFilePath;
        }

        if (!File.Exists(pathToLoad))
        {
            SaveBindings();

            if (showDebugLogs)
            {
                Debug.Log("No placed sensor bindings found. Created empty bindings file.");
            }

            return;
        }

        try
        {
            string json = File.ReadAllText(pathToLoad);

            PlacedSensorBindingList loadedData =
                JsonUtility.FromJson<PlacedSensorBindingList>(json);

            if (loadedData != null && loadedData.bindings != null)
            {
                bindings = loadedData.bindings;
            }

            if (showDebugLogs)
            {
                Debug.Log($"Loaded {bindings.Count} placed sensor bindings.");
            }
        }
        catch (System.Exception exception)
        {
            bindings = new List<PlacedSensorBinding>();

            Debug.LogWarning($"Failed to load placed sensor bindings: {exception.Message}");
        }
    }

    /// <summary>
    /// Saves the current placed sensor bindings to persistent storage.
    /// </summary>
    public void SaveBindings()
    {
        try
        {
            string directory = Path.GetDirectoryName(FilePath);

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            PlacedSensorBindingList data = new PlacedSensorBindingList
            {
                bindings = bindings
            };

            string json = JsonUtility.ToJson(data, true);

            File.WriteAllText(FilePath, json);

            if (showDebugLogs)
            {
                Debug.Log($"Saved {bindings.Count} placed sensor bindings to persistent data.");
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Failed to save placed sensor bindings: {exception.Message}");
        }
    }

    /// <summary>
    /// Adds a new placed sensor binding, saves it, and spawns the placed sensor object.
    /// </summary>
    public void AddBinding(PlacedSensorBinding binding)
    {
        if (binding == null)
        {
            Debug.LogWarning("Cannot add null placed sensor binding.");
            return;
        }

        if (string.IsNullOrWhiteSpace(binding.placementId))
        {
            binding.placementId = System.Guid.NewGuid().ToString();
        }

        bindings.Add(binding);

        SaveBindings();
        SpawnBinding(binding);

        if (showDebugLogs)
        {
            Debug.Log($"Added placed sensor binding. Sensor ID: {binding.sensorId}");
        }
    }

    /// <summary>
    /// Removes a placed sensor binding by its placement ID.
    /// 
    /// The placement ID identifies a specific placed marker instance, not just
    /// the sensor itself.
    /// </summary>
    public void RemoveBinding(string placementId)
    {
        if (string.IsNullOrWhiteSpace(placementId))
        {
            Debug.LogWarning("Cannot remove binding because placementId is empty.");
            return;
        }

        int removedCount = bindings.RemoveAll(
            binding => binding.placementId == placementId
        );

        if (removedCount > 0)
        {
            SaveBindings();

            if (showDebugLogs)
            {
                Debug.Log($"Removed placed sensor binding: {placementId}");
            }
        }
        else
        {
            Debug.LogWarning($"Could not find binding to remove: {placementId}");
        }
    }

    /// <summary>
    /// Updates the saved world position for an existing placed sensor binding.
    /// 
    /// This is used when the user moves a placed marker and presses save.
    /// </summary>
    public void UpdateBindingPosition(string placementId, Vector3 newPosition)
    {
        if (string.IsNullOrWhiteSpace(placementId))
        {
            Debug.LogWarning("Cannot update binding because placementId is empty.");
            return;
        }

        PlacedSensorBinding binding = bindings.Find(
            item => item.placementId == placementId
        );

        if (binding == null)
        {
            Debug.LogWarning($"Could not find binding to update: {placementId}");
            return;
        }

        binding.posX = newPosition.x;
        binding.posY = newPosition.y;
        binding.posZ = newPosition.z;

        SaveBindings();

        if (showDebugLogs)
        {
            Debug.Log($"Updated marker position for binding: {placementId}");
        }
    }

    /// <summary>
    /// Spawns all saved placed sensor bindings into the scene.
    /// </summary>
    public void SpawnSavedBindings()
    {
        foreach (PlacedSensorBinding binding in bindings)
        {
            SpawnBinding(binding);
        }
    }

    /// <summary>
    /// Clears currently spawned placed sensor objects and respawns them from the
    /// saved binding list.
    /// </summary>
    public void RespawnPlacedSensors()
    {
        ClearSpawnedPlacedSensors();
        SpawnSavedBindings();
    }

    /// <summary>
    /// Removes all spawned placed sensor objects under the configured parent.
    /// </summary>
    private void ClearSpawnedPlacedSensors()
    {
        if (placedSensorParent == null)
        {
            return;
        }

        for (int i = placedSensorParent.childCount - 1; i >= 0; i--)
        {
            Destroy(placedSensorParent.GetChild(i).gameObject);
        }
    }

    /// <summary>
    /// Instantiates a placed sensor prefab for a saved binding and initialises
    /// it with the binding data.
    /// </summary>
    private PlacedSensorObject SpawnBinding(PlacedSensorBinding binding)
    {
        if (binding == null)
        {
            Debug.LogWarning("Cannot spawn null placed sensor binding.");
            return null;
        }

        if (placedSensorPrefab == null)
        {
            Debug.LogError("Placed sensor prefab is not assigned.");
            return null;
        }

        GameObject placedObject = Instantiate(
            placedSensorPrefab,
            binding.GetWorldPosition(),
            Quaternion.identity,
            placedSensorParent
        );

        PlacedSensorObject placedSensorObject =
            placedObject.GetComponent<PlacedSensorObject>();

        if (placedSensorObject != null)
        {
            placedSensorObject.Initialise(binding);
        }
        else
        {
            Debug.LogWarning("Placed sensor prefab is missing PlacedSensorObject component.");
        }

        return placedSensorObject;
    }
}