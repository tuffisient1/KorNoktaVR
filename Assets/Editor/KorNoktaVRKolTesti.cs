using System.Collections;
using System.Text;
using KorNokta.Surus;
using KorNokta.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

// Menü: KorNokta/16 - VR kol testi (gozluksuz)
// Play modunda iki sanal VR kolu oluşturur, her tuşa basar ve oyunun tepki verip vermediğini yazar.
// Gerçek kolların yerini tutmaz (titreşim, rahatlık, takip denenmez) ama eksik ya da yanlış tuş bağlantısını bulur.
public static class KorNoktaVRKolTesti
{
    const string Yol = "KorNokta/16 - VR kol testi (gozluksuz)";
    static XRSimulatedController solKol, sagKol;
    static XRSimulatedControllerState sol, sag;
    static StringBuilder rapor;
    static int hata;
    static bool gonder, calisiyor;

    [MenuItem(Yol, true)]
    static bool Uygun() => Application.isPlaying;

    [MenuItem(Yol)]
    static void Baslat()
    {
        var menu = Object.FindAnyObjectByType<VRMenuYoneticisi>();
        if (menu != null) menu.StartCoroutine(Test(menu));
    }

    static IEnumerator Test(VRMenuYoneticisi menu)
    {
        rapor = new StringBuilder("VR KOL TESTI\n");
        hata = 0;
        yield return new WaitForSecondsRealtime(3f);   // Game penceresine tıklamak için süre

        KollariOlustur(menu);
        yield return Bekle(1.5f);

        var rol = menu.rolYoneticisi;
        var origin = rol.xrOrigin.GetComponent<XROrigin>();

        // 1) menüye ışınla tıklama
        menu.AnaMenuyeDon();
        yield return Bekle(0.5f);
        yield return Tikla(origin, menu.panelModSecimi, "itim Modu");
        Sonuc("Menude isinla secim (sag tetik)", menu.panelRolSecimi.activeSelf);

        // 2) sürüş
        menu.seciliMod = OyunModu.Egitim;
        menu.seciliRol = Rol.KamyonSoforu;
        menu.seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
        menu.SenaryoyuBaslat();
        yield return Bekle(2f);
        var arac = rol.OyuncuAraci;

        sag.trigger = 1f; Gonder();
        yield return Bekle(1.5f);
        float hiz = arac.HizKmh;
        Sonuc($"Gaz (sag tetik) {hiz:0} km/s", hiz > 3f);
        sag.trigger = 0f; sol.trigger = 1f; Gonder();
        yield return Bekle(1f);
        Sonuc($"Fren (sol tetik) {arac.HizKmh:0} km/s", arac.HizKmh < hiz * 0.5f);
        yield return Bekle(2.5f);
        Sonuc($"Geri vites (sol tetik basili) {arac.HizKmh:0} km/s", arac.HizKmh < -0.5f);
        sol.trigger = 0f; Gonder();
        yield return Bekle(1.5f);

        // 3) sinyal
        var sinyal = arac.GetComponent<SinyalSistemi>();
        yield return Cubuk(1f);
        Sonuc("Sag sinyal (sol cubuk saga)", sinyal.AktifYon == SinyalYonu.Sag);
        yield return Cubuk(-1f);
        Sonuc("Sol sinyal (sol cubuk sola)", sinyal.AktifYon == SinyalYonu.Sol);
        yield return Cubuk(-1f);
        Sonuc("Sinyal kapatma (ayni yone tekrar)", sinyal.AktifYon == SinyalYonu.Yok);

        // 4) direksiyon / gidon
        yield return Direksiyon(origin, rol.kamyon.vrDireksiyon, "Direksiyon", 60f);

        // 5) koltuğa hizalama
        rol.xrOrigin.localPosition += new Vector3(0.4f, 0f, 0.3f);
        Vector3 kaymis = origin.Camera.transform.position;
        sol = sol.WithButton(ControllerButton.MenuButton); Gonder();
        yield return Bekle(0.2f);
        sol = sol.WithButton(ControllerButton.MenuButton, false); Gonder();
        yield return Bekle(0.2f);
        Sonuc("Koltuga hizala (sol menu)", Vector3.Distance(kaymis, origin.Camera.transform.position) > 0.3f);

        // 6) duraklatma
        yield return YBas();
        Sonuc("Duraklat (sol Y)", menu.duraklatmaMenusu.Duraklatildi && Time.timeScale == 0f);
        var panel = GameObject.Find("Duraklatma_Paneli");
        yield return Tikla(origin, panel, "Devam");
        Sonuc("Duraklatmada isinla 'Devam Et'", !menu.duraklatmaMenusu.Duraklatildi && Time.timeScale > 0f);
        yield return YBas();
        yield return YBas();
        Sonuc("Y ile devam", !menu.duraklatmaMenusu.Duraklatildi);
        yield return YBas();
        yield return Tikla(origin, panel, "Ana Men");
        Sonuc("Duraklatmada isinla 'Ana Menu'", !menu.OyunAktif && menu.panelModSecimi.activeSelf);

        // 7) bisiklet
        menu.seciliRol = Rol.Bisikletli;
        menu.SenaryoyuBaslat();
        yield return Bekle(2f);
        yield return Direksiyon(origin, rol.bisiklet.vrDireksiyon, "Gidon", 15f);
        sag.trigger = 1f; Gonder();
        yield return Bekle(1.5f);
        Sonuc($"Bisiklet pedal (sag tetik) {rol.OyuncuAraci.HizKmh:0} km/s", rol.OyuncuAraci.HizKmh > 2f);
        sag.trigger = 0f; Gonder();
        yield return Bekle(0.2f);

        menu.AnaMenuyeDon();
        KollariKaldir();
        rapor.AppendLine(hata == 0 ? "SONUC: hepsi calisiyor" : $"SONUC: {hata} sorun");
        System.IO.File.WriteAllText("Temp/VRKolTesti.txt", rapor.ToString());
        if (hata == 0) Debug.Log(rapor); else Debug.LogWarning(rapor);
    }

