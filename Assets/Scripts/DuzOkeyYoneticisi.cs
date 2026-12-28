using System;
using System.Collections.Generic;
using UnityEngine;

public enum DuzOkeyBitisTipi
{
    Yok,
    Normal,
    Okeyle,
    Cifte,
    CiftVeOkeyle,
    GostergeIle
}

public class DuzOkeyYoneticisi : MonoBehaviour
{
    public static DuzOkeyYoneticisi Instance { get; private set; }

    private const string PuanPrefsPrefix = "DuzOkey_Puan_";
    private const string BaslangicPrefsKey = "DuzOkey_BaslangicPuani";
    private const string SonKazananPrefsKey = "DuzOkey_SonKazanan";
    private const string SonDusenPrefsKey = "DuzOkey_SonDusen";
    private const string SonTipPrefsKey = "DuzOkey_SonTip";

    [Header("Baslangic Puanlari (0:Sen, 1:Sag, 2:Karsi, 3:Sol)")]
    public int baslangicPuani = 10;
    public int[] oyuncuPuanlari = new int[4] { 10, 10, 10, 10 };

    [Header("Son El Bilgisi")]
    public DuzOkeyBitisTipi sonBitisTipi = DuzOkeyBitisTipi.Yok;
    public int sonDusenPuan = 0;
    public int sonKazananIndex = -1;

