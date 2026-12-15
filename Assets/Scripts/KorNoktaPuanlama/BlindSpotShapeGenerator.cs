using UnityEngine;

[ExecuteInEditMode]
public class BlindSpotShapeGenerator : MonoBehaviour
{
    [Header("Materyal ve Yükseklik")]
    public Material korNoktaMateryali;
    public float hacimYuksekligi = 1.6f;
    public float yerdenYukseklik = 0.05f; 

    [Header("Kamyon Gövde Sýnýrlarý (Merkeze Göre)")]
    public float kamyonYariGenislik = 1.25f;
    public float kabinOnZ = 3.5f;
    public float aynaZ = 2.4f;
    public float kasaArkaZ = -3.5f;

    [Header("1. Ön ve Arka Kör Nokta Boyutlarý")]
    public float onKorNoktaUzunluk = 2.5f;
    public float arkaKorNoktaUzunluk = 3.5f;

    [Header("2. Sol Kör Nokta (Dar Üçgen/Yamuk)")]
    public float solArkaZ = -0.5f;
    public float solDisGenislik = 2.2f;

    [Header("3. Sað Kör Nokta (Geniþ ve Uzun Üçgen/Yamuk)")]
    public float sagArkaZ = -5.5f;
    public float sagDisGenislik = 4.2f;

    [Header("Oluþturulan Bölgeler")]
    public Transform generatedRoot;

    [ContextMenu("Kör Nokta Hacimlerini Oluþtur / Güncelle")]
    public void HacimleriOlustur()
    {
        if (generatedRoot == null)
        {
            Transform existing = transform.Find("GeneratedBlindSpotZones");

            if (existing == null)
            {
                GameObject root = new GameObject("GeneratedBlindSpotZones");
                root.transform.SetParent(transform, false);
                generatedRoot = root.transform;
            }
            else
            {
                generatedRoot = existing;
            }
        }

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = generatedRoot.GetChild(i);

            MeshFilter filter = child.GetComponent<MeshFilter>();

            if (filter != null && filter.sharedMesh != null)
            {
                DestroyImmediate(filter.sharedMesh);
            }

            DestroyImmediate(child.gameObject);
        }

        

        // 1. ÖN KÖR NOKTA (Dikdörtgen)
        BolgeYarat("KorNokta_On", BlindSpotType.Front, new Vector2[]
        {
            new Vector2(-kamyonYariGenislik, kabinOnZ),
            new Vector2( kamyonYariGenislik, kabinOnZ),
            new Vector2( kamyonYariGenislik, kabinOnZ + onKorNoktaUzunluk),
            new Vector2(-kamyonYariGenislik, kabinOnZ + onKorNoktaUzunluk)
        });

        // 2. ARKA KÖR NOKTA (Dikdörtgen)
        BolgeYarat("KorNokta_Arka", BlindSpotType.Rear, new Vector2[]
        {
            new Vector2(-kamyonYariGenislik, kasaArkaZ - arkaKorNoktaUzunluk),
            new Vector2( kamyonYariGenislik, kasaArkaZ - arkaKorNoktaUzunluk),
            new Vector2( kamyonYariGenislik, kasaArkaZ),
            new Vector2(-kamyonYariGenislik, kasaArkaZ)
        });

        // 3. SOL KÖR NOKTA (Sürücü Tarafý - Dar Üçgen)
        BolgeYarat("KorNokta_Sol", BlindSpotType.Left, new Vector2[]
        {
            new Vector2(-kamyonYariGenislik, aynaZ),
            new Vector2(-kamyonYariGenislik, solArkaZ),
            new Vector2(-kamyonYariGenislik - solDisGenislik, solArkaZ + 0.6f)
        });

        // 4. SAÐ KÖR NOKTA (Yolcu Tarafý - Geniþ ve Uzun Üçgen)
        BolgeYarat("KorNokta_Sag", BlindSpotType.Right, new Vector2[]
        {
            new Vector2(kamyonYariGenislik, kabinOnZ - 0.3f),
            new Vector2(kamyonYariGenislik + sagDisGenislik, sagArkaZ),
            new Vector2(kamyonYariGenislik, sagArkaZ + 1.2f)
        });
    }

    private void BolgeYarat(string ad, BlindSpotType tip,Vector2[] tabanNoktalari)
    {
        GameObject obj = new GameObject(ad);
        obj.transform.SetParent(generatedRoot, false);

        MeshFilter mf = obj.AddComponent<MeshFilter>();
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        MeshCollider mc = obj.AddComponent<MeshCollider>();

        Mesh mesh = PrizmaMeshOlustur(tabanNoktalari, yerdenYukseklik, yerdenYukseklik + hacimYuksekligi);
        mesh.name = ad + "_Mesh";

        mf.sharedMesh = mesh;
        if (korNoktaMateryali != null)
            mr.sharedMaterial = korNoktaMateryali;

        
        mc.sharedMesh = mesh;
        mc.convex = true;
        mc.isTrigger = true;

       
        if (System.Type.GetType("BlindSpotZone") != null)
        {
            obj.AddComponent(System.Type.GetType("BlindSpotZone"));
        }

        BlindSpotZone zone = obj.AddComponent<BlindSpotZone>();
        zone.zoneType = tip;
    }

    private Mesh PrizmaMeshOlustur(Vector2[] pts, float altY, float ustY)
    {
        int n = pts.Length;
        Vector3[] vertices = new Vector3[n * 2];

        for (int i = 0; i < n; i++)
        {
            vertices[i] = new Vector3(pts[i].x, altY, pts[i].y);
            vertices[i + n] = new Vector3(pts[i].x, ustY, pts[i].y);
        }

        
        float alan = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 p1 = pts[i];
            Vector2 p2 = pts[(i + 1) % n];
            alan += (p2.x - p1.x) * (p2.y + p1.y);
        }
        bool saatYonu = alan > 0f;

        var tris = new System.Collections.Generic.List<int>();

        
        for (int i = 1; i < n - 1; i++)
        {
            if (saatYonu)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
                tris.Add(n); tris.Add(n + i); tris.Add(n + i + 1);
            }
            else
            {
                tris.Add(0); tris.Add(i); tris.Add(i + 1);
                tris.Add(n); tris.Add(n + i + 1); tris.Add(n + i);
            }
        }

        
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            int b0 = i, b1 = next;
            int t0 = i + n, t1 = next + n;

            if (saatYonu)
            {
                tris.Add(b0); tris.Add(b1); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(t0);
            }
            else
            {
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
            }
        }

        Mesh m = new Mesh();
        m.vertices = vertices;
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}

