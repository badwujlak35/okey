using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class AkilliBot : MonoBehaviour
{
    bool MasadakiGrubaIslenebilirMi(Tile tas)
    {
        if (tas == null || IslemeYoneticisi.Instance == null) return false;
        IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();

        bool seriUygun = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Seri).Count > 0;
        bool ciftUygun = IslemeYoneticisi.Instance.UygunGruplariBul(tas, PerTuru.Cift).Count > 0;
        return seriUygun || ciftUygun;
    }

    // YERDEKİ TAŞ İŞİNE YARAR MI? - ARTIK SEÇİCİ!
    public bool YerdekiTasIsimeYararMi(List<Tile> botEli, Tile yerdekiTas)
    {
        if (yerdekiTas == null) return false;
        if (botEli == null || botEli.Count == 0) return false;

        // Sahte okey (0) her zaman işe yarar!
        if (yerdekiTas.sayi == 0) return true;

        // 1. ÇİFT - Aynı sayı ve aynı renk
        if (botEli.Any(t => t.sayi == yerdekiTas.sayi && t.renk == yerdekiTas.renk))
        {
            int ayniTasSayisi = botEli.Count(t => t.sayi == yerdekiTas.sayi && t.renk == yerdekiTas.renk);
            if (ayniTasSayisi >= 2) return false;
            return Random.Range(0, 100) < 40;
        }

        // 2. PER - Aynı sayı farklı renk
        int ayniSayiFarkliRenk = botEli.Count(t => t.sayi == yerdekiTas.sayi && t.renk != yerdekiTas.renk);
        if (ayniSayiFarkliRenk >= 2)
        {
            return Random.Range(0, 100) < 70;
        }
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
            if (Mathf.Abs(t.sayi - yerdekiTas.sayi) == 2)
            {
                int aradakiSayi = (t.sayi + yerdekiTas.sayi) / 2;
                if (ayniRenkler.Any(x => x.sayi == aradakiSayi)) seriPuan += 2;
            }
        }

        if (seriPuan >= 2) return true;
        if (seriPuan == 1) return Random.Range(0, 100) < 30;

        return false;
    }

    // EN GEREKSİZ TAŞI BUL
    public Tile EnGereksizTasiBul(List<Tile> botEli)
    {
        if (botEli == null || botEli.Count == 0) return null;

        Tile enGereksiz = null;
        int enAzPuan = int.MaxValue;

        foreach (var tas in botEli)
        {
            if (tas == null) continue;

            // Sahte okeyi (0) asla atma!
            if (tas.sayi == 0 || tas.sahteOkeyMi) continue;

            int puan = 0;

            // Masadaki açık per veya çift gruplarına işlenebilecek işlek taşları koru
            if (MasadakiGrubaIslenebilirMi(tas))
                puan += 1000;

            puan += botEli.Count(t => t.sayi == tas.sayi) * 3;
            puan += botEli.Count(t => t.renk == tas.renk && Mathf.Abs(t.sayi - tas.sayi) == 1) * 4;
            puan += botEli.Count(t => t.renk == tas.renk && Mathf.Abs(t.sayi - tas.sayi) == 2) * 2;

            if (puan < enAzPuan)
            {
                enAzPuan = puan;
                enGereksiz = tas;
            }
        }

        return enGereksiz ?? botEli[0];
    }
}