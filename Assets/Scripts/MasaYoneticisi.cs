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
    [Header("Tur ve Acma Durumu")] public bool oyuncuTasCektiMi = false; public bool elAcildiMi = false;
    [Header("Test Ayarlari")] public bool testIcinIyiElVer = true;
    [Header("Gosterge ve Okey Bilgisi")] public int gostergeSayi; public int gostergeRenk; public int okeySayi; public int okeyRenk;
    [Header("Bot Istaka Konumlari")]
    public float solBotX = -1210f;
    public float sagBotX = 1210f;
    public float yanBotY = 120f;
    [Header("Neon Mavi Istaka - SADECE GORUNUM")]
    public Color neonMavi = new Color(0.05f, 0.75f, 1f, 1f);
    public Color istakaKoyuLacivert = new Color(0.02f, 0.08f, 0.22f, 1f);
    public Color botTasArkasi = new Color(0.05f, 0.45f, 0.25f, 1f);

    void Awake() { if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this; }
    void Start() { SlotlariOlustur(); NeonIstakaYap(); TaslariDagit106(); ModButonGorunurlugunuAyarla(); }

    bool DuzOkeyModuAktifMi()
    {
        if (DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi())
            return true;

        var mod = OyunModuYonetici.Instance ?? FindAnyObjectByType<OyunModuYonetici>(FindObjectsInactive.Include);
        return mod != null && mod.aktifMod == OyunModuTipi.DuzOkey;
    }

    void ModButonGorunurlugunuAyarla()
    {
        bool duzOkey = DuzOkeyModuAktifMi();
        string[] okey101ButonAdlari = { "Btn_SeriAc", "Btn_CiftAc", "Btn_SeriIsle", "Btn_CiftIsle" };

        foreach (var btn in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (btn == null) continue;
            for (int i = 0; i < okey101ButonAdlari.Length; i++)
            {
                if (btn.name.Equals(okey101ButonAdlari[i], StringComparison.OrdinalIgnoreCase))
                {
                    btn.gameObject.SetActive(!duzOkey);
                    break;
                }
            }
        }
    }

    public void TasCekildi()
    {
        oyuncuTasCektiMi = true;
        if (GameRules.Instance != null)
            GameRules.Instance.OyuncuCekti();
    }

    public void TasAtildi()
    {
        oyuncuTasCektiMi = false;
        if (GameRules.Instance != null)
            GameRules.Instance.OyuncuAtti();
    }

    public bool SeriAcabilirMi(int gerekliMinimumTas = 22)
    {
        if (DuzOkeyModuAktifMi()) return false;
        bool cekmisSayilir = oyuncuTasCektiMi || (GameRules.Instance != null && GameRules.Instance.ilkTurAtmaZorunlu);
        if (!cekmisSayilir) { Debug.LogWarning("Tas cekmeden seri acamazsin! Once yerden veya yandan tas cek."); return false; }
        int eldekiTasSayisi = EldekiTaslariAl().Count;
        if (eldekiTasSayisi < gerekliMinimumTas) { Debug.LogWarning($"Seri acmak icin en az {gerekliMinimumTas} tas gerekir. Su an elinde {eldekiTasSayisi} tas var."); return false; }
        return true;
    }

    public void SeriAcButonuTiklandi() { if (DuzOkeyModuAktifMi()) return; if (!SeriAcabilirMi(22)) return; elAcildiMi = true; Debug.Log("Tas cekme kontrolu gecti, seri acma islemi baslatildi."); }

    void OkeyiBelirle(int gSayi, int gRenk)
    {
        gostergeSayi = gSayi; gostergeRenk = gRenk; okeyRenk = gRenk; okeySayi = (gSayi == 13) ? 1 : (gSayi + 1);
        Debug.Log($"[OKEY BELİRLENDİ] Gösterge: Renk {gostergeRenk} - Sayı {gostergeSayi} | Okey: Renk {okeyRenk} - Sayı {okeySayi}");
    }

    void SahteOkeyEtiketiniUygula(GameObject tasObj, int temsilSayi)
    {
        if (tasObj == null) return;
        var tmp = tasObj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) { tmp.richText = true; tmp.text = $"{temsilSayi}\n<b><i><u>S</u></i></b>"; }
    }

    public void TasiOkeyKontrolEt(Tile tile)
    {
        if (tile == null) return;
        if (tile.sahteOkeyMi || tile.sayi == 0 || tile.name.ToLower().Contains("sahte"))
        {
            tile.sahteOkeyMi = true; tile.okeyMi = false; tile.OkeyOlarakIsaretle(false);
            tile.SahteOkeyDegeriAta(okeySayi, okeyRenk); OnYuzuAc(tile.gameObject);
            SahteOkeyEtiketiniUygula(tile.gameObject, okeySayi > 0 ? okeySayi : 1);
        }
        else if (tile.sayi == okeySayi && tile.renk == okeyRenk)
        {
            tile.OkeyOlarakIsaretle(true); OnYuzuAc(tile.gameObject);
        }
        else { tile.okeyMi = false; tile.OkeyOlarakIsaretle(false); }
    }

    void OnYuzuAc(GameObject tasObj)
    {
        if (tasObj == null) return;
        var tile = tasObj.GetComponent<Tile>();
        bool okeyMi = tile != null && tile.okeyMi;
        tasObj.transform.localRotation = Quaternion.identity;
        var kapali = tasObj.GetComponent<OkeyKapali>();
        if (kapali != null && !okeyMi) Destroy(kapali);
        var img = tasObj.GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            if (!okeyMi) img.color = Color.white;
        }
        foreach (Transform child in tasObj.transform)
        {
            string cAd = child.name.ToLower();
            if (cAd.Contains("arka") || cAd.Contains("kapali") || cAd.Contains("back"))
                if (!okeyMi) child.gameObject.SetActive(false);
        }
    }

    void SlotlariOlustur()
    {
        if (benimAlan == null) return;
        var silinecek = new List<GameObject>();
        foreach (Transform c in benimAlan) if (c != null && c.name.StartsWith("Slot_")) silinecek.Add(c.gameObject);
        foreach (var o in silinecek) Destroy(o);
        slotlar.Clear();
        float solX = -760f, adim = 108f, ustY = 82f, altY = -82f;
        for (int i = 0; i < 30; i++)
        {
            int row = i / 15, col = i % 15;
            var slot = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(benimAlan, false);
            var img = slot.GetComponent<Image>(); img.color = new Color(0, 0, 0, 0); img.raycastTarget = true;
            var rt = slot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(106, 136);
            rt.anchoredPosition = new Vector2(solX + col * adim, row == 0 ? ustY : altY);
            slotlar.Add(slot.transform);
        }
    }

    List<Tuple<int, int>> TestIcinHazirElOlustur(List<Tuple<int, int>> havuz, int hedefAdet)
    {
        var hedefler = new List<Tuple<int, int>>
        {
            new Tuple<int, int>(10, 1), new Tuple<int, int>(11, 1), new Tuple<int, int>(12, 1), new Tuple<int, int>(13, 1),
            new Tuple<int, int>(9, 0),  new Tuple<int, int>(10, 0), new Tuple<int, int>(11, 0),
            new Tuple<int, int>(12, 1), new Tuple<int, int>(12, 0), new Tuple<int, int>(12, 2),
            new Tuple<int, int>(7, 2),  new Tuple<int, int>(8, 2),  new Tuple<int, int>(9, 2)
        };
        var secilenler = new List<Tuple<int, int>>();
        foreach (var h in hedefler)
        {
            int eslesmeIdx = havuz.FindIndex(t => t.Item1 == h.Item1 && t.Item2 == h.Item2);
            if (eslesmeIdx >= 0) { secilenler.Add(havuz[eslesmeIdx]); havuz.RemoveAt(eslesmeIdx); }
            else if (havuz.Count > 0) secilenler.Add(h);
        }
        while (secilenler.Count < hedefAdet && havuz.Count > 0) { secilenler.Add(havuz[0]); havuz.RemoveAt(0); }
        return secilenler;
    }

    void AlanCocuklariniTemizle(Transform alan)
    {
        if (alan == null) return;
        for (int c = alan.childCount - 1; c >= 0; c--)
        {
            var child = alan.GetChild(c);
            if (child == null) continue;
            if (child.GetComponent<TMP_Text>() != null || child.GetComponent<Text>() != null)
                continue;
            Destroy(child.gameObject);
        }
    }

    public void TaslariDagit106()
    {
        oyuncuTasCektiMi = false; elAcildiMi = false;

        if (tilePrefab == null || benimAlan == null)
        {
            Debug.LogWarning($"[MasaYoneticisi] Dagitim atlandi -> tilePrefab={(tilePrefab != null)}, benimAlan={(benimAlan != null)}");
            return;
        }

        if (slotlar == null || slotlar.Count == 0 || slotlar[0] == null)
            SlotlariOlustur();

        for (int i = slotlar.Count - 1; i >= 0; i--)
        {
            var s = slotlar[i];
            if (s == null)
            {
                slotlar.RemoveAt(i);
                continue;
            }
            for (int c = s.childCount - 1; c >= 0; c--)
                Destroy(s.GetChild(c).gameObject);
        }

        AlanCocuklariniTemizle(karsiAlan);
        AlanCocuklariniTemizle(solAlan);
        AlanCocuklariniTemizle(sagAlan);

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
        if (tumTaslar[gostergeIdx].Item1 == 0)
        {
            for (int k = gostergeIdx + 1; k < tumTaslar.Count; k++)
            {
                if (tumTaslar[k].Item1 != 0)
                {
                    gostergeIdx = k;
                    break;
                }
            }
        }

        var gostergeTas = tumTaslar[gostergeIdx];
        tumTaslar.RemoveAt(gostergeIdx);
        OkeyiBelirle(gostergeTas.Item1, gostergeTas.Item2);
        if (GostergeYeri.Instance != null)
            GostergeYeri.Instance.GostergeBelirle(gostergeTas.Item1, gostergeTas.Item2);

        int ilkBaslayan = GameRules.Instance != null ? Mathf.Clamp(GameRules.Instance.ilkBaslayanOyuncuIndex, 0, 3) : 0;

        bool renkli101Aktif = !DuzOkeyModuAktifMi() &&
            (OyunModuYonetici.Instance == null || OyunModuYonetici.Instance.renkliAktif);

        if (GostergeRenginiBelirle.Instance != null)
        {
            GostergeRenginiBelirle.Instance.GorunurluguAyarla(renkli101Aktif);

            if (renkli101Aktif)
            {
                int hamRenk = Mathf.Clamp(gostergeTas.Item2, 0, 3);
                int renkli101RenkIdx = Mathf.Clamp(GostergeRenginiEsle(hamRenk), 0, 3);
                Debug.Log($"[GostergeEsle] tasRenk={gostergeTas.Item2} ham={hamRenk} -> renkli101RenkIdx={renkli101RenkIdx} ilkBaslayan={ilkBaslayan}");
                GostergeRenginiBelirle.Instance.GostergeRengiGeldi(renkli101RenkIdx, ilkBaslayan);
            }
        }

        int oyuncuAdet, sagAdet, karsiAdet, solAdet;

        if (DuzOkeyModuAktifMi() && DuzOkeyYoneticisi.Instance != null)
        {
            DuzOkeyYoneticisi.Instance.BaslangicAdetleriniAl(ilkBaslayan, out int baslayanAdet, out int digerAdet);
            oyuncuAdet = (ilkBaslayan == 0) ? baslayanAdet : digerAdet;
            sagAdet = (ilkBaslayan == 1) ? baslayanAdet : digerAdet;
            karsiAdet = (ilkBaslayan == 2) ? baslayanAdet : digerAdet;
            solAdet = (ilkBaslayan == 3) ? baslayanAdet : digerAdet;
        }
        else if (DuzOkeyModuAktifMi())
        {
            oyuncuAdet = (ilkBaslayan == 0) ? 15 : 14;
            sagAdet = (ilkBaslayan == 1) ? 15 : 14;
            karsiAdet = (ilkBaslayan == 2) ? 15 : 14;
            solAdet = (ilkBaslayan == 3) ? 15 : 14;
        }
        else
        {
            oyuncuAdet = (ilkBaslayan == 0) ? 22 : 21;
            sagAdet = (ilkBaslayan == 1) ? 22 : 21;
            karsiAdet = (ilkBaslayan == 2) ? 22 : 21;
            solAdet = (ilkBaslayan == 3) ? 22 : 21;
        }

        var kalanHavuz = new List<Tuple<int, int>>(tumTaslar);
        List<Tuple<int, int>> oyuncuEli;
        if (testIcinIyiElVer && !DuzOkeyModuAktifMi())
            oyuncuEli = TestIcinHazirElOlustur(kalanHavuz, oyuncuAdet);
        else
        {
            oyuncuEli = new List<Tuple<int, int>>();
            for (int i = 0; i < oyuncuAdet && kalanHavuz.Count > 0; i++)
            {
                oyuncuEli.Add(kalanHavuz[0]);
                kalanHavuz.RemoveAt(0);
            }
        }

        Vector2 tasBoyutu = new Vector2(104f, 134f);
        for (int i = 0; i < oyuncuEli.Count && i < slotlar.Count; i++)
        {
            if (slotlar[i] == null) continue;
            var tas = Instantiate(tilePrefab, slotlar[i], false); OnYuzuAc(tas);
            var rt = tas.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.sizeDelta = tasBoyutu;
            var tile = tas.GetComponent<Tile>();
            if (tile != null)
            {
                tile.istakaTasBoyutu = tasBoyutu;
                tile.TasiAyarla(oyuncuEli[i].Item1, oyuncuEli[i].Item2);
                TasiOkeyKontrolEt(tile);
                tile.slotParent = slotlar[i];
            }
        }

        int idx = 0;
        DagitBota(sagAlan, sagAdet, kalanHavuz, ref idx);
        DagitBota(karsiAlan, karsiAdet, kalanHavuz, ref idx);
        DagitBota(solAlan, solAdet, kalanHavuz, ref idx);

        var kalanList = new List<Tuple<int, int>>();
        for (int k = idx; k < kalanHavuz.Count; k++) kalanList.Add(kalanHavuz[k]);

        var desteScript = DesteYeri.Instance != null ? DesteYeri.Instance : FindAnyObjectByType<DesteYeri>();
        if (desteScript == null && desteYeri != null)
        {
            desteScript = desteYeri.gameObject.AddComponent<DesteYeri>();
            desteScript.desteAlan = desteYeri;
        }
        if (desteScript != null) desteScript.DesteyiKur(kalanList);

        int okeySayaci = 0;
        foreach (var tile in EldekiTaslariAl())
        {
            if (tile == null || tile.sahteOkeyMi) continue;
            bool gercekOkeyMi = (tile.sayi == okeySayi && tile.renk == okeyRenk) || tile.okeyMi;
            if (gercekOkeyMi)
            {
                okeySayaci++;
                if (okeySayaci > 1)
                {
                    int yedekSayi = (okeySayi % 13) + 1;
                    int yedekRenk = (okeyRenk + 1) % 4;
                    tile.okeyMi = false;
                    tile.OkeyOlarakIsaretle(false);
                    tile.TasiAyarla(yedekSayi, yedekRenk);
                    OnYuzuAc(tile.gameObject);
                    continue;
                }
                tile.OkeyOlarakIsaretle(true);
                tile.tersDonmusMu = true;
                var kapali = tile.GetComponent<OkeyKapali>();
                if (kapali == null) kapali = tile.gameObject.AddComponent<OkeyKapali>();
                kapali.KapaliYap();
            }
        }

        if (ilkBaslayan == 0)
            oyuncuTasCektiMi = true;

        BotIstakasiniDuzenle(karsiAlan, true);
        BotIstakasiniDuzenle(solAlan, false);
        BotIstakasiniDuzenle(sagAlan, false);
        NeonIstakaYap();
        ModButonGorunurlugunuAyarla();
        Debug.Log($"106 tas dagitildi! Baslayan: {ilkBaslayan} (Adet: {oyuncuAdet}) | Deste: {kalanList.Count}");
    }

    public void BotTasiOlustur(Transform alan, int sayi, int renk)
    {
        if (alan == null || tilePrefab == null) return;
        var obj = Instantiate(tilePrefab, alan, false);
        int sira = alan.childCount - 1;
        var rt = obj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(104, 134);
            rt.localScale = Vector3.one * 0.45f;
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = new Vector2((sira - 10) * 20f, 0f);
        }
        var tile = obj.GetComponent<Tile>();
        if (tile != null)
        {
            tile.istakaTasBoyutu = new Vector2(104f, 134f);
            tile.TasiAyarla(sayi, renk);
            TasiOkeyKontrolEt(tile);
            tile.slotParent = alan;
            tile.enabled = false;
        }
        var txt = obj.GetComponentInChildren<TextMeshProUGUI>(true); if (txt != null) txt.gameObject.SetActive(false);
        foreach (Transform child in obj.transform) child.gameObject.SetActive(false);
        var img = obj.GetComponent<Image>(); if (img != null) { img.color = botTasArkasi; img.raycastTarget = false; img.enabled = false; }
    }

    void DagitBota(Transform alan, int adet, List<Tuple<int, int>> liste, ref int idx)
    {
        if (alan == null) return;
        for (int i = 0; i < adet && idx < liste.Count; i++, idx++)
        {
            BotTasiOlustur(alan, liste[idx].Item1, liste[idx].Item2);
        }
    }

    public List<Tile> EldekiTaslariAl()
    {
        var l = new List<Tile>();
        foreach (var s in slotlar) if (s != null) foreach (Transform c in s) { var t = c.GetComponent<Tile>(); if (t != null) l.Add(t); }
        return l;
    }

    public void PerleriDiz(List<List<Tile>> perler)
    {
        if (perler == null || perler.Count == 0) return;
        var tumTaslar = EldekiTaslariAl(); if (tumTaslar.Count == 0) return;
        foreach (var t in tumTaslar) if (t != null) t.transform.SetParent(benimAlan, false);

        int sutunSayisi = 15;
        int slotIndex = 0;

        foreach (var per in perler)
        {
            if (per == null) continue;
            var gecerliTaslar = new List<Tile>();
            foreach (var t in per) if (t != null) gecerliTaslar.Add(t);
            if (gecerliTaslar.Count == 0) continue;

            while (slotIndex < slotlar.Count && (slotlar[slotIndex] == null || slotlar[slotIndex].childCount > 0))
                slotIndex++;

            int mevcutSatir = slotIndex / sutunSayisi;
            int satirSonu = (mevcutSatir + 1) * sutunSayisi;
            int satirdaKalanYer = satirSonu - slotIndex;

            if (gecerliTaslar.Count > satirdaKalanYer && satirSonu < slotlar.Count)
                slotIndex = satirSonu;

            foreach (var tile in gecerliTaslar)
            {
                while (slotIndex < slotlar.Count && (slotlar[slotIndex] == null || slotlar[slotIndex].childCount > 0))
                    slotIndex++;
                if (slotIndex >= slotlar.Count) break;

                tile.transform.SetParent(slotlar[slotIndex], false);
                tile.slotParent = slotlar[slotIndex];
                tile.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slotIndex++;
            }

            if (slotIndex % sutunSayisi != 0)
                slotIndex++;
        }

        foreach (var tile in tumTaslar)
        {
            if (tile != null && tile.transform.parent == benimAlan)
            {
                while (slotIndex < slotlar.Count && (slotlar[slotIndex] == null || slotlar[slotIndex].childCount > 0))
                    slotIndex++;

                if (slotIndex >= slotlar.Count)
                {
                    for (int k = 0; k < slotlar.Count; k++)
                    {
                        if (slotlar[k] != null && slotlar[k].childCount == 0)
                        {
                            slotIndex = k;
                            break;
                        }
                    }
                }

                if (slotIndex >= slotlar.Count || slotlar[slotIndex].childCount > 0) break;

                tile.transform.SetParent(slotlar[slotIndex], false);
                tile.slotParent = slotlar[slotIndex];
                tile.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slotIndex++;
            }
        }
    }

    void NeonIstakaYap() { if (benimAlan == null) return; IstakayaNeonUygula(benimAlan); }

    void IstakayaNeonUygula(Transform alan)
    {
        if (alan == null) return;
        var rtAlan = alan.GetComponent<RectTransform>();
        if (rtAlan != null && (rtAlan.sizeDelta.x < 100 || rtAlan.sizeDelta.y < 100)) rtAlan.sizeDelta = new Vector2(600, 150);
        var img = alan.GetComponent<Image>(); if (img == null) img = alan.gameObject.AddComponent<Image>();
        img.color = istakaKoyuLacivert; img.raycastTarget = false;
        var outline = alan.GetComponent<Outline>(); if (outline == null) outline = alan.gameObject.AddComponent<Outline>();
        outline.effectColor = neonMavi; outline.effectDistance = new Vector2(6, 6); outline.useGraphicAlpha = false;
        var shadow = alan.GetComponent<Shadow>(); if (shadow == null) shadow = alan.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0.6f, 1f, 0.6f); shadow.effectDistance = new Vector2(0, -8);
    }

    void BotIstakasiniDuzenle(Transform alan, bool yatayMi)
    {
        if (alan == null) return;
        IstakayaNeonUygula(alan);
        var rtAlan = alan.GetComponent<RectTransform>();
        if (rtAlan != null)
        {
            rtAlan.anchorMin = rtAlan.anchorMax = rtAlan.pivot = new Vector2(0.5f, 0.5f);
            if (yatayMi) { rtAlan.sizeDelta = new Vector2(520, 110); rtAlan.localRotation = Quaternion.identity; rtAlan.anchoredPosition = new Vector2(0, 620); }
            else
            {
                rtAlan.sizeDelta = new Vector2(520, 110); rtAlan.localRotation = Quaternion.Euler(0, 0, 90);
                string isim = alan.name.ToLower();
                rtAlan.anchoredPosition = isim.Contains("sol") ? new Vector2(solBotX, yanBotY) : new Vector2(sagBotX, yanBotY);
            }
        }
        if (alan.parent != null) foreach (Transform kardes in alan.parent) if (kardes.name.ToLower().Contains("atlan")) kardes.SetAsLastSibling();
    }
    int GostergeRenginiEsle(int gostergeRenkKodu)
    {
        // GostergeYeri: 0=Mavi, 1=Siyah, 2=Kirmizi, 3=Sari
        // GostergeRenginiBelirle paleti: 0=Kirmizi, 1=Mavi, 2=Siyah, 3=Sari
        return gostergeRenkKodu switch
        {
            0 => 1, // Mavi
            1 => 2, // Siyah
            2 => 0, // Kirmizi
            3 => 3, // Sari
            _ => -1
        };
    }
}