    public event Action<int, int, DuzOkeyBitisTipi, int[]> OnElSonuSenkronlandi;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        PuanlariYukle();
    }

    public bool DuzOkeyAktifMi()
    {
        var mod = OyunModuYonetici.Instance ?? FindAnyObjectByType<OyunModuYonetici>(FindObjectsInactive.Include);
        return mod != null && mod.aktifMod == OyunModuTipi.DuzOkey;
    }

    public void PuanlariKaydet()
    {
        if (oyuncuPuanlari == null || oyuncuPuanlari.Length < 4)
            oyuncuPuanlari = new int[4];

        PlayerPrefs.SetInt(BaslangicPrefsKey, baslangicPuani);
        for (int i = 0; i < 4; i++)
            PlayerPrefs.SetInt(PuanPrefsPrefix + i, Mathf.Max(0, oyuncuPuanlari[i]));

        PlayerPrefs.SetInt(SonKazananPrefsKey, sonKazananIndex);
        PlayerPrefs.SetInt(SonDusenPrefsKey, sonDusenPuan);
        PlayerPrefs.SetInt(SonTipPrefsKey, (int)sonBitisTipi);
        PlayerPrefs.Save();
    }

    public void PuanlariYukle()
    {
        if (oyuncuPuanlari == null || oyuncuPuanlari.Length < 4)
            oyuncuPuanlari = new int[4];

        if (!PlayerPrefs.HasKey(PuanPrefsPrefix + "0"))
        {
            MaciSifirla();
            return;
        }

        baslangicPuani = PlayerPrefs.GetInt(BaslangicPrefsKey, baslangicPuani);
        for (int i = 0; i < 4; i++)
            oyuncuPuanlari[i] = Mathf.Max(0, PlayerPrefs.GetInt(PuanPrefsPrefix + i, baslangicPuani));

        sonKazananIndex = PlayerPrefs.GetInt(SonKazananPrefsKey, -1);
        sonDusenPuan = PlayerPrefs.GetInt(SonDusenPrefsKey, 0);
        sonBitisTipi = (DuzOkeyBitisTipi)PlayerPrefs.GetInt(SonTipPrefsKey, (int)DuzOkeyBitisTipi.Yok);
    }

    public void DesteBittiKoru()
    {
        sonKazananIndex = -1;
        sonDusenPuan = 0;
        sonBitisTipi = DuzOkeyBitisTipi.Yok;
        PuanlariKaydet();
        OnElSonuSenkronlandi?.Invoke(-1, 0, sonBitisTipi, oyuncuPuanlari);
    }

    public void MaciSifirla()
    {
        if (oyuncuPuanlari == null || oyuncuPuanlari.Length < 4)
            oyuncuPuanlari = new int[4];

        for (int i = 0; i < 4; i++)
            oyuncuPuanlari[i] = baslangicPuani;

        sonBitisTipi = DuzOkeyBitisTipi.Yok;
        sonDusenPuan = 0;
        sonKazananIndex = -1;
        PuanlariKaydet();
    }

    public void BaslangicAdetleriniAl(int baslayanIndex, out int baslayanAdet, out int digerAdet)
    {
        baslayanAdet = 15;
        digerAdet = 14;
    }

    public int DusulecekPuaniHesapla(DuzOkeyBitisTipi tip)
    {
        return tip switch
        {
            DuzOkeyBitisTipi.Normal => 2,
            DuzOkeyBitisTipi.GostergeIle => 2,
            DuzOkeyBitisTipi.Okeyle => 4,
            DuzOkeyBitisTipi.Cifte => 4,
            DuzOkeyBitisTipi.CiftVeOkeyle => 8,
            _ => 0
        };
    }

    public DuzOkeyBitisTipi BitisTipiniBelirle(
        List<Tile> eldekiTaslar,
        Tile atilanVeyaBitenTas,
        bool ciftBitisMi,
        bool gostergeBitisiMi)
    {
        if (gostergeBitisiMi)
            return DuzOkeyBitisTipi.GostergeIle;

        bool okeyIleBitti = atilanVeyaBitenTas != null &&
                           !atilanVeyaBitenTas.sahteOkeyMi &&
                           atilanVeyaBitenTas.okeyMi;

        if (ciftBitisMi && okeyIleBitti) return DuzOkeyBitisTipi.CiftVeOkeyle;
        if (ciftBitisMi) return DuzOkeyBitisTipi.Cifte;
        if (okeyIleBitti) return DuzOkeyBitisTipi.Okeyle;
        return DuzOkeyBitisTipi.Normal;
    }

    public string BitisUygula(int kazananIndex, DuzOkeyBitisTipi tip)
    {
        sonKazananIndex = Mathf.Clamp(kazananIndex, 0, 3);
        sonBitisTipi = tip;
        sonDusenPuan = DusulecekPuaniHesapla(tip);

        oyuncuPuanlari[sonKazananIndex] = Mathf.Max(0, oyuncuPuanlari[sonKazananIndex] - sonDusenPuan);
        PuanlariKaydet();

        OturumSenkronla(sonKazananIndex, tip);
        OnElSonuSenkronlandi?.Invoke(sonKazananIndex, sonDusenPuan, sonBitisTipi, oyuncuPuanlari);

        string tipAdi = tip switch
        {
            DuzOkeyBitisTipi.CiftVeOkeyle => "ÇİFT + OKEY (-8)",
            DuzOkeyBitisTipi.Cifte => "ÇİFT (-4)",
            DuzOkeyBitisTipi.Okeyle => "OKEY (-4)",
            DuzOkeyBitisTipi.GostergeIle => "GÖSTERGE (-2)",
            _ => "NORMAL (-2)"
        };

        return $"Düz Okey Bitiş ({tipAdi}) | Kazanan: {sonKazananIndex} | Kalan Puan: {oyuncuPuanlari[sonKazananIndex]}";
    }

    private void OturumSenkronla(int kazananIndex, DuzOkeyBitisTipi tip)
    {
        var oturum = Renkli101.DuzOkey.DuzOkeyOturumu.Aktif ??
                     FindAnyObjectByType<Renkli101.DuzOkey.DuzOkeyOturumu>(FindObjectsInactive.Include);
        if (oturum == null) return;

        var oturumTipi = tip switch
        {
            DuzOkeyBitisTipi.CiftVeOkeyle => Renkli101.DuzOkey.DuzOkeyBitisTipi.CiftVeOkeyleBitirme,
            DuzOkeyBitisTipi.Cifte => Renkli101.DuzOkey.DuzOkeyBitisTipi.CiftleBitirme,
            DuzOkeyBitisTipi.Okeyle => Renkli101.DuzOkey.DuzOkeyBitisTipi.OkeyleBitirme,
            _ => Renkli101.DuzOkey.DuzOkeyBitisTipi.NormalEl
        };

        oturum.ElSonuPuanla(kazananIndex, oturumTipi);
    }

    public bool MacTamamlandiMi()
    {
        for (int i = 0; i < oyuncuPuanlari.Length; i++)
        {
            if (oyuncuPuanlari[i] <= 0)
                return true;
        }
        return false;
    }
}