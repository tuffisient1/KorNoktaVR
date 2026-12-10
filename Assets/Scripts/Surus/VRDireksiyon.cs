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

        /// <summary>-1 (sol) .. +1 (sağ)</summary>
        public float Deger => Mathf.Clamp(aci / Mathf.Max(maxAci, 1f), -1f, 1f) * (ters ? -1f : 1f);
        public bool Tutuluyor => eller.Count > 0;

        XRSimpleInteractable etkilesim;
        readonly List<IXRSelectInteractor> eller = new List<IXRSelectInteractor>();
        float aci;                 // birikmiş açı (derece)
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

        void Tutuldu(SelectEnterEventArgs a) { if (!eller.Contains(a.interactorObject)) eller.Add(a.interactorObject); oncekiGecerli = false; }
        void Birakildi(SelectExitEventArgs a) { eller.Remove(a.interactorObject); oncekiGecerli = false; }

        public void Sifirla() { aci = 0; oncekiGecerli = false; }

        void Update()
        {
            if (eller.Count == 0)
            {
                aci = Mathf.MoveTowards(aci, 0f, merkezeDonmeHizi * Time.deltaTime);
                return;
            }

            Vector2 yon;
            if (eller.Count >= 2)
                yon = Duzlem(eller[1].transform.position) - Duzlem(eller[0].transform.position);
            else
                yon = Duzlem(eller[0].transform.position);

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

        // dünya konumunu direksiyon düzlemine (yerel XY) izdüşür
        Vector2 Duzlem(Vector3 dunya)
        {
            var y = transform.InverseTransformPoint(dunya);
            return new Vector2(y.x, y.y);
        }
    }
}
