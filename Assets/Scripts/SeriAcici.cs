using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SeriAcici : MonoBehaviour
{
    public static SeriAcici Instance { get; private set; }

    [Header("Alan Ayarları")]
    public Transform acilanAlan;
    public Vector2 acilanTasBoyutu = new Vector2(64f, 84f);
    public float tasAraligiX = 68f;
    public float perAraligiY = -98f;
    public float sutunAraligiX = 430f;
    public int sutunBasinaSatir = 4;

    // Masada açık olan tüm perleri saklar (SERİ İŞLE ve BOTLAR için)
    public List<List<Tile>> acilanPerler = new List<List<Tile>>();

    MasaYoneticisi masa;

    void Awake()
    {
        Instance = this;
        masa = FindObjectOfType<MasaYoneticisi>();
        AcilanAlaniHazirla();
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
        rt.anchoredPosition = new Vector2(-480f, 60f);
        rt.sizeDelta = new Vector2(760f, 440f);
        acilanAlan = go.transform;
    }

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

        // Eğer oyuncu bu elde zaten ÇİFT açtıysa kural gereği seri açamaz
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

        int acilanToplamTas = 0;

        foreach (var per in yeniSeriPerler)
        {
            acilanPerler.Add(per);
            acilanToplamTas += per.Count;
        }

        // Tüm açık perleri üst üste binmeyecek şekilde yeniden yerleştir
        TumAcilanPerleriHizala();

        if (masa != null) masa.elAcildiMi = true;

        if (AcmaEkraniYoneticisi.Instance != null)
        {
            AcmaEkraniYoneticisi.Instance.acilanSeriAlani = acilanAlan;
            AcmaEkraniYoneticisi.Instance.AcmaAnimasyonunuBaslat(acilanAlan, new Vector2(-480f, 60f));
        }

        Debug.Log($"[SERİ AÇ] {yeniSeriPerler.Count} yeni per açıldı ({acilanToplamTas} taş). Toplam açık per: {acilanPerler.Count}");
    }

    // Masadaki tüm açık perleri 3 sütunlu (4 satırlık) düzenli ızgaraya oturtur
    public void TumAcilanPerleriHizala()
    {
        if (acilanAlan == null) return;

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
            float yPos = 150f + satir * perAraligiY;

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