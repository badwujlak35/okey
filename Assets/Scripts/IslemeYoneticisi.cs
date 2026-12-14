using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IslemeYoneticisi : MonoBehaviour
{
    public static IslemeYoneticisi Instance { get; private set; }

    [Header("Yerlesim Ayarlari")]
    public Transform islemeAlani;
    public float tasGenislik = 80f;
    public float tasYukseklik = 100f;
    public float tasAraligi = 86f;
    public float grupSatirAraligi = 120f;

    [Header("Islek Tas Gostergesi (Kaldirma + Vurgu)")]
    public bool islekTaslariIsaretle = true;
    public float islekYukariKayma = 12f;
    public Color seriIslekVurguRengi = new Color(0.10f, 0.85f, 1.00f, 0.28f);
    public Color ciftIslekVurguRengi = new Color(1.00f, 0.78f, 0.10f, 0.32f);
    public Color hemIslekVurguRengi = new Color(0.20f, 1.00f, 0.65f, 0.35f);

    [Header("Oyuncu Isleme Durumu")]
    public Tile seciliOyuncuTasi;
    public bool testIcinAcilmisSay = false;

    private readonly List<GameObject> aktifVurgular = new List<GameObject>();
    private readonly Dictionary<Tile, float> kaldirilanTaslar = new Dictionary<Tile, float>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        AlanlariTamamla();
        ButonlariBagla();
    }

    void Start()
    {
        AlanlariTamamla();
        ButonlariBagla();
        IslekTaslariGuncelle();
    }

    void ButonlariBagla()
    {
        var seriBtnObj = GameObject.Find("Btn_SeriIsle");
        if (seriBtnObj != null)
        {
            var sBtn = seriBtnObj.GetComponent<Button>();
            if (sBtn != null)
            {
                sBtn.onClick.RemoveAllListeners();
                sBtn.onClick.AddListener(SeriIsleButonuTiklandi);
            }
        }

        var ciftBtnObj = GameObject.Find("Btn_CiftIsle");
        if (ciftBtnObj != null)
        {
            var cBtn = ciftBtnObj.GetComponent<Button>();
            if (cBtn != null)
            {
                cBtn.onClick.RemoveAllListeners();
                cBtn.onClick.AddListener(CiftIsleButonuTiklandi);
            }
        }
    }

    void Update()
    {
        if (islekTaslariIsaretle)
            IslekTaslariGuncelle();
        else
            IsaretleriTemizle();
    }

    void AlanlariTamamla()
    {
        if (islemeAlani == null)
        {
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null)
                islemeAlani = MasaYoneticisi.Instance.ortaAlan;
            else
                islemeAlani = GameObject.Find("OrtaAlan")?.transform;
        }
    }

    public void IslekTaslariGuncelle()
    {
        IsaretleriTemizle();

        if (!islekTaslariIsaretle || MasaYoneticisi.Instance == null || GameRules.Instance == null)
            return;

        if (!GameRules.Instance.SiraBenimdeMi())
            return;

        bool tasCekildi = GameRules.Instance.oyuncuTasCekti || MasaYoneticisi.Instance.oyuncuTasCektiMi;
        if (!tasCekildi)
            return;

        bool acikMi = testIcinAcilmisSay || GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        if (!acikMi || GameRules.Instance.masadakiPerler.Count == 0)
            return;

        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi) continue;

            bool seriUygun = UygunGruplariBul(tas, PerTuru.Seri).Count > 0;
            bool ciftUygun = UygunGruplariBul(tas, PerTuru.Cift).Count > 0;

            if (seriUygun || ciftUygun)
                TasaIslekVurgusuKoy(tas, seriUygun, ciftUygun);
        }
    }

    void TasaIslekVurgusuKoy(Tile tas, bool seriUygun, bool ciftUygun)
    {
        if (tas == null) return;

        Color vurguRengi = (seriUygun && ciftUygun)
            ? hemIslekVurguRengi
            : (seriUygun ? seriIslekVurguRengi : ciftIslekVurguRengi);

        RectTransform tasRt = tas.GetComponent<RectTransform>();
        if (tasRt != null && !kaldirilanTaslar.ContainsKey(tas))
        {
            kaldirilanTaslar[tas] = islekYukariKayma;
            tasRt.anchoredPosition += new Vector2(0f, islekYukariKayma);
        }

        Transform mevcut = tas.transform.Find("IslekVurgusu");
        GameObject vurguObj;

        if (mevcut != null)
        {
            vurguObj = mevcut.gameObject;
            vurguObj.SetActive(true);
            var img = vurguObj.GetComponent<Image>();
            if (img != null) img.color = vurguRengi;
        }
        else
        {
            vurguObj = new GameObject("IslekVurgusu", typeof(RectTransform), typeof(Image));
            vurguObj.transform.SetParent(tas.transform, false);

            var rt = vurguObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-3f, -3f);
            rt.offsetMax = new Vector2(3f, 3f);

            var img = vurguObj.GetComponent<Image>();
            img.color = vurguRengi;
            img.raycastTarget = false;
        }

        vurguObj.transform.SetAsLastSibling();
        if (!aktifVurgular.Contains(vurguObj))
            aktifVurgular.Add(vurguObj);
    }

    public void IsaretleriTemizle()
    {
        for (int i = aktifVurgular.Count - 1; i >= 0; i--)
        {
            if (aktifVurgular[i] != null)
                Destroy(aktifVurgular[i]);
        }
        aktifVurgular.Clear();

        foreach (var kvp in kaldirilanTaslar)
        {
            if (kvp.Key != null)
            {
                var rt = kvp.Key.GetComponent<RectTransform>();
                if (rt != null)
                    rt.anchoredPosition -= new Vector2(0f, kvp.Value);
            }
        }
        kaldirilanTaslar.Clear();
    }

    public void TasiSec(Tile tas)
    {
        seciliOyuncuTasi = tas;
        if (tas != null)
            Debug.Log($"[SECILI TAS] Renk: {tas.renk}, Sayi: {tas.sayi}");
    }

    public void SeciliIsle()
    {
        if (seciliOyuncuTasi == null)
        {
            Debug.LogWarning("Islemek icin once elinden bir tas sec veya tasi masaya surukle!");
            return;
        }

        OyuncuHerhangiTureIsle(seciliOyuncuTasi);
    }

    public void SeriIsleButonuTiklandi()
    {
        if (seciliOyuncuTasi == null)
        {
            Debug.LogWarning("Seri islemek icin once elinden bir tas sec veya tasi masaya surukle!");
            return;
        }

        if (!OyuncuIslemiKontrolEt(seciliOyuncuTasi, PerTuru.Seri))
            return;

        bool islendi = TasiTureGoreIsle(seciliOyuncuTasi, PerTuru.Seri, 0);
        if (islendi)
        {
            seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }
    }

    public void CiftIsleButonuTiklandi()
    {
        Debug.Log($"[CIFT ISLE TIKLANDI] Secili: {(seciliOyuncuTasi != null ? seciliOyuncuTasi.renk + "-" + seciliOyuncuTasi.sayi : "YOK")}");

        if (seciliOyuncuTasi == null)
        {
            Debug.LogWarning("[CIFT ISLE ENGEL] Secili tas yok!");
            return;
        }

        if (GameRules.Instance == null || MasaYoneticisi.Instance == null)
        {
            Debug.LogWarning($"[CIFT ISLE ENGEL] GameRules null mi: {GameRules.Instance == null}, Masa null mi: {MasaYoneticisi.Instance == null}");
            return;
        }

        bool siraBende = GameRules.Instance.SiraBenimdeMi();
        bool cektiMi = GameRules.Instance.oyuncuTasCekti || MasaYoneticisi.Instance.oyuncuTasCektiMi;
        bool acikMi = testIcinAcilmisSay || GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        int perSayisi = GameRules.Instance.masadakiPerler != null ? GameRules.Instance.masadakiPerler.Count : -1;
        int uygunCiftGrup = UygunGruplariBul(seciliOyuncuTasi, PerTuru.Cift).Count;

        Debug.Log($"[CIFT ISLE DURUM] SiraBende:{siraBende}, Cekti:{cektiMi}, Acik:{acikMi}, MasadakiPer:{perSayisi}, UygunCiftGrubu:{uygunCiftGrup}");

        if (!OyuncuIslemiKontrolEt(seciliOyuncuTasi, PerTuru.Cift))
            return;

        bool islendi = CiftGrubunuMasayaIsle(seciliOyuncuTasi, 0);
        if (islendi)
        {
            seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }
    }

    public bool CiftGrubunuMasayaIsle(Tile anaTas, int oyuncuIndex)
    {
        if (anaTas == null || MasaYoneticisi.Instance == null || GameRules.Instance == null)
            return false;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        Tile eslenik = null;
        foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
        {
            if (t == null || t == anaTas || !t.enabled || t.atildi) continue;
            if (t.sayi == anaTas.sayi && t.renk == anaTas.renk)
            {
                eslenik = t;
                break;
            }
        }

        List<Tile> ciftTaslari = new List<Tile> { anaTas };
        if (eslenik != null)
            ciftTaslari.Add(eslenik);

        int puan;
        if (ciftTaslari.Count < 2 && !PerDogrulayici.JokerMi(anaTas, okeySayi, okeyRenk))
        {
            Debug.LogWarning("Cift islemek icin elinde ayni sayi ve renkte 2 tas (veya okey) olmali!");
            return false;
        }

        if (ciftTaslari.Count == 2 && !PerDogrulayici.CiftMi(ciftTaslari, okeySayi, okeyRenk, out puan))
            return false;

        foreach (var t in ciftTaslari)
        {
            Transform vurgu = t.transform.Find("IslekVurgusu");
            if (vurgu != null) Destroy(vurgu.gameObject);
            kaldirilanTaslar.Remove(t);

            t.slotParent = null;
            t.atildi = false;
        }

        Transform hedefAlan = CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null
            ? CiftAcici.Instance.acilanCiftAlani
            : islemeAlani;

        if (CiftAcici.Instance != null)
        {
            CiftAcici.Instance.acilanCiftler.Add(ciftTaslari);
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }

        GameRules.Instance.PerGrubuKaydet(oyuncuIndex, PerTuru.Cift, ciftTaslari, hedefAlan);

        if (oyuncuIndex == 0)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[CIFT ISLENDI] Oyuncu {oyuncuIndex} -> {ciftTaslari.Count} taslik cift grubu isledi: Renk {anaTas.renk}, Sayi {anaTas.sayi}");
        return true;
    }

    public bool MasayaBirakildigindaIsle(Tile tas, Vector2 ekranPozisyonu, Camera kam = null)
    {
        if (tas == null) return false;
        AlanlariTamamla();

        bool seriAlaninda = false;
        bool ciftAlaninda = false;
        bool ortaAlaninda = false;

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
        {
            RectTransform seriRect = SeriAcici.Instance.acilanAlan.GetComponent<RectTransform>();
            if (seriRect != null && RectTransformUtility.RectangleContainsScreenPoint(seriRect, ekranPozisyonu, kam))
                seriAlaninda = true;
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
        {
            RectTransform ciftRect = CiftAcici.Instance.acilanCiftAlani.GetComponent<RectTransform>();
            if (ciftRect != null && RectTransformUtility.RectangleContainsScreenPoint(ciftRect, ekranPozisyonu, kam))
                ciftAlaninda = true;
        }

        if (islemeAlani != null)
        {
            RectTransform alanRect = islemeAlani.GetComponent<RectTransform>();
            if (alanRect != null && RectTransformUtility.RectangleContainsScreenPoint(alanRect, ekranPozisyonu, kam))
                ortaAlaninda = true;
        }

        if (!seriAlaninda && !ciftAlaninda && !ortaAlaninda)
            return false;

        if (ciftAlaninda && !seriAlaninda)
        {
            if (!OyuncuIslemiKontrolEt(tas, PerTuru.Cift)) return false;
            bool sonuc = CiftGrubunuMasayaIsle(tas, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
            return sonuc;
        }

        if (seriAlaninda && !ciftAlaninda)
        {
            if (!OyuncuIslemiKontrolEt(tas, PerTuru.Seri)) return false;
            bool sonuc = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
            return sonuc;
        }

        return OyuncuHerhangiTureIsle(tas);
    }

    bool OyuncuIslemiKontrolEt(Tile tas, PerTuru? beklenenTur)
    {
        if (tas == null || GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return false;

        if (!GameRules.Instance.SiraBenimdeMi())
        {
            Debug.LogWarning("Sira sende degil, isleme yapamazsin.");
            return false;
        }

        if (!GameRules.Instance.oyuncuTasCekti && !MasaYoneticisi.Instance.oyuncuTasCektiMi)
        {
            Debug.LogWarning("Once yerden veya yandan tas cekmelisin.");
            return false;
        }

        if (testIcinAcilmisSay)
            GameRules.Instance.oyuncuActiMi = true;

        bool acikMi = GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        if (!acikMi)
        {
            Debug.LogWarning("Isleme yapmak icin once elini (101) acmalisin!");
            return false;
        }

        bool acilanCiftListesindeVar = CiftAcici.Instance != null &&
            CiftAcici.Instance.acilanCiftler != null &&
            CiftAcici.Instance.acilanCiftler.Count > 0;

        if (GameRules.Instance.masadakiPerler.Count == 0 && !acilanCiftListesindeVar)
        {
            Debug.LogWarning("Masada islenebilecek acik bir per yok.");
            return false;
        }

        if (beklenenTur.HasValue)
        {
            var uygunlar = UygunGruplariBul(tas, beklenenTur.Value);
            if (uygunlar.Count == 0)
            {
                Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) masadaki hicbir {beklenenTur.Value} grubuna islenemez.");
                return false;
            }
        }

        return true;
    }

    bool OyuncuHerhangiTureIsle(Tile tas)
    {
        if (!OyuncuIslemiKontrolEt(tas, null))
            return false;

        bool islendi = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
        if (!islendi)
            islendi = CiftGrubunuMasayaIsle(tas, 0);

        if (islendi)
        {
            if (seciliOyuncuTasi == tas)
                seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }

        return islendi;
    }

    public List<MasadakiPerGrup> UygunGruplariBul(Tile tas, PerTuru? turFiltresi = null)
    {
        var sonuc = new List<MasadakiPerGrup>();
        if (tas == null || GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return sonuc;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        bool acilanCiftListesindeVar = CiftAcici.Instance != null &&
            CiftAcici.Instance.acilanCiftler != null &&
            CiftAcici.Instance.acilanCiftler.Count > 0;

        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null) continue;
            if (turFiltresi.HasValue && grup.tur != turFiltresi.Value) continue;

            if (PerDogrulayici.GrubaIslenebilirMi(grup, tas, okeySayi, okeyRenk))
                sonuc.Add(grup);
        }

        if (sonuc.Count == 0 && (!turFiltresi.HasValue || turFiltresi.Value == PerTuru.Cift) && acilanCiftListesindeVar)
        {
            var yedekCiftGrup = new MasadakiPerGrup
            {
                tur = PerTuru.Cift,
                perTaslari = CiftAcici.Instance.acilanCiftler[0],
                grupContainer = CiftAcici.Instance.acilanCiftAlani
            };

            if (PerDogrulayici.GrubaIslenebilirMi(yedekCiftGrup, tas, okeySayi, okeyRenk))
                sonuc.Add(yedekCiftGrup);
        }

        return sonuc;
    }

    bool OkeyiYerindenAlVeTasiIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex)
    {
        if (tas == null || hedefGrup == null || hedefGrup.perTaslari == null || MasaYoneticisi.Instance == null)
            return false;

        Tile masadakiOkey = PerDogrulayici.GruptakiOkeyiBul(hedefGrup, tas, MasaYoneticisi.Instance.okeySayi, MasaYoneticisi.Instance.okeyRenk);
        if (masadakiOkey == null) return false;

        Transform hedefSlot = tas.slotParent;
        if (hedefSlot == null && oyuncuIndex == 0 && MasaYoneticisi.Instance.slotlar != null)
        {
            foreach (var s in MasaYoneticisi.Instance.slotlar)
            {
                if (s != null && s.childCount == 0) { hedefSlot = s; break; }
            }
        }
        if (hedefSlot == null) return false;

        int okeyIndex = hedefGrup.perTaslari.IndexOf(masadakiOkey);
        if (okeyIndex < 0) return false;

        hedefGrup.perTaslari[okeyIndex] = tas;
        if (okeyIndex < hedefGrup.sayilar.Count) hedefGrup.sayilar[okeyIndex] = tas.sayi;
        if (okeyIndex < hedefGrup.renkler.Count) hedefGrup.renkler[okeyIndex] = tas.renk;

        tas.slotParent = null;
        tas.atildi = false;

        masadakiOkey.transform.SetParent(hedefSlot, false);
        masadakiOkey.slotParent = hedefSlot;
        masadakiOkey.atildi = false;

        var okeyRt = masadakiOkey.GetComponent<RectTransform>();
        if (okeyRt != null)
        {
            okeyRt.anchorMin = okeyRt.anchorMax = okeyRt.pivot = new Vector2(0.5f, 0.5f);
            okeyRt.anchoredPosition = Vector2.zero;
            okeyRt.localScale = Vector3.one;
            okeyRt.localRotation = Quaternion.identity;
            okeyRt.sizeDelta = masadakiOkey.istakaTasBoyutu;
        }

        var okeyCg = masadakiOkey.GetComponent<CanvasGroup>();
        if (okeyCg != null) { okeyCg.blocksRaycasts = true; okeyCg.interactable = true; okeyCg.alpha = 1f; }

        var okeyImg = masadakiOkey.GetComponent<Image>();
        if (okeyImg != null) { okeyImg.enabled = true; okeyImg.raycastTarget = true; }

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null)
            SeriAcici.Instance.TumAcilanPerleriHizala();
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null)
            CiftAcici.Instance.TumAcilanCiftleriHizala();

        if (oyuncuIndex == 0 && GameRules.Instance != null)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[OKEY ALINDI] Oyuncu {oyuncuIndex} masadaki okeyi alip yerine {tas.renk}-{tas.sayi} isledi.");
        return true;
    }

    public bool TasiGrubaIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex = 0)
    {
        if (tas == null || hedefGrup == null || GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return false;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        if (OkeyiYerindenAlVeTasiIsle(tas, hedefGrup, oyuncuIndex))
            return true;

        if (!PerDogrulayici.GrubaIslenebilirMi(hedefGrup, tas, okeySayi, okeyRenk))
        {
            Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) secilen {hedefGrup.tur} grubuna islenemez.");
            return false;
        }

        Transform vurgu = tas.transform.Find("IslekVurgusu");
        if (vurgu != null) Destroy(vurgu.gameObject);
        kaldirilanTaslar.Remove(tas);

        tas.slotParent = null;
        tas.atildi = false;

        hedefGrup.sayilar.Add(tas.sayi);
        hedefGrup.renkler.Add(tas.renk);
        if (hedefGrup.perTaslari != null)
            hedefGrup.perTaslari.Add(tas);

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null)
        {
            SeriAcici.Instance.TumAcilanPerleriHizala();
        }
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null)
        {
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }
        else
        {
            AlanlariTamamla();
            if (hedefGrup.grupContainer == null)
                hedefGrup.grupContainer = YeniGrupContainerOlustur(GameRules.Instance.masadakiPerler.IndexOf(hedefGrup));

            tas.transform.SetParent(hedefGrup.grupContainer, false);
            tas.transform.localScale = Vector3.one * 0.75f;
            GrupTaslariniDiz(hedefGrup.grupContainer);
        }

        if (oyuncuIndex == 0)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[ISLENDI] Oyuncu {oyuncuIndex} -> {hedefGrup.tur} grubuna tas isledi: Renk {tas.renk}, Sayi {tas.sayi}");
        return true;
    }

    public bool TasiTureGoreIsle(Tile tas, PerTuru tur, int oyuncuIndex = 0)
    {
        var uygunGruplar = UygunGruplariBul(tas, tur);
        if (uygunGruplar.Count == 0) return false;
        return TasiGrubaIsle(tas, uygunGruplar[0], oyuncuIndex);
    }

    Transform YeniGrupContainerOlustur(int grupIndex)
    {
        Transform parent = islemeAlani != null ? islemeAlani : transform;
        int index = Mathf.Max(0, grupIndex);

        var obj = new GameObject($"AcikGrup_{index}", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        int satir = index / 2;
        int sutun = index % 2;
        float xOffset = (sutun == 0) ? -220f : 220f;
        float yOffset = 80f - satir * grupSatirAraligi;
        rt.anchoredPosition = new Vector2(xOffset, yOffset);
        rt.sizeDelta = new Vector2(400f, tasYukseklik);

        return obj.transform;
    }

    public void GrupTaslariniDiz(Transform container)
    {
        if (container == null) return;

        int adet = container.childCount;
        float toplamGenislik = (adet - 1) * tasAraligi;
        float baslangicX = -toplamGenislik * 0.5f;

        for (int i = 0; i < adet; i++)
        {
            Transform child = container.GetChild(i);
            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(baslangicX + i * tasAraligi, 0f);
                rt.sizeDelta = new Vector2(tasGenislik, tasYukseklik);
            }
        }
    }
}