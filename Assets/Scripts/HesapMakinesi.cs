using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class HesapMakinesiGirdi
{
    public int oyuncuSayisi = 4;
    public int bitirenOyuncu = -1; // -1: Deste bitti
    public int elGostergeRengi = -1;
    public int[] oyuncuRenkleri = new int[] { -1, -1, -1, -1 };
    public int[] kalanTasToplamlari = new int[4];
    public bool[] eldeOkeyVar = new bool[4];
    public bool[] oyuncuActiMi = new bool[4];
    public bool okeyAtarakBitti = false;
    public bool cifteBitti = false;
    public bool eldenBitti = false;
    public int[] atilanOkeyCeza = new int[4];
    public int[] yandanAcilisCeza = new int[4];
}

[Serializable]
public class HesapMakinesiSonuc
{
    public int[] puanDegisimleri = new int[4];
    public int[] carpanlar = new int[] { 1, 1, 1, 1 };
    public string ozet = "";
}

public static class HesapMakinesi
{
    public const int AcamamaCezasi = 202;
    public const int KendiRengindeBitisPuani = -202;

    internal static int BitisCarpaniHesapla(HesapMakinesiGirdi girdi)
    {
        int carpani = 1;
        if (girdi.okeyAtarakBitti) carpani *= 2;
        if (girdi.cifteBitti) carpani *= 2;
        if (girdi.eldenBitti) carpani *= 2;
        return carpani;
    }

    static int GostergeyiOyuncuRengineCevir(int gostergeRenkKodu)
    {
        return gostergeRenkKodu switch
        {
            0 => 1, // Mavi
            1 => 2, // Siyah
            2 => 0, // Kirmizi
            3 => 3, // Sari
            _ => -1
        };
    }

