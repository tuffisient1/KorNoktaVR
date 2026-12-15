using UnityEngine;

public class MirrorScoreManager : MonoBehaviour
{
    [Header("Merkezi Puan Yöneticisi")]
    public BehaviorScoreManager behaviorScoreManager;

    [Header("Kontrol Puanlarý ve Süresi")]
    public int checkPoints = 8;      // Her düzenli ayna veya omuz kontrolü +8 puan
    public float checkCooldown = 4f; // Ayný yöne tekrar bakýþ için bekleme süresi (sn)

    [Header("Kontrol Durumlarý (Sadece Okuma)")]
    public bool leftChecked;
    public bool rightChecked;
    public int totalScore;

    private float lastLeftCheck = -Mathf.Infinity;
    private float lastRightCheck = -Mathf.Infinity;

    private void Start()
    {
        if (behaviorScoreManager == null)
            behaviorScoreManager = FindFirstObjectByType<BehaviorScoreManager>();
    }

    // Kamyon Sürücüsü: Sað ve Sol Ayna Kontrolü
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
                    behaviorScoreManager.AddPoints(checkPoints, "Sol ayna kontrolü");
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
                    behaviorScoreManager.AddPoints(checkPoints, "Sað ayna kontrolü");
            }
        }
    }

    // Bisikletli: Sað ve Sol Omuz Üstü Bakýþ (Shoulder Check)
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
                    behaviorScoreManager.AddPoints(checkPoints, "Bisikletli sol omuz kontrolü");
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
                    behaviorScoreManager.AddPoints(checkPoints, "Bisikletli sað omuz kontrolü");
            }
        }
    }
}