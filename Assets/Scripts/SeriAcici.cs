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
    public Vector2 acilanTasBoyutu = new Vector2(42f, 54f);
    public float tasAraligiX = 43f;
    public float perAraligiY = -65f;
    public float sutunAraligiX = 285f;
    public int sutunBasinaSatir = 11;

    [Header("Serbest Sürükleme")]
    public bool acilanTaslariSerbestSurukle = true;

    [Header("101 Okey Açılış Per Sınırı (En Fazla 5 Taş)")]
    public bool altPerBoyutunuSinirla = true;
    [Range(3, 5)] public int maksimumPerTasSayisi = 5;

    [Header("Karşı Atma Alanı Kaydırma")]
    public float karsiAtmaSolaKaymaMiktari = 180f;

    [Header("101 Okey Puan Kuralı")]
    public int minimumAcilisPuani = 101;

    public List<List<Tile>> acilanPerler = new List<List<Tile>>();

    MasaYoneticisi masa;
    RectTransform karsiAtilanRect;
    Vector2 karsiAtilanBaslangicPos;
    bool karsiAtilanKaydedildi = false;

    readonly HashSet<Tile> acilmisTaslar = new HashSet<Tile>();
    readonly Dictionary<Tile, Coroutine> aktifSuzulmeler = new Dictionary<Tile, Coroutine>();

    void Awake()
    {
        Instance = this;
        masa = FindObjectOfType<MasaYoneticisi>();
        SabitOlculeriUygula();
        AcilanAlaniHazirla();
    }

    void SabitOlculeriUygula()
    {
        acilanTasBoyutu = new Vector2(42f, 54f);
        tasAraligiX = 43f;
        perAraligiY = -65f;
        sutunAraligiX = 285f;
        sutunBasinaSatir = 11;
        minimumAcilisPuani = 101;
        altPerBoyutunuSinirla = true;
        maksimumPerTasSayisi = 5;
    }

    void AcilanAlaniHazirla()
    {
        if (acilanAlan != null) return;

        var mevcut = GameObject.Find("AcilanSeriAlani");
        if (mevcut != null)
        {
            acilanAlan = mevcut.transform;
            return;
        }

        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        var go = new GameObject("AcilanSeriAlani", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-590f, 115f);
        rt.sizeDelta = new Vector2(860f, 680f);
        acilanAlan = go.transform;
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
        {
            karsiAtilanRect.SetParent(acilanAlan.parent, true);
        }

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
                seriRt.anchoredPosition = new Vector2(-590f, 115f);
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

    // 101 Kuralı: Seri açılışında bir per en fazla 5 taş olabilir (6+ taş varsa ilk 5'i açılır, kalanı sonradan işlenir)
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

            if (per.Count <= limit)
            {
                sonuc.Add(per);
                continue;
            }

            // Örneğin 8-10 taşlık çok uzun bir seri varsa (1-2-3-4-5 + 6-7-8), iki ayrı geçerli per olarak bölebilir
            var ilkGrup = per.Take(limit).ToList();
            var kalanGrup = per.Skip(limit).ToList();

            int puan1, puan2;
            if (PerDogrulayici.SeriMi(ilkGrup, okeySayi, okeyRenk, out puan1))
            {
                sonuc.Add(ilkGrup);
                if (kalanGrup.Count >= 3 && kalanGrup.Count <= limit && PerDogrulayici.SeriMi(kalanGrup, okeySayi, okeyRenk, out puan2))
                {
                    sonuc.Add(kalanGrup);
                }
            }
            else
            {
                // Okey sınırda kaldıysa sondan 5 taş dene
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
                int sayi = TasGercekSayisi(normalTaslar[0]);
                toplamPuan += sayi * per.Count;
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
                    if (ilkSayi - 1 >= 1 && sonSayi == 13)
                    {
                        ilkSayi--;
                        perPuani += ilkSayi;
                    }
                    else if (sonSayi + 1 <= 13)
                    {
                        sonSayi++;
                        perPuani += sonSayi;
                    }
                    else if (ilkSayi - 1 >= 1)
                    {
                        ilkSayi--;
                        perPuani += ilkSayi;
                    }
                }

                toplamPuan += perPuani;
            }
        }

        return toplamPuan;
    }

    public void SeriAc()
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindObjectOfType<MasaYoneticisi>();

        int eldekiSayi = masa != null ? masa.EldekiTaslariAl().Count : -1;
        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : -1;
        bool gameRulesCekti = GameRules.Instance != null && GameRules.Instance.oyuncuTasCekti;
        bool masaCekti = masa != null && masa.oyuncuTasCektiMi;

        if (gameRulesCekti && masa != null && !masa.oyuncuTasCektiMi)
        {
            masa.oyuncuTasCektiMi = true;
            masaCekti = true;
        }
        else if (masaCekti && GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti)
        {
            GameRules.Instance.oyuncuTasCekti = true;
            gameRulesCekti = true;
        }

        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            Debug.Log($"Sıra sende değil! Şu anki sıra: {aktifSira}");
            return;
        }

        if (!gameRulesCekti && !masaCekti)
        {
            Debug.LogWarning("Taş çekmeden seri açamazsın! Önce desteden veya yandan taş çek.");
            return;
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.ciftAcildiMi)
        {
            Debug.LogWarning("Bu elde çift açtığın için seri açamazsın!");
            return;
        }

        if ((masa == null || !masa.elAcildiMi) && eldekiSayi < 22)
        {
            Debug.LogWarning($"Seri açmak için elinde en az 22 taş olmalı (şu an {eldekiSayi} taş var).");
            return;
        }

        AcilanAlaniHazirla();
        if (masa == null || acilanAlan == null) return;

        List<Tile> eldekiTaslar = masa.EldekiTaslariAl()
            .Where(t => t != null && !t.atildi)
            .ToList();

        var perBulucu = FindObjectOfType<PerBulucu>();
        if (perBulucu == null)
        {
            Debug.LogError("Sahnede PerBulucu bulunamadı!");
            return;
        }

        List<List<Tile>> bulunanPerler = perBulucu.PerleriBul(eldekiTaslar);
        List<List<Tile>> yeniSeriPerler = AltPerleriUygula(bulunanPerler);

        if (yeniSeriPerler.Count == 0)
        {
            Debug.Log("Açılacak geçerli bir seri per bulunamadı!");
            return;
        }

        int toplamPuan = PerlerinToplamPuaniniHesapla(yeniSeriPerler);
        if (!masa.elAcildiMi && toplamPuan < minimumAcilisPuani)
        {
            Debug.LogWarning($"Seri açmak için en az {minimumAcilisPuani} puan gerekli! Şu anki perlerin toplamı: {toplamPuan} puan.");
            return;
        }

        int acilanToplamTas = 0;

        foreach (var per in yeniSeriPerler)
        {
            Peri101KuralinaGoreSirala(per);
            acilanPerler.Add(per);
            acilanToplamTas += per.Count;

            if (GameRules.Instance != null)
            {
                GameRules.Instance.PerGrubuKaydet(0, PerTuru.Seri, per, acilanAlan);
            }
            if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.AcilanSeriGrubuKaydet(per);
        }

        TumAcilanPerleriHizala();

        if (masa != null) masa.elAcildiMi = true;

        Debug.Log($"[SERİ AÇ] {yeniSeriPerler.Count} yeni per açıldı ({toplamPuan} puan, {acilanToplamTas} taş). Toplam açık per: {acilanPerler.Count}");
    }

    IEnumerator TasiHavadaSuzdur(Tile tile, RectTransform rt, Vector2 baslangicPos, Vector2 hedefPos, Vector2 baslangicBoyut, Vector2 hedefBoyut, float gecikme)
    {
        if (gecikme > 0f)
            yield return new WaitForSeconds(gecikme);

        float sure = 0.42f;
        float gecen = 0f;

        while (gecen < sure && rt != null && tile != null)
        {
            gecen += Time.deltaTime;
            float t = Mathf.Clamp01(gecen / sure);
            float yumusak = t * t * (3f - 2f * t);

            rt.anchoredPosition = Vector2.Lerp(baslangicPos, hedefPos, yumusak);
            rt.sizeDelta = Vector2.Lerp(baslangicBoyut, hedefBoyut, yumusak);

            float havalanma = Mathf.Sin(t * Mathf.PI) * 0.14f;
            rt.localScale = Vector3.one * (1f + havalanma);

            yield return null;
        }

        if (rt != null)
        {
            rt.anchoredPosition = hedefPos;
            rt.sizeDelta = hedefBoyut;
            rt.localScale = Vector3.one;
        }

        if (tile != null)
            aktifSuzulmeler.Remove(tile);
    }

    public void TumAcilanPerleriHizala()
    {
        acilanPerler.RemoveAll(p => p == null || p.Count == 0);
        if (acilanAlan == null) return;
        SabitOlculeriUygula();

        RectTransform alanRt = acilanAlan.GetComponent<RectTransform>();
        if (alanRt != null)
        {
            alanRt.anchoredPosition = new Vector2(-590f, 115f);
            alanRt.sizeDelta = new Vector2(860f, 680f);
            alanRt.localScale = Vector3.one;
        }

        if (acilanPerler.Count > 0)
        {
            KarsiAtmaAlaniniSolaKaydir();
        }

        int toplamSutun = Mathf.Max(1, Mathf.CeilToInt((float)acilanPerler.Count / sutunBasinaSatir));
        // İki sütun oluştuğunda uzun perlerin yan sütuna taşmaması için sütun aralığını geniş tut
        float aktifSutunAraligi = toplamSutun > 1 ? 395f : sutunAraligiX;
        float baslangicSutunX = -(toplamSutun - 1) * aktifSutunAraligi * 0.5f;
        int yeniTasSirasi = 0;

        for (int perIndex = 0; perIndex < acilanPerler.Count; perIndex++)
        {
            var per = acilanPerler[perIndex];
            if (per == null || per.Count == 0) continue;

            Peri101KuralinaGoreSirala(per);

            int sutun = perIndex / sutunBasinaSatir;
            int satir = perIndex % sutunBasinaSatir;

            // Per işleme ile 7-13 taşa kadar uzadığında taşların üst üste binmemesi için genişliği dinamik ayarla
            float maxPerGenislik = toplamSutun > 1 ? 345f : 680f;
            float efektifAralik = per.Count > 1
                ? Mathf.Min(tasAraligiX, maxPerGenislik / (per.Count - 1))
                : tasAraligiX;
            float oran = Mathf.Clamp(efektifAralik / tasAraligiX, 0.72f, 1f);
            Vector2 hedefTasBoyutu = acilanTasBoyutu * oran;

            float sutunMerkezX = baslangicSutunX + sutun * aktifSutunAraligi;
            float baslangicX = sutunMerkezX - (per.Count - 1) * efektifAralik * 0.5f;
            float yPos = 310f + satir * perAraligiY;

            for (int i = 0; i < per.Count; i++)
            {
                Tile tile = per[i];
                if (tile == null) continue;

                RectTransform rt = tile.GetComponent<RectTransform>();
                bool yeniAcilanMi = !acilmisTaslar.Contains(tile);
                Vector3 baslangicDunyaPos = rt != null ? rt.position : Vector3.zero;
                Vector2 baslangicBoyut = rt != null ? rt.sizeDelta : hedefTasBoyutu;

                tile.gameObject.SetActive(true);
                tile.enabled = true;
                tile.transform.SetParent(acilanAlan, false);
                tile.transform.SetAsLastSibling();
                tile.slotParent = null;
                tile.atildi = false;
                tile.tersDonmusMu = false;

                var kapali = tile.GetComponent<OkeyKapali>();
                if (kapali != null) Destroy(kapali);

                var yazi = tile.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (yazi != null)
                {
                    yazi.gameObject.SetActive(true);
                    yazi.enabled = true;
                }

                var img = tile.GetComponent<Image>();
                if (img != null) img.enabled = true;

                tile.RengiGuncelle();
                if (img != null && !tile.sahteOkeyMi)
                {
                    img.color = Color.white;
                }

                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.localScale = Vector3.one;
                    rt.localRotation = Quaternion.identity;
                    rt.localEulerAngles = Vector3.zero;

                    float hedefX = baslangicX + i * efektifAralik;
                    float hedefY = Mathf.Clamp(yPos, -320f, 320f);
                    Vector2 hedefPos = new Vector2(hedefX, hedefY);

                    if (yeniAcilanMi && gameObject.activeInHierarchy)
                    {
                        acilmisTaslar.Add(tile);
                        rt.position = baslangicDunyaPos;
                        Vector2 baslangicLocalPos = rt.anchoredPosition;
                        rt.sizeDelta = baslangicBoyut;

                        if (aktifSuzulmeler.TryGetValue(tile, out Coroutine eski) && eski != null)
                            StopCoroutine(eski);

                        float gecikme = yeniTasSirasi * 0.03f;
                        yeniTasSirasi++;
                        aktifSuzulmeler[tile] = StartCoroutine(TasiHavadaSuzdur(tile, rt, baslangicLocalPos, hedefPos, baslangicBoyut, hedefTasBoyutu, gecikme));
                    }
                    else if (!aktifSuzulmeler.ContainsKey(tile))
                    {
                        acilmisTaslar.Add(tile);
                        rt.sizeDelta = hedefTasBoyutu;
                        rt.anchoredPosition = hedefPos;
                    }
                }

                var cg = tile.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.blocksRaycasts = acilanTaslariSerbestSurukle;
                    cg.interactable = acilanTaslariSerbestSurukle;
                    cg.alpha = 1f;
                }

                if (img != null) img.raycastTarget = acilanTaslariSerbestSurukle;
            }
        }
    }
}