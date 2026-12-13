using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CiftBulucu : MonoBehaviour
{
    public List<List<Tile>> CiftleriBul(List<Tile> taslar)
    {
        List<List<Tile>> ciftler = new List<List<Tile>>();
        var gruplar = taslar.GroupBy(t => new { t.sayi, t.renk });
        foreach (var g in gruplar)
        {
            var liste = g.ToList();
            while (liste.Count >= 2)
            {
                ciftler.Add(new List<Tile> { liste[0], liste[1] });
                liste.RemoveAt(0); liste.RemoveAt(0);
            }
        }
        return ciftler;
    }
}