using UnityEngine;
using KorNokta.Surus;
using KorNokta.AynaReplay;

public class BehaviorScoreManager : MonoBehaviour
{
    [Header("Takip Edilecek Objeler")]
    public AracHareketi truckMovement;
    public AracHareketi cyclistMovement;

    [Header("Hız Sınırı Ayarları (km/s)")]
    public float truckSpeedLimitKmh = 30f;
    public float cyclistSpeedLimitKmh = 20f;
    public int speedPenaltyPoints = 5;
    public float speedPenaltyCooldown = 3f;

    [Header("Puan Tabanı ve Geçme Barajı")]
    public int startingScore = 60; // Her rol 60 taban puanla baþlar
    public int passingScoreThreshold = 75;

    [Header("Kamyon Sürücüsü Değerlendirmesi (0-100)")]
    public int truckScore = 0;
    public int truckSpeedViolations = 0;
    public bool truckCrashOccurred = false;
    public string truckCrashReason = "";

    [Header("Bisikletli Değerlendirmesi (0-100)")]
    public int cyclistScore = 0;
    public int cyclistSpeedViolations = 0;
    public bool cyclistCrashOccurred = false;
    public string cyclistCrashReason = "";

    [Header("Anlık Durum (Sadece Okuma)")]
    public bool isTruckRole = true;
    public float currentActiveSpeedKmh;

    private float lastSpeedPenaltyTime = -Mathf.Infinity;
    private bool isTrackingActive;
    public bool IsTracking => isTrackingActive;


    public void ResetAllScores()
    {
        truckScore = startingScore;
        truckSpeedViolations = 0;
        truckCrashOccurred = false;
        truckCrashReason = "";

        cyclistScore = startingScore;
        cyclistSpeedViolations = 0;
        cyclistCrashOccurred = false;
        cyclistCrashReason = "";
    }

    // Seçili rol için deðerlendirmeyi baþlatýr
    public void StartTrackingForRole(bool asTruck, bool resetRoleScore = true)
    {
        isTruckRole = asTruck;

        if (resetRoleScore)
        {
            if (isTruckRole)
            {
                truckScore = startingScore;
                truckSpeedViolations = 0;
                truckCrashOccurred = false;
                truckCrashReason = "";
            }
            else
            {
                cyclistScore = startingScore;
                cyclistSpeedViolations = 0;
                cyclistCrashOccurred = false;
                cyclistCrashReason = "";
            }
        }

        lastSpeedPenaltyTime = -Mathf.Infinity;
        isTrackingActive = true;

        Debug.Log($"[BAŞLADI] {(isTruckRole ? "Kamyon Sürücüsü" : "Bisikletli")} değerlendirmesi başladı (Başlangıç Puanı: {startingScore}/100).");
    }
    public void StopTracking()
    {
        isTrackingActive = false;
    }

    private void Update()
    {
        if (!isTrackingActive)
            return;

        CheckSpeedLimit();
    }

    private void CheckSpeedLimit()
    {
        AracHareketi activeVehicle = isTruckRole ? truckMovement : cyclistMovement;
        float activeLimit = isTruckRole ? truckSpeedLimitKmh : cyclistSpeedLimitKmh;

        if (activeVehicle == null)
            return;

        currentActiveSpeedKmh = activeVehicle.HizKmh;

        if (currentActiveSpeedKmh > activeLimit)
        {
            if (Time.time - lastSpeedPenaltyTime >= speedPenaltyCooldown)
            {
                lastSpeedPenaltyTime = Time.time;

                if (isTruckRole)
                {
                    truckSpeedViolations++;
                    ApplyPenalty(speedPenaltyPoints, $"Kamyon hız sınırı aşıldı ({currentActiveSpeedKmh:F1} km/s)");
                }
                else
                {
                    cyclistSpeedViolations++;
                    ApplyPenalty(speedPenaltyPoints, $"Bisikletli hız sınırı aşıldı ({currentActiveSpeedKmh:F1} km/s)");
                }
            }
        }
    }

