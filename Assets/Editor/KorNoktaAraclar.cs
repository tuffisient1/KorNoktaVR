using System.Collections.Generic;
using System.IO;
using System.Text;
using KorNokta.Surus;
using UnityEditor;
using UnityEngine;

// Menü: KorNokta/11 - Gercekci kamyon, KorNokta/12 - Gercekci park araclari
// Asset Store paketleri: Garbage Truck HQ (KrazyFX), Compact Car 1993 (Ozgur Saral) — ücretsiz.
// Eski modeller silinmez, gizlenir.
public static class KorNoktaAraclar
{
    const string KamyonPrefab = "Assets/Garbage_Truck/Prefab/Garbage_truck_no_damage.prefab";
    const string ArabaFbx = "Assets/compact_car_1993/compact_car_1993.FBX";
    const string MatKlasor = "Assets/Materials/Gercekci/Arac";
    const float KamyonBoyu = 9.1f;

    // ------------------------------------------------------------------ Kamyon
    [MenuItem("KorNokta/11 - Gercekci kamyon")]
    static void Kamyon()
    {
        var sb = new StringBuilder();
        var ks = GameObject.Find("Kamyon_Sistemi");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KamyonPrefab);
        if (ks == null || prefab == null) { Debug.LogError("[KorNokta] Kamyon_Sistemi ya da kamyon paketi yok"); return; }
        var t = ks.transform;
        Klasor();

        // eski model gizlenir
        var eski = t.Find("Kamyon_Model");
        if (eski != null) eski.gameObject.SetActive(false);
        var onceki = t.Find("Kamyon_Model_Gercekci");
        if (onceki != null) Object.DestroyImmediate(onceki.gameObject);

