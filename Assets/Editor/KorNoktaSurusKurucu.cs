#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using KorNokta.Surus;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.Rendering;

// Sürüş sistemini sahneye kurar: XR Rig (kontrolcülü), kamyon kabini + VR direksiyon,
// bisiklet gidonu, sürüş bileşenleri, otomatik rotalar ve rol yöneticisi.
// Tekrar çalıştırılabilir: kendi oluşturduğu nesneleri silip yeniden kurar.
public static class KorNoktaSurusKurucu
{
    const string RigYolu = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string VignetteYolu = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/TunnelingVignette/TunnelingVignette.prefab";
    const string MateryalKlasoru = "Assets/Materials/Kabin";
    static readonly Vector3 SoforKoltugu = new Vector3(-0.9f, 1.6f, 3.0f);   // kamyon yerel
    const float YolY = 0.2f;

    [MenuItem("KorNokta/4 - Surus sistemini kur")]
    public static void Kur()
    {
        var sb = new StringBuilder();
        var ks = GameObject.Find("Kamyon_Sistemi");
        var bis = GameObject.Find("Bisikletli");
        if (ks == null || bis == null) { KorNoktaSahneKurucu.Yaz("HATA: Kamyon_Sistemi ya da Bisikletli bulunamadi. Once menu 2'yi calistirin."); return; }

        var rig = XRRigKur(sb);
        if (rig == null) { KorNoktaSahneKurucu.Yaz(sb.ToString()); return; }
        Undo.SetTransformParent(rig, null, "rig");   // kabin yeniden kurulurken silinmesin
        var kamyon = KamyonKur(ks, sb);
        var bisiklet = BisikletKur(bis, sb);

        var rotalar = YenidenOlustur("Rotalar", null);
        // rotalar yol kesitine göre (KorNoktaSahneKurucu sabitleri)
        float k = KorNoktaSahneKurucu.KamyonSeritKonumu, bz = KorNoktaSahneKurucu.BisikletSeritKonumu;
        kamyon.otomatik.rota = Rota(rotalar, "Kamyon_Rota", new[] {
            new Vector2(-30, -k), new Vector2(-20, -k), new Vector2(-14, -k + 0.3f), new Vector2(-9.5f, -k - 0.6f),
            new Vector2(-6.5f, -k - 2.5f), new Vector2(-4f, -k - 5.5f), new Vector2(-k - 0.3f, -11f), new Vector2(-k, -16f),
            new Vector2(-k, -30f), new Vector2(-k, -60f), new Vector2(-k, -120f), new Vector2(-k, -150f) });
        bisiklet.otomatik.rota = Rota(rotalar, "Bisiklet_Rota", new[] {
            new Vector2(-20, -bz), new Vector2(0, -bz), new Vector2(30, -bz), new Vector2(60, -bz), new Vector2(120, -bz), new Vector2(190, -bz) });
        kamyon.otomatik.sinyal = ks.GetComponent<SinyalSistemi>();
        VignetteKur(rig, sb);
        EngelKutulari(sb);

        var yGo = GameObject.Find("Surus_Yoneticisi");
        if (yGo == null) { yGo = new GameObject("Surus_Yoneticisi"); Undo.RegisterCreatedObjectUndo(yGo, "yonetici"); }
        var y = Al<RolYoneticisi>(yGo);
        y.xrOrigin = rig;
        y.kamyon = kamyon;
        y.bisiklet = bisiklet;
        y.baslangicRolu = Rol.KamyonSoforu;
        EditorUtility.SetDirty(y);

        // düzenleme modunda da rig şoför koltuğunda görünsün
        rig.SetParent(kamyon.koltuk, false);
        rig.localPosition = Vector3.zero;
        rig.localRotation = Quaternion.identity;

        var sahne = ks.scene;
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        sb.Insert(0, "Surus sistemi kuruldu\n");
        KorNoktaSahneKurucu.Yaz(sb.ToString());
    }

