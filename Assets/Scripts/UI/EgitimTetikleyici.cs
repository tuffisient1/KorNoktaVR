using UnityEngine;
using KorNokta.Surus;

namespace KorNokta.UI
{
    public enum EgitimHedefRol
    {
        HerIkisi,
        SadeceKamyon,
        SadeceBisiklet
    }

    [RequireComponent(typeof(BoxCollider))]
    public class EgitimTetikleyici : MonoBehaviour
    {
        [Header("Mesaj İçeriği")]
        public string baslik = "EĞİTİM İPUCU";
        [TextArea(2, 4)]
        public string mesaj = "Sağ aynayı ve kör noktayı kontrol et.";
        public EgitimMesajTipi mesajTipi = EgitimMesajTipi.Dikkat;
        public float sure = 4f;

        [Header("Filtre ve Davranış")]
        public EgitimHedefRol hedefRol = EgitimHedefRol.HerIkisi;
        public bool tekSeferlik = true;
        [Tooltip("Boş bırakılırsa sahnedeki panel otomatik bulunur")]
        public EgitimYonlendirmePaneli panel;

        private bool gosterildi = false;
        private RolYoneticisi rolYoneticisi;
        private bool aboneOldu = false;

        private void Awake()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null) box.isTrigger = true;
        }

        private void OnEnable()
        {
            gosterildi = false;
            AboneOl();
        }

        private void Start()
        {
            if (panel == null)
                panel = EgitimYonlendirmePaneli.Ornek != null
                    ? EgitimYonlendirmePaneli.Ornek
                    : FindFirstObjectByType<EgitimYonlendirmePaneli>();

            AboneOl();
        }

        private void OnDisable()
        {
            if (aboneOldu && rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi -= Sifirla;
                aboneOldu = false;
            }
        }

        private void AboneOl()
        {
            if (aboneOldu) return;
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi += Sifirla;
                aboneOldu = true;
            }
        }

        public void Sifirla()
        {
            gosterildi = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (tekSeferlik && gosterildi) return;

            if (rolYoneticisi == null) AboneOl();
            if (rolYoneticisi == null || rolYoneticisi.OyuncuAraci == null) return;

            // Yapay zeka araçlarını ele: sadece oyuncu aracı tetiklesin
            AracHareketi girenArac = other.GetComponentInParent<AracHareketi>();
            if (girenArac == null || girenArac != rolYoneticisi.OyuncuAraci) return;

            // Rol filtresi
            Rol aktifRol = rolYoneticisi.AktifRol;
            if (hedefRol == EgitimHedefRol.SadeceKamyon && aktifRol != Rol.KamyonSoforu) return;
            if (hedefRol == EgitimHedefRol.SadeceBisiklet && aktifRol != Rol.Bisikletli) return;

            if (panel == null) panel = EgitimYonlendirmePaneli.Ornek;
            if (panel == null) return;

            if (panel.MesajGoster(baslik, mesaj, sure, mesajTipi))
                gosterildi = true;
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;

            Color renk = hedefRol == EgitimHedefRol.SadeceKamyon
                ? new Color(0f, 0.85f, 1f, 0.25f)
                : hedefRol == EgitimHedefRol.SadeceBisiklet
                    ? new Color(0.2f, 1f, 0.4f, 0.25f)
                    : new Color(1f, 0.85f, 0.1f, 0.25f);

            Matrix4x4 eskiMatris = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = renk;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(renk.r, renk.g, renk.b, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = eskiMatris;
        }
    }
}