using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SeriDizButonu : MonoBehaviour
{
    MasaYoneticisi masa;
    PerBulucu perBulucu;
    CiftBulucu ciftBulucu;

    [Header("Akilli Dizilim")]
    public bool acikPerlerdenOduncAl = true;
    public bool ciftleriDeDegerlendir = false;

    void Start()
    {
        masa = FindObjectOfType<MasaYoneticisi>();
        perBulucu = FindObjectOfType<PerBulucu>();
        ciftBulucu = FindObjectOfType<CiftBulucu>();
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (perBulucu == null) perBulucu = FindObjectOfType<PerBulucu>();
        if (ciftBulucu == null) ciftBulucu = FindObjectOfType<CiftBulucu>();
        if (masa == null || perBulucu == null) return;

        List<Tile> eldekiTaslar = masa.EldekiTaslariAl()
            .Where(t => t != null && !t.atildi)
            .ToList();

        List<List<Tile>> secilenGruplar = new List<List<Tile>>();
        HashSet<Tile> kullanilan = new HashSet<Tile>();

        // 1. Önce ıstakadaki en iyi per/seri gruplarını al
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

        // 2. Açık perlerden güvenli ödünç alma (ör: 8-8-8-8 -> 8-8-8 + elde 9-10)
        bool duzOkey = DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi();
        if (!duzOkey && acikPerlerdenOduncAl && SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            List<Tile> bostaKalan = eldekiTaslar.Where(t => !kullanilan.Contains(t)).ToList();
            if (bostaKalan.Count >= 2)
            {
                List<List<Tile>> oduncGruplar = OduncAlarakPerOlustur(bostaKalan, kullanilan);
                foreach (var g in oduncGruplar)
                {
                    secilenGruplar.Add(g);
                    foreach (var t in g) kullanilan.Add(t);
                }
            }
        }

        // 3. Çiftleri yalnızca açıkça istenirse (Inspector'da true ise) dahil et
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
        SeriAcici.Instance?.TumAcilanPerleriHizala();
    }

    List<List<Tile>> OduncAlarakPerOlustur(List<Tile> bostaKalan, HashSet<Tile> kullanilan)
    {
        var sonuc = new List<List<Tile>>();
        int okeySayi = masa.okeySayi;
        int okeyRenk = masa.okeyRenk;

        var acikPerler = SeriAcici.Instance.acilanPerler;
        for (int pIdx = 0; pIdx < acikPerler.Count; pIdx++)
        {
            var acikPer = acikPerler[pIdx];
            if (acikPer == null || acikPer.Count <= 3) continue;

            for (int tIdx = 0; tIdx < acikPer.Count; tIdx++)
            {
                Tile aday = acikPer[tIdx];
                if (aday == null || aday.okeyMi || aday.sahteOkeyMi) continue;

                var kalanAcikPer = new List<Tile>(acikPer);
                kalanAcikPer.RemoveAt(tIdx);
                if (!PerDogrulayici.SeriMi(kalanAcikPer, okeySayi, okeyRenk, out _))
                    continue;

                foreach (var k1 in bostaKalan)
                {
                    if (kullanilan.Contains(k1)) continue;
                    foreach (var k2 in bostaKalan)
                    {
                        if (k1 == k2 || kullanilan.Contains(k2)) continue;

                        var adayGrup = new List<Tile> { aday, k1, k2 };
                        if (PerDogrulayici.SeriMi(adayGrup, okeySayi, okeyRenk, out _))
                        {
                            acikPer.RemoveAt(tIdx);
                            aday.atildi = false;
                            aday.slotParent = null;
                            aday.transform.SetParent(masa.benimAlan != null ? masa.benimAlan : masa.transform, false);

                            sonuc.Add(adayGrup);
                            kullanilan.Add(aday);
                            kullanilan.Add(k1);
                            kullanilan.Add(k2);
                            goto SonrakiPer;
                        }
                    }
                }
            }

        SonrakiPer:;
        }

        return sonuc;
    }
}