using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerBulucu : MonoBehaviour
{
    MasaYoneticisi MasaBul() { return MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindObjectOfType<MasaYoneticisi>(); }
    bool TasSahteOkeyMi(Tile t) { if (t == null) return false; if (t.sahteOkeyMi) return true; return t.name.ToLower().Contains("sahte") || t.sayi == 0; }
    bool TasOkeyMi(Tile t) { if (t == null) return false; if (TasSahteOkeyMi(t)) return false; if (t.okeyMi) return true; if (t.name.ToLower().Contains("okey")) return true; var m = MasaBul(); if (m != null && t.sayi == m.okeySayi && t.renk == m.okeyRenk) return true; return false; }
    int GercekSayi(Tile t) { if (t == null) return 0; var m = MasaBul(); if (TasSahteOkeyMi(t) && m != null) return m.okeySayi; return t.sayi; }
    int GercekRenk(Tile t) { if (t == null) return -1; var m = MasaBul(); if (TasSahteOkeyMi(t) && m != null) return m.okeyRenk; return t.renk; }

    // 101 Kuralı: Seri içindeki taşları küçükten büyüğe dizer, Okey'i doğru yere (13'ten sonraya ASLA koymadan) yerleştirir
    List<Tile> SeriPeriniDuzenle(List<Tile> per)
    {
        if (per == null || per.Count < 3) return per;

        var okeyler = per.Where(t => t != null && TasOkeyMi(t)).ToList();
        var normaller = per.Where(t => t != null && !TasOkeyMi(t)).ToList();
        if (normaller.Count == 0) return per;

        // Aynı sayı farklı renk (Erkek per) ise sıralamaya gerek yok
        bool ayniSayi = normaller.All(t => GercekSayi(t) == GercekSayi(normaller[0]));
        if (ayniSayi) return per;

        normaller.Sort((a, b) => GercekSayi(a).CompareTo(GercekSayi(b)));

        var duzenli = new List<Tile>();
        int okeyIdx = 0;

        // Önce normal taşlar arasındaki boşluklara Okey yerleştir
        duzenli.Add(normaller[0]);
        for (int i = 1; i < normaller.Count; i++)
        {
            int fark = GercekSayi(normaller[i]) - GercekSayi(normaller[i - 1]);
            while (fark > 1 && okeyIdx < okeyler.Count)
            {
                duzenli.Add(okeyler[okeyIdx++]);
                fark--;
            }
            duzenli.Add(normaller[i]);
        }

        // Kalan Okey varsa: en büyük taş 13 ise Okey'i EN BAŞA (12-13 -> Okey-12-13) koy!
        while (okeyIdx < okeyler.Count)
        {
            int enBuyuk = GercekSayi(normaller[normaller.Count - 1]);
            if (enBuyuk >= 13)
                duzenli.Insert(0, okeyler[okeyIdx++]);
            else
                duzenli.Add(okeyler[okeyIdx++]);
        }

        return duzenli;
    }

    public List<List<Tile>> PerleriBul(List<Tile> taslar)
    {
        List<List<Tile>> secilenPerler = new List<List<Tile>>();
        if (taslar == null || taslar.Count == 0) return secilenPerler;

        var gecerli = taslar.Where(t => t != null && !t.atildi).ToList();
        var okeyler = new List<Tile>();
        var normaller = new List<Tile>();
        foreach (var t in gecerli) { if (TasOkeyMi(t)) okeyler.Add(t); else if (GercekSayi(t) >= 1) normaller.Add(t); }

        HashSet<Tile> kullanilan = new HashSet<Tile>();

        // 1. Okeysiz en uzun perleri bul
        while (true)
        {
            List<List<Tile>> adaylar = OkeysizAdaylariUret(normaller, kullanilan);
            if (adaylar.Count == 0) break;

            List<Tile> enIyi = null;
            int enIyiPuan = -1;
            foreach (var aday in adaylar)
            {
                int puan = 0;
                foreach (var tt in aday) puan += GercekSayi(tt);
                puan += aday.Count * 10;
                if (puan > enIyiPuan) { enIyiPuan = puan; enIyi = aday; }
            }
            if (enIyi == null) break;
            secilenPerler.Add(enIyi);
            foreach (var t in enIyi) kullanilan.Add(t);
        }

        // 2. Okeyleri kullan (101 kuralına göre Okey 13'ten sonraya konmaz, 12-13 ise başa gelir)
        foreach (var okey in okeyler)
        {
            if (kullanilan.Contains(okey)) continue;
            List<List<Tile>> okeyliAdaylar = OkeyliAdaylariUret(normaller, kullanilan, okey);
            if (okeyliAdaylar.Count > 0)
            {
                var enIyiOkeyli = okeyliAdaylar.OrderByDescending(p => { int s = 0; foreach (var x in p) s += GercekSayi(x); return s; }).First();
                secilenPerler.Add(enIyiOkeyli);
                foreach (var t in enIyiOkeyli) kullanilan.Add(t);
            }
        }

        // 3. Kalan taşları mevcut perlere ekle
        bool eklendi = true;
        while (eklendi)
        {
            eklendi = false;
            List<Tile> bosta = new List<Tile>();
            foreach (var t in normaller) if (!kullanilan.Contains(t)) bosta.Add(t);
            foreach (var tas in bosta)
            {
                int tSayi = GercekSayi(tas);
                int tRenk = GercekRenk(tas);
                foreach (var per in secilenPerler)
                {
                    List<Tile> normPer = new List<Tile>();
                    foreach (var x in per) if (!TasOkeyMi(x)) normPer.Add(x);
                    if (normPer.Count == 0) continue;

                    bool hepsiAyniSayi = true;
                    int ilkSayi = GercekSayi(normPer[0]);
                    foreach (var x in normPer) if (GercekSayi(x) != ilkSayi) hepsiAyniSayi = false;

                    bool hepsiAyniRenk = true;
                    int ilkRenk = GercekRenk(normPer[0]);
                    foreach (var x in normPer) if (GercekRenk(x) != ilkRenk) hepsiAyniRenk = false;

                    if (hepsiAyniSayi && per.Count < 4)
                    {
                        bool renkVar = false;
                        foreach (var x in normPer) if (GercekRenk(x) == tRenk) renkVar = true;
                        if (tSayi == ilkSayi && !renkVar) { per.Add(tas); kullanilan.Add(tas); eklendi = true; break; }
                    }
                    else if (hepsiAyniRenk && tRenk == ilkRenk && per.Count < 13)
                    {
                        int min = 100, max = 0;
                        foreach (var x in normPer) { int s = GercekSayi(x); if (s < min) min = s; if (s > max) max = s; }
                        // 101: 1 ve 13 aynı seride olamaz
                        if ((tSayi == 1 && max == 13) || (tSayi == 13 && min == 1)) continue;
                        if (tSayi == max + 1 || tSayi == min - 1) { per.Add(tas); kullanilan.Add(tas); eklendi = true; break; }
                    }
                }
                if (eklendi) break;
            }
        }

        // Tüm seri perlerini 101 sırasına göre düzenle (Okey 13'ten sonraysa başa al)
        for (int i = 0; i < secilenPerler.Count; i++)
            secilenPerler[i] = SeriPeriniDuzenle(secilenPerler[i]);

        secilenPerler.Sort((a, b) => {
            int sa = 0, sb = 0;
            foreach (var t in a) sa += GercekSayi(t);
            foreach (var t in b) sb += GercekSayi(t);
            if (sb != sa) return sb.CompareTo(sa);
            return b.Count.CompareTo(a.Count);
        });

        return secilenPerler;
    }

    List<List<Tile>> OkeysizAdaylariUret(List<Tile> normaller, HashSet<Tile> kullanilan)
    {
        List<List<Tile>> adaylar = new List<List<Tile>>();
        List<Tile> musait = new List<Tile>();
        foreach (var t in normaller) if (!kullanilan.Contains(t)) musait.Add(t);
        if (musait.Count < 3) return adaylar;

        // Erkek perler
        for (int sayi = 1; sayi <= 13; sayi++)
        {
            List<Tile> ayniSayi = new List<Tile>();
            foreach (var t in musait) if (GercekSayi(t) == sayi) ayniSayi.Add(t);
            List<Tile> farkliRenk = new List<Tile>();
            List<int> gorulenRenk = new List<int>();
            foreach (var t in ayniSayi) { int r = GercekRenk(t); if (!gorulenRenk.Contains(r)) { gorulenRenk.Add(r); farkliRenk.Add(t); } }
            if (farkliRenk.Count >= 3) adaylar.Add(farkliRenk);
        }

        // Kız perler - uzun seriler (1..13)
        for (int renk = 0; renk < 4; renk++)
        {
            List<Tile> ayniRenk = new List<Tile>();
            foreach (var t in musait) if (GercekRenk(t) == renk) ayniRenk.Add(t);
            ayniRenk.Sort((a, b) => GercekSayi(a).CompareTo(GercekSayi(b)));

            List<Tile> tekil = new List<Tile>();
            List<int> gorulenSayi = new List<int>();
            foreach (var t in ayniRenk) { int s = GercekSayi(t); if (!gorulenSayi.Contains(s)) { gorulenSayi.Add(s); tekil.Add(t); } }

            if (tekil.Count < 3) continue;
            for (int i = 0; i < tekil.Count; i++)
            {
                List<Tile> run = new List<Tile>();
                run.Add(tekil[i]);
                for (int j = i + 1; j < tekil.Count; j++)
                {
                    if (GercekSayi(tekil[j]) == GercekSayi(run[run.Count - 1]) + 1) run.Add(tekil[j]);
                    else break;
                }
                if (run.Count >= 3) adaylar.Add(new List<Tile>(run));
            }
        }
        return adaylar;
    }

    List<List<Tile>> OkeyliAdaylariUret(List<Tile> normaller, HashSet<Tile> kullanilan, Tile okey)
    {
        List<List<Tile>> adaylar = new List<List<Tile>>();
        List<Tile> musait = new List<Tile>();
        foreach (var t in normaller) if (!kullanilan.Contains(t)) musait.Add(t);

        for (int sayi = 1; sayi <= 13; sayi++)
        {
            List<Tile> ayniSayi = new List<Tile>();
            foreach (var t in musait) if (GercekSayi(t) == sayi) ayniSayi.Add(t);
            List<Tile> farkliRenk = new List<Tile>();
            List<int> gorulenRenk = new List<int>();
            foreach (var t in ayniSayi) { int r = GercekRenk(t); if (!gorulenRenk.Contains(r)) { gorulenRenk.Add(r); farkliRenk.Add(t); } }
            if (farkliRenk.Count == 2) { adaylar.Add(new List<Tile> { farkliRenk[0], farkliRenk[1], okey }); }
        }

        for (int renk = 0; renk < 4; renk++)
        {
            List<Tile> ayniRenk = new List<Tile>();
            foreach (var t in musait) if (GercekRenk(t) == renk) ayniRenk.Add(t);
            ayniRenk.Sort((a, b) => GercekSayi(a).CompareTo(GercekSayi(b)));

            // Aynı sayıdan iki tane varsa tekilleştir
            List<Tile> tekil = new List<Tile>();
            List<int> gorulen = new List<int>();
            foreach (var t in ayniRenk) { int s = GercekSayi(t); if (!gorulen.Contains(s)) { gorulen.Add(s); tekil.Add(t); } }

            for (int i = 0; i < tekil.Count - 1; i++)
            {
                int s1 = GercekSayi(tekil[i]);
                int s2 = GercekSayi(tekil[i + 1]);
                if (s2 - s1 == 1)
                {
                    // 101: 12-13 ise Okey 14 olamaz, 11 olarak EN BAŞA konur!
                    if (s2 == 13)
                        adaylar.Add(new List<Tile> { okey, tekil[i], tekil[i + 1] });
                    else
                        adaylar.Add(new List<Tile> { tekil[i], tekil[i + 1], okey });
                }
                else if (s2 - s1 == 2)
                {
                    adaylar.Add(new List<Tile> { tekil[i], okey, tekil[i + 1] });
                }
            }
        }
        return adaylar;
    }
}