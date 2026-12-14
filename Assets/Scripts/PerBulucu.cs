using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerBulucu : MonoBehaviour
{
    MasaYoneticisi MasaBul()
    {
        return MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindObjectOfType<MasaYoneticisi>();
    }

    bool TasSahteOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (t.sahteOkeyMi) return true;
        string ad = t.name.ToLower();
        return ad.Contains("sahte") || t.sayi == 0;
    }

    bool TasOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (TasSahteOkeyMi(t)) return false;

        if (t.okeyMi) return true;
        if (t.name.ToLower().Contains("okey")) return true;

        var m = MasaBul();
        if (m != null && t.sayi == m.okeySayi && t.renk == m.okeyRenk)
            return true;

        return false;
    }

    int GercekSayi(Tile t)
    {
        if (t == null) return 0;
        var m = MasaBul();
        if (TasSahteOkeyMi(t) && m != null)
            return m.okeySayi;
        return t.sayi;
    }

    int GercekRenk(Tile t)
    {
        if (t == null) return -1;
        var m = MasaBul();
        if (TasSahteOkeyMi(t) && m != null)
            return m.okeyRenk;
        return t.renk;
    }

    public List<List<Tile>> PerleriBul(List<Tile> taslar)
    {
        List<List<Tile>> secilenPerler = new List<List<Tile>>();
        if (taslar == null || taslar.Count == 0) return secilenPerler;

        HashSet<Tile> kullanilan = new HashSet<Tile>();

        var gecerliTaslar = taslar.Where(t => t != null && !t.atildi).ToList();
        var okeyler = gecerliTaslar.Where(t => TasOkeyMi(t)).ToList();
        var normalTaslar = gecerliTaslar
            .Where(t => !TasOkeyMi(t) && GercekSayi(t) >= 1 && GercekSayi(t) <= 13)
            .ToList();

        // ADIM 1: OKEYSİZ KESİN PERLER
        while (true)
        {
            var adaylar = OkeysizAdaylariUret(normalTaslar, kullanilan);
            if (adaylar.Count == 0) break;

            List<Tile> enIyiAday = null;
            int enIyiSkor = int.MinValue;

            foreach (var aday in adaylar)
            {
                var geciciKullanilan = new HashSet<Tile>(kullanilan);
                foreach (var t in aday) geciciKullanilan.Add(t);

                int kalanPerTasi = OkeysizAdaylariUret(normalTaslar, geciciKullanilan).Sum(p => p.Count);
                int skor = (aday.Count * 100) + (kalanPerTasi * 100) + aday.Sum(t => GercekSayi(t));

                if (skor > enIyiSkor)
                {
                    enIyiSkor = skor;
                    enIyiAday = aday;
                }
            }

            if (enIyiAday == null) break;

            secilenPerler.Add(enIyiAday);
            foreach (var t in enIyiAday) kullanilan.Add(t);
        }

        // ADIM 2: GERÇEK OKEYLİ PERLER (Okey boşta kalmasın)
        while (okeyler.Any(o => !kullanilan.Contains(o)))
        {
            var bosOkey = okeyler.First(o => !kullanilan.Contains(o));
            var kalanNormaller = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

            List<Tile> enIyiOkeyliPer = null;
            List<Tile> eklenecekMevcutPer = null;
            int enIyiSkor = -1;

            // A) 2'li farklı renk grubu (9-9 + Okey)
            foreach (var g in kalanNormaller.GroupBy(t => GercekSayi(t)))
            {
                var farkliRenk = g.GroupBy(t => GercekRenk(t)).Select(x => x.First()).ToList();
                if (farkliRenk.Count == 2)
                {
                    int skor = (g.Key * 3) + 5;
                    if (skor > enIyiSkor)
                    {
                        enIyiSkor = skor;
                        eklenecekMevcutPer = null;
                        enIyiOkeyliPer = new List<Tile> { farkliRenk[0], farkliRenk[1], bosOkey };
                    }
                }
            }

            // B) 2'li ardışık veya 1 boşluklu seri (8-9 + Okey veya 7-9 + Okey)
            for (int renk = 0; renk < 4; renk++)
            {
                var ayniRenk = kalanNormaller
                    .Where(t => GercekRenk(t) == renk)
                    .GroupBy(t => GercekSayi(t))
                    .Select(g => g.First())
                    .OrderBy(t => GercekSayi(t))
                    .ToList();

                for (int i = 0; i < ayniRenk.Count - 1; i++)
                {
                    int s1 = GercekSayi(ayniRenk[i]);
                    int s2 = GercekSayi(ayniRenk[i + 1]);

                    if (s2 - s1 == 1)
                    {
                        int okeySayiDegeri = s2 < 13 ? s2 + 1 : s1 - 1;
                        int skor = s1 + s2 + okeySayiDegeri;
                        if (skor > enIyiSkor)
                        {
                            enIyiSkor = skor;
                            eklenecekMevcutPer = null;
                            enIyiOkeyliPer = s2 < 13
                                ? new List<Tile> { ayniRenk[i], ayniRenk[i + 1], bosOkey }
                                : new List<Tile> { bosOkey, ayniRenk[i], ayniRenk[i + 1] };
                        }
                    }
                    else if (s2 - s1 == 2)
                    {
                        int okeySayiDegeri = s1 + 1;
                        int skor = s1 + okeySayiDegeri + s2;
                        if (skor > enIyiSkor)
                        {
                            enIyiSkor = skor;
                            eklenecekMevcutPer = null;
                            enIyiOkeyliPer = new List<Tile> { ayniRenk[i], bosOkey, ayniRenk[i + 1] };
                        }
                    }
                }
            }

            // C) Mevcut 3'lü seriyi veya 3'lü aynı sayı grubunu 4'e uzat (Okey kesin per içine girsin)
            if (enIyiOkeyliPer == null)
            {
                foreach (var p in secilenPerler)
                {
                    var normaller = p.Where(x => !TasOkeyMi(x)).ToList();
                    if (normaller.Count >= 3 && normaller.Select(x => GercekRenk(x)).Distinct().Count() == 1)
                    {
                        int maxSayi = normaller.Max(x => GercekSayi(x));
                        if (maxSayi < 13 && (maxSayi + 1) > enIyiSkor)
                        {
                            enIyiSkor = maxSayi + 1;
                            eklenecekMevcutPer = p;
                        }
                    }
                    else if (normaller.Count == 3 && normaller.Select(x => GercekSayi(x)).Distinct().Count() == 1)
                    {
                        int sayi = GercekSayi(normaller[0]);
                        if (sayi > enIyiSkor)
                        {
                            enIyiSkor = sayi;
                            eklenecekMevcutPer = p;
                        }
                    }
                }
            }

            if (enIyiOkeyliPer != null)
            {
                foreach (var t in enIyiOkeyliPer) kullanilan.Add(t);
                secilenPerler.Add(enIyiOkeyliPer);
            }
            else if (eklenecekMevcutPer != null)
            {
                kullanilan.Add(bosOkey);
                eklenecekMevcutPer.Add(bosOkey);
            }
            else
            {
                break;
            }
        }

        // ADIM 3: Dışarıda tek kalan taşlar kurulmuş perlerin ucuna/rengine uyuyorsa ekle
        bool eklendi = true;
        while (eklendi)
        {
            eklendi = false;
            var bostaKalanlar = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

            foreach (var tas in bostaKalanlar)
            {
                int tSayi = GercekSayi(tas);
                int tRenk = GercekRenk(tas);

                foreach (var per in secilenPerler)
                {
                    var normaller = per.Where(x => !TasOkeyMi(x)).ToList();
                    if (normaller.Count == 0) continue;

                    if (normaller.Select(x => GercekSayi(x)).Distinct().Count() == 1 && per.Count < 4)
                    {
                        if (tSayi == GercekSayi(normaller[0]) && !normaller.Any(x => GercekRenk(x) == tRenk))
                        {
                            per.Add(tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                    }
                    else if (normaller.Select(x => GercekRenk(x)).Distinct().Count() == 1 && tRenk == GercekRenk(normaller[0]))
                    {
                        int minSayi = normaller.Min(x => GercekSayi(x));
                        int maxSayi = normaller.Max(x => GercekSayi(x));
                        int okeySayisi = per.Count - normaller.Count;

                        if (tSayi == maxSayi + 1)
                        {
                            per.Add(tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                        if (tSayi == minSayi - 1)
                        {
                            per.Insert(0, tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                        if (okeySayisi == 1 && tSayi == maxSayi + 2 && TasOkeyMi(per.Last()))
                        {
                            per.Add(tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                    }
                }
                if (eklendi) break;
            }
        }

        return secilenPerler
            .OrderByDescending(p => p.Count)
            .ThenByDescending(p => p.Sum(t => GercekSayi(t)))
            .ToList();
    }

    List<List<Tile>> OkeysizAdaylariUret(List<Tile> normalTaslar, HashSet<Tile> kullanilan)
    {
        var adaylar = new List<List<Tile>>();
        var musait = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

        foreach (var g in musait.GroupBy(t => GercekSayi(t)))
        {
            var farkliRenk = g.GroupBy(t => GercekRenk(t)).Select(x => x.First()).ToList();
            if (farkliRenk.Count >= 3)
                adaylar.Add(farkliRenk);
        }

        for (int renk = 0; renk < 4; renk++)
        {
            var ayniRenk = musait
                .Where(t => GercekRenk(t) == renk)
                .GroupBy(t => GercekSayi(t))
                .Select(g => g.First())
                .OrderBy(t => GercekSayi(t))
                .ToList();

            if (ayniRenk.Count < 3) continue;

            List<Tile> run = new List<Tile> { ayniRenk[0] };
            for (int i = 1; i < ayniRenk.Count; i++)
            {
                if (GercekSayi(ayniRenk[i]) == GercekSayi(run.Last()) + 1)
                {
                    run.Add(ayniRenk[i]);
                }
                else
                {
                    if (run.Count >= 3) adaylar.Add(new List<Tile>(run));
                    run = new List<Tile> { ayniRenk[i] };
                }
            }
            if (run.Count >= 3) adaylar.Add(new List<Tile>(run));
        }

        return adaylar;
    }
}