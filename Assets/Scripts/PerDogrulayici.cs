using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum PerKontrolSonucu
{
    Gecersiz,
    Seri,
    Cift
}

public static class PerDogrulayici
{
    public static bool SahteOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (t.sahteOkeyMi || t.sayi == 0) return true;
        string ad = t.name != null ? t.name.ToLower() : "";
        return ad.Contains("sahte");
    }

    // Sadece gercek okey jokerdir; sahte okey joker degildir
    public static bool GercekOkeyMi(Tile t, int okeySayi, int okeyRenk)
    {
        if (t == null) return false;
        if (SahteOkeyMi(t)) return false;
        if (t.okeyMi) return true;
        return okeySayi > 0 && t.sayi == okeySayi && t.renk == okeyRenk;
    }

    public static bool JokerMi(Tile t, int okeySayi, int okeyRenk)
    {
        return GercekOkeyMi(t, okeySayi, okeyRenk);
    }

    public static int EtkinSayi(Tile t, int okeySayi)
    {
        if (t == null) return 0;
        if (SahteOkeyMi(t))
            return okeySayi > 0 ? okeySayi : (t.sayi > 0 ? t.sayi : 1);
        return t.sayi;
    }

    public static int EtkinRenk(Tile t, int okeyRenk)
    {
        if (t == null) return -1;
        if (SahteOkeyMi(t))
            return okeyRenk >= 0 ? okeyRenk : t.renk;
        return t.renk;
    }

    public static PerKontrolSonucu KontrolEt(List<Tile> taslar, int okeySayi, int okeyRenk, out int toplamPuan)
    {
        toplamPuan = 0;
        if (taslar == null || taslar.Count < 2)
            return PerKontrolSonucu.Gecersiz;

        if (CiftMi(taslar, okeySayi, okeyRenk, out toplamPuan))
            return PerKontrolSonucu.Cift;

        if (SeriMi(taslar, okeySayi, okeyRenk, out toplamPuan))
            return PerKontrolSonucu.Seri;

        return PerKontrolSonucu.Gecersiz;
    }

    public static bool CiftMi(List<Tile> taslar, int okeySayi, int okeyRenk, out int puan)
    {
        puan = 0;
        if (taslar == null || taslar.Count != 2) return false;

        Tile a = taslar[0];
        Tile b = taslar[1];
        if (a == null || b == null) return false;

        bool aJoker = JokerMi(a, okeySayi, okeyRenk);
        bool bJoker = JokerMi(b, okeySayi, okeyRenk);

        int aSayi = EtkinSayi(a, okeySayi);
        int bSayi = EtkinSayi(b, okeySayi);
        int aRenk = EtkinRenk(a, okeyRenk);
        int bRenk = EtkinRenk(b, okeyRenk);

        int bazSayi = 0;

        if (!aJoker && !bJoker)
        {
            if (aSayi != bSayi || aRenk != bRenk) return false;
            bazSayi = aSayi;
        }
        else if (aJoker && !bJoker)
        {
            bazSayi = bSayi;
        }
        else if (!aJoker && bJoker)
        {
            bazSayi = aSayi;
        }
        else
        {
            bazSayi = okeySayi > 0 ? okeySayi : 1;
        }

        puan = bazSayi * 2;
        return true;
    }

    public static bool SeriMi(List<Tile> taslar, int okeySayi, int okeyRenk, out int puan)
    {
        puan = 0;
        if (taslar == null || taslar.Count < 3 || taslar.Count > 13) return false;

        var normalSayilar = new List<int>();
        var normalRenkler = new List<int>();
        int jokerSayisi = 0;

        foreach (var t in taslar)
        {
            if (t == null) return false;
            if (JokerMi(t, okeySayi, okeyRenk))
            {
                jokerSayisi++;
            }
            else
            {
                normalSayilar.Add(EtkinSayi(t, okeySayi));
                normalRenkler.Add(EtkinRenk(t, okeyRenk));
            }
        }

        if (normalSayilar.Count == 0) return false;

        bool ayniSayi = normalSayilar.All(s => s == normalSayilar[0]);
        bool farkliRenkler = normalRenkler.Distinct().Count() == normalRenkler.Count;

        if (ayniSayi && farkliRenkler && taslar.Count <= 4)
        {
            puan = normalSayilar[0] * taslar.Count;
            return true;
        }

        bool ayniRenk = normalRenkler.All(r => r == normalRenkler[0]);
        if (ayniRenk)
        {
            var sirali = normalSayilar.OrderBy(x => x).ToList();
            if (sirali.Distinct().Count() != sirali.Count) return false;

            int eksikAraSayi = 0;
            for (int i = 1; i < sirali.Count; i++)
            {
                int fark = sirali[i] - sirali[i - 1];
                if (fark < 1) return false;
                eksikAraSayi += (fark - 1);
            }

            if (eksikAraSayi <= jokerSayisi)
            {
                int minSayi = Mathf.Max(1, sirali.First() - (jokerSayisi - eksikAraSayi));
                for (int k = 0; k < taslar.Count; k++)
                {
                    int s = minSayi + k;
                    if (s > 13) return false;
                    puan += s;
                }
                return true;
            }
        }

        return false;
    }

    public static bool GrubaIslenebilirMi(MasadakiPerGrup grup, Tile eklenecekTas, int okeySayi, int okeyRenk)
    {
        if (grup == null || eklenecekTas == null) return false;

        bool eklenecekJoker = JokerMi(eklenecekTas, okeySayi, okeyRenk);
        int eklenecekSayi = EtkinSayi(eklenecekTas, okeySayi);
        int eklenecekRenk = EtkinRenk(eklenecekTas, okeyRenk);

        if (grup.tur == PerTuru.Cift)
        {
            if (eklenecekJoker) return true;

            int ayniCiftAdet = 0;
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.EldekiTaslariAl() != null)
            {
                foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
                {
                    if (t == null || !t.enabled || t.atildi) continue;
                    int tSayi = EtkinSayi(t, okeySayi);
                    int tRenk = EtkinRenk(t, okeyRenk);
                    if (tSayi == eklenecekSayi && tRenk == eklenecekRenk)
                        ayniCiftAdet++;
                }
            }

            if (ayniCiftAdet < 2 && eklenecekTas.slotParent != null && eklenecekTas.slotParent.parent != null)
            {
                ayniCiftAdet = 0;
                foreach (Transform slot in eklenecekTas.slotParent.parent)
                {
                    foreach (Transform child in slot)
                    {
                        var tile = child.GetComponent<Tile>();
                        if (tile != null && tile.enabled && !tile.atildi)
                        {
                            int tSayi = EtkinSayi(tile, okeySayi);
                            int tRenk = EtkinRenk(tile, okeyRenk);
                            if (tSayi == eklenecekSayi && tRenk == eklenecekRenk)
                                ayniCiftAdet++;
                        }
                    }
                }
            }

            return ayniCiftAdet >= 2;
        }

        if (grup.tur == PerTuru.Seri)
        {
            int grupTasSayisi = grup.perTaslari != null && grup.perTaslari.Count > 0
                ? grup.perTaslari.Count
                : grup.sayilar.Count;

            if (grupTasSayisi < 3 || grupTasSayisi >= 13) return false;

            if (GruptakiOkeyiBul(grup, eklenecekTas, okeySayi, okeyRenk) != null)
                return true;

            var normalSayilar = new List<int>();
            var normalRenkler = new List<int>();
            int gruptakiJokerSayisi = 0;

            if (grup.perTaslari != null && grup.perTaslari.Count > 0)
            {
                foreach (var t in grup.perTaslari)
                {
                    if (t == null) continue;
                    if (JokerMi(t, okeySayi, okeyRenk))
                    {
                        gruptakiJokerSayisi++;
                    }
                    else
                    {
                        normalSayilar.Add(EtkinSayi(t, okeySayi));
                        normalRenkler.Add(EtkinRenk(t, okeyRenk));
                    }
                }
            }

            if (normalSayilar.Count == 0) return eklenecekJoker;

            // 1. Ayni sayi / farkli renk grubu
            bool grupAyniSayi = normalSayilar.All(s => s == normalSayilar[0]);
            if (grupAyniSayi && grupTasSayisi < 4)
            {
                if (eklenecekJoker) return true;
                if (eklenecekSayi != normalSayilar[0]) return false;
                return !normalRenkler.Contains(eklenecekRenk);
            }

            // 2. Ayni renk ardisik seri grubu
            bool grupAyniRenk = normalRenkler.Count > 0 && normalRenkler.All(r => r == normalRenkler[0]);
            if (grupAyniRenk)
            {
                if (eklenecekJoker) return true;
                if (eklenecekRenk != normalRenkler[0]) return false;

                var siraliSayilar = normalSayilar.OrderBy(s => s).ToList();
                if (siraliSayilar.Contains(eklenecekSayi)) return false;

                var adaySayilar = new List<int>(siraliSayilar) { eklenecekSayi };
                adaySayilar.Sort();

                int eksikAraSayi = 0;
                for (int i = 1; i < adaySayilar.Count; i++)
                {
                    int fark = adaySayilar[i] - adaySayilar[i - 1];
                    if (fark < 1) return false;
                    eksikAraSayi += (fark - 1);
                }

                int toplamUzunluk = grupTasSayisi + 1;
                int minOlasilik = Mathf.Max(1, adaySayilar.First() - gruptakiJokerSayisi);
                int maxOlasilik = Mathf.Min(13, adaySayilar.Last() + gruptakiJokerSayisi);

                return eksikAraSayi <= gruptakiJokerSayisi && (maxOlasilik - minOlasilik + 1) >= toplamUzunluk;
            }
        }

        return false;
    }

    public static Tile GruptakiOkeyiBul(MasadakiPerGrup grup, Tile eldekiTas, int okeySayi, int okeyRenk)
    {
        if (grup == null || grup.perTaslari == null || eldekiTas == null) return null;
        if (JokerMi(eldekiTas, okeySayi, okeyRenk)) return null;

        Tile masadakiOkey = grup.perTaslari.FirstOrDefault(t => t != null && JokerMi(t, okeySayi, okeyRenk));
        if (masadakiOkey == null) return null;

        int eldekiSayi = EtkinSayi(eldekiTas, okeySayi);
        int eldekiRenk = EtkinRenk(eldekiTas, okeyRenk);

        var digerNormalTaslar = grup.perTaslari
            .Where(t => t != null && t != masadakiOkey && !JokerMi(t, okeySayi, okeyRenk))
            .ToList();

        if (grup.tur == PerTuru.Cift)
        {
            return digerNormalTaslar.Any(t => EtkinSayi(t, okeySayi) == eldekiSayi && EtkinRenk(t, okeyRenk) == eldekiRenk)
                ? masadakiOkey
                : null;
        }

        if (grup.tur == PerTuru.Seri && digerNormalTaslar.Count > 0)
        {
            bool ayniSayi = digerNormalTaslar.All(t => EtkinSayi(t, okeySayi) == EtkinSayi(digerNormalTaslar[0], okeySayi));
            if (ayniSayi)
            {
                int grupSayi = EtkinSayi(digerNormalTaslar[0], okeySayi);
                if (eldekiSayi != grupSayi) return null;
                if (digerNormalTaslar.Any(t => EtkinRenk(t, okeyRenk) == eldekiRenk)) return null;

                int kalanEksikRenk = 4 - (digerNormalTaslar.Select(t => EtkinRenk(t, okeyRenk)).Distinct().Count() + 1);
                return kalanEksikRenk <= 0 ? masadakiOkey : null;
            }

            bool ayniRenk = digerNormalTaslar.All(t => EtkinRenk(t, okeyRenk) == EtkinRenk(digerNormalTaslar[0], okeyRenk));
            if (ayniRenk && eldekiRenk == EtkinRenk(digerNormalTaslar[0], okeyRenk))
            {
                var sayilar = digerNormalTaslar.Select(t => EtkinSayi(t, okeySayi)).Append(eldekiSayi).OrderBy(s => s).ToList();
                if (sayilar.Distinct().Count() != sayilar.Count) return null;

                int minS = sayilar.First();
                int maxS = sayilar.Last();
                if (minS >= 1 && maxS <= 13 && (maxS - minS + 1) <= grup.perTaslari.Count)
                    return masadakiOkey;
            }
        }

        return null;
    }
}