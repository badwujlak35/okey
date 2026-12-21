using UnityEngine;

public class KatlamaliAcmaKurali : MonoBehaviour
{
    public static KatlamaliAcmaKurali Instance { get; private set; }

    [Header("Katlamalı Açma Kuralı")]
    public bool aktif = true;
    public int baslangicSeriBaraji = 101;
    public int baslangicCiftBaraji = 5;

    [Header("Ayarlar / PlayerPrefs Anahtarları")]
    public string katlamaliPrefKey = "Katlamali";
    public bool ayarlardaYoksaAktif = true;

    [Header("Masadaki En Yüksek Değerler")]
    public int enYuksekSeriPuan = 0;
    public int enYuksekCiftSayisi = 0;

    private bool seriBarajiKilitli = false;
    private int kilitliSeriBaraji = 0;

    private bool ciftBarajiKilitli = false;
    private int kilitliCiftBaraji = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        AyarModunuYukle();
        Sifirla();
    }

    public void AyarModunuYukle()
    {
        bool varsayilan = ayarlardaYoksaAktif ? true : aktif;

        if (!string.IsNullOrEmpty(katlamaliPrefKey) && PlayerPrefs.HasKey(katlamaliPrefKey))
        {
            aktif = PlayerPrefs.GetInt(katlamaliPrefKey, varsayilan ? 1 : 0) == 1;
        }
        else if (PlayerPrefs.HasKey("Katlamali101"))
        {
            aktif = PlayerPrefs.GetInt("Katlamali101", varsayilan ? 1 : 0) == 1;
        }
        else
        {
            aktif = varsayilan;
        }
    }

    public void KatlamaliModuAyarla(bool katlamaliAktif, bool kaydet = true)
    {
        aktif = katlamaliAktif;
        if (kaydet && !string.IsNullOrEmpty(katlamaliPrefKey))
        {
            PlayerPrefs.SetInt(katlamaliPrefKey, aktif ? 1 : 0);
            PlayerPrefs.Save();
        }
        Sifirla();
    }

    public void Sifirla()
    {
        AyarModunuYukle();
        enYuksekSeriPuan = 0;
        enYuksekCiftSayisi = 0;
        seriBarajiKilitli = false;
        kilitliSeriBaraji = 0;
        ciftBarajiKilitli = false;
        kilitliCiftBaraji = 0;
    }

    public int GerekliSeriBaraji()
    {
        if (!aktif)
            return baslangicSeriBaraji;

        if (seriBarajiKilitli && kilitliSeriBaraji > 0)
            return kilitliSeriBaraji;

        return baslangicSeriBaraji;
    }

    public int GerekliCiftBaraji()
    {
        if (!aktif)
            return baslangicCiftBaraji;

        if (ciftBarajiKilitli && kilitliCiftBaraji > 0)
            return kilitliCiftBaraji;

        return baslangicCiftBaraji;
    }

    public bool SeriAcabilirMi(int toplamPuan, out string sebep)
    {
        int gereken = GerekliSeriBaraji();
        if (toplamPuan < gereken)
        {
            sebep = aktif
                ? $"Katlamalı kural: En az {gereken} puan açmalısın (Mevcut: {toplamPuan})."
                : $"Katlamasız kural: En az {gereken} puan açmalısın (Mevcut: {toplamPuan}).";
            return false;
        }
        sebep = "";
        return true;
    }

    public bool CiftAcabilirMi(int ciftSayisi, out string sebep)
    {
        int gereken = GerekliCiftBaraji();
        if (ciftSayisi < gereken)
        {
            sebep = aktif
                ? $"Katlamalı kural: En az {gereken} çift açmalısın (Mevcut: {ciftSayisi})."
                : $"Katlamasız kural: En az {gereken} çift açmalısın (Mevcut: {ciftSayisi}).";
            return false;
        }
        sebep = "";
        return true;
    }

    public void SeriAcilisKaydet(int toplamPuan)
    {
        if (!aktif || toplamPuan <= 0) return;

        if (toplamPuan > enYuksekSeriPuan)
            enYuksekSeriPuan = toplamPuan;

        int yeniBaraj = toplamPuan + 1;
        if (!seriBarajiKilitli || yeniBaraj > kilitliSeriBaraji)
        {
            kilitliSeriBaraji = yeniBaraj;
            seriBarajiKilitli = true;
        }
    }

    public void CiftAcilisKaydet(int ciftSayisi)
    {
        if (!aktif || ciftSayisi <= 0) return;

        if (ciftSayisi > enYuksekCiftSayisi)
            enYuksekCiftSayisi = ciftSayisi;

        int yeniBaraj = ciftSayisi + 1;
        if (!ciftBarajiKilitli || yeniBaraj > kilitliCiftBaraji)
        {
            kilitliCiftBaraji = yeniBaraj;
            ciftBarajiKilitli = true;
        }
    }
}