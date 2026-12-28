using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class PerBulucu : MonoBehaviour
{
    MasaYoneticisi MasaBul() { return MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>(); }
    bool TasSahteOkeyMi(Tile t) { if (t == null) return false; if (t.sahteOkeyMi) return true; return t.name.ToLower().Contains("sahte") || t.sayi == 0; }

    bool TasOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (TasSahteOkeyMi(t)) return false;

        if (t.okeyMi || t.tersDonmusMu) return true;
        if (t.GetComponent<OkeyKapali>() != null) return true;
        if (t.name.ToLower().Contains("okey")) return true;

        var m = MasaBul();
        if (m != null && t.sayi == m.okeySayi && t.renk == m.okeyRenk) return true;
        return false;
    }

    int GercekSayi(Tile t) { if (t == null) return 0; var m = MasaBul(); if (TasSahteOkeyMi(t) && m != null) return m.okeySayi; return t.sayi; }
    int GercekRenk(Tile t) { if (t == null) return -1; var m = MasaBul(); if (TasSahteOkeyMi(t) && m != null) return m.okeyRenk; return t.renk; }

    void Awake()
    {
        SeriDizButonunuBagla();
    }

    void Start()
    {
        SeriDizButonunuBagla();
    }

    void OnEnable()
    {
        SeriDizButonunuBagla();
    }

    void SeriDizButonunuBagla()
    {
        Button hedefButon = null;

        var obj = GameObject.Find("SeriDiz");
        if (obj != null)
            hedefButon = obj.GetComponent<Button>();

        if (hedefButon == null)
        {
            Button[] tumButonlar = FindObjectsByType<Button>(FindObjectsInactive.Include);
            foreach (var btn in tumButonlar)
            {
                if (btn == null) continue;
                string ad = btn.gameObject.name.ToLower().Replace("_", "").Replace(" ", "");
                if (ad == "seridiz" || ad.Contains("seridiz"))
                {
                    hedefButon = btn;
                    break;
                }
            }
        }

        if (hedefButon != null)
        {
            hedefButon.interactable = true;
            hedefButon.onClick.RemoveAllListeners();
            hedefButon.onClick.AddListener(SeriDiz);
        }
    }

    // Perleri aralarında mutlaka en az 1 boş slot bırakarak ve satır taşmalarını önleyerek ıstakaya dizer
    void PerleriAralikliDiz(MasaYoneticisi m, List<List<Tile>> perler, List<Tile> tumEldekiTaslar)
    {
        if (m == null || m.slotlar == null || m.slotlar.Count == 0) return;

        foreach (var t in tumEldekiTaslar)
        {
            if (t == null || t.atildi) continue;
            t.transform.SetParent(m.benimAlan != null ? m.benimAlan : transform, false);
        }

        int sutunSayisi = 15;
        int slotIndex = 0;
        var yerlesenTaslar = new HashSet<Tile>();

        foreach (var per in perler)
        {
            if (per == null || per.Count == 0) continue;

            var gecerliPer = per.Where(t => t != null && !t.atildi && !yerlesenTaslar.Contains(t)).ToList();
            if (gecerliPer.Count == 0) continue;

            while (slotIndex < m.slotlar.Count && (m.slotlar[slotIndex] == null || m.slotlar[slotIndex].childCount > 0))
                slotIndex++;

            int mevcutSatir = slotIndex / sutunSayisi;
            int satirSonu = (mevcutSatir + 1) * sutunSayisi;
            int satirdaKalanYer = satirSonu - slotIndex;

            if (gecerliPer.Count > satirdaKalanYer && satirSonu < m.slotlar.Count)
            {
                slotIndex = satirSonu;
            }

            foreach (var tile in gecerliPer)
            {
                while (slotIndex < m.slotlar.Count && (m.slotlar[slotIndex] == null || m.slotlar[slotIndex].childCount > 0))
                    slotIndex++;
                if (slotIndex >= m.slotlar.Count) break;

                tile.transform.SetParent(m.slotlar[slotIndex], false);
                tile.slotParent = m.slotlar[slotIndex];
                var rt = tile.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.localScale = Vector3.one;
                    rt.localRotation = Quaternion.identity;
                }
                yerlesenTaslar.Add(tile);
                slotIndex++;
            }

            // Her perin ardından satır sonu değilse mutlaka 1 boş slot bırak
            if (slotIndex % sutunSayisi != 0 && slotIndex < m.slotlar.Count)
                slotIndex++;
        }

        // Per dışındaki kalan taşları da arada boşluk bırakarak yerleştir
        if (slotIndex % sutunSayisi != 0 && slotIndex < m.slotlar.Count)
            slotIndex++;

        foreach (var tile in tumEldekiTaslar)
        {
            if (tile == null || tile.atildi || yerlesenTaslar.Contains(tile)) continue;

            while (slotIndex < m.slotlar.Count && (m.slotlar[slotIndex] == null || m.slotlar[slotIndex].childCount > 0))
                slotIndex++;

            if (slotIndex >= m.slotlar.Count)
            {
                for (int k = 0; k < m.slotlar.Count; k++)
                {
                    if (m.slotlar[k] != null && m.slotlar[k].childCount == 0)
                    {
                        slotIndex = k;
                        break;
                    }
                }
            }

            if (slotIndex >= m.slotlar.Count || m.slotlar[slotIndex] == null || m.slotlar[slotIndex].childCount > 0) break;

            tile.transform.SetParent(m.slotlar[slotIndex], false);
            tile.slotParent = m.slotlar[slotIndex];
            var rt = tile.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }
            yerlesenTaslar.Add(tile);
            slotIndex++;
        }
    }

    // Okey taşlarını da dahil ederek aynı sayı ve ardışık renk perlerini bulur
    public void SeriDiz()
    {
        var m = MasaBul();
        if (m == null) return;

        var eldekiTaslar = m.EldekiTaslariAl()
            .Where(t => t != null && !t.atildi)
            .ToList();

        if (eldekiTaslar.Count < 3) return;

        int okeySayi = m.okeySayi;
        int okeyRenk = m.okeyRenk;
        var musaitOkeyler = eldekiTaslar.Where(t => TasOkeyMi(t)).ToList();
        var bulunacakPerler = new List<List<Tile>>();
        var kullanilan = new HashSet<Tile>();

        // 1) Aynı sayı perleri (okey desteğiyle)
        for (int sayi = 13; sayi >= 1; sayi--)
        {
            var ayniSayi = eldekiTaslar
                .Where(t => !kullanilan.Contains(t) && !TasOkeyMi(t) && GercekSayi(t) == sayi)
                .GroupBy(t => GercekRenk(t))
                .Select(g => g.First())
                .ToList();

            if (ayniSayi.Count == 2)
            {
                var okeyAday = musaitOkeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                if (okeyAday != null)
                {
                    var adayGrup = new List<Tile>(ayniSayi) { okeyAday };
                    int puan;
                    if (PerDogrulayici.SeriMi(adayGrup, okeySayi, okeyRenk, out puan))
                    {
                        bulunacakPerler.Add(adayGrup);
                        foreach (var t in adayGrup) kullanilan.Add(t);
                    }
                }
            }
            else if (ayniSayi.Count >= 3)
            {
                int puan;
                if (PerDogrulayici.SeriMi(ayniSayi, okeySayi, okeyRenk, out puan))
                {
                    bulunacakPerler.Add(ayniSayi);
                    foreach (var t in ayniSayi) kullanilan.Add(t);
                }
            }
        }

        // 2) Aynı renkte ardışık seriler (ör. 7-8 + Okey veya 10-11-12-13)
        for (int renk = 0; renk < 4; renk++)
        {
            var ayniRenk = eldekiTaslar
                .Where(t => !kullanilan.Contains(t) && !TasOkeyMi(t) && GercekRenk(t) == renk)
                .OrderBy(t => GercekSayi(t))
                .GroupBy(t => GercekSayi(t))
                .Select(g => g.First())
                .ToList();

            if (ayniRenk.Count == 0) continue;

            var run = new List<Tile>();
            for (int i = 0; i < ayniRenk.Count; i++)
            {
                var tas = ayniRenk[i];
                if (run.Count == 0)
                {
                    run.Add(tas);
                    continue;
                }

                int fark = GercekSayi(tas) - GercekSayi(run[run.Count - 1]);
                if (fark == 1)
                {
                    run.Add(tas);
                }
                else if (fark == 2)
                {
                    var okeyAday = musaitOkeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                    if (okeyAday != null)
                    {
                        run.Add(okeyAday);
                        run.Add(tas);
                        kullanilan.Add(okeyAday);
                    }
                    else
                    {
                        if (run.Count >= 3)
                        {
                            bulunacakPerler.Add(SeriPeriniDuzenle(new List<Tile>(run)));
                            foreach (var t in run) kullanilan.Add(t);
                        }
                        run.Clear();
                        run.Add(tas);
                    }
                }
                else
                {
                    if (run.Count < 3)
                    {
                        var okeyAday = musaitOkeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                        if (okeyAday != null)
                        {
                            var testGrup = new List<Tile>(run) { okeyAday };
                            int puan;
                            if (PerDogrulayici.SeriMi(testGrup, okeySayi, okeyRenk, out puan))
                            {
                                bulunacakPerler.Add(SeriPeriniDuzenle(testGrup));
                                foreach (var t in testGrup) kullanilan.Add(t);
                                run.Clear();
                                run.Add(tas);
                                continue;
                            }
                        }
                    }

                    if (run.Count >= 3)
                    {
                        bulunacakPerler.Add(SeriPeriniDuzenle(new List<Tile>(run)));
                        foreach (var t in run) kullanilan.Add(t);
                    }
                    run.Clear();
                    run.Add(tas);
                }
            }

            if (run.Count < 3)
            {
                var okeyAday = musaitOkeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                if (okeyAday != null)
                {
                    var testGrup = new List<Tile>(run) { okeyAday };
                    int puan;
                    if (PerDogrulayici.SeriMi(testGrup, okeySayi, okeyRenk, out puan))
                    {
                        bulunacakPerler.Add(SeriPeriniDuzenle(testGrup));
                        foreach (var t in testGrup) kullanilan.Add(t);
                        run.Clear();
                    }
                }
            }

            if (run.Count >= 3)
            {
                bulunacakPerler.Add(SeriPeriniDuzenle(new List<Tile>(run)));
                foreach (var t in run) kullanilan.Add(t);
            }
        }

        if (bulunacakPerler.Count > 0)
        {
            PerleriAralikliDiz(m, bulunacakPerler, eldekiTaslar);

            int perToplami = 0;
            foreach (var per in bulunacakPerler)
            {
                if (PerDogrulayici.SeriMi(per, okeySayi, okeyRenk, out int p))
                    perToplami += p;
            }

            if (GostergePaneli.Instance != null)
                GostergePaneli.Instance.Guncelle(0, 0, perToplami);

            Debug.Log($"[SERİ DİZ] {bulunacakPerler.Count} seri per aralarında boşluk bırakılarak ıstakaya dizildi.");
        }
        else
        {
            if (GostergePaneli.Instance != null)
                GostergePaneli.Instance.Guncelle(0, 0, 0);

            Debug.Log("[SERİ DİZ] Dizilecek geçerli seri per bulunamadı.");
        }
    }

    // 101 Kuralı: Seri içindeki taşları küçükten büyüğe dizer, Okey'i doğru yere (13'ten sonraya ASLA koymadan) yerleştirir
    List<Tile> SeriPeriniDuzenle(List<Tile> per)
    {
        if (per == null || per.Count < 3) return per;

        var okeyler = per.Where(t => t != null && TasOkeyMi(t)).ToList();
        var normaller = per.Where(t => t != null && !TasOkeyMi(t)).ToList();
        if (normaller.Count == 0) return per;

        bool ayniSayi = normaller.All(t => GercekSayi(t) == GercekSayi(normaller[0]));
        if (ayniSayi) return per;

        normaller.Sort((a, b) => GercekSayi(a).CompareTo(GercekSayi(b)));

        var duzenli = new List<Tile>();
        int okeyIdx = 0;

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

    // Istakadaki slotlarda bitişik (arada boş slot olmadan) yan yana dizilmiş grupları okur
    List<List<Tile>> IstakadakiBitisikGruplariAl(MasaYoneticisi m, List<Tile> izinliTaslar)
    {
        var gruplar = new List<List<Tile>>();
        if (m == null || m.slotlar == null || m.slotlar.Count == 0) return gruplar;

        var izinSet = new HashSet<Tile>(izinliTaslar.Where(t => t != null && !t.atildi));
        int sutunSayisi = 15;
        int satirSayisi = Mathf.CeilToInt((float)m.slotlar.Count / sutunSayisi);

        for (int satir = 0; satir < satirSayisi; satir++)
        {
            int basIdx = satir * sutunSayisi;
            int sonIdx = Mathf.Min(m.slotlar.Count - 1, basIdx + sutunSayisi - 1);

            var mevcutGrup = new List<Tile>();
            for (int i = basIdx; i <= sonIdx; i++)
            {
                var slot = m.slotlar[i];
                Tile slotTasi = null;
                if (slot != null)
                {
                    for (int c = 0; c < slot.childCount; c++)
                    {
                        var t = slot.GetChild(c).GetComponent<Tile>();
                        if (t != null && !t.atildi && izinSet.Contains(t))
                        {
                            slotTasi = t;
                            break;
                        }
                    }
                }

                if (slotTasi != null)
                {
                    mevcutGrup.Add(slotTasi);
                }
                else
                {
                    if (mevcutGrup.Count >= 3)
                        gruplar.Add(new List<Tile>(mevcutGrup));
                    mevcutGrup.Clear();
                }
            }

            if (mevcutGrup.Count >= 3)
                gruplar.Add(new List<Tile>(mevcutGrup));
        }

        return gruplar;
    }

    // Istakada yan yana nasıl dizildiyse geçerli perleri birebir o şekilde döndürür; taşları başka gruplarla birleştirmez
    public List<List<Tile>> PerleriBul(List<Tile> taslar)
    {
        var sonuc = new List<List<Tile>>();
        if (taslar == null || taslar.Count < 3) return sonuc;

        var m = MasaBul();
        int okeySayi = m != null ? m.okeySayi : 0;
        int okeyRenk = m != null ? m.okeyRenk : -1;

        var gecerliTaslar = taslar.Where(t => t != null && !t.atildi).ToList();
        if (gecerliTaslar.Count < 3) return sonuc;

        bool oyuncuSlotlarindaMi = m != null && m.slotlar != null && m.slotlar.Count > 0 &&
            gecerliTaslar.Any(t => m.slotlar.Any(s => s != null && (t.transform.parent == s || t.transform.IsChildOf(s))));

        if (oyuncuSlotlarindaMi)
        {
            var bitisikGruplar = IstakadakiBitisikGruplariAl(m, gecerliTaslar);
            foreach (var aday in bitisikGruplar)
            {
                if (aday == null || aday.Count < 3) continue;
                int puan;
                if (PerDogrulayici.SeriMi(aday, okeySayi, okeyRenk, out puan))
                    sonuc.Add(SeriPeriniDuzenle(aday));
            }
            return sonuc;
        }

        var kullanilan = new HashSet<Tile>();
        var okeyler = gecerliTaslar.Where(t => TasOkeyMi(t)).ToList();

        // 1) Aynı sayı perleri (3-4 farklı renk, okey destekli)
        for (int sayi = 13; sayi >= 1; sayi--)
        {
            var ayniSayi = gecerliTaslar
                .Where(t => !kullanilan.Contains(t) && !TasOkeyMi(t) && GercekSayi(t) == sayi)
                .GroupBy(t => GercekRenk(t))
                .Select(g => g.First())
                .ToList();

            if (ayniSayi.Count >= 3)
            {
                int puan;
                if (PerDogrulayici.SeriMi(ayniSayi, okeySayi, okeyRenk, out puan))
                {
                    sonuc.Add(ayniSayi);
                    foreach (var t in ayniSayi) kullanilan.Add(t);
                }
            }
            else if (ayniSayi.Count == 2)
            {
                var okeyAday = okeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                if (okeyAday != null)
                {
                    var grup = new List<Tile>(ayniSayi) { okeyAday };
                    int puan;
                    if (PerDogrulayici.SeriMi(grup, okeySayi, okeyRenk, out puan))
                    {
                        sonuc.Add(grup);
                        foreach (var t in grup) kullanilan.Add(t);
                    }
                }
            }
        }

        // 2) Aynı renkte ardışık seriler (okey joker destekli)
        for (int renk = 0; renk < 4; renk++)
        {
            var ayniRenk = gecerliTaslar
                .Where(t => !kullanilan.Contains(t) && !TasOkeyMi(t) && GercekRenk(t) == renk)
                .OrderBy(t => GercekSayi(t))
                .GroupBy(t => GercekSayi(t))
                .Select(g => g.First())
                .ToList();

            if (ayniRenk.Count < 2) continue;

            var run = new List<Tile> { ayniRenk[0] };
            for (int i = 1; i < ayniRenk.Count; i++)
            {
                var tas = ayniRenk[i];
                var sonNormal = run.LastOrDefault(t => !TasOkeyMi(t));
                int fark = sonNormal != null ? GercekSayi(tas) - GercekSayi(sonNormal) : 1;

                if (fark == 1)
                {
                    run.Add(tas);
                }
                else if (fark == 2)
                {
                    var okeyAday = okeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                    if (okeyAday != null)
                    {
                        run.Add(okeyAday);
                        run.Add(tas);
                        kullanilan.Add(okeyAday);
                    }
                    else
                    {
                        if (run.Count >= 3)
                        {
                            int puan;
                            var duzenli = SeriPeriniDuzenle(run);
                            if (PerDogrulayici.SeriMi(duzenli, okeySayi, okeyRenk, out puan))
                            {
                                sonuc.Add(duzenli);
                                foreach (var t in duzenli) kullanilan.Add(t);
                            }
                        }
                        run = new List<Tile> { tas };
                    }
                }
                else
                {
                    if (run.Count >= 3)
                    {
                        int puan;
                        var duzenli = SeriPeriniDuzenle(run);
                        if (PerDogrulayici.SeriMi(duzenli, okeySayi, okeyRenk, out puan))
                        {
                            sonuc.Add(duzenli);
                            foreach (var t in duzenli) kullanilan.Add(t);
                        }
                    }
                    run = new List<Tile> { tas };
                }
            }

            if (run.Count == 2)
            {
                var okeyAday = okeyler.FirstOrDefault(o => !kullanilan.Contains(o));
                if (okeyAday != null)
                {
                    run.Add(okeyAday);
                    kullanilan.Add(okeyAday);
                }
            }

            if (run.Count >= 3)
            {
                int puan;
                var duzenli = SeriPeriniDuzenle(run);
                if (PerDogrulayici.SeriMi(duzenli, okeySayi, okeyRenk, out puan))
                {
                    sonuc.Add(duzenli);
                    foreach (var t in duzenli) kullanilan.Add(t);
                }
            }
        }

        return sonuc;
    }
}