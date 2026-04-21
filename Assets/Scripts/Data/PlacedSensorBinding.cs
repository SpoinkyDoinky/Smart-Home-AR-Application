using System;
using UnityEngine;

[Serializable]
public class PlacedSensorBinding
{
    public string placementId;
    public string sensorId;
    public string customLabel;

    public bool usesAnchor;
    public string anchorId;

    public float posX;
    public float posY;
    public float posZ;

    public Vector3 GetWorldPosition()
    {
        return new Vector3(posX, posY, posZ);
    }
}