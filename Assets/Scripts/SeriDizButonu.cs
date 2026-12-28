using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SeriDizButonu : MonoBehaviour
{
    MasaYoneticisi masa;
    PerBulucu perBulucu;
    CiftBulucu ciftBulucu;
    Button button;

    [Header("Akilli Dizilim")]
    public bool acikPerlerdenOduncAl = false; // Masadan taş çekmeyi kapat
    public bool ciftleriDeDegerlendir = false;

    bool islemSuruyor = false;

    void Start()
    {
        masa = FindAnyObjectByType<MasaYoneticisi>();
        perBulucu = FindAnyObjectByType<PerBulucu>();
        ciftBulucu = FindAnyObjectByType<CiftBulucu>();
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveListener(OnClick);
            button.onClick.AddListener(OnClick);
        }
    }

    void OnClick()
    {
        if (islemSuruyor) return;
        islemSuruyor = true;

        try
        {
            if (masa == null) masa = FindAnyObjectByType<MasaYoneticisi>();
            if (perBulucu == null) perBulucu = FindAnyObjectByType<PerBulucu>();
            if (ciftBulucu == null) ciftBulucu = FindAnyObjectByType<CiftBulucu>();
            if (masa == null || perBulucu == null) return;

            List<Tile> eldekiTaslar = masa.EldekiTaslariAl()
                .Where(t => t != null && !t.atildi)
                .ToList();

            List<List<Tile>> secilenGruplar = new List<List<Tile>>();
            HashSet<Tile> kullanilan = new HashSet<Tile>();

            var perler = perBulucu.PerleriBul(eldekiTaslar);
            if (perler != null)
            {
                foreach (var per in perler.OrderByDescending(p => p.Count))
                {
                    if (per == null || per.Count < 3) continue;
                    if (per.Any(t => t == null || kullanilan.Contains(t))) continue;

                    secilenGruplar.Add(per);
                    foreach (var t in per) kullanilan.Add(t);
                }
            }

            if (ciftleriDeDegerlendir && ciftBulucu != null)
            {
                List<Tile> kalan = eldekiTaslar.Where(t => !kullanilan.Contains(t)).ToList();
                var ciftler = ciftBulucu.CiftleriBul(kalan);
                if (ciftler != null)
                {
                    foreach (var cift in ciftler)
                    {
                        if (cift == null || cift.Count < 2) continue;
                        if (cift.Any(t => t == null || kullanilan.Contains(t))) continue;

                        secilenGruplar.Add(cift);
                        foreach (var t in cift) kullanilan.Add(t);
                    }
                }
            }

            masa.PerleriDiz(secilenGruplar);
        }
        finally
        {
            islemSuruyor = false;
        }
    }
}