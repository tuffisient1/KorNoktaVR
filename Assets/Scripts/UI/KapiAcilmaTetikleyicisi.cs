using UnityEngine;
using KorNokta.Surus;

namespace KorNokta.UI
{
    /// <summary>
    /// Bisikletli belirlenen mesafeye (varsayılan 8 m) yaklaştığında
    /// park hâlindeki aracın kapı menteşesini açar; sıfırlanınca kapatır.
    /// </summary>
    public class KapiAcilmaTetikleyici : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Kapının ön kenar hizasındaki menteşe objesi")]
        public Transform kapiMentesesi;
        [Tooltip("Takip edilecek bisikletli objesi (boş bırakılırsa RolYoneticisi'nden otomatik bulunur)")]
        public Transform bisikletTransform;

        [Header("Açılma Ayarları")]
        [Tooltip("Bisikletli kaç metre yaklaştığında kapı açılsın")]
        public float tetikMesafesi = 8f;
        [Tooltip("Kapının açılacağı açı (ters yöne açılırsa eksi yap: -65)")]
        public float acilmaAcisi = 65f;
        [Tooltip("Saniyede kaç derece hızla açılacağı (180 ≈ 0.35 sn)")]
        public float acilmaHizi = 180f;

        [Header("Durum (Bilgi)")]
        [SerializeField] private bool tetiklendi = false;
        [SerializeField] private float anlikAci = 0f;

        private Quaternion kapaliRotasyon;
        private bool baslangicKaydedildi = false;

        private void Awake()
        {
            BaslangiciKaydet();
        }

        private void OnEnable()
        {
            BaslangiciKaydet();
            Sifirla();
        }

        private void Update()
        {
            if (kapiMentesesi == null) return;

            if (!tetiklendi)
            {
                if (bisikletTransform == null)
                {
                    RolYoneticisi ry = RolYoneticisi.Ornek;
                    if (ry != null && ry.bisiklet != null && ry.bisiklet.arac != null)
                        bisikletTransform = ry.bisiklet.arac.transform;
                }

                if (bisikletTransform == null) return;

                Vector3 bisPos = bisikletTransform.position;
                Vector3 kapiPos = kapiMentesesi.position;
                float dx = bisPos.x - kapiPos.x;
                float dz = bisPos.z - kapiPos.z;
                float yatayMesafe = Mathf.Sqrt(dx * dx + dz * dz);

                if (yatayMesafe <= tetikMesafesi)
                {
                    tetiklendi = true;
                    Debug.Log($"[DOORING] Kapı açılıyor! Mesafe: {yatayMesafe:F1} m");
                }
            }
            else if (!Mathf.Approximately(anlikAci, acilmaAcisi))
            {
                anlikAci = Mathf.MoveTowards(anlikAci, acilmaAcisi, acilmaHizi * Time.deltaTime);
                kapiMentesesi.localRotation = kapaliRotasyon * Quaternion.Euler(0f, anlikAci, 0f);
            }
        }

        private void BaslangiciKaydet()
        {
            if (baslangicKaydedildi || kapiMentesesi == null) return;
            kapaliRotasyon = kapiMentesesi.localRotation;
            baslangicKaydedildi = true;
        }

        public void Sifirla()
        {
            BaslangiciKaydet();
            tetiklendi = false;
            anlikAci = 0f;
            if (kapiMentesesi != null && baslangicKaydedildi)
                kapiMentesesi.localRotation = kapaliRotasyon;
        }

        private void OnDrawGizmosSelected()
        {
            Transform merkez = kapiMentesesi != null ? kapiMentesesi : transform;
            Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.85f);
            Gizmos.DrawWireSphere(merkez.position, tetikMesafesi);
        }
    }
}