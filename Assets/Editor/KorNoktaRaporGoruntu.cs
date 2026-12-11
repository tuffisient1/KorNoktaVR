using System.IO;
using UnityEditor;
using UnityEngine;

// Rapor icin sahneden sabit acilarla ekran goruntusu alir.
// Cikti: <proje>/Temp/RaporGoruntu/*.png (Temp klasoru Git'e girmez).
public static class KorNoktaRaporGoruntu
{
    const int En = 1600, Boy = 900;

    [MenuItem("KorNokta/Rapor - Ekran goruntuleri al")]
    static void GoruntuleriAl()
    {
        string klasor = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "RaporGoruntu");
        Directory.CreateDirectory(klasor);

        var kamyon = GameObject.Find("Kamyon_Sistemi");
        var bisiklet = GameObject.Find("Bisikletli");
        if (kamyon == null || bisiklet == null) { Debug.LogError("[KorNokta] Kamyon_Sistemi / Bisikletli bulunamadi"); return; }

        Transform koltuk = Bul(kamyon.transform, "Sofor_Koltugu");
        Transform simit = Bul(kamyon.transform, "Direksiyon_Simidi") ?? Bul(kamyon.transform, "Direksiyon_Mili");
        Transform bYeri = Bul(bisiklet.transform, "Bisikletci_Yeri") ?? bisiklet.transform;

        GameObject rig = null;
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (mb != null && mb.GetType().Name == "XROrigin") { rig = mb.gameObject; break; }
        bool rigAcik = rig != null && rig.activeSelf;
        if (rig != null) rig.SetActive(false);
        Vector3 bEskiKonum = bisiklet.transform.position;
        Quaternion bEskiYon = bisiklet.transform.rotation;
        try {
        Vector3 kIleri = kamyon.transform.forward, kSag = kamyon.transform.right, yukari = Vector3.up;
        Vector3 kGoz = koltuk.position + yukari * 1.15f;
        Vector3 bGoz = bYeri.position + yukari * 1.55f;
        Vector3 bIleri = bisiklet.transform.forward;

        Cek(klasor, "01_sofor_gozu", kGoz, Quaternion.LookRotation(kIleri + yukari * -0.05f), 80);
        Cek(klasor, "02_sofor_saga_bakis", kGoz, Quaternion.LookRotation(Quaternion.AngleAxis(65, yukari) * kIleri + yukari * -0.12f), 80);
        if (simit != null)
        {
            Vector3 p = kGoz + kSag * 1.3f - kIleri * 0.3f + yukari * 0.1f;
            Cek(klasor, "03_kabin_direksiyon", p, Quaternion.LookRotation(simit.position - p), 70);
        }
        Cek(klasor, "04_bisikletli_gozu", bGoz, Quaternion.LookRotation(bIleri + yukari * -0.08f), 80);
        {
            Vector3 p = kamyon.transform.position + kIleri * 22f + kSag * 1.5f + yukari * 6.5f;
            Vector3 h = (kamyon.transform.position + bisiklet.transform.position) * 0.5f + yukari * 1f;
            Cek(klasor, "05_kamyon_ve_bisiklet", p, Quaternion.LookRotation(h - p), 55);
        }
        {
            // Bisikleti gecici olarak kamyonun sag yanina (kor noktaya) koy, sonra geri al
            bisiklet.transform.position = kamyon.transform.position + kSag * 2.4f - kIleri * 0.5f;
            bisiklet.transform.rotation = kamyon.transform.rotation;
            Vector3 p = kamyon.transform.position - kIleri * 14f + kSag * 6f + yukari * 9f;
            Vector3 h = kamyon.transform.position + kSag * 1.5f + kIleri * 2f;
            Cek(klasor, "09_bisiklet_kor_noktada", p, Quaternion.LookRotation(h - p), 50);
            Cek(klasor, "10_kor_nokta_sofor_gozu", kGoz, Quaternion.LookRotation(Quaternion.AngleAxis(55, yukari) * kIleri + yukari * -0.15f), 80);
            bisiklet.transform.SetPositionAndRotation(bEskiKonum, bEskiYon);
        }
        {
            Vector3 p = new Vector3(-28f, 32f, 22f), h = new Vector3(0f, 0f, -12f);
            Cek(klasor, "06_t_kavsak_kusbakisi", p, Quaternion.LookRotation(h - p), 60);
        }
        {
            Vector3 p = new Vector3(48f, 2.2f, -4.5f), h = new Vector3(72f, 2f, 0f);
            Cek(klasor, "07_isikli_yaya_gecidi", p, Quaternion.LookRotation(h - p), 70);
        }
        {
            Vector3 p = new Vector3(4f, 3.5f, -16f), h = new Vector3(0f, 1f, -70f);
            Cek(klasor, "08_yan_yol", p, Quaternion.LookRotation(h - p), 70);
        }
        }
        finally
        {
            bisiklet.transform.SetPositionAndRotation(bEskiKonum, bEskiYon);
            if (rig != null) rig.SetActive(rigAcik);
        }
        Debug.Log("[KorNokta] Rapor goruntuleri kaydedildi: " + klasor);
        Ek(klasor);
    }

    // Teşhis açıları: kavşak tepeden, kamyon önden/arkadan, kabin içi gösterge
    static void Ek(string klasor)
    {
        Cek(klasor, "11_kavsak_tepeden", new Vector3(0f, 45f, -8f), Quaternion.Euler(90f, 0f, 0f), 60);
        var kamyon = GameObject.Find("Kamyon_Sistemi");
        if (kamyon == null) return;
        var t = kamyon.transform;
        Vector3 on = t.position + t.forward * 11f + Vector3.up * 2.2f - t.right * 2.5f;
        Cek(klasor, "12_kamyon_on", on, Quaternion.LookRotation(t.position + Vector3.up * 1.5f - on), 50);
        Vector3 ar = t.position - t.forward * 10f + Vector3.up * 2.2f + t.right * 2.5f;
        Cek(klasor, "13_kamyon_arka", ar, Quaternion.LookRotation(t.position + Vector3.up * 1.5f - ar), 50);
        var koltuk = Bul(t, "Sofor_Koltugu");
        if (koltuk != null)
        {
            Vector3 g = koltuk.position + Vector3.up * 1.15f;
            Cek(klasor, "14_gosterge", g, Quaternion.LookRotation(t.forward - Vector3.up * 0.9f), 60);
        }
    }

    static Transform Bul(Transform kok, string ad)
    {
        if (kok.name == ad) return kok;
        foreach (Transform c in kok) { var b = Bul(c, ad); if (b != null) return b; }
        return null;
    }

    static void Cek(string klasor, string ad, Vector3 konum, Quaternion yon, float fov)
    {
        var go = new GameObject("_RaporKamerasi") { hideFlags = HideFlags.HideAndDontSave };
        var kam = go.AddComponent<Camera>();
        var ekd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        ekd.renderPostProcessing = true;
        go.transform.SetPositionAndRotation(konum, yon);
        kam.fieldOfView = fov;
        kam.nearClipPlane = 0.05f;
        kam.farClipPlane = 600f;
        kam.clearFlags = CameraClearFlags.Skybox;

        var rt = new RenderTexture(En, Boy, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        kam.targetTexture = rt;
        bool async = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;   // yeni malzemeler çekimde görünmez kalmasın
        kam.Render();
        ShaderUtil.allowAsyncCompilation = async;

        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(En, Boy, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, En, Boy), 0, 0);
        tex.Apply();
        RenderTexture.active = onceki;

        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tex.EncodeToPNG());

        kam.targetTexture = null;
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
