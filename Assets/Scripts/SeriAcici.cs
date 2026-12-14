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
    public float perAraligiY = -58f;
    public float sutunAraligiX = 285f;
    public int sutunBasinaSatir = 11;

    [Header("101 Okey Puan Kuralı")]
    public int minimumAcilisPuani = 101;

    // Masada açık olan tüm perleri saklar (SERİ İŞLE ve BOTLAR için)
    public List<List<Tile>> acilanPerler = new List<List<Tile>>();

    MasaYoneticisi masa;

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
        perAraligiY = -58f;
        sutunAraligiX = 285f;
        sutunBasinaSatir = 11;
        minimumAcilisPuani = 101;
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
        rt.sizeDelta = new Vector2(760f, 680f);
        acilanAlan = go.transform;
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
        if (TasSahteOkeyMi(t)) return false; // Sahte Okey joker değildir!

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

    // Perlerin toplam 101 Okey puanını Okey ve Sahte Okey dahil doğru hesaplar
    public int PerlerinToplamPuaniniHesapla(List<List<Tile>> perler)
    {
        if (perler == null || perler.Count == 0) return 0;
        int toplamPuan = 0;

        foreach (var per in perler)
        {
            if (per == null || per.Count < 3) continue;

            var normalTaslar = per.Where(t => !TasOkeyMi(t)).ToList();
            if (normalTaslar.Count == 0) continue;

            // Aynı sayı farklı renk per mi? (ör: 12-12-12)
            bool ayniSayiPeri = normalTaslar.Select(TasGercekSayisi).Distinct().Count() == 1;
            if (ayniSayiPeri)
            {
                int sayi = TasGercekSayisi(normalTaslar[0]);
                toplamPuan += sayi * per.Count;
            }
            else
            {
                // Ardışık aynı renk seri per (ör: 10-11-Okey -> 10+11+12)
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
                    if (sonSayi + 1 <= 13)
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

        List<List<Tile>> yeniSeriPerler = perBulucu.PerleriBul(eldekiTaslar);

        if (yeniSeriPerler.Count == 0)
        {
            Debug.Log("Açılacak geçerli bir seri per bulunamadı!");
            return;
        }

        // İlk açılışta 101 puan barajı kontrolü!
        int toplamPuan = PerlerinToplamPuaniniHesapla(yeniSeriPerler);
        if (!masa.elAcildiMi && toplamPuan < minimumAcilisPuani)
        {
            Debug.LogWarning($"Seri açmak için en az {minimumAcilisPuani} puan gerekli! Şu anki perlerin toplamı: {toplamPuan} puan.");
            return;
        }

        int acilanToplamTas = 0;

        foreach (var per in yeniSeriPerler)
        {
            acilanPerler.Add(per);
            acilanToplamTas += per.Count;
        }

        TumAcilanPerleriHizala();

        if (masa != null) masa.elAcildiMi = true;

        if (AcmaEkraniYoneticisi.Instance != null)
        {
            AcmaEkraniYoneticisi.Instance.acilanSeriAlani = acilanAlan;
            AcmaEkraniYoneticisi.Instance.AcmaAnimasyonunuBaslat(acilanAlan, new Vector2(-590f, 115f));
        }

        Debug.Log($"[SERİ AÇ] {yeniSeriPerler.Count} yeni per açıldı ({toplamPuan} puan, {acilanToplamTas} taş). Toplam açık per: {acilanPerler.Count}");
    }

    public void TumAcilanPerleriHizala()
    {
        if (acilanAlan == null) return;
        SabitOlculeriUygula();

        // Masada taş açıldıysa KarsiAtilanAlani'nı biraz yukarı kaydır ki üstte yer açılsın
        if (acilanPerler.Count > 0)
        {
            var karsiAtilan = GameObject.Find("KarsiAtilanAlani");
            if (karsiAtilan != null)
            {
                var kRt = karsiAtilan.GetComponent<RectTransform>();
                if (kRt != null && kRt.anchoredPosition.y < 520f)
                    kRt.anchoredPosition = new Vector2(kRt.anchoredPosition.x, 540f);
            }
        }

        RectTransform alanRt = acilanAlan.GetComponent<RectTransform>();
        if (alanRt != null)
        {
            alanRt.anchoredPosition = new Vector2(-590f, 115f);
            alanRt.localScale = Vector3.one;
        }

        int toplamSutun = Mathf.Max(1, Mathf.CeilToInt((float)acilanPerler.Count / sutunBasinaSatir));
        float baslangicSutunX = -(toplamSutun - 1) * sutunAraligiX * 0.5f;

        for (int perIndex = 0; perIndex < acilanPerler.Count; perIndex++)
        {
            var per = acilanPerler[perIndex];
            if (per == null || per.Count == 0) continue;

            int sutun = perIndex / sutunBasinaSatir;
            int satir = perIndex % sutunBasinaSatir;

            float sutunMerkezX = baslangicSutunX + sutun * sutunAraligiX;
            float baslangicX = sutunMerkezX - (per.Count - 1) * tasAraligiX * 0.5f;
            float yPos = 310f + satir * perAraligiY;

            for (int i = 0; i < per.Count; i++)
            {
                Tile tile = per[i];
                if (tile == null) continue;

                tile.transform.SetParent(acilanAlan, false);
                tile.slotParent = null;
                tile.atildi = false;

                RectTransform rt = tile.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = acilanTasBoyutu;
                    rt.anchoredPosition = new Vector2(baslangicX + i * tasAraligiX, yPos);
                    rt.localScale = Vector3.one;
                    rt.localRotation = Quaternion.identity;
                    rt.localEulerAngles = Vector3.zero;
                }

                var cg = tile.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                    cg.alpha = 1f;
                }

                var img = tile.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
            }
        }
    }
}