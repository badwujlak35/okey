using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public enum Mod101
{
    Katlamasiz,
    Katlamali
}

public class SkorPaneli101 : MonoBehaviour
{
    public static SkorPaneli101 Instance { get; private set; }

    [Header("Mod ve Test")]
    public Mod101 aktifMod = Mod101.Katlamasiz;
    [Tooltip("Renkli mod aktifse 2. seri barajı 186, renksiz/katlamalı modda 57 kullanılır.")]
    public bool renkliModAktif = false;
    [Tooltip("Test için bitiş çarpanını zorla (0: Otomatik, 1/2/4/8: Sabit)")]
    [Range(0, 8)]
    public int testCarpani = 0;

    [Header("101 Sabitleri (Katlamasız & Katlamalı Aynı)")]
    public int bitenOdulu = -101;
    public int acmamisCezasi = 202;
    public int eldeOkeyCezasi = 101;
    public int islekTasCezasi = 101;

    [Header("Seri Açma Barajları")]
    public int seriBaraj1 = 53;
    public int seriOdul1 = -101;
    public int seriBaraj2Renksiz = 57;
    public int seriBaraj2Renkli = 186;
    public int seriOdul2 = -202;

    [Header("Çift Açma Kuralları")]
    public int ciftKalanCarpani = 2;
    public int ciftBaraj1 = 7;
    public int ciftOdul1 = -101;
    public int ciftBaraj2 = 9;
    public int ciftOdul2 = -202;

    [Header("Panel Bağlantısı (Opsiyonel)")]
    public TMP_Text hedefSkorYazisi;

    public int SonKullanilanCarpan { get; private set; } = 1;
    public bool SonHesapMacBittiMi { get; private set; } = false;

    readonly string[] oyuncuAdlari = { "Sen", "Sağ", "Karşı", "Sol" };
    readonly int[] islekTasSayilari = new int[4];
    readonly int[] toplamPuanlar = new int[4];

