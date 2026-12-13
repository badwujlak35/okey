using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class AkilliBot : MonoBehaviour
{
    // YERDEKİ TAŞ İŞİNE YARAR MI? - ARTIK SEÇİCİ!
    public bool YerdekiTasIsimeYararMi(List<Tile> botEli, Tile yerdekiTas)
    {
        if (yerdekiTas == null) return false;
        if (botEli == null || botEli.Count == 0) return false;

        // Sahte okey (0) her zaman işe yarar!
        if (yerdekiTas.sayi == 0) return true;

        // 1. ÇİFT - Aynı sayı ve aynı renk
        // ESKİ: Direkt alıyordu -> YENİ: %40 şansla alıyor, yoksa ortadan çeksin
        if (botEli.Any(t => t.sayi == yerdekiTas.sayi && t.renk == yerdekiTas.renk))
        {
            // Elinde zaten çifti varsa 3. aynı taşı almaya gerek yok
            int ayniTasSayisi = botEli.Count(t => t.sayi == yerdekiTas.sayi && t.renk == yerdekiTas.renk);
            if (ayniTasSayisi >= 2) return false; // Zaten çifti var, alma
            return Random.Range(0, 100) < 40; // %40 şansla al
        }

        // 2. PER - Aynı sayı farklı renk
        // ESKİ: 2 tane varsa alıyordu -> YENİ: 2 tane varsa %70 şansla al
        int ayniSayiFarkliRenk = botEli.Count(t => t.sayi == yerdekiTas.sayi && t.renk != yerdekiTas.renk);
        if (ayniSayiFarkliRenk >= 2)
        {
            return Random.Range(0, 100) < 70; // %70 şans
        }
        // Sadece 1 tane aynı sayı varsa alma, ortadan çek
        if (ayniSayiFarkliRenk == 1)
        {
            return false;
        }

        // 3. SERİ - Aynı renk, sayı yakın mı?
        var ayniRenkler = botEli.Where(t => t.renk == yerdekiTas.renk).ToList();
        int seriPuan = 0;
        foreach (var t in ayniRenkler)
        {
            if (Mathf.Abs(t.sayi - yerdekiTas.sayi) == 1) seriPuan++;
            // 5 ve 7 varsa 6 lazım
            if (Mathf.Abs(t.sayi - yerdekiTas.sayi) == 2)
            {
                int aradakiSayi = (t.sayi + yerdekiTas.sayi) / 2;
                if (ayniRenkler.Any(x => x.sayi == aradakiSayi)) seriPuan += 2;
            }
        }

        // Seri için en az 2 bağlantı lazım (örn: 4-5 var, 6 gelirse)
        if (seriPuan >= 2) return true;
        if (seriPuan == 1) return Random.Range(0, 100) < 30; // Tek bağlantı %30

        return false;
    }

    // EN GEREKSİZ TAŞI BUL
    public Tile EnGereksizTasiBul(List<Tile> botEli)
    {
        if (botEli == null || botEli.Count == 0) return null;

        Tile enGereksiz = botEli[0];
        int enAzPuan = 999;

        foreach (var tas in botEli)
        {
            // Sahte okeyi asla atma!
            if (tas.sayi == 0) continue;

            int puan = 0;
            puan += botEli.Count(t => t.sayi == tas.sayi) * 3; // Aynı sayı çok değerli
            puan += botEli.Count(t => t.renk == tas.renk && Mathf.Abs(t.sayi - tas.sayi) == 1) * 4; // Seri çok değerli
            puan += botEli.Count(t => t.renk == tas.renk && Mathf.Abs(t.sayi - tas.sayi) == 2) * 2; // Yakın seri

            if (puan < enAzPuan)
            {
                enAzPuan = puan;
                enGereksiz = tas;
            }
        }
        return enGereksiz;
    }
}