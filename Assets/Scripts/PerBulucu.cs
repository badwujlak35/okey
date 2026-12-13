using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerBulucu : MonoBehaviour
{
    // 5-5-5 ve 1-2-3 perlerini bulur
    public List<List<Tile>> PerleriBul(List<Tile> taslar)
    {
        List<List<Tile>> perler = new List<List<Tile>>();
        HashSet<Tile> kullanilan = new HashSet<Tile>();

        // 1. Aynı sayı farklı renk
        foreach (var g in taslar.GroupBy(t => t.sayi))
        {
            var farkliRenk = g.GroupBy(t => t.renk).Select(x => x.First()).ToList();
            if (farkliRenk.Count >= 3)
            {
                perler.Add(farkliRenk);
                foreach (var t in farkliRenk) kullanilan.Add(t);
            }
        }

        // 2. Aynı renk ardışık
        var kalan = taslar.Where(t => !kullanilan.Contains(t)).OrderBy(t => t.renk).ThenBy(t => t.sayi).ToList();
        List<Tile> run = new List<Tile>();
        foreach (var t in kalan)
        {
            if (run.Count == 0) run.Add(t);
            else
            {
                var son = run.Last();
                if (t.renk == son.renk && t.sayi == son.sayi + 1) run.Add(t);
                else
                {
                    if (run.Count >= 3) perler.Add(new List<Tile>(run));
                    run.Clear(); run.Add(t);
                }
            }
        }
        if (run.Count >= 3) perler.Add(run);

        return perler.OrderByDescending(p => p.Count).ToList();
    }
}