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
    public static bool JokerMi(Tile t, int okeySayi, int okeyRenk)
    {
        if (t == null) return false;
        if (t.sahteOkeyMi || t.sayi == 0 || t.okeyMi) return true;
        return t.sayi == okeySayi && t.renk == okeyRenk;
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

        int bazSayi = 0;

        if (!aJoker && !bJoker)
        {
            if (a.sayi != b.sayi || a.renk != b.renk) return false;
            bazSayi = a.sayi;
        }
        else if (aJoker && !bJoker)
        {
            bazSayi = b.sayi;
        }
        else if (!aJoker && bJoker)
        {
            bazSayi = a.sayi;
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

        var normalTaslar = new List<Tile>();
        int jokerSayisi = 0;

        foreach (var t in taslar)
        {
            if (t == null) return false;
            if (JokerMi(t, okeySayi, okeyRenk))
                jokerSayisi++;
            else
                normalTaslar.Add(t);
        }

        if (normalTaslar.Count == 0) return false;

        bool ayniSayi = normalTaslar.All(t => t.sayi == normalTaslar[0].sayi);
        var renkler = normalTaslar.Select(t => t.renk).ToList();
        bool farkliRenkler = renkler.Distinct().Count() == renkler.Count;

        if (ayniSayi && farkliRenkler && taslar.Count <= 4)
        {
            puan = normalTaslar[0].sayi * taslar.Count;
            return true;
        }

        bool ayniRenk = normalTaslar.All(t => t.renk == normalTaslar[0].renk);
        if (ayniRenk)
        {
            var sayilar = normalTaslar.Select(t => t.sayi).OrderBy(x => x).ToList();
            if (sayilar.Distinct().Count() != sayilar.Count) return false;

            int eksikAraSayi = 0;
            for (int i = 1; i < sayilar.Count; i++)
            {
                int fark = sayilar[i] - sayilar[i - 1];
                if (fark < 1) return false;
                eksikAraSayi += (fark - 1);
            }

            if (eksikAraSayi <= jokerSayisi)
            {
                int minSayi = Mathf.Max(1, sayilar.First() - (jokerSayisi - eksikAraSayi));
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

    // Masada acik Cift grubu varsa elde herhangi bir cift grubu (ayni sayi + ayni renk 2 tas veya joker) islenebilir
    public static bool GrubaIslenebilirMi(MasadakiPerGrup grup, Tile eklenecekTas, int okeySayi, int okeyRenk)
    {
        if (grup == null || eklenecekTas == null) return false;

        bool eklenecekJoker = JokerMi(eklenecekTas, okeySayi, okeyRenk);

        if (grup.tur == PerTuru.Cift)
        {
            if (eklenecekJoker) return true;

            int ayniCiftAdet = 0;
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.EldekiTaslariAl() != null)
            {
                foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
                {
                    if (t == null || !t.enabled || t.atildi) continue;
                    if (t.sayi == eklenecekTas.sayi && t.renk == eklenecekTas.renk)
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
                        if (tile != null && tile.enabled && !tile.atildi &&
                            tile.sayi == eklenecekTas.sayi && tile.renk == eklenecekTas.renk)
                            ayniCiftAdet++;
                    }
                }
            }

            return ayniCiftAdet >= 2;
        }

        if (grup.tur == PerTuru.Seri)
        {
            if (grup.sayilar.Count < 3 || grup.sayilar.Count >= 13) return false;

            bool grupAyniSayi = grup.sayilar.All(s => s == grup.sayilar[0]);

            if (grupAyniSayi && grup.sayilar.Count < 4)
            {
                if (eklenecekJoker) return true;
                if (eklenecekTas.sayi != grup.sayilar[0]) return false;
                return !grup.renkler.Contains(eklenecekTas.renk);
            }

            bool grupAyniRenk = grup.renkler.All(r => r == grup.renkler[0]);
            if (grupAyniRenk)
            {
                if (eklenecekJoker) return true;
                if (eklenecekTas.renk != grup.renkler[0]) return false;

                var siraliSayilar = grup.sayilar.OrderBy(s => s).ToList();
                if (siraliSayilar.Contains(eklenecekTas.sayi)) return false;

                int minSayi = siraliSayilar.First();
                int maxSayi = siraliSayilar.Last();

                return eklenecekTas.sayi == minSayi - 1 || eklenecekTas.sayi == maxSayi + 1;
            }
        }

        return false;
    }

    public static Tile GruptakiOkeyiBul(MasadakiPerGrup grup, Tile eldekiTas, int okeySayi, int okeyRenk)
    {
        if (grup == null || grup.perTaslari == null || eldekiTas == null) return null;
        if (JokerMi(eldekiTas, okeySayi, okeyRenk)) return null;

        Tile masadakiOkey = grup.perTaslari.FirstOrDefault(t => t != null && (t.okeyMi || (t.sayi == okeySayi && t.renk == okeyRenk)));
        if (masadakiOkey == null) return null;

        if (grup.tur == PerTuru.Cift)
        {
            return (eldekiTas.sayi == okeySayi && eldekiTas.renk == okeyRenk) ? masadakiOkey : null;
        }

        if (grup.tur == PerTuru.Seri)
        {
            bool grupAyniSayi = grup.sayilar.All(s => s == grup.sayilar[0]);
            if (grupAyniSayi)
            {
                return (eldekiTas.sayi == okeySayi && !grup.renkler.Contains(eldekiTas.renk)) ? masadakiOkey : null;
            }

            bool grupAyniRenk = grup.renkler.All(r => r == grup.renkler[0]);
            if (grupAyniRenk && eldekiTas.renk == grup.renkler[0])
            {
                var sirali = grup.sayilar.OrderBy(s => s).ToList();
                if (sirali.Count >= 2)
                {
                    int minS = sirali.First();
                    int maxS = sirali.Last();
                    if (eldekiTas.sayi >= minS - 1 && eldekiTas.sayi <= maxS + 1 && !sirali.Contains(eldekiTas.sayi))
                        return masadakiOkey;
                }
            }
        }

        return null;
    }
}