using System.Collections.Generic;
using System.IO;
using UnityEngine;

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

    public IReadOnlyList<PlacedSensorBinding> Bindings => bindings;

    private string FilePath =>
        Path.Combine(Application.persistentDataPath, "placedBindings.json");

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
        SpawnSavedBindings();
    }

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

    public void SpawnSavedBindings()
    {
        foreach (PlacedSensorBinding binding in bindings)
        {
            SpawnBinding(binding);
        }
    }

    public void RespawnPlacedSensors()
    {
        ClearSpawnedPlacedSensors();
        SpawnSavedBindings();
    }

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