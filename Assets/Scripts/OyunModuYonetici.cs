using System;
using UnityEngine;

public enum OyunModuTipi
{
    Katlamali101,
    Katlamasiz101,
    DuzOkeyRenksiz
}

public class OyunModuYonetici : MonoBehaviour
{
    public static OyunModuYonetici Instance { get; private set; }

    public static readonly int[] Okey101ElSecenekleri = { 3, 7, 11 };
    public static readonly int[] DuzOkeyElSecenekleri = { 5, 10, 15, 20 };

    [Header("Mod ve El Ayarlari")]
    public OyunModuTipi aktifMod = OyunModuTipi.Katlamali101;
    public int seciliElSayisi = 7;
    public int oynananEl = 0;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Test/reset sırasında sahneyi kirletmemek için kalıcılığı tek yerden kontrol et
        bool kaliciModAktif = PlayerPrefs.GetInt("OyunModuKalici", 0) == 1;
        if (kaliciModAktif)
        {
            DontDestroyOnLoad(gameObject);
        }

        ModIcinElSayisiniDogrula();
    }

    public bool Okey101Mi()
    {
        return aktifMod == OyunModuTipi.Katlamali101 || aktifMod == OyunModuTipi.Katlamasiz101;
    }

    public int[] AktifElSecenekleriniAl()
    {
        return Okey101Mi() ? Okey101ElSecenekleri : DuzOkeyElSecenekleri;
    }

    public void ModuAyarla(OyunModuTipi yeniMod, int? elSayisi = null)
    {
        aktifMod = yeniMod;
        YeniMaciSifirla();

        if (elSayisi.HasValue)
            seciliElSayisi = elSayisi.Value;

        ModIcinElSayisiniDogrula();

        if (KatlamaliAcmaKurali.Instance != null)
            KatlamaliAcmaKurali.Instance.aktif = (aktifMod == OyunModuTipi.Katlamali101);
    }

    public void YeniMaciSifirla()
    {
        oynananEl = 0;
    }

    public void ModIcinElSayisiniDogrula()
    {
        int[] gecerli = AktifElSecenekleriniAl();
        if (Array.IndexOf(gecerli, seciliElSayisi) < 0)
            seciliElSayisi = gecerli[0];
    }

    public bool ElBittiVeMacTamamlandiMi()
    {
        oynananEl++;
        return oynananEl >= seciliElSayisi;
    }
}