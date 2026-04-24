using UnityEngine;

public class PlacementManager : MonoBehaviour
{
    public static PlacementManager Instance { get; private set; }

    [SerializeField] private GameObject placeableMarkerPrefab;

    private GameObject currentMarkerObject;
    private PlaceableMarker currentMarker;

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
    }

    public void CreateMarker()
    {
        if (currentMarkerObject != null)
            return;

        Vector3 spawnPosition = Camera.main.transform.position + Camera.main.transform.forward * 2f;
        currentMarkerObject = Instantiate(placeableMarkerPrefab, spawnPosition, Quaternion.identity);
        currentMarker = currentMarkerObject.GetComponent<PlaceableMarker>();
    }

    public void ConfirmPlacement()
    {
        if (currentMarker == null)
            return;

        currentMarker.ConfirmPlacement();
        UIManager.Instance.ShowSensorSelectionPanel(currentMarker.transform.position);
    }

    public void ClearCurrentMarker()
    {
        if (currentMarkerObject != null)
        {
            Destroy(currentMarkerObject);
        }

        currentMarkerObject = null;
        currentMarker = null;
    }
}