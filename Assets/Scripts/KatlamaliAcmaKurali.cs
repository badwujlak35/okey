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
    }

    public int GerekliSeriBaraji()
    {
        if (!aktif || enYuksekSeriPuan <= 0)
            return baslangicSeriBaraji;

        return enYuksekSeriPuan + 1;
    }

    public int GerekliCiftBaraji()
    {
        if (!aktif || enYuksekCiftSayisi <= 0)
            return baslangicCiftBaraji;

        return enYuksekCiftSayisi + 1;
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
        if (!aktif) return;
        if (toplamPuan > enYuksekSeriPuan)
            enYuksekSeriPuan = toplamPuan;
    }

    public void CiftAcilisKaydet(int ciftSayisi)
    {
        if (!aktif) return;
        if (ciftSayisi > enYuksekCiftSayisi)
            enYuksekCiftSayisi = ciftSayisi;
    }
}