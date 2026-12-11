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

    // --- yol kesiti (yol ekseninden dışa doğru) ---
    // | kaldırım 3 | park 3.3 | şerit 5 || şerit 5 | park 3.3 | kaldırım 3 |
    // Paket araçları gerçeğin ~1.4 katı olduğu için şerit ve park genişlikleri de o oranda.
    public const float SeritGenisligi = 5f;
    public const float ParkGenisligi = 3.3f;
    public const float KaldirimGenisligi = 3f;
    public const float AsfaltYariGenislik = SeritGenisligi + ParkGenisligi;              // 8.3
    public const float YolDisKenari = AsfaltYariGenislik + KaldirimGenisligi;           // 11.3
    const float KaldirimUstu = 0.35f;                                                   // bordür yolun 15 cm üstünde
    // ana yol üzerinde ışıklı yaya geçitleri (kavşaktan uzakta, görüntü için)
    static readonly float[] IsikliGecitler = { -100f, 70f };
    const float GecitGenisligi = 4f;
    // küçük trafik ışığının yüzü yerel +Z yönünde varsayılır; görsel kontrolden sonra gerekirse 180 eklenir
    const float IsikYuzuDogu = 270f;   // yüz -X'e (batıdan gelen sürücüye) bakar
    const float IsikYuzuBati = 90f;    // yüz +X'e (doğudan gelen sürücüye) bakar
    static bool GecitYakini(float x, float pay) { foreach (var g in IsikliGecitler) if (Mathf.Abs(x - g) < pay) return true; return false; }

    public const float KamyonSeritKonumu = 2.2f;      // kamyon şeridin sol (orta çizgiye yakın) tarafında
    public const float BisikletSeritKonumu = 4.6f;    // bisikletli şeridin sağ kenarında, park eden araçların yanında

    static readonly Vector3 KamyonBaslangic = new Vector3(-45f, YolUstu, -KamyonSeritKonumu);
    static readonly Vector3 BisikletBaslangic = new Vector3(-36f, YolUstu, -BisikletSeritKonumu);
    const string KamyonPrefab = SehirKlasoru + "/Prefab/Vehicles/Vehicle with Separated Wheels/Vehicle_Container_color02_separate.prefab";
    static readonly Vector3 SoforKoltugu = new Vector3(-0.9f, 1.6f, 3.0f);   // kamyonun yerel ekseninde (sol direksiyon)
    const float KaldirimMerkezi = AsfaltYariGenislik + KaldirimGenisligi * 0.5f;   // yol ekseninden kaldırım ortasına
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

        // yollar: paket parçaları sabit genişlikte olduğu için yol kesiti burada ölçülü olarak kurulur
        YolKur(yollar);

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
        const float KaldirimDisKenari = YolDisKenari;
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
            if (!GecitYakini(x, 12f)) Koy(lamba, lambalar, new Vector3(x, KaldirimUstu, KaldirimMerkezi), 90f);
            // güney kaldırımı yan yolun ağzında kesik: köşeye lamba koyma (dönen kamyon çarpmasın)
            if (Mathf.Abs(x + 8f) > YolDisKenari + 6f && !GecitYakini(x + 8f, 12f)) Koy(lamba, lambalar, new Vector3(x + 8f, KaldirimUstu, -KaldirimMerkezi), 270f);
        }
        for (float z = -20f; z >= -YanYolUzunluk * Kare; z -= 16f)
        {
            Koy(lamba, lambalar, new Vector3(-KaldirimMerkezi, KaldirimUstu, z), 0f);
            Koy(lamba, lambalar, new Vector3(KaldirimMerkezi, KaldirimUstu, z - 8f), 180f);
        }
        // kavşakta dur levhası (yan yoldan gelenler için)
        Koy(SehirKlasoru + "/Prefab/Props/Props_Traffic Sign_stop.prefab", lambalar, new Vector3(KaldirimMerkezi, KaldirimUstu, -(YolDisKenari + 1f)), 180f);

        // ışıklı yaya geçitleri: her yön için tek trafik ışığı (lambaları dikey dizili küçük model),
        // gelen trafiğin sağında, kaldırımın yol kenarında ve geçitten önce; yüzü gelen sürücüye dönük
        var isiklar = Alt(kok, "Trafik_Isiklari");
        string isik = SehirKlasoru + "/Prefab/Props/Props_Traffic Signal_small.prefab";
        float kenar = AsfaltYariGenislik + 0.7f;
        foreach (var g in IsikliGecitler)
        {
            float d = GecitGenisligi * 0.5f + 2.5f;
            Koy(isik, isiklar, new Vector3(g - d, KaldirimUstu, -kenar), IsikYuzuDogu);   // doğuya gidenler (batıdan gelir)
            Koy(isik, isiklar, new Vector3(g + d, KaldirimUstu, kenar), IsikYuzuBati);    // batıya gidenler (doğudan gelir)
        }

        // park halindeki araçlar: sürüş rotalarını kapatmayan kaldırım kenarları
        //  - ana yolun kuzey kenarı (batıya giden şeridin sağı), kavşak çevresi boş
        //  - yan yolun doğu kenarı (kuzeye giden şeridin sağı)
        // Güney kenar boş bırakıldı: bisikletli ve kamyon orada gidiyor.
        var parklar = Alt(kok, "Park_Araclari");
        string aracKlasoru = SehirKlasoru + "/Prefab/Vehicles/Vehicle with Static Wheels/";
        string[] parkAraclari = { "Vehicle_Car_color01", "Vehicle_Car_color02", "Vehicle_Car_color03", "Vehicle_SUV_color01",
                                  "Vehicle_SUV_color02", "Vehicle_SUV_color03", "Vehicle_Pick up Truck_color01", "Vehicle_Pick up Truck_color02", "Vehicle_Taxi" };
        const float ParkKenari = SeritGenisligi + ParkGenisligi * 0.5f;   // park şeridinin ortası
        float ParkSirasi(float bas, float son, System.Func<float, Vector3> konum, float aci)
        {
            float t = bas;
            while (t < son)
            {
                if (rnd.NextDouble() < 0.3) { t += 7f; continue; }   // arada boş park yerleri
                if (GecitYakini(konum(t).x, 12f) && Mathf.Abs(konum(t).z) > 1f && Mathf.Abs(konum(t).x) > 1f) { t += 7f; continue; }   // ışıklı geçit önü boş
                // sabit tekerlekli modellerin merkezi kaymış: gövdenin ortası park şeridinin ortasına gelsin
                string aracYolu = aracKlasoru + parkAraclari[rnd.Next(parkAraclari.Length)] + ".prefab";
                var sinir = Sinir(AssetDatabase.LoadAssetAtPath<GameObject>(aracYolu));
                Vector3 kayma = Quaternion.Euler(0, aci, 0) * sinir.center;
                kayma.y = 0f;
                var hedef = konum(t) - kayma;
                hedef.y = YolUstu - sinir.min.y;              // tekerlekler yola otursun
                Koy(aracYolu, parklar, hedef, aci);
                t += 7.5f + (float)rnd.NextDouble() * 1.5f;
            }
            return t;
        }
        float anaSon = AnaYolUzunluk * Kare;
        float kavsakBosluk = YolDisKenari + 10f;   // kavşağın çevresi ve yaya geçitleri boş
        // ana yol: kuzey kenar (batıya giden şeridin sağı) ve güney kenar (doğuya giden şeridin sağı)
        ParkSirasi(-anaSon + 8f, -kavsakBosluk, x => new Vector3(x, YolUstu, ParkKenari), 270f);
        ParkSirasi(kavsakBosluk, anaSon - 8f, x => new Vector3(x, YolUstu, ParkKenari), 270f);
        ParkSirasi(-anaSon + 8f, -kavsakBosluk, x => new Vector3(x, YolUstu, -ParkKenari), 90f);
        ParkSirasi(kavsakBosluk, anaSon - 8f, x => new Vector3(x, YolUstu, -ParkKenari), 90f);
        // yan yol: iki kenar
        ParkSirasi(kavsakBosluk, YanYolUzunluk * Kare - 8f, d => new Vector3(ParkKenari, YolUstu, -d), 0f);
        ParkSirasi(kavsakBosluk, YanYolUzunluk * Kare - 8f, d => new Vector3(-ParkKenari, YolUstu, -d), 180f);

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
    // ---------------------------------------------------------------
    // Yol kesiti: asfalt, şerit çizgileri, park şeridi çizgileri, kaldırımlar, yaya geçitleri.
    // Ana yol X ekseninde, yan yol kavşaktan güneye.
    // ---------------------------------------------------------------
    static void YolKur(Transform yollar)
    {
        var asfalt = YolMat("Yol_Asfalt", new Color(0.23f, 0.24f, 0.26f), 0.15f);
        var kaldirim = YolMat("Yol_Kaldirim", new Color(0.66f, 0.66f, 0.64f), 0.05f);
        var bordur = YolMat("Yol_Bordur", new Color(0.8f, 0.8f, 0.78f), 0.05f);
        var cizgi = YolMat("Yol_Cizgi", new Color(0.95f, 0.95f, 0.92f), 0.1f);

        float A = AsfaltYariGenislik, D = YolDisKenari;
        float anaUc = AnaYolUzunluk * Kare + Kare * 0.5f;      // ana yolun ucu
        float yanUc = YanYolUzunluk * Kare + Kare * 0.5f;      // yan yolun ucu
        const float cY = YolUstu + 0.005f;                    // çizgi yüksekliği

        // asfalt
        Blok(yollar, "Asfalt_Ana", new Vector3(0, YolUstu * 0.5f, 0), new Vector3(anaUc * 2f, YolUstu, A * 2f), asfalt);
        Blok(yollar, "Asfalt_Yan", new Vector3(0, YolUstu * 0.5f, -(A + yanUc) * 0.5f), new Vector3(A * 2f, YolUstu, yanUc - A), asfalt);

        // kaldırımlar (yolun 15 cm üstünde) + bordür taşı
        float kY = KaldirimUstu * 0.5f;
        void Kaldirim(string ad, Vector3 merkez, Vector3 boyut) => Blok(yollar, ad, merkez, boyut, kaldirim);
        Kaldirim("Kaldirim_Kuzey", new Vector3(0, kY, (A + D) * 0.5f), new Vector3(anaUc * 2f, KaldirimUstu, D - A));
        Kaldirim("Kaldirim_Guney_Bati", new Vector3(-(A + anaUc) * 0.5f, kY, -(A + D) * 0.5f), new Vector3(anaUc - A, KaldirimUstu, D - A));
        Kaldirim("Kaldirim_Guney_Dogu", new Vector3((A + anaUc) * 0.5f, kY, -(A + D) * 0.5f), new Vector3(anaUc - A, KaldirimUstu, D - A));
        Kaldirim("Kaldirim_Yan_Bati", new Vector3(-(A + D) * 0.5f, kY, -(D + yanUc) * 0.5f), new Vector3(D - A, KaldirimUstu, yanUc - D));
        Kaldirim("Kaldirim_Yan_Dogu", new Vector3((A + D) * 0.5f, kY, -(D + yanUc) * 0.5f), new Vector3(D - A, KaldirimUstu, yanUc - D));
        const float bG = 0.25f;   // bordür genişliği
        Blok(yollar, "Bordur_Kuzey", new Vector3(0, kY + 0.01f, A + bG * 0.5f), new Vector3(anaUc * 2f, KaldirimUstu + 0.02f, bG), bordur);
        Blok(yollar, "Bordur_Guney_Bati", new Vector3(-(A + anaUc) * 0.5f, kY + 0.01f, -A - bG * 0.5f), new Vector3(anaUc - A, KaldirimUstu + 0.02f, bG), bordur);
        Blok(yollar, "Bordur_Guney_Dogu", new Vector3((A + anaUc) * 0.5f, kY + 0.01f, -A - bG * 0.5f), new Vector3(anaUc - A, KaldirimUstu + 0.02f, bG), bordur);
        Blok(yollar, "Bordur_Yan_Bati", new Vector3(-A - bG * 0.5f, kY + 0.01f, -(A + yanUc) * 0.5f), new Vector3(bG, KaldirimUstu + 0.02f, yanUc - A), bordur);
        Blok(yollar, "Bordur_Yan_Dogu", new Vector3(A + bG * 0.5f, kY + 0.01f, -(A + yanUc) * 0.5f), new Vector3(bG, KaldirimUstu + 0.02f, yanUc - A), bordur);

        // çizgiler
        var cizgiler = new GameObject("Cizgiler").transform;
        cizgiler.SetParent(yollar, false);
        float gecitBas = A + 1f, gecitGen = 4f;                 // yaya geçidi kavşağa bitişik
        float cizgiBas = gecitBas + gecitGen + 1f;               // şerit çizgileri geçitten sonra başlar
        // ana yol: kesikli orta çizgi + şerit/park ayırma çizgileri (iki yanda, kavşak hariç)
        foreach (float yon in new[] { -1f, 1f })
        {
            for (float x = cizgiBas; x < anaUc - 2f; x += 9f)
                if (!GecitYakini(yon * (x + 2f), GecitGenisligi + 5f))
                    Blok(cizgiler, "Orta", new Vector3(yon * (x + 2f), cY, 0), new Vector3(4f, 0.01f, 0.18f), cizgi);
            // park çizgileri: ışıklı geçitlerde kesilir
            var kesimler = new System.Collections.Generic.List<float> { cizgiBas };
            foreach (var g in IsikliGecitler)
                if (Mathf.Sign(g) == yon) { kesimler.Add(Mathf.Abs(g) - GecitGenisligi * 0.5f - 0.5f); kesimler.Add(Mathf.Abs(g) + GecitGenisligi * 0.5f + 0.5f); }
            kesimler.Add(anaUc);
            kesimler.Sort();
            for (int i = 0; i + 1 < kesimler.Count; i += 2)
            {
                float orta = yon * (kesimler[i] + kesimler[i + 1]) * 0.5f, uzun = kesimler[i + 1] - kesimler[i];
                Blok(cizgiler, "Park_Cizgisi_K", new Vector3(orta, cY, SeritGenisligi), new Vector3(uzun, 0.01f, 0.14f), cizgi);
                Blok(cizgiler, "Park_Cizgisi_G", new Vector3(orta, cY, -SeritGenisligi), new Vector3(uzun, 0.01f, 0.14f), cizgi);
            }
        }
        // ana yolun orta şeridi kavşak boyunca da devam eder; kuzey park çizgisi kesilmez (yan yol yalnızca güneyde)
        foreach (float x in new[] { -8.15f, 0f, 8.15f })
            Blok(cizgiler, "Orta", new Vector3(x, cY, 0), new Vector3(4f, 0.01f, 0.18f), cizgi);
        Blok(cizgiler, "Park_Cizgisi_K", new Vector3(0, cY, SeritGenisligi), new Vector3(cizgiBas * 2f, 0.01f, 0.14f), cizgi);
        // yan yol: orta çizgi geçitten 3 m geride başlar
        for (float z = cizgiBas + 3f; z < yanUc - 2f; z += 9f)
            Blok(cizgiler, "Orta_Yan", new Vector3(0, cY, -(z + 2f)), new Vector3(0.18f, 0.01f, 4f), cizgi);
        float yOrta = -(cizgiBas + yanUc) * 0.5f, yUzun = yanUc - cizgiBas;
        Blok(cizgiler, "Park_Cizgisi_Yan_D", new Vector3(SeritGenisligi, cY, yOrta), new Vector3(0.14f, 0.01f, yUzun), cizgi);
        Blok(cizgiler, "Park_Cizgisi_Yan_B", new Vector3(-SeritGenisligi, cY, yOrta), new Vector3(0.14f, 0.01f, yUzun), cizgi);

        // yaya geçitleri: kavşağın batı, doğu ve güney ağzında
        void Gecit(Vector3 merkez, bool xBoyunca)
        {
            // çizgiler yolun karşısına uzanır, aralarında boşluk
            for (float t = -A + 0.6f; t <= A - 0.6f; t += 1.2f)
            {
                var p = xBoyunca ? new Vector3(merkez.x + t, cY, merkez.z) : new Vector3(merkez.x, cY, merkez.z + t);
                var o = xBoyunca ? new Vector3(0.6f, 0.01f, gecitGen) : new Vector3(gecitGen, 0.01f, 0.6f);
                Blok(cizgiler, "Gecit", p, o, cizgi);
            }
        }
        float gm = gecitBas + gecitGen * 0.5f;
        // kavşakta yalnızca yan yolun ağzında geçit (ana yol boyunca yürüyenler yan yolu buradan geçer);
        // ana yolu kesen geçitler kavşaktan uzakta, ışıklı (aşağıda)
        Gecit(new Vector3(0, 0, -gm), true);

        // ışıklı yaya geçitleri + her iki yön için dur çizgisi
        foreach (var g in IsikliGecitler)
        {
            Gecit(new Vector3(g, 0, 0), false);
            float d = GecitGenisligi * 0.5f + 1.5f;
            Blok(cizgiler, "Dur_Cizgisi_Dogu", new Vector3(g - d, cY, -SeritGenisligi * 0.5f), new Vector3(0.45f, 0.01f, SeritGenisligi), cizgi);   // doğuya gidenler
            Blok(cizgiler, "Dur_Cizgisi_Bati", new Vector3(g + d, cY, SeritGenisligi * 0.5f), new Vector3(0.45f, 0.01f, SeritGenisligi), cizgi);    // batıya gidenler
        }
    }

    static void Blok(Transform ebeveyn, string ad, Vector3 merkez, Vector3 boyut, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        Object.DestroyImmediate(g.GetComponent<Collider>());   // zemin engel değil
        g.transform.SetParent(ebeveyn, false);
        g.transform.position = merkez;
        g.transform.localScale = boyut;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        g.isStatic = true;
    }

    static Material YolMat(string ad, Color renk, float parlaklik)
    {
        const string klasor = "Assets/Materials/Yol";
        string yol = $"{klasor}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(klasor)) AssetDatabase.CreateFolder("Assets/Materials", "Yol");
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", renk);
        m.SetFloat("_Smoothness", parlaklik);
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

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
