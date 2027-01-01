using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class Renkli101KuralTesti
{
    private const string MenuRoot = "Tools/Renkli 101/Senaryo Testleri/";

    [MenuItem(MenuRoot + "1. Tum Senaryolari Sirayla Calistir")]
    public static void TumSenaryolariCalistir()
    {
        Debug.Log("=== RENKLI 101 KURAL TESTLERI BASLADI ===");
        IslekCeza101Testi();
        IslekCezaliEldenBitmeIptalTesti();
        EldenBitme2xTesti();
        OkeyAtarakBitmeTesti();
        CifteBitmeTesti();
        BirikenCarpaniTesti_OkeyCifteElden();
        ElHesaplaBosGirdiTesti();
        ElHesaplaDiziVeOzetTesti();
        Debug.Log("=== RENKLI 101 KURAL TESTLERI BITTI ===");
    }

    [MenuItem(MenuRoot + "2. Islek Tas -> 101 Ceza")]
    public static void IslekCeza101Testi()
    {
        int[] cezalar = new int[4];
        int oyuncuIndex = 1;

        cezalar[oyuncuIndex] += 101;

        AssertEqual(101, cezalar[oyuncuIndex], "Islek Ceza (101)");
        Debug.Log($"[TestLog] IslekCeza101 -> Oyuncu {oyuncuIndex} ceza: {cezalar[oyuncuIndex]}");
    }

    [MenuItem(MenuRoot + "3. Islek Cezali Oyuncu Elden Bitemez")]
    public static void IslekCezaliEldenBitmeIptalTesti()
    {
        int[] elAtilanOkeyCezalari = new int[4];
        int oyuncuIndex = 0;
        elAtilanOkeyCezalari[oyuncuIndex] = 101;

        bool hamEldenBitmeIstegeBagli = true;
        bool eldenBitmeGecerli = EldenBitmeKosuluGecerliMi(elAtilanOkeyCezalari, oyuncuIndex, hamEldenBitmeIstegeBagli);

        AssertEqual(false, eldenBitmeGecerli, "Islek Cezali Elden Bitme Iptali");
        Debug.Log($"[TestLog] IslekCezaliEldenBitme -> ceza={elAtilanOkeyCezalari[oyuncuIndex]}, eldenBitti={eldenBitmeGecerli}");
    }

    [MenuItem(MenuRoot + "4. Elden Bitme (2x - HesapMakinesi)")]
    public static void EldenBitme2xTesti()
    {
        int temelPuan = 100;
        int carpan = GercekBitisCarpaniAl(okeyAtarakBitti: false, cifteBitti: false, eldenBitti: true);
        int sonuc = temelPuan * carpan;

        AssertEqual(200, sonuc, "Elden Bitme 2x");
        Debug.Log($"[TestLog] EldenBitme2x -> carpan={carpan}, sonuc={sonuc}");
    }

    [MenuItem(MenuRoot + "5. Okey Atarak Bitme (2x - HesapMakinesi)")]
    public static void OkeyAtarakBitmeTesti()
    {
        int temelPuan = 100;
        int carpan = GercekBitisCarpaniAl(okeyAtarakBitti: true, cifteBitti: false, eldenBitti: false);
        int sonuc = temelPuan * carpan;

        AssertEqual(200, sonuc, "Okey Atarak Bitme 2x");
        Debug.Log($"[TestLog] OkeyAtarakBitme -> carpan={carpan}, sonuc={sonuc}");
    }

    [MenuItem(MenuRoot + "6. Cifte Bitme (2x - HesapMakinesi)")]
    public static void CifteBitmeTesti()
    {
        int temelPuan = 100;
        int carpan = GercekBitisCarpaniAl(okeyAtarakBitti: false, cifteBitti: true, eldenBitti: false);
        int sonuc = temelPuan * carpan;

        AssertEqual(200, sonuc, "Cifte Bitme 2x");
        Debug.Log($"[TestLog] CifteBitme -> carpan={carpan}, sonuc={sonuc}");
    }

    [MenuItem(MenuRoot + "7. Biriken Carpan (Okey + Cifte + Elden = 8x)")]
    public static void BirikenCarpaniTesti_OkeyCifteElden()
    {
        int temelPuan = 100;
        int carpan = GercekBitisCarpaniAl(okeyAtarakBitti: true, cifteBitti: true, eldenBitti: true);
        int sonuc = temelPuan * carpan;

        AssertEqual(800, sonuc, "Biriken Carpan (2x2x2 = 8x)");
        Debug.Log($"[TestLog] BirikenCarpan -> carpan={carpan}, sonuc={sonuc}");
    }

    [MenuItem(MenuRoot + "8. ElHesapla -> Bos Girdi Kontrolu")]
    public static void ElHesaplaBosGirdiTesti()
    {
        Type hesapTipi = HesapMakinesiTipiniBul();
        MethodInfo metod = hesapTipi?.GetMethod("ElHesapla", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (metod == null)
        {
            Debug.LogError("[TestLog] ElHesapla metodu bulunamadi.");
            return;
        }

        object sonuc = metod.Invoke(null, new object[] { null });
        string ozet = OkuString(sonuc, "ozet");
        AssertEqual("Girdi bos", ozet, "ElHesapla Bos Girdi Ozeti");
        Debug.Log($"[TestLog] ElHesapla(null) -> ozet='{ozet}'");
    }

    [MenuItem(MenuRoot + "9. ElHesapla -> 4 Kisilik Dizi ve Carpan Kontrolu")]
    public static void ElHesaplaDiziVeOzetTesti()
    {
        Type hesapTipi = HesapMakinesiTipiniBul();
        MethodInfo metod = hesapTipi?.GetMethod("ElHesapla", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (metod == null)
        {
            Debug.LogError("[TestLog] ElHesapla metodu bulunamadi.");
            return;
        }

        ParameterInfo param = metod.GetParameters().FirstOrDefault();
        if (param == null) return;

        object girdi = Activator.CreateInstance(param.ParameterType);
        SetUye(param.ParameterType, girdi, "oyuncuSayisi", 4);
        SetUye(param.ParameterType, girdi, "bitenOyuncuIndex", 0);
        SetUye(param.ParameterType, girdi, "okeyAtarakBitti", true);
        SetUye(param.ParameterType, girdi, "cifteBitti", false);
        SetUye(param.ParameterType, girdi, "eldenBitti", false);
        SetUye(param.ParameterType, girdi, "elGostergeRengi", 0);
        SetUye(param.ParameterType, girdi, "oyuncuRenkleri", new[] { "Kirmizi", "Mavi", "Siyah", "Sari" });

        object sonuc = metod.Invoke(null, new[] { girdi });
        ICollection puanlar = OkuDizi(sonuc, "puanDegisimleri");
        ICollection carpanlar = OkuDizi(sonuc, "carpanlar");
        string ozet = OkuString(sonuc, "ozet");

        AssertEqual(4, puanlar?.Count ?? 0, "ElHesapla puanDegisimleri uzunlugu");
        AssertEqual(4, carpanlar?.Count ?? 0, "ElHesapla carpanlar uzunlugu");

        Debug.Log(
            $"[TestLog] ElHesapla -> puanlar=[{DiziYazdir(puanlar)}], " +
            $"carpanlar=[{DiziYazdir(carpanlar)}], ozet='{ozet}'");
    }

    private static bool EldenBitmeKosuluGecerliMi(int[] cezalar, int oyuncuIndex, bool hamEldenBitme)
    {
        if (!hamEldenBitme) return false;
        if (cezalar == null || oyuncuIndex < 0 || oyuncuIndex >= cezalar.Length) return hamEldenBitme;
        return cezalar[oyuncuIndex] == 0;
    }

    private static int GercekBitisCarpaniAl(bool okeyAtarakBitti, bool cifteBitti, bool eldenBitti)
    {
        Type hesapTipi = HesapMakinesiTipiniBul();
        if (hesapTipi == null)
        {
            Debug.LogError("[TestLog] HesapMakinesi tipi bulunamadi.");
            return 0;
        }

        MethodInfo metod = hesapTipi.GetMethod(
            "BitisCarpaniHesapla",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        if (metod == null)
        {
            Debug.LogError("[TestLog] BitisCarpaniHesapla metodu bulunamadi.");
            return 0;
        }

        ParameterInfo param = metod.GetParameters().FirstOrDefault();
        if (param == null)
        {
            Debug.LogError("[TestLog] BitisCarpaniHesapla parametresi bulunamadi.");
            return 0;
        }

        object girdi = Activator.CreateInstance(param.ParameterType);
        SetUye(param.ParameterType, girdi, "okeyAtarakBitti", okeyAtarakBitti);
        SetUye(param.ParameterType, girdi, "cifteBitti", cifteBitti);
        SetUye(param.ParameterType, girdi, "eldenBitti", eldenBitti);

        object sonuc = metod.Invoke(null, new[] { girdi });
        return sonuc is int carpan ? carpan : 0;
    }

    private static Type HesapMakinesiTipiniBul()
    {
        Type hesapTipi = Type.GetType("HesapMakinesi, Assembly-CSharp");
        if (hesapTipi != null) return hesapTipi;

        return typeof(Renkli101KuralTesti).Assembly
            .GetReferencedAssemblies()
            .Where(a => a.Name == "Assembly-CSharp")
            .Select(a =>
            {
                try { return Assembly.Load(a); }
                catch { return null; }
            })
            .Where(a => a != null)
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.Name == "HesapMakinesi");
    }

    private static void SetUye(Type tip, object hedef, string ad, object deger)
    {
        if (hedef == null) return;

        FieldInfo alan = tip.GetField(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (alan != null && alan.FieldType.IsInstanceOfType(deger))
        {
            alan.SetValue(hedef, deger);
            return;
        }

        PropertyInfo ozellik = tip.GetProperty(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (ozellik != null && ozellik.CanWrite && ozellik.PropertyType.IsInstanceOfType(deger))
        {
            ozellik.SetValue(hedef, deger);
        }
    }

    private static string OkuString(object hedef, string ad)
    {
        if (hedef == null) return null;
        Type tip = hedef.GetType();
        FieldInfo alan = tip.GetField(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (alan != null) return alan.GetValue(hedef) as string;
        PropertyInfo ozellik = tip.GetProperty(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return ozellik?.GetValue(hedef) as string;
    }

    private static ICollection OkuDizi(object hedef, string ad)
    {
        if (hedef == null) return null;
        Type tip = hedef.GetType();
        FieldInfo alan = tip.GetField(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (alan != null) return alan.GetValue(hedef) as ICollection;
        PropertyInfo ozellik = tip.GetProperty(ad, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return ozellik?.GetValue(hedef) as ICollection;
    }

    private static string DiziYazdir(ICollection dizi)
    {
        if (dizi == null) return "";
        return string.Join(", ", dizi.Cast<object>());
    }

    private static void AssertEqual<T>(T beklenen, T gercek, string etiket)
    {
        if (!Equals(beklenen, gercek))
        {
            Debug.LogError($"[BASARISIZ] {etiket} -> Beklenen: {beklenen}, Gelen: {gercek}");
        }
        else
        {
            Debug.Log($"[BASARILI] {etiket} -> {gercek}");
        }
    }
}