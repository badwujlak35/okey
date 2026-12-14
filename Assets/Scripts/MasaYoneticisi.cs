using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MasaYoneticisi : MonoBehaviour
{
    public static MasaYoneticisi Instance { get; private set; }

    public GameObject tilePrefab;
    public Transform benimAlan;
    public Transform karsiAlan;
    public Transform solAlan;
    public Transform sagAlan;
    public Transform desteYeri;
    public Transform ortaAlan;
    public List<Transform> slotlar = new List<Transform>();

    [Header("Tur ve Acma Durumu")]
    public bool oyuncuTasCektiMi = false;
    public bool elAcildiMi = false;

    [Header("Gosterge ve Okey Bilgisi")]
    public int gostergeSayi;
    public int gostergeRenk;
    public int okeySayi;
    public int okeyRenk;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        SlotlariOlustur();
        TaslariDagit106();
    }

    public void TasCekildi()
    {
        oyuncuTasCektiMi = true;
        if (GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti)
            GameRules.Instance.OyuncuOrtadanCekti();
    }

    public void TasAtildi()
    {
        oyuncuTasCektiMi = false;
        if (GameRules.Instance != null && GameRules.Instance.oyuncuTasCekti)
            GameRules.Instance.OyuncuAtti();
    }

    public bool SeriAcabilirMi(int gerekliMinimumTas = 22)
    {
        if (!oyuncuTasCektiMi)
        {
            Debug.LogWarning("Tas cekmeden seri acamazsin! Once yerden veya yandan tas cek.");
            return false;
        }

        int eldekiTasSayisi = EldekiTaslariAl().Count;
        if (eldekiTasSayisi < gerekliMinimumTas)
        {
            Debug.LogWarning($"Seri acmak icin en az {gerekliMinimumTas} tas gerekir. Su an elinde {eldekiTasSayisi} tas var.");
            return false;
        }

        return true;
    }

    public void SeriAcButonuTiklandi()
    {
        if (!SeriAcabilirMi(22))
            return;

        elAcildiMi = true;
        Debug.Log("Tas cekme kontrolu gecti, seri acma islemi baslatildi.");
    }

    void OkeyiBelirle(int gSayi, int gRenk)
    {
        gostergeSayi = gSayi;
        gostergeRenk = gRenk;
        okeyRenk = gRenk;
        okeySayi = (gSayi == 13) ? 1 : (gSayi + 1);
        Debug.Log($"[OKEY BELİRLENDİ] Gösterge: Renk {gostergeRenk} - Sayı {gostergeSayi} | Okey: Renk {okeyRenk} - Sayı {okeySayi}");
    }

    public void TasiOkeyKontrolEt(Tile tile)
    {
        if (tile == null) return;

        if (tile.sahteOkeyMi || tile.sayi == 0 || tile.name.ToLower().Contains("sahte"))
        {
            tile.sahteOkeyMi = true;
            tile.OkeyOlarakIsaretle(false);
            tile.SahteOkeyDegeriAta(okeySayi, okeyRenk);
            OnYuzuAc(tile.gameObject);
        }
        else if (tile.sayi == okeySayi && tile.renk == okeyRenk)
        {
            tile.OkeyOlarakIsaretle(true);
            OnYuzuAc(tile.gameObject);
        }
        else
        {
            tile.OkeyOlarakIsaretle(false);
        }
    }

    void OnYuzuAc(GameObject tasObj)
    {
        if (tasObj == null) return;
        tasObj.transform.localRotation = Quaternion.identity;

        var kapali = tasObj.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        var img = tasObj.GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.color = Color.white;
        }

        foreach (Transform child in tasObj.transform)
        {
            string cAd = child.name.ToLower();
            if (cAd.Contains("arka") || cAd.Contains("kapali") || cAd.Contains("back"))
                child.gameObject.SetActive(false);
        }
    }

    void SlotlariOlustur()
    {
        var silinecek = new List<GameObject>();
        foreach (Transform c in benimAlan)
            if (c.name.StartsWith("Slot_")) silinecek.Add(c.gameObject);
        foreach (var o in silinecek) Destroy(o);
        slotlar.Clear();

        float solX = -680f, adim = 96f, ustY = 60f, altY = -60f;
        for (int i = 0; i < 30; i++)
        {
            int row = i / 15, col = i % 15;
            var slot = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(benimAlan, false);
            var img = slot.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = true;
            var rt = slot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(90, 110);
            rt.anchoredPosition = new Vector2(solX + col * adim, row == 0 ? ustY : altY);
            slotlar.Add(slot.transform);
        }
    }

    public void TaslariDagit106()
    {
        oyuncuTasCektiMi = false;
        elAcildiMi = false;

        foreach (var s in slotlar) foreach (Transform c in s) Destroy(c.gameObject);
        foreach (var alan in new[] { karsiAlan, solAlan, sagAlan, desteYeri })
            if (alan != null) foreach (Transform c in alan) Destroy(c.gameObject);

        var tumTaslar = new List<Tuple<int, int>>();
        for (int set = 0; set < 2; set++)
            for (int renk = 0; renk < 4; renk++)
                for (int sayi = 1; sayi <= 13; sayi++)
                    tumTaslar.Add(new Tuple<int, int>(sayi, renk));
        tumTaslar.Add(new Tuple<int, int>(0, 0));
        tumTaslar.Add(new Tuple<int, int>(0, 0));

        for (int i = 0; i < tumTaslar.Count; i++)
        {
            int r = UnityEngine.Random.Range(i, tumTaslar.Count);
            (tumTaslar[i], tumTaslar[r]) = (tumTaslar[r], tumTaslar[i]);
        }

        int gostergeIdx = 84;
        var gostergeTas = tumTaslar[gostergeIdx];
        if (gostergeTas.Item1 == 0)
        {
            for (int k = gostergeIdx + 1; k < tumTaslar.Count; k++)
            {
                if (tumTaslar[k].Item1 != 0)
                {
                    gostergeTas = tumTaslar[k];
                    break;
                }
            }
        }
        OkeyiBelirle(gostergeTas.Item1, gostergeTas.Item2);

        if (GostergeYeri.Instance != null)
            GostergeYeri.Instance.GostergeBelirle(gostergeTas.Item1, gostergeTas.Item2);

        int idx = 0;
        for (int i = 0; i < 21; i++, idx++)
        {
            var tas = Instantiate(tilePrefab, slotlar[i], false);
            OnYuzuAc(tas);
            var rt = tas.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.sizeDelta = new Vector2(80, 100);
            var tile = tas.GetComponent<Tile>();
            if (tile != null)
            {
                tile.TasiAyarla(tumTaslar[idx].Item1, tumTaslar[idx].Item2);
                TasiOkeyKontrolEt(tile);
                tile.slotParent = slotlar[i];
            }
        }

        DagitBota(karsiAlan, 21, tumTaslar, ref idx);
        DagitBota(solAlan, 21, tumTaslar, ref idx);
        DagitBota(sagAlan, 21, tumTaslar, ref idx);

        var kalanList = new List<Tuple<int, int>>();
        for (int k = idx; k < tumTaslar.Count; k++) kalanList.Add(tumTaslar[k]);

        var desteScript = DesteYeri.Instance != null ? DesteYeri.Instance : FindObjectOfType<DesteYeri>();
        if (desteScript == null && desteYeri != null)
        {
            desteScript = desteYeri.gameObject.AddComponent<DesteYeri>();
            desteScript.desteAlan = desteYeri;
        }
        if (desteScript != null) desteScript.DesteyiKur(kalanList);

        Debug.Log($"106 tas dagitildi! Deste: {kalanList.Count}");
    }

    public void BotTasiOlustur(Transform alan, int sayi, int renk)
    {
        if (alan == null || tilePrefab == null) return;
        var obj = Instantiate(tilePrefab, alan, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one * 0.45f; rt.sizeDelta = new Vector2(80, 100);

        var tile = obj.GetComponent<Tile>();
        if (tile != null)
        {
            tile.TasiAyarla(sayi, renk);
            TasiOkeyKontrolEt(tile);
            tile.enabled = false;
        }

        var txt = obj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null) txt.gameObject.SetActive(false);

        var img = obj.GetComponent<Image>();
        if (img != null) { img.color = new Color(0.85f, 0.82f, 0.72f, 1f); img.raycastTarget = false; }
    }

    void DagitBota(Transform alan, int adet, List<Tuple<int, int>> liste, ref int idx)
    {
        if (alan == null) return;
        for (int i = 0; i < adet && idx < liste.Count; i++, idx++)
            BotTasiOlustur(alan, liste[idx].Item1, liste[idx].Item2);
    }

    public List<Tile> EldekiTaslariAl()
    {
        var l = new List<Tile>();
        foreach (var s in slotlar)
            if (s != null) foreach (Transform c in s)
            {
                var t = c.GetComponent<Tile>();
                if (t != null) l.Add(t);
            }
        return l;
    }

    public void PerleriDiz(List<List<Tile>> perler)
    {
        if (perler == null || perler.Count == 0) return;
        var tumTaslar = EldekiTaslariAl();
        if (tumTaslar.Count == 0) return;

        foreach (var t in tumTaslar) if (t != null) t.transform.SetParent(benimAlan, false);

        int slotIndex = 0;
        foreach (var per in perler)
        {
            if (per == null) continue;
            foreach (var tile in per)
            {
                if (tile == null) continue;
                while (slotIndex < slotlar.Count && (slotlar[slotIndex] == null || slotlar[slotIndex].childCount > 0)) slotIndex++;
                if (slotIndex >= slotlar.Count) break;
                tile.transform.SetParent(slotlar[slotIndex], false);
                tile.slotParent = slotlar[slotIndex];
                tile.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slotIndex++;
            }
            slotIndex++;
        }

        foreach (var tile in tumTaslar)
        {
            if (tile != null && tile.transform.parent == benimAlan)
            {
                while (slotIndex < slotlar.Count && (slotlar[slotIndex] == null || slotlar[slotIndex].childCount > 0)) slotIndex++;
                if (slotIndex >= slotlar.Count) break;
                tile.transform.SetParent(slotlar[slotIndex], false);
                tile.slotParent = slotlar[slotIndex];
                tile.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slotIndex++;
            }
        }
    }
}