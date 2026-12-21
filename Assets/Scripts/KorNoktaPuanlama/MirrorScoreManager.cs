using UnityEngine;

public class MirrorScoreManager : MonoBehaviour
{
    [Header("Merkezi Puan Yöneticisi")]
    public BehaviorScoreManager behaviorScoreManager;

    [Header("Kontrol Puanları ve Süresi")]
    public int checkPoints = 10;      // Her düzenli ayna veya omuz kontrolü +10 puan
    public float checkCooldown = 2f; // Aynı yöne tekrar bakış için bekleme süresi (sn)

    [Header("Kontrol Durumları (Sadece Okuma)")]
    public bool leftChecked;
    public bool rightChecked;
    public int totalScore;
    public int leftCheckCount;       // bu sürüşte puan kazandıran kontrol sayısı (karne için)
    public int rightCheckCount;

    private float lastLeftCheck = -Mathf.Infinity;
    private float lastRightCheck = -Mathf.Infinity;

    /// <summary>Yeni sürüş başlarken sayaçları sıfırlar.</summary>
    public void ResetChecks()
    {
        totalScore = 0;
        leftCheckCount = rightCheckCount = 0;
        leftChecked = rightChecked = false;
        lastLeftCheck = lastRightCheck = -Mathf.Infinity;
    }

    private void Start()
    {
        if (behaviorScoreManager == null)
            behaviorScoreManager = FindFirstObjectByType<BehaviorScoreManager>();
    }

    // Kamyon Sürücüsü: Sağ ve Sol Ayna Kontrolü
    public void RegisterMirrorCheck(bool isLeft)
    {
        float currentTime = Time.time;

        if (isLeft)
        {
            leftChecked = true;

            if (currentTime - lastLeftCheck >= checkCooldown)
            {
                totalScore += checkPoints;
                lastLeftCheck = currentTime;

                if (behaviorScoreManager != null)
                {
                    if (behaviorScoreManager.IsTracking) leftCheckCount++;
                    behaviorScoreManager.AddPoints(checkPoints, "Sol ayna kontrolü");
                }
            }
        }
        else
        {
            rightChecked = true;

            if (currentTime - lastRightCheck >= checkCooldown)
            {
                totalScore += checkPoints;
                lastRightCheck = currentTime;

                if (behaviorScoreManager != null)
                {
                    if (behaviorScoreManager.IsTracking) rightCheckCount++;
                    behaviorScoreManager.AddPoints(checkPoints, "Sağ ayna kontrolü");
                }
            }
        }
    }

    // Bisikletli: Sağ ve Sol Omuz Üstü Bakış (Shoulder Check)
    public void RegisterShoulderCheck(bool isLeft)
    {
        float currentTime = Time.time;

        if (isLeft)
        {
            leftChecked = true;

            if (currentTime - lastLeftCheck >= checkCooldown)
            {
                totalScore += checkPoints;
                lastLeftCheck = currentTime;

                if (behaviorScoreManager != null)
                {
                    if (behaviorScoreManager.IsTracking) leftCheckCount++;
                    behaviorScoreManager.AddPoints(checkPoints, "Bisikletli sol omuz kontrolü");
                }
            }
        }
        else
        {
            rightChecked = true;

            if (currentTime - lastRightCheck >= checkCooldown)
            {
                totalScore += checkPoints;
                lastRightCheck = currentTime;

                if (behaviorScoreManager != null)
                {
                    if (behaviorScoreManager.IsTracking) rightCheckCount++;
                    behaviorScoreManager.AddPoints(checkPoints, "Bisikletli sağ omuz kontrolü");
                }
            }
        }
    }
}