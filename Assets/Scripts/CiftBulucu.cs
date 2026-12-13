using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CiftBulucu : MonoBehaviour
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

    public List<List<Tile>> CiftleriBul(List<Tile> taslar)
    {
        List<List<Tile>> ciftler = new List<List<Tile>>();
        if (taslar == null || taslar.Count == 0) return ciftler;

        var gecerliTaslar = taslar.Where(t => t != null && !t.atildi).ToList();
        var okeyler = gecerliTaslar.Where(t => TasOkeyMi(t)).ToList();
        var sahteOkeyler = gecerliTaslar.Where(t => !TasOkeyMi(t) && t.sahteOkeyMi).ToList();
        var normalTaslar = gecerliTaslar.Where(t => !TasOkeyMi(t) && !t.sahteOkeyMi && t.sayi >= 1 && t.sayi <= 13).ToList();

        HashSet<Tile> kullanilan = new HashSet<Tile>();

        // 1. Önce aynı sayı ve aynı renkteki gerçek çiftleri bul (Büyük sayıdan küçüğe)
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

        // 3. Kalan tek taşları (en yüksek sayıdan başlayarak) eldeki Okey ile çift yap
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