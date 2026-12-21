using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace KorNokta.Surus
{
    /// <summary>
    /// VR kontrolcüleriyle tutulup çevrilen direksiyon simidi ya da bisiklet gidonu.
    /// Yalnızca gerçekte tutulan yerden kavranır: simidin dış çemberi, gidonun iki ucundaki tutma yerleri.
    /// Göbekten ya da uzaktan ışınla tutulamaz (merkeze yakın el, küçük oynamada büyük açı üretir).
    /// Tek elle de iki elle de çevrilir; her elin merkez etrafındaki dönüşü ayrı ölçülür ve ortalaması alınır.
    /// Bu nesne DÖNMEZ (yalnızca ölçüm çerçevesidir); görsel simidi araç bileşeni çevirir.
    /// Dönme ekseni bu nesnenin yerel Z eksenidir (sürücüden uzağa bakar).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class VRDireksiyon : MonoBehaviour
    {
        [Tooltip("Tam kırılma açısı (her iki yöne). Kamyon simidi ~270, bisiklet gidonu ~35.")]
        public float maxAci = 270f;
        [Tooltip("Bırakılınca merkeze dönme hızı (derece/sn). 0 = olduğu yerde kalır.")]
        public float merkezeDonmeHizi = 180f;
        [Tooltip("Ölçülen yönü ters çevir")] public bool ters;
        [Tooltip("Titreşim için (yol hissi): bu direksiyonun bağlı olduğu araç")] public AracHareketi arac;
        [Tooltip("Tutarken hıza bağlı hafif yol titreşimi")] public bool yolTitresimi = true;

        [Header("Tutma yeri")]
        [Tooltip("Simit: dış çemberin yarıçapı (m)")] public float simitYaricapi = 0.24f;
        [Tooltip("Gidon: tutma yerinin merkeze en yakın ve en uzak noktası (m)")] public Vector2 gidonTutmaAraligi = new Vector2(0.2f, 0.38f);
        [Tooltip("El, tutma yerine en fazla bu kadar uzakken kavrayabilir (m)")] public float kavramaMesafesi = 0.13f;
        [Tooltip("Merkeze bundan yakın el kavrayamaz (m)")] public float enAzUzaklik = 0.15f;

        /// <summary>-1 (sol) .. +1 (sağ)</summary>
        public float Deger => Mathf.Clamp(aci / Mathf.Max(maxAci, 1f), -1f, 1f) * (ters ? -1f : 1f);
        public bool Tutuluyor => eller.Count > 0 || testEli != null;
        public int TutanElSayisi => eller.Count;

        bool Gidon => maxAci < 90f;
        float EtkinYaricap => Gidon ? (gidonTutmaAraligi.x + gidonTutmaAraligi.y) * 0.5f : simitYaricapi;

        class El
        {
            public IXRSelectInteractor etkilesen;
            public Vector2 onceki;
            public bool gecerli;
        }

        XRSimpleInteractable etkilesim;
        readonly List<El> eller = new List<El>();
        readonly El testOlcumu = new El();
        readonly List<Renderer> simitParcalari = new List<Renderer>();
        MaterialPropertyBlock renk;
        Transform tutmaKoku;       // tutma yerleri; gidonda direksiyonla birlikte döner
        Transform testEli;         // yalnızca test: gerçek elin yerine geçen sanal nokta
        float aci;                 // birikmiş açı (derece)
        float titresimSayac;
        int sonVurgu;

        void Awake()
        {
            etkilesim = GetComponent<XRSimpleInteractable>();
            etkilesim.selectMode = InteractableSelectMode.Multiple;
            TutmaYerleriniKur();
            etkilesim.selectFilters.Add(new XRSelectFilterDelegate((el, _) => Kavrayabilir(el)));
            etkilesim.hoverFilters.Add(new XRHoverFilterDelegate((el, _) => Kavrayabilir(el)));

            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("Halka_")) simitParcalari.Add(r);
            renk = new MaterialPropertyBlock();
        }

        void TutmaYerleriniKur()
        {
            foreach (var c in GetComponents<Collider>()) c.enabled = false;

            tutmaKoku = new GameObject("Tutma_Yerleri").transform;
            tutmaKoku.SetParent(transform, false);
            var yeni = new List<Collider>();
            if (Gidon)
            {
                float orta = EtkinYaricap, boy = gidonTutmaAraligi.y - gidonTutmaAraligi.x;
                float r = Mathf.Max(0.045f, kavramaMesafesi);
                foreach (float yan in new[] { -1f, 1f })
                    yeni.Add(Kapsul(new Vector3(yan * orta, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), r, boy + r * 2f));
            }
            else
            {
                const int parca = 16;
                float r = Mathf.Max(0.04f, kavramaMesafesi);
                float boy = 2f * Mathf.PI * simitYaricapi / parca + r * 2f;
                for (int i = 0; i < parca; i++)
                {
                    float a = 360f * i / parca;
                    var donus = Quaternion.Euler(0f, 0f, a);
                    yeni.Add(Kapsul(donus * new Vector3(simitYaricapi, 0f, 0f), donus, r, boy));
                }
            }

            // kapat-aç: etkileşim yöneticisi yeni tutma yerlerini tanısın
            bool acik = etkilesim.enabled;
            etkilesim.enabled = false;
            etkilesim.colliders.Clear();
            etkilesim.colliders.AddRange(yeni);
            etkilesim.enabled = acik;
        }

        Collider Kapsul(Vector3 konum, Quaternion donus, float yaricap, float boy)
        {
            var g = new GameObject("Tutma");
            g.layer = gameObject.layer;
            g.transform.SetParent(tutmaKoku, false);
            g.transform.localPosition = konum;
            g.transform.localRotation = donus;
            var k = g.AddComponent<CapsuleCollider>();   // ekseni yerel Y: çembere teğet
            k.radius = yaricap;
            k.height = boy;
            return k;
        }

        bool Kavrayabilir(IXRInteractor el)
        {
            foreach (var e in eller) if ((object)e.etkilesen == el) return true;   // tutarken el kaysa da bırakma
            return isActiveAndEnabled && TutmaYerinde(ElKonumu(el));
        }

        /// <summary>Verilen dünya noktasındaki el simidin çemberini / gidonun ucunu kavrayabilir mi.</summary>
        public bool TutmaYerinde(Vector3 dunya)
        {
            Vector3 y = tutmaKoku.InverseTransformPoint(dunya);
            float uzaklik = new Vector2(y.x, y.y).magnitude;
            if (uzaklik < enAzUzaklik) return false;
            Vector3 enYakin;
            if (Gidon)
                enYakin = new Vector3(Mathf.Sign(y.x) * Mathf.Clamp(Mathf.Abs(y.x), gidonTutmaAraligi.x, gidonTutmaAraligi.y), 0f, 0f);
            else
                enYakin = new Vector3(y.x, y.y, 0f) * (simitYaricapi / uzaklik);
            return Vector3.Distance(y, enYakin) <= kavramaMesafesi;
        }

        void OnEnable()
        {
            etkilesim.selectEntered.AddListener(Tutuldu);
            etkilesim.selectExited.AddListener(Birakildi);
            etkilesim.hoverEntered.AddListener(Yaklasti);
        }

        void OnDisable()
        {
            etkilesim.selectEntered.RemoveListener(Tutuldu);
            etkilesim.selectExited.RemoveListener(Birakildi);
            etkilesim.hoverEntered.RemoveListener(Yaklasti);
            eller.Clear();
            Vurgula(0);
        }

        void Yaklasti(HoverEnterEventArgs a) => Titresim.Gonder(a.interactorObject, 0.12f, 0.03f);   // "buradan tutabilirsin"

        void Tutuldu(SelectEnterEventArgs a)
        {
            if (!eller.Exists(e => e.etkilesen == a.interactorObject)) eller.Add(new El { etkilesen = a.interactorObject });
            Titresim.Gonder(a.interactorObject, 0.25f, 0.06f);   // "tuttum" hissi
        }

        void Birakildi(SelectExitEventArgs a) => eller.RemoveAll(e => e.etkilesen == a.interactorObject);

        public void Sifirla()
        {
            aci = 0;
            foreach (var e in eller) e.gecerli = false;
            testOlcumu.gecerli = false;
        }

        void Update()
        {
            Vurgula(Tutuluyor ? 2 : etkilesim.isHovered ? 1 : 0);

            if (!Tutuluyor) aci = Mathf.MoveTowards(aci, 0f, merkezeDonmeHizi * Time.deltaTime);
            else
            {
                YolTitresimi();

                float toplam = 0f;
                int sayi = 0;
                foreach (var e in eller) if (Olc(e, ElKonumu(e.etkilesen), out float f)) { toplam += f; sayi++; }
                if (testEli != null && Olc(testOlcumu, testEli.position, out float t)) { toplam += t; sayi++; }
                if (sayi > 0) aci = Mathf.Clamp(aci + toplam / sayi, -maxAci, maxAci);
            }

            // gidonun tutma yerleri gidonla birlikte dönsün (sürücünün gözünden saat yönü = sağa)
            if (Gidon) tutmaKoku.localRotation = Quaternion.Euler(0f, 0f, -Deger * maxAci);
        }

        // Elin önceki kareden beri merkez etrafında kaç derece döndüğü (saat yönü = sağa = pozitif)
        bool Olc(El e, Vector3 dunya, out float fark)
        {
            fark = 0f;
            Vector2 yon = Duzlem(dunya);
            float uzaklik = yon.magnitude;
            if (uzaklik < 0.04f) { e.gecerli = false; return false; }   // merkeze çok yakın
            bool olculdu = e.gecerli;
            // el tutarken merkeze kayarsa direksiyon aşırı hassaslaşmasın
            if (olculdu) fark = -Vector2.SignedAngle(e.onceki, yon) * Mathf.Min(1f, uzaklik / EtkinYaricap);
            e.onceki = yon;
            e.gecerli = true;
            return olculdu;
        }

        // hıza bağlı hafif yol titreşimi
        void YolTitresimi()
        {
            if (!yolTitresimi || arac == null || Mathf.Abs(arac.Hiz) <= 1f) return;
            titresimSayac -= Time.deltaTime;
            if (titresimSayac > 0f) return;
            titresimSayac = 0.15f;
            float s = 0.03f + 0.07f * Mathf.Clamp01(Mathf.Abs(arac.HizKmh) / Mathf.Max(arac.maxHizKmh, 1f));
            foreach (var e in eller) Titresim.Gonder(e.etkilesen, s, 0.05f);
        }

        // simidin çemberi: el yaklaşınca açılır, tutunca yeşile döner
        void Vurgula(int durum)
        {
            if (durum == sonVurgu) return;
            sonVurgu = durum;
            if (durum > 0) renk.SetColor("_BaseColor", durum == 2 ? new Color(0.18f, 0.5f, 0.28f) : new Color(0.55f, 0.55f, 0.6f));
            foreach (var r in simitParcalari) if (r != null) r.SetPropertyBlock(durum > 0 ? renk : null);
        }

        /// <summary>
        /// Gözlüksüz test: sanal bir eli simidin tepesine koyar, sürücünün gözünden saat yönünde
        /// "derece" kadar çevirir, bir süre tutar ve bırakır. Gerçek tutmayla aynı hesap yolunu kullanır.
        /// </summary>
        public void TestCevir(float derece = 90f, float sure = 1f, float tut = 2f) => StartCoroutine(TestRutini(derece, sure, tut));

        IEnumerator TestRutini(float derece, float sure, float tut)
        {
            var el = new GameObject("TestEli").transform;
            el.SetParent(transform, false);
            float r = EtkinYaricap;
            el.localPosition = new Vector3(0, r, 0);
            testEli = el; testOlcumu.gecerli = false;
            for (float t = 0; t < sure; t += Time.deltaTime)
            {
                float a = Mathf.Lerp(0f, derece, t / sure) * Mathf.Deg2Rad;   // saat yönü: tepeden sağa
                el.localPosition = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * r;
                yield return null;
            }
            float son = derece * Mathf.Deg2Rad;
            el.localPosition = new Vector3(Mathf.Sin(son), Mathf.Cos(son), 0) * r;
            yield return new WaitForSeconds(tut);
            Debug.Log($"[KorNokta] Direksiyon testi: {derece} derece cevrildi -> Deger {Deger:0.00}");
            testEli = null;
            Destroy(el.gameObject);
        }

        // Elin gerçek yeri (ışının ucu değil): uzaktan ışınla tutma böylece elenir
        static Vector3 ElKonumu(IXRInteractor el)
        {
            if (el is NearFarInteractor nf && nf.nearInteractionCaster != null && nf.nearInteractionCaster.castOrigin != null)
                return nf.nearInteractionCaster.castOrigin.position;
            return el.transform.position;
        }

        // dünya konumunu direksiyon düzlemine (yerel XY) izdüşür
        Vector2 Duzlem(Vector3 dunya)
        {
            var y = transform.InverseTransformPoint(dunya);
            return new Vector2(y.x, y.y);
        }
#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            float r = Gidon ? Mathf.Max(0.045f, kavramaMesafesi) : Mathf.Max(0.04f, kavramaMesafesi);
            Gizmos.matrix = (Application.isPlaying && tutmaKoku != null)
                ? tutmaKoku.localToWorldMatrix
                : transform.localToWorldMatrix;

            // Yeşil: kavranabilir alan
            Gizmos.color = new Color(0.15f, 0.9f, 0.35f, 0.8f);
            if (Gidon)
            {
                float orta = EtkinYaricap;
                float yariBoy = (gidonTutmaAraligi.y - gidonTutmaAraligi.x) * 0.5f;
                foreach (float yan in new[] { -1f, 1f })
                {
                    Gizmos.DrawWireSphere(new Vector3(yan * orta - yariBoy, 0f, 0f), r);
                    Gizmos.DrawWireSphere(new Vector3(yan * orta, 0f, 0f), r);
                    Gizmos.DrawWireSphere(new Vector3(yan * orta + yariBoy, 0f, 0f), r);
                }
            }
            else
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = (360f * i / 16f) * Mathf.Deg2Rad;
                    Gizmos.DrawWireSphere(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * simitYaricapi, r);
                }
            }

            // Kırmızı: merkezdeki tutulamayan bölge (enAzUzaklik)
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.8f);
            Gizmos.DrawWireSphere(Vector3.zero, enAzUzaklik);
        }
#endif
    }

}
