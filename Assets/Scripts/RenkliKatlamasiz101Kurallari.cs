using System;
using System.Collections.Generic;

[Serializable]
public class Renkli101ElSonuGirdisi
{
    public int oyuncuSayisi = 4;
    public int bitirenOyuncu = -1;
    public int elGostergeRengi = -1;    // -1: atanmamis, 0..3: o elin aktif gosterge rengi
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
    public const int AcamayanCeza = 202;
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

        int hedefIdx = (baslayan22TasOyuncuIdx >= 0 && baslayan22TasOyuncuIdx < oyuncuRenkleri.Length && oyuncuRenkleri[baslayan22TasOyuncuIdx] < 0)
            ? baslayan22TasOyuncuIdx
            : Array.FindIndex(oyuncuRenkleri, r => r < 0);

        if (hedefIdx >= 0)
            oyuncuRenkleri[hedefIdx] = gostergeRenk;
    }

    public static int YandanAcilisCezasiHesapla(int tasDegeri, bool ciftAcilisi)
    {
        return Math.Max(0, tasDegeri) * (ciftAcilisi ? 20 : 10);
    }

    public static Renkli101ElSonuSonucu ElSonuHesapla(Renkli101ElSonuGirdisi g)
    {
        int n = g.oyuncuSayisi;
        var sonuc = new Renkli101ElSonuSonucu { puanDegisimleri = new int[n] };

        int aktifRenk = g.elGostergeRengi;
        if (aktifRenk < 0 && g.bitirenOyuncu >= 0 && g.bitirenOyuncu < n && g.oyuncuRenkleri != null)
            aktifRenk = g.oyuncuRenkleri[g.bitirenOyuncu];
        int bitirenRenk = (g.bitirenOyuncu >= 0 && g.bitirenOyuncu < n && g.oyuncuRenkleri != null)
    ? g.oyuncuRenkleri[g.bitirenOyuncu]
    : -1;

        bool bitirenKendiRenginde = aktifRenk >= 0 && bitirenRenk == aktifRenk;
        int ozelBitisCarpani = 1;
        if (g.okeyAtarakBitti && g.cifteBitti) ozelBitisCarpani = 8;
        else if (g.okeyAtarakBitti || g.cifteBitti) ozelBitisCarpani = 4;

        int eldenCarpani = g.eldenBitti ? 2 : 1;

        for (int i = 0; i < n; i++)
        {
            int oyuncuRenk = (g.oyuncuRenkleri != null && i < g.oyuncuRenkleri.Length) ? g.oyuncuRenkleri[i] : -1;
            bool kendiRengi = aktifRenk >= 0 && oyuncuRenk == aktifRenk;

            if (i == g.bitirenOyuncu)
            {
                int bonus = kendiRengi ? RenkliBitisBonus : NormalBitisBonus;
                sonuc.puanDegisimleri[i] = bonus * ozelBitisCarpani * eldenCarpani;
            }
            else
            {
                bool actiMi = g.oyuncuActiMi != null && i < g.oyuncuActiMi.Length && g.oyuncuActiMi[i];
                int tabanPuan = actiMi
                    ? ((g.kalanTasToplamlari != null && i < g.kalanTasToplamlari.Length) ? g.kalanTasToplamlari[i] : 0)
                    : AcamayanCeza;

                int renkCarpani = kendiRengi ? 2 : 1;
                int cezaCarpani = ozelBitisCarpani * eldenCarpani * renkCarpani;

                // Elde okey cezasi yalnizca acmis oyunculara uygulanir.
                bool okeyVar = actiMi && g.eldeOkeyVar != null && i < g.eldeOkeyVar.Length && g.eldeOkeyVar[i];
                int okeyPayi = okeyVar ? (kendiRengi ? RenkliOkeyCezasi : OkeyCezasi) : 0;

                sonuc.puanDegisimleri[i] = (tabanPuan * cezaCarpani) + okeyPayi;
            }

            if (g.atilanOkeyCeza != null && i < g.atilanOkeyCeza.Length)
                sonuc.puanDegisimleri[i] += g.atilanOkeyCeza[i];

            if (g.yandanAcilisCeza != null && i < g.yandanAcilisCeza.Length)
                sonuc.puanDegisimleri[i] += g.yandanAcilisCeza[i];
        }

        sonuc.ozet = $"Biten:{g.bitirenOyuncu} | Renk:{aktifRenk} | Ozel:{ozelBitisCarpani}x | Elden:{eldenCarpani}x";
        return sonuc;
    }
}