using System;
using System.Collections.Generic;

[Serializable]
public class Renkli101ElSonuGirdisi
{
    public int oyuncuSayisi = 4;
    public int bitirenOyuncu = -1;
    public int[] oyuncuRenkleri;       // -1: atanmamis, 0..3: renk indeksi
    public int[] kalanTasToplamlari;
    public bool[] eldeOkeyVar;
    public bool[] oyuncuActiMi;

    public bool okeyAtarakBitti;
    public bool cifteBitti;
    public bool eldenBitti;            // kimse acmadan bitis
    public int[] atilanOkeyCeza;       // yere okey atip baskasina aldiranlara 101
    public int[] yandanAcilisCeza;     // ilk acilisi soldan tasla yaptiranlara 10x / 20x
}

[Serializable]
public class Renkli101ElSonuSonucu
{
    public int[] puanDegisimleri;
    public string ozet;
}

public static class RenkliKatlamasiz101Kurallari
{
    public const int SeriBaraji = 101;
    public const int CiftBaraji = 5;
    public const int NormalBitisBonus = -101;
    public const int RenkliBitisBonus = -202;
    public const int OkeyCezasi = 101;
    public const int RenkliOkeyCezasi = 202;

    public static void GostergeIleRenkAta(int gostergeRenk, int[] oyuncuRenkleri, int baslayan22TasOyuncuIdx = -1)
    {
        if (oyuncuRenkleri == null || oyuncuRenkleri.Length == 0) return;

        for (int i = 0; i < oyuncuRenkleri.Length; i++)
        {
            if (oyuncuRenkleri[i] == gostergeRenk)
                return; // Ayni renk tekrar cikti, yeni renk atanmaz.
        }

        int atanmisSayisi = 0;
        for (int i = 0; i < oyuncuRenkleri.Length; i++)
            if (oyuncuRenkleri[i] >= 0) atanmisSayisi++;

        if (atanmisSayisi == oyuncuRenkleri.Length - 1)
        {
            int bosIdx = Array.FindIndex(oyuncuRenkleri, r => r < 0);
            if (bosIdx >= 0)
                oyuncuRenkleri[bosIdx] = BulunmayanRengiSec(oyuncuRenkleri, gostergeRenk);
            return;
        }

        int hedefIdx = (baslayan22TasOyuncuIdx >= 0 && baslayan22TasOyuncuIdx < oyuncuRenkleri.Length && oyuncuRenkleri[baslayan22TasOyuncuIdx] < 0)
            ? baslayan22TasOyuncuIdx
            : Array.FindIndex(oyuncuRenkleri, r => r < 0);

        if (hedefIdx >= 0)
            oyuncuRenkleri[hedefIdx] = gostergeRenk;
    }

    private static int BulunmayanRengiSec(int[] oyuncuRenkleri, int sonRenk)
    {
        var kullanilan = new HashSet<int> { sonRenk };
        foreach (int r in oyuncuRenkleri)
            if (r >= 0) kullanilan.Add(r);

        for (int c = 0; c < 4; c++)
            if (!kullanilan.Contains(c)) return c;
        return sonRenk;
    }

    public static int YandanAcilisCezasiHesapla(int tasDegeri, bool ciftAcilisi)
    {
        return Math.Max(0, tasDegeri) * (ciftAcilisi ? 20 : 10);
    }

    public static Renkli101ElSonuSonucu ElSonuHesapla(Renkli101ElSonuGirdisi g)
    {
        int n = g.oyuncuSayisi;
        var sonuc = new Renkli101ElSonuSonucu { puanDegisimleri = new int[n] };

        int bitirenRenk = (g.bitirenOyuncu >= 0 && g.bitirenOyuncu < n) ? g.oyuncuRenkleri[g.bitirenOyuncu] : -1;

        int temelCarpani = 1;
        if (g.okeyAtarakBitti && g.cifteBitti) temelCarpani = 8;
        else if (g.okeyAtarakBitti || g.cifteBitti) temelCarpani = 4;

        for (int i = 0; i < n; i++)
        {
            bool kendiRengi = bitirenRenk >= 0 && g.oyuncuRenkleri[i] == bitirenRenk;
            int oyuncuCarpani = temelCarpani;

            if (i == g.bitirenOyuncu)
            {
                if (kendiRengi)
                {
                    int renkliCarpani = g.eldenBitti ? (temelCarpani == 1 ? 4 : temelCarpani * 2) : 2;
                    sonuc.puanDegisimleri[i] = NormalBitisBonus * renkliCarpani;
                }
                else
                {
                    int normalCarpani = g.eldenBitti ? temelCarpani * 2 : temelCarpani;
                    sonuc.puanDegisimleri[i] = NormalBitisBonus * normalCarpani;
                }
            }
            else
            {
                int kalan = (g.kalanTasToplamlari != null && i < g.kalanTasToplamlari.Length) ? g.kalanTasToplamlari[i] : 0;
                bool okeyVar = g.eldeOkeyVar != null && i < g.eldeOkeyVar.Length && g.eldeOkeyVar[i];
                int okeyPayi = okeyVar ? (kendiRengi ? RenkliOkeyCezasi : OkeyCezasi) : 0;

                if (kendiRengi)
                    oyuncuCarpani = g.eldenBitti ? (temelCarpani == 1 ? 4 : temelCarpani * 2) : Math.Max(2, temelCarpani * 2);
                else if (g.eldenBitti)
                    oyuncuCarpani = temelCarpani * 2;

                sonuc.puanDegisimleri[i] = (kalan * oyuncuCarpani) + okeyPayi;
            }

            if (g.atilanOkeyCeza != null && i < g.atilanOkeyCeza.Length)
                sonuc.puanDegisimleri[i] += g.atilanOkeyCeza[i];

            if (g.yandanAcilisCeza != null && i < g.yandanAcilisCeza.Length)
                sonuc.puanDegisimleri[i] += g.yandanAcilisCeza[i];
        }

        sonuc.ozet = $"Biten:{g.bitirenOyuncu} | Temel:{temelCarpani}x | Elden:{g.eldenBitti}";
        return sonuc;
    }
}