using System;
using UnityEngine;

[Serializable]
public class SensorData
{
    public string id;
    public string sensorName;
    public string sensorType;
    public string unit;
    public float currentValue;
    public string locationName;

    // Fallback position for desktop testing / non-anchor mode
    public float posX;
    public float posY;
    public float posZ;

    // Anchor-related metadata for future Quest persistent anchor support
    public bool usesAnchor;
    public string anchorId;

    public Vector3 GetWorldPosition()
    {
        return new Vector3(posX, posY, posZ);
    }
}