
using UnityEngine;
using System.Collections.Generic;

public enum BlindSpotType
{
    Front,
    Rear,
    Left,
    Right
}

public class BlindSpotZone : MonoBehaviour
{
    [Header("Kör Nokta Bilgisi")]
    public BlindSpotType zoneType;

    private HashSet<Collider> detectedObjects =
        new HashSet<Collider>();

    private BlindSpotManager manager;

    private void Start()
    {
        manager = FindFirstObjectByType<BlindSpotManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Cyclist"))
            return;

        detectedObjects.Add(other);

        UpdateStatus();

        Debug.Log(zoneType + " kör noktasýna bisikletli girdi!");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Cyclist"))
            return;

        detectedObjects.Remove(other);

        UpdateStatus();

        Debug.Log(zoneType + " kör noktasýndan bisikletli çýktý!");
    }

    private void UpdateStatus()
    {
        if (manager != null)
        {
            manager.UpdateZoneStatus(
                zoneType,
                detectedObjects.Count > 0
            );
        }
    }
}


