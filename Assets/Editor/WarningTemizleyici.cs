#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class WarningTemizleyici
{
    [MenuItem("Tools/Okey/Tüm Uyarıları Temizle")]
    public static void Temizle()
    {
        string scriptsDir = Path.Combine(Application.dataPath, "Scripts");
        if (!Directory.Exists(scriptsDir))
        {
            Debug.LogWarning("Assets/Scripts bulunamadı.");
            return;
        }

        string[] dosyalar = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories);
        int degisenDosya = 0;

        foreach (string yol in dosyalar)
        {
            string icerik = File.ReadAllText(yol);
            string ilk = icerik;

            // 1. Tekil / çoklu Find* CS0618 çağrıları
            icerik = icerik.Replace("FindObjectOfType<", "FindAnyObjectByType<");
            icerik = icerik.Replace("FindFirstObjectByType<", "FindAnyObjectByType<");
            icerik = Regex.Replace(
                icerik,
                @"FindObjectsOfType<([^>]+)>\s*\(\s*true\s*\)",
                "FindObjectsByType<$1>(FindObjectsInactive.Include)"
            );
            icerik = Regex.Replace(
                icerik,
                @"FindObjectsOfType<([^>]+)>\s*\(\s*\)",
                "FindObjectsByType<$1>(FindObjectsSortMode.None)"
            );

            // 2. Unity 6.7+ FindObjectsByType(..., FindObjectsSortMode.*) CS0618
            icerik = Regex.Replace(
                icerik,
                @"FindObjectsByType<([^>]+)>\s*\(\s*FindObjectsInactive\.Include\s*,\s*FindObjectsSortMode\.\w+\s*\)",
                "FindObjectsByType<$1>(FindObjectsInactive.Include)"
            );
            icerik = Regex.Replace(
                icerik,
                @"FindObjectsByType<([^>]+)>\s*\(\s*FindObjectsSortMode\.\w+\s*\)",
                "FindObjectsByType<$1>(FindObjectsSortMode.None)"
            );

            // 3. UAC1009 / UAC1015 serileştirme uyarıları
            icerik = Regex.Replace(
                icerik,
                @"(?m)^(\s*)(public\s+List<List<Tile>>\s+acilanPerler\b)",
                "$1[System.NonSerialized]\n$1$2"
            );
            icerik = Regex.Replace(
                icerik,
                @"(?m)^(\s*)(public\s+List<List<Tile>>\s+acilanCiftler\b)",
                "$1[System.NonSerialized]\n$1$2"
            );
            icerik = Regex.Replace(
                icerik,
                @"(?m)^(\s*)(public\s+Dictionary<[^>]+>\s+OyuncuCezalari\b)",
                "$1[System.NonSerialized]\n$1$2"
            );

            if (icerik != ilk)
            {
                File.WriteAllText(yol, icerik);
                degisenDosya++;
            }
        }

        AssetDatabase.Refresh();
        Debug.Log($"[WarningTemizleyici] Tamamlandı. Güncellenen dosya sayısı: {degisenDosya}");
    }
}
#endif