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
                puan += aday.Count * 10; // uzun per bonus
                if (puan > enIyiPuan) { enIyiPuan = puan; enIyi = aday; }
            }
            if (enIyi == null) break;
            secilenPerler.Add(enIyi);
            foreach (var t in enIyi) kullanilan.Add(t);
        }

        // 2. Okeyleri kullan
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
                    else if (hepsiAyniRenk && tRenk == ilkRenk)
                    {
                        int min = 100, max = 0;
                        foreach (var x in normPer) { int s = GercekSayi(x); if (s < min) min = s; if (s > max) max = s; }
                        if (tSayi == max + 1 || tSayi == min - 1) { per.Add(tas); kullanilan.Add(tas); eklendi = true; break; }
                    }
                }
                if (eklendi) break;
            }
        }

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

        // Kız perler - uzun seriler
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
                if (run.Count >= 3) adaylar.Add(new List<Tile>(run)); // En uzun hali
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
            if (farkliRenk.Count == 2) { List<Tile> per = new List<Tile>(); per.Add(farkliRenk[0]); per.Add(farkliRenk[1]); per.Add(okey); adaylar.Add(per); }
        }

        for (int renk = 0; renk < 4; renk++)
        {
            List<Tile> ayniRenk = new List<Tile>();
            foreach (var t in musait) if (GercekRenk(t) == renk) ayniRenk.Add(t);
            ayniRenk.Sort((a, b) => GercekSayi(a).CompareTo(GercekSayi(b)));
            for (int i = 0; i < ayniRenk.Count - 1; i++)
            {
                int s1 = GercekSayi(ayniRenk[i]);
                int s2 = GercekSayi(ayniRenk[i + 1]);
                if (s2 - s1 == 1) { adaylar.Add(new List<Tile> { ayniRenk[i], ayniRenk[i + 1], okey }); }
                else if (s2 - s1 == 2) { adaylar.Add(new List<Tile> { ayniRenk[i], okey, ayniRenk[i + 1] }); }
            }
        }
        return adaylar;
    }
}