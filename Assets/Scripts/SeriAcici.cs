using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SeriAcici : MonoBehaviour
{
    public static SeriAcici Instance { get; private set; }

    [Header("Alan Ayarları")]
    public Transform acilanAlan;
    public Button seriAcButonu;
    public Vector2 acilanTasBoyutu = new Vector2(38f, 50f);
    public float tasAraligiX = 41f;
    public float perAraligiY = -56f;
    public float sutunAraligiX = 230f;
    public int sutunBasinaSatir = 11;
    public float acilanAlanXOfset = -160f;
    public float acilanAlanYOfset = 115f;

    [Header("Serbest Sürükleme")]
    public bool acilanTaslariSerbestSurukle = true;

    [Header("101 Okey Açılış Per Sınırı (En Fazla 5 Taş)")]
    public bool altPerBoyutunuSinirla = true;
    [Range(3, 5)] public int maksimumPerTasSayisi = 5;

    [Header("Karşı Atma Alanı Kaydırma")]
    public float karsiAtmaSolaKaymaMiktari = 180f;

    [Header("101 Okey Puan Kuralı")]
    public int minimumAcilisPuani = 101;

    [System.NonSerialized]
    public List<List<Tile>> acilanPerler = new List<List<Tile>>();

    MasaYoneticisi masa;
    RectTransform karsiAtilanRect;
    Vector2 karsiAtilanBaslangicPos;
    bool karsiAtilanKaydedildi = false;

    readonly HashSet<Tile> acilmisTaslar = new HashSet<Tile>();
    readonly Dictionary<Tile, Coroutine> aktifSuzulmeler = new Dictionary<Tile, Coroutine>();
    readonly Dictionary<List<Tile>, int> perdeEklenenEsTasSayisi = new Dictionary<List<Tile>, int>();

    void Awake()
    {
        Instance = this;
        masa = FindAnyObjectByType<MasaYoneticisi>();
        SabitOlculeriUygula();
        AcilanAlaniHazirla();
    }

    void Update()
    {
        if (seriAcButonu != null)
            seriAcButonu.interactable = !SonTekGrupMu();
    }

    public void YeniElSifirla()
    {
        foreach (var kvp in aktifSuzulmeler)
        {
            if (kvp.Value != null) StopCoroutine(kvp.Value);
        }
        aktifSuzulmeler.Clear();
        acilmisTaslar.Clear();
        perdeEklenenEsTasSayisi.Clear();
        acilanPerler.Clear();
    }

    public bool ElAcilmisMi()
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        bool gameRulesAcik = GameRules.Instance != null && GameRules.Instance.oyuncuActiMi;
        bool masaAcik = masa != null && masa.elAcildiMi;
        return gameRulesAcik || masaAcik;
    }

    public int GerekliSeriBarajiniAl()
    {
        if (OyunModuYonetici.Instance != null && OyunModuYonetici.Instance.RenkliKatlamasiz101Mi())
            return RenkliKatlamasiz101Kurallari.SeriBaraji;

        return (KatlamaliAcmaKurali.Instance != null && KatlamaliAcmaKurali.Instance.aktif)
            ? KatlamaliAcmaKurali.Instance.GerekliSeriBaraji()
            : minimumAcilisPuani;
    }

    public bool SeriAcilabilirMi(List<List<Tile>> adayPerler = null, bool logYaz = true)
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        if (masa == null) return false;

        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : -1;
        bool gameRulesCekti = GameRules.Instance != null && GameRules.Instance.oyuncuTasCekti;
        bool masaCekti = masa.oyuncuTasCektiMi;

        if (gameRulesCekti && !masa.oyuncuTasCektiMi) { masa.oyuncuTasCektiMi = true; masaCekti = true; }
        else if (masaCekti && GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti) { GameRules.Instance.oyuncuTasCekti = true; gameRulesCekti = true; }

        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            if (logYaz) Debug.Log($"Sıra sende değil! Şu anki sıra: {aktifSira}");
            return false;
        }
        if (!gameRulesCekti && !masaCekti)
        {
            if (logYaz) Debug.LogWarning("Taş çekmeden seri açamazsın!");
            return false;
        }
        if (CiftAcici.Instance != null && CiftAcici.Instance.ciftAcildiMi)
        {
            if (logYaz) Debug.LogWarning("Bu elde çift açtığın için seri açamazsın!");
            return false;
        }

        bool zatenAcik = ElAcilmisMi();
        int eldekiSayi = masa.EldekiTaslariAl().Count(t => t != null && !t.atildi);

        if (!zatenAcik && eldekiSayi < 22)
        {
            if (logYaz) Debug.LogWarning($"Seri açmak için elinde en az 22 taş olmalı (şu an {eldekiSayi}).");
            return false;
        }

        if (!zatenAcik && adayPerler != null)
        {
            int toplamPuan = PerlerinToplamPuaniniHesapla(adayPerler);
            int gerekenPuan = GerekliSeriBarajiniAl();
            if (toplamPuan < gerekenPuan)
            {
                if (logYaz) Debug.LogWarning($"101 olmadan seri açamazsın! Puan: {toplamPuan}/{gerekenPuan}");
                return false;
            }
        }

        return true;
    }

    public bool ElleSeriAcmaIzniVarMi(List<Tile> suruklenenGrup, bool logYaz = true)
    {
        if (ElAcilmisMi())
            return SeriAcilabilirMi(null, logYaz);

        if (suruklenenGrup == null || suruklenenGrup.Count < 3)
        {
            if (logYaz) Debug.LogWarning("101 olmadan tek taş veya geçersiz grupla seri açamazsın!");
            return false;
        }

        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
        int puan;
        if (!PerDogrulayici.SeriMi(suruklenenGrup, okeySayi, okeyRenk, out puan))
        {
            if (logYaz) Debug.LogWarning("Sürüklenen taşlar geçerli bir seri oluşturmuyor!");
            return false;
        }

        int gerekenPuan = GerekliSeriBarajiniAl();
        if (puan < gerekenPuan)
        {
            if (logYaz) Debug.LogWarning($"101 olmadan seri açamazsın! Puan: {puan}/{gerekenPuan}");
            return false;
        }

        return SeriAcilabilirMi(new List<List<Tile>> { suruklenenGrup }, logYaz);
    }

    public bool SonTekGrupMu()
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        if (masa == null) return false;

        List<Tile> kalan = masa.EldekiTaslariAl()
            .Where(t => t != null && !t.atildi)
            .ToList();

        if (kalan.Count < 2 || kalan.Count > 4) return false;

        int okeySayi = masa.okeySayi;
        int okeyRenk = masa.okeyRenk;

        if (kalan.Count == 2)
        {
            bool okeyVar = kalan.Any(TasOkeyMi);
            return okeyVar || (kalan[0].sayi == kalan[1].sayi && kalan[0].renk == kalan[1].renk);
        }

        int puan;
        if (PerDogrulayici.SeriMi(kalan, okeySayi, okeyRenk, out puan))
            return true;

        var normal = kalan.Where(t => !TasOkeyMi(t) && !TasSahteOkeyMi(t)).ToList();
        if (normal.Count == 0) return true;

        int ilkSayi = normal[0].sayi;
        var renkler = new HashSet<int>();
        foreach (var t in normal)
        {
            if (t.sayi != ilkSayi) return false;
            if (!renkler.Add(t.renk)) return false;
        }
        return true;
    }

    void SabitOlculeriUygula()
    {
        acilanTasBoyutu = new Vector2(38f, 50f);
        tasAraligiX = 41f;
        perAraligiY = -56f;
        sutunAraligiX = 230f;
        sutunBasinaSatir = Mathf.Max(11, sutunBasinaSatir);
        altPerBoyutunuSinirla = true;
        maksimumPerTasSayisi = 5;
    }

    void AcilanAlaniHazirla()
    {
        if (acilanAlan == null)
        {
            var mevcut = GameObject.Find("AcilanSeriAlani");
            if (mevcut != null)
                acilanAlan = mevcut.transform;
        }

        if (acilanAlan == null)
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            var go = new GameObject("AcilanSeriAlani", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            acilanAlan = go.transform;
        }

        var rt = acilanAlan.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(acilanAlanXOfset, acilanAlanYOfset);
            rt.sizeDelta = new Vector2(1240f, 780f);
            rt.localScale = Vector3.one;
        }
    }

    void KarsiAtmaAlaniniSolaKaydir()
    {
        if (karsiAtilanRect == null)
        {
            var karsiAtilan = GameObject.Find("KarsiAtilanAlani");
            if (karsiAtilan != null)
                karsiAtilanRect = karsiAtilan.GetComponent<RectTransform>();
        }

        if (karsiAtilanRect == null) return;

        if (acilanAlan != null && karsiAtilanRect.IsChildOf(acilanAlan))
            karsiAtilanRect.SetParent(acilanAlan.parent, true);

        if (!karsiAtilanKaydedildi)
        {
            karsiAtilanBaslangicPos = karsiAtilanRect.anchoredPosition;
            karsiAtilanKaydedildi = true;
        }

        float yeniY = Mathf.Max(karsiAtilanBaslangicPos.y, 540f);
        float yeniX = karsiAtilanBaslangicPos.x - Mathf.Abs(karsiAtmaSolaKaymaMiktari);
        karsiAtilanRect.anchoredPosition = new Vector2(yeniX, yeniY);

        if (acilanAlan != null)
        {
            var seriRt = acilanAlan.GetComponent<RectTransform>();
            if (seriRt != null)
            {
                seriRt.anchoredPosition = new Vector2(acilanAlanXOfset, acilanAlanYOfset);
                seriRt.localScale = Vector3.one;
            }
        }
    }

    public bool TasSahteOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (t.sahteOkeyMi) return true;
        string ad = t.name.ToLower();
        return ad.Contains("sahte") || t.sayi == 0;
    }

    public bool TasOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (TasSahteOkeyMi(t)) return false;

        if (t.okeyMi) return true;
        if (t.name.ToLower().Contains("okey")) return true;

        if (MasaYoneticisi.Instance != null)
        {
            if (t.sayi == MasaYoneticisi.Instance.okeySayi && t.renk == MasaYoneticisi.Instance.okeyRenk)
                return true;
        }
        return false;
    }

    int TasGercekSayisi(Tile t)
    {
        if (t == null) return 0;
        if (TasSahteOkeyMi(t) && MasaYoneticisi.Instance != null)
            return MasaYoneticisi.Instance.okeySayi;
        return t.sayi;
    }

    bool PerdeOkeyVarMi(List<Tile> per, out Tile okeyTas)
    {
        okeyTas = null;
        if (per == null || per.Count == 0) return false;

        okeyTas = per.FirstOrDefault(t => t != null && TasOkeyMi(t));
        return okeyTas != null;
    }

    public bool PerTasIsleVeOkeyAl(Tile gelenTas, List<Tile> hedefPer)
    {
        if (gelenTas == null || hedefPer == null || hedefPer.Count == 0) return false;
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        if (masa == null) return false;

        if (!PerdeOkeyVarMi(hedefPer, out Tile okeyTas))
            return false;

        if (gelenTas == okeyTas) return false;

        var normalTaslar = hedefPer.Where(t => t != null && !TasOkeyMi(t)).ToList();
        if (normalTaslar.Count == 0) return false;

        bool ayniSayiPeri = normalTaslar.Select(TasGercekSayisi).Distinct().Count() == 1;
        bool eslesiyorMu = ayniSayiPeri
            ? (gelenTas.sayi == TasGercekSayisi(normalTaslar[0]))
            : (gelenTas.renk == normalTaslar[0].renk);

        if (!eslesiyorMu) return false;

        int mevcutEklenen = perdeEklenenEsTasSayisi.TryGetValue(hedefPer, out int sayac) ? sayac : 0;
        mevcutEklenen++;
        perdeEklenenEsTasSayisi[hedefPer] = mevcutEklenen;

        if (mevcutEklenen < 2)
        {
            if (!hedefPer.Contains(gelenTas))
                hedefPer.Add(gelenTas);

            gelenTas.atildi = false;
            gelenTas.slotParent = null;
            gelenTas.transform.SetParent(acilanAlan, false);
            gelenTas.RengiGuncelle();
            Peri101KuralinaGoreSirala(hedefPer);
            TumAcilanPerleriHizala();
            return true;
        }

        Transform hedefSlot = gelenTas.slotParent;
        if (hedefSlot == null || hedefSlot.childCount > 0)
        {
            hedefSlot = null;
            if (masa.slotlar != null)
            {
                foreach (var s in masa.slotlar)
                {
                    if (s != null && s.childCount == 0) { hedefSlot = s; break; }
                }
            }
        }
        if (hedefSlot == null) return false;

        perdeEklenenEsTasSayisi[hedefPer] = 0;
        hedefPer.RemoveAll(t => t == null || t == okeyTas);
        if (!hedefPer.Contains(gelenTas))
            hedefPer.Add(gelenTas);

        gelenTas.atildi = false;
        gelenTas.slotParent = null;
        gelenTas.transform.SetParent(acilanAlan, false);
        gelenTas.RengiGuncelle();

        acilmisTaslar.Remove(okeyTas);
        if (aktifSuzulmeler.TryGetValue(okeyTas, out Coroutine eskiOkeyAnim) && eskiOkeyAnim != null)
        {
            StopCoroutine(eskiOkeyAnim);
            aktifSuzulmeler.Remove(okeyTas);
        }

        okeyTas.transform.SetParent(hedefSlot, false);
        okeyTas.slotParent = hedefSlot;
        okeyTas.atildi = false;
        okeyTas.tersDonmusMu = false;
        okeyTas.okeyMi = true;

        var okeyKapali = okeyTas.GetComponent<OkeyKapali>();
        if (okeyKapali != null) Destroy(okeyKapali);

        okeyTas.RengiGuncelle();
        var okeyImg = okeyTas.GetComponent<Image>();
        if (okeyImg != null && !okeyTas.sahteOkeyMi) okeyImg.color = new Color32(255, 232, 95, 255);

        var okeyRt = okeyTas.GetComponent<RectTransform>();
        if (okeyRt != null)
        {
            okeyRt.anchorMin = okeyRt.anchorMax = okeyRt.pivot = new Vector2(0.5f, 0.5f);
            okeyRt.anchoredPosition = Vector2.zero;
            okeyRt.localScale = Vector3.one;
            okeyRt.sizeDelta = okeyTas.istakaTasBoyutu;
            okeyRt.localRotation = Quaternion.identity;
        }

        var okeyCg = okeyTas.GetComponent<CanvasGroup>();
        if (okeyCg != null)
        {
            okeyCg.blocksRaycasts = true;
            okeyCg.interactable = true;
            okeyCg.alpha = 1f;
        }

        Peri101KuralinaGoreSirala(hedefPer);
        TumAcilanPerleriHizala();
        return true;
    }

    bool SlotTaTasVarMi(Transform slot)
    {
        if (slot == null) return false;
        for (int i = 0; i < slot.childCount; i++)
        {
            var t = slot.GetChild(i).GetComponent<Tile>();
            if (t != null && !t.atildi) return true;
        }
        return false;
    }

    bool AyrilmisTasMi(Tile t)
    {
        if (t == null) return false;
        var rt = t.GetComponent<RectTransform>();
        if (rt != null && (Mathf.Abs(rt.anchoredPosition.y) > 25f || Mathf.Abs(rt.anchoredPosition.x) > 25f))
            return true;

        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.AyrilmisTasMi(t))
            return true;

        if (masa != null && masa.slotlar != null && masa.slotlar.Count > 0)
        {
            int idx = -1;
            for (int i = 0; i < masa.slotlar.Count; i++)
            {
                var s = masa.slotlar[i];
                if (s == null) continue;
                if (t.slotParent == s || t.transform.parent == s)
                {
                    idx = i;
                    break;
                }
            }

            if (idx >= 0)
            {
                int satir = idx / 15;
                int satirBas = satir * 15;
                int satirSon = Mathf.Min(masa.slotlar.Count - 1, satirBas + 14);

                bool solKomsuVar = (idx - 1 >= satirBas) && SlotTaTasVarMi(masa.slotlar[idx - 1]);
                bool sagKomsuVar = (idx + 1 <= satirSon) && SlotTaTasVarMi(masa.slotlar[idx + 1]);

                if (!solKomsuVar && !sagKomsuVar)
                    return true;
            }
        }

        return false;
    }

    void Peri101KuralinaGoreSirala(List<Tile> per)
    {
        if (per == null || per.Count < 2) return;
        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;

        var normal = per.Where(t => t != null && !PerDogrulayici.JokerMi(t, okeySayi, okeyRenk)).ToList();
        if (normal.Count > 0 && normal.All(t => t.sayi == normal[0].sayi)) return;

        per.Sort((a, b) =>
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            int aSayi = PerDogrulayici.JokerMi(a, okeySayi, okeyRenk) ? PerDogrulayici.JokerinPerdekiSayisi(per, okeySayi, okeyRenk) : a.sayi;
            int bSayi = PerDogrulayici.JokerMi(b, okeySayi, okeyRenk) ? PerDogrulayici.JokerinPerdekiSayisi(per, okeySayi, okeyRenk) : b.sayi;
            return aSayi.CompareTo(bSayi);
        });
    }

    public List<List<Tile>> AltPerleriUygula(List<List<Tile>> bulunanPerler)
    {
        if (bulunanPerler == null) return new List<List<Tile>>();
        if (!altPerBoyutunuSinirla) return bulunanPerler;

        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
        int limit = Mathf.Clamp(maksimumPerTasSayisi, 3, 5);

        var sonuc = new List<List<Tile>>();

        foreach (var per in bulunanPerler)
        {
            if (per == null || per.Count < 3) continue;
            Peri101KuralinaGoreSirala(per);

            if (per.Count == 6)
            {
                var ilkUclu = per.Take(3).ToList();
                var ikinciUclu = per.Skip(3).Take(3).ToList();
                int puanA, puanB;
                if (PerDogrulayici.SeriMi(ilkUclu, okeySayi, okeyRenk, out puanA) &&
                    PerDogrulayici.SeriMi(ikinciUclu, okeySayi, okeyRenk, out puanB))
                {
                    sonuc.Add(ilkUclu);
                    sonuc.Add(ikinciUclu);
                    continue;
                }
            }

            if (per.Count <= limit)
            {
                sonuc.Add(per);
                continue;
            }

            var ilkGrup = per.Take(limit).ToList();
            var kalanGrup = per.Skip(limit).ToList();
            int puan1, puan2;
            if (PerDogrulayici.SeriMi(ilkGrup, okeySayi, okeyRenk, out puan1))
            {
                sonuc.Add(ilkGrup);
                if (kalanGrup.Count >= 3 && kalanGrup.Count <= limit && PerDogrulayici.SeriMi(kalanGrup, okeySayi, okeyRenk, out puan2))
                    sonuc.Add(kalanGrup);
            }
            else
            {
                var sonGrup = per.Skip(per.Count - limit).ToList();
                if (PerDogrulayici.SeriMi(sonGrup, okeySayi, okeyRenk, out puan1))
                    sonuc.Add(sonGrup);
            }
        }
        return sonuc;
    }

    public int PerlerinToplamPuaniniHesapla(List<List<Tile>> perler)
    {
        if (perler == null || perler.Count == 0) return 0;
        int toplamPuan = 0;

        foreach (var per in perler)
        {
            if (per == null || per.Count < 3) continue;
            int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
            int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
            int puan;
            if (PerDogrulayici.SeriMi(per, okeySayi, okeyRenk, out puan))
            {
                toplamPuan += puan;
                continue;
            }

            var normalTaslar = per.Where(t => !TasOkeyMi(t)).ToList();
            if (normalTaslar.Count == 0) continue;

            bool ayniSayiPeri = normalTaslar.Select(TasGercekSayisi).Distinct().Count() == 1;
            if (ayniSayiPeri)
            {
                toplamPuan += TasGercekSayisi(normalTaslar[0]) * per.Count;
            }
            else
            {
                var sirali = normalTaslar.OrderBy(TasGercekSayisi).ToList();
                int okeySayisi = per.Count - normalTaslar.Count;
                int perPuani = sirali.Sum(TasGercekSayisi);
                int bosluk = 0;
                for (int i = 1; i < sirali.Count; i++)
                {
                    int fark = TasGercekSayisi(sirali[i]) - TasGercekSayisi(sirali[i - 1]) - 1;
                    for (int k = 1; k <= fark && bosluk < okeySayisi; k++)
                    {
                        perPuani += TasGercekSayisi(sirali[i - 1]) + k;
                        bosluk++;
                    }
                }
                int kalanOkey = okeySayisi - bosluk;
                int sonSayi = TasGercekSayisi(sirali[sirali.Count - 1]);
                int ilkSayi = TasGercekSayisi(sirali[0]);
                for (int k = 0; k < kalanOkey; k++)
                {
                    if (ilkSayi - 1 >= 1 && sonSayi == 13) { ilkSayi--; perPuani += ilkSayi; }
                    else if (sonSayi + 1 <= 13) { sonSayi++; perPuani += sonSayi; }
                    else if (ilkSayi - 1 >= 1) { ilkSayi--; perPuani += ilkSayi; }
                }
                toplamPuan += perPuani;
            }
        }
        return toplamPuan;
    }

    public void SeriAc()
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();

        if (SonTekGrupMu())
        {
            Debug.Log("Son tek grup kaldı; seri açma kilitli. Gruba dokunup tek taşı ayırarak devam et.");
            return;
        }

        if (!SeriAcilabilirMi(null, logYaz: true))
            return;

        AcilanAlaniHazirla();
        if (masa == null || acilanAlan == null) return;

        List<Tile> eldekiTaslar = masa.EldekiTaslariAl().Where(t => t != null && !t.atildi && !AyrilmisTasMi(t)).ToList();
        var perBulucu = FindAnyObjectByType<PerBulucu>();
        if (perBulucu == null) return;

        List<List<Tile>> yeniSeriPerler = AltPerleriUygula(perBulucu.PerleriBul(eldekiTaslar));
        if (yeniSeriPerler.Count == 0) return;

        int toplamPuan = PerlerinToplamPuaniniHesapla(yeniSeriPerler);
        if (!SeriAcilabilirMi(yeniSeriPerler, logYaz: true))
            return;

        foreach (var per in yeniSeriPerler)
        {
            Peri101KuralinaGoreSirala(per);
            foreach (var t in per) if (t != null) t.IslekIsaretiniGoster(false);
            acilanPerler.Add(per);
            if (GameRules.Instance != null) GameRules.Instance.PerGrubuKaydet(0, PerTuru.Seri, per, acilanAlan);
            if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.AcilanSeriGrubuKaydet(per);
        }

        if (!masa.elAcildiMi && KatlamaliAcmaKurali.Instance != null)
            KatlamaliAcmaKurali.Instance.SeriAcilisKaydet(toplamPuan);

        TumAcilanPerleriHizala();
        IslemeYoneticisi.Instance?.DisaridanIslekYenile();
        if (masa != null) masa.elAcildiMi = true;
        if (GameRules.Instance != null) GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[OYUNCU SERİ AÇTI] {yeniSeriPerler.Count} seri per açıldı ({toplamPuan} puan).");
    }

    IEnumerator TasiHavadaSuzdur(Tile tile, RectTransform rt, Vector2 baslangicPos, Vector2 hedefPos, Vector2 baslangicBoyut, Vector2 hedefBoyut, float gecikme)
    {
        if (gecikme > 0f) yield return new WaitForSeconds(gecikme);
        float sure = 0.22f, gecen = 0f;
        while (gecen < sure && rt != null && tile != null)
        {
            gecen += Time.deltaTime;
            float t = Mathf.Clamp01(gecen / sure);
            float yumusak = t * t * (3f - 2f * t);
            rt.anchoredPosition = Vector2.Lerp(baslangicPos, hedefPos, yumusak);
            rt.sizeDelta = Vector2.Lerp(baslangicBoyut, hedefBoyut, yumusak);
            rt.localScale = Vector3.one;
            yield return null;
        }
        if (rt != null) { rt.anchoredPosition = hedefPos; rt.sizeDelta = hedefBoyut; rt.localScale = Vector3.one; }
        if (tile != null) { tile.RengiGuncelle(); aktifSuzulmeler.Remove(tile); }
    }

    public void TumAcilanPerleriHizala()
    {
        acilanPerler.RemoveAll(p => p == null || p.Count == 0);
        if (acilanAlan == null) return;
        SabitOlculeriUygula();

        RectTransform alanRt = acilanAlan.GetComponent<RectTransform>();
        float alanGenislik = 1240f;
        float alanYukseklik = 780f;
        if (alanRt != null)
        {
            alanRt.anchoredPosition = new Vector2(acilanAlanXOfset, acilanAlanYOfset);
            alanRt.sizeDelta = new Vector2(alanGenislik, alanYukseklik);
            alanRt.localScale = Vector3.one;
        }
        if (acilanPerler.Count > 0) KarsiAtmaAlaniniSolaKaydir();
        Canvas.ForceUpdateCanvases();

        int satirSayisi = Mathf.Max(1, sutunBasinaSatir);
        int toplamSutun = Mathf.Max(1, Mathf.CeilToInt((float)acilanPerler.Count / satirSayisi));
        float aktifSutunAraligi = toplamSutun > 1 ? Mathf.Clamp(alanGenislik / toplamSutun, 195f, 300f) : sutunAraligiX;
        float baslangicSutunX = -(toplamSutun - 1) * aktifSutunAraligi * 0.5f;
        float aktifSatirAraligi = toplamSutun > 1 ? Mathf.Min(perAraligiY, -58f) : perAraligiY;
        float ustY = 305f;
        int yeniTasSirasi = 0;

        for (int perIndex = 0; perIndex < acilanPerler.Count; perIndex++)
        {
            var per = acilanPerler[perIndex];
            if (per == null || per.Count == 0) continue;
            Peri101KuralinaGoreSirala(per);

            int sutun = perIndex / satirSayisi;
            int satir = perIndex % satirSayisi;
            float maxPerGenislik = toplamSutun > 1 ? Mathf.Max(155f, aktifSutunAraligi - 28f) : 980f;
            float efektifAralik = per.Count > 1 ? Mathf.Min(tasAraligiX, maxPerGenislik / (per.Count - 1)) : tasAraligiX;
            float oran = Mathf.Clamp(efektifAralik / tasAraligiX, 0.72f, 1f);
            Vector2 hedefTasBoyutu = acilanTasBoyutu * oran;
            float sutunMerkezX = baslangicSutunX + sutun * aktifSutunAraligi;
            float baslangicX = sutunMerkezX - (per.Count - 1) * efektifAralik * 0.5f;
            float yPos = ustY + satir * aktifSatirAraligi;

            for (int i = 0; i < per.Count; i++)
            {
                Tile tile = per[i];
                if (tile == null) continue;
                RectTransform rt = tile.GetComponent<RectTransform>();
                bool yeniAcilanMi = !acilmisTaslar.Contains(tile);
                Vector3 baslangicDunyaPos = rt != null ? rt.position : Vector3.zero;
                Vector2 baslangicBoyut = rt != null ? rt.sizeDelta : hedefTasBoyutu;

                tile.gameObject.SetActive(true); tile.enabled = true;
                tile.transform.SetParent(acilanAlan, false); tile.transform.SetAsLastSibling();
                tile.slotParent = null; tile.atildi = false; tile.tersDonmusMu = false;

                var kapali = tile.GetComponent<OkeyKapali>();
                if (kapali != null) Destroy(kapali);

                tile.RengiGuncelle();
                var img = tile.GetComponent<Image>();
                if (img != null && !tile.sahteOkeyMi) img.color = Color.white;

                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
                    Vector2 hedefPos = new Vector2(baslangicX + i * efektifAralik, yPos);

                    if (yeniAcilanMi && gameObject.activeInHierarchy)
                    {
                        acilmisTaslar.Add(tile);
                        rt.position = baslangicDunyaPos;
                        Vector2 baslangicLocalPos = rt.anchoredPosition;
                        rt.sizeDelta = baslangicBoyut;
                        if (aktifSuzulmeler.TryGetValue(tile, out Coroutine eski) && eski != null) StopCoroutine(eski);
                        float gecikme = yeniTasSirasi * 0.02f; yeniTasSirasi++;
                        aktifSuzulmeler[tile] = StartCoroutine(TasiHavadaSuzdur(tile, rt, baslangicLocalPos, hedefPos, baslangicBoyut, hedefTasBoyutu, gecikme));
                    }
                    else if (!aktifSuzulmeler.ContainsKey(tile))
                    {
                        acilmisTaslar.Add(tile); rt.sizeDelta = hedefTasBoyutu; rt.anchoredPosition = hedefPos;
                    }
                }

                var cg = tile.GetComponent<CanvasGroup>();
                if (cg != null) { cg.blocksRaycasts = acilanTaslariSerbestSurukle; cg.interactable = acilanTaslariSerbestSurukle; cg.alpha = 1f; }
                if (img != null) img.raycastTarget = acilanTaslariSerbestSurukle;
            }
        }
    }
}