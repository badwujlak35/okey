using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CiftBulucu : MonoBehaviour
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

    bool TasGercekOkeyMi(Tile t)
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

    public List<List<Tile>> CiftleriBul(List<Tile> taslar)
    {
        List<List<Tile>> ciftler = new List<List<Tile>>();
        if (taslar == null || taslar.Count == 0) return ciftler;

        var gecerliTaslar = taslar.Where(t => t != null && !t.atildi).ToList();
        var okeyler = gecerliTaslar.Where(t => TasGercekOkeyMi(t)).ToList();
        var sahteOkeyler = gecerliTaslar.Where(t => TasSahteOkeyMi(t)).ToList();
        var normalTaslar = gecerliTaslar.Where(t => !TasGercekOkeyMi(t) && !TasSahteOkeyMi(t) && t.sayi >= 1 && t.sayi <= 13).ToList();

        HashSet<Tile> kullanilan = new HashSet<Tile>();

        // 1. Aynı sayı ve aynı renkteki gerçek çiftler
        var gruplar = normalTaslar
            .GroupBy(t => new { t.sayi, t.renk })
            .OrderByDescending(g => g.Key.sayi);

        foreach (var g in gruplar)
        {
            var liste = g.ToList();
            while (liste.Count >= 2)
            {
                var t1 = liste[0];
                var t2 = liste[1];
                ciftler.Add(new List<Tile> { t1, t2 });
                kullanilan.Add(t1);
                kullanilan.Add(t2);
                liste.RemoveRange(0, 2);
            }
        }

        // 2. İki tane Sahte Okey varsa kendi aralarında çift olur
        while (sahteOkeyler.Count >= 2)
        {
            var s1 = sahteOkeyler[0];
            var s2 = sahteOkeyler[1];
            ciftler.Add(new List<Tile> { s1, s2 });
            kullanilan.Add(s1);
            kullanilan.Add(s2);
            sahteOkeyler.RemoveRange(0, 2);
        }

        // 3. Tek kalan taşları eldeki gerçek Okey ile çift yap (Okey boşta durmasın)
        var tekKalanlar = normalTaslar
            .Where(t => !kullanilan.Contains(t))
            .OrderByDescending(t => t.sayi)
            .ToList();

        if (sahteOkeyler.Count == 1)
            tekKalanlar.Add(sahteOkeyler[0]);

        foreach (var okey in okeyler)
        {
            if (tekKalanlar.Count > 0)
            {
                var eslesecek = tekKalanlar[0];
                ciftler.Add(new List<Tile> { eslesecek, okey });
                kullanilan.Add(eslesecek);
                kullanilan.Add(okey);
                tekKalanlar.RemoveAt(0);
            }
        }

        return ciftler;
    }
}