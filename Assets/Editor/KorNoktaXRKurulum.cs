#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

// XR Interaction Toolkit örneklerini (Starter Assets, XR Device Simulator) içe aktarır.
public static class KorNoktaXRKurulum
{
    const string Paket = "com.unity.xr.interaction.toolkit";

    [MenuItem("KorNokta/3 - XR Starter Assets ice aktar")]
    public static void OrnekleriIceAktar()
    {
        var sb = new StringBuilder();
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + Paket);
        if (info == null) { KorNoktaSahneKurucu.Yaz("HATA: XRI paketi bulunamadi"); return; }

        var ornekler = Sample.FindByPackage(Paket, info.version).ToList();
        foreach (var o in ornekler)
            sb.AppendLine($"ornek: {o.displayName} | iceride: {o.isImported} | {o.importPath}");

        foreach (var ad in new[] { "Starter Assets", "XR Device Simulator" })
        {
            var o = ornekler.FirstOrDefault(s => s.displayName == ad);
            if (o.displayName == null) { sb.AppendLine("bulunamadi: " + ad); continue; }
            if (!o.isImported)
            {
                bool ok = o.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
                sb.AppendLine($"ice aktarildi: {ad} -> {ok}");
            }
        }
        AssetDatabase.Refresh();
        KorNoktaSahneKurucu.Yaz(sb.ToString());
    }
}
#endif
