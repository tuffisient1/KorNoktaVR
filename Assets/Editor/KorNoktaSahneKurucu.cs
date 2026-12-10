#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Kör Nokta VR - sahne kurulum araçları (yalnızca editörde çalışır).
// Menü: KorNokta
public static class KorNoktaSahneKurucu
{
    public const string SehirKlasoru = "Assets/SimplePoly City - Low Poly Assets";
    public const string BisikletKlasoru = "Assets/Models/Bicycle Models";
    const string RaporDosyasi = "Temp/KorNoktaRapor.txt";

    // ---------------------------------------------------------------
    // 1) Paket materyallerini URP Lit'e çevir
    // ---------------------------------------------------------------
    [MenuItem("KorNokta/1 - Paket materyallerini URP'ye cevir")]
    public static void MateryalleriCevir()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var sb = new StringBuilder();
        if (lit == null) { Yaz("HATA: URP Lit shader bulunamadi"); return; }

        int sayi = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { SehirKlasoru, BisikletKlasoru }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null || m.shader == null) continue;
            if (m.shader.name.StartsWith("Universal Render Pipeline")) continue;

            Color renk = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture doku = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Vector2 olcek = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            Vector2 kayma = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
            float parlaklik = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.1f;
            string eski = m.shader.name;

            m.shader = lit;
            m.SetColor("_BaseColor", renk);
            if (doku != null)
            {
                m.SetTexture("_BaseMap", doku);
                m.SetTextureScale("_BaseMap", olcek);
                m.SetTextureOffset("_BaseMap", kayma);
            }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", Mathf.Min(parlaklik, 0.3f));
            EditorUtility.SetDirty(m);
            sb.AppendLine($"{yol}  ({eski} -> URP Lit)");
            sayi++;
        }
        AssetDatabase.SaveAssets();
        sb.Insert(0, $"{sayi} materyal URP Lit'e cevrildi\n");
        Yaz(sb.ToString());
    }

    // ---------------------------------------------------------------
    // 0) Ölçü raporu: prefab boyutları ve sahnedeki mevcut nesneler
    // ---------------------------------------------------------------
    [MenuItem("KorNokta/0 - Olcu raporu")]
    public static void OlcuRaporu()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== PREFAB OLCULERI (dunya birimi = metre) ==");
        string[] klasorler = {
            SehirKlasoru + "/Prefab/Roads",
            SehirKlasoru + "/Prefab/Vehicles/Vehicle with Separated Wheels",
            SehirKlasoru + "/Prefab/Natures",
            SehirKlasoru + "/Prefab/Props",
            SehirKlasoru + "/Prefab/Buildings",
            BisikletKlasoru,
        };
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", klasorler))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            var b = Sinir(p);
            sb.AppendLine($"{Path.GetFileNameWithoutExtension(yol)} | merkez {V(b.center)} | boyut {V(b.size)}");
        }

        sb.AppendLine();
        sb.AppendLine("== KAMYON VE BISIKLET HIYERARSISI ==");
        Hiyerarsi(sb, SehirKlasoru + "/Prefab/Vehicles/Vehicle with Separated Wheels/Vehicle_Truck_color02_separate.prefab");
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { BisikletKlasoru }))
            Hiyerarsi(sb, AssetDatabase.GUIDToAssetPath(guid));

        sb.AppendLine();
        sb.AppendLine("== SAHNEDEKI KOK NESNELER ==");
        var sahne = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        sb.AppendLine("Sahne: " + sahne.path);
        foreach (var kok in sahne.GetRootGameObjects())
            SahneAgaci(sb, kok.transform, 0);

        Yaz(sb.ToString());
    }

    // ---------------------------------------------------------------
    // 2) T kavşak ortamı
    //    Ana yol X ekseni boyunca (doğu-batı), yan yol kavşaktan güneye (-Z).
    //    Kamyon ana yolda doğuya gider ve sağa (güneye) dönerek yan yola girer.
    //    Bisikletli ana yolun sağ kenarından düz devam eder -> klasik "sağa dönüş" kazası.
    // ---------------------------------------------------------------
    const float Kare = 20f;                 // yol parçası boyutu (m)
    public static float TKavsakAcisi = 180f; // kaldırımı kesik taraf güneye (yan yola) baksın
    public static float AnaYolAcisi = 90f;
    public static float YanYolAcisi = 0f;
    const int AnaYolUzunluk = 10;           // kavşağın her iki yanında kaç parça (yol ufka kadar uzansın)
    const int YanYolUzunluk = 8;
    const int KuzeyDerinlik = 5;            // ana yolun kuzeyinde kaç sıra çimen
    // uzaktaki yol sonlarını gizleyen hafif sis
    const float SisBaslangic = 70f, SisBitis = 170f;
    static readonly Color SisRengi = new Color(0.78f, 0.85f, 0.92f);
    const float YolUstu = 0.2f;             // yol yüzeyinin yüksekliği

    static readonly Vector3 KamyonBaslangic = new Vector3(-45f, YolUstu, -3.5f);
    static readonly Vector3 BisikletBaslangic = new Vector3(-36f, YolUstu, -6.2f);
    const string KamyonPrefab = SehirKlasoru + "/Prefab/Vehicles/Vehicle with Separated Wheels/Vehicle_Container_color02_separate.prefab";
    static readonly Vector3 SoforKoltugu = new Vector3(-0.9f, 1.6f, 3.0f);   // kamyonun yerel ekseninde (sol direksiyon)
    const float KaldirimMerkezi = 8.8f;     // yol ekseninden kaldırım ortasına uzaklık
    const float BisikletOlcek = 0.65f;      // paket bisikleti ~1.5 kat büyük

    [MenuItem("KorNokta/2 - T kavsak ortamini kur")]
    public static void KavsakKur()
    {
        var sb = new StringBuilder();

        // eski yer tutucular
        foreach (var ad in new[] { "Zemin_Kavsak", "Kaldirim" })
        {
            var g = GameObject.Find(ad);
            if (g != null) { Undo.DestroyObjectImmediate(g); sb.AppendLine("silindi: " + ad); }
        }

        var eski = GameObject.Find("Ortam");
        if (eski != null) Undo.DestroyObjectImmediate(eski);
        var kok = new GameObject("Ortam");
        Undo.RegisterCreatedObjectUndo(kok, "Ortam");
        var yollar = Alt(kok, "Yollar");
        var cimen = Alt(kok, "Cimenler");
        var binalar = Alt(kok, "Binalar");
        var dogal = Alt(kok, "Agaclar");

        // yollar
        Koy(SehirKlasoru + "/Prefab/Roads/Road T_Intersection_01.prefab", yollar, Vector3.zero, TKavsakAcisi);
        for (int i = 1; i <= AnaYolUzunluk; i++)
        {
            Koy(SehirKlasoru + "/Prefab/Roads/Road Lane_01.prefab", yollar, new Vector3(i * Kare, 0, 0), AnaYolAcisi);
            Koy(SehirKlasoru + "/Prefab/Roads/Road Lane_01.prefab", yollar, new Vector3(-i * Kare, 0, 0), AnaYolAcisi);
        }
        for (int i = 1; i <= YanYolUzunluk; i++)
            Koy(SehirKlasoru + "/Prefab/Roads/Road Lane_01.prefab", yollar, new Vector3(0, 0, -i * Kare), YanYolAcisi);

        // çimen zemin (yol olmayan kareler)
        int n = AnaYolUzunluk + 1;
        for (int x = -n; x <= n; x++)
            for (int z = -(YanYolUzunluk + 1); z <= KuzeyDerinlik; z++)
            {
                bool yol = (z == 0 && Mathf.Abs(x) <= AnaYolUzunluk) || (x == 0 && z < 0 && -z <= YanYolUzunluk);
                if (yol) continue;
                Koy(SehirKlasoru + "/Prefab/Natures/Natures_Grass Tile.prefab", cimen, new Vector3(x * Kare, 0, z * Kare), 0);
            }

        // binalar: ana yolun kuzeyinde bir sıra, yan yolun iki yanında birer sıra
        var binaYollari = new System.Collections.Generic.List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { SehirKlasoru + "/Prefab/Buildings" }))
            binaYollari.Add(AssetDatabase.GUIDToAssetPath(guid));
        var rnd = new System.Random(7);
        // Binalar ön cepheleri kaldırımın dış kenarından BinaGeriCekme kadar geride olacak şekilde dizilir
        // (merkezden hizalamak derin binaları yola taşırıyordu).
        const float KaldirimDisKenari = Kare * 0.5f;
        const float BinaGeriCekme = 2f;
        void BinaSirasi(float bas, float son, bool kuzey)
        {
            float aci = kuzey ? 180f : 0f;
            var don = Quaternion.Euler(0, aci, 0);
            float t = bas;
            int deneme = 0;
            while (t < son && deneme++ < 200)
            {
                var yol = binaYollari[rnd.Next(binaYollari.Count)];
                var b = Sinir(AssetDatabase.LoadAssetAtPath<GameObject>(yol));
                Vector3 merkez = don * b.center;            // döndürülmüş merkez kayması
                float en = b.size.x, derin = b.size.z;
                if (t + en > son) { t += 1f; continue; }   // sığmadıysa başka bina dene
                float x = t + en * 0.5f - merkez.x;
                float z = kuzey
                    ? (KaldirimDisKenari + BinaGeriCekme) + derin * 0.5f - merkez.z
                    : -(KaldirimDisKenari + BinaGeriCekme) - derin * 0.5f - merkez.z;
                Koy(yol, binalar, new Vector3(x, 0, z), aci);
                t += en + 2f;
            }
        }
        BinaSirasi(-n * Kare, n * Kare, true);                                   // kuzey sıra, yola bakar
        BinaSirasi(-n * Kare, -(KaldirimDisKenari + BinaGeriCekme), false);      // güney-batı sıra
        BinaSirasi(KaldirimDisKenari + BinaGeriCekme, n * Kare, false);          // güney-doğu sıra

        // ağaçlar: binaların arkasındaki alanlar ve yan yolun iki yanı
        string[] agaclar = { "Natures_Fir Tree", "Natures_Fir Tree", "Natures_Big Tree", "Natures_Cube Tree", "Natures_Bush_02", "Natures_Bush_01" };
        float xSinir = n * Kare + Kare * 0.5f - 3f;
        float zAlt = -(YanYolUzunluk + 1) * Kare - Kare * 0.5f + 3f, zUst = KuzeyDerinlik * Kare + Kare * 0.5f - 3f;
        int konan = 0;
        for (int i = 0; i < 6000 && konan < 650; i++)
        {
            float x = Mathf.Lerp(-xSinir, xSinir, (float)rnd.NextDouble());
            float z = Mathf.Lerp(zAlt, zUst, (float)rnd.NextDouble());
            bool uygun = z > 42f || (z < -40f && Mathf.Abs(x) > 14f);
            if (!uygun) continue;
            Koy(SehirKlasoru + "/Prefab/Natures/" + agaclar[rnd.Next(agaclar.Length)] + ".prefab", dogal, new Vector3(x, 0, z), rnd.Next(360));
            konan++;
        }
        // yan yol boyunca ağaç sırası
        for (float z = -40f; z > -(YanYolUzunluk + 0.5f) * Kare; z -= 12f)
        {
            Koy(SehirKlasoru + "/Prefab/Natures/Natures_Fir Tree.prefab", dogal, new Vector3(-13f, 0, z), rnd.Next(360));
            Koy(SehirKlasoru + "/Prefab/Natures/Natures_Fir Tree.prefab", dogal, new Vector3(13f, 0, z - 6f), rnd.Next(360));
        }

        // sokak lambaları (kolu yola bakacak şekilde)
        var lambalar = Alt(kok, "Sokak_Lambalari");
        string lamba = SehirKlasoru + "/Prefab/Props/Props_Street Light.prefab";
        for (float x = -AnaYolUzunluk * Kare; x <= AnaYolUzunluk * Kare; x += 16f)
        {
            Koy(lamba, lambalar, new Vector3(x, YolUstu, KaldirimMerkezi), 90f);
            // güney kaldırımı yan yolun ağzında kesik: köşeye lamba koyma (dönen kamyon çarpmasın)
            if (Mathf.Abs(x + 8f) > 16f) Koy(lamba, lambalar, new Vector3(x + 8f, YolUstu, -KaldirimMerkezi), 270f);
        }
        for (float z = -20f; z >= -YanYolUzunluk * Kare; z -= 16f)
        {
            Koy(lamba, lambalar, new Vector3(-KaldirimMerkezi, YolUstu, z), 0f);
            Koy(lamba, lambalar, new Vector3(KaldirimMerkezi, YolUstu, z - 8f), 180f);
        }
        // kavşakta dur levhası (yan yoldan gelenler için)
        Koy(SehirKlasoru + "/Prefab/Props/Props_Traffic Sign_stop.prefab", lambalar, new Vector3(KaldirimMerkezi, YolUstu, -12f), 180f);

        // park halindeki araçlar: sürüş rotalarını kapatmayan kaldırım kenarları
        //  - ana yolun kuzey kenarı (batıya giden şeridin sağı), kavşak çevresi boş
        //  - yan yolun doğu kenarı (kuzeye giden şeridin sağı)
        // Güney kenar boş bırakıldı: bisikletli ve kamyon orada gidiyor.
        var parklar = Alt(kok, "Park_Araclari");
        string aracKlasoru = SehirKlasoru + "/Prefab/Vehicles/Vehicle with Static Wheels/";
        string[] parkAraclari = { "Vehicle_Car_color01", "Vehicle_Car_color02", "Vehicle_Car_color03", "Vehicle_SUV_color01",
                                  "Vehicle_SUV_color02", "Vehicle_SUV_color03", "Vehicle_Pick up Truck_color01", "Vehicle_Pick up Truck_color02", "Vehicle_Taxi" };
        const float ParkKenari = 4.9f;   // yol ekseninden park eden aracın merkezine
        float ParkSirasi(float bas, float son, System.Func<float, Vector3> konum, float aci)
        {
            float t = bas;
            while (t < son)
            {
                if (rnd.NextDouble() < 0.3) { t += 7f; continue; }   // arada boş park yerleri
                Koy(aracKlasoru + parkAraclari[rnd.Next(parkAraclari.Length)] + ".prefab", parklar, konum(t), aci);
                t += 7.5f + (float)rnd.NextDouble() * 1.5f;
            }
            return t;
        }
        float anaSon = AnaYolUzunluk * Kare;
        ParkSirasi(-anaSon + 8f, -18f, x => new Vector3(x, YolUstu, ParkKenari), 270f);
        ParkSirasi(18f, anaSon - 8f, x => new Vector3(x, YolUstu, ParkKenari), 270f);
        ParkSirasi(18f, YanYolUzunluk * Kare - 8f, d => new Vector3(ParkKenari, YolUstu, -d), 0f);

        // sis: yolların bittiği uç noktalar ufukta kaybolsun
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = SisBaslangic;
        RenderSettings.fogEndDistance = SisBitis;
        RenderSettings.fogColor = SisRengi;

        // kamyon
        var ks = GameObject.Find("Kamyon_Sistemi");
        if (ks != null)
        {
            Undo.RecordObject(ks.transform, "Kamyon");
            ks.transform.SetPositionAndRotation(KamyonBaslangic, Quaternion.Euler(0, 90, 0));
            var govde = ks.transform.Find("Kabin_Govde");
            if (govde != null) { Undo.RecordObject(govde.gameObject, "govde"); govde.gameObject.SetActive(false); }
            var model = ks.transform.Find("Kamyon_Model");
            if (model != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model.gameObject) != KamyonPrefab)
            {
                Undo.DestroyObjectImmediate(model.gameObject);
                model = null;
            }
            if (model == null)
            {
                var g = Koy(KamyonPrefab, ks.transform, Vector3.zero, 0);
                g.name = "Kamyon_Model";
                g.transform.localPosition = Vector3.zero;
                g.transform.localRotation = Quaternion.identity;
            }
            YerelAyarla(ks.transform, "Sag_Ayna", new Vector3(1.95f, 2.6f, 3.9f));
            YerelAyarla(ks.transform, "Sol_Ayna", new Vector3(-1.95f, 2.6f, 3.9f));
            var hacim = YerelAyarla(ks.transform, "Sag_KorNokta_Hacmi", new Vector3(3.4f, 1.0f, 0.5f));
            if (hacim != null) hacim.localScale = new Vector3(3f, 2f, 8f);
            sb.AppendLine("kamyon yerlestirildi " + V(ks.transform.position));

            // VR kamerası şoför koltuğunda (kamyonla birlikte hareket etsin diye onun çocuğu)
            var xr = GameObject.Find("XR Origin (VR)");
            if (xr != null)
            {
                Undo.SetTransformParent(xr.transform, ks.transform, "XR Origin");
                Undo.RecordObject(xr.transform, "XR Origin");
                xr.transform.localPosition = SoforKoltugu;
                xr.transform.localRotation = Quaternion.identity;
                sb.AppendLine("XR Origin sofor koltugunda " + V(xr.transform.position));
            }
        }

        // bisikletli
        var bis = GameObject.Find("Bisikletli");
        if (bis != null)
        {
            Undo.RecordObject(bis.transform, "Bisiklet");
            foreach (var c in new Component[] { bis.GetComponent<MeshRenderer>(), bis.GetComponent<MeshFilter>(), bis.GetComponent<CapsuleCollider>() })
                if (c != null) Undo.DestroyObjectImmediate(c);
            bis.transform.SetPositionAndRotation(BisikletBaslangic, Quaternion.Euler(0, 90, 0));
            bis.transform.localScale = Vector3.one;
            if (bis.transform.Find("Bisiklet_Model") == null)
            {
                var bp = AssetDatabase.FindAssets("t:Prefab", new[] { BisikletKlasoru });
                var g = Koy(AssetDatabase.GUIDToAssetPath(bp[0]), bis.transform, Vector3.zero, 0);
                g.name = "Bisiklet_Model";
                g.transform.localPosition = Vector3.zero;
                g.transform.localRotation = Quaternion.identity;
                g.transform.localScale = Vector3.one * BisikletOlcek;
            }
            sb.AppendLine("bisiklet yerlestirildi " + V(bis.transform.position));
        }

        KorNoktaSurusKurucu.EngelKutulariMenuIcin(sb);   // binalar/ağaçlar/direkler çarpışma kutusu alsın
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(kok.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(kok.scene);
        sb.Insert(0, "T kavsak kuruldu\n");
        Yaz(sb.ToString());
    }

    // ---------------------------------------------------------------
    // 3) Kuşbakışı / sürücü görünümü (Scene penceresi kamerası)
    // ---------------------------------------------------------------
    [MenuItem("KorNokta/Gorunum - Kusbakisi")]
    public static void Kusbakisi() => SahneKamerasi(new Vector3(0, 0, -15), Quaternion.Euler(90, 0, 0), 70f);

    [MenuItem("KorNokta/Gorunum - Kamyon arkasi")]
    public static void KamyonArkasi()
    {
        var ks = GameObject.Find("Kamyon_Sistemi");
        var p = ks != null ? ks.transform.position : Vector3.zero;
        SahneKamerasi(p + new Vector3(10, 1, -3), Quaternion.Euler(22, 105, 0), 18f);
    }

    [MenuItem("KorNokta/Gorunum - Sofor gozu")]
    public static void SoforGozu()
    {
        var ks = GameObject.Find("Kamyon_Sistemi");
        if (ks == null) return;
        var goz = ks.transform.TransformPoint(SoforKoltugu + new Vector3(0, 1.2f, 0));
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        sv.orthographic = false;
        sv.LookAt(goz + ks.transform.forward * 0.5f, ks.transform.rotation, 0.5f);
        sv.Repaint();
    }

    static void SahneKamerasi(Vector3 hedef, Quaternion rot, float boyut)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        sv.orthographic = false;
        sv.LookAt(hedef, rot, boyut);
        sv.Repaint();
    }

    // ---------------------------------------------------------------
    // yardımcılar
    // ---------------------------------------------------------------
    static Transform Alt(GameObject ebeveyn, string ad)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ebeveyn.transform, false);
        return g.transform;
    }

    static GameObject Koy(string yol, Transform ebeveyn, Vector3 konum, float yAcisi)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (p == null) { Debug.LogWarning("[KorNokta] prefab yok: " + yol); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(p, ebeveyn);
        g.transform.position = konum;
        g.transform.rotation = Quaternion.Euler(0, yAcisi, 0);
        Undo.RegisterCreatedObjectUndo(g, "Koy");
        return g;
    }

    static Transform YerelAyarla(Transform ebeveyn, string ad, Vector3 yerel)
    {
        var t = ebeveyn.Find(ad);
        if (t == null) return null;
        Undo.RecordObject(t, ad);
        t.localPosition = yerel;
        return t;
    }
    public static Bounds Sinir(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        // prefab varlıkları için Renderer.bounds güvenilir değil; mesh sınırlarını elle dönüştür
        bool ilk = true;
        Bounds b = new Bounds();
        foreach (var r in rs)
        {
            var mf = r.GetComponent<MeshFilter>();
            Mesh mesh = mf != null ? mf.sharedMesh : (r is SkinnedMeshRenderer smr ? smr.sharedMesh : null);
            if (mesh == null) continue;
            var mb = mesh.bounds;
            var m = go.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var k = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = m.MultiplyPoint3x4(k);
                if (ilk) { b = new Bounds(w, Vector3.zero); ilk = false; } else b.Encapsulate(w);
            }
        }
        return b;
    }

    static void Hiyerarsi(StringBuilder sb, string yol)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (p == null) { sb.AppendLine("bulunamadi: " + yol); return; }
        sb.AppendLine("-- " + yol);
        foreach (var t in p.GetComponentsInChildren<Transform>(true))
        {
            var mf = t.GetComponent<MeshFilter>();
            string boyut = mf != null && mf.sharedMesh != null ? " mesh " + V(Vector3.Scale(mf.sharedMesh.bounds.size, t.lossyScale)) + " mmerkez " + V(mf.sharedMesh.bounds.center) : "";
            sb.AppendLine($"   {Yol(t, p.transform)} | lpos {V(t.localPosition)} | lrot {V(t.localEulerAngles)} | lscale {V(t.localScale)}{boyut}");
        }
    }

    static void SahneAgaci(StringBuilder sb, Transform t, int d)
    {
        string bilesen = "";
        foreach (var c in t.GetComponents<Component>()) if (c != null && !(c is Transform)) bilesen += c.GetType().Name + ",";
        sb.AppendLine($"{new string(' ', d * 2)}{t.name} | aktif {t.gameObject.activeSelf} | pos {V(t.position)} | rot {V(t.eulerAngles)} | lscale {V(t.localScale)} | {bilesen}");
        if (d < 3) foreach (Transform c in t) SahneAgaci(sb, c, d + 1);
    }

    static string Yol(Transform t, Transform kok)
    {
        string s = t.name;
        while (t != kok && t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    public static string V(Vector3 v) => $"({v.x:0.###}, {v.y:0.###}, {v.z:0.###})";

    public static void Yaz(string metin)
    {
        Directory.CreateDirectory("Temp");
        File.WriteAllText(RaporDosyasi, metin);
        Debug.Log("[KorNokta] " + (metin.Length > 300 ? metin.Substring(0, 300) + "..." : metin));
    }
}
#endif