    static void KollariOlustur(VRMenuYoneticisi menu)
    {
        solKol = InputSystem.AddDevice<XRSimulatedController>("TestSolKol");
        sagKol = InputSystem.AddDevice<XRSimulatedController>("TestSagKol");
        InputSystem.SetDeviceUsage(solKol, CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(sagKol, CommonUsages.RightHand);
        sol.Reset(); sag.Reset();
        calisiyor = true;
        menu.StartCoroutine(Yolla());
        sol.isTracked = sag.isTracked = true;
        sol.trackingState = sag.trackingState = 3;
        sol.devicePosition = new Vector3(-0.3f, 1f, 0.2f);
        sag.devicePosition = new Vector3(0.3f, 1f, 0.2f);
        Gonder();
    }

    static void KollariKaldir()
    {
        calisiyor = false;
        InputSystem.RemoveDevice(solKol);
        InputSystem.RemoveDevice(sagKol);
    }

    static void Gonder() => gonder = true;

    // Durumu kare bittikten sonra yollar; gerçek koldaki gibi bir sonraki karenin başında işlenir
    static IEnumerator Yolla()
    {
        var kareSonu = new WaitForEndOfFrame();
        while (calisiyor)
        {
            yield return kareSonu;
            if (!gonder || !calisiyor) continue;
            gonder = false;
            InputSystem.QueueStateEvent(solKol, sol);
            InputSystem.QueueStateEvent(sagKol, sag);
        }
    }

    static WaitForSecondsRealtime Bekle(float sn) => new WaitForSecondsRealtime(sn);

    static void Sonuc(string ad, bool oldu)
    {
        if (!oldu) hata++;
        rapor.AppendLine((oldu ? "[TAMAM] " : "[SORUN] ") + ad);
    }

    static IEnumerator Cubuk(float x)
    {
        sol.primary2DAxis = new Vector2(x, 0f); Gonder();
        yield return Bekle(0.3f);
        sol.primary2DAxis = Vector2.zero; Gonder();
        yield return Bekle(0.3f);
    }

    static IEnumerator YBas()
    {
        sol = sol.WithButton(ControllerButton.SecondaryButton); Gonder();
        yield return Bekle(0.3f);
        sol = sol.WithButton(ControllerButton.SecondaryButton, false); Gonder();
        yield return Bekle(0.3f);
    }

    static NearFarInteractor SagEl(XROrigin origin)
    {
        foreach (var n in origin.GetComponentsInChildren<NearFarInteractor>(false))
            if (n.handedness == InteractorHandedness.Right) return n;
        return null;
    }

    static Transform IsinKaynagi(NearFarInteractor el)
        => el.farInteractionCaster is InteractionCasterBase c && c.castOrigin != null ? c.castOrigin : el.transform;

    // sağ kolu, ışını düğmeye gelecek şekilde tutar ve tetiğe basar
    static IEnumerator Tikla(XROrigin origin, GameObject panel, string yazi)
    {
        Button hedef = null;
        if (panel != null)
            foreach (var b in panel.GetComponentsInChildren<Button>(true))
            {
                var t = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (t != null && t.text.Contains(yazi)) hedef = b;
            }
        if (hedef == null) { rapor.AppendLine($"  ({yazi} dugmesi bulunamadi)"); yield break; }

        var el = SagEl(origin);
        if (el == null) { rapor.AppendLine("  (sag el isini etkin degil)"); yield break; }
        var uzay = origin.CameraFloorOffsetObject.transform;
        var kamera = origin.Camera.transform;
        var rt = (RectTransform)hedef.transform;
        Vector3 nokta = rt.TransformPoint(rt.rect.center);
        sag.devicePosition = uzay.InverseTransformPoint(kamera.position + kamera.right * 0.15f - kamera.up * 0.25f);
        sag.deviceRotation = Quaternion.Inverse(uzay.rotation) * Quaternion.LookRotation(nokta - uzay.TransformPoint(sag.devicePosition));
        Gonder();
        for (int i = 0; i < 4; i++)   // kolun ışını kabzaya göre eğik: düzelt
        {
            yield return Bekle(0.3f);
            var k = IsinKaynagi(el);
            var duzelt = Quaternion.FromToRotation(k.forward, nokta - k.position);
            sag.deviceRotation = Quaternion.Inverse(uzay.rotation) * duzelt * uzay.rotation * sag.deviceRotation;
            Gonder();
        }
        yield return Bekle(0.4f);
        sag.trigger = 1f; sag = sag.WithButton(ControllerButton.TriggerButton); Gonder();
        yield return Bekle(0.25f);
        sag.trigger = 0f; sag = sag.WithButton(ControllerButton.TriggerButton, false); Gonder();
        yield return Bekle(0.4f);
    }

    static Transform Uzay(XROrigin o) => o.CameraFloorOffsetObject.transform;

    // eli direksiyon düzleminde verilen açıya (0 = tepe, 90 = sağ) ve uzaklığa koyar
    static void ElKoy(XROrigin origin, VRDireksiyon d, bool sagEl, float aci, float r, float geri = 0f)
    {
        float a = aci * Mathf.Deg2Rad;
        Vector3 dunya = d.transform.position + d.transform.rotation * (new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * r - Vector3.forward * geri);
        var konum = Uzay(origin).InverseTransformPoint(dunya);
        var donus = Quaternion.Inverse(Uzay(origin).rotation) * d.transform.rotation;
        if (sagEl) { sag.devicePosition = konum; sag.deviceRotation = donus; }
        else { sol.devicePosition = konum; sol.deviceRotation = donus; }
        Gonder();
    }

    static void Kavra(bool sagEl, bool tut)
    {
        if (sagEl) { sag.grip = tut ? 1f : 0f; sag = sag.WithButton(ControllerButton.GripButton, tut); }
        else { sol.grip = tut ? 1f : 0f; sol = sol.WithButton(ControllerButton.GripButton, tut); }
        Gonder();
    }

    static IEnumerator Direksiyon(XROrigin origin, VRDireksiyon d, string ad, float derece)
    {
        float r = d.maxAci < 90f ? 0.3f : d.simitYaricapi;

        // göbekten ve uzaktan tutulmamalı
        ElKoy(origin, d, true, 90f, 0.03f);
        yield return Bekle(0.6f);
        Kavra(true, true); yield return Bekle(0.4f);
        Sonuc($"{ad} gobekten tutulmuyor", !d.Tutuluyor);
        Kavra(true, false); yield return Bekle(0.2f);
        ElKoy(origin, d, true, 90f, r, 0.45f);
        yield return Bekle(0.6f);
        Kavra(true, true); yield return Bekle(0.4f);
        Sonuc($"{ad} uzaktan isinla tutulmuyor", !d.Tutuluyor);
        Kavra(true, false); yield return Bekle(0.2f);

        // tek el
        ElKoy(origin, d, true, 90f, r);
        yield return Bekle(0.6f);
        Kavra(true, true); yield return Bekle(0.4f);
        Sonuc($"{ad} kenardan tek elle tutma", d.TutanElSayisi == 1);
        for (float t = 0f; t <= 1.001f; t += 0.05f) { ElKoy(origin, d, true, 90f + derece * t, r); yield return Bekle(0.03f); }
        yield return Bekle(0.3f);
        Sonuc($"{ad} tek elle {derece:0} derece -> {d.Deger * d.maxAci:0}", Mathf.Abs(d.Deger * d.maxAci - derece) < derece * 0.15f);

        // ikinci el de tutar, ikisi birlikte geri çevirir
        ElKoy(origin, d, false, -90f + derece, r);
        yield return Bekle(0.6f);
        Kavra(false, true); yield return Bekle(0.4f);
        Sonuc($"{ad} iki elle tutma", d.TutanElSayisi == 2);
        for (float t = 1f; t >= -1.001f; t -= 0.05f)
        {
            ElKoy(origin, d, true, 90f + derece * t, r);
            ElKoy(origin, d, false, -90f + derece * t, r);
            yield return Bekle(0.03f);
        }
        yield return Bekle(0.3f);
        Sonuc($"{ad} iki elle {-derece:0} derece -> {d.Deger * d.maxAci:0}", Mathf.Abs(d.Deger * d.maxAci + derece) < derece * 0.15f);

        // bir el bırakınca diğeri tutmaya devam etmeli
        Kavra(true, false); yield return Bekle(0.4f);
        Sonuc($"{ad} bir el birakinca digeri tutuyor", d.TutanElSayisi == 1 && Mathf.Abs(d.Deger * d.maxAci + derece) < derece * 0.2f);
        Kavra(false, false); yield return Bekle(0.3f);
        Sonuc($"{ad} birakma", !d.Tutuluyor);
        yield return Bekle(1f);
    }
}