    public static HesapMakinesiSonuc ElHesapla(HesapMakinesiGirdi girdi)
    {
        var sonuc = new HesapMakinesiSonuc();
        int n = Mathf.Clamp(girdi != null ? girdi.oyuncuSayisi : 4, 2, 4);
        sonuc.puanDegisimleri = new int[n];
        sonuc.carpanlar = new int[n];
        for (int i = 0; i < n; i++) sonuc.carpanlar[i] = 1;

        if (girdi == null)
        {
            sonuc.ozet = "Girdi bos";
            return sonuc;
        }

        int[] renkler = RenkDizisiniAl(girdi.oyuncuRenkleri, n);
        int hamGosterge = girdi.elGostergeRengi;
        int eslesenGostergeRenk = GostergeyiOyuncuRengineCevir(hamGosterge);

        var eslesenOyuncular = new HashSet<int>();
        if (eslesenGostergeRenk >= 0)
        {
            for (int i = 0; i < n; i++)
            {
                if (renkler[i] == eslesenGostergeRenk)
                    eslesenOyuncular.Add(i);
            }
        }

        int ilkRenkSahibi = -1;
        for (int i = 0; i < n; i++)
        {
            if (eslesenOyuncular.Contains(i))
            {
                ilkRenkSahibi = i;
                break;
            }
        }

        // 1) Deste bitti: gostergedeki renge sahip olan tum oyuncular x2
        if (girdi.bitirenOyuncu < 0 || girdi.bitirenOyuncu >= n)
        {
            for (int i = 0; i < n; i++)
            {
                bool acti = girdi.oyuncuActiMi != null && i < girdi.oyuncuActiMi.Length && girdi.oyuncuActiMi[i];
                int kalan = (girdi.kalanTasToplamlari != null && i < girdi.kalanTasToplamlari.Length)
                    ? Mathf.Max(0, girdi.kalanTasToplamlari[i])
                    : 0;
                int baz = acti ? kalan : AcamamaCezasi;

                int okeyCeza = (girdi.atilanOkeyCeza != null && i < girdi.atilanOkeyCeza.Length) ? girdi.atilanOkeyCeza[i] : 0;
                int yanCeza = (girdi.yandanAcilisCeza != null && i < girdi.yandanAcilisCeza.Length) ? girdi.yandanAcilisCeza[i] : 0;

                int carpan = eslesenOyuncular.Contains(i) ? 2 : 1;
                sonuc.carpanlar[i] = carpan;
                sonuc.puanDegisimleri[i] = (baz * carpan) + okeyCeza + yanCeza;
            }

            Debug.Log($"[SkorLog] DesteBitti hamGosterge={hamGosterge} -> eslesen={eslesenGostergeRenk}, renkler={string.Join(",", renkler)}, eslesenIdx={string.Join(",", eslesenOyuncular)}");
            sonuc.ozet = eslesenOyuncular.Count > 0
                ? $"Deste bitti (Eslesenler x2: {string.Join(",", eslesenOyuncular)})"
                : "Deste bitti (x1)";
            return sonuc;
        }

        int biten = girdi.bitirenOyuncu;
        bool kendiRengindeBitti = eslesenOyuncular.Contains(biten);
        int bitisCarpani = BitisCarpaniHesapla(girdi);
        Debug.Log($"[SkorLog] hamGosterge={hamGosterge} -> eslesen={eslesenGostergeRenk}, renkler={string.Join(",", renkler)}, ilkRenkSahibi={ilkRenkSahibi}, biten={biten}, kendiRengindeBitti={kendiRengindeBitti}, bitisCarpani={bitisCarpani}");

        // 2) Kendi renginde bitis: biten -202 * bitisCarpani, rakipler 2 * bitisCarpani
        if (kendiRengindeBitti)
        {
            int bitenOkeyCeza = (girdi.atilanOkeyCeza != null && biten < girdi.atilanOkeyCeza.Length) ? girdi.atilanOkeyCeza[biten] : 0;
            int bitenYanCeza = (girdi.yandanAcilisCeza != null && biten < girdi.yandanAcilisCeza.Length) ? girdi.yandanAcilisCeza[biten] : 0;

            sonuc.puanDegisimleri[biten] = (KendiRengindeBitisPuani * bitisCarpani) + bitenOkeyCeza + bitenYanCeza;
            sonuc.carpanlar[biten] = 2 * bitisCarpani;

            for (int i = 0; i < n; i++)
            {
                if (i == biten) continue;

                bool acti = girdi.oyuncuActiMi != null && i < girdi.oyuncuActiMi.Length && girdi.oyuncuActiMi[i];
                int kalan = (girdi.kalanTasToplamlari != null && i < girdi.kalanTasToplamlari.Length)
                    ? Mathf.Max(0, girdi.kalanTasToplamlari[i])
                    : 0;
                int baz = acti ? kalan : AcamamaCezasi;

                int okeyCeza = (girdi.atilanOkeyCeza != null && i < girdi.atilanOkeyCeza.Length) ? girdi.atilanOkeyCeza[i] : 0;
                int yanCeza = (girdi.yandanAcilisCeza != null && i < girdi.yandanAcilisCeza.Length) ? girdi.yandanAcilisCeza[i] : 0;

                int toplamCarpan = 2 * bitisCarpani;
                sonuc.carpanlar[i] = toplamCarpan;
                sonuc.puanDegisimleri[i] = (baz * toplamCarpan) + okeyCeza + yanCeza;
            }

            sonuc.ozet = $"Kendi renginde bitis ({KendiRengindeBitisPuani * bitisCarpani}, rakipler x{2 * bitisCarpani})";
            return sonuc;
        }

        // 3) Kendi rengi degilken bitis: biten -101 * bitisCarpani, gostergedeki renge sahip olanlar 2 * bitisCarpani
        for (int i = 0; i < n; i++)
        {
            int okeyCeza = (girdi.atilanOkeyCeza != null && i < girdi.atilanOkeyCeza.Length) ? girdi.atilanOkeyCeza[i] : 0;
            int yanCeza = (girdi.yandanAcilisCeza != null && i < girdi.yandanAcilisCeza.Length) ? girdi.yandanAcilisCeza[i] : 0;

            if (i == biten)
            {
                sonuc.carpanlar[i] = bitisCarpani;
                sonuc.puanDegisimleri[i] = (-101 * bitisCarpani) + okeyCeza + yanCeza;
                continue;
            }

            bool acti = girdi.oyuncuActiMi != null && i < girdi.oyuncuActiMi.Length && girdi.oyuncuActiMi[i];
            int kalan = (girdi.kalanTasToplamlari != null && i < girdi.kalanTasToplamlari.Length)
                ? Mathf.Max(0, girdi.kalanTasToplamlari[i])
                : 0;
            int baz = acti ? kalan : AcamamaCezasi;

            int renkCarpani = eslesenOyuncular.Contains(i) ? 2 : 1;
            int toplamCarpan = renkCarpani * bitisCarpani;
            sonuc.carpanlar[i] = toplamCarpan;
            sonuc.puanDegisimleri[i] = (baz * toplamCarpan) + okeyCeza + yanCeza;
        }

        sonuc.ozet = eslesenOyuncular.Count > 0
            ? $"Bitis (-{101 * bitisCarpani}, eslesenler x{2 * bitisCarpani}: {string.Join(",", eslesenOyuncular)})"
            : $"Bitis (-{101 * bitisCarpani}, x{bitisCarpani})";
        return sonuc;
    }

    public static string MacOzetiHesapla(int[] toplamSkorlar, int mevcutEl, int hedefEl, string[] isimler = null)
    {
        if (toplamSkorlar == null || toplamSkorlar.Length == 0)
            return "";

        int kazananIdx = 0;
        int enDusukSkor = toplamSkorlar[0];
        for (int i = 1; i < toplamSkorlar.Length; i++)
        {
            if (toplamSkorlar[i] < enDusukSkor)
            {
                enDusukSkor = toplamSkorlar[i];
                kazananIdx = i;
            }
        }

        string ad = (isimler != null && kazananIdx < isimler.Length && !string.IsNullOrEmpty(isimler[kazananIdx]))
            ? isimler[kazananIdx]
            : (kazananIdx == 0 ? "SEN" : $"Bot {kazananIdx}");

        string etiket = (hedefEl > 0 && mevcutEl >= hedefEl) ? $"MAC SONU ({mevcutEl}/{hedefEl})" : $"LIDER ({mevcutEl}/{Mathf.Max(1, hedefEl)})";
        return $"{etiket} - Kazanan: {ad} ({enDusukSkor} puan)";
    }

    static int[] RenkDizisiniAl(int[] kaynak, int n)
    {
        int[] dizi = new int[n];
        for (int i = 0; i < n; i++) dizi[i] = -1;

        if (kaynak != null)
        {
            for (int i = 0; i < n && i < kaynak.Length; i++)
                dizi[i] = kaynak[i];
        }
        return dizi;
    }
}