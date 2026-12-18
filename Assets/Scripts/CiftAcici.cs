using System.Collections;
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

    public List<List<Tile>> acilanCiftler = new List<List<Tile>>();
    public bool ciftAcildiMi = false;

    MasaYoneticisi masa;

    readonly HashSet<Tile> acilmisTaslar = new HashSet<Tile>();
    readonly Dictionary<Tile, Coroutine> aktifSuzulmeler = new Dictionary<Tile, Coroutine>();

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

    public bool TasGercekOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        int okeySayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeySayi : 0;
        int okeyRenk = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.okeyRenk : -1;
        return t.okeyMi || (t.sayi == okeySayi && t.renk == okeyRenk);
    }

    // Istakada okey yanındaki taşın çift sayılabilmesi için kontrol (açık çiftlere eklemez)
    public bool IstakadaCiftSayilirMi(Tile tasA, Tile tasB)
    {
        if (tasA == null || tasB == null || tasA == tasB) return false;
        if (TasGercekOkeyMi(tasA) || TasGercekOkeyMi(tasB)) return true;
        return tasA.sayi == tasB.sayi && tasA.renk == tasB.renk;
    }

    public bool ElleCiftIsle(Tile gelenTas, Vector2 ekranPozisyonu, Camera kam)
    {
        if (gelenTas == null) return false;
        acilanCiftler.RemoveAll(c => c == null || c.Count == 0);
        if (acilanCiftAlani == null || acilanCiftler.Count == 0) return false;

        // Sadece gerçekten açılmış (AcilanCiftAlani altında duran) bir çiftin üzerine bırakıldıysa çalışsın
        List<Tile> hedefCift = null;
        float enKisaMesafe = 110f;

        foreach (var cift in acilanCiftler)
        {
            if (cift == null || cift.Count == 0) continue;
            bool acilmisCiftMi = cift.Any(t => t != null && t.transform.parent == acilanCiftAlani);
            if (!acilmisCiftMi) continue;

            foreach (var ciftTasi in cift)
            {
                if (ciftTasi == null || ciftTasi == gelenTas) continue;
                var rt = ciftTasi.GetComponent<RectTransform>();
                if (rt == null) continue;

                Vector2 tasEkranPos = RectTransformUtility.WorldToScreenPoint(kam, rt.position);
                float mesafe = Vector2.Distance(ekranPozisyonu, tasEkranPos);
                if (mesafe < enKisaMesafe)
                {
                    enKisaMesafe = mesafe;
                    hedefCift = cift;
                }
            }
        }

        if (hedefCift == null) return false;

        if (CiftTasIsleVeOkeyAl(gelenTas, hedefCift, 0))
            return true;

        bool hedefeOkeyVar = hedefCift.Any(TasGercekOkeyMi);
        var normalTas = hedefCift.FirstOrDefault(t => t != null && !TasGercekOkeyMi(t));

        bool eslesiyorMu = TasGercekOkeyMi(gelenTas)
            || hedefeOkeyVar
            || (normalTas != null && gelenTas.sayi == normalTas.sayi && gelenTas.renk == normalTas.renk);

        if (!eslesiyorMu) return false;

        if (!hedefCift.Contains(gelenTas))
            hedefCift.Add(gelenTas);

        gelenTas.atildi = false;
        gelenTas.slotParent = null;
        gelenTas.transform.SetParent(acilanCiftAlani, false);
        gelenTas.RengiGuncelle();

        if (GameRules.Instance != null)
            GameRules.Instance.MasadakiCiftGrubunuGuncelle(hedefCift);

        TumAcilanCiftleriHizala();
        Debug.Log($"[ELLE ÇİFT İŞLE] ({gelenTas.sayi},{gelenTas.renk}) açılan çifte işlendi.");
        return true;
    }

    bool CiftteOkeyVarMi(List<Tile> cift, out Tile okeyTas, out int temsilSayi, out int temsilRenk)
    {
        okeyTas = null;
        temsilSayi = -1;
        temsilRenk = -1;
        if (cift == null || cift.Count < 2) return false;

        var okeyler = cift.Where(t => t != null && TasGercekOkeyMi(t)).ToList();
        var normalTaslar = cift.Where(t => t != null && !TasGercekOkeyMi(t)).ToList();

        if (okeyler.Count == 0 || normalTaslar.Count == 0) return false;

        okeyTas = okeyler[0];
        temsilSayi = normalTaslar[0].sayi;
        temsilRenk = normalTaslar[0].renk;
        return true;
    }

    public bool CiftTasIsleVeOkeyAl(Tile gelenTas, List<Tile> hedefCift, int oyuncuIndex = 0)
    {
        if (gelenTas == null || hedefCift == null || hedefCift.Count < 2) return false;
        if (oyuncuIndex != 0) return false;
        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi()) return false;

        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindObjectOfType<MasaYoneticisi>();
        if (masa == null) return false;

        if (!CiftteOkeyVarMi(hedefCift, out Tile okeyTas, out int temsilSayi, out int temsilRenk))
            return false;

        if (gelenTas == okeyTas) return false;
        if (gelenTas.sayi != temsilSayi || gelenTas.renk != temsilRenk) return false;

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
        if (hedefSlot == null)
        {
            Debug.LogWarning("Okeyi geri almak için ıstakada boş slot yok!");
            return false;
        }

        // Okeyi çift grubundan çıkarıp yerine gelen taşı koy
        hedefCift.RemoveAll(t => t == null || t == okeyTas);
        if (!hedefCift.Contains(gelenTas))
            hedefCift.Add(gelenTas);

        gelenTas.atildi = false;
        gelenTas.slotParent = null;
        gelenTas.transform.SetParent(acilanCiftAlani, false);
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

        if (GameRules.Instance != null)
        {
            GameRules.Instance.MasadakiCiftGrubunuGuncelle(hedefCift);
        }

        TumAcilanCiftleriHizala();
        Debug.Log($"[ÇİFT İŞLE + OKEY AL] ({gelenTas.sayi},{gelenTas.renk}) çifte işlendi, okey ıstakaya alındı!");
        return true;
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

        Debug.Log($"[ÇİFT AÇ] {bulunanCiftler.Count} çift açıldı ({acilanToplamTas} taş). Toplam açık çift: {acilanCiftler.Count}");
    }

    IEnumerator TasiHavadaSuzdur(Tile tile, RectTransform rt, Vector2 baslangicPos, Vector2 hedefPos, Vector2 baslangicBoyut, float gecikme)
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
            rt.sizeDelta = Vector2.Lerp(baslangicBoyut, acilanTasBoyutu, yumusak);

            // Havada hafif yükselerek süzülme efekti
            float havalanma = Mathf.Sin(t * Mathf.PI) * 0.14f;
            rt.localScale = Vector3.one * (1f + havalanma);

            yield return null;
        }

        if (rt != null)
        {
            rt.anchoredPosition = hedefPos;
            rt.sizeDelta = acilanTasBoyutu;
            rt.localScale = Vector3.one;
        }

        if (tile != null)
        {
            tile.RengiGuncelle();
            aktifSuzulmeler.Remove(tile);
        }
    }

    public void TumAcilanCiftleriHizala()
    {
        acilanCiftler.RemoveAll(c => c == null || c.Count == 0);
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
        int yeniTasSirasi = 0;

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

                RectTransform rt = tile.GetComponent<RectTransform>();
                bool yeniAcilanMi = !acilmisTaslar.Contains(tile);
                Vector3 baslangicDunyaPos = rt != null ? rt.position : Vector3.zero;
                Vector2 baslangicBoyut = rt != null ? rt.sizeDelta : acilanTasBoyutu;

                tile.enabled = true;
                tile.transform.SetParent(acilanCiftAlani, false);
                tile.slotParent = null;
                tile.atildi = false;
                tile.RengiGuncelle();

                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.localScale = Vector3.one;
                    rt.localRotation = Quaternion.identity;
                    rt.localEulerAngles = Vector3.zero;

                    Vector2 hedefPos = new Vector2(baslangicX + i * tasAraligiX, yPos);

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
                        aktifSuzulmeler[tile] = StartCoroutine(TasiHavadaSuzdur(tile, rt, baslangicLocalPos, hedefPos, baslangicBoyut, gecikme));
                    }
                    else if (!aktifSuzulmeler.ContainsKey(tile))
                    {
                        acilmisTaslar.Add(tile);
                        rt.sizeDelta = acilanTasBoyutu;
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

                var img = tile.GetComponent<Image>();
                if (img != null) img.raycastTarget = acilanTaslariSerbestSurukle;
            }
        }
    }
}