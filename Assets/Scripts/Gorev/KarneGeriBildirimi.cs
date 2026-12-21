using System.Collections.Generic;
using KorNokta.AynaReplay;
using KorNokta.Surus;
using KorNokta.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KorNokta.Gorev
{
    /// <summary>
    /// Puan kartına 100 puandan nerede, kaç puan kırıldığını yazar. Puanlamayı değiştirmez;
    /// BehaviorScoreManager ve MirrorScoreManager'daki sınır, ceza ve kontrol puanlarını okur.
    /// </summary>
    public class KarneGeriBildirimi : MonoBehaviour
    {
        VRMenuYoneticisi menu;
        TMP_Text liste;

        void Awake() => menu = GetComponent<VRMenuYoneticisi>();

        public void Yaz(CrashInfo kaza)
        {
            var p = menu.scoreManager;
            if (p == null || menu.txtDetay == null || menu.panelPuanKarti == null) return;
            if (liste == null) Yerlestir();

            bool kamyon = menu.seciliRol == Rol.KamyonSoforu;
            int puan = kamyon ? p.truckScore : p.cyclistScore;
            bool gecti = kamyon ? p.IsTruckPassed() : p.IsCyclistPassed();
            int ihlal = kamyon ? p.truckSpeedViolations : p.cyclistSpeedViolations;
            float sinir = kamyon ? p.truckSpeedLimitKmh : p.cyclistSpeedLimitKmh;
            bool kazaVar = kaza != null || (kamyon ? p.truckCrashOccurred : p.cyclistCrashOccurred);

            var satirlar = new List<string>();
            if (kazaVar)
            {
                // kaza puanı doğrudan sıfırlar, diğer kırılmaların etkisi kalmaz
                string neden = kamyon ? p.truckCrashReason : p.cyclistCrashReason;
                satirlar.Add(Satir(string.IsNullOrEmpty(neden) ? "Kaza yapıldı" : $"Kaza: {neden}", 100));
            }
            else
            {
                int hizCezasi = Mathf.Min(ihlal * p.speedPenaltyPoints, 100 - puan);
                if (hizCezasi > 0)
                    satirlar.Add(Satir($"Hız sınırı {ihlal} kez aşıldı (sınır {sinir:0} km/s)", hizCezasi));
            }

            if (menu.txtDurum != null) menu.txtDurum.color = gecti ? OyunPaneli.Yesil : (Color)new Color32(185, 28, 28, 255);
            menu.txtPuan.text = $"{puan} / 100  <size=70%>(geçme notu {p.passingScoreThreshold})</size>";
            menu.txtDetay.text = $"{menu.ModAdi(menu.seciliMod)}  |  {menu.SenaryoAdi(menu.seciliSenaryo)}";

            string altMetin = satirlar.Count > 0
                ? "<b>PUAN KIRILAN YERLER</b>\n" + string.Join("\n", satirlar)
                : "<b>Hiç puan kırılmadı.</b>";

            if (!kazaVar)
            {
                var k = menu.scenarioManager != null ? menu.scenarioManager.mirrorScoreManager : null;
                if (k != null)
                {
                    int yapilan = k.leftCheckCount + k.rightCheckCount;
                    int maxKontrolPuani = Mathf.Max(0, 100 - p.startingScore);
                    int kazanilan = Mathf.Min(yapilan * k.checkPoints, maxKontrolPuani);
                    string tur = kamyon ? "Ayna" : "Omuz";
                    altMetin += $"\n{tur} kontrolü ({yapilan} kez — Sol: {k.leftCheckCount}, Sağ: {k.rightCheckCount}):  <b><color=#15803D>+{kazanilan} puan</color></b>";
                }
            }

            liste.text = altMetin;
        }

        static string Satir(string neden, int puan) => $"{neden}:  <b><color=#B91C1C>-{puan} puan</color></b>";

        // Kartı listeye yer açacak şekilde dizer (sahne dosyasına dokunmadan)
        void Yerlestir()
        {
            var zemin = menu.panelPuanKarti.GetComponent<Image>();
            if (zemin != null) zemin.color = new Color32(226, 232, 240, 235);   // yazı okunabilsin

            Ayarla(menu.txtBaslik, 400f, -38f, 760f, 48f, 36f, TextAlignmentOptions.Center);
            Ayarla(menu.txtPuan, 250f, -92f, 420f, 44f, 34f, TextAlignmentOptions.Right);
            Ayarla(menu.txtDurum, 630f, -92f, 300f, 44f, 34f, TextAlignmentOptions.Left);
            if (menu.txtDurum != null) menu.txtDurum.fontStyle = FontStyles.Bold;
            Ayarla(menu.txtDetay, 400f, -136f, 760f, 32f, 24f, TextAlignmentOptions.Center);

            liste = Instantiate(menu.txtDetay, menu.panelPuanKarti.transform);
            liste.name = "Txt_PuanKirilanYerler";
            Ayarla(liste, 400f, -275f, 740f, 220f, 27f, TextAlignmentOptions.Center);
            liste.lineSpacing = 25f;
            liste.enableAutoSizing = true;   // uzun metin düğmelere taşmasın
            liste.fontSizeMin = 18f;
            liste.fontSizeMax = 27f;
        }

        static void Ayarla(TMP_Text t, float x, float y, float gen, float yuk, float punto, TextAlignmentOptions hiza)
        {
            if (t == null) return;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(gen, yuk);
            rt.anchoredPosition = new Vector2(x, y);
            t.margin = Vector4.zero;
            t.enableAutoSizing = false;
            t.fontSize = punto;
            t.alignment = hiza;
            t.richText = true;
            t.raycastTarget = false;
        }
    }
}