    public void AddPoints(int points, string reason)
    {
        if (!isTrackingActive)
            return;

        if (isTruckRole)
        {
            if (truckCrashOccurred) return;
            truckScore = Mathf.Clamp(truckScore + points, 0, 100);
            Debug.Log($"[KAMYON PUAN] {reason}: +{points} | Kamyon Puanı: {truckScore}/100");
        }
        else
        {
            if (cyclistCrashOccurred) return;
            cyclistScore = Mathf.Clamp(cyclistScore + points, 0, 100);
            Debug.Log($"[BİSİKLETLİ PUAN] {reason}: +{points} | Bisikletli Puanı: {cyclistScore}/100");
        }
    }

    public void ApplyPenalty(int points, string reason)
    {
        if (!isTrackingActive)
            return;

        if (isTruckRole)
        {
            if (truckCrashOccurred) return;
            truckScore = Mathf.Clamp(truckScore - points, 0, 100);
            Debug.Log($"[KAMYON CEZA] {reason}: -{points} | Kamyon Puanı: {truckScore}/100");
        }
        else
        {
            if (cyclistCrashOccurred) return;
            cyclistScore = Mathf.Clamp(cyclistScore - points, 0, 100);
            Debug.Log($"[BİSİKLETLİ CEZA] {reason}: -{points} | Bisikletli Puanı: {cyclistScore}/100");
        }
    }

 
    public void RegisterCrash(string reason)
    {
        if (isTruckRole)
        {
            if (truckCrashOccurred) return;
            truckCrashOccurred = true;
            truckCrashReason = reason;
            truckScore = 0;
            Debug.Log($"[KAMYON KAZA] Başarısız: {reason}");
        }
        else
        {
            if (cyclistCrashOccurred) return;
            cyclistCrashOccurred = true;
            cyclistCrashReason = reason;
            cyclistScore = 0;
            Debug.Log($"[BİSİKLETLİ KAZA] Başarısız: {reason}");
        }

        StopTracking();
    }

    //2.kiþiden eklendi
    private void OnEnable()
    {
        CrashReplayManager.OnCrash += HandleCrash;
    }

    private void OnDisable()
    {
        CrashReplayManager.OnCrash -= HandleCrash;
    }

    private void HandleCrash(CrashInfo info)
    {
        if (info == null)
            return;

        string reason;
        if (info.type == "Door")
        {
            reason = "Açılan araç kapısına çarpıldı";
        }
        else if (info.type == "Obstacle")
        {
            reason = GetObstacleCrashReason(info.hitObject);
        }
        else
        {
            string otherName = isTruckRole ? "Bisikletli" : "Kamyon";
            reason = $"{otherName} ile çarpışma ({info.speedKmh:F0} km/s)";
        }

        RegisterCrash(reason);
    }

    private string GetObstacleCrashReason(Collider hitObject)
    {
        if (hitObject == null)
            return "Engele çarpıldı";

        Transform t = hitObject.transform;
        for (int i = 0; i < 6 && t != null; i++)
        {
            if (t.name.IndexOf("Ucgen_Reflektor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "Üçgen reflektöre çarpıldı";
            if (t.name.IndexOf("Arizali", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "Yolda kalan araca çarpıldı";
            t = t.parent;
        }

        return $"{hitObject.name} engeline çarpıldı";
    }

    // Rol bazlı Geçti / Kaldı kontrolleri
    public bool IsTruckPassed()
    {
        return !truckCrashOccurred && truckScore >= passingScoreThreshold;
    }

    public bool IsCyclistPassed()
    {
        return !cyclistCrashOccurred && cyclistScore >= passingScoreThreshold;
    }

    public void FinishEvaluation()
    {
        StopTracking();

        Debug.Log("========== NİHAİ PERFORMANS KARNESİ ==========");
        Debug.Log($"KAMYON SÜRÜCÜSÜ : {truckScore}/100 | Durum: {(IsTruckPassed() ? "BAŞARILI" : "BAŞARISIZ")} (Hız İhlali: {truckSpeedViolations})");
        Debug.Log($"BİSİKLETLİ      : {cyclistScore}/100 | Durum: {(IsCyclistPassed() ? "BAŞARILI" : "BAŞARISIZ")} (Hız İhlali: {cyclistSpeedViolations})");
        Debug.Log("==============================================");
    }

}