        var kap = new GameObject("Kamyon_Model_Gercekci").transform;
        kap.SetParent(t, false);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, kap);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.identity;
        m.transform.localScale = Vector3.one;

        Bounds b = YerelSinir(m, kap);
        float olcek = KamyonBoyu / b.size.z;
        m.transform.localScale = Vector3.one * olcek;
        b = YerelSinir(m, kap);
        // tekerlekler yere, gövde ortası çarpışma kutusunun ortasına
        m.transform.localPosition = new Vector3(-b.center.x, -b.min.y, 0.15f - b.center.z);
        b = YerelSinir(m, kap);
        sb.AppendLine($"kamyon olcek {olcek:0.00} sinir {b.center} {b.size}");

        MalzemeleriCevir(m);

        // tekerlekler: dönme merkezlerine pivot koy, KamyonHareketi adlarından bulur
        var tekerler = new List<Renderer>();
        foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("tire")) tekerler.Add(r);
        int arka = 0;
        foreach (var r in tekerler)
        {
            Vector3 c = kap.InverseTransformPoint(r.bounds.center);
            bool on = c.z > 0.15f;
            string ad = on ? (c.x < 0 ? "Wheel_FL" : "Wheel_FR") : "Wheel_R" + (++arka);
            var pivot = new GameObject(ad).transform;
            pivot.SetParent(r.transform.parent, false);
            pivot.position = r.bounds.center;
            pivot.rotation = kap.rotation;
            r.transform.SetParent(pivot, true);
            sb.AppendLine($"teker {ad} {c}");
        }
        float onZ = 0, arkaZ = 0; int nOn = 0, nArka = 0;
        foreach (Transform p in m.GetComponentsInChildren<Transform>(true))
        {
            if (!p.name.StartsWith("Wheel_")) continue;
            float z = kap.InverseTransformPoint(p.position).z;
            if (p.name.StartsWith("Wheel_F")) { onZ += z; nOn++; } else { arkaZ += z; nArka++; }
        }
        var h = ks.GetComponent<KamyonHareketi>();
        if (h != null && nOn > 0 && nArka > 0)
        {
            onZ /= nOn; arkaZ /= nArka;
            h.model = kap;
            h.dingilMesafesi = onZ - arkaZ;
            h.arkaDingilZ = arkaZ;
            if (tekerler.Count > 0) h.tekerYaricapi = tekerler[0].bounds.size.y * 0.5f;
            EditorUtility.SetDirty(h);
            sb.AppendLine($"dingil {h.dingilMesafesi:0.00} arka {arkaZ:0.00} teker r {h.tekerYaricapi:0.00}");
        }

        // kabin: bizim direksiyon/koltuk/gösterge modelin direksiyonuna taşınır, kutu duvarlar gizlenir
        var kabin = t.Find("Kabin_Ic");
        Renderer modelSimit = null;
        foreach (var r in m.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("sterring_wheel")) modelSimit = r;
        var mil = kabin != null ? kabin.Find("Direksiyon_Mili") : null;
        if (kabin != null && mil != null && modelSimit != null)
        {
            Vector3 fark = modelSimit.bounds.center - mil.position;
            // bizim milin merkezi simidin ortası; modelinkiyle çakıştır
            kabin.position += fark;
            modelSimit.enabled = false;
            foreach (var ad in new[] { "Taban", "Tavan", "Arka_Duvar", "Torpido", "Kapi_Sol", "Kapi_Sag", "A_Direk_Sol", "A_Direk_Sag",
                                        "B_Direk_Sol", "B_Direk_Sag", "Koltuk_Oturak", "Koltuk_Sirt", "Yolcu_Koltugu" })
            {
                var k = kabin.Find(ad);
                if (k != null && k.TryGetComponent<Renderer>(out var kr)) kr.enabled = false;
            }
            sb.AppendLine($"kabin kaydirildi {fark}");
            // göz: direksiyon merkezinin 0,6 m arkası ve 0,55 m üstü (RolYoneticisi gözü koltuk + 1,15 m'ye koyar)
            var koltuk = kabin.Find("Sofor_Koltugu");
            if (koltuk != null)
            {
                Vector3 g = mil.position - t.forward * 0.6f + Vector3.up * 0.55f;
                koltuk.position = g - Vector3.up * 1.15f;
                sb.AppendLine($"goz {g}");
            }
        }

        // dış sinyal lambaları kaportaya: ön tampon köşeleri, ön çamurluk yanları, arka köşeler
        Bounds kabinB = b;
        foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("front_cab")) kabinB = YerelSinirR(r, kap);
        var sinyal = t.Find("Sinyal_Lambalari");
        if (sinyal != null)
        {
            float kx = kabinB.extents.x;
            foreach (Transform l in sinyal)
            {
                float x = l.localPosition.x < 0 ? -1f : 1f;
                if (l.name.StartsWith("On_")) l.localPosition = new Vector3(x * (kx - 0.2f), b.min.y + 0.95f, b.max.z - 0.06f);
                else if (l.name.StartsWith("Arka_")) l.localPosition = new Vector3(x * (b.extents.x - 0.35f), b.min.y + 0.9f, b.min.z + 0.05f);
                else if (l.name.StartsWith("Yan_")) l.localPosition = new Vector3(x * (kx + 0.01f), b.min.y + 1.2f, onZ + 0.95f);
            }
        }
        // ayna yer tutucuları (Öğrenci 3) yerinde kalır ama görünmez; kamyonun kendi aynaları var
        foreach (var ad in new[] { "Sag_Ayna", "Sol_Ayna" })
        {
            var a = t.Find(ad);
            if (a != null && a.TryGetComponent<Renderer>(out var ar)) ar.enabled = false;
        }
        TorpidoOklari(ks, kabin);

        // aynalar ve çarpışma kutusu
        SetLocal(t, "Sag_Ayna", new Vector3(kabinB.extents.x + 0.3f, b.min.y + 2.6f, kabinB.min.z + 0.6f));
        SetLocal(t, "Sol_Ayna", new Vector3(-kabinB.extents.x - 0.3f, b.min.y + 2.6f, kabinB.min.z + 0.6f));
        if (ks.TryGetComponent<BoxCollider>(out var bc))
        {
            float alt = 0.5f;
            bc.center = new Vector3(0, alt + (b.max.y - alt) * 0.5f, b.center.z);
            bc.size = new Vector3(b.size.x + 0.1f, b.max.y - alt, b.size.z);
            EditorUtility.SetDirty(bc);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        File.WriteAllText("Temp/KamyonRapor.txt", sb.ToString());
        Debug.Log("[KorNokta] Gercekci kamyon kuruldu. " + sb);
    }

    static Bounds YerelSinirR(Renderer r, Transform uzay)
    {
        var wb = r.bounds; Bounds b = default; bool ilk = true;
        for (int k = 0; k < 8; k++)
        {
            var p = new Vector3((k & 1) == 0 ? wb.min.x : wb.max.x, (k & 2) == 0 ? wb.min.y : wb.max.y, (k & 4) == 0 ? wb.min.z : wb.max.z);
            var lp = uzay.InverseTransformPoint(p);
            if (ilk) { b = new Bounds(lp, Vector3.zero); ilk = false; } else b.Encapsulate(lp);
        }
        return b;
    }

    // Torpidoda hız göstergesinin iki yanında yanıp sönen ok biçimli sinyal göstergeleri
    static void TorpidoOklari(GameObject ks, Transform kabin)
    {
        if (kabin == null) return;
        var sinyal = ks.GetComponent<SinyalSistemi>();
        var yazi = kabin.Find("Hiz_Gostergesi");
        if (sinyal == null || yazi == null) return;
        Material sonuk = null;
        var eskiSol = kabin.Find("Gosterge_Sinyal_Sol");
        if (eskiSol != null) { var er = eskiSol.GetComponent<Renderer>(); sonuk = er.sharedMaterial; er.enabled = false; }
        var eskiSag = kabin.Find("Gosterge_Sinyal_Sag");
        if (eskiSag != null) eskiSag.GetComponent<Renderer>().enabled = false;
        if (sonuk == null) { File.WriteAllText("Temp/OkRapor.txt", "sonuk yok"); return; }

        var milT = kabin.Find("Direksiyon_Mili");
        var koltukT = kabin.Find("Sofor_Koltugu");
        Vector3 F = ks.transform.forward, R = ks.transform.right;
        Vector3 panelMerkez = milT != null ? milT.position + F * 0.12f + Vector3.up * 0.145f + R * 0.4f : yazi.position;
        Vector3 goz = koltukT != null ? koltukT.position + Vector3.up * 1.15f : panelMerkez - F;
        Quaternion bakis = Quaternion.LookRotation(panelMerkez - goz, Vector3.up);
        var sol = new List<Renderer>(); var sag = new List<Renderer>();
        foreach (var r in sinyal.solLambalar) if (r != null && r.transform.parent != null && !r.transform.parent.name.StartsWith("Ok_")) sol.Add(r);
        foreach (var r in sinyal.sagLambalar) if (r != null && r.transform.parent != null && !r.transform.parent.name.StartsWith("Ok_")) sag.Add(r);

        foreach (var yon in new[] { -1f, 1f })
        {
            string ad = yon < 0 ? "Ok_Sol" : "Ok_Sag";
            var eski = kabin.Find(ad);
            if (eski != null) Object.DestroyImmediate(eski.gameObject);
            var ok = new GameObject(ad).transform;
            ok.SetParent(kabin, false);
            ok.rotation = bakis;
            ok.position = panelMerkez + (bakis * Vector3.right) * (0.065f * yon) - (bakis * Vector3.forward) * 0.012f;
            // "<" ya da ">": iki çubuk
            for (int i = 0; i < 2; i++)
            {
                float yy = i == 0 ? 0.017f : -0.017f;
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.name = "Cubuk" + i;
                c.transform.SetParent(ok, false);
                c.transform.localPosition = new Vector3(yon < 0 ? 0.017f : -0.017f, yy, 0f);
                float aci = (yon < 0) == (i == 0) ? -45f : 45f;
                c.transform.localRotation = Quaternion.Euler(0f, 0f, aci);
                c.transform.localScale = new Vector3(0.014f, 0.055f, 0.012f);
                var r = c.GetComponent<Renderer>();
                r.sharedMaterial = sonuk;
                (yon < 0 ? sol : sag).Add(r);
            }
        }
        // sinyal kapalıyken de görünen koyu yeşil gösterge paneli
        var panelEski = kabin.Find("Ok_Panel");
        if (panelEski != null) Object.DestroyImmediate(panelEski.gameObject);
        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        panel.name = "Ok_Panel";
        panel.transform.SetParent(kabin, false);
        panel.transform.position = panelMerkez;
        panel.transform.rotation = bakis;
        panel.transform.localScale = new Vector3(0.18f, 0.075f, 0.006f);
        string pYol = "Assets/Materials/Gercekci/Arac/Gosterge_Panel.mat";
        var pm = AssetDatabase.LoadAssetAtPath<Material>(pYol);
        if (pm == null) { pm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(pm, pYol); }
        pm.SetColor("_BaseColor", new Color(0.03f, 0.06f, 0.04f));
        pm.EnableKeyword("_EMISSION");
        pm.SetColor("_EmissionColor", new Color(0.01f, 0.03f, 0.015f));
        pm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(pm);
        panel.GetComponent<Renderer>().sharedMaterial = pm;

        sinyal.solLambalar = sol.ToArray();
        sinyal.sagLambalar = sag.ToArray();
        EditorUtility.SetDirty(sinyal);
        var rp = new StringBuilder();
        rp.AppendLine($"yazi {yazi.position} rot {yazi.eulerAngles} olcek {yazi.lossyScale}");
        foreach (var ad in new[] { "Ok_Sol", "Ok_Sag", "Ok_Panel", "Direksiyon_Mili", "Sofor_Koltugu" })
        { var o = kabin.Find(ad); rp.AppendLine(o == null ? ad + " YOK" : $"{ad} {o.position} aktif {o.gameObject.activeInHierarchy} olcek {o.lossyScale}"); }
        rp.AppendLine($"kabin olcek {kabin.lossyScale} sonuk {(sonuk ? sonuk.name : "-")}");
        File.WriteAllText("Temp/OkRapor.txt", rp.ToString());
    }

    static void SetLocal(Transform t, string ad, Vector3 p) { var c = t.Find(ad); if (c != null) c.localPosition = p; }

    // ------------------------------------------------------------------ Park halindeki araçlar
    [MenuItem("KorNokta/12 - Gercekci park araclari")]
    static void ParkAraclari()
    {
        var ortam = GameObject.Find("Ortam");
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ArabaFbx);
        if (ortam == null || fbx == null) { Debug.LogError("[KorNokta] Ortam ya da araba paketi yok"); return; }
        var park = ortam.transform.Find("Park_Araclari");
        if (park == null) return;
        Klasor();

        string[] renkler = { "white", "gray", "black", "blue", "red", "white", "gray", "green", "yellow", "black", "white", "blue" };
        var mats = new List<Material>();
        foreach (var rk in renkler)
        {
            var kaynak = AssetDatabase.LoadAssetAtPath<Material>($"Assets/compact_car_1993/Materials/compact_car_1993_{rk}.mat");
            if (kaynak != null) mats.Add(Cevir(kaynak));
        }

        var onceki = ortam.transform.Find("Park_Araclari_Gercekci");
        if (onceki != null) Object.DestroyImmediate(onceki.gameObject);
        var kok = new GameObject("Park_Araclari_Gercekci").transform;
        kok.SetParent(ortam.transform, false);

        int i = 0;
        park.gameObject.SetActive(true);
        foreach (Transform eski in park)
        {
            eski.gameObject.SetActive(true);
            var rs = eski.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            Bounds ob = rs[0].bounds; foreach (var r in rs) ob.Encapsulate(r.bounds);
            bool eskiUzunX = ob.size.x > ob.size.z;
            float eskiBoy = Mathf.Max(ob.size.x, ob.size.z);

            var kap = new GameObject("Park_" + i).transform;
            kap.SetParent(kok, false);
            kap.position = new Vector3(ob.center.x, ob.min.y, ob.center.z);
            kap.rotation = Quaternion.Euler(0f, eskiUzunX ? 90f : 0f, 0f);
            var a = (GameObject)PrefabUtility.InstantiatePrefab(fbx, kap);
            a.transform.localPosition = Vector3.zero;
            // modelin uzun ekseni kabın Z'sine gelsin
            Bounds yb = YerelSinir(a, kap);
            if (yb.size.x > yb.size.z) a.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * a.transform.localRotation;
            if (i % 2 == 1) a.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * a.transform.localRotation;
            yb = YerelSinir(a, kap);
            float olcek = (eskiBoy * 0.95f) / Mathf.Max(0.01f, yb.size.z);
            a.transform.localScale *= olcek;
            yb = YerelSinir(a, kap);
            a.transform.localPosition -= new Vector3(yb.center.x, yb.min.y, yb.center.z);
            yb = YerelSinir(a, kap);

            var mat = mats.Count > 0 ? mats[i % mats.Count] : null;
            if (mat != null)
                foreach (var r in a.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int k = 0; k < ms.Length; k++) ms[k] = mat;
                    r.sharedMaterials = ms;
                }
            var col = kap.gameObject.AddComponent<BoxCollider>();
            col.center = yb.center; col.size = yb.size;
            kap.gameObject.isStatic = true;
            eski.gameObject.SetActive(false);
            i++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[KorNokta] {i} park araci gercekci modelle degistirildi.");
    }

    // ------------------------------------------------------------------ Yardımcılar
    static void Klasor()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Gercekci")) AssetDatabase.CreateFolder("Assets/Materials", "Gercekci");
        if (!AssetDatabase.IsValidFolder(MatKlasor)) AssetDatabase.CreateFolder("Assets/Materials/Gercekci", "Arac");
    }

    static Bounds YerelSinir(GameObject g, Transform uzay)
    {
        bool ilk = true; Bounds b = default;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var wb = r.bounds;
            Vector3 mn = wb.min, mx = wb.max;
            for (int k = 0; k < 8; k++)
            {
                var p = new Vector3((k & 1) == 0 ? mn.x : mx.x, (k & 2) == 0 ? mn.y : mx.y, (k & 4) == 0 ? mn.z : mx.z);
                var lp = uzay.InverseTransformPoint(p);
                if (ilk) { b = new Bounds(lp, Vector3.zero); ilk = false; } else b.Encapsulate(lp);
            }
        }
        return b;
    }

    static void MalzemeleriCevir(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i] != null) ms[i] = Cevir(ms[i]);
            r.sharedMaterials = ms;
        }
    }

    // Built-in Standard malzemeyi URP Lit'e çevirir (paketler eski boru hattı için hazırlanmış)
    static readonly Dictionary<Material, Material> cevrilen = new Dictionary<Material, Material>();
    static Material Cevir(Material k)
    {
        if (k.shader != null && k.shader.name.StartsWith("Universal Render Pipeline")) return k;
        if (cevrilen.TryGetValue(k, out var hazir) && hazir != null) return hazir;
        string yol = $"{MatKlasor}/{k.name}_URP.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        var ana = k.HasProperty("_MainTex") ? k.GetTexture("_MainTex") : null;
        m.SetTexture("_BaseMap", ana);
        m.SetColor("_BaseColor", k.HasProperty("_Color") ? k.GetColor("_Color") : Color.white);
        var nor = k.HasProperty("_BumpMap") ? k.GetTexture("_BumpMap") : null;
        if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
        var met = k.HasProperty("_MetallicGlossMap") ? k.GetTexture("_MetallicGlossMap") : null;
        if (met != null) { m.SetTexture("_MetallicGlossMap", met); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", k.HasProperty("_GlossMapScale") ? k.GetFloat("_GlossMapScale") : 0.5f); }
        else
        {
            m.SetFloat("_Metallic", k.HasProperty("_Metallic") ? k.GetFloat("_Metallic") : 0f);
            m.SetFloat("_Smoothness", k.HasProperty("_Glossiness") ? k.GetFloat("_Glossiness") : 0.4f);
        }
        bool cam = k.name.ToLowerInvariant().Contains("glass") || (k.HasProperty("_Mode") && k.GetFloat("_Mode") >= 2f);
        if (cam)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var c = m.GetColor("_BaseColor"); c.a = Mathf.Min(c.a, 0.35f); m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.95f);
        }
        EditorUtility.SetDirty(m);
        cevrilen[k] = m;
        return m;
    }
}
