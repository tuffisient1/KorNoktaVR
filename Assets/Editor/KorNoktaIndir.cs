using System.IO;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

// Menü: KorNokta/8 - Gercekci varliklari indir
// Poly Haven'dan (CC0, ücretsiz) gerçekçi gökyüzü, doku ve modelleri projeye indirir.
public static class KorNoktaIndir
{
    const string Kok = "Assets/Gercekci/PolyHaven";
    const string Dl = "https://dl.polyhaven.org/file/ph-assets/";

    static readonly string[,] Dosyalar =
    {
        // Gökyüzü
        { "HDRIs/hdr/2k/kloofendal_48d_partly_cloudy_puresky_2k.hdr", "Gokyuzu/kloofendal_48d_partly_cloudy_puresky_2k.hdr" },
        // Asfalt
        { "Textures/jpg/2k/asphalt_02/asphalt_02_diff_2k.jpg", "Asfalt/asphalt_02_diff_2k.jpg" },
        { "Textures/jpg/2k/asphalt_02/asphalt_02_nor_gl_2k.jpg", "Asfalt/asphalt_02_nor_gl_2k.jpg" },
        { "Textures/jpg/2k/asphalt_02/asphalt_02_rough_2k.jpg", "Asfalt/asphalt_02_rough_2k.jpg" },
        { "Textures/jpg/2k/asphalt_02/asphalt_02_ao_2k.jpg", "Asfalt/asphalt_02_ao_2k.jpg" },
        // Kaldırım
        { "Textures/jpg/2k/concrete_pavement/concrete_pavement_diff_2k.jpg", "Kaldirim/concrete_pavement_diff_2k.jpg" },
        { "Textures/jpg/2k/concrete_pavement/concrete_pavement_nor_gl_2k.jpg", "Kaldirim/concrete_pavement_nor_gl_2k.jpg" },
        { "Textures/jpg/2k/concrete_pavement/concrete_pavement_rough_2k.jpg", "Kaldirim/concrete_pavement_rough_2k.jpg" },
        { "Textures/jpg/2k/concrete_pavement/concrete_pavement_ao_2k.jpg", "Kaldirim/concrete_pavement_ao_2k.jpg" },
        // Çim
        { "Textures/jpg/2k/sparse_grass/sparse_grass_diff_2k.jpg", "Cim/sparse_grass_diff_2k.jpg" },
        { "Textures/jpg/2k/sparse_grass/sparse_grass_nor_gl_2k.jpg", "Cim/sparse_grass_nor_gl_2k.jpg" },
        { "Textures/jpg/2k/sparse_grass/sparse_grass_rough_2k.jpg", "Cim/sparse_grass_rough_2k.jpg" },
        // Tuğla
        { "Textures/jpg/2k/red_brick_03/red_brick_03_diff_2k.jpg", "Tugla/red_brick_03_diff_2k.jpg" },
        { "Textures/jpg/2k/red_brick_03/red_brick_03_nor_gl_2k.jpg", "Tugla/red_brick_03_nor_gl_2k.jpg" },
        { "Textures/jpg/2k/red_brick_03/red_brick_03_rough_2k.jpg", "Tugla/red_brick_03_rough_2k.jpg" },
        // Beyaz sıva (bina renk çeşitleri için)
        { "Textures/jpg/2k/white_plaster_02/white_plaster_02_diff_2k.jpg", "Siva/white_plaster_02_diff_2k.jpg" },
        { "Textures/jpg/2k/white_plaster_02/white_plaster_02_nor_gl_2k.jpg", "Siva/white_plaster_02_nor_gl_2k.jpg" },
        // Sokak eşyaları (1k FBX + renk ve normal dokuları)
        { "Models/fbx/1k/planter_box_02/planter_box_02_1k.fbx", "Sokak/planter_box_02/planter_box_02_1k.fbx" },
        { "Models/jpg/1k/planter_box_02/planter_box_02_diff_1k.jpg", "Sokak/planter_box_02/textures/planter_box_02_diff_1k.jpg" },
        { "Models/jpg/1k/planter_box_02/planter_box_02_nor_gl_1k.jpg", "Sokak/planter_box_02/textures/planter_box_02_nor_gl_1k.jpg" },
        { "Models/fbx/1k/planter_box_03/planter_box_03_1k.fbx", "Sokak/planter_box_03/planter_box_03_1k.fbx" },
        { "Models/jpg/1k/planter_box_03/planter_box_03_diff_1k.jpg", "Sokak/planter_box_03/textures/planter_box_03_diff_1k.jpg" },
        { "Models/jpg/1k/planter_box_03/planter_box_03_nor_gl_1k.jpg", "Sokak/planter_box_03/textures/planter_box_03_nor_gl_1k.jpg" },
        { "Models/fbx/1k/painted_wooden_bench/painted_wooden_bench_1k.fbx", "Sokak/painted_wooden_bench/painted_wooden_bench_1k.fbx" },
        { "Models/jpg/1k/painted_wooden_bench/painted_wooden_bench_diff_1k.jpg", "Sokak/painted_wooden_bench/textures/painted_wooden_bench_diff_1k.jpg" },
        { "Models/jpg/1k/painted_wooden_bench/painted_wooden_bench_nor_gl_1k.jpg", "Sokak/painted_wooden_bench/textures/painted_wooden_bench_nor_gl_1k.jpg" },
        { "Models/fbx/1k/metal_trash_can/metal_trash_can_1k.fbx", "Sokak/metal_trash_can/metal_trash_can_1k.fbx" },
        { "Models/jpg/1k/metal_trash_can/metal_trash_can_diff_1k.jpg", "Sokak/metal_trash_can/textures/metal_trash_can_diff_1k.jpg" },
        { "Models/jpg/1k/metal_trash_can/metal_trash_can_nor_gl_1k.jpg", "Sokak/metal_trash_can/textures/metal_trash_can_nor_gl_1k.jpg" },
        { "Models/fbx/1k/utility_box_01/utility_box_01_1k.fbx", "Sokak/utility_box_01/utility_box_01_1k.fbx" },
        { "Models/jpg/1k/utility_box_01/utility_box_01_diff_1k.jpg", "Sokak/utility_box_01/textures/utility_box_01_diff_1k.jpg" },
        { "Models/jpg/1k/utility_box_01/utility_box_01_nor_gl_1k.jpg", "Sokak/utility_box_01/textures/utility_box_01_nor_gl_1k.jpg" },
        { "Models/fbx/1k/shrub_02/shrub_02_1k.fbx", "Sokak/shrub_02/shrub_02_1k.fbx" },
        { "Models/jpg/1k/shrub_02/shrub_02_diff_1k.jpg", "Sokak/shrub_02/textures/shrub_02_diff_1k.jpg" },
        { "Models/jpg/1k/shrub_02/shrub_02_nor_gl_1k.jpg", "Sokak/shrub_02/textures/shrub_02_nor_gl_1k.jpg" },
        { "Models/png/1k/shrub_02/shrub_02_alpha_1k.png", "Sokak/shrub_02/textures/shrub_02_alpha_1k.png" },
        // Sokak lambası
        { "Models/fbx/1k/street_lamp_01/street_lamp_01_1k.fbx", "Lamba/street_lamp_01_1k.fbx" },
        { "Models/jpg/1k/street_lamp_01/street_lamp_01_diff_1k.jpg", "Lamba/textures/street_lamp_01_diff_1k.jpg" },
        { "Models/jpg/1k/street_lamp_01/street_lamp_01_nor_gl_1k.jpg", "Lamba/textures/street_lamp_01_nor_gl_1k.jpg" },
        { "Models/jpg/1k/street_lamp_01/street_lamp_01_arm_1k.jpg", "Lamba/textures/street_lamp_01_arm_1k.jpg" },
        // Apartman cephesi (modüler)
        { "Models/fbx/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_1k.fbx", "Cephe/modular_urban_apartments_facade_1k.fbx" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_plaster_diff_1k.png", "Cephe/textures/modular_urban_apartments_facade_plaster_diff_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_plaster_nor_gl_1k.png", "Cephe/textures/modular_urban_apartments_facade_plaster_nor_gl_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_plaster_rough_1k.png", "Cephe/textures/modular_urban_apartments_facade_plaster_rough_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_01_diff_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_01_diff_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_01_nor_gl_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_01_nor_gl_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_01_rough_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_01_rough_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_02_diff_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_02_diff_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_02_nor_gl_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_02_nor_gl_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_trim_02_rough_1k.png", "Cephe/textures/modular_urban_apartments_facade_trim_02_rough_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_objects_diff_1k.png", "Cephe/textures/modular_urban_apartments_facade_objects_diff_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_objects_nor_gl_1k.png", "Cephe/textures/modular_urban_apartments_facade_objects_nor_gl_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_objects_rough_1k.png", "Cephe/textures/modular_urban_apartments_facade_objects_rough_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_objects_metal_1k.png", "Cephe/textures/modular_urban_apartments_facade_objects_metal_1k.png" },
        { "Models/png/1k/modular_urban_apartments_facade/modular_urban_apartments_facade_objects_alpha_1k.png", "Cephe/textures/modular_urban_apartments_facade_objects_alpha_1k.png" },
    };

    [MenuItem("KorNokta/8 - Gercekci varliklari indir")]
    static void Indir()
    {
        string proje = Directory.GetParent(Application.dataPath).FullName;
        int n = Dosyalar.GetLength(0), tamam = 0, atlanan = 0;
        long toplam = 0;
        try
        {
            for (int i = 0; i < n; i++)
            {
                string hedef = Path.Combine(proje, Kok, Dosyalar[i, 1]);
                if (File.Exists(hedef) && new FileInfo(hedef).Length > 0) { atlanan++; continue; }
                EditorUtility.DisplayProgressBar("Poly Haven", Dosyalar[i, 1], (float)i / n);
                Directory.CreateDirectory(Path.GetDirectoryName(hedef));
                using (var istek = UnityWebRequest.Get(Dl + Dosyalar[i, 0]))
                {
                    istek.timeout = 120;
                    var op = istek.SendWebRequest();
                    while (!op.isDone) Thread.Sleep(50);
                    if (istek.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError($"[KorNokta] Indirilemedi: {Dosyalar[i, 0]} -> {istek.error}");
                        continue;
                    }
                    File.WriteAllBytes(hedef, istek.downloadHandler.data);
                    toplam += istek.downloadHandler.data.Length;
                    tamam++;
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        AssetDatabase.Refresh();
        AyarlariDuzelt();
        Debug.Log($"[KorNokta] Poly Haven: {tamam} dosya indirildi ({toplam / 1048576f:0.0} MB), {atlanan} zaten vardi.");
    }

    // Normal haritaları ve gökyüzünü doğru türde içe aktar
    static void AyarlariDuzelt()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { Kok }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(yol) as TextureImporter;
            if (imp == null) continue;
            bool degisti = false;
            string ad = Path.GetFileName(yol).ToLowerInvariant();
            if (ad.Contains("_nor_gl") && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; degisti = true; }
            if ((ad.Contains("_rough") || ad.Contains("_ao") || ad.Contains("_arm") || ad.Contains("_metal")) && imp.sRGBTexture) { imp.sRGBTexture = false; degisti = true; }
            if (ad.EndsWith(".hdr") && imp.textureShape != TextureImporterShape.TextureCube) { imp.textureShape = TextureImporterShape.TextureCube; degisti = true; }
            if (imp.anisoLevel < 8) { imp.anisoLevel = 8; degisti = true; }
            if (degisti) imp.SaveAndReimport();
        }
    }
}
