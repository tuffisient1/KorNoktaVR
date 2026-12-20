using KorNokta.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace KorNokta.Gorev
{
    /// <summary>
    /// Sürüş sırasında açılan panelleri (duraklatma, görev tamamlandı) ana menünün yazı tipi, zemin ve
    /// düğmelerini kullanarak kurar. Fareyle ve VR ışınıyla tıklanabilir.
    /// </summary>
    public static class OyunPaneli
    {
        public static readonly Color Koyu = new Color32(30, 41, 59, 255);
        public static readonly Color Yesil = new Color32(21, 128, 61, 255);

        public static RectTransform Olustur(string ad, VRMenuYoneticisi menu, Vector2 boyut, float olcek)
        {
            var g = new GameObject(ad, typeof(RectTransform));
            var c = g.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 50;
            g.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            g.AddComponent<GraphicRaycaster>();
            g.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rt = (RectTransform)g.transform;
            rt.sizeDelta = boyut;
            rt.localScale = Vector3.one * olcek;

            var zemin = new GameObject("Zemin", typeof(RectTransform)).AddComponent<Image>();
            zemin.rectTransform.SetParent(rt, false);
            zemin.rectTransform.anchorMin = Vector2.zero;
            zemin.rectTransform.anchorMax = Vector2.one;
            zemin.rectTransform.offsetMin = zemin.rectTransform.offsetMax = Vector2.zero;
            var ornek = menu.panelModSecimi != null ? menu.panelModSecimi.GetComponent<Image>() : null;
            if (ornek != null) { zemin.sprite = ornek.sprite; zemin.type = ornek.type; }
            zemin.color = new Color32(226, 232, 240, 240);
            return rt;
        }

        public static TMP_Text Yazi(RectTransform panel, VRMenuYoneticisi menu, string metin, float y, float yukseklik, float punto, Color renk, bool kalin = false)
        {
            var t = new GameObject("Yazi", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(panel, false);
            t.rectTransform.sizeDelta = new Vector2(panel.sizeDelta.x - 60f, yukseklik);
            t.rectTransform.anchoredPosition = new Vector2(0f, y);
            if (menu.txtBaslik != null) t.font = menu.txtBaslik.font;
            t.fontSize = punto;
            t.color = renk;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = kalin ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            t.text = metin;
            return t;
        }

        public static void Dugme(RectTransform panel, VRMenuYoneticisi menu, string metin, float y, UnityAction tiklaninca)
        {
            var ornek = menu.panelModSecimi.GetComponentInChildren<Button>(true);
            var b = Object.Instantiate(ornek, panel);
            b.name = "Btn_" + metin;
            b.onClick = new Button.ButtonClickedEvent();   // kopyalanan menü bağlantısını temizle
            b.onClick.AddListener(tiklaninca);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(450f, 80f);
            rt.anchoredPosition = new Vector2(0f, y);
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.text = metin;
        }

        /// <summary>Direksiyon ya da kabin parçası panelin önüne geçmesin.</summary>
        public static void HepUstte(RectTransform panel)
        {
            var mat = new Material(Canvas.GetDefaultCanvasMaterial());
            mat.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            foreach (var g in panel.GetComponentsInChildren<Graphic>(true))
            {
                if (g is TMP_Text t) t.fontMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
                else g.material = mat;
            }
        }

        /// <summary>Paneli kullanıcının baktığı yönde, göz hizasında önüne koyar.</summary>
        public static void OnuneKoy(RectTransform panel, float mesafe)
        {
            var cam = Camera.main;
            if (cam == null) return;
            panel.GetComponent<Canvas>().worldCamera = cam;
            Vector3 ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (ileri.sqrMagnitude < 0.001f) ileri = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            ileri.Normalize();
            panel.SetPositionAndRotation(cam.transform.position + ileri * mesafe, Quaternion.LookRotation(ileri, Vector3.up));
        }
    }
}
