using System;
using System.Collections.Generic;
using UnityEngine;

public class SkorPaneli101 : MonoBehaviour
{
    public static SkorPaneli101 Instance { get; private set; }

    private const string PrefsPrefix = "Renkli101_MacToplam_";

    [Header("Oyuncu Toplam Puanları (0:Sen, 1:Sağ, 2:Karşı, 3:Sol)")]
    public int[] OyuncuToplamPuanlari = new int[4];

    [Header("İşlek Taş Cezaları (0:Sen, 1:Sağ, 2:Karşı, 3:Sol)")]
    public int[] IslekTasSayaclari = new int[4];
    public int islekTasBirlikCeza = 25;

    [Header("Açılış Ayarı")]
    public bool acilistaKaliciSkorYukle = false;

    public int[] SonElPuanlari { get; private set; } = new int[4];
    public int OynananElSayisi { get; private set; }

    public event Action<int[]> OnSkorGuncellendi;

    private bool macSifirlaniyor;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            OyuncuToplamPuanlari = new int[4];
        if (IslekTasSayaclari == null || IslekTasSayaclari.Length < 4)
            IslekTasSayaclari = new int[4];

        if (acilistaKaliciSkorYukle)
            KaliciPuanlariYukle();
        else
            PanelSkorlariylaSenkronla();

        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private string AktifModAnahtarEki()
    {
        var modYon = OyunModuYonetici.Instance;
        if (modYon != null)
            return $"{modYon.aktifMod}_{(modYon.renkliAktif ? "R" : "S")}_{modYon.seciliElSayisi}";

        string mod = PlayerPrefs.GetString(OyunModuYonetici.PrefKeyMod, OyunModuTipi.Katlamali101.ToString());
        int renk = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyRenkli, 1);
        int el = PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyElSayisi, 7);
        return $"{mod}_{(renk == 1 ? "R" : "S")}_{el}";
    }

    public bool KatlamaliModAktifMi()
    {
        if (OyunModuYonetici.Instance != null)
            return OyunModuYonetici.Instance.KatlamaliMi();

        return PlayerPrefs.GetInt(OyunModuYonetici.PrefKeyKatlamali, 1) == 1;
    }

    public void PanelSkorlariylaSenkronla()
    {
        int panelEl = Mathf.Max(0, PlayerPrefs.GetInt(ElBittiPaneli.PanelOynananElKey, 0));
        bool paneldeSkorVar = false;

        for (int i = 0; i < 4; i++)
        {
            int pSkor = PlayerPrefs.GetInt(ElBittiPaneli.PanelSkorPrefix + i, 0);
            if (pSkor != 0) paneldeSkorVar = true;
            OyuncuToplamPuanlari[i] = pSkor;
        }

        if (paneldeSkorVar || panelEl > 0)
            OynananElSayisi = panelEl;
    }

    public void KaliciPuanlariYukle()
    {
        string ek = AktifModAnahtarEki();
        if (!PlayerPrefs.HasKey(PrefsPrefix + ek + "_0"))
        {
            PanelSkorlariylaSenkronla();
            OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
            return;
        }

        bool sahneDizisiBos =
            OyuncuToplamPuanlari[0] == 0 &&
            OyuncuToplamPuanlari[1] == 0 &&
            OyuncuToplamPuanlari[2] == 0 &&
            OyuncuToplamPuanlari[3] == 0;

        if (!sahneDizisiBos)
            return;

        for (int i = 0; i < 4; i++)
            OyuncuToplamPuanlari[i] = PlayerPrefs.GetInt(PrefsPrefix + ek + "_" + i, 0);

        OynananElSayisi = PlayerPrefs.GetInt(PrefsPrefix + ek + "_El", 0);
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
    }

    public void KaliciPuanlariKaydet()
    {
        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            return;

        string ek = AktifModAnahtarEki();
        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.SetInt(PrefsPrefix + ek + "_" + i, OyuncuToplamPuanlari[i]);
            PlayerPrefs.SetInt(ElBittiPaneli.PanelSkorPrefix + i, OyuncuToplamPuanlari[i]);
        }

        PlayerPrefs.SetInt(PrefsPrefix + ek + "_El", OynananElSayisi);
        int kayitliPanelEl = PlayerPrefs.GetInt(ElBittiPaneli.PanelOynananElKey, 1);
        PlayerPrefs.SetInt(ElBittiPaneli.PanelOynananElKey, Mathf.Max(kayitliPanelEl, OynananElSayisi));
        PlayerPrefs.Save();
    }

    public void YeniElIslekSayaclariniSifirla()
    {
        if (IslekTasSayaclari == null || IslekTasSayaclari.Length < 4)
            IslekTasSayaclari = new int[4];

        for (int i = 0; i < 4; i++)
            IslekTasSayaclari[i] = 0;
    }

    public void IslekTasCezasiEkle(int oyuncuIndex, int adet = 1)
    {
        if (IslekTasSayaclari == null || IslekTasSayaclari.Length < 4)
            IslekTasSayaclari = new int[4];

        if (oyuncuIndex < 0 || oyuncuIndex >= 4)
            return;

        IslekTasSayaclari[oyuncuIndex] += Mathf.Max(1, adet);
    }

    public string EldenBitmeSkoruUygula(
        int bitenOyuncuIndex,
        bool okeyleBittiMi,
        out int[] netElPuanlari)
    {
        netElPuanlari = new int[4];
        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            OyuncuToplamPuanlari = new int[4];
        if (SonElPuanlari == null || SonElPuanlari.Length < 4)
            SonElPuanlari = new int[4];

        int kazanan = Mathf.Clamp(bitenOyuncuIndex, 0, 3);
        int katCarpan = KatlamaliModAktifMi() ? 1 : 1; // İstersen katlamalı sabit ceza kuralını buraya bağla
        int kazananCeza = (okeyleBittiMi ? -404 : -202) * katCarpan;
        int rakipCeza = (okeyleBittiMi ? 800 : 404) * katCarpan;

        for (int i = 0; i < 4; i++)
        {
            netElPuanlari[i] = (i == kazanan) ? kazananCeza : rakipCeza;
            SonElPuanlari[i] = netElPuanlari[i];
            OyuncuToplamPuanlari[i] += netElPuanlari[i];
        }

        OynananElSayisi++;
        KaliciPuanlariKaydet();
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);

        string etiket = okeyleBittiMi ? "Elden + Okey" : "Elden Bitme";
        return $"Bitiş: {etiket} | Sen: {(netElPuanlari[0] >= 0 ? "+" : "")}{netElPuanlari[0]}";
    }

    public string HesaplaVeMetinOlustur(
        string bitisTipi,
        int bitenOyuncuIndex,
        BitmeTuru bitmeTuru,
        out int[] netElPuanlari)
    {
        return HesaplaVeMetinOlustur(
            bitisTipi,
            bitenOyuncuIndex,
            bitmeTuru,
            null,
            out netElPuanlari);
    }

    public string HesaplaVeMetinOlustur(
        string bitisTipi,
        int bitenOyuncuIndex,
        BitmeTuru bitmeTuru,
        int[] elKalanPuanlari,
        out int[] netElPuanlari)
    {
        string turAdi = bitmeTuru.ToString().ToLowerInvariant();
        string tipAdi = (bitisTipi ?? string.Empty).ToLowerInvariant();

        bool elOkey = turAdi.Contains("okey") || tipAdi.Contains("okey");
        bool ciftle = turAdi.Contains("cift") || turAdi.Contains("çift") ||
                      tipAdi.Contains("cift") || tipAdi.Contains("çift");

        return HesaplaVeMetinOlustur(
            bitenOyuncuIndex,
            elOkey,
            ciftle,
            elKalanPuanlari,
            out netElPuanlari);
    }

    public string HesaplaVeMetinOlustur(
        string bitisTipi,
        int bitenOyuncuIndex,
        out int[] netElPuanlari)
    {
        string tip = (bitisTipi ?? string.Empty).ToLowerInvariant();
        bool elOkey = tip.Contains("okey");
        bool ciftle = tip.Contains("çift") || tip.Contains("cift");

        return HesaplaVeMetinOlustur(
            bitenOyuncuIndex,
            elOkey,
            ciftle,
            null,
            out netElPuanlari);
    }

    public string HesaplaVeMetinOlustur(
        int bitenOyuncuIndex,
        bool elOkeyIleBitti,
        out int[] netElPuanlari)
    {
        return HesaplaVeMetinOlustur(
            bitenOyuncuIndex,
            elOkeyIleBitti,
            false,
            null,
            out netElPuanlari);
    }

    public string HesaplaVeMetinOlustur(
        int bitenOyuncuIndex,
        bool elOkeyIleBitti,
        bool ciftleBitti,
        out int[] netElPuanlari)
    {
        return HesaplaVeMetinOlustur(
            bitenOyuncuIndex,
            elOkeyIleBitti,
            ciftleBitti,
            null,
            out netElPuanlari);
    }

    public string HesaplaVeMetinOlustur(
        int bitenOyuncuIndex,
        bool elOkeyIleBitti,
        bool ciftleBitti,
        int[] elKalanPuanlari,
        out int[] netElPuanlari)
    {
        netElPuanlari = new int[4];
        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            OyuncuToplamPuanlari = new int[4];
        if (IslekTasSayaclari == null || IslekTasSayaclari.Length < 4)
            IslekTasSayaclari = new int[4];

        bool desteBitti = bitenOyuncuIndex < 0 || bitenOyuncuIndex >= 4;
        int carpan = desteBitti ? 1 : (elOkeyIleBitti ? 2 : 1);
        if (!desteBitti && ciftleBitti)
            carpan *= 2;

        int kaybedenToplami = 0;
        for (int i = 0; i < 4; i++)
        {
            if (!desteBitti && i == bitenOyuncuIndex) continue;

            int kalan = (elKalanPuanlari != null && i < elKalanPuanlari.Length)
                ? Mathf.Max(0, elKalanPuanlari[i])
                : 0;
            int islekCeza = IslekTasSayaclari[i] * Mathf.Max(0, islekTasBirlikCeza);
            int ceza = (kalan + islekCeza) * carpan;

            netElPuanlari[i] = -ceza;
            kaybedenToplami += ceza;
        }

        if (!desteBitti)
            netElPuanlari[bitenOyuncuIndex] = kaybedenToplami;

        for (int i = 0; i < 4; i++)
        {
            SonElPuanlari[i] = netElPuanlari[i];
            OyuncuToplamPuanlari[i] += netElPuanlari[i];
        }

        // OynananElSayisi++;
        KaliciPuanlariKaydet();
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);

        string bitisEtiketi = desteBitti
            ? "Deste Bitti"
            : (elOkeyIleBitti ? "El Okey" : (ciftleBitti ? "Çift" : "Normal"));
        return $"Bitiş: {bitisEtiketi} (x{carpan}) | Sen: {(netElPuanlari[0] >= 0 ? "+" : "")}{netElPuanlari[0]}";
    }

    public void ElSkoruEkle(int[] elPuanlari, bool elSayaciniArtir = true)
    {
        if (elPuanlari == null || elPuanlari.Length < 4)
            return;

        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            OyuncuToplamPuanlari = new int[4];

        for (int i = 0; i < 4; i++)
        {
            SonElPuanlari[i] = elPuanlari[i];
            OyuncuToplamPuanlari[i] += elPuanlari[i];
        }
        if (elSayaciniArtir)
            OynananElSayisi++;
        else
            OynananElSayisi = Mathf.Max(OynananElSayisi, PlayerPrefs.GetInt(ElBittiPaneli.PanelOynananElKey, OynananElSayisi));

        KaliciPuanlariKaydet();
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
    }

    public void ToplamPuanlariAyarla(int[] yeniToplamlar, int? oynananEl = null)
    {
        if (yeniToplamlar == null || yeniToplamlar.Length < 4)
            return;

        if (OyuncuToplamPuanlari == null || OyuncuToplamPuanlari.Length < 4)
            OyuncuToplamPuanlari = new int[4];

        for (int i = 0; i < 4; i++)
            OyuncuToplamPuanlari[i] = yeniToplamlar[i];

        if (oynananEl.HasValue)
            OynananElSayisi = Mathf.Max(0, oynananEl.Value);

        KaliciPuanlariKaydet();
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
    }

    public void ToplamPuanlariSifirla() => ToplamPuanlariSifirla(true);

    public void ToplamPuanlariSifirla(bool macIdSifirla)
    {
        OyuncuToplamPuanlari = new int[4];
        SonElPuanlari = new int[4];
        IslekTasSayaclari = new int[4];
        OynananElSayisi = 0;

        string ek = AktifModAnahtarEki();
        int macId = PlayerPrefs.GetInt("PanelMacId", 1);

        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.DeleteKey(PrefsPrefix + i);
            PlayerPrefs.DeleteKey(PrefsPrefix + ek + "_" + i);
            PlayerPrefs.DeleteKey(ElBittiPaneli.PanelSkorPrefix + i);
            PlayerPrefs.DeleteKey("MacToplamSkor_" + i);
        }

        PlayerPrefs.DeleteKey(PrefsPrefix + "El");
        PlayerPrefs.DeleteKey(PrefsPrefix + ek + "_El");
        PlayerPrefs.DeleteKey(ElBittiPaneli.PanelOynananElKey);
        PlayerPrefs.DeleteKey("PanelSonIslenenEl");
        PlayerPrefs.DeleteKey($"PanelSonIslenenEl_{macId}");
        PlayerPrefs.DeleteKey("Renkli101_OynananEl");

        if (macIdSifirla)
            PlayerPrefs.SetInt("PanelMacId", 1);

        PlayerPrefs.Save();
        OnSkorGuncellendi?.Invoke(OyuncuToplamPuanlari);
    }

    public void YeniMacBaslat()
    {
        if (macSifirlaniyor) return;
        macSifirlaniyor = true;
        try
        {
            ToplamPuanlariSifirla(macIdSifirla: true);
            if (OyunModuYonetici.Instance != null)
                OyunModuYonetici.Instance.YeniMaciSifirla();
        }
        finally
        {
            macSifirlaniyor = false;
        }
    }

    public static int[] GuvenliToplamKopyasi(IList<int> kaynak = null)
    {
        int[] sonuc = new int[4];
        if (kaynak != null && kaynak.Count >= 4)
        {
            for (int i = 0; i < 4; i++)
                sonuc[i] = kaynak[i];
            return sonuc;
        }

        if (Instance != null && Instance.OyuncuToplamPuanlari != null && Instance.OyuncuToplamPuanlari.Length >= 4)
        {
            for (int i = 0; i < 4; i++)
                sonuc[i] = Instance.OyuncuToplamPuanlari[i];
            return sonuc;
        }

        for (int i = 0; i < 4; i++)
            sonuc[i] = PlayerPrefs.GetInt(PrefsPrefix + i, 0);
        return sonuc;
    }
}