    // ------------------------------------------------------------------ XR Rig
    static Transform XRRigKur(StringBuilder sb)
    {
        Transform rig = null;
        foreach (var o in Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (o.name == "XR Origin (XR Rig)" && rig == null) { rig = o.transform; continue; }
            sb.AppendLine("eski XR Origin silindi: " + o.name);
            Undo.DestroyObjectImmediate(o.gameObject);
        }
        if (rig == null)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(RigYolu);
            if (p == null) { sb.AppendLine("HATA: XR Rig prefab yok, menu 3'u calistirin"); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            Undo.RegisterCreatedObjectUndo(g, "rig");
            rig = g.transform;
            sb.AppendLine("XR Origin (XR Rig) eklendi");
        }
        var origin = rig.GetComponent<XROrigin>();
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

        // araç içinde yürüme / ışınlanma / dönme kapalı
        foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            if (t.name == "Locomotion") { t.gameObject.SetActive(false); sb.AppendLine("Locomotion kapatildi"); }
        foreach (var cc in rig.GetComponentsInChildren<CharacterController>(true)) cc.enabled = false;
        EditorUtility.SetDirty(rig.gameObject);
        return rig;
    }

    // ------------------------------------------------------------------ Kamyon
    static RolYoneticisi.AracBaglantisi KamyonKur(GameObject ks, StringBuilder sb)
    {
        var t = ks.transform;
        var rb = Al<Rigidbody>(ks); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        // gövde kutusu yerden 0.5 m yukarıda başlar: engel kontrolü yolu/kaldırımı engel sanmasın
        var bc = Al<BoxCollider>(ks); bc.center = new Vector3(0, 2.33f, 0.15f); bc.size = new Vector3(3.6f, 3.66f, 9.1f);
        var hacim = t.Find("Sag_KorNokta_Hacmi");
        if (hacim != null && hacim.TryGetComponent<Collider>(out var hc)) hc.isTrigger = true;   // kamyonun gövdesi sayılmasın

        var h = Al<KamyonHareketi>(ks);
        h.model = t.Find("Kamyon_Model");
        h.maxHizKmh = 50; h.ivme = 2.0f; h.frenIvme = 6f; h.suruklenme = 0.4f;
        h.maxTekerAcisi = 35; h.dingilMesafesi = 5.35f; h.arkaDingilZ = -2.37f; h.direksiyonHizi = 1.5f;
        h.tekerYaricapi = 0.53f; h.simitMaxAci = 270f;

        // kabin içi
        var kabin = YenidenOlustur("Kabin_Ic", t);
        var koyu = Mat("Kabin_Koyu", new Color(0.12f, 0.12f, 0.13f));
        var gri = Mat("Kabin_Gri", new Color(0.35f, 0.36f, 0.38f));
        var koltukMat = Mat("Kabin_Koltuk", new Color(0.2f, 0.22f, 0.3f));
        Kutu(kabin, "Taban", new Vector3(0, 1.58f, 3.45f), new Vector3(3.5f, 0.04f, 1.9f), gri);
        Kutu(kabin, "Tavan", new Vector3(0, 3.95f, 3.45f), new Vector3(3.5f, 0.05f, 1.9f), gri);
        Kutu(kabin, "Arka_Duvar", new Vector3(0, 2.78f, 2.5f), new Vector3(3.5f, 2.4f, 0.05f), gri);
        Kutu(kabin, "Torpido", new Vector3(0, 2.15f, 4.15f), new Vector3(3.4f, 0.45f, 0.5f), koyu);
        Kutu(kabin, "Kapi_Sol", new Vector3(-1.75f, 2.0f, 3.45f), new Vector3(0.05f, 0.8f, 1.9f), gri);
        Kutu(kabin, "Kapi_Sag", new Vector3(1.75f, 2.0f, 3.45f), new Vector3(0.05f, 0.8f, 1.9f), gri);
        // cam direkleri: VR'da sabit referans noktası (mide bulantısını azaltır)
        Kutu(kabin, "A_Direk_Sol", new Vector3(-1.72f, 3.15f, 4.38f), new Vector3(0.12f, 1.6f, 0.12f), koyu, new Vector3(-8, 0, 0));
        Kutu(kabin, "A_Direk_Sag", new Vector3(1.72f, 3.15f, 4.38f), new Vector3(0.12f, 1.6f, 0.12f), koyu, new Vector3(-8, 0, 0));
        Kutu(kabin, "B_Direk_Sol", new Vector3(-1.72f, 3.15f, 2.55f), new Vector3(0.12f, 1.6f, 0.12f), koyu);
        Kutu(kabin, "B_Direk_Sag", new Vector3(1.72f, 3.15f, 2.55f), new Vector3(0.12f, 1.6f, 0.12f), koyu);
        Kutu(kabin, "Koltuk_Oturak", SoforKoltugu + new Vector3(0, 0.3f, -0.05f), new Vector3(0.6f, 0.15f, 0.55f), koltukMat);
        Kutu(kabin, "Koltuk_Sirt", SoforKoltugu + new Vector3(0, 0.75f, -0.35f), new Vector3(0.6f, 0.85f, 0.12f), koltukMat, new Vector3(-10, 0, 0));
        Kutu(kabin, "Yolcu_Koltugu", new Vector3(0.9f, 1.9f, 2.95f), new Vector3(0.6f, 0.15f, 0.55f), koltukMat);

        // direksiyon: ölçüm çerçevesi (dönmez) + görsel simit (KamyonHareketi çevirir)
        var mil = new GameObject("Direksiyon_Mili").transform;
        mil.SetParent(kabin, false);
        mil.localPosition = new Vector3(-0.9f, 2.55f, 3.55f);
        mil.localRotation = Quaternion.Euler(50f, 0f, 0f);       // yerel Z sürücüden uzağa, öne-aşağı
        var milCol = mil.gameObject.AddComponent<BoxCollider>();
        milCol.size = new Vector3(0.62f, 0.62f, 0.14f);
        var etk = mil.gameObject.AddComponent<XRSimpleInteractable>();
        etk.selectMode = InteractableSelectMode.Multiple;
        var vrd = mil.gameObject.AddComponent<VRDireksiyon>();
        vrd.maxAci = 270f; vrd.merkezeDonmeHizi = 180f; vrd.arac = h;
        Kutu(mil, "Kolon", new Vector3(0, 0, 0.3f), new Vector3(0.06f, 0.06f, 0.5f), koyu);
        var simit = new GameObject("Direksiyon_Simidi").transform;
        simit.SetParent(mil, false);
        float r = 0.24f;
        for (int i = 0; i < 20; i++)
        {
            float a = i * 18f;
            var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0) * r;
            Kutu(simit, "Halka_" + i, p, new Vector3(0.045f, 0.08f, 0.045f), koyu, new Vector3(0, 0, a));
        }
        foreach (var a in new[] { 0f, 180f, 270f })
        {
            var yon = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
            Kutu(simit, "Kol_" + a, yon * r * 0.5f, new Vector3(0.03f, r, 0.03f), gri, new Vector3(0, 0, a - 90f));
        }
        Kutu(simit, "Gobek", Vector3.zero, new Vector3(0.1f, 0.1f, 0.07f), gri);
        // üstte işaret: direksiyonun döndüğü kolay görülsün
        Kutu(simit, "Isaret", new Vector3(0, r, -0.01f), new Vector3(0.05f, 0.04f, 0.05f), Mat("Kabin_Isaret", new Color(0.9f, 0.6f, 0.1f)));
        h.direksiyonSimidi = simit;

