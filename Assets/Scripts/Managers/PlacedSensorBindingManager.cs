using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PlacedSensorBindingManager : MonoBehaviour
{
    public static PlacedSensorBindingManager Instance { get; private set; }

    [SerializeField] private List<PlacedSensorBinding> bindings = new();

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
        }
        else
        {
            bindings = new List<PlacedSensorBinding>();
        }
    }

    public void AddBinding(PlacedSensorBinding binding)
    {
        bindings.Add(binding);
        SaveBindings();
    }

    public void SaveBindings()
    {
        PlacedSensorBindingList data = new PlacedSensorBindingList
        {
            bindings = bindings
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(FilePath, json);
    }
}