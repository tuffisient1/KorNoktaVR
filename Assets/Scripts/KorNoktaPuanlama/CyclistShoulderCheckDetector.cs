using UnityEngine;

public class CyclistShoulderCheckDetector : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Bisikletin ana gövdesi veya XR Origin kökü (ileri yön referansý için)")]
    public Transform cyclistBody;
    public MirrorScoreManager scoreManager;

    [Header("Rol Durumu")]
    public bool isCyclistMode = false; // Bisikletli moduna geçildiðinde true yapýlmalý

    [Header("Omuz Üstü Bakýþ (Shoulder Check) Ayarlarý")]
    [Tooltip("Baþýn gövdeye göre en az kaç derece dönmesi gerektiði (Örn: 50 derece)")]
    public float requiredTurnAngle = 50f;
    [Tooltip("Yanlýþlýkla anlýk titremeleri önlemek için minimum bakýþ süresi")]
    public float requiredHoldDuration = 0.25f;

    [Header("Anlýk Durum (Sadece Okuma)")]
    public float currentYawAngle;
    public bool isCheckingLeft;
    public bool isCheckingRight;

    private float leftTimer;
    private float rightTimer;
    private bool leftTriggered;
    private bool rightTriggered;

    void Start()
    {
        if (scoreManager == null)
            scoreManager = FindFirstObjectByType<MirrorScoreManager>();

        if (cyclistBody == null && transform.parent != null)
            cyclistBody = transform.parent;
    }

    void Update()
    {
        // Sadece Main Camera, Bisikletli objesinin alt objesi olduðunda omuz kontrolü yap
        if (cyclistBody == null || !transform.IsChildOf(cyclistBody))
            return;

        if (!isCyclistMode || scoreManager == null || cyclistBody == null)
            return;

        // Sadece yatay düzlemdeki bakýþ ve gövde yönlerini (yukarý/aþaðý bakýþý yoksay)
        Vector3 bodyForward = Vector3.ProjectOnPlane(cyclistBody.forward, Vector3.up).normalized;
        Vector3 headForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        if (bodyForward.sqrMagnitude < 0.001f || headForward.sqrMagnitude < 0.001f)
            return;

        // Sola dönüþler negatif (-), saða dönüþler pozitif (+) açý verir 
        currentYawAngle = Vector3.SignedAngle(bodyForward, headForward, Vector3.up);

        // SOL OMUZ KONTROLÜ
        if (currentYawAngle <= -requiredTurnAngle)
        {
            isCheckingLeft = true;
            leftTimer += Time.deltaTime;

            if (leftTimer >= requiredHoldDuration && !leftTriggered)
            {
                leftTriggered = true;
                scoreManager.RegisterShoulderCheck(true);
            }
        }
        else
        {
            isCheckingLeft = false;
            leftTimer = 0f;
            leftTriggered = false;
        }

        // SAÐ OMUZ KONTROLÜ
        if (currentYawAngle >= requiredTurnAngle)
        {
            isCheckingRight = true;
            rightTimer += Time.deltaTime;

            if (rightTimer >= requiredHoldDuration && !rightTriggered)
            {
                rightTriggered = true;
                scoreManager.RegisterShoulderCheck(false);
            }
        }
        else
        {
            isCheckingRight = false;
            rightTimer = 0f;
            rightTriggered = false;
        }
    }
}