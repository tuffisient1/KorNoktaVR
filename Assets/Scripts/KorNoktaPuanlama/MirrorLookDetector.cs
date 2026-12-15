
using UnityEngine;

public class MirrorLookDetector : MonoBehaviour
{
    [Header("Ayna Hedefleri")]
    public Transform leftMirrorTarget;
    public Transform rightMirrorTarget;

    [Header("Algilama Ayarlari")]
    public float detectionAngle = 22f;


    [Header("Kontrol Durumlari")]
    public bool isLookingLeft;
    public bool isLookingRight;

    private bool wasLookingLeft;
    private bool wasLookingRight;

    private MirrorScoreManager scoreManager;
    public bool isTruckDriverMode = true; // Bisikletli moduna geçince false yap
    void Start()
    {
        scoreManager = FindFirstObjectByType<MirrorScoreManager>();
    }

    void Update()
    {

        // MirrorManager sahnede ayna camlarýný hedefleri otomatik eþitlemek için MirrorManager.Instance.RightSurface / LeftSurface
        if (KorNokta.AynaReplay.MirrorManager.Instance != null)
        {
            if (KorNokta.AynaReplay.MirrorManager.Instance.LeftSurface != null)
                leftMirrorTarget = KorNokta.AynaReplay.MirrorManager.Instance.LeftSurface;

            if (KorNokta.AynaReplay.MirrorManager.Instance.RightSurface != null)
                rightMirrorTarget = KorNokta.AynaReplay.MirrorManager.Instance.RightSurface;
        }

        // Eðer Main Camera artýk Kamyon_Sistemi'nin içinde deðilse  ayna kontrolü yapma
        if (!transform.IsChildOf(leftMirrorTarget.root))
            return;

        if (!isTruckDriverMode || scoreManager == null)
            return;

        CheckMirrors();

        if (scoreManager == null)
            return;

        // Sadece aynaya yeni bakmaya baslandiginda kaydet.
        if (isLookingLeft && !wasLookingLeft)
        {
            scoreManager.RegisterMirrorCheck(true);
        }

        if (isLookingRight && !wasLookingRight)
        {
            scoreManager.RegisterMirrorCheck(false);
        }

        // Bir sonraki kare icin bakis durumlarini sakla.
        wasLookingLeft = isLookingLeft;
        wasLookingRight = isLookingRight;
    }

    void CheckMirrors()
    {
        Vector3 lookDirection = transform.forward;

        isLookingLeft = IsLookingAt(
            leftMirrorTarget, lookDirection
        );

        isLookingRight = IsLookingAt(
            rightMirrorTarget, lookDirection
        );
    }

    public float maxMirrorDistance = 3.0f; // Sürücü koltuðundan aynaya maksimum mesafedir

    bool IsLookingAt(Transform target, Vector3 lookDirection)
    {
        if (target == null)
            return false;

        Vector3 directionToTarget = target.position - transform.position;

        // Sürücü kabininin dýþýndaysa (mesafe 3 metreden fazlaysa) sayma
        if (directionToTarget.magnitude > maxMirrorDistance)
            return false;

        float angle = Vector3.Angle(lookDirection, directionToTarget);
        return angle <= detectionAngle;
    }
}

