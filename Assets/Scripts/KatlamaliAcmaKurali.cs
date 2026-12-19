using UnityEngine;

public class KatlamaliAcmaKurali : MonoBehaviour
{
    public static KatlamaliAcmaKurali Instance { get; private set; }

    [Header("Katlamalı Açma Kuralı")]
    public bool aktif = true;
    public int baslangicSeriBaraji = 101;
    public int baslangicCiftBaraji = 5;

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
        Sifirla();
    }

    public void Sifirla()
    {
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
            sebep = $"Katlamalı kural: En az {gereken} puan açmalısın (Mevcut: {toplamPuan}).";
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
            sebep = $"Katlamalı kural: En az {gereken} çift açmalısın (Mevcut: {ciftSayisi}).";
            return false;
        }
        sebep = "";
        return true;
    }

    public void SeriAcilisKaydet(int toplamPuan)
    {
        if (!aktif || toplamPuan <= 0) return;

        if (!seriBarajiKilitli)
        {
            kilitliSeriBaraji = toplamPuan;
            seriBarajiKilitli = true;
            enYuksekSeriPuan = toplamPuan;
            return;
        }

        if (toplamPuan > enYuksekSeriPuan)
            enYuksekSeriPuan = toplamPuan;
    }

    public void CiftAcilisKaydet(int ciftSayisi)
    {
        if (!aktif || ciftSayisi <= 0) return;

        if (!ciftBarajiKilitli)
        {
            kilitliCiftBaraji = ciftSayisi;
            ciftBarajiKilitli = true;
            enYuksekCiftSayisi = ciftSayisi;
            return;
        }

        if (ciftSayisi > enYuksekCiftSayisi)
            enYuksekCiftSayisi = ciftSayisi;
    }
}