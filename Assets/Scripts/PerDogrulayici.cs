using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum PerKontrolSonucu { Gecersiz, Seri, Cift }

public static class PerDogrulayici
{
    public static bool SahteOkeyMi(Tile t) { if (t == null) return false; if (t.sahteOkeyMi || t.sayi == 0) return true; string ad = t.name != null ? t.name.ToLower() : ""; return ad.Contains("sahte"); }
    public static bool GercekOkeyMi(Tile t, int okeySayi, int okeyRenk) { if (t == null) return false; if (SahteOkeyMi(t)) return false; if (t.okeyMi) return true; return okeySayi > 0 && t.sayi == okeySayi && t.renk == okeyRenk; }
    public static bool JokerMi(Tile t, int okeySayi, int okeyRenk) { return GercekOkeyMi(t, okeySayi, okeyRenk); }
    public static int EtkinSayi(Tile t, int okeySayi) { if (t == null) return 0; if (SahteOkeyMi(t)) return okeySayi > 0 ? okeySayi : (t.sayi > 0 ? t.sayi : 1); return t.sayi; }
    public static int EtkinRenk(Tile t, int okeyRenk) { if (t == null) return -1; if (SahteOkeyMi(t)) return okeyRenk >= 0 ? okeyRenk : t.renk; return t.renk; }

    public static PerKontrolSonucu KontrolEt(List<Tile> taslar, int okeySayi, int okeyRenk, out int toplamPuan)
    {
        toplamPuan = 0; if (taslar == null || taslar.Count < 2) return PerKontrolSonucu.Gecersiz;
        if (CiftMi(taslar, okeySayi, okeyRenk, out toplamPuan)) return PerKontrolSonucu.Cift;
        if (SeriMi(taslar, okeySayi, okeyRenk, out toplamPuan)) return PerKontrolSonucu.Seri;
        return PerKontrolSonucu.Gecersiz;
    }

    public static bool CiftMi(List<Tile> taslar, int okeySayi, int okeyRenk, out int puan)
    {
        puan = 0; if (taslar == null || taslar.Count != 2) return false;
        Tile a = taslar[0]; Tile b = taslar[1]; if (a == null || b == null) return false;
        bool aJoker = JokerMi(a, okeySayi, okeyRenk); bool bJoker = JokerMi(b, okeySayi, okeyRenk);
        int aSayi = EtkinSayi(a, okeySayi); int bSayi = EtkinSayi(b, okeySayi);
        int aRenk = EtkinRenk(a, okeyRenk); int bRenk = EtkinRenk(b, okeyRenk);
        int bazSayi = 0;
        if (!aJoker && !bJoker) { if (aSayi != bSayi || aRenk != bRenk) return false; bazSayi = aSayi; }
        else if (aJoker && !bJoker) { bazSayi = bSayi; }
        else if (!aJoker && bJoker) { bazSayi = aSayi; }
        else { bazSayi = okeySayi > 0 ? okeySayi : 1; }
        puan = bazSayi * 2; return true;
    }

