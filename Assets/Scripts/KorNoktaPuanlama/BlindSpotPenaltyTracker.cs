using UnityEngine;

public class BlindSpotPenaltyTracker : MonoBehaviour
{
    [Header("Yöneticiler")]
    public BlindSpotManager blindSpotManager;
    public BehaviorScoreManager behaviorScoreManager;
    public ScenarioStateManager scenarioStateManager;

    [Header("Ceza Ayarlarý")]
    public float maxAllowedSeconds = 2f;   // 2 saniyeden fazla kalýnca ceza baþlar
    public float penaltyCooldown = 3f;     // Tekrar ceza kesmek için bekleme süresi
    public int penaltyPoints = 5;          // Kesilecek puan

    [Header("Hangi Rolde Ceza Kesilsin?")]
    public bool applyToCyclist = true;
    public bool applyToTruck = false;      // Ýstersen kamyon rolünde de açabilirsin

    [Header("Durum (Sadece Okuma)")]
    public float currentBlindSpotTimer = 0f;
    private float nextPenaltyTime = 0f;

    private void Update()
    {
        if (blindSpotManager == null || behaviorScoreManager == null || scenarioStateManager == null)
            return;

        // Sadece aktif deðerlendirme rolünde çalýþsýn
        bool isRoleAllowed = (behaviorScoreManager.isTruckRole && applyToTruck) ||
                             (!behaviorScoreManager.isTruckRole && applyToCyclist);

        if (!isRoleAllowed)
        {
            ResetTimer();
            return;
        }

        bool isInBlindSpot = blindSpotManager.frontOccupied ||
                             blindSpotManager.rearOccupied ||
                             blindSpotManager.leftOccupied ||
                             blindSpotManager.rightOccupied;

        if (isInBlindSpot)
        {
            currentBlindSpotTimer += Time.deltaTime;

            if (currentBlindSpotTimer >= maxAllowedSeconds && Time.time >= nextPenaltyTime)
            {
                string zoneName = GetActiveZoneName();
                behaviorScoreManager.ApplyPenalty(penaltyPoints, $"Kör noktada ({zoneName}) 2 sn'den fazla kalýndý");
                nextPenaltyTime = Time.time + penaltyCooldown;
            }
        }
        else
        {
            ResetTimer();
        }
    }

    private void ResetTimer()
    {
        currentBlindSpotTimer = 0f;
        nextPenaltyTime = 0f;
    }

    private string GetActiveZoneName()
    {
        if (blindSpotManager.rightOccupied) return "Sað";
        if (blindSpotManager.leftOccupied) return "Sol";
        if (blindSpotManager.frontOccupied) return "Ön";
        if (blindSpotManager.rearOccupied) return "Arka";
        return "Bilinmeyen";
    }
}
