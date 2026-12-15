using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CiftAcici : MonoBehaviour
{
    public static CiftAcici Instance { get; private set; }

    [Header("Alan Ayarları (Sağ Taraf)")]
    public Transform acilanCiftAlani;
    public Vector2 acilanTasBoyutu = new Vector2(42f, 54f);
    public float tasAraligiX = 43f;
    public float ciftAraligiY = -58f;
    public float sutunAraligiX = 135f;
    public int sutunBasinaSatir = 11;

    [Header("101 Okey Çift Kuralı")]
    public int minimumCiftSayisi = 5;
    public bool acilanTaslariSerbestSurukle = true;

    // Masada açık olan tüm çiftleri tutar (ÇİFT İŞLE ve BOTLAR için)
    public List<List<Tile>> acilanCiftler = new List<List<Tile>>();
    public bool ciftAcildiMi = false;

    MasaYoneticisi masa;

    void Awake()
    {
        Instance = this;
        masa = FindObjectOfType<MasaYoneticisi>();
        SabitOlculeriUygula();
        AcilanCiftAlaniniHazirla();
    }

    void SabitOlculeriUygula()
    {
        acilanTasBoyutu = new Vector2(42f, 54f);
        tasAraligiX = 43f;
        ciftAraligiY = -58f;
        sutunAraligiX = 135f;
        sutunBasinaSatir = 11;
    }

    void AcilanCiftAlaniniHazirla()
    {
        if (acilanCiftAlani != null) return;

        var mevcut = GameObject.Find("AcilanCiftAlani");
        if (mevcut != null)
        {
            acilanCiftAlani = mevcut.transform;
            return;
        }

        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        var go = new GameObject("AcilanCiftAlani", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(560f, 115f);
        rt.sizeDelta = new Vector2(760f, 680f);
        acilanCiftAlani = go.transform;
    }

    public void CiftAc()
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
            Debug.LogWarning("Taş çekmeden çift açamazsın! Önce desteden veya yandan taş çek.");
            return;
        }

        if (!ciftAcildiMi && masa != null && masa.elAcildiMi)
        {
            Debug.LogWarning("Bu elde seri açtığın için çift açamazsın!");
            return;
        }

        if (!ciftAcildiMi && (masa == null || !masa.elAcildiMi) && eldekiSayi < 22)
        {
            Debug.LogWarning($"Çift açmak için elinde en az 22 taş olmalı (şu an {eldekiSayi} taş var).");
            return;
        }

        AcilanCiftAlaniniHazirla();
        if (masa == null || acilanCiftAlani == null) return;

        List<Tile> eldekiTaslar = masa.EldekiTaslariAl()
            .Where(t => t != null && !t.atildi)
            .ToList();

        var ciftBulucu = FindObjectOfType<CiftBulucu>();
        if (ciftBulucu == null)
        {
            Debug.LogError("Sahnede CiftBulucu bulunamadı!");
            return;
        }

        List<List<Tile>> bulunanCiftler = ciftBulucu.CiftleriBul(eldekiTaslar);

        if (!ciftAcildiMi && bulunanCiftler.Count < minimumCiftSayisi)
        {
            Debug.LogWarning($"Çift açmak için en az {minimumCiftSayisi} çiftin olmalı (şu an {bulunanCiftler.Count} çift var)!");
            return;
        }

        if (bulunanCiftler.Count == 0)
        {
            Debug.Log("Açılacak geçerli çift bulunamadı!");
            return;
        }

        int acilanToplamTas = 0;
        foreach (var cift in bulunanCiftler)
        {
            acilanCiftler.Add(cift);
            acilanToplamTas += cift.Count;

            if (GameRules.Instance != null)
            {
                GameRules.Instance.PerGrubuKaydet(0, PerTuru.Cift, cift, acilanCiftAlani);
            }
            if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.AcilanCiftGrubuKaydet(cift);
        }

        TumAcilanCiftleriHizala();

        ciftAcildiMi = true;
        if (masa != null) masa.elAcildiMi = true;

        if (AcmaEkraniYoneticisi.Instance != null)
        {
            AcmaEkraniYoneticisi.Instance.AcmaAnimasyonunuBaslat(acilanCiftAlani, new Vector2(560f, 115f));
        }

        Debug.Log($"[ÇİFT AÇ] {bulunanCiftler.Count} çift açıldı ({acilanToplamTas} taş). Toplam açık çift: {acilanCiftler.Count}");
    }

    public void TumAcilanCiftleriHizala()
    {
        if (acilanCiftAlani == null) return;
        SabitOlculeriUygula();

        if (acilanCiftler.Count > 0)
        {
            var karsiAtilan = GameObject.Find("KarsiAtilanAlani");
            if (karsiAtilan != null)
            {
                var kRt = karsiAtilan.GetComponent<RectTransform>();
                if (kRt != null && kRt.anchoredPosition.y < 520f)
                    kRt.anchoredPosition = new Vector2(kRt.anchoredPosition.x, 540f);
            }
        }

        RectTransform alanRt = acilanCiftAlani.GetComponent<RectTransform>();
        if (alanRt != null)
        {
            alanRt.anchoredPosition = new Vector2(560f, 115f);
            alanRt.localScale = Vector3.one;
        }

        int toplamSutun = Mathf.Max(1, Mathf.CeilToInt((float)acilanCiftler.Count / sutunBasinaSatir));
        float baslangicSutunX = -(toplamSutun - 1) * sutunAraligiX * 0.5f;

        for (int ciftIndex = 0; ciftIndex < acilanCiftler.Count; ciftIndex++)
        {
            var cift = acilanCiftler[ciftIndex];
            if (cift == null || cift.Count == 0) continue;

            int sutun = ciftIndex / sutunBasinaSatir;
            int satir = ciftIndex % sutunBasinaSatir;

            float sutunMerkezX = baslangicSutunX + sutun * sutunAraligiX;
            float baslangicX = sutunMerkezX - (cift.Count - 1) * tasAraligiX * 0.5f;
            float yPos = 310f + satir * ciftAraligiY;

            for (int i = 0; i < cift.Count; i++)
            {
                Tile tile = cift[i];
                if (tile == null) continue;

                tile.enabled = true;
                tile.transform.SetParent(acilanCiftAlani, false);
                tile.slotParent = null;
                tile.atildi = false;
                tile.RengiGuncelle();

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
                    cg.blocksRaycasts = acilanTaslariSerbestSurukle;
                    cg.interactable = acilanTaslariSerbestSurukle;
                    cg.alpha = 1f;
                }

                var img = tile.GetComponent<Image>();
                if (img != null) img.raycastTarget = acilanTaslariSerbestSurukle;
            }
        }
    }
}