    // 101 KURALI: 1 = 14 DEĞİL, 13'ten sonraya okey konmaz, 12-13-1 per değil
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
                int s = EtkinSayi(t, okeySayi);
                int r = EtkinRenk(t, okeyRenk);
                if (s < 1 || s > 13) return false;
                normalSayilar.Add(s);
                normalRenkler.Add(r);
            }
        }

        if (normalSayilar.Count == 0) return false;

        // Aynı sayı, farklı renk (3'lü veya 4'lü grup)
        bool ayniSayi = normalSayilar.All(s => s == normalSayilar[0]);
        bool farkliRenkler = normalRenkler.Distinct().Count() == normalRenkler.Count;
        if (ayniSayi && farkliRenkler && taslar.Count <= 4)
        {
            puan = normalSayilar[0] * taslar.Count;
            return true;
        }

        // Aynı renk, ardışık seri - 101 KURALI
        bool ayniRenk = normalRenkler.All(r => r == normalRenkler[0]);
        if (ayniRenk)
        {
            var sirali = normalSayilar.OrderBy(x => x).ToList();
            if (sirali.Distinct().Count() != sirali.Count) return false;
            // 101: 1 ve 13 aynı per'de olamaz (12-13-1 yasak)
            if (sirali.Contains(1) && sirali.Contains(13)) return false;

            int toplam = taslar.Count;
            int minNormal = sirali.First();
            int maxNormal = sirali.Last();

            // 101: Joker ile 1..13 içinde bitişik bir aralık var mı?
            // Örn: 12-13+okey -> aralık 11-13 olur, okey=11, 14 olmaz
            // 1-2+okey -> aralık 1-3 olur, okey=3
            // 11-12+okey -> aralık 11-13 olur, okey=13
            for (int baslangic = 1; baslangic <= 14 - toplam; baslangic++)
            {
                int bitis = baslangic + toplam - 1;
                if (bitis > 13) break;
                if (minNormal < baslangic || maxNormal > bitis) continue;
                // Bu aralık tüm normal taşları kapsıyor mu?
                bool kapsiyor = true;
                foreach (var s in sirali) { if (s < baslangic || s > bitis) { kapsiyor = false; break; } }
                if (!kapsiyor) continue;
                // Boşluklar joker ile doluyor mu? (zaten aralık uzunluğu = toplam)
                puan = 0;
                for (int k = 0; k < toplam; k++) puan += baslangic + k;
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
            if (grup.perTaslari != null)
            {
                bool gruptaOkeyVar = false;
                foreach (var gt in grup.perTaslari) if (gt != null && JokerMi(gt, okeySayi, okeyRenk)) { gruptaOkeyVar = true; break; }
                if (gruptaOkeyVar)
                {
                    foreach (var gt in grup.perTaslari)
                    {
                        if (gt == null || JokerMi(gt, okeySayi, okeyRenk)) continue;
                        if (EtkinSayi(gt, okeySayi) == eklenecekSayi && EtkinRenk(gt, okeyRenk) == eklenecekRenk) return true;
                    }
                }
            }
            int ayniCiftAdet = 0;
            if (MasaYoneticisi.Instance != null)
            {
                foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
                {
                    if (t == null || !t.enabled || t.atildi) continue;
                    if (EtkinSayi(t, okeySayi) == eklenecekSayi && EtkinRenk(t, okeyRenk) == eklenecekRenk) ayniCiftAdet++;
                }
            }
            return ayniCiftAdet >= 2;
        }

        if (grup.tur == PerTuru.Seri)
        {
            int grupTasSayisi = grup.perTaslari != null ? grup.perTaslari.Count : grup.sayilar.Count;
            if (grupTasSayisi < 3 || grupTasSayisi >= 13) return false;
            if (GruptakiOkeyiBul(grup, eklenecekTas, okeySayi, okeyRenk) != null) return true;
            var normalSayilar = new List<int>(); var normalRenkler = new List<int>(); int gruptakiJokerSayisi = 0;
            if (grup.perTaslari != null) { foreach (var t in grup.perTaslari) { if (t == null) continue; if (JokerMi(t, okeySayi, okeyRenk)) gruptakiJokerSayisi++; else { normalSayilar.Add(EtkinSayi(t, okeySayi)); normalRenkler.Add(EtkinRenk(t, okeyRenk)); } } }
            if (normalSayilar.Count == 0) return eklenecekJoker;
            bool grupAyniSayi = normalSayilar.All(s => s == normalSayilar[0]);
            if (grupAyniSayi && grupTasSayisi < 4) { if (eklenecekJoker) return true; if (eklenecekSayi != normalSayilar[0]) return false; return !normalRenkler.Contains(eklenecekRenk); }
            bool grupAyniRenk = normalRenkler.All(r => r == normalRenkler[0]);
            if (grupAyniRenk)
            {
                // 101: Joker 14 olamaz, 1-13 aralığını aşamaz
                if (eklenecekJoker)
                {
                    // Grup + joker ile 1..13 içinde aralık var mı?
                    var testSayilar = new List<int>(normalSayilar);
                    int toplam = grupTasSayisi + 1;
                    int minN = testSayilar.Min(); int maxN = testSayilar.Max();
                    if (testSayilar.Contains(1) && testSayilar.Contains(13)) return false;
                    for (int bas = 1; bas <= 14 - toplam; bas++)
                    {
                        int bit = bas + toplam - 1;
                        if (bit > 13) break;
                        if (minN >= bas && maxN <= bit) return true;
                    }
                    return false;
                }
                if (eklenecekRenk != normalRenkler[0]) return false;
                var siraliSayilar = normalSayilar.OrderBy(s => s).ToList(); if (siraliSayilar.Contains(eklenecekSayi)) return false;
                var adaySayilar = new List<int>(siraliSayilar) { eklenecekSayi }; adaySayilar.Sort();
                // 101: 1 ve 13 aynı per'de olamaz
                if (adaySayilar.Contains(1) && adaySayilar.Contains(13)) return false;
                int eksikAraSayi = 0; for (int i = 1; i < adaySayilar.Count; i++) { int fark = adaySayilar[i] - adaySayilar[i - 1]; if (fark < 1) return false; eksikAraSayi += (fark - 1); }
                return eksikAraSayi <= gruptakiJokerSayisi;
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
        int eldekiSayi = EtkinSayi(eldekiTas, okeySayi); int eldekiRenk = EtkinRenk(eldekiTas, okeyRenk);
        var digerNormalTaslar = grup.perTaslari.Where(t => t != null && t != masadakiOkey && !JokerMi(t, okeySayi, okeyRenk)).ToList();
        if (grup.tur == PerTuru.Cift) { return digerNormalTaslar.Any(t => EtkinSayi(t, okeySayi) == eldekiSayi && EtkinRenk(t, okeyRenk) == eldekiRenk) ? masadakiOkey : null; }
        if (grup.tur == PerTuru.Seri && digerNormalTaslar.Count > 0)
        {
            bool ayniSayi = digerNormalTaslar.All(t => EtkinSayi(t, okeySayi) == EtkinSayi(digerNormalTaslar[0], okeySayi));
            if (ayniSayi) { int grupSayi = EtkinSayi(digerNormalTaslar[0], okeySayi); if (eldekiSayi != grupSayi) return null; if (digerNormalTaslar.Any(t => EtkinRenk(t, okeyRenk) == eldekiRenk)) return null; return masadakiOkey; }
            bool ayniRenk = digerNormalTaslar.All(t => EtkinRenk(t, okeyRenk) == EtkinRenk(digerNormalTaslar[0], okeyRenk));
            if (ayniRenk && eldekiRenk == EtkinRenk(digerNormalTaslar[0], okeyRenk))
            {
                var sayilar = digerNormalTaslar.Select(t => EtkinSayi(t, okeySayi)).Append(eldekiSayi).OrderBy(s => s).ToList();
                if (sayilar.Distinct().Count() != sayilar.Count) return null; if (sayilar.Contains(1) && sayilar.Contains(13)) return null;
                int minS = sayilar.First(); int maxS = sayilar.Last(); if (minS >= 1 && maxS <= 13 && (maxS - minS + 1) <= grup.perTaslari.Count) return masadakiOkey;
            }
        }
        return null;
    }

    // 101: Okeyin per'de kaç olması gerektiğini bulur - 13'ten sonraya konmaz
    public static int JokerinPerdekiSayisi(List<Tile> per, int okeySayi, int okeyRenk)
    {
        var normal = new List<int>();
        foreach (var t in per)
        {
            if (t == null) continue;
            if (JokerMi(t, okeySayi, okeyRenk)) continue;
            normal.Add(EtkinSayi(t, okeySayi));
        }
        if (normal.Count == 0) return okeySayi;
        normal.Sort();
        if (normal.All(s => s == normal[0])) return normal[0];
        // Boşluk var mı? 5-7 => 6
        for (int i = 1; i < normal.Count; i++)
            if (normal[i] - normal[i - 1] > 1) return normal[i - 1] + 1;
        // 101: 13'ten sonraya okey konmaz, 12-13 => okey 11 olur
        if (normal[normal.Count - 1] == 13)
        {
            if (normal[0] > 1) return normal[0] - 1;
            return normal[0];
        }
        // 1-2 => 3, 11-12 => 13
        return normal[normal.Count - 1] + 1;
    }
}