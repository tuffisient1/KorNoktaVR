
using UnityEngine;

public class BlindSpotManager : MonoBehaviour
{
    [Header("Kör Nokta Alanlarý")]
    public GameObject blindSpotContainer;

    [Header("Baþlangýç Modu")]
    public bool startInTrainingMode = true;

    [Header("Kör Nokta Durumlarý")]
    public bool frontOccupied;
    public bool rearOccupied;
    public bool leftOccupied;
    public bool rightOccupied;

    public void UpdateZoneStatus(
        BlindSpotType type,
        bool occupied)
    {
        switch (type)
        {
            case BlindSpotType.Front:
                frontOccupied = occupied;
                break;

            case BlindSpotType.Rear:
                rearOccupied = occupied;
                break;

            case BlindSpotType.Left:
                leftOccupied = occupied;
                break;

            case BlindSpotType.Right:
                rightOccupied = occupied;
                break;
        }

        Debug.Log(type + " bölgesi: " +
                  (occupied ? "DOLU" : "BOÞ"));
    }

    private bool isTrainingMode;

    private void Start()
    {
        SetTrainingMode(startInTrainingMode);
    }

    public void SetTrainingMode(bool training)
    {
        isTrainingMode = training;

        if (blindSpotContainer != null)
        {
            MeshRenderer[] renderers =
                blindSpotContainer.GetComponentsInChildren<MeshRenderer>(true);

            foreach (MeshRenderer renderer in renderers)
            {
                renderer.enabled = training;
            }
        }

        Debug.Log(isTrainingMode
            ? "EÐÝTÝM: Kör noktalar görünür."
            : "SINAV: Kör noktalar gizli, algýlama aktif.");
    }

    public void ToggleMode()
    {
        SetTrainingMode(!isTrainingMode);
    }
}