    public int[] OyuncuToplamPuanlari => toplamPuanlar;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        aktifMod = PlayerPrefs.GetInt("Katlamali", 1) == 1 ? Mod101.Katlamali : Mod101.Katlamasiz;
        IsimleriPlayerPrefsTenYukle();
    }

    public void IsimleriPlayerPrefsTenYukle()
    {
        oyuncuAdlari[0] = "Sen";
        string[] varsayilan = { "Samet", "Asmin", "Ayşe" };
        for (int i = 0; i < 3; i++)
        {
            string kayit = PlayerPrefs.GetString("BotIsim" + i, varsayilan[i]);
            oyuncuAdlari[i + 1] = string.IsNullOrWhiteSpace(kayit) ? varsayilan[i] : kayit.Trim();
        }
    }

    public void YeniElIslekSayaclariniSifirla()
    {
        for (int i = 0; i < islekTasSayilari.Length; i++)
            islekTasSayilari[i] = 0;
    }

    public void ToplamPuanlariSifirla()
    {
        for (int i = 0; i < toplamPuanlar.Length; i++)
            toplamPuanlar[i] = 0;
        SonHesapMacBittiMi = false;
        YeniElIslekSayaclariniSifirla();
    }

    public void IslekTasCezasiEkle(int oyuncuIndex, int adet = 1)
    {
        if (oyuncuIndex < 0 || oyuncuIndex > 3 || adet <= 0) return;
        islekTasSayilari[oyuncuIndex] += adet;
        Debug.Log($"[İŞLEK TAŞ CEZASI] {oyuncuAdlari[oyuncuIndex]} +{adet * islekTasCezasi} sabit ceza aldı.");
    }

    public string HesaplaVeMetinOlustur(string sebep, int kazananIndex = 0)
    {
        return HesaplaVeMetinOlustur(
            sebep,
            kazananIndex,
            kazananIndex < 0 ? BitmeTuru.DesteBitti : BitmeTuru.NormalBitme
        );
    }

    public string HesaplaVeMetinOlustur(string sebep, int kazananIndex, BitmeTuru tur)
    {
        aktifMod = PlayerPrefs.GetInt("Katlamali", 1) == 1 ? Mod101.Katlamali : Mod101.Katlamasiz;
        IsimleriPlayerPrefsTenYukle();

        if (tur == BitmeTuru.DesteBitti || kazananIndex < 0)
            return HesaplaDesteBittiMetni(sebep);

        int guvenliKazanan = Mathf.Clamp(kazananIndex, 0, 3);
        int carpan = CarpanBelirle();
        SonKullanilanCarpan = carpan;

        bool katlamali = aktifMod == Mod101.Katlamali;

        int[] kalanToplam = new int[4];
        bool[] eldeOkeyVar = new bool[4];
        bool[] okeyCezasiUygulandi = new bool[4];
        bool[] acmisMi = new bool[4];
        bool[] ciftActiMi = new bool[4];
        int[] acilanCiftSayisi = new int[4];
        int[] acilanSeriPuani = new int[4];

        for (int i = 0; i < 4; i++)
        {
            acmisMi[i] = OyuncuActiMi(i);
            ciftActiMi[i] = OyuncuCiftActiMi(i, out acilanCiftSayisi[i]);
            acilanSeriPuani[i] = OyuncuSeriPuaniniAl(i);
            KalanTasBilgisiAl(i, out kalanToplam[i], out eldeOkeyVar[i]);
        }

        int kazananOdul = BitenOdulunuHesapla(
            ciftActiMi[guvenliKazanan],
            acilanCiftSayisi[guvenliKazanan],
            acilanSeriPuani[guvenliKazanan]
        ) * carpan;

        int[] elPuani = new int[4];
        for (int i = 0; i < 4; i++)
        {
            int islekCeza = islekTasSayilari[i] * islekTasCezasi;

            if (i == guvenliKazanan)
            {
                elPuani[i] = kazananOdul + islekCeza;
            }
            else
            {
                int kalanCarpani = (acmisMi[i] && ciftActiMi[i]) ? ciftKalanCarpani : 1;
                int ceza = acmisMi[i] ? (kalanToplam[i] * kalanCarpani) : acmamisCezasi;
                ceza *= carpan;

                okeyCezasiUygulandi[i] = acmisMi[i] && eldeOkeyVar[i];
                if (okeyCezasiUygulandi[i])
                    ceza += eldeOkeyCezasi;

                ceza += islekCeza;
                elPuani[i] = ceza;
            }

            toplamPuanlar[i] += elPuani[i];
        }

        string modEtiketi = katlamali ? "Katlamalı 101" : "Katlamasız 101";

        var sb = new StringBuilder();
        sb.AppendLine($"<b>101 OKEY — {modEtiketi}</b>");
        sb.AppendLine($"Sebep: {sebep}");
        sb.AppendLine($"Kazanan: {oyuncuAdlari[guvenliKazanan]}");
        sb.AppendLine();

        for (int i = 0; i < 4; i++)
        {
            int kalanCarpani = (acmisMi[i] && ciftActiMi[i]) ? ciftKalanCarpani : 1;
            int gosterilenKalan = kalanToplam[i] * kalanCarpani;
            string durum = (i == guvenliKazanan)
                ? (ciftActiMi[i] ? $"Bitti ({acilanCiftSayisi[i]} Çift)" : $"Bitti (Seri:{acilanSeriPuani[i]})")
                : (acmisMi[i]
                    ? (ciftActiMi[i] ? $"Çift Açık (Kalan:{kalanToplam[i]}×{kalanCarpani}={gosterilenKalan})" : $"Açık (Kalan:{kalanToplam[i]})")
                    : $"Açmadı ({acmamisCezasi})");
            string okeyNotu = okeyCezasiUygulandi[i] ? $" +Okey({eldeOkeyCezasi})" : "";
            string islekNotu = islekTasSayilari[i] > 0 ? $" +İşlek({islekTasSayilari[i] * islekTasCezasi})" : "";
            string isaret = elPuani[i] <= 0 ? $"{elPuani[i]}" : $"+{elPuani[i]}";
            sb.AppendLine($"{oyuncuAdlari[i]}: <b>{isaret}</b> (Top:{toplamPuanlar[i]})  <size=80%>[{durum}{okeyNotu}{islekNotu}]</size>");
        }

        MacDurumuMetniEkle(sb);
        Debug.Log($"[SKOR_DOKUM] {sb}");

        if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.SkorlariUygula(elPuani, $"{modEtiketi} | Kazanan: {oyuncuAdlari[guvenliKazanan]}");

        YeniElIslekSayaclariniSifirla();
        return MetniHedefeYazVeDondur(sb.ToString());
    }

    int AktifSeriBaraj2()
    {
        return renkliModAktif ? seriBaraj2Renkli : seriBaraj2Renksiz;
    }

    int BitenOdulunuHesapla(bool ciftActiMi, int ciftSayisi, int seriPuani)
    {
        if (ciftActiMi)
        {
            if (ciftSayisi >= ciftBaraj2) return ciftOdul2;
            if (ciftSayisi >= ciftBaraj1) return ciftOdul1;
            return bitenOdulu;
        }

        int baraj2 = AktifSeriBaraj2();
        if (seriPuani >= baraj2) return seriOdul2;
        if (seriPuani >= seriBaraj1) return seriOdul1;

        return bitenOdulu;
    }

    int CarpanBelirle()
    {
        if (testCarpani > 0)
            return testCarpani;

        return 1;
    }

    string HesaplaDesteBittiMetni(string sebep)
    {
        bool katlamali = aktifMod == Mod101.Katlamali;
        string modEtiketi = katlamali ? "Katlamalı 101" : "Katlamasız 101";

        int[] elPuani = new int[4];
        var sb = new StringBuilder();
        sb.AppendLine($"<b>101 OKEY — {modEtiketi} SKOR</b>");
        sb.AppendLine($"Sebep: {sebep}");
        sb.AppendLine($"Sonuç: Deste bitti, bitiş puanı ({bitenOdulu}) verilmedi.");
        sb.AppendLine();

        for (int i = 0; i < 4; i++)
        {
            bool acmis = OyuncuActiMi(i);
            bool ciftActi = OyuncuCiftActiMi(i, out int ciftSayisi);
            KalanTasBilgisiAl(i, out int kalan, out bool okeyVar);

            int kalanCarpani = (acmis && ciftActi) ? ciftKalanCarpani : 1;
            int ceza = acmis ? (kalan * kalanCarpani) : acmamisCezasi;

            bool okeyCezasiUygulandi = acmis && okeyVar;
            if (okeyCezasiUygulandi) ceza += eldeOkeyCezasi;
            if (islekTasSayilari[i] > 0) ceza += islekTasSayilari[i] * islekTasCezasi;

            elPuani[i] = ceza;
            toplamPuanlar[i] += ceza;

            string durum = acmis
                ? (ciftActi ? $"Çift Açık (Kalan:{kalan}×{kalanCarpani}={kalan * kalanCarpani})" : $"Açık (Kalan:{kalan})")
                : $"Açmadı ({acmamisCezasi})";
            string okeyNotu = okeyCezasiUygulandi ? $" +Okey({eldeOkeyCezasi})" : "";
            string islekNotu = islekTasSayilari[i] > 0 ? $" +İşlek({islekTasSayilari[i] * islekTasCezasi})" : "";
            sb.AppendLine($"{oyuncuAdlari[i]}: <b>+{ceza}</b> (Top:{toplamPuanlar[i]})  <size=80%>[{durum}{okeyNotu}{islekNotu}]</size>");
        }

        MacDurumuMetniEkle(sb);
        Debug.Log($"[SKOR_DOKUM] {sb}");

        if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.SkorlariUygula(elPuani, $"{modEtiketi} | Deste bitti");

        YeniElIslekSayaclariniSifirla();
        return MetniHedefeYazVeDondur(sb.ToString());
    }

    void MacDurumuMetniEkle(StringBuilder sb)
    {
        SonHesapMacBittiMi = false;
        var modYon = OyunModuYonetici.Instance;
        if (modYon == null) return;

        int hedefEl = modYon.seciliElSayisi;
        int oynanan = modYon.oynananEl;
        bool macBitti = oynanan >= hedefEl;
        SonHesapMacBittiMi = macBitti;

        sb.AppendLine();
        if (macBitti)
        {
            int kazanan = 0;
            for (int i = 1; i < 4; i++)
                if (toplamPuanlar[i] < toplamPuanlar[kazanan]) kazanan = i;

            sb.AppendLine($"<b>MAÇ BİTTİ ({oynanan}/{hedefEl} El) — Kazanan: {oyuncuAdlari[kazanan]}</b>");
        }
        else
        {
            sb.AppendLine($"<size=85%>El: {oynanan} / {hedefEl}</size>");
        }
    }

    string MetniHedefeYazVeDondur(string sonuc)
    {
        if (hedefSkorYazisi != null)
            hedefSkorYazisi.text = sonuc;

        return sonuc;
    }

    bool OyuncuActiMi(int oyuncuIndex)
    {
        if (oyuncuIndex == 0)
        {
            if (GameRules.Instance != null && GameRules.Instance.oyuncuActiMi) return true;
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.elAcildiMi) return true;
        }

        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup != null && grup.acanOyuncuIndex == oyuncuIndex)
                    return true;
            }
        }
        return false;
    }

    bool OyuncuCiftActiMi(int oyuncuIndex, out int ciftGrubuSayisi)
    {
        ciftGrubuSayisi = 0;
        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null)
            return false;

        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup != null && grup.acanOyuncuIndex == oyuncuIndex && grup.tur == PerTuru.Cift)
                ciftGrubuSayisi++;
        }

        return ciftGrubuSayisi > 0;
    }

    int OyuncuSeriPuaniniAl(int oyuncuIndex)
    {
        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null)
            return 0;

        int toplam = 0;
        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null || grup.acanOyuncuIndex != oyuncuIndex || grup.tur != PerTuru.Seri)
                continue;

            foreach (int sayi in grup.sayilar)
                toplam += Mathf.Max(0, sayi);
        }

        return toplam;
    }

    void KalanTasBilgisiAl(int oyuncuIndex, out int toplamSayi, out bool okeyVar)
    {
        toplamSayi = 0;
        okeyVar = false;

        Transform alan = null;
        if (GameRules.Instance != null && GameRules.Instance.istaKalar != null && oyuncuIndex < GameRules.Instance.istaKalar.Length)
            alan = GameRules.Instance.istaKalar[oyuncuIndex];

        if (alan == null) return;

        var taslar = alan.GetComponentsInChildren<Tile>(false);
        foreach (var t in taslar)
        {
            if (t == null || t.atildi) continue;

            bool gercekOkey = !t.sahteOkeyMi && (t.okeyMi ||
                (MasaYoneticisi.Instance != null &&
                 t.sayi == MasaYoneticisi.Instance.okeySayi &&
                 t.renk == MasaYoneticisi.Instance.okeyRenk));

            if (gercekOkey)
                okeyVar = true;

            toplamSayi += Mathf.Max(0, t.sayi);
        }
    }
}