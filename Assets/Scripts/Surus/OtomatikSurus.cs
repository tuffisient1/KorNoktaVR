using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>
    /// Kullanıcının sürmediği aracı bir rota (çocuk nesneleri sırayla) boyunca sürer.
    /// "Pure pursuit" ile ileri bakış noktasına doğru direksiyon kırar; virajda yavaşlar, rota bitince durur.
    /// </summary>
    public class OtomatikSurus : MonoBehaviour, IAracGirdisi
    {
        public AracHareketi arac;
        [Tooltip("Çocukları sırayla rota noktalarıdır")] public Transform rota;
        public float hedefHizKmh = 30f;
        public float virajHizKmh = 12f;
        [Tooltip("Direksiyon bu orandan fazla kırılınca viraj hızına düşülür")][Range(0, 1)] public float virajEsigi = 0.35f;
        public float ileriBakis = 7f;
        [Tooltip("Varsa: dönüşten önce otomatik sinyal verir (bisikletli kamyonun sinyalini görebilsin)")] public SinyalSistemi sinyal;
        [Tooltip("Dönüşten kaç metre önce sinyal verilsin")] public float sinyalMesafesi = 30f;
        [Tooltip("Rota sonuna bu kadar kala frene basmaya başla (m)")] public float durmaMesafesi = 8f;

        public bool Calisiyor { get; private set; }
        public bool Bitti { get; private set; }

        public float Direksiyon { get; private set; }
        public float Gaz { get; private set; }
        public float Fren { get; private set; }
        public bool AnlikDireksiyon => false;

        int hedefIndeks;
        int sinyalVerilenNokta = -1;

        Transform varsayilanRota;
        float varsayilanHedefHizKmh;
        float varsayilanVirajHizKmh;
        float varsayilanIleriBakis;
        float varsayilanDurmaMesafesi;
        bool varsayilanKaydedildi;

        void Awake()
        {
            VarsayilanlariKaydet();
        }

        void VarsayilanlariKaydet()
        {
            if (varsayilanKaydedildi) return;
            varsayilanRota = rota;
            varsayilanHedefHizKmh = hedefHizKmh;
            varsayilanVirajHizKmh = virajHizKmh;
            varsayilanIleriBakis = ileriBakis;
            varsayilanDurmaMesafesi = durmaMesafesi;
            varsayilanKaydedildi = true;
        }

        /// <summary>Senaryoya özel rota ve isteğe bağlı sürüş parametreleri atar (0 veya eksi olanlar varsayılanı korur).</summary>
        public void RotaAyarla(
            Transform yeniRota,
            float yeniHedefHiz = -1f,
            float yeniVirajHiz = -1f,
            float yeniIleriBakis = -1f,
            float yeniDurmaMesafesi = -1f)
        {
            VarsayilanlariKaydet();
            if (yeniRota != null) rota = yeniRota;
            hedefHizKmh = yeniHedefHiz > 0f ? yeniHedefHiz : varsayilanHedefHizKmh;
            virajHizKmh = yeniVirajHiz > 0f ? yeniVirajHiz : varsayilanVirajHizKmh;
            ileriBakis = yeniIleriBakis > 0f ? yeniIleriBakis : varsayilanIleriBakis;
            durmaMesafesi = yeniDurmaMesafesi > 0f ? yeniDurmaMesafesi : varsayilanDurmaMesafesi;
            bool calisiyordu = Calisiyor;
            Sifirla();
            if (calisiyordu) Baslat();
        }

        /// <summary>Rota ve sürüş parametrelerini Inspector'daki varsayılan değerlere döndürür.</summary>
        public void VarsayilanRotayaDon()
        {
            VarsayilanlariKaydet();
            rota = varsayilanRota;
            hedefHizKmh = varsayilanHedefHizKmh;
            virajHizKmh = varsayilanVirajHizKmh;
            ileriBakis = varsayilanIleriBakis;
            durmaMesafesi = varsayilanDurmaMesafesi;
            Sifirla();
        }

        public void Baslat() { Calisiyor = true; Bitti = false; }
        public void Durdur() { Calisiyor = false; Direksiyon = Gaz = 0; Fren = 1; }
        public void Sifirla()
        {
            hedefIndeks = 0; sinyalVerilenNokta = -1; Calisiyor = false; Bitti = false; Direksiyon = Gaz = 0; Fren = 0;
            if (sinyal != null) sinyal.Ac(SinyalYonu.Yok);
        }

        void Update()
        {
            if (!Calisiyor || arac == null || rota == null || rota.childCount == 0) { Gaz = 0; Fren = Calisiyor || Bitti ? 1 : 0; Direksiyon = 0; return; }

            Vector3 arka = arac.transform.position + arac.transform.forward * arac.arkaDingilZ;
            // ileri bakış mesafesinden yakın noktaları geç
            while (hedefIndeks < rota.childCount - 1 &&
                   Duz(rota.GetChild(hedefIndeks).position - arka).magnitude < ileriBakis)
                hedefIndeks++;

            Vector3 hedef = rota.GetChild(hedefIndeks).position;
            Vector3 son = rota.GetChild(rota.childCount - 1).position;
            float sonaKalan = Duz(son - arac.transform.position).magnitude;

            // pure pursuit
            Vector3 yerel = arac.transform.InverseTransformPoint(hedef);
            float ld = Mathf.Max(new Vector2(yerel.x, yerel.z).magnitude, 0.5f);
            float alfa = Mathf.Atan2(yerel.x, yerel.z);
            float istenenAci = Mathf.Atan(2f * arac.dingilMesafesi * Mathf.Sin(alfa) / ld) * Mathf.Rad2Deg;
            Direksiyon = Mathf.Clamp(istenenAci / Mathf.Max(arac.maxTekerAcisi, 1f), -1f, 1f);

            float hedefHiz = (Mathf.Abs(Direksiyon) > virajEsigi ? virajHizKmh : hedefHizKmh);
            // virajı önceden gör: iki nokta ilerideki dönüşe göre yavaşla
            if (hedefIndeks + 1 < rota.childCount)
            {
                Vector3 sonraki = rota.GetChild(hedefIndeks + 1).position;
                float kirilma = Vector3.Angle(Duz(hedef - arac.transform.position), Duz(sonraki - hedef));
                if (kirilma > 30f) hedefHiz = Mathf.Min(hedefHiz, virajHizKmh);
            }
            if (hedefIndeks == rota.childCount - 1 && sonaKalan < durmaMesafesi) hedefHiz = 0f;
            SinyalKontrol();

            float fark = hedefHiz - arac.HizKmh;
            Gaz = Mathf.Clamp01(fark / 5f);
            Fren = Mathf.Clamp01(-fark / 8f);

            if (hedefHiz <= 0f && arac.Duruyor) { Calisiyor = false; Bitti = true; }
        }

        // ilerideki ilk keskin dönüşü bul; sinyalMesafesi içine girince o yöne sinyal ver
        void SinyalKontrol()
        {
            if (sinyal == null) return;
            float mesafe = Duz(rota.GetChild(hedefIndeks).position - arac.transform.position).magnitude;
            for (int i = hedefIndeks; i + 1 < rota.childCount && mesafe < sinyalMesafesi; i++)
            {
                Vector3 onceki = i == 0 ? arac.transform.position : rota.GetChild(i - 1).position;
                Vector3 a = Duz(rota.GetChild(i).position - onceki);
                Vector3 b = Duz(rota.GetChild(i + 1).position - rota.GetChild(i).position);
                if (Vector3.Angle(a, b) > 20f)
                {
                    if (sinyalVerilenNokta < i)
                    {
                        sinyalVerilenNokta = i + 3;   // aynı dönüş için tekrar açma
                        sinyal.Ac(Vector3.Cross(a, b).y > 0 ? SinyalYonu.Sag : SinyalYonu.Sol);
                    }
                    return;
                }
                mesafe += b.magnitude;
            }
        }

        static Vector3 Duz(Vector3 v) { v.y = 0; return v; }

        void OnDrawGizmos()
        {
            if (rota == null) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < rota.childCount; i++)
            {
                Gizmos.DrawSphere(rota.GetChild(i).position, 0.4f);
                if (i > 0) Gizmos.DrawLine(rota.GetChild(i - 1).position, rota.GetChild(i).position);
            }
        }
    }
}