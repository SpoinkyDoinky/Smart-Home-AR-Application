using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PlacedSensorBindingManager : MonoBehaviour
{
    public static PlacedSensorBindingManager Instance { get; private set; }

    [SerializeField] private List<PlacedSensorBinding> bindings = new();

    [Header("Spawning")]
    [SerializeField] private GameObject placedSensorPrefab;
    [SerializeField] private Transform placedSensorParent;

    public IReadOnlyList<PlacedSensorBinding> Bindings => bindings;

    private string FilePath => Path.Combine(Application.streamingAssetsPath, "placedBindings.json");

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        LoadBindings();
    }

    private void Start()
    {
        SpawnSavedBindings();
    }

    private void LoadBindings()
    {
        if (!File.Exists(FilePath))
        {
            bindings = new List<PlacedSensorBinding>();
            SaveBindings();
            return;
        }

        string json = File.ReadAllText(FilePath);
        PlacedSensorBindingList loadedData = JsonUtility.FromJson<PlacedSensorBindingList>(json);

        if (loadedData != null && loadedData.bindings != null)
        {
            bindings = loadedData.bindings;
            Debug.Log($"Loaded {bindings.Count} placed sensor bindings.");
        }
        else
        {
            bindings = new List<PlacedSensorBinding>();
            Debug.LogWarning("No valid placed bindings found.");
        }
    }

    private void SpawnSavedBindings()
    {
        foreach (PlacedSensorBinding binding in bindings)
        {
            SpawnBinding(binding);
        }
    }

    public void AddBinding(PlacedSensorBinding binding)
    {
        bindings.Add(binding);
        SaveBindings();
        SpawnBinding(binding);
    }

    private void SpawnBinding(PlacedSensorBinding binding)
    {
        if (placedSensorPrefab == null)
        {
            Debug.LogError("Placed sensor prefab is not assigned.");
            return;
        }

        GameObject placedObject = Instantiate(
            placedSensorPrefab,
            binding.GetWorldPosition(),
            Quaternion.identity,
            placedSensorParent
        );

        PlacedSensorObject placedSensorObject = placedObject.GetComponent<PlacedSensorObject>();

        if (placedSensorObject != null)
        {
            placedSensorObject.Initialise(binding);
        }
        else
        {
            Debug.LogWarning("Placed sensor prefab is missing PlacedSensorObject component.");
        }
    }

    public void RemoveBinding(string placementId)
    {
        int removedCount = bindings.RemoveAll(binding => binding.placementId == placementId);

        if (removedCount > 0)
        {
            SaveBindings();
            Debug.Log($"Removed placed sensor binding: {placementId}");
        }
        else
        {
            Debug.LogWarning($"Could not find binding to remove: {placementId}");
        }
    }

    public void UpdateBindingPosition(string placementId, Vector3 newPosition)
    {
        PlacedSensorBinding binding = bindings.Find(item => item.placementId == placementId);

        if (binding == null)
        {
            Debug.LogWarning($"Could not find binding to update: {placementId}");
            return;
        }

        binding.posX = newPosition.x;
        binding.posY = newPosition.y;
        binding.posZ = newPosition.z;

        SaveBindings();

        Debug.Log($"Updated marker position for binding: {placementId}");
    }
    public void SaveBindings()
    {
        PlacedSensorBindingList data = new PlacedSensorBindingList
        {
            bindings = bindings
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(FilePath, json);

        Debug.Log("Saved placed sensor bindings.");
    }
}