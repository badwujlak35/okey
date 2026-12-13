using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SeriAcici : MonoBehaviour
{
    [Header("Alan Ayarları")]
    public Transform acilanAlan;
    public Vector2 acilanTasBoyutu = new Vector2(68f, 88f);
    public float tasAraligiX = 74f;
    public float perAraligiY = -100f;

    MasaYoneticisi masa;
    int acilanPerSayisi = 0;

    void Awake()
    {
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
        rt.anchorMin = new Vector2(0.5f, 0.65f);
        rt.anchorMax = new Vector2(0.5f, 0.65f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(900f, 300f);
        acilanAlan = go.transform;
    }

    bool TasOkeyMi(Tile t)
    {
        if (t == null) return false;
        var field = t.GetType().GetField("okeyMi");
        if (field != null && field.FieldType == typeof(bool) && (bool)field.GetValue(t))
            return true;

        var prop = t.GetType().GetProperty("okeyMi");
        if (prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(t))
            return true;

        return false;
    }

    public void SeriAc()
    {
        if (masa == null) masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindObjectOfType<MasaYoneticisi>();

        int eldekiSayi = masa != null ? masa.EldekiTaslariAl().Count : -1;
        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : -1;
        bool gameRulesCekti = GameRules.Instance != null && GameRules.Instance.oyuncuTasCekti;
        bool masaCekti = masa != null && masa.oyuncuTasCektiMi;

        // İki bayraktan biri true ise diğerini de senkronize et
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

        Debug.Log($"[SERİ AÇ TIKLANDI] Sıra: {aktifSira}, gameRulesCekti: {gameRulesCekti}, masaCekti: {masaCekti}, Eldeki taş: {eldekiSayi}");

        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            Debug.Log($"Sıra sende değil! Şu anki sıra: {aktifSira}");
            return;
        }

        // 1) Taş çekilmeden seri açılmasını kesin olarak engelle
        if (!gameRulesCekti && !masaCekti)
        {
            Debug.LogWarning("Taş çekmeden seri açamazsın! Önce desteden veya yandan taş çek.");
            return;
        }

        // 2) Henüz el açılmadıysa ve taş çekilmiş 22 taş yoksa engelle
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

        List<List<Tile>> seriPerler = GecerliSerileriBul(eldekiTaslar);

        if (seriPerler.Count == 0)
        {
            Debug.Log("Açılacak geçerli bir seri per bulunamadı!");
            return;
        }

        int acilanToplamTas = 0;

        foreach (var per in seriPerler)
        {
            PerMasayaAc(per, acilanPerSayisi);
            acilanPerSayisi++;
            acilanToplamTas += per.Count;
        }

        if (masa != null) masa.elAcildiMi = true;
        Debug.Log($"[SERİ AÇ] {seriPerler.Count} seri per açıldı ({acilanToplamTas} taş).");
    }

    List<List<Tile>> GecerliSerileriBul(List<Tile> taslar)
    {
        var bulunanPerler = new List<List<Tile>>();
        var kullanilan = new HashSet<Tile>();

        var okeyler = taslar
            .Where(t => TasOkeyMi(t) && !kullanilan.Contains(t))
            .ToList();

        var normalTaslar = taslar
            .Where(t => !TasOkeyMi(t) && t.sayi >= 1 && t.sayi <= 13)
            .ToList();

        for (int renk = 0; renk < 4; renk++)
        {
            var ayniRenk = normalTaslar
                .Where(t => !kullanilan.Contains(t) && t.renk == renk)
                .OrderBy(t => t.sayi)
                .ToList();

            if (ayniRenk.Count == 0) continue;

            var zincir = new List<Tile> { ayniRenk[0] };
            int kullanilanOkeyBuZincirde = 0;

            for (int i = 1; i < ayniRenk.Count; i++)
            {
                Tile simdiki = ayniRenk[i];
                int beklenenSayi = zincir[zincir.Count - 1].sayi + 1;

                if (simdiki.sayi == zincir[zincir.Count - 1].sayi)
                {
                    continue;
                }
                else if (simdiki.sayi == beklenenSayi)
                {
                    zincir.Add(simdiki);
                }
                else
                {
                    int eksikAdet = simdiki.sayi - beklenenSayi;
                    int musaitOkey = okeyler.Count(o => !kullanilan.Contains(o));

                    if (eksikAdet > 0 && eksikAdet <= musaitOkey)
                    {
                        for (int k = 0; k < eksikAdet; k++)
                        {
                            var okey = okeyler.First(o => !kullanilan.Contains(o));
                            kullanilan.Add(okey);
                            zincir.Add(okey);
                            kullanilanOkeyBuZincirde++;
                        }
                        zincir.Add(simdiki);
                    }
                    else
                    {
                        ZinciriDegerlendirVeEkle(zincir, okeyler, kullanilan, bulunanPerler);
                        zincir.Clear();
                        zincir.Add(simdiki);
                        kullanilanOkeyBuZincirde = 0;
                    }
                }
            }

            ZinciriDegerlendirVeEkle(zincir, okeyler, kullanilan, bulunanPerler);
        }

        var sayiGruplari = normalTaslar
            .Where(t => !kullanilan.Contains(t))
            .GroupBy(t => t.sayi);

        foreach (var grup in sayiGruplari)
        {
            var farkliRenkler = grup
                .GroupBy(t => t.renk)
                .Select(g => g.First())
                .ToList();

            int musaitOkey = okeyler.Count(o => !kullanilan.Contains(o));

            if (farkliRenkler.Count >= 3)
            {
                bulunanPerler.Add(farkliRenkler);
                foreach (var f in farkliRenkler) kullanilan.Add(f);
            }
            else if (farkliRenkler.Count == 2 && musaitOkey >= 1)
            {
                var okey = okeyler.First(o => !kullanilan.Contains(o));
                kullanilan.Add(okey);
                farkliRenkler.Add(okey);
                bulunanPerler.Add(farkliRenkler);
                foreach (var f in farkliRenkler) kullanilan.Add(f);
            }
        }

        return bulunanPerler;
    }

    void ZinciriDegerlendirVeEkle(
        List<Tile> zincir,
        List<Tile> okeyler,
        HashSet<Tile> kullanilan,
        List<List<Tile>> bulunanPerler)
    {
        if (zincir.Count == 0) return;

        int normalSayisi = zincir.Count(t => !TasOkeyMi(t));
        if (zincir.Count == 2 && normalSayisi >= 2)
        {
            int musaitOkey = okeyler.Count(o => !kullanilan.Contains(o));
            if (musaitOkey >= 1)
            {
                var okey = okeyler.First(o => !kullanilan.Contains(o));
                kullanilan.Add(okey);
                zincir.Add(okey);
            }
        }

        if (zincir.Count >= 3)
        {
            bulunanPerler.Add(new List<Tile>(zincir));
            foreach (var z in zincir) kullanilan.Add(z);
        }
    }

    void PerMasayaAc(List<Tile> per, int perIndex)
    {
        float baslangicX = -(per.Count - 1) * tasAraligiX * 0.5f;
        float yPos = perIndex * perAraligiY;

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