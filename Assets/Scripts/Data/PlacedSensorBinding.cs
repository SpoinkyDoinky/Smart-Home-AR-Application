using System;
using UnityEngine;

/// <summary>
/// Stores the persistent relationship between a placed marker in the scene and
/// the sensor data it represents.
/// 
/// This is deliberately separate from SensorData. SensorData describes the
/// sensor itself, while PlacedSensorBinding describes where that sensor has
/// been positioned in the mixed reality environment.
/// </summary>
[Serializable]
public class PlacedSensorBinding
{
    // Unique ID for this placed marker instance.
    // This allows the app to update or delete a specific placed marker later.
    public string placementId;

    // ID of the sensor this placed marker is linked to.
    // This should match a SensorData.sensorId value.
    public string sensorId;

    // Optional user-friendly label for the placed marker.
    public string customLabel;

    // Future support for spatial/persistent anchors.
    // The current prototype mainly uses saved world positions, but these fields
    // allow anchor-based placement to be added later without changing the data model.
    public bool usesAnchor;
    public string anchorId;

    // Saved world position of the placed marker.
    // These are stored as separate floats so Unity's JsonUtility can serialise them reliably.
    public float posX;
    public float posY;
    public float posZ;

    /// <summary>
    /// Converts the saved float position values back into a Unity Vector3.
    /// </summary>
    public Vector3 GetWorldPosition()
    {
        return new Vector3(posX, posY, posZ);
    }
}