        var koltuk = new GameObject("Sofor_Koltugu").transform;
        koltuk.SetParent(kabin, false);
        koltuk.localPosition = SoforKoltugu;

        HizYazisi(kabin, h, new Vector3(-0.3f, 2.3f, 3.89f), Quaternion.identity, 0.018f);
        SinyalKur(ks, kabin, h);

        var b = Girdiler(ks, h, vrd, 30f, 12f, 8f);
        b.koltuk = koltuk;
        sb.AppendLine("kamyon: surus, kabin ve VR direksiyon kuruldu");
        return b;
    }

    // ------------------------------------------------------------------ Bisiklet
    static RolYoneticisi.AracBaglantisi BisikletKur(GameObject bis, StringBuilder sb)
    {
        var t = bis.transform;
        var model = t.Find("Bisiklet_Model");
        var rb = Al<Rigidbody>(bis); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var bc = Al<BoxCollider>(bis); bc.center = new Vector3(0, 0.75f, 0); bc.size = new Vector3(0.6f, 0.9f, 1.8f);

        float s = model != null ? model.localScale.x : 0.65f;
        var h = Al<BisikletHareketi>(bis);
        h.model = model;
        h.maxHizKmh = 25; h.ivme = 1.2f; h.frenIvme = 3.5f; h.suruklenme = 0.25f;
        h.maxTekerAcisi = 30; h.dingilMesafesi = (1.004f + 0.73f) * s; h.arkaDingilZ = -0.73f * s;
        h.direksiyonHizi = 2.5f; h.hizdaDireksiyonAzalmasi = 0.5f; h.tekerYaricapi = 0.481f * s;

        // gidon tutma çerçevesi: gidon borusu ekseni boyunca, Z aşağı (sürücüden uzağa), Y bisikletin önü
        var steer = model != null ? model.Find("Steer") : null;
        var tutma = YenidenOlustur("Gidon_Tutma", t);
        Vector3 eksen = steer != null ? steer.rotation * Vector3.up : Vector3.up;
        float en = 0.7f;
        Vector3 ust = steer != null ? UstBolgeMerkezi(steer, out en) : t.position + Vector3.up * 1.1f;
        tutma.position = ust;
        tutma.rotation = Quaternion.LookRotation(-eksen, t.forward);
        var col = tutma.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(en + 0.1f, 0.3f, 0.3f);
        var etk = tutma.gameObject.AddComponent<XRSimpleInteractable>();
        etk.selectMode = InteractableSelectMode.Multiple;
        var vrd = tutma.gameObject.AddComponent<VRDireksiyon>();
        vrd.maxAci = h.maxTekerAcisi; vrd.merkezeDonmeHizi = 90f; vrd.arac = h;

        var yer = YenidenOlustur("Bisikletci_Yeri", t);
        yer.localPosition = new Vector3(0, 0, -0.35f);

        var bakis = Quaternion.LookRotation(Quaternion.AngleAxis(45f, t.right) * t.forward, Vector3.up);
        var yazi = HizYazisi(t, h, Vector3.zero, Quaternion.identity, 0.007f);
        yazi.position = ust + t.forward * 0.12f + Vector3.up * 0.03f;
        yazi.rotation = bakis;

        var b = Girdiler(bis, h, vrd, 15f, 10f, 4f);
        b.koltuk = yer;
        sb.AppendLine($"bisiklet: surus ve gidon kuruldu (gidon merkezi {KorNoktaSahneKurucu.V(ust)}, en {en:0.00})");
        return b;
    }

    // gidon modelinin en üst bölgesinin (tutma yerleri) dünya merkezini bulur
    static Vector3 UstBolgeMerkezi(Transform steer, out float genislik)
    {
        genislik = 0.7f;
        var mf = steer.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return steer.position;
        var v = mf.sharedMesh.vertices;
        float maxY = float.MinValue, minY = float.MaxValue;
        var dunya = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            dunya[i] = steer.TransformPoint(v[i]);
            maxY = Mathf.Max(maxY, dunya[i].y); minY = Mathf.Min(minY, dunya[i].y);
        }
        float esik = maxY - (maxY - minY) * 0.18f;
        bool ilk = true; var b = new Bounds();
        foreach (var p in dunya)
        {
            if (p.y < esik) continue;
            if (ilk) { b = new Bounds(p, Vector3.zero); ilk = false; } else b.Encapsulate(p);
        }
        var yerel = steer.root.InverseTransformVector(b.size);
        genislik = Mathf.Abs(yerel.x);
        return b.center;
    }

    // ------------------------------------------------------------------ Sinyal
    static void SinyalKur(GameObject ks, Transform kabin, AracHareketi h)
    {
        var t = ks.transform;
        var kok = YenidenOlustur("Sinyal_Lambalari", t);
        var sonuk = Mat("Sinyal_Sonuk", new Color(0.35f, 0.18f, 0.02f));
        var yanik = Mat("Sinyal_Yanik", new Color(1f, 0.6f, 0.05f), new Color(1f, 0.55f, 0.05f) * 4f);
        var sol = new List<Renderer>(); var sag = new List<Renderer>();
        foreach (var x in new[] { -1f, 1f })
        {
            var liste = x < 0 ? sol : sag;
            string yan = x < 0 ? "Sol" : "Sag";
            liste.Add(Kutu(kok, "On_" + yan, new Vector3(1.5f * x, 1.0f, 4.73f), new Vector3(0.3f, 0.15f, 0.04f), sonuk).GetComponent<Renderer>());
            liste.Add(Kutu(kok, "Arka_" + yan, new Vector3(1.5f * x, 1.0f, -4.42f), new Vector3(0.3f, 0.15f, 0.04f), sonuk).GetComponent<Renderer>());
            liste.Add(Kutu(kok, "Yan_" + yan, new Vector3(1.84f * x, 1.3f, 3.0f), new Vector3(0.04f, 0.12f, 0.25f), sonuk).GetComponent<Renderer>());
        }
        // göstergedeki oklar (direksiyonun iki yanında)
        sol.Add(Kutu(kabin, "Gosterge_Sinyal_Sol", new Vector3(-0.55f, 2.3f, 3.89f), new Vector3(0.05f, 0.05f, 0.01f), sonuk, new Vector3(0, 0, 45)).GetComponent<Renderer>());
        sag.Add(Kutu(kabin, "Gosterge_Sinyal_Sag", new Vector3(-0.05f, 2.3f, 3.89f), new Vector3(0.05f, 0.05f, 0.01f), sonuk, new Vector3(0, 0, 45)).GetComponent<Renderer>());

        var torpido = kabin.Find("Torpido");
        var ses = Al<AudioSource>(torpido.gameObject);
        ses.playOnAwake = false; ses.spatialBlend = 1f; ses.minDistance = 0.5f; ses.maxDistance = 10f;

        var sinyal = Al<SinyalSistemi>(ks);
        sinyal.arac = h;
        sinyal.solLambalar = sol.ToArray();
        sinyal.sagLambalar = sag.ToArray();
        sinyal.sonukMateryal = sonuk;
        sinyal.yanikMateryal = yanik;
        sinyal.ses = ses;
        EditorUtility.SetDirty(sinyal);
    }

    // ------------------------------------------------------------------ Kenar karartma
    static void VignetteKur(Transform rig, StringBuilder sb)
    {
        var kamera = rig.GetComponent<XROrigin>().Camera;
        if (kamera == null) { sb.AppendLine("UYARI: rig kamerasi yok"); return; }
        var eski = kamera.transform.Find("TunnelingVignette");
        if (eski != null) Undo.DestroyObjectImmediate(eski.gameObject);
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(VignetteYolu);
        if (p == null) { sb.AppendLine("UYARI: TunnelingVignette prefab yok"); return; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(p, kamera.transform);
        Undo.RegisterCreatedObjectUndo(g, "vignette");
        g.name = "TunnelingVignette";
        g.transform.localPosition = Vector3.zero;
        g.transform.localRotation = Quaternion.identity;
        // XRI'nin kendi yürüme-tabanlı denetleyicisi kapalı; karartmayı araç hareketi yönetir
        foreach (var mb in g.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var v = Al<AracVignette>(g);
        v.enabled = true;
        v.vignetteRenderer = g.GetComponentInChildren<Renderer>(true);
        sb.AppendLine("kenar karartma (vignette) kuruldu");
    }

    // ------------------------------------------------------------------ Engeller
    [MenuItem("KorNokta/6 - Engel carpisma kutularini ekle")]
    public static void EngelKutulariMenu()
    {
        var sb = new StringBuilder();
        EngelKutulari(sb);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        KorNoktaSahneKurucu.Yaz(sb.ToString());
    }

    public static void EngelKutulariMenuIcin(StringBuilder sb) => EngelKutulari(sb);

    // Paket nesnelerinde çarpışma kutusu yok; binalara, ağaç gövdelerine, direklere ve levhalara ekler (zemine değil).
    static void EngelKutulari(StringBuilder sb)
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;
        int sayi = 0;
        foreach (Transform grup in ortam.transform)
            foreach (Transform n in grup)
            {
                if (n.GetComponent<Collider>() != null) continue;
                var b = KorNoktaSahneKurucu.Sinir(n.gameObject);
                if (grup.name == "Binalar" || grup.name == "Park_Araclari")
                {
                    var c = Undo.AddComponent<BoxCollider>(n.gameObject); c.center = b.center; c.size = b.size; sayi++;
                }
                else if (grup.name == "Agaclar" && b.size.y > 2.5f)   // çalılar engel değil
                {
                    var c = Undo.AddComponent<CapsuleCollider>(n.gameObject);
                    c.radius = 0.35f; c.height = b.size.y; c.center = new Vector3(0, b.size.y * 0.5f, 0); sayi++;
                }
                else if (grup.name == "Sokak_Lambalari" || grup.name == "Trafik_Isiklari")
                {
                    var c = Undo.AddComponent<BoxCollider>(n.gameObject);
                    c.center = new Vector3(0, b.size.y * 0.5f, 0); c.size = new Vector3(0.3f, b.size.y, 0.3f); sayi++;
                }
            }
        sb.AppendLine($"{sayi} engele carpisma kutusu eklendi");
    }

    // ------------------------------------------------------------------ ortak
    static RolYoneticisi.AracBaglantisi Girdiler(GameObject go, AracHareketi h, VRDireksiyon vrd, float hiz, float viraj, float ileriBakis)
    {
        var k = Al<KlavyeGirdisi>(go);
        var vr = Al<VRSurusGirdisi>(go); vr.direksiyon = vrd;
        var o = Al<OyuncuGirdisi>(go); o.vr = vr; o.klavye = k;
        var ot = Al<OtomatikSurus>(go); ot.arac = h; ot.hedefHizKmh = hiz; ot.virajHizKmh = viraj; ot.ileriBakis = ileriBakis;
        h.GirdiAyarla(o);
        EditorUtility.SetDirty(go);
        return new RolYoneticisi.AracBaglantisi { arac = h, oyuncuGirdisi = o, otomatik = ot, vrDireksiyon = vrd };
    }

    static Transform HizYazisi(Transform ebeveyn, AracHareketi h, Vector3 yerelKonum, Quaternion yerelDonus, float boyut)
    {
        var g = new GameObject("Hiz_Gostergesi");
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerelKonum;
        g.transform.localRotation = yerelDonus;
        var tm = g.AddComponent<TextMesh>();
        tm.text = "0 km/s";
        tm.fontSize = 64;
        tm.characterSize = boyut;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.3f, 1f, 0.4f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        g.AddComponent<HizGostergesi>().arac = h;
        return g.transform;
    }

    static Transform Rota(Transform ebeveyn, string ad, Vector2[] noktalar)
    {
        var r = new GameObject(ad).transform;
        r.SetParent(ebeveyn, false);
        for (int i = 0; i < noktalar.Length; i++)
        {
            var n = new GameObject("Nokta_" + i).transform;
            n.SetParent(r, false);
            n.position = new Vector3(noktalar[i].x, YolY, noktalar[i].y);
        }
        return r;
    }

    static Transform YenidenOlustur(string ad, Transform ebeveyn)
    {
        var eski = ebeveyn != null ? ebeveyn.Find(ad) : GameObject.Find(ad)?.transform;
        if (eski != null) Undo.DestroyObjectImmediate(eski.gameObject);
        var g = new GameObject(ad);
        Undo.RegisterCreatedObjectUndo(g, ad);
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, false);
        return g.transform;
    }

    static Transform Kutu(Transform ebeveyn, string ad, Vector3 yerel, Vector3 olcek, Material m, Vector3? aci = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerel;
        g.transform.localRotation = Quaternion.Euler(aci ?? Vector3.zero);
        g.transform.localScale = olcek;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g.transform;
    }

    static readonly Dictionary<string, Material> matOnbellek = new Dictionary<string, Material>();
    static Material Mat(string ad, Color renk, Color? isik = null)
    {
        string yol = $"{MateryalKlasoru}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MateryalKlasoru)) AssetDatabase.CreateFolder("Assets/Materials", "Kabin");
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", renk);
        m.SetFloat("_Smoothness", 0.2f);
        if (isik.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", isik.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    static T Al<T>(GameObject g) where T : Component
    {
        var c = g.GetComponent<T>();
        if (c == null) c = Undo.AddComponent<T>(g);
        return c;
    }
}
#endif
