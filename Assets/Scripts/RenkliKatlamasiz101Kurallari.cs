using System;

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
    public bool eldenBitti;            // kimse acmadan, tur donmeden bitis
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
    public const int EldenBitisBonus = -404;
    public const int EldenRenkliBitisBonus = -808;
    public const int AcamayanCeza = 202;
    public const int OkeyCezasi = 101;
    public const int RenkliOkeyCezasi = 202;

    public static bool EldenBitmeGecerliMi(bool kimseOnceAcmedi, bool tekHamledeBitti, bool islekYapilmadi)
    {
        return kimseOnceAcmedi && tekHamledeBitti && islekYapilmadi;
    }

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

        bool renkAtanmisMi = aktifRenk >= 0;
        bool desteBitti = g.bitirenOyuncu < 0 || g.bitirenOyuncu >= n;

        int bitisCarpani = 1;
        if (!desteBitti)
        {
            if (g.okeyAtarakBitti) bitisCarpani *= 2;
            if (g.cifteBitti) bitisCarpani *= 2;
            if (g.eldenBitti) bitisCarpani *= 2;
        }

        for (int i = 0; i < n; i++)
        {
            int oyuncuRenk = (g.oyuncuRenkleri != null && i < g.oyuncuRenkleri.Length) ? g.oyuncuRenkleri[i] : -1;
            bool renginSahibi = renkAtanmisMi && oyuncuRenk == aktifRenk;
            int renkCarpani = renginSahibi ? 2 : 1;

            if (!desteBitti && i == g.bitirenOyuncu)
            {
                int temelBonus = (renkAtanmisMi && bitirenRenk == aktifRenk)
                    ? RenkliBitisBonus   // -202
                    : NormalBitisBonus;  // -101

                sonuc.puanDegisimleri[i] = temelBonus * bitisCarpani;
            }
            else
            {
                bool actiMi = g.oyuncuActiMi != null && i < g.oyuncuActiMi.Length && g.oyuncuActiMi[i];
                int temelCeza = actiMi
                    ? ((g.kalanTasToplamlari != null && i < g.kalanTasToplamlari.Length) ? g.kalanTasToplamlari[i] : 0)
                    : AcamayanCeza; // 202

                int toplamCarpani = renkCarpani * (desteBitti ? 1 : bitisCarpani);
                bool okeyVar = actiMi && g.eldeOkeyVar != null && i < g.eldeOkeyVar.Length && g.eldeOkeyVar[i];
                int okeyPayi = okeyVar ? (renginSahibi ? RenkliOkeyCezasi : OkeyCezasi) : 0;

                sonuc.puanDegisimleri[i] = (temelCeza * toplamCarpani) + okeyPayi;
            }

            if (g.atilanOkeyCeza != null && i < g.atilanOkeyCeza.Length)
                sonuc.puanDegisimleri[i] += g.atilanOkeyCeza[i];

            if (g.yandanAcilisCeza != null && i < g.yandanAcilisCeza.Length)
                sonuc.puanDegisimleri[i] += g.yandanAcilisCeza[i];
        }

        sonuc.ozet = desteBitti
            ? $"DesteBitti | Renk:{aktifRenk}"
            : $"Biten:{g.bitirenOyuncu} | Renk:{aktifRenk} | Elden:{g.eldenBitti} | Carpan:{bitisCarpani}x";
        return sonuc;
    }
    public static class RenkliKatlamali101Kurallari
    {
        public static int AktifSeriBaraji { get; private set; } = RenkliKatlamasiz101Kurallari.SeriBaraji;
        public static int AktifCiftBaraji { get; private set; } = RenkliKatlamasiz101Kurallari.CiftBaraji;

        public static void YeniElSifirla()
        {
            AktifSeriBaraji = RenkliKatlamasiz101Kurallari.SeriBaraji;
            AktifCiftBaraji = RenkliKatlamasiz101Kurallari.CiftBaraji;
        }

        public static bool SeriAcilabilirMi(int acilanPuan) => acilanPuan >= AktifSeriBaraji;
        public static bool CiftAcilabilirMi(int acilanCiftSayisi) => acilanCiftSayisi >= AktifCiftBaraji;

        public static void SeriAcildiKaydet(int acilanPuan)
        {
            if (acilanPuan >= AktifSeriBaraji)
                AktifSeriBaraji = acilanPuan + 1;
        }

        public static void CiftAcildiKaydet(int acilanCiftSayisi)
        {
            if (acilanCiftSayisi >= AktifCiftBaraji)
                AktifCiftBaraji = acilanCiftSayisi + 1;
        }
    }
}