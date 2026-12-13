using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerBulucu : MonoBehaviour
{
    bool TasOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (t.okeyMi) return true;
        if (t.name.ToLower().Contains("okey")) return true;

        if (!t.sahteOkeyMi && MasaYoneticisi.Instance != null)
        {
            if (t.sayi == MasaYoneticisi.Instance.okeySayi && t.renk == MasaYoneticisi.Instance.okeyRenk)
                return true;
        }
        return false;
    }

    public List<List<Tile>> PerleriBul(List<Tile> taslar)
    {
        List<List<Tile>> secilenPerler = new List<List<Tile>>();
        if (taslar == null || taslar.Count == 0) return secilenPerler;

        HashSet<Tile> kullanilan = new HashSet<Tile>();

        var gecerliTaslar = taslar.Where(t => t != null && !t.atildi).ToList();
        var okeyler = gecerliTaslar.Where(t => TasOkeyMi(t)).ToList();
        var normalTaslar = gecerliTaslar.Where(t => !TasOkeyMi(t) && t.sayi >= 1 && t.sayi <= 13).ToList();

        // ADIM 1: OKEYSİZ KESİN PERLER (En çok taş kurtaran kombinasyon)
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
                int skor = (aday.Count * 100) + (kalanPerTasi * 100) + aday.Sum(t => t.sayi);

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

        // ADIM 2: OKEYLİ PERLER
        while (okeyler.Any(o => !kullanilan.Contains(o)))
        {
            var bosOkey = okeyler.First(o => !kullanilan.Contains(o));
            var kalanNormaller = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

            List<Tile> enIyiOkeyliPer = null;
            List<Tile> eklenecekMevcutPer = null;
            int enIyiSkor = -1;

            // A) 2'li farklı renk grubu (9-9 + Okey)
            foreach (var g in kalanNormaller.GroupBy(t => t.sayi))
            {
                var farkliRenk = g.GroupBy(t => t.renk).Select(x => x.First()).ToList();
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
                var ayniRenk = kalanNormaller.Where(t => t.renk == renk).OrderBy(t => t.sayi).ToList();
                for (int i = 0; i < ayniRenk.Count - 1; i++)
                {
                    int s1 = ayniRenk[i].sayi;
                    int s2 = ayniRenk[i + 1].sayi;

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

            // C) Mevcut 3'lü seriyi 4'e uzat
            if (enIyiOkeyliPer == null)
            {
                foreach (var p in secilenPerler)
                {
                    var normaller = p.Where(x => !TasOkeyMi(x)).ToList();
                    if (normaller.Count >= 3 && normaller.Select(x => x.renk).Distinct().Count() == 1)
                    {
                        int maxSayi = normaller.Max(x => x.sayi);
                        if (maxSayi < 13 && (maxSayi + 1) > enIyiSkor)
                        {
                            enIyiSkor = maxSayi + 1;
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

        // ADIM 3 (BUG FIX): Dışarıda tek kalan taşlar (Mavi 5 gibi) kurulmuş perlerin ucuna/rengine uyuyorsa ekle!
        bool eklendi = true;
        while (eklendi)
        {
            eklendi = false;
            var bostaKalanlar = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

            foreach (var tas in bostaKalanlar)
            {
                foreach (var per in secilenPerler)
                {
                    var normaller = per.Where(x => !TasOkeyMi(x)).ToList();
                    if (normaller.Count == 0) continue;

                    // 1) Aynı sayı farklı renk grubuna 4. renk olarak uyuyor mu?
                    if (normaller.Select(x => x.sayi).Distinct().Count() == 1 && per.Count < 4)
                    {
                        if (tas.sayi == normaller[0].sayi && !normaller.Any(x => x.renk == tas.renk))
                        {
                            per.Add(tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                    }
                    // 2) Aynı renk serinin başına veya sonuna (veya okeyin yanına) devam taşı olarak uyuyor mu?
                    else if (normaller.Select(x => x.renk).Distinct().Count() == 1 && tas.renk == normaller[0].renk)
                    {
                        int minSayi = normaller.Min(x => x.sayi);
                        int maxSayi = normaller.Max(x => x.sayi);
                        int okeySayisi = per.Count - normaller.Count;

                        // Normal serinin bir üstü veya bir altı (örneğin Mavi 2-3-4 yanına Mavi 5)
                        if (tas.sayi == maxSayi + 1)
                        {
                            per.Add(tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                        if (tas.sayi == minSayi - 1)
                        {
                            per.Insert(0, tas);
                            kullanilan.Add(tas);
                            eklendi = true;
                            break;
                        }
                        // Okey 4 yerine geçmişse (Mavi 2-3-Okey) ve elimizde Mavi 5 varsa: 2-3-Okey-5 yap!
                        if (okeySayisi == 1 && tas.sayi == maxSayi + 2 && TasOkeyMi(per.Last()))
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

        return secilenPerler.OrderByDescending(p => p.Count).ThenByDescending(p => p.Sum(t => t.sayi)).ToList();
    }

    List<List<Tile>> OkeysizAdaylariUret(List<Tile> normalTaslar, HashSet<Tile> kullanilan)
    {
        var adaylar = new List<List<Tile>>();
        var musait = normalTaslar.Where(t => !kullanilan.Contains(t)).ToList();

        foreach (var g in musait.GroupBy(t => t.sayi))
        {
            var farkliRenk = g.GroupBy(t => t.renk).Select(x => x.First()).ToList();
            if (farkliRenk.Count >= 3)
                adaylar.Add(farkliRenk);
        }

        for (int renk = 0; renk < 4; renk++)
        {
            var ayniRenk = musait
                .Where(t => t.renk == renk)
                .GroupBy(t => t.sayi)
                .Select(g => g.First())
                .OrderBy(t => t.sayi)
                .ToList();

            if (ayniRenk.Count < 3) continue;

            List<Tile> run = new List<Tile> { ayniRenk[0] };
            for (int i = 1; i < ayniRenk.Count; i++)
            {
                if (ayniRenk[i].sayi == run.Last().sayi + 1)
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