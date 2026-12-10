using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace KorNokta.Surus
{
    /// <summary>
    /// VR kontrolcüleriyle tutulup çevrilen direksiyon simidi ya da bisiklet gidonu.
    /// Bu nesne DÖNMEZ (yalnızca ölçüm çerçevesidir); görsel simidi araç bileşeni çevirir.
    /// Dönme ekseni bu nesnenin yerel Z eksenidir (sürücüden uzağa bakar).
    /// Tek elle: elin merkez etrafındaki açısı; iki elle: iki el arasındaki çizginin açısı ölçülür.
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

        /// <summary>-1 (sol) .. +1 (sağ)</summary>
        public float Deger => Mathf.Clamp(aci / Mathf.Max(maxAci, 1f), -1f, 1f) * (ters ? -1f : 1f);
        public bool Tutuluyor => eller.Count > 0 || testEli != null;

        XRSimpleInteractable etkilesim;
        readonly List<IXRSelectInteractor> eller = new List<IXRSelectInteractor>();
        Transform testEli;         // yalnızca test: gerçek elin yerine geçen sanal nokta
        float aci;                 // birikmiş açı (derece)
        float titresimSayac;
        Vector2 oncekiYon;
        bool oncekiGecerli;

        void Awake()
        {
            etkilesim = GetComponent<XRSimpleInteractable>();
            etkilesim.selectMode = InteractableSelectMode.Multiple;
        }

        void OnEnable()
        {
            etkilesim.selectEntered.AddListener(Tutuldu);
            etkilesim.selectExited.AddListener(Birakildi);
        }

        void OnDisable()
        {
            etkilesim.selectEntered.RemoveListener(Tutuldu);
            etkilesim.selectExited.RemoveListener(Birakildi);
            eller.Clear();
        }

        void Tutuldu(SelectEnterEventArgs a)
        {
            if (!eller.Contains(a.interactorObject)) eller.Add(a.interactorObject);
            oncekiGecerli = false;
            Titresim.Gonder(a.interactorObject, 0.25f, 0.06f);   // "tuttum" hissi
        }
        void Birakildi(SelectExitEventArgs a) { eller.Remove(a.interactorObject); oncekiGecerli = false; }

        public void Sifirla() { aci = 0; oncekiGecerli = false; }

        void Update()
        {
            if (eller.Count == 0 && testEli == null)
            {
                aci = Mathf.MoveTowards(aci, 0f, merkezeDonmeHizi * Time.deltaTime);
                return;
            }

            // hıza bağlı hafif yol titreşimi
            if (yolTitresimi && arac != null && Mathf.Abs(arac.Hiz) > 1f)
            {
                titresimSayac -= Time.deltaTime;
                if (titresimSayac <= 0f)
                {
                    titresimSayac = 0.15f;
                    float s = 0.03f + 0.07f * Mathf.Clamp01(Mathf.Abs(arac.HizKmh) / Mathf.Max(arac.maxHizKmh, 1f));
                    foreach (var el in eller) Titresim.Gonder(el, s, 0.05f);
                }
            }

            Vector2 yon;
            if (testEli != null)
                yon = Duzlem(testEli.position);
            else if (eller.Count >= 2)
                yon = Duzlem(TutmaNoktasi(eller[1])) - Duzlem(TutmaNoktasi(eller[0]));
            else
                yon = Duzlem(TutmaNoktasi(eller[0]));

            if (yon.sqrMagnitude < 0.0004f) { oncekiGecerli = false; return; }   // merkeze çok yakın
            if (oncekiGecerli)
            {
                // sürücünün gözünden saat yönü = sağa = pozitif
                float fark = -Vector2.SignedAngle(oncekiYon, yon);
                aci = Mathf.Clamp(aci + fark, -maxAci, maxAci);
            }
            oncekiYon = yon;
            oncekiGecerli = true;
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
            float r = 0.24f;
            el.localPosition = new Vector3(0, r, 0);
            testEli = el; oncekiGecerli = false;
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
            testEli = null; oncekiGecerli = false;
            Destroy(el.gameObject);
        }

        // XRI tutma noktası: elle yakından tutunca elin yeri, ışınla uzaktan tutunca ışının ucu.
        // Böylece direksiyon hem yakından hem uzaktan tutularak çevrilebilir.
        Vector3 TutmaNoktasi(IXRSelectInteractor el)
        {
            var t = el.GetAttachTransform(etkilesim);
            return t != null ? t.position : el.transform.position;
        }

        // dünya konumunu direksiyon düzlemine (yerel XY) izdüşür
        Vector2 Duzlem(Vector3 dunya)
        {
            var y = transform.InverseTransformPoint(dunya);
            return new Vector2(y.x, y.y);
        }
    }
}
